using System;

namespace WarehouseApp.Models
{
    public class Invoice
    {
        public int Id { get; set; }

        public string Number { get; set; } = "";

        public DateTime Date { get; set; }
            = DateTime.Today;

        public string Type { get; set; } = "Приход";

        public int? SupplierId { get; set; }

        public int? CustomerId { get; set; }

        public string PartnerName { get; set; } = "";

        public decimal Total { get; set; }
    }
}