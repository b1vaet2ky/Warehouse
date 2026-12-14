using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Data.SqlClient;
using WarehouseApp.Data;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public static class InvoiceService
    {
        public static List<Invoice> GetInvoices(
            string search = "",
            string type = "")
        {
            var invoices = new List<Invoice>();

            DataTable table = Db.Query(
                @"SELECT
                    i.Id,
                    i.Number,
                    i.Date,
                    i.Type,
                    i.SupplierId,
                    i.CustomerId,
                    i.Total,
                    COALESCE(s.Name, c.Name, N'')
                        AS PartnerName
                  FROM dbo.kp_Invoices i
                  LEFT JOIN dbo.kp_Suppliers s
                    ON i.SupplierId = s.Id
                  LEFT JOIN dbo.kp_Customers c
                    ON i.CustomerId = c.Id
                  WHERE
                    (@Search = N''
                     OR i.Number LIKE N'%' + @Search + N'%'
                     OR s.Name LIKE N'%' + @Search + N'%'
                     OR c.Name LIKE N'%' + @Search + N'%')
                    AND
                    (@Type = N'' OR i.Type = @Type)
                  ORDER BY i.Date DESC, i.Id DESC",

                new SqlParameter("@Search", search.Trim()),
                new SqlParameter("@Type", type));

            foreach (DataRow row in table.Rows)
            {
                invoices.Add(new Invoice
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Number = Convert.ToString(
                        row["Number"]) ?? "",

                    Date = Convert.ToDateTime(
                        row["Date"]),

                    Type = Convert.ToString(
                        row["Type"]) ?? "",

                    SupplierId =
                        row["SupplierId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(row["SupplierId"]),

                    CustomerId =
                        row["CustomerId"] == DBNull.Value
                        ? null
                        : Convert.ToInt32(row["CustomerId"]),

                    PartnerName = Convert.ToString(
                        row["PartnerName"]) ?? "",

                    Total = Convert.ToDecimal(
                        row["Total"])
                });
            }

            return invoices;
        }

        public static List<InvoiceItem> GetInvoiceItems(
            int invoiceId)
        {
            var items = new List<InvoiceItem>();

            DataTable table = Db.Query(
                @"SELECT
                    ii.Id,
                    ii.InvoiceId,
                    ii.ProductId,
                    p.Name AS ProductName,
                    p.Article,
                    ii.Quantity,
                    ii.UnitPrice,
                    p.Quantity AS AvailableQuantity
                  FROM dbo.kp_InvoiceItems ii
                  INNER JOIN dbo.kp_Products p
                    ON ii.ProductId = p.Id
                  WHERE ii.InvoiceId = @InvoiceId
                  ORDER BY ii.Id",

                new SqlParameter(
                    "@InvoiceId", invoiceId));

            foreach (DataRow row in table.Rows)
            {
                items.Add(new InvoiceItem
                {
                    Id = Convert.ToInt32(row["Id"]),

                    InvoiceId = Convert.ToInt32(
                        row["InvoiceId"]),

                    ProductId = Convert.ToInt32(
                        row["ProductId"]),

                    ProductName = Convert.ToString(
                        row["ProductName"]) ?? "",

                    Article = Convert.ToString(
                        row["Article"]) ?? "",

                    Quantity = Convert.ToInt32(
                        row["Quantity"]),

                    UnitPrice = Convert.ToDecimal(
                        row["UnitPrice"]),

                    AvailableQuantity = Convert.ToInt32(
                        row["AvailableQuantity"])
                });
            }

            return items;
        }

        public static string GenerateNumber(string type)
        {
            string prefix = type == "Приход"
                ? "PR"
                : "RS";

            return prefix + "-" +
                DateTime.Now.ToString("yyyyMMddHHmmss") +
                "-" +
                Guid.NewGuid().ToString("N")
                    .Substring(0, 8).ToUpperInvariant();
        }

        public static int CreateInvoice(
            Invoice invoice,
            List<InvoiceItem> items)
        {
            ValidateInvoice(invoice, items);

            bool isIncome = invoice.Type == "Приход";

            using var connection = Db.GetConnection();

            connection.Open();

            using var transaction =
                connection.BeginTransaction();

            try
            {
                decimal discount = 0;

                if (isIncome)
                {
                    using var supplierCommand =
                        new SqlCommand(
                            @"SELECT COUNT(*)
                              FROM dbo.kp_Suppliers
                              WITH (HOLDLOCK)
                              WHERE Id = @Id",
                            connection,
                            transaction);

                    supplierCommand.Parameters.AddWithValue(
                        "@Id", invoice.SupplierId!.Value);

                    int count = Convert.ToInt32(
                        supplierCommand.ExecuteScalar());

                    if (count == 0)
                    {
                        throw new InvalidOperationException(
                            "Поставщик не найден.");
                    }
                }
                else
                {
                    using var customerCommand =
                        new SqlCommand(
                            @"SELECT Discount
                              FROM dbo.kp_Customers
                              WITH (HOLDLOCK)
                              WHERE Id = @Id",
                            connection,
                            transaction);

                    customerCommand.Parameters.AddWithValue(
                        "@Id", invoice.CustomerId!.Value);

                    object? result =
                        customerCommand.ExecuteScalar();

                    if (result == null ||
                        result == DBNull.Value)
                    {
                        throw new InvalidOperationException(
                            "Клиент не найден.");
                    }

                    discount = Convert.ToDecimal(result);

                    if (discount < 0 || discount > 100)
                    {
                        throw new InvalidOperationException(
                            "Некорректная скидка клиента.");
                    }
                }

                decimal total = 0;

                var preparedItems =
                    new List<InvoiceItem>();

                foreach (var item in items
                    .OrderBy(x => x.ProductId))
                {
                    using var productCommand =
                        new SqlCommand(
                            @"SELECT Name, Quantity, Price
                              FROM dbo.kp_Products
                              WITH (UPDLOCK, HOLDLOCK)
                              WHERE Id = @Id",
                            connection,
                            transaction);

                    productCommand.Parameters.AddWithValue(
                        "@Id", item.ProductId);

                    string productName;
                    int availableQuantity;
                    decimal productPrice;

                    using (var reader =
                        productCommand.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            throw new InvalidOperationException(
                                "Один из товаров не найден.");
                        }

                        productName = reader.GetString(0);

                        availableQuantity =
                            reader.GetInt32(1);

                        productPrice =
                            reader.GetDecimal(2);
                    }

                    if (!isIncome &&
                        item.Quantity > availableQuantity)
                    {
                        throw new InvalidOperationException(
                            $"Недостаточно товара «{productName}». " +
                            $"Доступно: {availableQuantity} шт.");
                    }

                    if (isIncome &&
                        (long)availableQuantity + item.Quantity
                        > int.MaxValue)
                    {
                        throw new InvalidOperationException(
                            "Превышено допустимое количество товара.");
                    }

                    decimal unitPrice = isIncome
                        ? item.UnitPrice
                        : Math.Round(
                            productPrice *
                            (100m - discount) / 100m,
                            2,
                            MidpointRounding.AwayFromZero);

                    if (unitPrice < 0 ||
                        unitPrice > 9999999999999999.99m)
                    {
                        throw new ArgumentException(
                            "Некорректная цена товара.");
                    }

                    var preparedItem = new InvoiceItem
                    {
                        ProductId = item.ProductId,

                        ProductName = productName,

                        Quantity = item.Quantity,

                        UnitPrice = unitPrice
                    };

                    preparedItems.Add(preparedItem);

                    total += preparedItem.Amount;
                }

                if (total > 9999999999999999.99m)
                {
                    throw new ArgumentException(
                        "Сумма накладной слишком большая.");
                }

                using var invoiceCommand =
                    new SqlCommand(
                        @"INSERT INTO dbo.kp_Invoices
                          (
                            Number,
                            Date,
                            Type,
                            SupplierId,
                            CustomerId,
                            Total
                          )
                          OUTPUT INSERTED.Id
                          VALUES
                          (
                            @Number,
                            @Date,
                            @Type,
                            @SupplierId,
                            @CustomerId,
                            @Total
                          )",
                        connection,
                        transaction);

                invoiceCommand.Parameters.Add(
                    "@Number", SqlDbType.NVarChar, 50)
                    .Value = invoice.Number.Trim();

                invoiceCommand.Parameters.Add(
                    "@Date", SqlDbType.Date)
                    .Value = invoice.Date.Date;

                invoiceCommand.Parameters.Add(
                    "@Type", SqlDbType.NVarChar, 10)
                    .Value = invoice.Type;

                invoiceCommand.Parameters.Add(
                    "@SupplierId", SqlDbType.Int)
                    .Value = isIncome
                    ? (object)invoice.SupplierId!.Value
                    : DBNull.Value;

                invoiceCommand.Parameters.Add(
                    "@CustomerId", SqlDbType.Int)
                    .Value = !isIncome
                    ? (object)invoice.CustomerId!.Value
                    : DBNull.Value;

                AddMoneyParameter(
                    invoiceCommand, "@Total", total);

                int invoiceId = Convert.ToInt32(
                    invoiceCommand.ExecuteScalar());

                foreach (var item in preparedItems)
                {
                    using var itemCommand =
                        new SqlCommand(
                            @"INSERT INTO dbo.kp_InvoiceItems
                              (
                                InvoiceId,
                                ProductId,
                                Quantity,
                                UnitPrice
                              )
                              VALUES
                              (
                                @InvoiceId,
                                @ProductId,
                                @Quantity,
                                @UnitPrice
                              )",
                            connection,
                            transaction);

                    itemCommand.Parameters.AddWithValue(
                        "@InvoiceId", invoiceId);

                    itemCommand.Parameters.AddWithValue(
                        "@ProductId", item.ProductId);

                    itemCommand.Parameters.AddWithValue(
                        "@Quantity", item.Quantity);

                    AddMoneyParameter(
                        itemCommand,
                        "@UnitPrice",
                        item.UnitPrice);

                    itemCommand.ExecuteNonQuery();

                    string updateSql = isIncome
                        ? @"UPDATE dbo.kp_Products
                            SET Quantity = Quantity + @Quantity
                            WHERE Id = @ProductId"
                        : @"UPDATE dbo.kp_Products
                            SET Quantity = Quantity - @Quantity
                            WHERE Id = @ProductId
                            AND Quantity >= @Quantity";

                    using var updateCommand =
                        new SqlCommand(
                            updateSql,
                            connection,
                            transaction);

                    updateCommand.Parameters.AddWithValue(
                        "@Quantity", item.Quantity);

                    updateCommand.Parameters.AddWithValue(
                        "@ProductId", item.ProductId);

                    int affected =
                        updateCommand.ExecuteNonQuery();

                    if (affected != 1)
                    {
                        throw new InvalidOperationException(
                            "Не удалось изменить остаток товара.");
                    }
                }

                transaction.Commit();

                invoice.Id = invoiceId;

                invoice.Total = total;

                return invoiceId;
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

        private static void AddMoneyParameter(
            SqlCommand command,
            string name,
            decimal value)
        {
            var parameter = command.Parameters.Add(
                name, SqlDbType.Decimal);

            parameter.Precision = 18;

            parameter.Scale = 2;

            parameter.Value = value;
        }

        private static void ValidateInvoice(
            Invoice invoice,
            List<InvoiceItem> items)
        {
            if (string.IsNullOrWhiteSpace(invoice.Number))
            {
                throw new ArgumentException(
                    "Введите номер накладной.");
            }

            if (invoice.Number.Trim().Length > 50)
            {
                throw new ArgumentException(
                    "Номер накладной слишком длинный.");
            }

            if (invoice.Type != "Приход" &&
                invoice.Type != "Расход")
            {
                throw new ArgumentException(
                    "Некорректный тип накладной.");
            }

            if (invoice.Type == "Приход" &&
                (invoice.SupplierId.GetValueOrDefault() <= 0 ||
                 invoice.CustomerId.HasValue))
            {
                throw new ArgumentException(
                    "Выберите поставщика.");
            }

            if (invoice.Type == "Расход" &&
                (invoice.CustomerId.GetValueOrDefault() <= 0 ||
                 invoice.SupplierId.HasValue))
            {
                throw new ArgumentException(
                    "Выберите клиента.");
            }

            if (items == null || items.Count == 0)
            {
                throw new ArgumentException(
                    "Добавьте хотя бы один товар.");
            }

            var productIds = new HashSet<int>();

            foreach (var item in items)
            {
                if (item.ProductId <= 0)
                {
                    throw new ArgumentException(
                        "Выберите товар.");
                }

                if (item.Quantity <= 0)
                {
                    throw new ArgumentException(
                        "Количество должно быть больше нуля.");
                }

                if (invoice.Type == "Приход" &&
                    (item.UnitPrice <= 0 ||
                     item.UnitPrice > 9999999999999999.99m ||
                     decimal.Round(item.UnitPrice, 2)
                        != item.UnitPrice))
                {
                    throw new ArgumentException(
                        "Введите корректную цену товара.");
                }

                if (!productIds.Add(item.ProductId))
                {
                    throw new ArgumentException(
                        "Один товар не должен повторяться в накладной.");
                }
            }
        }
    }
}