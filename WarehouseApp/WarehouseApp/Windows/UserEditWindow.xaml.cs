using System;
using System.Windows;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class UserEditWindow : Window
    {
        private readonly User currentUser;

        private readonly UserAccount? editingAccount;


        public UserEditWindow(User actor)
        {
            InitializeComponent();

            currentUser = actor;

            RoleBox.SelectedIndex = 1;

            ActiveBox.IsChecked = true;
        }


        public UserEditWindow(
            User actor,
            UserAccount account) : this(actor)
        {
            editingAccount = account;

            TitleText.Text = "Редактирование пользователя";

            LoginBox.Text = account.Login;

            FullNameBox.Text = account.FullName;

            RoleBox.SelectedIndex =
                account.Role == "Admin" ? 0 : 1;

            ActiveBox.IsChecked = account.IsActive;

            PasswordPanel.Visibility = Visibility.Collapsed;


            if (account.Id == actor.Id)
            {
                RoleBox.IsEnabled = false;

                ActiveBox.IsEnabled = false;
            }
        }

        private void Save_Click(
            object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            try
            {
                if (RoleBox.SelectedIndex < 0)
                {
                    throw new ArgumentException(
                        "Выберите роль пользователя.");
                }

                var account = new UserAccount
                {
                    Id = editingAccount?.Id ?? 0,

                    Login = LoginBox.Text.Trim(),

                    FullName = FullNameBox.Text.Trim(),

                    Role = RoleBox.SelectedIndex == 0
                        ? "Admin"
                        : "Employee",

                    IsActive = ActiveBox.IsChecked == true
                };

                if (editingAccount == null)
                {
                    if (PasswordInput.Password !=
                        ConfirmPasswordInput.Password)
                    {
                        throw new ArgumentException(
                            "Пароли не совпадают.");
                    }

                    UserService.AddUser(
                        currentUser,
                        account,
                        PasswordInput.Password);
                }
                else
                {
                    UserService.UpdateUser(
                        currentUser,
                        account);
                }

                PasswordInput.Clear();

                ConfirmPasswordInput.Clear();

                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
            }
        }
    }
}