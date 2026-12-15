using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace ModernClockWidget;

/// <summary>
/// Application entry point with single-instance enforcement.
/// </summary>
internal static class Program
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    private const int SwRestore = 9;

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, "ModernClockWidget_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            BringExistingInstanceToFront();
            return;
        }

        ApplicationConfiguration.Initialize();
        var manager = new DesktopWidgetManager();
        manager.Start();
        Application.Run(manager.Context);
    }

    private static void BringExistingInstanceToFront()
    {
        var current = Process.GetCurrentProcess();
        foreach (var proc in Process.GetProcessesByName(current.ProcessName))
        {
            if (proc.Id == current.Id) continue;
            if (proc.MainWindowHandle != IntPtr.Zero)
            {
                ShowWindow(proc.MainWindowHandle, SwRestore);
                SetForegroundWindow(proc.MainWindowHandle);
                break;
            }
        }
    }
}

public sealed record ColorOption(string Name, string Hex);

/// <summary>
/// Serializable configuration for an individual clock widget instance.
/// </summary>
public sealed class WidgetClockConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Theme { get; set; } = "Glass";
    public string AccentHex { get; set; } = "#38BDF8";
    public string BackgroundHex { get; set; } = "";
    public int Size { get; set; } = 240;
    public int Left { get; set; } = int.MinValue;
    public int Top { get; set; } = int.MinValue;
    public string TimeZoneIana { get; set; } = "Asia/Tehran";
    public string Label { get; set; } = "";
    public string LabelMode { get; set; } = "none"; // "none" | "timezone" | "custom"
    public string LabelStyle { get; set; } = "subtle"; // "subtle" | "bold"
    public bool ShowDate { get; set; } = true;
    public bool SmoothSeconds { get; set; } = true;
    public bool AlwaysOnTop { get; set; } = false;
    public bool LockPosition { get; set; } = false;
    public double Opacity { get; set; } = 1.0;

    public static readonly string[] Themes =
    [
        "Glass", "Neon", "SwissLight", "TitaniumChrono", "PastelClay",
        "ClassicLuxury", "RetroPilot", "MinimalFrosted"
    ];

    public static string ThemeLabel(string id) => id switch
    {
        "Glass" => "Glassmorphism",
        "Neon" => "Modern Neon",
        "SwissLight" => "Swiss Minimalist Light",
        "TitaniumChrono" => "Titanium Chronograph",
        "PastelClay" => "Pastel Claymorphism",
        "ClassicLuxury" => "Classic Luxury Gold",
        "RetroPilot" => "Retro Pilot",
        "MinimalFrosted" => "Minimal Frosted White",
        _ => id
    };

    public static readonly ColorOption[] AccentPalette =
    [
        new("Cyan", "#38BDF8"),
        new("Neon Violet", "#A855F7"),
        new("Rose", "#F43F5E"),
        new("Emerald", "#34D399"),
        new("Gold", "#EAB308"),
        new("Tangerine", "#F97316"),
        new("Swiss Red", "#DC2626"),
        new("Ice White", "#F8FAFC"),
    ];

    public static readonly ColorOption[] BackgroundPalette =
    [
        new("Theme Default", ""),
        new("Clay Base", "#F0F4F9"),
        new("Clay Blue", "#DBEAFE"),
        new("Clay Mint", "#DCFCE7"),
        new("Clay Lavender", "#F3E8FF"),
        new("Clay Cyan", "#CFFAFE"),
        new("Clay Amber", "#FEF3C7"),
        new("Clay Rose", "#FFE4E6"),
        new("Midnight Navy", "#0F172A"),
        new("Charcoal Dark", "#18181B"),
        new("Deep Obsidian", "#090D16"),
    ];
}

/// <summary>
/// Root settings container persisted to %AppData%\ModernClockWidget\settings.json.
/// </summary>
public sealed class WidgetAppSettings
{
    public List<WidgetClockConfig> Clocks { get; set; } = [];
}

/// <summary>
/// Handles atomic settings persistence and Windows Startup registry registration.
/// </summary>
internal static class WidgetSettingsStore
{
    private const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupName = "ModernClockWidget";

    private static readonly string AppDataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ModernClockWidget");

