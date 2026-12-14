namespace WarehouseApi.Models
{
    public class StockReportSummary
    {
        public int TotalProducts { get; set; }

        public long TotalQuantity { get; set; }

        public decimal TotalStockValue { get; set; }

        public int InStockProducts { get; set; }

        public int OutOfStockProducts { get; set; }

        public int ExpiredProducts { get; set; }

        public int ExpiringSoonProducts { get; set; }
    }
}