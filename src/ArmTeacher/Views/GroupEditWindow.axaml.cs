using ArmTeacher.Services;
using ArmTeacher.ViewModels;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Npgsql;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ArmTeacher.Views;

public record GroupPick(long? Id, string Title)
{
    public override string ToString() => Title;
}

/// <summary>
/// Одно окно и для добавления, и для изменения группы:
/// сверху выбирается «Новая группа» или существующая группа.
/// </summary>
public partial class GroupEditWindow : Window
{
    private const string NewGroupTitle = "➕ Новая группа";
    private static readonly string[] DateFormats = ["dd.MM.yyyy", "d.M.yyyy"];

    private readonly DatabaseService _database;
    private readonly long? _initialGroupId;
    private long? _currentGroupId;
    private bool _loading = true;

    private List<LookupItem> _subjects = [];
    private List<LookupItem> _teachers = [];
    private List<short> _parallels = [];
    private List<string> _statuses = [];

    /// <summary>Id сохранённой группы (null, если группу удалили).</summary>
    public long? SavedGroupId { get; private set; }

    public GroupEditWindow(DatabaseService database, long? groupId)
    {
        InitializeComponent();
        _database = database;
        _initialGroupId = groupId;
        Opened += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        try
        {
            _subjects = await _database.GetSubjectsAsync();
            _teachers = await _database.GetTeachersAsync();
            SubjectBox.ItemsSource = _subjects;
            TeacherBox.ItemsSource = _teachers;

            _statuses = await _database.GetStatusesAsync();
            if (_statuses.Count == 0) _statuses = ["Формируется", "Идёт", "Завершена"];
            StatusBox.ItemsSource = _statuses;

            _parallels = await _database.GetAllowedParallelsAsync();
            ParallelBox.ItemsSource = _parallels;

            var picks = new List<GroupPick> { new(null, NewGroupTitle) };
            picks.AddRange((await _database.GetGroupLookupAsync()).Select(g => new GroupPick(g.Id, g.Name)));
            PickBox.ItemsSource = picks;

            _loading = false;
            PickBox.SelectedItem = picks.FirstOrDefault(p => p.Id == _initialGroupId) ?? picks[0];
        }
        catch (Exception ex)
        {
            await Dialogs.ShowAsync(this, "Ошибка", $"Ошибка загрузки данных: {(ex.InnerException ?? ex).Message}");
            Close(false);
        }
    }

