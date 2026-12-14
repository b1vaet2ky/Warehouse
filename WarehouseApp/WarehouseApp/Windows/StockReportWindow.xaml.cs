using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using WarehouseApp.Data;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class StockReportWindow : Window
    {
        private bool isInitialized;

        private List<StockReportItem> currentItems = new();

        private readonly CultureInfo culture =
            CultureInfo.GetCultureInfo("ru-RU");

        public StockReportWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            try
            {
                SessionService.EnsureActive();

                LoadCategories();

                StatusBox.SelectedIndex = 0;

                isInitialized = true;

                LoadReport();
            }
            catch (UnauthorizedAccessException ex)
            {
                DenyAccess(ex.Message);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void LoadCategories()
        {
            var categories = new List<Category>
            {
                new Category
                {
                    Id = 0,
                    Name = "Все категории"
                }
            };

            DataTable table = Db.Query(
                @"SELECT Id, Name
                  FROM dbo.kp_Categories
                  ORDER BY Name");

            foreach (DataRow row in table.Rows)
            {
                categories.Add(new Category
                {
                    Id = Convert.ToInt32(row["Id"]),

                    Name = Convert.ToString(
                        row["Name"]) ?? ""
                });
            }

            CategoryBox.ItemsSource = categories;

            CategoryBox.SelectedIndex = 0;
        }

        private void LoadReport()
        {
            try
            {
                SessionService.EnsureActive();

                int categoryId =
                    CategoryBox.SelectedValue is int id
                        ? id
                        : 0;

                string status = StatusBox.SelectedIndex switch
                {
                    1 => "В наличии",
                    2 => "Истекает срок",
                    3 => "Просрочен",
                    4 => "Нет в наличии",
                    _ => ""
                };

                currentItems =
                    ReportService.GetStockReport(
                        SearchBox.Text.Trim(),
                        categoryId,
                        status);

                ReportGrid.ItemsSource = currentItems;

                UpdateStatistics();

                CountText.Text =
                    $"Количество записей: {currentItems.Count}";

                UpdatedText.Text =
                    $"Обновлено: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
            }
            catch (UnauthorizedAccessException ex)
            {
                DenyAccess(ex.Message);
            }
            catch (Exception ex)
            {
                currentItems.Clear();

                ReportGrid.ItemsSource = null;

                UpdateStatistics();

                CountText.Text = "Не удалось загрузить отчет";

                UpdatedText.Text = "";

                ShowError(ex.Message);
            }
        }

        private void UpdateStatistics()
        {
            int productsCount = currentItems.Count;

            long totalQuantity =
                currentItems.Sum(x => (long)x.Quantity);

            decimal totalValue =
                currentItems.Sum(x => x.StockValue);

            int expirationCount =
                currentItems.Count(
                    x => x.StockStatus == "Истекает срок");

            ProductsCountText.Text =
                productsCount.ToString("N0", culture);

            QuantityText.Text =
                totalQuantity.ToString("N0", culture);

            StockValueText.Text =
                totalValue.ToString("N2", culture) + " ₽";

            ExpirationCountText.Text =
                expirationCount.ToString("N0", culture);
        }

        private void SearchBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isInitialized)
                LoadReport();
        }

        private void Filter_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (isInitialized)
                LoadReport();
        }

        private void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            LoadReport();
        }

        private void Reset_Click(
            object sender, RoutedEventArgs e)
        {
            isInitialized = false;

            SearchBox.Clear();

            CategoryBox.SelectedIndex = 0;

            StatusBox.SelectedIndex = 0;

            isInitialized = true;

            LoadReport();
        }

        private void Export_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                SessionService.EnsureActive();

                if (currentItems.Count == 0)
                {
                    MessageBox.Show(
                        "Нет данных для экспорта.",
                        "Экспорт отчета",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                var dialog = new SaveFileDialog
                {
                    Title = "Сохранение отчета",

                    Filter = "CSV-файл (*.csv)|*.csv",

                    DefaultExt = ".csv",

                    AddExtension = true,

                    FileName =
                        $"Отчет_склад_{DateTime.Now:yyyy-MM-dd_HH-mm}"
                };

                if (dialog.ShowDialog(this) != true)
                    return;


                SessionService.EnsureActive();

                ReportService.ExportToCsv(
                    currentItems,
                    dialog.FileName);

                MessageBox.Show(
                    "Отчет успешно сохранен.\n\n" +
                    dialog.FileName,
                    "Экспорт отчета",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (UnauthorizedAccessException ex)
            {
                DenyAccess(ex.Message);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void Close_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void DenyAccess(string message)
        {
            isInitialized = false;

            currentItems.Clear();

            ReportGrid.ItemsSource = null;

            UpdateStatistics();

            ShowError(message);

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