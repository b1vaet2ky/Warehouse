using System.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using WarehouseApi.Data;
using WarehouseApi.DTOs;
using WarehouseApi.Models;

namespace WarehouseApi.Services
{
    public class InvoiceService
    {
        private readonly Db db;

        private const decimal MaxMoney =
            9999999999999999.99m;

        public InvoiceService(Db db)
        {
            this.db = db;
        }


        public List<Invoice> GetInvoices(
            string search = "",
            string type = "")
        {
            search = search.Trim();
            type = type.Trim();

            const string sql = @"
                SELECT
                    i.Id,
                    i.Number,
                    i.Date,
                    i.Type,
                    i.SupplierId,
                    i.CustomerId,
                    COALESCE(
                        s.Name,
                        c.Name,
                        N'') AS PartnerName,
                    i.Total
                FROM dbo.kp_Invoices i
                LEFT JOIN dbo.kp_Suppliers s
                    ON i.SupplierId = s.Id
                LEFT JOIN dbo.kp_Customers c
                    ON i.CustomerId = c.Id
                WHERE
                    (
                        @Search = N''
                        OR CHARINDEX(
                            @Search, i.Number) > 0
                        OR CHARINDEX(
                            @Search, s.Name) > 0
                        OR CHARINDEX(
                            @Search, c.Name) > 0
                    )
                    AND
                    (
                        @Type = N''
                        OR i.Type = @Type
                    )
                ORDER BY i.Date DESC, i.Id DESC";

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
                    "@Type",
                    SqlDbType.NVarChar,
                    10)
                {
                    Value = type
                });

            var invoices = new List<Invoice>();

            foreach (DataRow row in table.Rows)
            {
                invoices.Add(MapInvoice(row));
            }

