using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace YtMp3Loader;

public partial class MainWindow : Window
{
    private readonly List<PerItemUI> _items = new();
    private readonly ScreenFit? _fit;

    /// <summary>Zielordner; anderer Ort über YTMPX_DOWNLOADS, wie beim MCP-Server.</summary>
    private static string DownloadsFolder => Environment.GetEnvironmentVariable("YTMPX_DOWNLOADS") is { Length: > 0 } other
        ? other
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

    public MainWindow()
    {
        InitializeComponent();
        AppTheme.SetTitleBar(this);
        _fit = new ScreenFit(this, new DesignSize(Width, Height));
        _fit.ZoomChanged += () => UpdateResponsiveLayout(_fit.ContentWidth);
        UpdateResponsiveLayout(Width);
        RefreshMp3List();
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Breite in Einheiten des Inhalts: Der Maßstab richtet sich nach dem Bildschirm.
        UpdateResponsiveLayout(_fit?.ContentWidth ?? e.NewSize.Width);
    }

    private void OpenDownloadsButton_Click(object sender, RoutedEventArgs e)
    {
        var downloadsFolder = DownloadsFolder;

        try
        {
            Directory.CreateDirectory(downloadsFolder);
            if (!TryActivateOpenExplorerWindow(downloadsFolder))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{downloadsFolder}\"",
                    UseShellExecute = true
                });
            }
            Log($"Downloads-Ordner geöffnet: {downloadsFolder}");
        }
        catch (Exception ex)
        {
            Log($"Downloads-Ordner konnte nicht geöffnet werden:{Environment.NewLine}{ex}");
        }
    }

    private static bool TryActivateOpenExplorerWindow(string folderPath)
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType is null) return false;

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic windows = shell.Windows();
            var targetPath = Path.GetFullPath(folderPath).TrimEnd(Path.DirectorySeparatorChar);

            foreach (dynamic window in windows)
            {
                if (!window.Visible) continue;

                var locationUrl = (string)window.LocationURL;
                if (!Uri.TryCreate(locationUrl, UriKind.Absolute, out var locationUri)) continue;

                var openPath = Uri.UnescapeDataString(locationUri.LocalPath)
                    .Replace('/', Path.DirectorySeparatorChar)
                    .TrimEnd(Path.DirectorySeparatorChar);
                if (!string.Equals(openPath, targetPath, StringComparison.OrdinalIgnoreCase)) continue;

                var windowHandle = (nint)window.HWND;
                ShowWindow(windowHandle, ShowNormal);
                SetForegroundWindow(windowHandle);
                return true;
            }
        }
        catch
        {
            // Opening a new window is the fallback if Explorer enumeration fails.
        }

        return false;
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint hWnd, int nCmdShow);

    private const int ShowNormal = 9;

    private void CheckNamesButton_Click(object sender, RoutedEventArgs e)
    {
        var downloadsFolder = DownloadsFolder;

        try
        {
            Directory.CreateDirectory(downloadsFolder);
            SanitizeMp3Files(downloadsFolder);
            Log($"MP3-Namen geprüft: {downloadsFolder}");
        }
        catch (Exception ex)
        {
            Log($"MP3-Namen konnten nicht geprüft werden:{Environment.NewLine}{ex}");
        }
    }

    private void UpdateResponsiveLayout(double width)
    {
        var isCompact = width < 650;

        ActivityColumn.Width = new GridLength(isCompact ? 0 : 46);
        ExplorerColumn.Width = new GridLength(isCompact ? 0 : 190);

        if (isCompact)
        {
            UrlsColumn.Width = new GridLength(1, GridUnitType.Star);
            ItemsColumn.Width = new GridLength(0);
            UrlsRow.Height = new GridLength(1, GridUnitType.Star);
            ItemsRow.Height = new GridLength(1, GridUnitType.Star);
            Grid.SetRow(ItemsScrollViewer, 1);
            Grid.SetColumn(ItemsScrollViewer, 0);
        }
        else
        {
            UrlsColumn.Width = new GridLength(2, GridUnitType.Star);
            ItemsColumn.Width = new GridLength(3, GridUnitType.Star);
            UrlsRow.Height = new GridLength(1, GridUnitType.Star);
            ItemsRow.Height = new GridLength(0);
            Grid.SetRow(ItemsScrollViewer, 0);
            Grid.SetColumn(ItemsScrollViewer, 1);
        }
    }

    private void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = ThemeButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Top };
        void Add(string text, bool on, Action choose)
        {
            var item = new MenuItem { Header = text, IsChecked = on };
            item.Click += (_, _) => choose();
            menu.Items.Add(item);
        }

        Add("Hell", AppTheme.Mode == ThemePalettes.LightMode, () => AppTheme.Choose(ThemePalettes.LightMode, AppTheme.Colors));
        Add("Dunkel", AppTheme.Mode == ThemePalettes.DarkMode, () => AppTheme.Choose(ThemePalettes.DarkMode, AppTheme.Colors));
        Add("Wie Windows", AppTheme.Mode == ThemePalettes.SystemMode, () => AppTheme.Choose(ThemePalettes.SystemMode, AppTheme.Colors));
        menu.Items.Add(new Separator());
        foreach (var palette in ThemePalettes.All)
            Add(AppTheme.GermanName(palette.Id), AppTheme.Colors == palette.Id, () => AppTheme.Choose(AppTheme.Mode, palette.Id));
        foreach (var item in menu.Items.OfType<FrameworkElement>()) if (item is MenuItem) item.Style = (Style)FindResource(typeof(MenuItem));
        menu.Style = (Style)FindResource(typeof(ContextMenu));
        menu.IsOpen = true;
    }

    private void FormatToggle_Changed(object sender, RoutedEventArgs e)
    {
        FormatLabel.Text = FormatToggle.IsChecked == true ? "MP4" : "MP3";
    }

    private async void StartButton_Click(object sender, RoutedEventArgs e)
    {
        StartButton.IsEnabled = false;
        Log("Start gedrückt. Eingaben werden geprüft.");
        try
        {
        ItemsPanel.Children.Clear();
        _items.Clear();

        var lines = UrlsTextBox.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0)
        {
            MessageBox.Show("Bitte mindestens eine URL eintragen.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            StartButton.IsEnabled = true;
            return;
        }

        for (int i = 0; i < lines.Length; i++)
        {
            var panel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(2) };
            var urlText = new TextBlock { Text = lines[i], TextWrapping = TextWrapping.Wrap };
            var statusText = new TextBlock { Text = "Pending" };
            var pb = new ProgressBar { Minimum = 0, Maximum = 100, Height = 14, Value = 0 };
            panel.Children.Add(urlText);
            panel.Children.Add(statusText);
            panel.Children.Add(pb);
            ItemsPanel.Children.Add(panel);

            _items.Add(new PerItemUI { Url = lines[i], ProgressBar = pb, StatusText = statusText });
        }

        OverallStatusText.Text = "Running";
        var downloadMp4 = FormatToggle.IsChecked == true;
        Log(downloadMp4 ? "Format: MP4, maximal 540p" : "Format: MP3, 320 kbit/s");

        var externalsFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "externals");
        var ytdlp = Path.Combine(externalsFolder, "yt-dlp.exe");
        var ffmpeg = Path.Combine(externalsFolder, "ffmpeg.exe");
        var downloadsFolder = DownloadsFolder;
        Directory.CreateDirectory(downloadsFolder);
        Log($"Download-Ordner: {downloadsFolder}");

        if (!File.Exists(ytdlp) || !File.Exists(ffmpeg))
        {
            Log($"Fehlende Datei in: {externalsFolder}");
            MessageBox.Show($"Bitte kopiere yt-dlp.exe und ffmpeg.exe nach:\n{externalsFolder}", "Fehlende Dateien", MessageBoxButton.OK, MessageBoxImage.Warning);
            StartButton.IsEnabled = true;
            OverallStatusText.Text = "Idle";
            return;
        }

        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            item.StatusText.Text = "Starting";
            Log($"Download {i + 1}/{_items.Count} startet: {item.Url}");
            try
            {
                var existingWebmFiles = new HashSet<string>(
                    Directory.EnumerateFiles(downloadsFolder, "*.webm"),
                    StringComparer.OrdinalIgnoreCase);
                var existingMp3Files = new HashSet<string>(
                    Directory.EnumerateFiles(downloadsFolder, "*.mp3"),
                    StringComparer.OrdinalIgnoreCase);
                var existingMp4Files = new HashSet<string>(
                    Directory.EnumerateFiles(downloadsFolder, "*.mp4"),
                    StringComparer.OrdinalIgnoreCase);
                await ProcessUrl(ytdlp, downloadsFolder, item.Url, item.ProgressBar, item.StatusText, downloadMp4);
                DeleteTemporaryWebmFiles(downloadsFolder, existingWebmFiles);
                SanitizeMp3Files(downloadsFolder, existingMp3Files);
                SanitizeMp4Files(downloadsFolder, existingMp4Files);
                item.StatusText.Text = "Completed";
                item.ProgressBar.Value = 100;
                UpdateOverallProgress();
                Log($"Download {i + 1}/{_items.Count} abgeschlossen.");
            }
            catch (Exception ex)
            {
                item.StatusText.Text = "Error: " + ex.Message;
                Log($"ERROR bei Download {i + 1}:{Environment.NewLine}{ex}");
            }

            UpdateOverallProgress();
        }

        OverallStatusText.Text = "Finished";
        Log("Alle Downloads wurden verarbeitet.");
        RefreshMp3List();
        StartButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            OverallStatusText.Text = "Error";
            Log($"UNERWARTETER ERROR:{Environment.NewLine}{ex}");
            StartButton.IsEnabled = true;
        }
    }

    public void Log(string message)
    {
        var entry = $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => Log(message));
            return;
        }

        LogTextBox.AppendText(entry);
        LogTextBox.ScrollToEnd();
    }

    private void UpdateOverallProgress()
    {
        if (_items.Count == 0) return;

        double done = 0;
        foreach (var item in _items)
        {
            done += item.ProgressBar.Value;
        }

        OverallProgress.Value = done / _items.Count;
    }

    private void DeleteTemporaryWebmFiles(string downloadsFolder, HashSet<string> existingWebmFiles)
    {
        foreach (var webmFile in Directory.EnumerateFiles(downloadsFolder, "*.webm"))
        {
            if (existingWebmFiles.Contains(webmFile)) continue;

            try
            {
                File.Delete(webmFile);
                Log($"Temporäre WEBM-Datei gelöscht: {Path.GetFileName(webmFile)}");
            }
            catch (Exception ex)
            {
                Log($"WEBM-Datei konnte nicht gelöscht werden: {webmFile}{Environment.NewLine}{ex}");
            }
        }
    }

    private void SanitizeMp3Files(string downloadsFolder, HashSet<string>? filesToSkip = null)
    {
        foreach (var mp3File in Directory.EnumerateFiles(downloadsFolder, "*.mp3"))
        {
            if (filesToSkip?.Contains(mp3File) == true) continue;

            var directory = Path.GetDirectoryName(mp3File)!;
            var originalName = Path.GetFileNameWithoutExtension(mp3File);
            var cleanName = Regex.Replace(originalName, "[^A-Za-z0-9]+", "_").Trim('_');
            if (string.IsNullOrWhiteSpace(cleanName)) cleanName = "download";

            var targetPath = Path.Combine(directory, cleanName + ".mp3");
            var suffix = 2;
            while (File.Exists(targetPath) && !string.Equals(targetPath, mp3File, StringComparison.OrdinalIgnoreCase))
            {
                targetPath = Path.Combine(directory, $"{cleanName}_{suffix}.mp3");
                suffix++;
            }

            if (string.Equals(targetPath, mp3File, StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                File.Move(mp3File, targetPath);
                Log($"MP3-Dateiname bereinigt: {Path.GetFileName(targetPath)}");
            }
            catch (Exception ex)
            {
                Log($"MP3-Datei konnte nicht umbenannt werden: {mp3File}{Environment.NewLine}{ex}");
            }
        }
    }

    private void SanitizeMp4Files(string downloadsFolder, HashSet<string> filesToSkip)
    {
        foreach (var mp4File in Directory.EnumerateFiles(downloadsFolder, "*.mp4"))
        {
            if (filesToSkip.Contains(mp4File)) continue;

            var directory = Path.GetDirectoryName(mp4File)!;
            var originalName = Path.GetFileNameWithoutExtension(mp4File);
            var cleanName = Regex.Replace(originalName, "[^A-Za-z0-9]+", "_").Trim('_');
            if (string.IsNullOrWhiteSpace(cleanName)) cleanName = "download";

            var targetPath = Path.Combine(directory, cleanName + ".mp4");
            var suffix = 2;
            while (File.Exists(targetPath) && !string.Equals(targetPath, mp4File, StringComparison.OrdinalIgnoreCase))
            {
                targetPath = Path.Combine(directory, $"{cleanName}_{suffix}.mp4");
                suffix++;
            }

            if (string.Equals(targetPath, mp4File, StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                File.Move(mp4File, targetPath);
                Log($"MP4-Dateiname bereinigt: {Path.GetFileName(targetPath)}");
            }
            catch (Exception ex)
            {
                Log($"MP4-Datei konnte nicht umbenannt werden: {mp4File}{Environment.NewLine}{ex}");
            }
        }
    }

    private Task ProcessUrl(string ytdlpPath, string downloadsFolder, string url, ProgressBar pb, TextBlock statusText, bool downloadMp4)
    {
        var tcs = new TaskCompletionSource<bool>();
        var formatArguments = downloadMp4
            ? "-f \"bv*[height<=540]+ba/b[height<=540]/b\" --merge-output-format mp4"
            : "-f \"ba/b\" --extract-audio --audio-format mp3 --audio-quality 320K";

        var psi = new ProcessStartInfo
        {
            FileName = ytdlpPath,
                Arguments = $"--newline --no-playlist --restrict-filenames --windows-filenames {formatArguments} -o \"{Path.Combine(downloadsFolder, "%(title)s.%(ext)s")}\" \"{url}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };

        proc.Exited += (s, e) =>
        {
            pb.Dispatcher.Invoke(() =>
            {
                if (pb.Value < 100) pb.Value = 100;
                UpdateOverallProgress();
            });
            if (proc.ExitCode == 0)
            {
                tcs.TrySetResult(true);
            }
            else
            {
                tcs.TrySetException(new InvalidOperationException(
                    $"yt-dlp wurde mit Exit-Code {proc.ExitCode} beendet. Siehe Log für Details."));
            }
            proc.Dispose();
        };

        var regex = new Regex(@"\b(\d{1,3}(?:\.\d+)?)%", RegexOptions.Compiled);

        void HandleOutput(string line)
        {
            Log(line);
            var match = regex.Match(line);
            if (!match.Success || !double.TryParse(match.Groups[1].Value,
                System.Globalization.CultureInfo.InvariantCulture, out var percent)) return;

            pb.Dispatcher.Invoke(() =>
            {
                pb.Value = Math.Max(pb.Value, Math.Min(100, percent));
                statusText.Text = $"Downloading {percent:0.##}%";
                UpdateOverallProgress();
            });
        }

        proc.OutputDataReceived += (s, e) =>
        {
            if (string.IsNullOrEmpty(e.Data)) return;
            HandleOutput(e.Data);
        };

        proc.ErrorDataReceived += (s, e) =>
        {
            if (string.IsNullOrEmpty(e.Data)) return;
            HandleOutput(e.Data);
        };

        try
        {
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
        }
        catch (Exception ex)
        {
            tcs.TrySetException(ex);
        }

        return tcs.Task;
    }

    private void RefreshMp3List()
    {
        try
        {
            var downloadsFolder = DownloadsFolder;

            Mp3ListBox.Items.Clear();
            var mp3Files = Directory.EnumerateFiles(downloadsFolder, "*.mp3")
                .OrderBy(f => Path.GetFileName(f))
                .ToList();

            foreach (var mp3File in mp3Files)
            {
                Mp3ListBox.Items.Add(Path.GetFileName(mp3File));
            }

            Log($"MP3-Liste aktualisiert: {mp3Files.Count} Dateien");
        }
        catch (Exception ex)
        {
            Log($"MP3-Liste konnte nicht aktualisiert werden:{Environment.NewLine}{ex}");
        }
    }

    private void CreatePlaylistButton_Click(object sender, RoutedEventArgs e)
    {
        CreateM3UPlaylist();
    }

    private void CreateM3UPlaylist()
    {
        try
        {
            var downloadsFolder = DownloadsFolder;
            var playlistName = PlaylistNameTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(playlistName)) playlistName = "Downloads";

            var cleanName = Regex.Replace(playlistName, "[^A-Za-z0-9]+", "_").Trim('_');
            if (string.IsNullOrWhiteSpace(cleanName)) cleanName = "Downloads";

            var playlistPath = Path.Combine(downloadsFolder, $"{cleanName}.m3u");
            var mp3Files = Directory.EnumerateFiles(downloadsFolder, "*.mp3")
                .OrderBy(f => Path.GetFileName(f))
                .ToList();

            using (var writer = new StreamWriter(playlistPath, false, System.Text.Encoding.UTF8))
            {
                writer.WriteLine("#EXTM3U");
                foreach (var mp3File in mp3Files)
                {
                    var fileName = Path.GetFileName(mp3File);
                    writer.WriteLine($"#EXTINF:-1,{Path.GetFileNameWithoutExtension(fileName)}");
                    writer.WriteLine(fileName);
                }
            }

            Log($"iTunes-Playlist erstellt: {cleanName}.m3u ({mp3Files.Count} Titel)");
            MessageBox.Show($"Playlist erstellt: {cleanName}.m3u\n\n{mp3Files.Count} MP3-Dateien", "Erfolg", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            Log($"Playlist konnte nicht erstellt werden:{Environment.NewLine}{ex}");
            MessageBox.Show($"Fehler: {ex.Message}", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private class PerItemUI
    {
        public string Url { get; set; } = string.Empty;
        public ProgressBar ProgressBar { get; set; } = null!;
        public TextBlock StatusText { get; set; } = null!;
    }
}
