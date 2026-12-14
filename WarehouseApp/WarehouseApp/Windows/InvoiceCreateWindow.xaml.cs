using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class InvoiceCreateWindow : Window
    {
        private readonly ObservableCollection<InvoiceItem> items
            = new ObservableCollection<InvoiceItem>();

        private readonly CultureInfo culture =
            CultureInfo.GetCultureInfo("ru-RU");

        private bool isInitialized;

        private bool IsIncome =>
            TypeBox.SelectedIndex == 0;

        private decimal CurrentDiscount =>
            PartnerBox.SelectedItem is Customer customer
            && !IsIncome
                ? customer.Discount
                : 0m;

        public InvoiceCreateWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            try
            {
                SessionService.EnsureActive();

                InvoiceDate.SelectedDate = DateTime.Today;

                ProductBox.ItemsSource =
                    ProductService.GetProducts("", 0);

                ItemsGrid.ItemsSource = items;

                TypeBox.SelectedIndex = 0;

                isInitialized = true;

                LoadPartners();

                UpdateTotal();
            }
            catch (UnauthorizedAccessException ex)
            {
                DenyAccess(ex.Message);
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;

                SaveButton.IsEnabled = false;
            }
        }

        private void LoadPartners()
        {
            SessionService.EnsureActive();

            items.Clear();

            if (IsIncome)
            {
                PartnerLabel.Text = "Поставщик";

                PartnerBox.ItemsSource =
                    SupplierService.GetSuppliers();

                NumberBox.Text =
                    InvoiceService.GenerateNumber("Приход");
            }
            else
            {
                PartnerLabel.Text = "Клиент";

                PartnerBox.ItemsSource =
                    CustomerService.GetCustomers();

                NumberBox.Text =
                    InvoiceService.GenerateNumber("Расход");
            }

            PartnerBox.SelectedIndex = -1;

            PriceBox.IsReadOnly = !IsIncome;

            UpdateProductInfo();

            UpdateTotal();
        }

        private void TypeBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (!isInitialized)
                return;

            try
            {
                LoadPartners();

                ErrorText.Text = "";
            }
            catch (UnauthorizedAccessException ex)
            {
                DenyAccess(ex.Message);
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
            }
        }

        private void PartnerBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (!isInitialized)
                return;

            if (!IsIncome)
                items.Clear();

            UpdateProductInfo();

            UpdateTotal();
        }

        private void ProductBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (isInitialized)
                UpdateProductInfo();
        }

        private decimal GetSalePrice(Product product)
        {
            return Math.Round(
                product.Price *
                (100m - CurrentDiscount) / 100m,
                2,
                MidpointRounding.AwayFromZero);
        }

        private void UpdateProductInfo()
        {
            if (ProductBox.SelectedItem is not Product product)
            {
                StockText.Text = "Выберите товар";

                PriceBox.Clear();

                return;
            }

            StockText.Text =
                $"Артикул: {product.Article} | " +
                $"Остаток на складе: {product.Quantity} шт.";

            decimal price = IsIncome
                ? product.Price
                : GetSalePrice(product);

            PriceBox.Text = price.ToString("0.00", culture);
        }

        private void AddItem_Click(
            object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            try
            {
                SessionService.EnsureActive();

                if (PartnerBox.SelectedValue is not int)
                {
                    throw new ArgumentException(
                        "Сначала выберите поставщика или клиента.");
                }

                if (ProductBox.SelectedItem is not Product product)
                {
                    throw new ArgumentException(
                        "Выберите товар.");
                }

                if (!int.TryParse(
                    QuantityBox.Text, out int quantity)
                    || quantity <= 0)
                {
                    throw new ArgumentException(
                        "Введите количество больше нуля.");
                }

                if (!IsIncome && quantity > product.Quantity)
                {
                    throw new ArgumentException(
                        $"Недостаточно товара. " +
                        $"Доступно: {product.Quantity} шт.");
                }

                if (items.Any(x => x.ProductId == product.Id))
                {
                    throw new ArgumentException(
                        "Этот товар уже добавлен в накладную.");
                }

                decimal price;

                if (IsIncome)
                {
                    string priceText =
                        PriceBox.Text.Trim().Replace(',', '.');

                    if (!decimal.TryParse(
                        priceText,
                        NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture,
                        out price)
                        || price <= 0
                        || price > 9999999999999999.99m
                        || decimal.Round(price, 2) != price)
                    {
                        throw new ArgumentException(
                            "Введите корректную цену товара.");
                    }
                }
                else
                {
                    price = GetSalePrice(product);
                }

                items.Add(new InvoiceItem
                {
                    ProductId = product.Id,

                    ProductName = product.Name,

                    Article = product.Article,

                    Quantity = quantity,

                    UnitPrice = price,

                    AvailableQuantity = product.Quantity
                });

                QuantityBox.Text = "1";

                UpdateTotal();
            }
            catch (UnauthorizedAccessException ex)
            {
                DenyAccess(ex.Message);
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
            }
        }

        private void RemoveItem_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                SessionService.EnsureActive();

                if (ItemsGrid.SelectedItem is InvoiceItem item)
                {
                    items.Remove(item);

                    UpdateTotal();

                    ErrorText.Text = "";
                }
                else
                {
                    ErrorText.Text =
                        "Выберите позицию для удаления.";
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                DenyAccess(ex.Message);
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
            }
        }

        private void UpdateTotal()
        {
            decimal total = items.Sum(x => x.Amount);

            TotalText.Text =
                $"Итого: {total.ToString("N2", culture)} ₽";

            DiscountText.Text = IsIncome
                ? "Приходная накладная"
                : $"Скидка клиента: {CurrentDiscount}%";
        }

        private void Save_Click(
            object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            try
            {
                SessionService.EnsureActive();

                if (PartnerBox.SelectedValue is not int partnerId)
                {
                    throw new ArgumentException(
                        "Выберите поставщика или клиента.");
                }

                if (!InvoiceDate.SelectedDate.HasValue)
                {
                    throw new ArgumentException(
                        "Укажите дату накладной.");
                }

                if (items.Count == 0)
                {
                    throw new ArgumentException(
                        "Добавьте хотя бы один товар.");
                }

                var invoice = new Invoice
                {
                    Number = NumberBox.Text.Trim(),

                    Date = InvoiceDate.SelectedDate.Value,

                    Type = IsIncome ? "Приход" : "Расход",

                    SupplierId = IsIncome
                        ? partnerId
                        : (int?)null,

                    CustomerId = IsIncome
                        ? (int?)null
                        : partnerId
                };

                var result = MessageBox.Show(
                    "Оформить накладную?\n" +
                    "Остатки товаров будут изменены.",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                    return;


                SessionService.EnsureActive();

                SaveButton.IsEnabled = false;

                InvoiceService.CreateInvoice(
                    invoice, items.ToList());

                MessageBox.Show(
                    $"Накладная {invoice.Number} оформлена.\n" +
                    $"Итоговая сумма: " +
                    $"{invoice.Total.ToString("N2", culture)} ₽",
                    "Успешное оформление",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (UnauthorizedAccessException ex)
            {
                DenyAccess(ex.Message);
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;

                SaveButton.IsEnabled = true;
            }
        }

        private void DenyAccess(string message)
        {
            isInitialized = false;

            SaveButton.IsEnabled = false;

            MessageBox.Show(
                message,
                "Ошибка доступа",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            Close();
        }
    }
}