using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class ProductsWindow : Window
    {
        private readonly User currentUser;

        private bool isInitialized;

        private readonly CultureInfo culture =
            CultureInfo.GetCultureInfo("ru-RU");

        public ProductsWindow(User actor)
        {
            currentUser = actor;

            InitializeComponent();
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            try
            {
                AccessService.EnsureActive(currentUser);

                LoadCategories();

                isInitialized = true;

                LoadProducts();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);

                Close();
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

            categories.AddRange(
                ProductService.GetCategories()
                    .Where(x => x.Id != 0));

            CategoryBox.ItemsSource = categories;

            CategoryBox.SelectedIndex = 0;
        }

        private void LoadProducts()
        {
            try
            {
                AccessService.EnsureActive(currentUser);

                DeleteButton.Visibility =
                    AccessService.IsAdmin(currentUser)
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                int categoryId =
                    CategoryBox.SelectedValue is int id
                        ? id
                        : 0;

                var products =
                    ProductService.GetProducts(
                        SearchBox.Text.Trim(),
                        categoryId);

                ProductsGrid.ItemsSource = products;

                CountText.Text =
                    $"Количество записей: {products.Count}";

                decimal total =
                    products.Sum(x => x.StockValue);

                TotalText.Text =
                    $"Общая стоимость: " +
                    $"{total.ToString("N2", culture)} ₽";
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError(ex.Message);

                Close();
            }
            catch (Exception ex)
            {
                ProductsGrid.ItemsSource = null;

                CountText.Text = "Ошибка загрузки";

                TotalText.Text = "";

                ShowError(ex.Message);
            }
        }

        private void SearchBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isInitialized)
                LoadProducts();
        }

        private void CategoryBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (isInitialized)
                LoadProducts();
        }

        private void Add_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                AccessService.EnsureActive(currentUser);

                var window =
                    new ProductEditWindow(currentUser);

                window.Owner = this;

                if (window.ShowDialog() == true)
                    LoadProducts();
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

                if (ProductsGrid.SelectedItem
                    is not Product product)
                {
                    ShowError("Выберите товар.");

                    return;
                }

                var window =
                    new ProductEditWindow(
                        currentUser,
                        product);

                window.Owner = this;

                if (window.ShowDialog() == true)
                    LoadProducts();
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

                if (ProductsGrid.SelectedItem
                    is not Product product)
                {
                    ShowError("Выберите товар.");

                    return;
                }

                if (product.Quantity != 0)
                {
                    ShowError(
                        "Нельзя удалить товар, " +
                        "который имеется на складе.");

                    return;
                }

                var result = MessageBox.Show(
                    $"Удалить товар «{product.Name}»?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                    return;

                AccessService.EnsureAdmin(currentUser);

                ProductService.DeleteProduct(product.Id);

                LoadProducts();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private void Reset_Click(
            object sender, RoutedEventArgs e)
        {
            isInitialized = false;

            SearchBox.Clear();

            CategoryBox.SelectedIndex = 0;

            isInitialized = true;

            LoadProducts();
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
                "Товары",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}