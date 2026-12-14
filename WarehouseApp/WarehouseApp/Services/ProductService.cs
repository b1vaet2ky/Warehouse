using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using WarehouseApp.Data;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public static class ProductService
    {

        public static List<Category> GetCategories()
        {
            var categories = new List<Category>();

            DataTable table = Db.Query(
                @"SELECT Id, Name
                  FROM dbo.kp_Categories
                  ORDER BY Name");

            foreach (DataRow row in table.Rows)
            {
                categories.Add(new Category
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Name = Convert.ToString(row["Name"]) ?? ""
                });
            }

            return categories;
        }


        public static List<Product> GetProducts(
            string search = "",
            int categoryId = 0)
        {
            var products = new List<Product>();

            DataTable table = Db.Query(
                @"SELECT
                      p.Id,
                      p.Name,
                      p.Article,
                      p.CategoryId,
                      c.Name AS CategoryName,
                      p.Price,
                      p.Quantity,
                      p.ReceivedAt,
                      p.ShelfLifeUntil
                  FROM dbo.kp_Products p
                  INNER JOIN dbo.kp_Categories c
                      ON p.CategoryId = c.Id
                  WHERE
                      (
                          @Search = N''
                          OR p.Name LIKE N'%' + @Search + N'%'
                          OR p.Article LIKE N'%' + @Search + N'%'
                      )
                      AND
                      (
                          @CategoryId = 0
                          OR p.CategoryId = @CategoryId
                      )
                  ORDER BY p.Name",

                new SqlParameter(
                    "@Search", search.Trim()),

                new SqlParameter(
                    "@CategoryId", categoryId));

            foreach (DataRow row in table.Rows)
            {
                products.Add(new Product
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Name =
                        Convert.ToString(row["Name"]) ?? "",

                    Article =
                        Convert.ToString(row["Article"]) ?? "",

                    CategoryId =
                        Convert.ToInt32(row["CategoryId"]),

                    CategoryName =
                        Convert.ToString(
                            row["CategoryName"]) ?? "",

                    Price =
                        Convert.ToDecimal(row["Price"]),

                    Quantity =
                        Convert.ToInt32(row["Quantity"]),

                    ReceivedAt =
                        Convert.ToDateTime(row["ReceivedAt"]),

                    ShelfLifeUntil =
                        Convert.ToDateTime(row["ShelfLifeUntil"])
                });
            }

            return products;
        }


        public static void AddProduct(Product product)
        {
            ValidateProduct(product);

            try
            {
                Db.Execute(
                    @"INSERT INTO dbo.kp_Products
                      (
                          Name,
                          Article,
                          CategoryId,
                          Price,
                          Quantity,
                          ReceivedAt,
                          ShelfLifeUntil
                      )
                      VALUES
                      (
                          @Name,
                          @Article,
                          @CategoryId,
                          @Price,
                          0,
                          @ReceivedAt,
                          @ShelfLifeUntil
                      )",

                    new SqlParameter(
                        "@Name", product.Name.Trim()),

                    new SqlParameter(
                        "@Article", product.Article.Trim()),

                    new SqlParameter(
                        "@CategoryId", product.CategoryId),

                    CreatePriceParameter(product.Price),

                    new SqlParameter(
                        "@ReceivedAt", SqlDbType.Date)
                    {
                        Value = product.ReceivedAt.Date
                    },

                    new SqlParameter(
                        "@ShelfLifeUntil", SqlDbType.Date)
                    {
                        Value = product.ShelfLifeUntil.Date
                    });
            }
            catch (SqlException ex)
                when (ex.Number == 2601 ||
                      ex.Number == 2627)
            {
                throw new InvalidOperationException(
                    "Товар с таким артикулом уже существует.",
                    ex);
            }
        }


        public static void UpdateProduct(Product product)
        {
            ValidateProduct(product);

            if (product.Id <= 0)
            {
                throw new ArgumentException(
                    "Некорректный идентификатор товара.");
            }

            try
            {
                int affected = Db.Execute(
                    @"UPDATE dbo.kp_Products
                      SET
                          Name = @Name,
                          Article = @Article,
                          CategoryId = @CategoryId,
                          Price = @Price,
                          ReceivedAt = @ReceivedAt,
                          ShelfLifeUntil = @ShelfLifeUntil
                      WHERE Id = @Id",

                    new SqlParameter(
                        "@Id", product.Id),

                    new SqlParameter(
                        "@Name", product.Name.Trim()),

                    new SqlParameter(
                        "@Article", product.Article.Trim()),

                    new SqlParameter(
                        "@CategoryId", product.CategoryId),

                    CreatePriceParameter(product.Price),

                    new SqlParameter(
                        "@ReceivedAt", SqlDbType.Date)
                    {
                        Value = product.ReceivedAt.Date
                    },

                    new SqlParameter(
                        "@ShelfLifeUntil", SqlDbType.Date)
                    {
                        Value = product.ShelfLifeUntil.Date
                    });

                if (affected == 0)
                {
                    throw new InvalidOperationException(
                        "Товар не найден.");
                }
            }
            catch (SqlException ex)
                when (ex.Number == 2601 ||
                      ex.Number == 2627)
            {
                throw new InvalidOperationException(
                    "Товар с таким артикулом уже существует.",
                    ex);
            }
        }


        public static void DeleteProduct(int id)
        {
            using var connection = Db.GetConnection();

            connection.Open();

            using var transaction = connection.BeginTransaction(
                System.Data.IsolationLevel.Serializable);

            try
            {
                using var checkCommand = connection.CreateCommand();

                checkCommand.Transaction = transaction;

                checkCommand.CommandText = @"
            SELECT Quantity
            FROM dbo.kp_Products WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id;";

                checkCommand.Parameters.Add(
                    "@Id",
                    System.Data.SqlDbType.Int).Value = id;

                object? result = checkCommand.ExecuteScalar();

                if (result == null || result == DBNull.Value)
                {
                    throw new InvalidOperationException(
                        "Товар не найден.");
                }

                int quantity = Convert.ToInt32(result);

                if (quantity != 0)
                {
                    throw new InvalidOperationException(
                        $"Нельзя удалить товар, который имеется на складе. " +
                        $"Текущий остаток: {quantity} шт.");
                }

                using var invoiceCommand = connection.CreateCommand();

                invoiceCommand.Transaction = transaction;

                invoiceCommand.CommandText = @"
            SELECT COUNT(*)
            FROM dbo.kp_InvoiceItems
            WHERE ProductId = @Id;";

                invoiceCommand.Parameters.Add(
                    "@Id",
                    System.Data.SqlDbType.Int).Value = id;

                int invoiceCount = Convert.ToInt32(
                    invoiceCommand.ExecuteScalar());

                if (invoiceCount > 0)
                {
                    throw new InvalidOperationException(
                        "Нельзя удалить товар, связанный с накладными.");
                }

                using var deleteCommand = connection.CreateCommand();

                deleteCommand.Transaction = transaction;

                deleteCommand.CommandText = @"
            DELETE FROM dbo.kp_Products
            WHERE Id = @Id
                AND Quantity = 0;";

                deleteCommand.Parameters.Add(
                    "@Id",
                    System.Data.SqlDbType.Int).Value = id;

                int affectedRows = deleteCommand.ExecuteNonQuery();

                if (affectedRows != 1)
                {
                    throw new InvalidOperationException(
                        "Не удалось удалить товар.");
                }

                transaction.Commit();
            }
            catch
            {
                try
                {
                    transaction.Rollback();
                }
                catch
                {
                    
                }

                throw;
            }
        }


        private static SqlParameter CreatePriceParameter(
            decimal price)
        {
            return new SqlParameter(
                "@Price", SqlDbType.Decimal)
            {
                Precision = 18,

                Scale = 2,

                Value = price
            };
        }


        private static void ValidateProduct(Product product)
        {
            if (string.IsNullOrWhiteSpace(product.Name))
            {
                throw new ArgumentException(
                    "Введите наименование товара.");
            }

            if (product.Name.Trim().Length > 200)
            {
                throw new ArgumentException(
                    "Наименование не должно превышать " +
                    "200 символов.");
            }

            if (string.IsNullOrWhiteSpace(product.Article))
            {
                throw new ArgumentException(
                    "Введите артикул товара.");
            }

            if (product.Article.Trim().Length > 50)
            {
                throw new ArgumentException(
                    "Артикул не должен превышать " +
                    "50 символов.");
            }

            if (product.CategoryId <= 0)
            {
                throw new ArgumentException(
                    "Выберите категорию товара.");
            }

            if (product.Price <= 0)
            {
                throw new ArgumentException(
                    "Цена должна быть больше нуля.");
            }

            if (product.Price > 9999999999999999.99m)
            {
                throw new ArgumentException(
                    "Цена превышает допустимое значение.");
            }

            if (decimal.Round(product.Price, 2)
                != product.Price)
            {
                throw new ArgumentException(
                    "Цена должна содержать не более " +
                    "двух знаков после запятой.");
            }

            if (product.ShelfLifeUntil.Date
                < product.ReceivedAt.Date)
            {
                throw new ArgumentException(
                    "Срок хранения не может быть раньше " +
                    "даты поступления.");
            }
        }
    }
}