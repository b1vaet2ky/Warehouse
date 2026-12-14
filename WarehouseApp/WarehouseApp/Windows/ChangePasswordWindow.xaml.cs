using System;
using System.Windows;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class ChangePasswordWindow : Window
    {
        private readonly User currentUser;

        private readonly UserAccount targetUser;

        public ChangePasswordWindow(
            User actor,
            UserAccount account)
        {
            InitializeComponent();

            currentUser = actor;

            targetUser = account;

            UserText.Text =
                $"Пользователь: {account.FullName}\n" +
                $"Логин: {account.Login}";
        }

        private void Save_Click(
            object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            try
            {
                string password = NewPasswordBox.Password;

                if (password != ConfirmPasswordBox.Password)
                {
                    throw new ArgumentException(
                        "Пароли не совпадают.");
                }

                UserService.ChangePassword(
                    currentUser,
                    targetUser.Id,
                    password);

                NewPasswordBox.Clear();

                ConfirmPasswordBox.Clear();

                MessageBox.Show(
                    "Пароль успешно изменен.",
                    "Смена пароля",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
            }
        }
    }
}