    private static readonly string FilePath = Path.Combine(AppDataDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
    };

    public static WidgetAppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<WidgetAppSettings>(File.ReadAllText(FilePath), JsonOpts);
                if (loaded is { Clocks.Count: > 0 }) return loaded;
            }
        }
        catch { }

        return new WidgetAppSettings { Clocks = [new WidgetClockConfig()] };
    }

    public static void Save(WidgetAppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(AppDataDir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(settings, JsonOpts));
            File.Move(tmp, FilePath, overwrite: true);
        }
        catch { }
    }

    public static bool IsStartupEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
            return key?.GetValue(StartupName) is string s && !string.IsNullOrWhiteSpace(s);
        }
        catch { return false; }
    }

    public static void SetStartup(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
            if (key is null) return;
            if (enabled)
            {
                var exe = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exe))
                {
                    key.SetValue(StartupName, $"\"{exe}\"");
                }
            }
            else
            {
                key.DeleteValue(StartupName, false);
            }
        }
        catch { }
    }
}

/// <summary>
/// Coordinates all active clock widget windows, the shared WebView2 environment,
/// the system tray icon, and the Show Desktop Z-order guard.
/// </summary>
internal sealed class DesktopWidgetManager
{
    private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    public ApplicationContext Context { get; } = new();
    private readonly WidgetAppSettings _settings;
    private readonly List<ClockWidgetForm> _forms = [];
    private Task<CoreWebView2Environment>? _envTask;
    private NotifyIcon? _trayIcon;
    private Icon? _appIcon;
    private string? _wwwDir;
    private IntPtr _fgHook;
    private WinEventDelegate? _fgDelegate;
    private System.Windows.Forms.Timer? _desktopGuardTimer;
    private readonly StringBuilder _classBuf = new(64);

    public int ClockCount => _forms.Count;

    public DesktopWidgetManager()
    {
        _settings = WidgetSettingsStore.Load();
    }

    public void Start()
    {
        _appIcon = CreateClockIcon();
        EnsureExtractedAssets();
        InitTrayIcon();
        InstallDesktopPinHook();

        foreach (var cfg in _settings.Clocks)
        {
            SpawnWidget(cfg);
        }
    }

    /// <summary>
    /// Keeps clock widgets visible above the desktop wallpaper when Win+D / Show Desktop is triggered.
    /// </summary>
    private void InstallDesktopPinHook()
    {
        _fgDelegate = OnWinEvent;
        _fgHook = SetWinEventHook(0x0003, 0x0017, IntPtr.Zero, _fgDelegate, 0, 0, 0);

        // Low-frequency fallback guard (1s); instant transitions are handled by SetWinEventHook.
        _desktopGuardTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _desktopGuardTimer.Tick += (_, _) => EnsureAboveDesktop();
        _desktopGuardTimer.Start();
    }

