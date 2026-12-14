using ArmTeacher.Services;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace ArmTeacher.Views;

public partial class GroupsWindow : Window
{
    private readonly DatabaseService _database;
    private bool _initializing = true;
    private List<GroupRow> _rows = [];

    public GroupsWindow(DatabaseService database)
    {
        InitializeComponent();
        _database = database;
        TeacherLabel.Text = $"Учитель: {ViewModels.AppSession.CurrentTeacher}";

        CycleBox.ItemsSource = new List<string>
        {
            "Все циклы", "Математика и информатика", "Естественные науки", "Гуманитарные науки", "Иностранные языки"
        };
        CycleBox.SelectedIndex = 0;

        SortBox.ItemsSource = new List<string>
        {
            "По номеру", "Дата начала ↑", "Дата начала ↓", "Средний балл ↑", "Средний балл ↓", "Заполненность ↑", "Заполненность ↓"
        };
        SortBox.SelectedIndex = 0;

        // Цвет строк задаётся кодом: красный — мало посещений, жёлтый — давно не было занятий/оценок.
        GroupsGrid.LoadingRow += (_, e) =>
        {
            if (e.Row.DataContext is not GroupRow g) return;
            e.Row.Background = g.NeedsAttention ? ThemeService.GetBrush("RowWarn")
                             : g.LowAttendance ? ThemeService.GetBrush("RowLow")
                             : null;
        };

        void OnThemeChanged()
        {
            // перерисовываем строки, чтобы подхватить цвета новой темы
            GroupsGrid.ItemsSource = null;
            GroupsGrid.ItemsSource = _rows;
        }
        ThemeService.Changed += OnThemeChanged;
        Closed += (_, _) => ThemeService.Changed -= OnThemeChanged;

        _initializing = false;
        Opened += async (_, _) => await LoadGroupsAsync();
    }

    private async void Search_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (!_initializing) await LoadGroupsAsync();
    }

    private async void Combo_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!_initializing) await LoadGroupsAsync();
    }

    private async void Refresh_Click(object? sender, RoutedEventArgs e) => await LoadGroupsAsync();

    // Одна кнопка: если в таблице выбрана группа — откроется её редактирование,
    // иначе форма создания. Переключиться на другую группу или «Новая группа» можно в самом окне.
    private async void EditGroup_Click(object? sender, RoutedEventArgs e) =>
        await OpenEditorAsync((GroupsGrid.SelectedItem as GroupRow)?.GroupId);

    private async void GroupsGrid_DoubleTapped(object? sender, TappedEventArgs e)
    {
        // Реагируем только на двойной клик по строке, а не по заголовку или пустому месту
        if (e.Source is Avalonia.Visual source &&
            source.FindAncestorOfType<DataGridRow>(includeSelf: true) is { DataContext: GroupRow group })
        {
            await OpenEditorAsync(group.GroupId);
        }
    }

    private async Task OpenEditorAsync(long? groupId)
    {
        var editor = new GroupEditWindow(_database, groupId);
        if (!await editor.ShowDialog<bool>(this)) return;

        await LoadGroupsAsync();
        if (editor.SavedGroupId is long savedId)
        {
            var row = _rows.FirstOrDefault(r => r.GroupId == savedId);
            if (row is not null)
            {
                GroupsGrid.SelectedItem = row;
                GroupsGrid.ScrollIntoView(row, null);
            }
        }
    }

    private async Task LoadGroupsAsync()
    {
        try
        {
            _rows = await _database.GetGroupsAsync(
                SearchBox.Text, CycleBox.SelectedItem?.ToString(), SortBox.SelectedItem?.ToString());
            GroupsGrid.ItemsSource = _rows;
        }
        catch (Exception ex)
        {
            await Dialogs.ShowAsync(this, "Ошибка", $"Ошибка загрузки групп: {(ex.InnerException ?? ex).Message}");
        }
    }
}
