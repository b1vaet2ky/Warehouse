using System.ComponentModel.DataAnnotations;

namespace WarehouseApi.DTOs
{
    public class InvoiceCreateRequest : IValidatableObject
    {
        [Required(ErrorMessage = "Укажите тип накладной.")]
        [StringLength(10)]
        public string Type { get; set; } = "";

        public DateTime Date { get; set; }

        public int? SupplierId { get; set; }

        public int? CustomerId { get; set; }

        [Required(ErrorMessage = "Добавьте товары в накладную.")]
        public List<InvoiceItemRequest> Items { get; set; }
            = new List<InvoiceItemRequest>();

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {

            if (Type != "Приход" && Type != "Расход")
            {
                yield return new ValidationResult(
                    "Тип накладной должен быть Приход или Расход.",
                    new[] { nameof(Type) });
            }


            if (Date == default)
            {
                yield return new ValidationResult(
                    "Укажите дату накладной.",
                    new[] { nameof(Date) });
            }


            if (Type == "Приход")
            {
                if (!SupplierId.HasValue ||
                    SupplierId.Value <= 0)
                {
                    yield return new ValidationResult(
                        "Для приходной накладной выберите поставщика.",
                        new[] { nameof(SupplierId) });
                }

                if (CustomerId.HasValue)
                {
                    yield return new ValidationResult(
                        "В приходной накладной покупатель не указывается.",
                        new[] { nameof(CustomerId) });
                }
            }

            if (Type == "Расход")
            {
                if (!CustomerId.HasValue ||
                    CustomerId.Value <= 0)
                {
                    yield return new ValidationResult(
                        "Для расходной накладной выберите покупателя.",
                        new[] { nameof(CustomerId) });
                }

                if (SupplierId.HasValue)
                {
                    yield return new ValidationResult(
                        "В расходной накладной поставщик не указывается.",
                        new[] { nameof(SupplierId) });
                }
            }


            if (Items == null || Items.Count == 0)
            {
                yield return new ValidationResult(
                    "Накладная должна содержать хотя бы один товар.",
                    new[] { nameof(Items) });

                yield break;
            }


            var productIds = new HashSet<int>();

            for (int i = 0; i < Items.Count; i++)
            {
                InvoiceItemRequest item = Items[i];

                if (item == null)
                {
                    yield return new ValidationResult(
                        "Товарная позиция не может быть пустой.",
                        new[] { $"Items[{i}]" });

                    continue;
                }

                if (!productIds.Add(item.ProductId))
                {
                    yield return new ValidationResult(
                        "Один товар не может повторяться в накладной.",
                        new[] { $"Items[{i}].ProductId" });
                }

                if (Type == "Приход")
                {
                    if (!item.UnitPrice.HasValue ||
                        item.UnitPrice.Value <= 0)
                    {
                        yield return new ValidationResult(
                            "Цена приходного товара должна быть больше нуля.",
                            new[] { $"Items[{i}].UnitPrice" });
                    }
                }

                if (Type == "Расход" &&
                    item.UnitPrice.HasValue)
                {
                    yield return new ValidationResult(
                        "Цена расходного товара рассчитывается сервером.",
                        new[] { $"Items[{i}].UnitPrice" });
                }
            }
        }
    }
}