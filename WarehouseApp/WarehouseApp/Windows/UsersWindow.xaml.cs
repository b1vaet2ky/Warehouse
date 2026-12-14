using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class UsersWindow : Window
    {
        private readonly User currentUser;

        private bool isInitialized;

        public UsersWindow(User actor)
        {
            InitializeComponent();

            currentUser = actor;
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            if (!currentUser.IsAdmin)
            {
                ShowError("Недостаточно прав доступа.");

                Close();

                return;
            }

            isInitialized = true;

            LoadUsers();
        }


        private void LoadUsers()
        {
            try
            {
                var allUsers =
                    UserService.GetUsers(currentUser);

                string search = SearchBox.Text.Trim();

                var users = allUsers.Where(x =>
                    x.Login.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase)

                    || x.FullName.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();

                UsersGrid.ItemsSource = users;

                TotalText.Text =
                    allUsers.Count.ToString();

                ActiveText.Text =
                    allUsers.Count(x => x.IsActive).ToString();

                BlockedText.Text =
                    allUsers.Count(x => !x.IsActive).ToString();

                CountText.Text =
                    $"Количество пользователей: {users.Count}";

                UpdateBlockButton();
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError(ex.Message);

                Close();
            }
            catch (Exception ex)
            {
                UsersGrid.ItemsSource = null;

                TotalText.Text = "—";

                ActiveText.Text = "—";

                BlockedText.Text = "—";

                CountText.Text =
                    "Не удалось загрузить пользователей";

                UpdateBlockButton();

                ShowError(ex.Message);
            }
        }

        private void SearchBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isInitialized)
                LoadUsers();
        }

        private void Add_Click(
            object sender, RoutedEventArgs e)
        {
            var window = new UserEditWindow(currentUser);

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadUsers();
        }

        private void Edit_Click(
            object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem is not UserAccount account)
            {
                ShowError("Выберите пользователя.");

                return;
            }

            var window =
                new UserEditWindow(currentUser, account);

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadUsers();
        }


        private void Password_Click(
            object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem is not UserAccount account)
            {
                ShowError("Выберите пользователя.");

                return;
            }

            var window =
                new ChangePasswordWindow(currentUser, account);

            window.Owner = this;

            window.ShowDialog();
        }


        private void Block_Click(
            object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem is not UserAccount account)
            {
                ShowError("Выберите пользователя.");

                return;
            }

            if (account.Id == currentUser.Id)
            {
                ShowError(
                    "Нельзя заблокировать собственную учетную запись.");

                return;
            }

            string action = account.IsActive
                ? "заблокировать"
                : "разблокировать";

            var result = MessageBox.Show(
                $"Вы действительно хотите {action} " +
                $"пользователя {account.Login}?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                UserService.SetActive(
                    currentUser,
                    account.Id,
                    !account.IsActive);

                LoadUsers();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void UsersGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (isInitialized)
                UpdateBlockButton();
        }

        private void UpdateBlockButton()
        {
            if (UsersGrid.SelectedItem is UserAccount account)
            {
                BlockButton.IsEnabled =
                    account.Id != currentUser.Id;

                BlockButton.Content = account.IsActive
                    ? "Блокировать"
                    : "Разблокировать";

                BlockButton.Background =
                    account.IsActive

                    ? new SolidColorBrush(
                        Color.FromRgb(185, 28, 28))

                    : new SolidColorBrush(
                        Color.FromRgb(21, 128, 61));
            }
            else
            {
                BlockButton.IsEnabled = false;

                BlockButton.Content = "Блокировать";

                BlockButton.Background =
                    new SolidColorBrush(
                        Color.FromRgb(185, 28, 28));
            }
        }

        private void Refresh_Click(
            object sender, RoutedEventArgs e)
        {
            LoadUsers();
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
                "Управление пользователями",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}