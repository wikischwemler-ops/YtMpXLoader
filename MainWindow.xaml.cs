using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace YtMp3Loader;

public sealed class Cmd(Action run, Func<bool>? can = null) : ICommand
{
    public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
    public bool CanExecute(object? parameter) => can?.Invoke() ?? true;
    public void Execute(object? parameter) => run();
}

public partial class MainWindow : Window
{
    private const string FileMark = "DATEI=";

    /// <summary>Unterordner im Zielordner, gleich benannt wie im MCP-Server.</summary>
    private const string MusicFolder = "Music", VideoFolder = "Videos";

    private static readonly double[] ZoomSteps = [0.75, 0.9, 1, 1.1, 1.25, 1.5];

    private readonly List<PerItemUI> _items = new();
    private readonly ScreenFit _fit;
    private readonly DesignMenu _design = new(() => (AppTheme.Mode, AppTheme.Colors), AppTheme.Choose,
        () => AppTheme.IsDark, id => ThemePalettes.Get(id).Name, (_, english) => english);

    private bool _busy;

    /// <summary>Zielordner wie beim MCP-Server: YTMPX_DOWNLOADS, sonst der gewählte Ordner, sonst Downloads.</summary>
    private static string DownloadsFolder => Environment.GetEnvironmentVariable("YTMPX_DOWNLOADS") is { Length: > 0 } other
        ? Path.GetFullPath(other)
        : AppTheme.Folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

    /// <summary>Alle MP3s im Unterordner „Music“ und, von früher, direkt im Zielordner.</summary>
    private static List<string> Mp3Files() => new[] { Path.Combine(DownloadsFolder, MusicFolder), DownloadsFolder }
        .Where(Directory.Exists)
        .SelectMany(folder => Directory.EnumerateFiles(folder, "*.mp3"))
        .OrderBy(Path.GetFileName)
        .ToList();

    public MainWindow()
    {
        InitializeComponent();
        AppTheme.SetTitleBar(this);
        _design.Keys(this);
        _fit = new ScreenFit(this, new DesignSize(Width, Height), AppTheme.Zoom);
        _fit.ZoomChanged += () => UpdateResponsiveLayout(_fit.ContentWidth);
        BuildMenu();
        UrlsTextBox.TextChanged += (_, _) => UrlsHint.Visibility = UrlsTextBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateResponsiveLayout(Width);
        ShowFolder();
        RefreshMp3List();
        Loaded += (_, _) =>
        {
            UrlsTextBox.Focus();
            if (AppTheme.CheckUpdates) CheckUpdate(false);
        };
    }

