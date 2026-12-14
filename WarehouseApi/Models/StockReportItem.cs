using System;

namespace WarehouseApi.Models
{
    public class StockReportItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Article { get; set; } = string.Empty;

        public int CategoryId { get; set; }

        public string Category { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public int Quantity { get; set; }

        public DateTime ReceivedAt { get; set; }

        public DateTime ShelfLifeUntil { get; set; }

        public decimal StockValue { get; set; }

        public int DaysUntilExpiration { get; set; }

        public string StockStatus { get; set; } = string.Empty;
    }
}