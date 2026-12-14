using ArmTeacher.Services;
using Avalonia.Controls;

namespace ArmTeacher.Views;

public partial class ThemePicker : UserControl
{
    public ThemePicker()
    {
        InitializeComponent();
        Picker.ItemsSource = ThemeService.Options;
        Picker.SelectedItem = ThemeService.Options.First(o => o.Theme == ThemeService.Current);
    }

    private void Picker_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (Picker.SelectedItem is ThemeOption option && option.Theme != ThemeService.Current)
            ThemeService.Apply(option.Theme);
    }
}