    private void OnWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (eventType is 0x0003 or 0x0016 or 0x0017)
        {
            EnsureAboveDesktop();
        }
    }

    private void EnsureAboveDesktop()
    {
        const uint flags = 0x0001 | 0x0002 | 0x0010; // SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE
        bool desktopActive = IsDesktopShowing();

        foreach (var form in _forms)
        {
            if (form.IsDisposed || !form.IsHandleCreated) continue;

            if (IsIconic(form.Handle) || form.WindowState == FormWindowState.Minimized || !IsWindowVisible(form.Handle))
            {
                ShowWindow(form.Handle, 9); // SW_RESTORE
                ShowWindow(form.Handle, 4); // SW_SHOWNOACTIVATE
            }

            if (form.Config.AlwaysOnTop)
            {
                form.IsTemporarilyTopMost = false;
                SetWindowPos(form.Handle, new IntPtr(-1), 0, 0, 0, 0, flags); // HWND_TOPMOST
            }
            else if (desktopActive)
            {
                // Keep widget visible while Show Desktop is active (no visible app windows).
                if (!form.IsTemporarilyTopMost)
                {
                    form.IsTemporarilyTopMost = true;
                    SetWindowPos(form.Handle, new IntPtr(-1), 0, 0, 0, 0, flags); // HWND_TOPMOST
                }
            }
            else if (form.IsTemporarilyTopMost)
            {
                // An app just opened or restored: drop the widget behind all normal windows.
                form.IsTemporarilyTopMost = false;
                SetWindowPos(form.Handle, new IntPtr(-2), 0, 0, 0, 0, flags); // HWND_NOTOPMOST
                SetWindowPos(form.Handle, new IntPtr(1), 0, 0, 0, 0, flags);  // HWND_BOTTOM
            }
        }
    }

    private bool IsDesktopShowing()
    {
        // Only treat Show Desktop as active when no normal, non-minimized, non-cloaked app window is visible.
        bool anyAppVisible = false;

        EnumWindows((hWnd, _) =>
        {
            for (int i = 0; i < _forms.Count; i++)
            {
                if (_forms[i].IsHandleCreated && _forms[i].Handle == hWnd) return true;
            }
            if (!IsWindowVisible(hWnd) || IsIconic(hWnd)) return true;

            long exStyle = GetWindowLongPtr(hWnd, -20).ToInt64(); // GWL_EXSTYLE
            if ((exStyle & 0x00000080L) != 0) return true; // skip WS_EX_TOOLWINDOW

            if (DwmGetWindowAttribute(hWnd, 14 /* DWMWA_CLOAKED */, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
            {
                return true;
            }

            _classBuf.Clear();
            if (GetClassName(hWnd, _classBuf, _classBuf.Capacity) > 0)
            {
                string cls = _classBuf.ToString();
                if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow")
                {
                    return true;
                }
            }

            anyAppVisible = true;
            return false; // stop enumerating early
        }, IntPtr.Zero);

        return !anyAppVisible;
    }

    /// <summary>
    /// Shares a single WebView2 environment and renderer process across all clock widgets to minimize RAM usage.
    /// </summary>
    public Task<CoreWebView2Environment> GetSharedEnvAsync()
    {
        if (_envTask is null)
        {
            var userDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ModernClockWidget",
                "WebView2");
            var options = new CoreWebView2EnvironmentOptions("--renderer-process-limit=1");
            _envTask = CoreWebView2Environment.CreateAsync(null, userDataDir, options);
        }
        return _envTask;
    }

    public string WwwDir => _wwwDir ?? string.Empty;

    public int GetClockIndex(string id) => Math.Max(0, _settings.Clocks.FindIndex(c => c.Id == id));

    public void AddNewClock()
    {
        var last = _settings.Clocks.LastOrDefault();
        int idx = last is null ? 0 : Array.IndexOf(WidgetClockConfig.Themes, last.Theme);
        string nextTheme = WidgetClockConfig.Themes[(idx + 1) % WidgetClockConfig.Themes.Length];

        var cfg = new WidgetClockConfig
        {
            Theme = nextTheme,
            AccentHex = nextTheme == "SwissLight" ? "#DC2626" : "#38BDF8",
            Size = last?.Size ?? 240
        };
        _settings.Clocks.Add(cfg);
        SpawnWidget(cfg);
        Save();
    }

    public void RemoveClock(string id)
    {
        if (_forms.Count <= 1) return;
        var form = _forms.FirstOrDefault(f => f.Config.Id == id);
        if (form is null) return;
        _forms.Remove(form);
        _settings.Clocks.RemoveAll(c => c.Id == id);
        form.Close();
        form.Dispose();
        Save();
    }

    public void Save() => WidgetSettingsStore.Save(_settings);

    public void ExitAll()
    {
        Save();
        _desktopGuardTimer?.Stop();
        _desktopGuardTimer?.Dispose();
        if (_fgHook != IntPtr.Zero)
        {
            UnhookWinEvent(_fgHook);
            _fgHook = IntPtr.Zero;
        }
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _appIcon?.Dispose();
        foreach (var f in _forms.ToList())
        {
            f.Close();
            f.Dispose();
        }
        Context.ExitThread();
    }

    private void SpawnWidget(WidgetClockConfig cfg)
    {
        var form = new ClockWidgetForm(cfg, this);
        _forms.Add(form);
        form.Show();
    }

    private void EnsureExtractedAssets()
    {
        _wwwDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ModernClockWidget",
            "www");
        Directory.CreateDirectory(_wwwDir);

        var asm = Assembly.GetExecutingAssembly();
        foreach (var file in new[] { "index.html", "styles.css", "app.js" })
        {
            using var stream = asm.GetManifestResourceStream($"ModernClockWidget.{file}");
            if (stream is null) continue;
            using var reader = new StreamReader(stream);
            string content = reader.ReadToEnd();
            string dest = Path.Combine(_wwwDir, file);
            try
            {
                if (!File.Exists(dest) || File.ReadAllText(dest) != content)
                {
                    File.WriteAllText(dest, content);
                }
            }
            catch (IOException) { }
        }
    }

    private void InitTrayIcon()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Add New Clock", null, (_, _) => AddNewClock());
        menu.Items.Add("Bring All to Front", null, (_, _) =>
        {
            foreach (var f in _forms) f.Activate();
        });
        menu.Items.Add(new ToolStripSeparator());

        var startupItem = new ToolStripMenuItem("Run at Windows Startup")
        {
            Checked = WidgetSettingsStore.IsStartupEnabled(),
            CheckOnClick = true
        };
        startupItem.CheckedChanged += (_, _) => WidgetSettingsStore.SetStartup(startupItem.Checked);
        menu.Items.Add(startupItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit All", null, (_, _) => ExitAll());

        _trayIcon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "Windows 11 Analog Clock Widgets",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) =>
        {
            foreach (var f in _forms) f.Activate();
        };
    }

    private static Icon CreateClockIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using var bgBrush = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var ringPen = new Pen(Color.FromArgb(34, 197, 94), 2.5f);
        g.FillEllipse(bgBrush, 2, 2, 28, 28);
        g.DrawEllipse(ringPen, 2, 2, 28, 28);

        using var handPen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var secPen = new Pen(Color.FromArgb(244, 63, 94), 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(handPen, 16, 16, 16, 8);
        g.DrawLine(handPen, 16, 16, 22, 16);
        g.DrawLine(secPen, 16, 16, 11, 21);

        return Icon.FromHandle(bmp.GetHicon());
    }
}

