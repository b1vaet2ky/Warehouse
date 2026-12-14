namespace WarehouseApi.Models
{
    public class Invoice
    {
        public int Id { get; set; }

        public string Number { get; set; } = "";

        public DateTime Date { get; set; }

        public string Type { get; set; } = "";

        public int? SupplierId { get; set; }

        public int? CustomerId { get; set; }

        public string PartnerName { get; set; } = "";

        public decimal Total { get; set; }
    }
}