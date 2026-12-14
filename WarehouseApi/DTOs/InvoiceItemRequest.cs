using System.ComponentModel.DataAnnotations;

namespace WarehouseApi.DTOs
{
    public class InvoiceItemRequest : IValidatableObject
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Выберите товар.")]
        public int ProductId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Количество должно быть больше нуля.")]
        public int Quantity { get; set; }

        public decimal? UnitPrice { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (UnitPrice.HasValue)
            {
                decimal price = UnitPrice.Value;

                if (price < 0 ||
                    price > 9999999999999999.99m)
                {
                    yield return new ValidationResult(
                        "Укажите корректную цену товара.",
                        new[] { nameof(UnitPrice) });
                }

                if (decimal.Round(price, 2) != price)
                {
                    yield return new ValidationResult(
                        "Цена должна содержать не более двух знаков после запятой.",
                        new[] { nameof(UnitPrice) });
                }
            }
        }
    }
}