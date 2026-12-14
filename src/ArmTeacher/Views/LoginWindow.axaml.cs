using ArmTeacher.Services;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ArmTeacher.Views;

public partial class LoginWindow : Window
{
    public LoginWindow() => InitializeComponent();

    private async void Login_Click(object? sender, RoutedEventArgs e)
    {
        LoginButton.IsEnabled = false;
        try
        {
            // Настройки читаем при каждом входе, чтобы изменения применялись сразу.
            var database = new DatabaseService(ConnectionSettings.Load().ToConnectionString());
            var error = await new ViewModels.LoginViewModel(database).LoginAsync(LoginBox.Text ?? "");
            if (error is not null)
            {
                await Dialogs.ShowAsync(this, error.Title, error.Message);
                return;
            }
            new GroupsWindow(database).Show();
            Close();
        }
        finally { LoginButton.IsEnabled = true; }
    }

    private async void Settings_Click(object? sender, RoutedEventArgs e) =>
        await new SettingsWindow().ShowDialog(this);
}
