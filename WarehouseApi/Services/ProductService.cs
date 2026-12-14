using System.Data;
using Microsoft.Data.SqlClient;
using WarehouseApi.Data;
using WarehouseApi.DTOs;
using WarehouseApi.Models;

namespace WarehouseApi.Services
{
    public class ProductService
    {
        private readonly Db db;

        public ProductService(Db db)
        {
            this.db = db;
        }


        public List<Category> GetCategories()
        {
            const string sql = @"
                SELECT Id, Name
                FROM dbo.kp_Categories
                ORDER BY Name";

            DataTable table = db.Query(sql);

            var categories = new List<Category>();

            foreach (DataRow row in table.Rows)
            {
                categories.Add(new Category
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Name =
                        Convert.ToString(row["Name"]) ?? ""
                });
            }

            return categories;
        }


        public List<Product> GetProducts(
            string search = "",
            int categoryId = 0)
        {
            search = search.Trim();

            const string sql = @"
                SELECT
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
                        OR CHARINDEX(@Search, p.Name) > 0
                        OR CHARINDEX(@Search, p.Article) > 0
                        OR CHARINDEX(@Search, c.Name) > 0
                    )
                    AND
                    (
                        @CategoryId = 0
                        OR p.CategoryId = @CategoryId
                    )
                ORDER BY p.Name, p.Id";

            DataTable table = db.Query(
                sql,

                new SqlParameter(
                    "@Search",
                    SqlDbType.NVarChar,
                    200)
                {
                    Value = search
                },

                new SqlParameter(
                    "@CategoryId",
                    SqlDbType.Int)
                {
                    Value = categoryId
                });

            var products = new List<Product>();

            foreach (DataRow row in table.Rows)
            {
                products.Add(MapProduct(row));
            }

