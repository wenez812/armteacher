using ArmTeacher.Services;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace ArmTeacher.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        var s = ConnectionSettings.Load();
        HostBox.Text = s.Host;
        PortBox.Text = s.Port.ToString();
        DatabaseBox.Text = s.Database;
        UserBox.Text = s.Username;
        PasswordBox.Text = s.Password;
    }

    private ConnectionSettings? ReadForm()
    {
        if (string.IsNullOrWhiteSpace(HostBox.Text)) return Fail("Укажите адрес сервера (например, localhost или 192.168.1.10).");
        if (!int.TryParse(PortBox.Text?.Trim(), out var port) || port is < 1 or > 65535) return Fail("Порт — число от 1 до 65535 (обычно 5432).");
        if (string.IsNullOrWhiteSpace(DatabaseBox.Text)) return Fail("Укажите имя базы данных.");
        if (string.IsNullOrWhiteSpace(UserBox.Text)) return Fail("Укажите имя пользователя.");

        StatusText.Text = "";
        return new ConnectionSettings
        {
            Host = HostBox.Text.Trim(),
            Port = port,
            Database = DatabaseBox.Text.Trim(),
            Username = UserBox.Text.Trim(),
            Password = PasswordBox.Text ?? ""
        };
    }

    private ConnectionSettings? Fail(string message)
    {
        StatusText.Foreground = new SolidColorBrush(Color.Parse("#E5534B"));
        StatusText.Text = message;
        return null;
    }

    private async void Test_Click(object? sender, RoutedEventArgs e)
    {
        var settings = ReadForm();
        if (settings is null) return;
        TestButton.IsEnabled = false;
        StatusText.Foreground = ThemeService.GetBrush("TextSecondary");
        StatusText.Text = "Проверяю подключение…";
        var error = await ConnectionSettings.TestAsync(settings);
        if (error is null)
        {
            StatusText.Foreground = new SolidColorBrush(Color.Parse("#2E9E5B"));
            StatusText.Text = "Подключение успешно.";
        }
        else Fail("Не удалось подключиться: " + error);
        TestButton.IsEnabled = true;
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        var settings = ReadForm();
        if (settings is null) return;
        try
        {
            settings.Save();
            Close();
        }
        catch (Exception ex) { Fail("Не удалось сохранить настройки: " + ex.Message); }
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
