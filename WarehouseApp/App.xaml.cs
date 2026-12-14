using System.Windows;
using WarehouseApp.Windows;

namespace WarehouseApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var loginWindow = new LoginWindow();

            MainWindow = loginWindow;

            loginWindow.Show();
        }
    }
}