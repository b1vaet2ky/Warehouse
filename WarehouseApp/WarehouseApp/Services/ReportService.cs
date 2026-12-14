using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Data.SqlClient;
using WarehouseApp.Data;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public static class ReportService
    {
        public static List<StockReportItem> GetStockReport(
            string search = "",
            int categoryId = 0,
            string status = "")
        {
            var items = new List<StockReportItem>();

            DataTable table = Db.Query(
                @"SELECT *
                  FROM dbo.kp_StockReport
                  WHERE
                    (
                        @Search = N''
                        OR Name LIKE N'%' + @Search + N'%'
                        OR Article LIKE N'%' + @Search + N'%'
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
                  ORDER BY Name",

                new SqlParameter(
                    "@Search", search.Trim()),

                new SqlParameter(
                    "@CategoryId", categoryId),

                new SqlParameter(
                    "@Status", status));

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

        public static void ExportToCsv(
            List<StockReportItem> items,
            string filePath)
        {
            var culture =
                CultureInfo.GetCultureInfo("ru-RU");

            var builder = new StringBuilder();

            builder.AppendLine(
                "ID;Наименование;Артикул;Категория;" +
                "Цена;Количество;Дата поступления;" +
                "Срок хранения;Стоимость остатка;" +
                "Дней до окончания срока;Состояние");

            foreach (var item in items)
            {
                builder.AppendLine(string.Join(";",
                    item.Id.ToString(),

                    EscapeCsv(item.Name),

                    EscapeCsv(item.Article),

                    EscapeCsv(item.Category),

                    item.Price.ToString("0.00", culture),

                    item.Quantity.ToString(),

                    item.ReceivedAt.ToString("dd.MM.yyyy"),

                    item.ShelfLifeUntil.ToString("dd.MM.yyyy"),

                    item.StockValue.ToString("0.00", culture),

                    item.DaysUntilExpiration.ToString(),

                    EscapeCsv(item.StockStatus)
                ));
            }

            File.WriteAllText(
                filePath,
                builder.ToString(),
                new UTF8Encoding(true));
        }

        private static string EscapeCsv(string value)
        {
            string trimmed = value.TrimStart();

            if (trimmed.Length > 0 &&
                "=+-@".Contains(trimmed[0]))
            {
                value = "'" + value;
            }

            return "\"" +
                value.Replace("\"", "\"\"") +
                "\"";
        }
    }
}