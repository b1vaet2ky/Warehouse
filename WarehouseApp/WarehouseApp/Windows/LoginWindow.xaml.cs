using System;
using System.Windows;
using System.Windows.Media;
using WarehouseApp.Services;

namespace WarehouseApp.Windows
{
    public partial class LoginWindow : Window
    {
        private bool registrationMode;

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            try
            {
                registrationMode = !AuthService.HasUsers();

                if (registrationMode)
                {
                    ModeText.Text = "Создание администратора";
                    FullNamePanel.Visibility = Visibility.Visible;
                    ActionButton.Content = "Создать администратора";
                    FullNameBox.Focus();
                }
                else
                {
                    ModeText.Text = "Вход в систему";
                    FullNamePanel.Visibility = Visibility.Collapsed;
                    ActionButton.Content = "Войти";
                    LoginBox.Focus();
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = "Ошибка подключения: " + ex.Message;
                ActionButton.IsEnabled = false;
            }
        }

        private void ActionButton_Click(
            object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordInput.Password;

            StatusText.Foreground = Brushes.Red;
            StatusText.Text = "";

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                StatusText.Text = "Введите логин и пароль.";
                return;
            }

            try
            {
                if (registrationMode)
                {
                    string fullName = FullNameBox.Text.Trim();

                    AuthService.CreateFirstAdmin(
                        login, password, fullName);

                    registrationMode = false;

                    FullNamePanel.Visibility = Visibility.Collapsed;
                    ModeText.Text = "Вход в систему";
                    ActionButton.Content = "Войти";

                    PasswordInput.Clear();

                    StatusText.Foreground = Brushes.Green;
                    StatusText.Text =
                        "Администратор создан. Введите пароль для входа.";

                    PasswordInput.Focus();
                    return;
                }

                var user = AuthService.Login(login, password);

                if (user == null)
                {
                    StatusText.Text = "Неверный логин или пароль.";
                    PasswordInput.Clear();
                    PasswordInput.Focus();
                    return;
                }

                var mainWindow = new MainWindow(user);

                Application.Current.MainWindow = mainWindow;

                mainWindow.Show();

                Close();
            }
            catch (Exception ex)
            {
                StatusText.Text = "Ошибка: " + ex.Message;
            }
        }
    }
}