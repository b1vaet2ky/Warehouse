namespace WarehouseApi.Models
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

        public DateTime ShelfLifeUntil { get; set; }

        public decimal StockValue => Price * Quantity;
    }
}