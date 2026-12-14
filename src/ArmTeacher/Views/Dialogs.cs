using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace ArmTeacher.Views;

/// <summary>В Avalonia нет готового MessageBox, поэтому небольшие диалоги собраны здесь.</summary>
public static class Dialogs
{
    public static Task ShowAsync(Window owner, string title, string message) =>
        ShowCoreAsync(owner, title, message, askConfirm: false);

    public static Task<bool> ConfirmAsync(Window owner, string title, string message) =>
        ShowCoreAsync(owner, title, message, askConfirm: true);

    private static async Task<bool> ShowCoreAsync(Window owner, string title, string message, bool askConfirm)
    {
        var ok = new Button { Content = askConfirm ? "Да" : "OK", MinWidth = 80, IsDefault = true };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);

        Button? no = null;
        if (askConfirm)
        {
            no = new Button { Content = "Нет", MinWidth = 80, IsCancel = true };
            buttons.Children.Add(no);
        }

        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 16 };
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        panel.Children.Add(buttons);

        var window = new Window
        {
            Title = title,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = panel
        };
        ok.Click += (_, _) => window.Close(true);
        if (no is not null) no.Click += (_, _) => window.Close(false);

        return await window.ShowDialog<bool>(owner);
    }
}
