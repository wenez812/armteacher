using Npgsql;
using System.Text.Json;

namespace ArmTeacher.Services;

/// <summary>
/// Настройки подключения к PostgreSQL. Хранятся в файле в профиле пользователя,
/// поэтому пароль больше не зашит в программу и на каждом компьютере может быть свой адрес сервера.
/// Порядок поиска: файл пользователя → connection.json рядом с программой (для администратора) → значения по умолчанию.
/// </summary>
public class ConnectionSettings
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5432;
    public string Database { get; set; } = "arm_evening_school";
    public string Username { get; set; } = "postgres";
    public string Password { get; set; } = "";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static string UserPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ArmTeacher", "connection.json");

    private static string BundledPath => Path.Combine(AppContext.BaseDirectory, "connection.json");

    public string ToConnectionString() => new NpgsqlConnectionStringBuilder
    {
        Host = Host.Trim(),
        Port = Port,
        Database = Database.Trim(),
        Username = Username.Trim(),
        Password = Password,
        Timeout = 5 // секунд: чтобы при недоступном сервере не висеть долго
    }.ConnectionString;

    public static ConnectionSettings Load()
    {
        foreach (var path in new[] { UserPath, BundledPath })
        {
            try
            {
                if (!File.Exists(path)) continue;
                var loaded = JsonSerializer.Deserialize<ConnectionSettings>(File.ReadAllText(path));
                if (loaded is not null) return loaded;
            }
            catch { /* повреждённый файл — пробуем следующий источник */ }
        }
        return new ConnectionSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(UserPath)!);
        File.WriteAllText(UserPath, JsonSerializer.Serialize(this, JsonOptions));
    }

    public static async Task<string?> TestAsync(ConnectionSettings settings)
    {
        try
        {
            await using var connection = new NpgsqlConnection(settings.ToConnectionString());
            await connection.OpenAsync();
            return null;
        }
        catch (Exception ex)
        {
            return (ex.InnerException ?? ex).Message;
        }
    }
}
