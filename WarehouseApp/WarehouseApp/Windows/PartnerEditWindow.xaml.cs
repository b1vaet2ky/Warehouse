using System;
using System.Globalization;
using System.Windows;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class PartnerEditWindow : Window
    {
        private readonly bool isCustomer;

        private readonly Supplier? editingSupplier;

        private readonly Customer? editingCustomer;

        public PartnerEditWindow(bool isCustomer)
        {
            InitializeComponent();

            this.isCustomer = isCustomer;
        }

        public PartnerEditWindow(Supplier supplier)
            : this(false)
        {
            editingSupplier = supplier;
        }

        public PartnerEditWindow(Customer customer)
            : this(true)
        {
            editingCustomer = customer;
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            try
            {
                SessionService.EnsureActive();

                if (isCustomer)
                {
                    DiscountPanel.Visibility =
                        Visibility.Visible;

                    AddressLabel.Text = "Адрес";

                    TitleText.Text = editingCustomer == null
                        ? "Добавление клиента"
                        : "Редактирование клиента";

                    if (editingCustomer != null)
                    {
                        NameBox.Text =
                            editingCustomer.Name;

                        AddressBox.Text =
                            editingCustomer.Address;

                        PhoneBox.Text =
                            editingCustomer.Phone;

                        DirectorBox.Text =
                            editingCustomer.Director;

                        DiscountBox.Text =
                            editingCustomer.Discount.ToString(
                                "0.00",
                                CultureInfo.GetCultureInfo("ru-RU"));
                    }
                }
                else
                {
                    DiscountPanel.Visibility =
                        Visibility.Collapsed;

                    AddressLabel.Text = "Юридический адрес";

                    TitleText.Text = editingSupplier == null
                        ? "Добавление поставщика"
                        : "Редактирование поставщика";

                    if (editingSupplier != null)
                    {
                        NameBox.Text =
                            editingSupplier.Name;

                        AddressBox.Text =
                            editingSupplier.LegalAddress;

                        PhoneBox.Text =
                            editingSupplier.Phone;

                        DirectorBox.Text =
                            editingSupplier.Director;
                    }
                }

                Title = TitleText.Text;

                NameBox.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка доступа",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                Close();
            }
        }

        private void Save_Click(
            object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            try
            {
                SessionService.EnsureActive();

                if (string.IsNullOrWhiteSpace(NameBox.Text))
                {
                    throw new ArgumentException(
                        "Введите наименование.");
                }

                if (isCustomer)
                {
                    SaveCustomer();
                }
                else
                {
                    SaveSupplier();
                }

                MessageBox.Show(
                    "Данные успешно сохранены.",
                    "Сохранение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка доступа",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                Close();
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
            }
        }

        private void SaveSupplier()
        {
            var supplier = new Supplier
            {
                Id = editingSupplier?.Id ?? 0,

                Name = NameBox.Text.Trim(),

                LegalAddress = AddressBox.Text.Trim(),

                Phone = PhoneBox.Text.Trim(),

                Director = DirectorBox.Text.Trim()
            };

            SessionService.EnsureActive();

            if (editingSupplier == null)
            {
                SupplierService.AddSupplier(supplier);
            }
            else
            {
                SupplierService.UpdateSupplier(supplier);
            }
        }

        private void SaveCustomer()
        {
            string discountText =
                DiscountBox.Text.Trim().Replace(',', '.');

            if (!decimal.TryParse(
                discountText,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal discount)
                || discount < 0
                || discount > 100
                || decimal.Round(discount, 2) != discount)
            {
                throw new ArgumentException(
                    "Введите скидку от 0 до 100 процентов, " +
                    "не более двух знаков после запятой.");
            }

            var customer = new Customer
            {
                Id = editingCustomer?.Id ?? 0,

                Name = NameBox.Text.Trim(),

                Address = AddressBox.Text.Trim(),

                Phone = PhoneBox.Text.Trim(),

                Director = DirectorBox.Text.Trim(),

                Discount = discount
            };

            SessionService.EnsureActive();

            if (editingCustomer == null)
            {
                CustomerService.AddCustomer(customer);
            }
            else
            {
                CustomerService.UpdateCustomer(customer);
            }
        }
    }
}