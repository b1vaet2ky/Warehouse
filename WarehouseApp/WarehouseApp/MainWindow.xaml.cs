using System;
using System.Data;
using System.Globalization;
using System.Windows;
using WarehouseApp.Data;
using WarehouseApp.Models;
using WarehouseApp.Services;
using WarehouseApp.Windows;

namespace WarehouseApp
{
    public partial class MainWindow : Window
    {
        private readonly User currentUser;

        private readonly CultureInfo culture =
            CultureInfo.GetCultureInfo("ru-RU");

        public MainWindow(User user)
        {
            currentUser = user;

            SessionService.Start(user);

            InitializeComponent();

            Closed += MainWindow_Closed;
        }

        private void MainWindow_Closed(
            object? sender, EventArgs e)
        {
            SessionService.End();
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            LoadStatistics();
        }

        private void RefreshAccess()
        {
            string role =
                AccessService.GetCurrentRole(currentUser);

            UserNameText.Text = currentUser.FullName;

            RoleText.Text = role == "Admin"
                ? "Администратор"
                : "Сотрудник";

            UsersButton.Visibility =
                role == "Admin"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            WelcomeText.Text =
                $"Добро пожаловать, {currentUser.FullName}!";

            DateText.Text =
                DateTime.Now.ToString(
                    "dddd, dd MMMM yyyy",
                    culture);
        }

        private void LoadStatistics()
        {
            try
            {
                RefreshAccess();

                DataTable table = Db.Query(
                    @"SELECT
                        (SELECT COUNT(*)
                         FROM dbo.kp_Products)
                         AS ProductsCount,

                        (SELECT COUNT(*)
                         FROM dbo.kp_Suppliers)
                         AS SuppliersCount,

                        (SELECT COUNT(*)
                         FROM dbo.kp_Customers)
                         AS CustomersCount,

                        (SELECT COUNT(*)
                         FROM dbo.kp_Invoices)
                         AS InvoicesCount,

                        (SELECT ISNULL(
                            SUM(CAST(Quantity AS BIGINT)), 0)
                         FROM dbo.kp_Products)
                         AS TotalQuantity,

                        (SELECT ISNULL(
                            SUM(Price * Quantity), 0)
                         FROM dbo.kp_Products)
                         AS StockValue");

                if (table.Rows.Count == 0)
                    return;

                DataRow row = table.Rows[0];

                ProductsCountText.Text =
                    Convert.ToInt32(
                        row["ProductsCount"]).ToString();

                SuppliersCountText.Text =
                    Convert.ToInt32(
                        row["SuppliersCount"]).ToString();

                CustomersCountText.Text =
                    Convert.ToInt32(
                        row["CustomersCount"]).ToString();

                InvoicesCountText.Text =
                    Convert.ToInt32(
                        row["InvoicesCount"]).ToString();

                QuantityText.Text =
                    Convert.ToInt64(
                        row["TotalQuantity"])
                        .ToString("N0", culture);

                StockValueText.Text =
                    Convert.ToDecimal(
                        row["StockValue"])
                        .ToString("N2", culture) + " ₽";
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError(ex.Message);

                SessionService.End();

                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                ProductsCountText.Text = "—";
                SuppliersCountText.Text = "—";
                CustomersCountText.Text = "—";
                InvoicesCountText.Text = "—";
                QuantityText.Text = "—";
                StockValueText.Text = "—";

                ShowError(
                    "Не удалось загрузить статистику.\n\n" +
                    ex.Message);
            }
        }

        private void Home_Click(
            object sender, RoutedEventArgs e)
        {
            LoadStatistics();
        }

        private void Products_Click(
            object sender, RoutedEventArgs e)
        {
            OpenSection(
                () => new ProductsWindow(currentUser));
        }

        private void Suppliers_Click(
            object sender, RoutedEventArgs e)
        {
            OpenSection(
                () => new SuppliersWindow(currentUser));
        }

        private void Customers_Click(
            object sender, RoutedEventArgs e)
        {
            OpenSection(
                () => new CustomersWindow(currentUser));
        }

        private void Invoices_Click(
            object sender, RoutedEventArgs e)
        {
            OpenSection(
                () => new InvoicesWindow());
        }

        private void Reports_Click(
            object sender, RoutedEventArgs e)
        {
            OpenSection(
                () => new StockReportWindow());
        }

        private void Users_Click(
            object sender, RoutedEventArgs e)
        {
            OpenSection(
                () => new UsersWindow(currentUser),
                adminOnly: true);
        }

        private void OpenSection(
            Func<Window> createWindow,
            bool adminOnly = false)
        {
            try
            {
                RefreshAccess();

                if (adminOnly)
                    SessionService.EnsureAdmin();
                else
                    SessionService.EnsureActive();

                Window window = createWindow();

                window.Owner = this;

                window.ShowDialog();

                LoadStatistics();
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError(ex.Message);

                LoadStatistics();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void Exit_Click(
            object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Вы действительно хотите выйти из приложения?",
                "Выход",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                SessionService.End();

                Application.Current.Shutdown();
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(
                message,
                "Складской учет",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}