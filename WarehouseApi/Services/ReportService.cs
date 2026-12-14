using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.Data.SqlClient;
using WarehouseApi.Data;
using WarehouseApi.Models;

namespace WarehouseApi.Services
{
    public class ReportService
    {
        private readonly Db db;

        public ReportService(Db db)
        {
            this.db = db;
        }

        public List<StockReportItem> GetStockReport(
            string search = "",
            int categoryId = 0,
            string status = "")
        {
            search = (search ?? "").Trim();
            status = (status ?? "").Trim();

            if (search.Length > 200)
            {
                throw new ArgumentException(
                    "Поисковый запрос слишком длинный.");
            }

            if (categoryId < 0)
            {
                throw new ArgumentException(
                    "Некорректный идентификатор категории.");
            }

            string[] allowedStatuses =
            {
                "",
                "В наличии",
                "Нет в наличии",
                "Просрочен",
                "Истекает срок"
            };

            if (!allowedStatuses.Contains(status))
            {
                throw new ArgumentException(
                    "Некорректный статус товара.");
            }

            const string sql = @"
                SELECT
                    Id,
                    Name,
                    Article,
                    CategoryId,
                    Category,
                    Price,
                    Quantity,
                    ReceivedAt,
                    ShelfLifeUntil,
                    StockValue,
                    DaysUntilExpiration,
                    StockStatus
                FROM dbo.kp_StockReport
                WHERE
                    (
                        @Search = N''
                        OR CHARINDEX(@Search, Name) > 0
                        OR CHARINDEX(@Search, Article) > 0
                        OR CHARINDEX(@Search, Category) > 0
                    )
                    AND
                    (
                        @CategoryId = 0
                        OR CategoryId = @CategoryId
                    )
                    AND
                    (
                        @Status = N''
                        OR StockStatus = @Status
                    )
                ORDER BY Name, Id;";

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
                },

                new SqlParameter(
                    "@Status",
                    SqlDbType.NVarChar,
                    50)
                {
                    Value = status
                }
            );

            List<StockReportItem> items = new();

            foreach (DataRow row in table.Rows)
            {
                items.Add(new StockReportItem
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Name = Convert.ToString(
                        row["Name"]) ?? "",

                    Article = Convert.ToString(
                        row["Article"]) ?? "",

                    CategoryId = Convert.ToInt32(
                        row["CategoryId"]),

                    Category = Convert.ToString(
                        row["Category"]) ?? "",

                    Price = Convert.ToDecimal(
                        row["Price"]),

                    Quantity = Convert.ToInt32(
                        row["Quantity"]),

                    ReceivedAt = Convert.ToDateTime(
                        row["ReceivedAt"]),

                    ShelfLifeUntil = Convert.ToDateTime(
                        row["ShelfLifeUntil"]),

                    StockValue = Convert.ToDecimal(
                        row["StockValue"]),

                    DaysUntilExpiration = Convert.ToInt32(
                        row["DaysUntilExpiration"]),

                    StockStatus = Convert.ToString(
                        row["StockStatus"]) ?? ""
                });
            }

            return items;
        }

        public StockReportSummary GetSummary(
            string search = "",
            int categoryId = 0,
            string status = "")
        {
            List<StockReportItem> items =
                GetStockReport(
                    search,
                    categoryId,
                    status);

            return new StockReportSummary
            {
                TotalProducts = items.Count,

                TotalQuantity = items.Sum(
                    item => (long)item.Quantity),

                TotalStockValue = items.Sum(
                    item => item.StockValue),

                InStockProducts = items.Count(
                    item => item.StockStatus == "В наличии"),

                OutOfStockProducts = items.Count(
                    item => item.StockStatus == "Нет в наличии"),

                ExpiredProducts = items.Count(
                    item => item.StockStatus == "Просрочен"),

                ExpiringSoonProducts = items.Count(
                    item => item.StockStatus == "Истекает срок")
            };
        }

        public byte[] ExportToCsv(
            string search = "",
            int categoryId = 0,
            string status = "")
        {
            List<StockReportItem> items =
                GetStockReport(
                    search,
                    categoryId,
                    status);

            CultureInfo culture =
                CultureInfo.GetCultureInfo("ru-RU");

            StringBuilder csv = new();

            csv.AppendLine(
                "ID;" +
                "Наименование;" +
                "Артикул;" +
                "Категория;" +
                "Цена;" +
                "Количество;" +
                "Дата поступления;" +
                "Годен до;" +
                "Стоимость остатка;" +
                "Дней до окончания срока;" +
                "Статус");

            foreach (StockReportItem item in items)
            {
                string[] values =
                {
                    item.Id.ToString(culture),

                    EscapeCsv(item.Name),

                    EscapeCsv(item.Article),

                    EscapeCsv(item.Category),

                    item.Price.ToString("F2", culture),

                    item.Quantity.ToString(culture),

                    item.ReceivedAt.ToString(
                        "dd.MM.yyyy", culture),

                    item.ShelfLifeUntil.ToString(
                        "dd.MM.yyyy", culture),

                    item.StockValue.ToString(
                        "F2", culture),

                    item.DaysUntilExpiration.ToString(
                        culture),

                    EscapeCsv(item.StockStatus)
                };

                csv.AppendLine(
                    string.Join(";", values));
            }

            UTF8Encoding encoding = new(true);

            byte[] preamble = encoding.GetPreamble();

            byte[] content = encoding.GetBytes(
                csv.ToString());

            byte[] result =
                new byte[preamble.Length + content.Length];

            Buffer.BlockCopy(
                preamble,
                0,
                result,
                0,
                preamble.Length);

            Buffer.BlockCopy(
                content,
                0,
                result,
                preamble.Length,
                content.Length);

            return result;
        }

        private static string EscapeCsv(string value)
        {
            value ??= "";

            string trimmed = value.TrimStart();

            if (trimmed.Length > 0 &&
                "=+-@".Contains(trimmed[0]))
            {
                value = "'" + value;
            }
            else if (value.Length > 0 &&
                     (value[0] == '\t' ||
                      value[0] == '\r' ||
                      value[0] == '\n'))
            {
                value = "'" + value;
            }

            return "\"" +
                   value.Replace("\"", "\"\"") +
                   "\"";
        }
    }
}