    private async void Pick_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (_loading || PickBox.SelectedItem is not GroupPick pick) return;
        try { await LoadIntoFormAsync(pick.Id); }
        catch (Exception ex)
        {
            await Dialogs.ShowAsync(this, "Ошибка", $"Ошибка загрузки группы: {(ex.InnerException ?? ex).Message}");
        }
    }

    private async Task LoadIntoFormAsync(long? groupId)
    {
        ErrorText.Text = "";
        _currentGroupId = groupId;

        if (groupId is null)
        {
            HeaderText.Text = "Новая группа";
            DeleteButton.IsVisible = false;
            NumberBox.Text = "";
            SubjectBox.SelectedIndex = -1;
            TeacherBox.SelectedItem = _teachers.FirstOrDefault(t => t.Id == AppSession.CurrentTeacherId); // по умолчанию — текущий учитель
            ParallelBox.SelectedIndex = _parallels.Count > 0 ? 0 : -1;
            StartBox.Text = DateTime.Today.ToString("dd.MM.yyyy");
            EndBox.Text = "";
            MaxBox.Text = "";
            StatusBox.SelectedIndex = _statuses.Count > 0 ? 0 : -1;
            return;
        }

        var g = await _database.GetGroupAsync(groupId.Value);
        if (g is null)
        {
            ErrorText.Text = "Группа не найдена — возможно, её удалили.";
            return;
        }
        HeaderText.Text = $"Изменение группы {g.GroupNumber}";
        DeleteButton.IsVisible = true;
        NumberBox.Text = g.GroupNumber;
        SubjectBox.SelectedItem = _subjects.FirstOrDefault(s => s.Id == g.SubjectId);
        TeacherBox.SelectedItem = _teachers.FirstOrDefault(t => t.Id == g.TeacherId);
        if (!_parallels.Contains(g.Parallel))
        {
            _parallels = _parallels.Append(g.Parallel).OrderBy(x => x).ToList();
            ParallelBox.ItemsSource = _parallels;
        }
        ParallelBox.SelectedItem = g.Parallel;
        StartBox.Text = g.StartDate.ToString("dd.MM.yyyy");
        EndBox.Text = g.EndDate.ToString("dd.MM.yyyy");
        MaxBox.Text = g.MaxStudents.ToString();
        StatusBox.SelectedItem = g.Status;
    }

    private static bool TryParseDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact((text ?? "").Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string DateMessage(string label, string? text) =>
        Regex.IsMatch((text ?? "").Trim(), @"^\d{1,2}\.\d{1,2}\.\d{4}$")
            ? $"{label}: такой даты не существует в календаре. Проверьте день и месяц (29 февраля бывает только в високосном году)."
            : $"{label}: используйте формат дд.мм.гггг.";

    private static string FriendlyError(Exception ex)
    {
        var inner = ex.InnerException ?? ex;
        if (inner is PostgresException pg)
        {
            if (pg.SqlState == "23514" && (pg.ConstraintName ?? "").Contains("parallel"))
                return "Параллель: это значение не разрешено базой данных (ограничение " + pg.ConstraintName +
                       "). Посмотрите, какие значения параллели стоят у уже существующих групп.";
            if (pg.SqlState == "23514")
                return "База данных не приняла значение одного из полей (ограничение " + pg.ConstraintName + ").";
            if (pg.SqlState == "23503")
                return "Указан несуществующий предмет или преподаватель.";
            if (pg.SqlState == "23505")
                return "Такая запись уже существует (нарушена уникальность).";
        }
        return inner.Message;
    }

    private GroupEditModel? Fail(string message)
    {
        ErrorText.Text = message;
        return null;
    }

    private GroupEditModel? ReadForm()
    {
        ErrorText.Text = "";
        var number = (NumberBox.Text ?? "").Trim();
        if (number.Length == 0) return Fail("Введите номер группы.");
        if (SubjectBox.SelectedItem is not LookupItem subject) return Fail("Выберите предмет.");
        if (TeacherBox.SelectedItem is not LookupItem teacher) return Fail("Выберите преподавателя.");
        if (ParallelBox.SelectedItem is not short parallel) return Fail("Выберите параллель.");
        if (!TryParseDate(StartBox.Text, out var start)) return Fail(DateMessage("Дата начала", StartBox.Text));
        if (!TryParseDate(EndBox.Text, out var end)) return Fail(DateMessage("Дата окончания", EndBox.Text));
        if (end < start) return Fail("Дата окончания не может быть раньше даты начала.");
        if (!int.TryParse((MaxBox.Text ?? "").Trim(), out var max) || max <= 0) return Fail("Максимум учеников — целое число больше нуля.");
        if (StatusBox.SelectedItem is not string status) return Fail("Выберите статус.");

        return new GroupEditModel
        {
            GroupId = _currentGroupId,
            GroupNumber = number,
            SubjectId = subject.Id,
            TeacherId = teacher.Id,
            Parallel = parallel,
            StartDate = start,
            EndDate = end,
            MaxStudents = max,
            Status = status
        };
    }

    private async void Save_Click(object? sender, RoutedEventArgs e)
    {
        var model = ReadForm();
        if (model is null) return;
        SaveButton.IsEnabled = false;
        try
        {
            SavedGroupId = await _database.SaveGroupAsync(model);
            Close(true);
        }
        catch (Exception ex)
        {
            ErrorText.Text = FriendlyError(ex);
            SaveButton.IsEnabled = true;
        }
    }

    private async void Delete_Click(object? sender, RoutedEventArgs e)
    {
        if (_currentGroupId is not long id) return;
        if (!await Dialogs.ConfirmAsync(this, "Удаление группы", "Удалить эту группу? Действие нельзя отменить.")) return;
        try
        {
            await _database.DeleteGroupAsync(id);
            SavedGroupId = null;
            Close(true);
        }
        catch (Exception ex)
        {
            ErrorText.Text = FriendlyError(ex);
        }
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);
}
