using System;
using System.Windows;
using System.Windows.Controls;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class InvoicesWindow : Window
    {
        private bool isInitialized;

        public InvoicesWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            TypeFilter.SelectedIndex = 0;

            isInitialized = true;

            LoadInvoices();
        }

        private void LoadInvoices()
        {
            try
            {
                string type = TypeFilter.SelectedIndex switch
                {
                    1 => "Приход",
                    2 => "Расход",
                    _ => ""
                };

                var invoices = InvoiceService.GetInvoices(
                    SearchBox.Text.Trim(), type);

                InvoicesGrid.ItemsSource = invoices;

                ItemsGrid.ItemsSource = null;

                DetailsTitle.Text = "Состав накладной";

                CountText.Text =
                    $"Количество накладных: {invoices.Count}";

                if (invoices.Count > 0)
                    InvoicesGrid.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void InvoicesGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (!isInitialized)
                return;

            try
            {
                if (InvoicesGrid.SelectedItem is Invoice invoice)
                {
                    ItemsGrid.ItemsSource =
                        InvoiceService.GetInvoiceItems(
                            invoice.Id);

                    DetailsTitle.Text =
                        $"Состав накладной № {invoice.Number}";
                }
                else
                {
                    ItemsGrid.ItemsSource = null;

                    DetailsTitle.Text = "Состав накладной";
                }
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void SearchBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isInitialized)
                LoadInvoices();
        }

        private void TypeFilter_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (isInitialized)
                LoadInvoices();
        }

        private void Create_Click(
            object sender, RoutedEventArgs e)
        {
            var window = new InvoiceCreateWindow();

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadInvoices();
        }

        private void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            LoadInvoices();
        }

        private void Reset_Click(
            object sender, RoutedEventArgs e)
        {
            isInitialized = false;

            SearchBox.Clear();

            TypeFilter.SelectedIndex = 0;

            isInitialized = true;

            LoadInvoices();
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
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}