using System;
using System.Windows;
using System.Windows.Controls;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class SuppliersWindow : Window
    {
        private readonly User currentUser;

        private bool isInitialized;

        public SuppliersWindow(User actor)
        {
            currentUser = actor;

            InitializeComponent();
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            isInitialized = true;

            LoadSuppliers();
        }

        private void LoadSuppliers()
        {
            try
            {
                AccessService.EnsureActive(currentUser);

                DeleteButton.Visibility =
                    AccessService.IsAdmin(currentUser)
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                var suppliers =
                    SupplierService.GetSuppliers(
                        SearchBox.Text.Trim());

                SuppliersGrid.ItemsSource = suppliers;

                CountText.Text =
                    $"Количество поставщиков: {suppliers.Count}";
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError(ex.Message);

                Close();
            }
            catch (Exception ex)
            {
                SuppliersGrid.ItemsSource = null;

                CountText.Text = "Ошибка загрузки";

                ShowError(ex.Message);
            }
        }

        private void SearchBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isInitialized)
                LoadSuppliers();
        }

        private void Add_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                AccessService.EnsureActive(currentUser);

                var window = new PartnerEditWindow(false);

                window.Owner = this;

                if (window.ShowDialog() == true)
                    LoadSuppliers();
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

                if (SuppliersGrid.SelectedItem
                    is not Supplier supplier)
                {
                    ShowError("Выберите поставщика.");

                    return;
                }

                var window =
                    new PartnerEditWindow(supplier);

                window.Owner = this;

                if (window.ShowDialog() == true)
                    LoadSuppliers();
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

                if (SuppliersGrid.SelectedItem
                    is not Supplier supplier)
                {
                    ShowError("Выберите поставщика.");

                    return;
                }

                var result = MessageBox.Show(
                    $"Удалить поставщика «{supplier.Name}»?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                    return;

                AccessService.EnsureAdmin(currentUser);

                SupplierService.DeleteSupplier(supplier.Id);

                LoadSuppliers();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            LoadSuppliers();
        }

        private void Reset_Click(
            object sender, RoutedEventArgs e)
        {
            isInitialized = false;

            SearchBox.Clear();

            isInitialized = true;

            LoadSuppliers();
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
                "Поставщики",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}