            return products;
        }


        public Product? GetProductById(int id)
        {
            const string sql = @"
                SELECT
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
                WHERE p.Id = @Id";

            DataTable table = db.Query(
                sql,

                new SqlParameter("@Id", SqlDbType.Int)
                {
                    Value = id
                });

            if (table.Rows.Count == 0)
            {
                return null;
            }

            return MapProduct(table.Rows[0]);
        }


        public int AddProduct(ProductCreateRequest request)
        {
            ValidateProduct(request);

            if (!CategoryExists(request.CategoryId))
            {
                throw new ArgumentException(
                    "Выбранная категория не существует.");
            }

            if (ArticleExists(request.Article))
            {
                throw new InvalidOperationException(
                    "Товар с таким артикулом уже существует.");
            }

            const string sql = @"
                INSERT INTO dbo.kp_Products
                (
                    Name,
                    Article,
                    CategoryId,
                    Price,
                    Quantity,
                    ReceivedAt,
                    ShelfLifeUntil
                )
                OUTPUT INSERTED.Id
                VALUES
                (
                    @Name,
                    @Article,
                    @CategoryId,
                    @Price,
                    0,
                    @ReceivedAt,
                    @ShelfLifeUntil
                )";

            object? result = db.Scalar(
                sql,
                CreateParameters(request));

            if (result == null || result == DBNull.Value)
            {
                throw new InvalidOperationException(
                    "Не удалось получить ID нового товара.");
            }

            return Convert.ToInt32(result);
        }


        public bool UpdateProduct(
            int id,
            ProductUpdateRequest request)
        {
            ValidateProduct(request);

            if (GetProductById(id) == null)
            {
                return false;
            }

            if (!CategoryExists(request.CategoryId))
            {
                throw new ArgumentException(
                    "Выбранная категория не существует.");
            }

            if (ArticleExists(request.Article, id))
            {
                throw new InvalidOperationException(
                    "Товар с таким артикулом уже существует.");
            }

            const string sql = @"
                UPDATE dbo.kp_Products
                SET
                    Name = @Name,
                    Article = @Article,
                    CategoryId = @CategoryId,
                    Price = @Price,
                    ReceivedAt = @ReceivedAt,
                    ShelfLifeUntil = @ShelfLifeUntil
                WHERE Id = @Id";

            var parameters =
                new List<SqlParameter>(
                    CreateParameters(request));

            parameters.Add(
                new SqlParameter("@Id", SqlDbType.Int)
                {
                    Value = id
                });

            int affected = db.Execute(
                sql,
                parameters.ToArray());

            return affected > 0;
        }


        public bool DeleteProduct(int id)
        {
            using SqlConnection connection =
                db.GetConnection();

            connection.Open();

            using SqlTransaction transaction =
                connection.BeginTransaction(
                    IsolationLevel.Serializable);

            try
            {
                const string productSql = @"
                    SELECT Quantity
                    FROM dbo.kp_Products
                        WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @Id";

                using SqlCommand productCommand =
                    new SqlCommand(
                        productSql,
                        connection,
                        transaction);

                productCommand.Parameters.Add(
                    "@Id",
                    SqlDbType.Int).Value = id;

                object? quantityResult =
                    productCommand.ExecuteScalar();

                if (quantityResult == null ||
                    quantityResult == DBNull.Value)
                {
                    transaction.Commit();

                    return false;
                }

                int quantity =
                    Convert.ToInt32(quantityResult);

                if (quantity != 0)
                {
                    throw new InvalidOperationException(
                        "Нельзя удалить товар, " +
                        "который имеется на складе.");
                }

                const string checkSql = @"
                    SELECT COUNT(*)
                    FROM dbo.kp_InvoiceItems
                    WHERE ProductId = @Id";

                using SqlCommand checkCommand =
                    new SqlCommand(
                        checkSql,
                        connection,
                        transaction);

                checkCommand.Parameters.Add(
                    "@Id",
                    SqlDbType.Int).Value = id;

                int invoiceCount =
                    Convert.ToInt32(
                        checkCommand.ExecuteScalar());

                if (invoiceCount > 0)
                {
                    throw new InvalidOperationException(
                        "Нельзя удалить товар, " +
                        "который используется в накладных.");
                }

                const string deleteSql = @"
                    DELETE FROM dbo.kp_Products
                    WHERE Id = @Id
                      AND Quantity = 0";

                using SqlCommand deleteCommand =
                    new SqlCommand(
                        deleteSql,
                        connection,
                        transaction);

                deleteCommand.Parameters.Add(
                    "@Id",
                    SqlDbType.Int).Value = id;

                int affected =
                    deleteCommand.ExecuteNonQuery();

                transaction.Commit();

                return affected > 0;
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


        private bool CategoryExists(int categoryId)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.kp_Categories
                WHERE Id = @Id";

            object? result = db.Scalar(
                sql,

                new SqlParameter("@Id", SqlDbType.Int)
                {
                    Value = categoryId
                });

            return Convert.ToInt32(result) > 0;
        }


        private bool ArticleExists(
            string article,
            int excludeId = 0)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.kp_Products
                WHERE Article = @Article
                  AND Id <> @ExcludeId";

            object? result = db.Scalar(
                sql,

                new SqlParameter(
                    "@Article",
                    SqlDbType.NVarChar,
                    50)
                {
                    Value = article.Trim()
                },

                new SqlParameter(
                    "@ExcludeId",
                    SqlDbType.Int)
                {
                    Value = excludeId
                });

            return Convert.ToInt32(result) > 0;
        }


        private static void ValidateProduct(
            ProductCreateRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new ArgumentException(
                    "Введите наименование товара.");
            }

            if (request.Name.Trim().Length > 200)
            {
                throw new ArgumentException(
                    "Наименование слишком длинное.");
            }

            if (string.IsNullOrWhiteSpace(request.Article))
            {
                throw new ArgumentException(
                    "Введите артикул товара.");
            }

            if (request.Article.Trim().Length > 50)
            {
                throw new ArgumentException(
                    "Артикул слишком длинный.");
            }

            if (request.CategoryId <= 0)
            {
                throw new ArgumentException(
                    "Выберите категорию товара.");
            }

            if (request.Price <= 0 ||
                request.Price > 9999999999999999.99m)
            {
                throw new ArgumentException(
                    "Укажите корректную цену товара.");
            }

            if (decimal.Round(request.Price, 2)
                != request.Price)
            {
                throw new ArgumentException(
                    "Цена должна содержать не более " +
                    "двух знаков после запятой.");
            }

            if (request.ReceivedAt == default ||
                request.ShelfLifeUntil == default)
            {
                throw new ArgumentException(
                    "Заполните даты товара.");
            }

            if (request.ShelfLifeUntil.Date <
                request.ReceivedAt.Date)
            {
                throw new ArgumentException(
                    "Срок годности не может быть " +
                    "раньше даты поступления.");
            }
        }


        private static SqlParameter[] CreateParameters(
            ProductCreateRequest request)
        {
            return new SqlParameter[]
            {
                new SqlParameter(
                    "@Name",
                    SqlDbType.NVarChar,
                    200)
                {
                    Value = request.Name.Trim()
                },

                new SqlParameter(
                    "@Article",
                    SqlDbType.NVarChar,
                    50)
                {
                    Value = request.Article.Trim()
                },

                new SqlParameter(
                    "@CategoryId",
                    SqlDbType.Int)
                {
                    Value = request.CategoryId
                },

                new SqlParameter(
                    "@Price",
                    SqlDbType.Decimal)
                {
                    Precision = 18,
                    Scale = 2,
                    Value = request.Price
                },

                new SqlParameter(
                    "@ReceivedAt",
                    SqlDbType.Date)
                {
                    Value = request.ReceivedAt.Date
                },

                new SqlParameter(
                    "@ShelfLifeUntil",
                    SqlDbType.Date)
                {
                    Value = request.ShelfLifeUntil.Date
                }
            };
        }


        private static Product MapProduct(DataRow row)
        {
            return new Product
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
            };
        }
    }
}