/// <summary>
/// Frameless, DWM-transparent WinForms window hosting a single WebView2 clock instance.
/// </summary>
internal sealed class ClockWidgetForm : Form
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left, Right, Top, Bottom;
    }

    private static readonly (string Display, string Iana, string Label)[] QuickZones =
    [
        ("Tehran (IRST)", "Asia/Tehran", "TEHRAN"),
        ("Dubai (GST)", "Asia/Dubai", "DUBAI"),
        ("London (GMT/BST)", "Europe/London", "LONDON"),
        ("Berlin (CET/CEST)", "Europe/Berlin", "BERLIN"),
        ("New York (EST/EDT)", "America/New_York", "NYC"),
        ("Tokyo (JST)", "Asia/Tokyo", "TOKYO"),
        ("UTC", "UTC", "UTC")
    ];

    private readonly DesktopWidgetManager _manager;
    private readonly WebView2 _webView;
    private ContextMenuStrip? _activeMenu;
    private bool _webReady;
    private bool _menuOpen;
    public bool IsTemporarilyTopMost { get; set; }
    public WidgetClockConfig Config { get; }

    public ClockWidgetForm(WidgetClockConfig config, DesktopWidgetManager manager)
    {
        Config = config;
        _manager = manager;

        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Transparent;

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.Transparent
        };
        Controls.Add(_webView);

        ApplyBounds();
        Load += OnLoad;
        Activated += (_, _) => KeepBehindAppsIfNeeded();
    }

    /// <summary>
    /// Keeps the widget behind normal application windows after being clicked or dragged.
    /// </summary>
    private void KeepBehindAppsIfNeeded()
    {
        if (Config.AlwaysOnTop || IsTemporarilyTopMost || _menuOpen || !IsHandleCreated) return;
        const uint flags = 0x0001 | 0x0002 | 0x0010; // SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE
        SetWindowPos(Handle, new IntPtr(1), 0, 0, 0, 0, flags); // HWND_BOTTOM
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW: excludes from Alt+Tab and prevents standard minimize
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int wmSysCommand = 0x0112;
        const int scMinimize = 0xF020;
        const int wmSize = 0x0005;
        const int sizeMinimized = 1;

        if (m.Msg == wmSysCommand && ((m.WParam.ToInt64() & 0xFFF0) == scMinimize))
        {
            return;
        }
        base.WndProc(ref m);
        if (m.Msg == wmSize && m.WParam == (IntPtr)sizeMinimized)
        {
            WindowState = FormWindowState.Normal;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Disable DWM non-client rendering/shadow and border so no square halo appears while keeping smooth anti-aliased edges.
        int ncPolicy = 1; // DWMNCRP_DISABLED
        DwmSetWindowAttribute(Handle, 2 /* DWMWA_NCRENDERING_POLICY */, ref ncPolicy, sizeof(int));
        int noBorder = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE (Windows 11)
        DwmSetWindowAttribute(Handle, 34 /* DWMWA_BORDER_COLOR */, ref noBorder, sizeof(int));
        var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        DwmExtendFrameIntoClientArea(Handle, ref margins);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Color.Transparent);
    }

    private async void OnLoad(object? sender, EventArgs e)
    {
        ClampToScreen();
        try
        {
            var env = await _manager.GetSharedEnvAsync();
            await _webView.EnsureCoreWebView2Async(env);

            var core = _webView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;

            core.SetVirtualHostNameToFolderMapping(
                "clock.local",
                _manager.WwwDir,
                CoreWebView2HostResourceAccessKind.Allow);

            core.WebMessageReceived += OnWebMessageReceived;
            core.DOMContentLoaded += (_, _) =>
            {
                _webReady = true;
                PushConfig();
            };

            core.Navigate("https://clock.local/index.html?widget=1");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Widget error:\n{ex.Message}", "ModernClockWidget", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.TryGetWebMessageAsString());
            var root = doc.RootElement;
            string? type = root.TryGetProperty("type", out var t) ? t.GetString() : null;

            if (type == "move")
            {
                if (Config.LockPosition) return;
                double scale = DeviceDpi > 0 ? DeviceDpi / 96.0 : 1.0;
                int dx = (int)Math.Round(root.GetProperty("dx").GetDouble() * scale);
                int dy = (int)Math.Round(root.GetProperty("dy").GetDouble() * scale);
                Left += dx;
                Top += dy;
                ClampToScreen();
            }
            else if (type == "moveEnd")
            {
                ClampToScreen();
                KeepBehindAppsIfNeeded();
                _manager.Save();
            }
            else if (type == "menu")
            {
                BeginInvoke(ShowMenu);
            }
        }
        catch { }
    }

    private void ApplyBounds()
    {
        Width = Config.Size;
        Height = Config.Size;
        TopMost = Config.AlwaysOnTop;
        Opacity = Math.Clamp(Config.Opacity, 0.25, 1.0);

        if (Config.Left != int.MinValue && Config.Top != int.MinValue)
        {
            Left = Config.Left;
            Top = Config.Top;
        }
        else
        {
            var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
            const int margin = 16;
            int idx = _manager.GetClockIndex(Config.Id);
            int step = Config.Size + 16;
            int cols = Math.Max(1, (wa.Width - margin * 2) / step);
            int col = idx % cols;
            int row = idx / cols;

            Left = wa.Right - Width - margin - col * step;
            Top = wa.Top + margin + row * step;
        }
        ClampToScreen();
    }

    /// <summary>
    /// Clamps the widget form inside the current monitor's WorkingArea so it stays close to edges without clipping.
    /// </summary>
    private void ClampToScreen()
    {
        const int safeMargin = 0;
        var center = new Point(Left + Width / 2, Top + Height / 2);
        var wa = Screen.FromPoint(center).WorkingArea;

        int minX = wa.Left + safeMargin;
        int minY = wa.Top + safeMargin;
        int maxX = Math.Max(minX, wa.Right - Width - safeMargin);
        int maxY = Math.Max(minY, wa.Bottom - Height - safeMargin);

        Left = Math.Clamp(Left, minX, maxX);
        Top = Math.Clamp(Top, minY, maxY);
        Config.Left = Left;
        Config.Top = Top;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _activeMenu?.Dispose();
            _webView.Dispose();
        }
        base.Dispose(disposing);
    }

    private void PushConfig()
    {
        if (!_webReady || _webView.CoreWebView2 is null) return;
        var payload = new
        {
            id = Config.Id,
            theme = Config.Theme,
            accent = Config.AccentHex,
            bg = Config.BackgroundHex,
            size = Config.Size,
            left = 0,
            top = 0,
            timeZone = Config.TimeZoneIana,
            label = Config.Label,
            labelMode = Config.LabelMode,
            labelStyle = Config.LabelStyle,
            showDate = Config.ShowDate,
            smoothSeconds = Config.SmoothSeconds,
            lockPosition = Config.LockPosition,
            opacity = 1.0
        };
        string json = JsonSerializer.Serialize(payload);
        _ = _webView.ExecuteScriptAsync($"window.applyWidgetConfig({json});");
    }

    private void ShowMenu()
    {
        _activeMenu?.Dispose();
        var menu = new ContextMenuStrip
        {
            Renderer = new ModernDarkMenuRenderer(),
            BackColor = Color.FromArgb(28, 28, 34),
            ForeColor = Color.FromArgb(244, 244, 245),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
            ShowImageMargin = true,
            ShowCheckMargin = true,
            Padding = new Padding(4)
        };
        _activeMenu = menu;

        var themeMenu = new ToolStripMenuItem("Theme");
        foreach (var t in WidgetClockConfig.Themes)
        {
            var item = new ToolStripMenuItem(WidgetClockConfig.ThemeLabel(t)) { Checked = Config.Theme == t };
            item.Click += (_, _) =>
            {
                Config.Theme = t;
                if (t == "SwissLight" && Config.AccentHex == "#38BDF8") Config.AccentHex = "#DC2626";
                PushConfig();
                _manager.Save();
            };
            themeMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(themeMenu);

        var accentMenu = new ToolStripMenuItem("Second Hand Color");
        foreach (var opt in WidgetClockConfig.AccentPalette)
        {
            var item = new ToolStripMenuItem(opt.Name, MakeSwatch(opt.Hex))
            {
                Checked = string.Equals(Config.AccentHex, opt.Hex, StringComparison.OrdinalIgnoreCase)
            };
            item.Click += (_, _) =>
            {
                Config.AccentHex = opt.Hex;
                PushConfig();
                _manager.Save();
            };
            accentMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(accentMenu);

        var bgMenu = new ToolStripMenuItem("Background Color");
        foreach (var opt in WidgetClockConfig.BackgroundPalette)
        {
            var item = new ToolStripMenuItem(opt.Name, string.IsNullOrEmpty(opt.Hex) ? null : MakeSwatch(opt.Hex))
            {
                Checked = string.Equals(Config.BackgroundHex, opt.Hex, StringComparison.OrdinalIgnoreCase)
            };
            item.Click += (_, _) =>
            {
                Config.BackgroundHex = opt.Hex;
                PushConfig();
                _manager.Save();
            };
            bgMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(bgMenu);

        var tzMenu = new ToolStripMenuItem("Time Zone");
        foreach (var (display, iana, label) in QuickZones)
        {
            var item = new ToolStripMenuItem(display) { Checked = Config.TimeZoneIana == iana };
            item.Click += (_, _) =>
            {
                Config.TimeZoneIana = iana;
                Config.Label = label;
                PushConfig();
                _manager.Save();
            };
            tzMenu.DropDownItems.Add(item);
        }
        tzMenu.DropDownItems.Add(new ToolStripSeparator());
        var customTz = new ToolStripMenuItem("Custom Label & Time Zone...");
        customTz.Click += (_, _) => OpenTzDialog();
        tzMenu.DropDownItems.Add(customTz);
        menu.Items.Add(tzMenu);

        // Label submenu (Off / Time Zone Name / Custom + Subtle / Bold)
        var labelMenu = new ToolStripMenuItem("Label");
        var lblOff = new ToolStripMenuItem("Off (No Label)") { Checked = Config.LabelMode == "none" };
        lblOff.Click += (_, _) => { Config.LabelMode = "none"; PushConfig(); _manager.Save(); };
        labelMenu.DropDownItems.Add(lblOff);

        var lblTz = new ToolStripMenuItem("Use Time Zone Name") { Checked = Config.LabelMode == "timezone" };
        lblTz.Click += (_, _) => { Config.LabelMode = "timezone"; PushConfig(); _manager.Save(); };
        labelMenu.DropDownItems.Add(lblTz);

        var lblCustom = new ToolStripMenuItem("Custom Name...") { Checked = Config.LabelMode == "custom" };
        lblCustom.Click += (_, _) => OpenTzDialog();
        labelMenu.DropDownItems.Add(lblCustom);

        labelMenu.DropDownItems.Add(new ToolStripSeparator());

        var lblSubtle = new ToolStripMenuItem("Subtle (Faint)") { Checked = Config.LabelStyle != "bold" };
        lblSubtle.Click += (_, _) => { Config.LabelStyle = "subtle"; PushConfig(); _manager.Save(); };
        labelMenu.DropDownItems.Add(lblSubtle);

        var lblBold = new ToolStripMenuItem("Bold (Strong)") { Checked = Config.LabelStyle == "bold" };
        lblBold.Click += (_, _) => { Config.LabelStyle = "bold"; PushConfig(); _manager.Save(); };
        labelMenu.DropDownItems.Add(lblBold);

        menu.Items.Add(labelMenu);

        var sizeMenu = new ToolStripMenuItem("Size");
        foreach (var s in new[] { 160, 220, 240, 280, 340 })
        {
            var item = new ToolStripMenuItem($"{s} px") { Checked = Config.Size == s };
            item.Click += (_, _) =>
            {
                Config.Size = s;
                Width = s;
                Height = s;
                ClampToScreen();
                PushConfig();
                _manager.Save();
            };
            sizeMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(sizeMenu);

        var opMenu = new ToolStripMenuItem("Opacity");
        foreach (var o in new[] { 1.0, 0.85, 0.70, 0.50 })
        {
            var item = new ToolStripMenuItem($"{(int)(o * 100)}%") { Checked = Math.Abs(Config.Opacity - o) < 0.05 };
            item.Click += (_, _) =>
            {
                Config.Opacity = o;
                Opacity = o;
                _manager.Save();
            };
            opMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(opMenu);

        menu.Items.Add(new ToolStripSeparator());

        AddToggle(menu, "Show Date", Config.ShowDate, v => { Config.ShowDate = v; PushConfig(); _manager.Save(); });
        AddToggle(menu, "Smooth Second Hand", Config.SmoothSeconds, v => { Config.SmoothSeconds = v; PushConfig(); _manager.Save(); });
        AddToggle(menu, "Always on Top", Config.AlwaysOnTop, v => { Config.AlwaysOnTop = v; TopMost = v; _manager.Save(); });
        AddToggle(menu, "Lock Position", Config.LockPosition, v => { Config.LockPosition = v; _manager.Save(); });

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Add New Clock", null, (_, _) => _manager.AddNewClock());
        var removeItem = new ToolStripMenuItem("Remove This Clock") { Enabled = _manager.ClockCount > 1 };
        removeItem.Click += (_, _) => _manager.RemoveClock(Config.Id);
        menu.Items.Add(removeItem);

        menu.Items.Add(new ToolStripSeparator());
        AddToggle(menu, "Run at Windows Startup", WidgetSettingsStore.IsStartupEnabled(), WidgetSettingsStore.SetStartup);
        menu.Items.Add("About (GitHub)", null, (_, _) => OpenGitHubPage());
        menu.Items.Add("Exit All", null, (_, _) => _manager.ExitAll());

        _menuOpen = true;
        menu.Closed += (_, _) => _menuOpen = false;
        SetForegroundWindow(Handle);
        menu.Show(Cursor.Position);
    }

    /// <summary>
    /// Opens the project's GitHub repository in the default browser.
    /// </summary>
    private static void OpenGitHubPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://github.com/AmirRezaEskandarani/windows-clock-widget-modern")
            {
                UseShellExecute = true
            });
        }
        catch { }
    }

    private void OpenTzDialog()
    {
        using var dlg = new Form
        {
            Text = "Time Zone & Label",
            Width = 380,
            Height = 220,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = Color.FromArgb(24, 24, 27),
            ForeColor = Color.White
        };

        var lbl1 = new Label { Text = "City Label (e.g. TEHRAN, NYC):", Left = 16, Top = 16, Width = 330 };
        var txtLabel = new TextBox { Left = 16, Top = 38, Width = 330, Text = Config.Label, BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.White };
        var lbl2 = new Label { Text = "IANA Time Zone (e.g. Asia/Tehran, Europe/London):", Left = 16, Top = 74, Width = 330 };
        var txtTz = new TextBox { Left = 16, Top = 96, Width = 330, Text = Config.TimeZoneIana, BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.White };

        var btnOk = new Button { Text = "Apply", Left = 266, Top = 136, Width = 80, DialogResult = DialogResult.OK, BackColor = Color.FromArgb(2, 132, 199), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var btnCancel = new Button { Text = "Cancel", Left = 178, Top = 136, Width = 80, DialogResult = DialogResult.Cancel, BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };

        dlg.Controls.AddRange([lbl1, txtLabel, lbl2, txtTz, btnOk, btnCancel]);
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            Config.Label = txtLabel.Text.Trim();
            Config.LabelMode = string.IsNullOrEmpty(Config.Label) ? "none" : "custom";
            if (!string.IsNullOrWhiteSpace(txtTz.Text)) Config.TimeZoneIana = txtTz.Text.Trim();
            PushConfig();
            _manager.Save();
        }
    }

    private static void AddToggle(ContextMenuStrip menu, string text, bool current, Action<bool> onChanged)
    {
        var item = new ToolStripMenuItem(text) { Checked = current, CheckOnClick = true };
        item.Click += (_, _) => onChanged(item.Checked);
        menu.Items.Add(item);
    }

    private static Bitmap MakeSwatch(string hex)
    {
        var bmp = new Bitmap(14, 14);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        using var brush = new SolidBrush(ColorTranslator.FromHtml(hex));
        using var pen = new Pen(Color.Gray, 1f);
        g.FillEllipse(brush, 1, 1, 11, 11);
        g.DrawEllipse(pen, 1, 1, 11, 11);
        return bmp;
    }
}

/// <summary>
/// Custom dark-themed renderer for the WinForms right-click context menu.
/// </summary>
internal sealed class ModernDarkMenuRenderer : ToolStripProfessionalRenderer
{
    public ModernDarkMenuRenderer() : base(new ModernDarkColorTable())
    {
        RoundedEdges = true;
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled
            ? Color.FromArgb(244, 244, 245)
            : Color.FromArgb(113, 113, 122);
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Color.FromArgb(161, 161, 170);
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var rect = e.ImageRectangle;
        using var pen = new Pen(Color.FromArgb(56, 189, 248), 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.DrawLines(pen, new Point[]
        {
            new(rect.Left + 3, rect.Top + rect.Height / 2),
            new(rect.Left + rect.Width / 2 - 1, rect.Bottom - 4),
            new(rect.Right - 3, rect.Top + 4)
        });
    }
}

/// <summary>
/// Color table defining dark Windows 11 surfaces and hover states for <see cref="ModernDarkMenuRenderer"/>.
/// </summary>
internal sealed class ModernDarkColorTable : ProfessionalColorTable
{
    private static readonly Color Bg = Color.FromArgb(28, 28, 34);
    private static readonly Color Hover = Color.FromArgb(48, 52, 66);
    private static readonly Color Border = Color.FromArgb(63, 63, 74);

    public override Color ToolStripDropDownBackground => Bg;
    public override Color ImageMarginGradientBegin => Bg;
    public override Color ImageMarginGradientMiddle => Bg;
    public override Color ImageMarginGradientEnd => Bg;
    public override Color MenuBorder => Border;
    public override Color MenuItemBorder => Color.Transparent;
    public override Color MenuItemSelected => Hover;
    public override Color MenuItemSelectedGradientBegin => Hover;
    public override Color MenuItemSelectedGradientEnd => Hover;
    public override Color MenuItemPressedGradientBegin => Hover;
    public override Color MenuItemPressedGradientEnd => Hover;
    public override Color SeparatorDark => Border;
    public override Color SeparatorLight => Color.Transparent;
}
