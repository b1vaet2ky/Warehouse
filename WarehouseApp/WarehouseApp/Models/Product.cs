using System;

namespace WarehouseApp.Models
{
    public class Product
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Article { get; set; } = "";

        public int CategoryId { get; set; }

        public string CategoryName { get; set; } = "";

        public decimal Price { get; set; }

        public int Quantity { get; set; }

        public DateTime ReceivedAt { get; set; }
            = DateTime.Today;

        public DateTime ShelfLifeUntil { get; set; }
            = DateTime.Today.AddYears(1);

        public decimal StockValue => Price * Quantity;
    }
}