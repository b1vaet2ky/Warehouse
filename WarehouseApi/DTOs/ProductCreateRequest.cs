using System.ComponentModel.DataAnnotations;

namespace WarehouseApi.DTOs
{
    public class ProductCreateRequest : IValidatableObject
    {
        [Required(ErrorMessage = "Введите наименование товара.")]
        [StringLength(200)]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Введите артикул товара.")]
        [StringLength(50)]
        public string Article { get; set; } = "";

        [Range(1, int.MaxValue,
            ErrorMessage = "Выберите категорию товара.")]
        public int CategoryId { get; set; }

        public decimal Price { get; set; }

        public DateTime ReceivedAt { get; set; }

        public DateTime ShelfLifeUntil { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                yield return new ValidationResult(
                    "Наименование товара не может быть пустым.",
                    new[] { nameof(Name) });
            }

            if (string.IsNullOrWhiteSpace(Article))
            {
                yield return new ValidationResult(
                    "Артикул товара не может быть пустым.",
                    new[] { nameof(Article) });
            }

            if (Price < 0.01m ||
                Price > 9999999999999999.99m)
            {
                yield return new ValidationResult(
                    "Укажите корректную цену товара.",
                    new[] { nameof(Price) });
            }

            if (decimal.Round(Price, 2) != Price)
            {
                yield return new ValidationResult(
                    "Цена должна содержать не более двух знаков после запятой.",
                    new[] { nameof(Price) });
            }

            if (ReceivedAt == default)
            {
                yield return new ValidationResult(
                    "Укажите дату поступления товара.",
                    new[] { nameof(ReceivedAt) });
            }

            if (ShelfLifeUntil == default)
            {
                yield return new ValidationResult(
                    "Укажите срок годности товара.",
                    new[] { nameof(ShelfLifeUntil) });
            }

            if (ShelfLifeUntil.Date < ReceivedAt.Date)
            {
                yield return new ValidationResult(
                    "Срок годности не может быть раньше даты поступления.",
                    new[] { nameof(ShelfLifeUntil) });
            }
        }
    }
}