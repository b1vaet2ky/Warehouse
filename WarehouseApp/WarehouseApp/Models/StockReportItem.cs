using System;

namespace WarehouseApp.Models
{
    public class StockReportItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Article { get; set; } = "";

        public int CategoryId { get; set; }

        public string Category { get; set; } = "";

        public decimal Price { get; set; }

        public int Quantity { get; set; }

        public DateTime ReceivedAt { get; set; }

        public DateTime ShelfLifeUntil { get; set; }

        public decimal StockValue { get; set; }

        public int DaysUntilExpiration { get; set; }

        public string StockStatus { get; set; } = "";
    }
}