    // ---- Menü -----------------------------------------------------------
    private void BuildMenu()
    {
        const ModifierKeys ctrl = ModifierKeys.Control;
        bool Free() => !_busy;

        MenuItem Item(string header, Action run, Func<bool>? can = null, string shortcut = "", params KeyGesture[] keys)
        {
            var command = new Cmd(run, can);
            foreach (var key in keys) InputBindings.Add(new KeyBinding(command, key));
            return new MenuItem { Header = header, Command = command, InputGestureText = shortcut };
        }

        MenuItem Menu(string header, params object[] items)
        {
            var menu = new MenuItem { Header = header };
            foreach (var item in items) menu.Items.Add(item);
            return menu;
        }

        MenuItem Switch(string header, Func<bool> get, Action<bool> set, string shortcut = "", params KeyGesture[] keys)
        {
            var item = Item(header, () => set(!get()), null, shortcut, keys);
            item.Loaded += (_, _) => item.IsChecked = get();
            return item;
        }

        var start = new Cmd(StartDownloads, Free);
        InputBindings.Add(new KeyBinding(start, new KeyGesture(Key.Enter, ctrl)));
        StartButton.Click += (_, _) => StartDownloads();
        ChangeFolderButton.Click += (_, _) => ChangeFolder();
        OpenFolderButton.Click += (_, _) => OpenFolder();
        CreatePlaylistButton.Click += (_, _) => CreatePlaylist();
        CleanNamesButton.Click += (_, _) => CleanNames();
        // Während eines Downloads gesperrt, damit alle Dateien im selben Ordner landen.
        StartButton.IsEnabledChanged += (_, _) => ChangeFolderButton.IsEnabled = CleanNamesButton.IsEnabled = StartButton.IsEnabled;

        var zoom = new MenuItem { Header = "_Zoom" };
        foreach (var step in ZoomSteps)
        {
            var item = step == 1
                ? Item("100 %", () => SetZoom(1), null, "Ctrl+0", new KeyGesture(Key.D0, ctrl), new KeyGesture(Key.NumPad0, ctrl))
                : Item($"{step * 100:0} %", () => SetZoom(step));
            item.Tag = step;
            zoom.Items.Add(item);
        }

        zoom.Items.Add(new MenuItem { Header = "Fit to display", Tag = 0.0, Command = new Cmd(() => SetZoom(0)) });
        zoom.Items.Add(new Separator());
        zoom.Items.Add(Item("Zoom _in", () => StepZoom(1), null, "Ctrl++", new KeyGesture(Key.OemPlus, ctrl), new KeyGesture(Key.Add, ctrl)));
        zoom.Items.Add(Item("Zoom _out", () => StepZoom(-1), null, "Ctrl+-", new KeyGesture(Key.OemMinus, ctrl), new KeyGesture(Key.Subtract, ctrl)));
        zoom.SubmenuOpened += (_, _) =>
        {
            foreach (var item in zoom.Items.OfType<MenuItem>()) item.IsChecked = item.Tag is double value && value == AppTheme.Zoom;
        };

        var design = new MenuItem { Header = "_Design" };
        design.Click += (_, _) => _design.Open(design);

        foreach (var menu in new[]
        {
            Menu("_File",
                new MenuItem { Header = "_Download", Command = start, InputGestureText = "Ctrl+Enter" },
                Item("_Clear links", UrlsTextBox.Clear, () => UrlsTextBox.Text.Length > 0),
                new Separator(),
                Item("_Open folder", OpenFolder, null, "Ctrl+O", new KeyGesture(Key.O, ctrl)),
                Item("C_hange folder…", ChangeFolder, Free),
                new Separator(),
                Item("E_xit", Close, null, "Alt+F4")),
            Menu("_Tools",
                Item("Create _playlist", () => { PlaylistTab.IsSelected = true; CreatePlaylist(); }),
                Item("_Clean up MP3 names", CleanNames, Free),
                Item("_Refresh MP3 list", () => { PlaylistTab.IsSelected = true; RefreshMp3List(); }, null, "F5", new KeyGesture(Key.F5))),
            Menu("_View",
                Item("_Downloads", () => Tabs.SelectedIndex = 0, null, "Ctrl+1", new KeyGesture(Key.D1, ctrl)),
                Item("_Playlist", () => PlaylistTab.IsSelected = true, null, "Ctrl+2", new KeyGesture(Key.D2, ctrl)),
                Item("_Log", ShowLog, null, "Ctrl+3", new KeyGesture(Key.D3, ctrl)),
                new Separator(),
                zoom),
            design,
            Menu("_Help",
                Item("_Manual", () => OpenLink($"https://github.com/{ReleaseCheck.Repository}/blob/main/docs/manual.md"), null, "F1", new KeyGesture(Key.F1)),
                Item("Check for _updates", () => CheckUpdate(true), Free),
                Switch("Check at _startup", () => AppTheme.CheckUpdates, on => AppTheme.Keep(() => AppTheme.CheckUpdates = on)),
                new Separator(),
                Item("_About", () => MessageBox.Show(this,
                    $"YT MPx Loader {Updater.Current.ToString(3)}\n\nDownloads videos as MP3 or MP4, with yt-dlp and ffmpeg.\nMIT license",
                    "About", MessageBoxButton.OK, MessageBoxImage.Information))),
        }) MainMenu.Items.Add(menu);
    }

