using System;
using System.Globalization;
using System.Windows;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class ProductEditWindow : Window
    {
        private readonly Product? editingProduct;

        private readonly User? currentUser;

        private readonly CultureInfo culture =
            CultureInfo.GetCultureInfo("ru-RU");


        public ProductEditWindow()
        {
            InitializeComponent();

            LoadCategories();

            QuantityBox.Text = "0";

            ReceivedDatePicker.SelectedDate =
                DateTime.Today;

            ShelfLifeDatePicker.SelectedDate =
                DateTime.Today.AddYears(1);
        }


        public ProductEditWindow(Product product)
            : this()
        {
            editingProduct = product;

            TitleText.Text = "Редактирование товара";

            NameBox.Text = product.Name;

            ArticleBox.Text = product.Article;

            CategoryBox.SelectedValue =
                product.CategoryId;

            PriceBox.Text =
                product.Price.ToString("0.00", culture);

            QuantityBox.Text =
                product.Quantity.ToString();

            ReceivedDatePicker.SelectedDate =
                product.ReceivedAt;

            ShelfLifeDatePicker.SelectedDate =
                product.ShelfLifeUntil;
        }


        public ProductEditWindow(User actor)
            : this()
        {
            currentUser = actor;
        }


        public ProductEditWindow(
            User actor, Product product)
            : this(product)
        {
            currentUser = actor;
        }


        private void LoadCategories()
        {
            CategoryBox.ItemsSource =
                ProductService.GetCategories();

            if (CategoryBox.Items.Count > 0)
                CategoryBox.SelectedIndex = 0;
        }


        private void Save_Click(
            object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            try
            {
                if (currentUser == null)
                {
                    throw new UnauthorizedAccessException(
                        "Не определен текущий пользователь.");
                }

                AccessService.EnsureActive(currentUser);

                string name = NameBox.Text.Trim();

                string article = ArticleBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException(
                        "Введите наименование товара.");
                }

                if (string.IsNullOrWhiteSpace(article))
                {
                    throw new ArgumentException(
                        "Введите артикул товара.");
                }

                if (CategoryBox.SelectedValue
                    is not int categoryId)
                {
                    throw new ArgumentException(
                        "Выберите категорию товара.");
                }

                string priceText =
                    PriceBox.Text.Trim().Replace(',', '.');

                if (!decimal.TryParse(
                    priceText,
                    NumberStyles.AllowDecimalPoint |
                    NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture,
                    out decimal price)
                    || price <= 0)
                {
                    throw new ArgumentException(
                        "Введите корректную цену больше нуля.");
                }

                if (decimal.Round(price, 2) != price)
                {
                    throw new ArgumentException(
                        "Цена должна содержать не более " +
                        "двух знаков после запятой.");
                }

                if (!ReceivedDatePicker.SelectedDate.HasValue)
                {
                    throw new ArgumentException(
                        "Укажите дату поступления.");
                }

                if (!ShelfLifeDatePicker.SelectedDate.HasValue)
                {
                    throw new ArgumentException(
                        "Укажите срок хранения.");
                }

                DateTime receivedAt =
                    ReceivedDatePicker.SelectedDate.Value.Date;

                DateTime shelfLifeUntil =
                    ShelfLifeDatePicker.SelectedDate.Value.Date;

                if (shelfLifeUntil < receivedAt)
                {
                    throw new ArgumentException(
                        "Срок хранения не может быть раньше " +
                        "даты поступления.");
                }

                var product = new Product
                {
                    Id = editingProduct?.Id ?? 0,

                    Name = name,

                    Article = article,

                    CategoryId = categoryId,

                    Price = price,

                    Quantity =
                        editingProduct?.Quantity ?? 0,

                    ReceivedAt = receivedAt,

                    ShelfLifeUntil = shelfLifeUntil
                };

                AccessService.EnsureActive(currentUser);

                if (editingProduct == null)
                {
                    ProductService.AddProduct(product);
                }
                else
                {
                    ProductService.UpdateProduct(product);
                }

                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
            }
        }
    }
}