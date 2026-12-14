using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;

namespace ArmTeacher.Services;

public enum AppTheme { System, Light, Dark, Ocean, Sunset }

public record ThemeOption(AppTheme Theme, string Title)
{
    public override string ToString() => Title;
}

public static class ThemeService
{
    public static IReadOnlyList<ThemeOption> Options { get; } =
    [
        new(AppTheme.System, "Системная"),
        new(AppTheme.Light, "Светлая"),
        new(AppTheme.Dark, "Тёмная"),
        new(AppTheme.Ocean, "Океан"),
        new(AppTheme.Sunset, "Закат")
    ];

    public static AppTheme Current { get; private set; } = AppTheme.System;

    /// <summary>Срабатывает после смены темы (окна могут перекрасить то, что красится кодом).</summary>
    public static event Action? Changed;

    // Порядок ключей совпадает с порядком цветов в палитрах ниже.
    private static readonly string[] Keys =
    [
        "WindowBg", "SurfaceBg", "HeaderBg", "GridAlt", "TextPrimary", "TextSecondary",
        "Accent", "AccentText", "LineBrush", "InputBg", "HoverBg", "SelectionBg",
        "SelectionText", "RowWarn", "RowLow"
    ];

    private static readonly Dictionary<AppTheme, string[]> Palettes = new()
    {
        [AppTheme.Light] = ["#F3F5F9", "#FFFFFF", "#E8ECF4", "#F8FAFD", "#1B2433", "#6B7585", "#243B64", "#FFFFFF", "#CBD2DF", "#FFFFFF", "#E6EBF5", "#C9D8F2", "#1B2433", "#FDE4E4", "#FFF6D6"],
        [AppTheme.Dark] = ["#16191F", "#1E222A", "#272C36", "#222730", "#E6E9EF", "#98A1B0", "#4C7BD9", "#FFFFFF", "#3A4150", "#262B35", "#2F3542", "#2F4A7D", "#FFFFFF", "#4A2528", "#4A4222"],
        [AppTheme.Ocean] = ["#0B1F2A", "#11303F", "#164154", "#0F2A38", "#E3F4F7", "#8DB5C0", "#19B5A5", "#04202A", "#1F5568", "#0F2B39", "#1A4558", "#1E6B78", "#FFFFFF", "#5A2D3A", "#4F4A22"],
        [AppTheme.Sunset] = ["#2A1B2E", "#36243B", "#452E4B", "#301F35", "#FFEFE6", "#D3A9A0", "#FF7A59", "#2A1B2E", "#5E4166", "#3C2842", "#4C3354", "#7A3F5B", "#FFFFFF", "#6B2A3A", "#5E4A2A"]
    };

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ArmTeacher", "theme.txt");

    private static readonly Dictionary<string, IBrush> Brushes = new();

    /// <summary>Вызывается один раз при старте приложения, до создания окон.</summary>
    public static void Initialize()
    {
        var saved = AppTheme.System;
        try
        {
            if (File.Exists(SettingsPath) && Enum.TryParse<AppTheme>(File.ReadAllText(SettingsPath).Trim(), out var parsed))
                saved = parsed;
        }
        catch { /* настройки необязательны */ }

        Apply(saved, save: false);

        // Системная тема: Avalonia сама следит за переключением темы в Windows / macOS / Linux.
        Application.Current!.ActualThemeVariantChanged += (_, _) =>
        {
            if (Current == AppTheme.System) Apply(AppTheme.System, save: false);
        };
    }

    public static void Apply(AppTheme theme, bool save = true)
    {
        var app = Application.Current!;
        Current = theme;

        app.RequestedThemeVariant = theme switch
        {
            AppTheme.System => ThemeVariant.Default,
            AppTheme.Light => ThemeVariant.Light,
            _ => ThemeVariant.Dark
        };

        var effective = theme == AppTheme.System
            ? (app.ActualThemeVariant == ThemeVariant.Dark ? AppTheme.Dark : AppTheme.Light)
            : theme;

        var palette = Palettes[effective];
        for (var i = 0; i < Keys.Length; i++)
        {
            var brush = new SolidColorBrush(Color.Parse(palette[i]));
            Brushes[Keys[i]] = brush;
            app.Resources[Keys[i]] = brush;
        }

        Changed?.Invoke();

        if (!save) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, theme.ToString());
        }
        catch { /* не критично */ }
    }

    public static IBrush? GetBrush(string key) => Brushes.TryGetValue(key, out var brush) ? brush : null;
}
