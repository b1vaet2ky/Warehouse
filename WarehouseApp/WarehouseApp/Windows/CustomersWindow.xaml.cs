using System;
using System.Windows;
using System.Windows.Controls;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class CustomersWindow : Window
    {
        private readonly User currentUser;

        private bool isInitialized;

        public CustomersWindow(User actor)
        {
            currentUser = actor;

            InitializeComponent();
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            isInitialized = true;

            LoadCustomers();
        }

        private void LoadCustomers()
        {
            try
            {
                AccessService.EnsureActive(currentUser);

                DeleteButton.Visibility =
                    AccessService.IsAdmin(currentUser)
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                var customers =
                    CustomerService.GetCustomers(
                        SearchBox.Text.Trim());

                CustomersGrid.ItemsSource = customers;

                CountText.Text =
                    $"Количество клиентов: {customers.Count}";
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError(ex.Message);

                Close();
            }
            catch (Exception ex)
            {
                CustomersGrid.ItemsSource = null;

                CountText.Text = "Ошибка загрузки";

                ShowError(ex.Message);
            }
        }

        private void SearchBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isInitialized)
                LoadCustomers();
        }

        private void Add_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                AccessService.EnsureActive(currentUser);

                var window = new PartnerEditWindow(true);

                window.Owner = this;

                if (window.ShowDialog() == true)
                    LoadCustomers();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void Edit_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                AccessService.EnsureActive(currentUser);

                if (CustomersGrid.SelectedItem
                    is not Customer customer)
                {
                    ShowError("Выберите клиента.");

                    return;
                }

                var window =
                    new PartnerEditWindow(customer);

                window.Owner = this;

                if (window.ShowDialog() == true)
                    LoadCustomers();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void Delete_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                AccessService.EnsureAdmin(currentUser);

                if (CustomersGrid.SelectedItem
                    is not Customer customer)
                {
                    ShowError("Выберите клиента.");

                    return;
                }

                var result = MessageBox.Show(
                    $"Удалить клиента «{customer.Name}»?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                    return;

                AccessService.EnsureAdmin(currentUser);

                CustomerService.DeleteCustomer(customer.Id);

                LoadCustomers();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            LoadCustomers();
        }

        private void Reset_Click(
            object sender, RoutedEventArgs e)
        {
            isInitialized = false;

            SearchBox.Clear();

            isInitialized = true;

            LoadCustomers();
        }

        private void Close_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ShowError(string message)
        {
            MessageBox.Show(
                message,
                "Клиенты",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}