            return invoices;
        }


        public Invoice? GetInvoiceById(int id)
        {
            const string sql = @"
                SELECT
                    i.Id,
                    i.Number,
                    i.Date,
                    i.Type,
                    i.SupplierId,
                    i.CustomerId,
                    COALESCE(
                        s.Name,
                        c.Name,
                        N'') AS PartnerName,
                    i.Total
                FROM dbo.kp_Invoices i
                LEFT JOIN dbo.kp_Suppliers s
                    ON i.SupplierId = s.Id
                LEFT JOIN dbo.kp_Customers c
                    ON i.CustomerId = c.Id
                WHERE i.Id = @Id";

            DataTable table = db.Query(
                sql,

                new SqlParameter(
                    "@Id",
                    SqlDbType.Int)
                {
                    Value = id
                });

            if (table.Rows.Count == 0)
            {
                return null;
            }

            return MapInvoice(table.Rows[0]);
        }


        public List<InvoiceItem> GetInvoiceItems(
            int invoiceId)
        {
            const string sql = @"
                SELECT
                    ii.Id,
                    ii.InvoiceId,
                    ii.ProductId,
                    p.Name AS ProductName,
                    p.Article,
                    ii.Quantity,
                    ii.UnitPrice
                FROM dbo.kp_InvoiceItems ii
                INNER JOIN dbo.kp_Products p
                    ON ii.ProductId = p.Id
                WHERE ii.InvoiceId = @InvoiceId
                ORDER BY ii.Id";

            DataTable table = db.Query(
                sql,

                new SqlParameter(
                    "@InvoiceId",
                    SqlDbType.Int)
                {
                    Value = invoiceId
                });

            var items = new List<InvoiceItem>();

            foreach (DataRow row in table.Rows)
            {
                items.Add(new InvoiceItem
                {
                    Id =
                        Convert.ToInt32(row["Id"]),

                    InvoiceId =
                        Convert.ToInt32(
                            row["InvoiceId"]),

                    ProductId =
                        Convert.ToInt32(
                            row["ProductId"]),

                    ProductName =
                        Convert.ToString(
                            row["ProductName"]) ?? "",

                    Article =
                        Convert.ToString(
                            row["Article"]) ?? "",

                    Quantity =
                        Convert.ToInt32(
                            row["Quantity"]),

                    UnitPrice =
                        Convert.ToDecimal(
                            row["UnitPrice"])
                });
            }

            return items;
        }


        public List<Supplier> GetSuppliers()
        {
            const string sql = @"
                SELECT
                    Id,
                    Name,
                    LegalAddress,
                    Phone,
                    Director
                FROM dbo.kp_Suppliers
                ORDER BY Name";

            DataTable table = db.Query(sql);

            var suppliers = new List<Supplier>();

            foreach (DataRow row in table.Rows)
            {
                suppliers.Add(new Supplier
                {
                    Id =
                        Convert.ToInt32(row["Id"]),

                    Name =
                        Convert.ToString(
                            row["Name"]) ?? "",

                    LegalAddress =
                        GetNullableString(
                            row, "LegalAddress"),

                    Phone =
                        GetNullableString(
                            row, "Phone"),

                    Director =
                        GetNullableString(
                            row, "Director")
                });
            }

            return suppliers;
        }


        public List<Customer> GetCustomers()
        {
            const string sql = @"
                SELECT
                    Id,
                    Name,
                    Address,
                    Phone,
                    Director,
                    Discount
                FROM dbo.kp_Customers
                ORDER BY Name";

            DataTable table = db.Query(sql);

            var customers = new List<Customer>();

            foreach (DataRow row in table.Rows)
            {
                customers.Add(new Customer
                {
                    Id =
                        Convert.ToInt32(row["Id"]),

                    Name =
                        Convert.ToString(
                            row["Name"]) ?? "",

                    Address =
                        GetNullableString(
                            row, "Address"),

                    Phone =
                        GetNullableString(
                            row, "Phone"),

                    Director =
                        GetNullableString(
                            row, "Director"),

                    Discount =
                        Convert.ToDecimal(
                            row["Discount"])
                });
            }

            return customers;
        }


        public string GenerateNumber(string type)
        {
            string prefix =
                type == "Приход" ? "PR" : "RS";

            string datePart =
                DateTime.Now.ToString(
                    "yyyyMMddHHmmss",
                    System.Globalization.CultureInfo
                        .InvariantCulture);

            string randomPart =
                Guid.NewGuid()
                    .ToString("N")
                    .Substring(0, 8)
                    .ToUpperInvariant();

            return
                $"{prefix}-{datePart}-{randomPart}";
        }


        public int CreateInvoice(
            InvoiceCreateRequest request)
        {
            ValidateRequest(request);

            bool isIncoming =
                request.Type == "Приход";

            string invoiceNumber =
                GenerateNumber(request.Type);

            using SqlConnection connection =
                db.GetConnection();

            connection.Open();

            using SqlTransaction transaction =
                connection.BeginTransaction(
                    IsolationLevel.ReadCommitted);

            try
            {
                decimal discount = 0m;

                if (isIncoming)
                {
                    ValidateSupplier(
                        connection,
                        transaction,
                        request.SupplierId!.Value);
                }
                else
                {
                    discount = GetCustomerDiscount(
                        connection,
                        transaction,
                        request.CustomerId!.Value);
                }


                var preparedItems =
                    new List<InvoiceItem>();

                decimal total = 0m;


                foreach (InvoiceItemRequest item
                    in request.Items.OrderBy(
                        x => x.ProductId))
                {
                    const string productSql = @"
                        SELECT
                            Id,
                            Name,
                            Article,
                            Price,
                            Quantity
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
                        SqlDbType.Int).Value =
                            item.ProductId;

                    string productName;
                    string article;
                    decimal productPrice;
                    int availableQuantity;

                    using (SqlDataReader reader =
                        productCommand.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            throw new ArgumentException(
                                $"Товар с ID " +
                                $"{item.ProductId} не найден.");
                        }

                        productName =
                            Convert.ToString(
                                reader["Name"]) ?? "";

                        article =
                            Convert.ToString(
                                reader["Article"]) ?? "";

                        productPrice =
                            Convert.ToDecimal(
                                reader["Price"]);

                        availableQuantity =
                            Convert.ToInt32(
                                reader["Quantity"]);
                    }


                    if (!isIncoming &&
                        item.Quantity > availableQuantity)
                    {
                        throw new InvalidOperationException(
                            $"Недостаточно товара " +
                            $"«{productName}». " +
                            $"Доступно: " +
                            $"{availableQuantity} шт. " +
                            $"Запрошено: " +
                            $"{item.Quantity} шт.");
                    }


                    if (isIncoming &&
                        (long)availableQuantity +
                        item.Quantity > int.MaxValue)
                    {
                        throw new InvalidOperationException(
                            $"Превышено допустимое " +
                            $"количество товара " +
                            $"«{productName}».");
                    }


                    decimal unitPrice;

                    if (isIncoming)
                    {
                        unitPrice =
                            item.UnitPrice!.Value;
                    }
                    else
                    {
                        unitPrice = Math.Round(
                            productPrice *
                            (100m - discount) / 100m,
                            2,
                            MidpointRounding
                                .AwayFromZero);
                    }

                    if (unitPrice < 0 ||
                        unitPrice > MaxMoney)
                    {
                        throw new ArgumentException(
                            "Некорректная цена товара.");
                    }


                    decimal amount =
                        unitPrice * item.Quantity;

                    if (amount > MaxMoney)
                    {
                        throw new ArgumentException(
                            "Сумма товарной позиции " +
                            "превышает допустимое значение.");
                    }

                    total += amount;

                    if (total > MaxMoney)
                    {
                        throw new ArgumentException(
                            "Итоговая сумма накладной " +
                            "превышает допустимое значение.");
                    }

                    preparedItems.Add(
                        new InvoiceItem
                        {
                            ProductId =
                                item.ProductId,

                            ProductName =
                                productName,

                            Article =
                                article,

                            Quantity =
                                item.Quantity,

                            UnitPrice =
                                unitPrice
                        });
                }


                const string invoiceSql = @"
                    INSERT INTO dbo.kp_Invoices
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
                    )";

                using SqlCommand invoiceCommand =
                    new SqlCommand(
                        invoiceSql,
                        connection,
                        transaction);

                invoiceCommand.Parameters.Add(
                    "@Number",
                    SqlDbType.NVarChar,
                    50).Value = invoiceNumber;

                invoiceCommand.Parameters.Add(
                    "@Date",
                    SqlDbType.Date).Value =
                        request.Date.Date;

                invoiceCommand.Parameters.Add(
                    "@Type",
                    SqlDbType.NVarChar,
                    10).Value = request.Type;

                invoiceCommand.Parameters.Add(
                    "@SupplierId",
                    SqlDbType.Int).Value =
                        (object?)request.SupplierId
                        ?? DBNull.Value;

                invoiceCommand.Parameters.Add(
                    "@CustomerId",
                    SqlDbType.Int).Value =
                        (object?)request.CustomerId
                        ?? DBNull.Value;

                AddMoneyParameter(
                    invoiceCommand,
                    "@Total",
                    total);

                object? invoiceResult =
                    invoiceCommand.ExecuteScalar();

                if (invoiceResult == null ||
                    invoiceResult == DBNull.Value)
                {
                    throw new InvalidOperationException(
                        "Не удалось создать накладную.");
                }

                int invoiceId =
                    Convert.ToInt32(invoiceResult);


                foreach (InvoiceItem item
                    in preparedItems)
                {
                    const string itemSql = @"
                        INSERT INTO dbo.kp_InvoiceItems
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
                        )";

                    using SqlCommand itemCommand =
                        new SqlCommand(
                            itemSql,
                            connection,
                            transaction);

                    itemCommand.Parameters.Add(
                        "@InvoiceId",
                        SqlDbType.Int).Value =
                            invoiceId;

                    itemCommand.Parameters.Add(
                        "@ProductId",
                        SqlDbType.Int).Value =
                            item.ProductId;

                    itemCommand.Parameters.Add(
                        "@Quantity",
                        SqlDbType.Int).Value =
                            item.Quantity;

                    AddMoneyParameter(
                        itemCommand,
                        "@UnitPrice",
                        item.UnitPrice);

                    itemCommand.ExecuteNonQuery();


                    string updateSql;

                    if (isIncoming)
                    {
                        updateSql = @"
                            UPDATE dbo.kp_Products
                            SET Quantity =
                                Quantity + @Quantity
                            WHERE Id = @ProductId
                              AND Quantity <=
                                  2147483647 - @Quantity";
                    }
                    else
                    {
                        updateSql = @"
                            UPDATE dbo.kp_Products
                            SET Quantity =
                                Quantity - @Quantity
                            WHERE Id = @ProductId
                              AND Quantity >= @Quantity";
                    }

                    using SqlCommand updateCommand =
                        new SqlCommand(
                            updateSql,
                            connection,
                            transaction);

                    updateCommand.Parameters.Add(
                        "@ProductId",
                        SqlDbType.Int).Value =
                            item.ProductId;

                    updateCommand.Parameters.Add(
                        "@Quantity",
                        SqlDbType.Int).Value =
                            item.Quantity;

                    int affected =
                        updateCommand.ExecuteNonQuery();

                    if (affected != 1)
                    {
                        throw new InvalidOperationException(
                            $"Не удалось изменить " +
                            $"остаток товара " +
                            $"«{item.ProductName}».");
                    }
                }

                

                transaction.Commit();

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


        private static void ValidateSupplier(
            SqlConnection connection,
            SqlTransaction transaction,
            int supplierId)
        {
            const string sql = @"
                SELECT Id
                FROM dbo.kp_Suppliers
                    WITH (HOLDLOCK)
                WHERE Id = @Id";

            using SqlCommand command =
                new SqlCommand(
                    sql,
                    connection,
                    transaction);

            command.Parameters.Add(
                "@Id",
                SqlDbType.Int).Value =
                    supplierId;

            object? result =
                command.ExecuteScalar();

            if (result == null ||
                result == DBNull.Value)
            {
                throw new ArgumentException(
                    "Выбранный поставщик не существует.");
            }
        }


        private static decimal GetCustomerDiscount(
            SqlConnection connection,
            SqlTransaction transaction,
            int customerId)
        {
            const string sql = @"
                SELECT Discount
                FROM dbo.kp_Customers
                    WITH (HOLDLOCK)
                WHERE Id = @Id";

            using SqlCommand command =
                new SqlCommand(
                    sql,
                    connection,
                    transaction);

            command.Parameters.Add(
                "@Id",
                SqlDbType.Int).Value =
                    customerId;

            object? result =
                command.ExecuteScalar();

            if (result == null ||
                result == DBNull.Value)
            {
                throw new ArgumentException(
                    "Выбранный покупатель не существует.");
            }

            decimal discount =
                Convert.ToDecimal(result);

            if (discount < 0 ||
                discount > 100)
            {
                throw new InvalidOperationException(
                    "Некорректная скидка покупателя.");
            }

            return discount;
        }


        private static void ValidateRequest(
            InvoiceCreateRequest request)
        {
            var results =
                new List<ValidationResult>();

            bool valid =
                Validator.TryValidateObject(
                    request,
                    new ValidationContext(request),
                    results,
                    true);

            if (!valid)
            {
                throw new ArgumentException(
                    string.Join(
                        " ",
                        results.Select(
                            x => x.ErrorMessage)));
            }

            if (request.Items == null ||
                request.Items.Count == 0)
            {
                throw new ArgumentException(
                    "Добавьте товары в накладную.");
            }

            foreach (InvoiceItemRequest item
                in request.Items)
            {
                if (item == null)
                {
                    throw new ArgumentException(
                        "Товарная позиция не заполнена.");
                }

                var itemResults =
                    new List<ValidationResult>();

                bool itemValid =
                    Validator.TryValidateObject(
                        item,
                        new ValidationContext(item),
                        itemResults,
                        true);

                if (!itemValid)
                {
                    throw new ArgumentException(
                        string.Join(
                            " ",
                            itemResults.Select(
                                x => x.ErrorMessage)));
                }
            }
        }


        private static void AddMoneyParameter(
            SqlCommand command,
            string name,
            decimal value)
        {
            SqlParameter parameter =
                command.Parameters.Add(
                    name,
                    SqlDbType.Decimal);

            parameter.Precision = 18;

            parameter.Scale = 2;

            parameter.Value = value;
        }


        private static string? GetNullableString(
            DataRow row,
            string column)
        {
            return row.IsNull(column)
                ? null
                : Convert.ToString(row[column]);
        }

        private static Invoice MapInvoice(DataRow row)
        {
            return new Invoice
            {
                Id =
                    Convert.ToInt32(row["Id"]),

                Number =
                    Convert.ToString(
                        row["Number"]) ?? "",

                Date =
                    Convert.ToDateTime(row["Date"]),

                Type =
                    Convert.ToString(
                        row["Type"]) ?? "",

                SupplierId =
                    row.IsNull("SupplierId")
                        ? null
                        : Convert.ToInt32(
                            row["SupplierId"]),

                CustomerId =
                    row.IsNull("CustomerId")
                        ? null
                        : Convert.ToInt32(
                            row["CustomerId"]),

                PartnerName =
                    Convert.ToString(
                        row["PartnerName"]) ?? "",

                Total =
                    Convert.ToDecimal(row["Total"])
            };
        }
    }
}