    private void SetZoom(double zoom)
    {
        AppTheme.Keep(() => AppTheme.Zoom = zoom);
        _fit.Choose(zoom);
    }

    private void StepZoom(int direction)
    {
        var now = _fit.Zoom;
        SetZoom(direction > 0
            ? ZoomSteps.Where(s => s > now + 0.001).DefaultIfEmpty(ZoomSteps[^1]).First()
            : ZoomSteps.Where(s => s < now - 0.001).DefaultIfEmpty(ZoomSteps[0]).Last());
    }

    private void ShowLog()
    {
        LogTab.IsSelected = true;
        LogTextBox.ScrollToEnd();
    }

    private static void OpenLink(string address) => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });

    // ---- Update ---------------------------------------------------------
    private async void CheckUpdate(bool manual)
    {
        try
        {
            var latest = await Updater.CheckAsync();
            if (latest is null || !ReleaseCheck.IsNewer(latest.Version, Updater.Current))
            {
                if (manual)
                    MessageBox.Show(this, latest is null ? "GitHub cannot be reached." : "YT MPx Loader is up to date.", "Update", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (_busy || MessageBox.Show(this, $"YT MPx Loader {latest.Version} is available (installed: {Updater.Current.ToString(3)}).\nDownload and install it now?",
                    "Update", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            SetBusy(true);
            OverallStatusText.Text = "Downloading update…";
            OpenLink(await Updater.DownloadAsync(latest));
            Close();
        }
        catch (Exception e) when (e is IOException or System.Net.Http.HttpRequestException or UnauthorizedAccessException or Win32Exception or TaskCanceledException)
        {
            SetBusy(false);
            OverallStatusText.Text = "Update failed";
            Log($"Update failed: {e.Message}");
            MessageBox.Show(this, e.Message, "Cannot update", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ---- Zielordner -----------------------------------------------------
    private void ShowFolder()
    {
        FolderText.Text = DownloadsFolder;
        FolderText.ToolTip = $"{DownloadsFolder}\nMP3 in the subfolder {MusicFolder}, MP4 in the subfolder {VideoFolder}";
    }

    private void ChangeFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose the download folder" };
        if (Directory.Exists(DownloadsFolder)) dialog.InitialDirectory = DownloadsFolder;
        if (dialog.ShowDialog(this) != true) return;

        AppTheme.Keep(() => AppTheme.Folder = dialog.FolderName);
        ShowFolder();
        Log(DownloadsFolder == dialog.FolderName
            ? $"New folder: {DownloadsFolder}"
            : $"Saved, but YTMPX_DOWNLOADS sets the folder: {DownloadsFolder}");
        RefreshMp3List();
    }

    private void OpenFolder()
    {
        var folder = DownloadsFolder;
        try
        {
            Directory.CreateDirectory(folder);
            if (!TryActivateOpenExplorerWindow(folder))
                Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{folder}\"", UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Fail("The folder cannot be opened", ex);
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
            // Gelingt die Suche nach offenen Fenstern nicht, öffnet sich einfach ein neues.
        }

        return false;
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint hWnd, int nCmdShow);

    private const int ShowNormal = 9;

    // ---- Anordnung ------------------------------------------------------
    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Breite in Einheiten des Inhalts: Der Maßstab ist einstellbar.
        UpdateResponsiveLayout(_fit?.ContentWidth ?? e.NewSize.Width);
    }

    /// <summary>Im schmalen Fenster steht der Fortschritt unter den Links und der Ordner unter den Knöpfen.</summary>
    private void UpdateResponsiveLayout(double width)
    {
        var compact = width < 650;
        UrlsColumn.Width = new GridLength(compact ? 1 : 2, GridUnitType.Star);
        ItemsColumn.Width = compact ? new GridLength(0) : new GridLength(3, GridUnitType.Star);
        ItemsRow.Height = compact ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetRow(ItemsPane, compact ? 1 : 0);
        Grid.SetColumn(ItemsPane, compact ? 0 : 1);
        UrlsPane.Margin = compact ? new Thickness(0, 0, 0, 5) : new Thickness(0, 0, 5, 0);
        ItemsPane.Margin = compact ? new Thickness(0, 5, 0, 0) : new Thickness(5, 0, 0, 0);
        DockPanel.SetDock(Tools, compact ? Dock.Top : Dock.Left);
        FolderText.Margin = compact ? new Thickness(0, 2, 0, 4) : new Thickness(0);
    }

    // ---- Downloads ------------------------------------------------------
    private void SetBusy(bool busy)
    {
        _busy = busy;
        StartButton.IsEnabled = !busy;
        CommandManager.InvalidateRequerySuggested();
    }

    private async void StartDownloads()
    {
        var lines = UrlsTextBox.Text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0)
        {
            OverallStatusText.Text = "Paste at least one link first.";
            UrlsTextBox.Focus();
            return;
        }

        SetBusy(true);
        try
        {
            await DownloadAll(lines, Mp4Button.IsChecked == true);
        }
        catch (Exception ex)
        {
            Fail("Download failed", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task DownloadAll(string[] lines, bool mp4)
    {
        var externals = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "externals");
        var ytdlp = Path.Combine(externals, "yt-dlp.exe");
        var ffmpeg = Path.Combine(externals, "ffmpeg.exe");
        if (!File.Exists(ytdlp) || !File.Exists(ffmpeg))
        {
            OverallStatusText.Text = "yt-dlp.exe or ffmpeg.exe is missing";
            MessageBox.Show(this, $"Please copy yt-dlp.exe and ffmpeg.exe to:\n{externals}", "Missing files", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var folder = Path.Combine(DownloadsFolder, mp4 ? VideoFolder : MusicFolder);
        Directory.CreateDirectory(folder);
        Log($"Folder: {folder}");
        Log(mp4 ? $"Format: MP4 (H.264/AAC), {Mp4Format.MaxHeight}p at most" : "Format: MP3, 320 kbit/s");

        ItemsPanel.Children.Clear();
        _items.Clear();
        foreach (var line in lines) AddItem(line);
        ItemsHint.Visibility = Visibility.Collapsed;
        Tabs.SelectedIndex = 0;
        UpdateOverallProgress();

        var failed = 0;
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            item.StatusText.Text = "Starting";
            OverallStatusText.Text = $"Downloading {i + 1} of {_items.Count}";
            Log($"Download {i + 1}/{_items.Count}: {item.Url}");
            try
            {
                var webmBefore = Existing(folder, "*.webm");
                var mp3Before = Existing(folder, "*.mp3");
                var mp4Before = Existing(folder, "*.mp4");
                var file = await ProcessUrl(ytdlp, folder, item, mp4);
                // Eine Datei, die schon vorher da war, gehört dem Nutzer und bleibt, wie sie ist.
                if (mp4 && file is not null && File.Exists(file) && !mp4Before.Contains(file))
                    await Mp4Format.ApplyAsync(ffmpeg, file, () => item.StatusText.Text = "Converting to H.264", Log);
                DeleteTemporaryWebmFiles(folder, webmBefore);
                CleanNames(folder, "*.mp3", mp3Before);
                CleanNames(folder, "*.mp4", mp4Before);
                item.StatusText.Text = "Done";
                Log($"Download {i + 1}/{_items.Count} finished.");
            }
            catch (Exception ex)
            {
                failed++;
                item.StatusText.Text = "Failed: " + ex.Message;
                item.StatusText.SetResourceReference(TextBlock.ForegroundProperty, "Text");
                item.ProgressBar.Visibility = Visibility.Hidden;
                Log($"Download {i + 1} failed:{Environment.NewLine}{ex}");
            }

            item.ProgressBar.Value = 100;
            UpdateOverallProgress();
        }

        OverallStatusText.Text = failed == 0 ? $"Finished: {_items.Count} downloaded" : $"Finished: {_items.Count - failed} downloaded, {failed} failed";
        RefreshMp3List();
    }

    private void AddItem(string url)
    {
        var status = new TextBlock { Text = "Waiting", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 5) };
        status.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        var bar = new ProgressBar();
        ItemsPanel.Children.Add(new StackPanel
        {
            Margin = new Thickness(12, 9, 12, 5),
            Children = { new TextBlock { Text = url, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = url }, status, bar },
        });
        _items.Add(new PerItemUI(url, bar, status));
    }

    private void UpdateOverallProgress() =>
        OverallProgress.Value = _items.Count == 0 ? 0 : _items.Average(item => item.ProgressBar.Value);

    private static HashSet<string> Existing(string folder, string pattern) =>
        new(Directory.EnumerateFiles(folder, pattern), StringComparer.OrdinalIgnoreCase);

    private void DeleteTemporaryWebmFiles(string folder, HashSet<string> before)
    {
        foreach (var file in Existing(folder, "*.webm"))
        {
            if (before.Contains(file)) continue;
            try
            {
                File.Delete(file);
                Log($"Temporary file deleted: {Path.GetFileName(file)}");
            }
            catch (Exception ex)
            {
                Log($"Temporary file cannot be deleted: {file}{Environment.NewLine}{ex}");
            }
        }
    }

    /// <summary>Benennt Dateien um: nur Buchstaben, Ziffern und _; bei Gleichstand mit _2, _3 …</summary>
    private int CleanNames(string folder, string pattern, HashSet<string>? skip = null)
    {
        var renamed = 0;
        foreach (var file in Existing(folder, pattern))
        {
            if (skip?.Contains(file) == true) continue;

            var extension = Path.GetExtension(file).ToLowerInvariant();
            var name = Regex.Replace(Path.GetFileNameWithoutExtension(file), "[^A-Za-z0-9]+", "_").Trim('_');
            if (name.Length == 0) name = "download";
            var target = Path.Combine(folder, name + extension);
            for (var number = 2; File.Exists(target) && !string.Equals(target, file, StringComparison.OrdinalIgnoreCase); number++)
                target = Path.Combine(folder, $"{name}_{number}{extension}");
            if (string.Equals(target, file, StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                File.Move(file, target);
                renamed++;
                Log($"Renamed: {Path.GetFileName(target)}");
            }
            catch (Exception ex)
            {
                Log($"File cannot be renamed: {file}{Environment.NewLine}{ex}");
            }
        }

        return renamed;
    }

    /// <summary>Lädt eine Adresse und liefert die fertige Datei. YouTube lehnt einzelne Anfragen mit 403 ab: dann ein zweiter Versuch.</summary>
    private async Task<string?> ProcessUrl(string ytdlp, string folder, PerItemUI item, bool mp4)
    {
        try
        {
            return await RunYtDlp(ytdlp, folder, item, mp4);
        }
        catch (ForbiddenException)
        {
            Log("Request refused (403), second try.");
            item.ProgressBar.Value = 0;
            return await RunYtDlp(ytdlp, folder, item, mp4);
        }
    }

    private sealed class ForbiddenException(string message) : InvalidOperationException(message);

    private async Task<string?> RunYtDlp(string ytdlp, string folder, PerItemUI item, bool mp4)
    {
        string[] format = mp4
            ? ["-f", "bv*[height<=540][vcodec^=avc1]+ba[acodec^=mp4a]/b[height<=540][vcodec^=avc1][acodec^=mp4a]/bv*[height<=540]+ba/b[height<=540]/b", "--merge-output-format", "mp4"]
            : ["-f", "ba/b", "--extract-audio", "--audio-format", "mp3", "--audio-quality", "320K"];
        var info = new ProcessStartInfo(ytdlp)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        string[] arguments =
        [
            "--encoding", "utf-8", "--newline", "--no-simulate", "--no-quiet", "--progress", "--print", $"after_move:{FileMark}%(filepath)s",
            "--no-playlist", "--restrict-filenames", "--windows-filenames", .. format, "-o", Path.Combine(folder, "%(title)s.%(ext)s"), "--", item.Url,
        ];
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        string? file = null, error = null;
        void Read(string? line)
        {
            if (line is null) return;
            if (line.StartsWith(FileMark, StringComparison.Ordinal))
            {
                file = line[FileMark.Length..].Trim();
                return;
            }

            if (line.StartsWith("ERROR:", StringComparison.Ordinal)) error = line[6..].Trim();
            Log(line);
            var match = Regex.Match(line, @"^\[download\]\s+(\d{1,3}(?:\.\d+)?)%");
            if (!match.Success) return;
            var percent = double.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            Dispatcher.Invoke(() =>
            {
                item.ProgressBar.Value = Math.Max(item.ProgressBar.Value, Math.Min(100, percent));
                item.StatusText.Text = percent < 100 ? $"Downloading {percent:0} %" : "Processing";
                UpdateOverallProgress();
            });
        }

        using var process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, e) => Read(e.Data);
        process.ErrorDataReceived += (_, e) => Read(e.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync(); // wartet auch, bis die Ausgabe vollständig gelesen ist
        if (process.ExitCode == 0) return file;
        error ??= $"yt-dlp ended with code {process.ExitCode}. See the log (Ctrl+3).";
        throw error.Contains("HTTP Error 403") ? new ForbiddenException(error) : new InvalidOperationException(error);
    }

    // ---- Playlist -------------------------------------------------------
    private void RefreshMp3List()
    {
        try
        {
            var files = Mp3Files();
            Mp3ListBox.Items.Clear();
            foreach (var file in files) Mp3ListBox.Items.Add(Path.GetFileName(file));
            Mp3Hint.Visibility = files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            Fail("The MP3 files cannot be listed", ex);
        }
    }

    private void CleanNames()
    {
        try
        {
            var renamed = new[] { DownloadsFolder, Path.Combine(DownloadsFolder, MusicFolder) }
                .Where(Directory.Exists).Sum(folder => CleanNames(folder, "*.mp3"));
            OverallStatusText.Text = renamed == 0 ? "All MP3 names are clean" : $"{renamed} MP3 files renamed";
            RefreshMp3List();
        }
        catch (Exception ex)
        {
            Fail("The names cannot be cleaned up", ex);
        }
    }

    private void CreatePlaylist()
    {
        try
        {
            var files = Mp3Files();
            if (files.Count == 0)
            {
                OverallStatusText.Text = "No MP3 files for a playlist";
                return;
            }

            var name = Regex.Replace(PlaylistNameTextBox.Text, "[^A-Za-z0-9]+", "_").Trim('_');
            if (name.Length == 0) name = "Downloads";
            using (var writer = new StreamWriter(Path.Combine(DownloadsFolder, $"{name}.m3u"), false, System.Text.Encoding.UTF8))
            {
                writer.WriteLine("#EXTM3U");
                foreach (var file in files)
                {
                    writer.WriteLine($"#EXTINF:-1,{Path.GetFileNameWithoutExtension(file)}");
                    writer.WriteLine(Path.GetRelativePath(DownloadsFolder, file));
                }
            }

            OverallStatusText.Text = $"Playlist created: {name}.m3u, {files.Count} {(files.Count == 1 ? "title" : "titles")}";
            Log(OverallStatusText.Text);
        }
        catch (Exception ex)
        {
            Fail("The playlist cannot be created", ex);
        }
    }

    // ---- Protokoll ------------------------------------------------------
    private void Fail(string what, Exception ex)
    {
        OverallStatusText.Text = $"{what}: {ex.Message}";
        Log($"{what}:{Environment.NewLine}{ex}");
    }

    public void Log(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => Log(message));
            return;
        }

        LogTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        LogTextBox.ScrollToEnd();
    }

    private sealed record PerItemUI(string Url, ProgressBar ProgressBar, TextBlock StatusText);
}
