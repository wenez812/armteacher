using ArmTeacher.Services;

namespace ArmTeacher.ViewModels;

public record LoginError(string Title, string Message);

public class LoginViewModel
{
    private readonly DatabaseService _database;
    public LoginViewModel(DatabaseService database) => _database = database;

    /// <summary>Возвращает null при успешном входе, иначе описание ошибки для показа пользователю.</summary>
    public async Task<LoginError?> LoginAsync(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
            return new LoginError("Проверка", "Введите логин учителя.");
        try
        {
            var teacher = await _database.FindTeacherAsync(login.Trim());
            if (teacher is null)
                return new LoginError("Вход", "Учитель с таким логином не найден.");
            AppSession.CurrentTeacher = teacher.FullName;
            AppSession.CurrentTeacherId = teacher.TeacherId;
            return null;
        }
        catch (Exception ex)
        {
            var reason = (ex.InnerException ?? ex).Message;
            return new LoginError("Ошибка",
                $"Не удалось подключиться к базе данных: {reason}\n\nПроверьте адрес сервера и пароль в разделе «Настройки подключения».");
        }
    }
}

public static class AppSession
{
    public static string CurrentTeacher { get; set; } = "";
    public static long CurrentTeacherId { get; set; }
}
