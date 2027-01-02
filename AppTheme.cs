using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace YtMp3Loader;

/// <summary>
/// Hell, Dunkel oder wie Windows und das gewählte Farbthema. Setzt die Farben, die MainWindow.xaml über
/// DynamicResource benutzt, und merkt sich die Wahl in %APPDATA%\YT MPx Loader\settings.json, dazu den Zielordner.
/// Den Zielordner („Folder“) liest auch der MCP-Server.
/// </summary>
public static class AppTheme
{
    private sealed record Saved(string? Mode, string? Colors, string? Folder, double? Zoom, bool? ShowLog, bool? CheckUpdates);

    public static string Mode { get; private set; } = ThemePalettes.DefaultMode;
    public static string Colors { get; private set; } = ThemePalettes.DefaultId;

    /// <summary>Selbst gewählter Zielordner; null: Downloads des Benutzers.</summary>
    public static string? Folder { get; set; }

    /// <summary>Maßstab des Inhalts, 1 = 100 %; 0 passt ihn an den Bildschirm an.</summary>
    public static double Zoom { get; set; } = 1;

    public static bool ShowLog { get; set; }

    /// <summary>Beim Start nach einer neuen Version fragen.</summary>
    public static bool CheckUpdates { get; set; } = true;

    /// <summary>Anderer Ort über die Umgebungsvariable YTMPX_SETTINGS (zum Testen und für Bilder).</summary>
    private static string FilePath => Environment.GetEnvironmentVariable("YTMPX_SETTINGS") is { Length: > 0 } other
        ? other
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YT MPx Loader", "settings.json");

    /// <summary>Beim Start: gespeicherte Wahl laden, anwenden und bei „Wie Windows“ den Änderungen folgen.</summary>
    public static void Start()
    {
        try
        {
            if (File.Exists(FilePath) && JsonSerializer.Deserialize<Saved>(File.ReadAllText(FilePath)) is { } saved)
            {
                Mode = ThemePalettes.Mode(saved.Mode);
                Colors = ThemePalettes.Get(saved.Colors).Id;
                Folder = Path.IsPathFullyQualified(saved.Folder ?? "") ? saved.Folder : null;
                Zoom = saved.Zoom is 0 or (>= 0.5 and <= 2) ? saved.Zoom.Value : 1;
                ShowLog = saved.ShowLog ?? false;
                CheckUpdates = saved.CheckUpdates ?? true;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Unlesbare Datei: Standard verwenden
        }

        Apply();
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General && Mode == ThemePalettes.SystemMode)
                Application.Current?.Dispatcher.BeginInvoke(Apply);
        };
    }

    public static void Choose(string mode, string colors)
    {
        Mode = ThemePalettes.Mode(mode);
        Colors = ThemePalettes.Get(colors).Id;
        Apply();
        Save();
    }

    /// <summary>Ändert eine Einstellung und speichert alle.</summary>
    public static void Keep(Action change)
    {
        change();
        Save();
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(new Saved(Mode, Colors, Folder, Zoom, ShowLog, CheckUpdates)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Ohne Schreibrecht gilt die Wahl nur bis zum Beenden
        }
    }

    public static bool IsDark => Mode == ThemePalettes.DarkMode || (Mode == ThemePalettes.SystemMode && WindowsIsDark());

    private static void Apply()
    {
        var c = ThemePalettes.Get(Colors).Colors(IsDark);
        Set("Bg", c.Bg);
        Set("Header", c.Header);
        Set("Surface", c.Surface);
        Set("Surface2", c.Surface2);
        Set("Input", c.Input);
        Set("Line", c.Line);
        Set("Text", c.Text);
        Set("Muted", c.Muted);
        Set("Accent", c.Accent);
        Set("OnAccent", c.OnAccent);
        foreach (Window w in Application.Current.Windows) SetTitleBar(w);
    }

    private static void Set(string key, string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        Application.Current.Resources[key] = brush;
    }

    private static bool WindowsIsDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    /// <summary>Titelleiste passend zu Hell oder Dunkel; ältere Windows-Versionen lassen sie, wie sie ist.</summary>
    public static void SetTitleBar(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == 0)
        {
            window.SourceInitialized += (_, _) => SetTitleBar(window);
            return;
        }

        int on = IsDark ? 1 : 0;
        _ = DwmSetWindowAttribute(handle, 20, ref on, sizeof(int));
    }
}
