using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Reflection;
using Microsoft.Win32;

namespace ModernClockWidgetSetup;

/// <summary>
/// Entry point for the self-contained Windows Setup Wizard and Uninstaller.
/// </summary>
internal static class Program
{
    internal const string AppName = "Windows 11 Analog Clock Widgets";
    internal const string AppVersion = "1.0.3";
    internal const string UninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ModernClockWidget";
    internal const string RunKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    internal const string StartupValueName = "ModernClockWidget";

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Any(a => string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            RunUninstall();
            return;
        }

        Application.Run(new SetupForm());
    }

    /// <summary>
    /// Removes installed files, shortcuts, startup entry, and Windows Uninstall registration.
    /// </summary>
    private static void RunUninstall()
    {
        var confirm = MessageBox.Show(
            $"Remove {AppName} from your computer?",
            "Uninstall",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        try
        {
            foreach (var p in Process.GetProcessesByName("ModernClockWidget"))
            {
                p.Kill(true);
            }
        }
        catch { }

        var installDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "ModernClockWidget");

        try
        {
            using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, true);
            runKey?.DeleteValue(StartupValueName, false);
        }
        catch { }

        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false);
        }
        catch { }

        DeleteShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Analog Clock Widgets.lnk");
        DeleteShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Analog Clock Widgets"), "Analog Clock Widgets.lnk");
        DeleteShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Analog Clock Widgets"), "Usage Guide.lnk");

        try
        {
            if (Directory.Exists(installDir))
            {
                Directory.Delete(installDir, recursive: true);
            }
        }
        catch { }

        MessageBox.Show($"{AppName} has been uninstalled.", "Uninstall Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static void DeleteShortcut(string folder, string fileName)
    {
        try
        {
            var path = Path.Combine(folder, fileName);
            if (File.Exists(path)) File.Delete(path);
        }
        catch { }
    }
}

/// <summary>
/// Dark-themed Windows 11 installer wizard UI.
/// </summary>
internal sealed class SetupForm : Form
{
    private readonly TextBox _pathBox;
    private readonly CheckBox _chkDesktop;
    private readonly CheckBox _chkStartMenu;
    private readonly CheckBox _chkStartup;
    private readonly CheckBox _chkLaunch;
    private readonly Button _btnInstall;
    private readonly ProgressBar _progress;
    private readonly Label _statusLabel;

    public SetupForm()
    {
        Text = $"{Program.AppName} Setup";
        Width = 480;
        Height = 380;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(20, 22, 29);
        ForeColor = Color.FromArgb(244, 244, 245);
        Font = new Font("Segoe UI", 9.5f);
        Icon = CreateIcon();

        var title = new Label
        {
            Text = Program.AppName,
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = Color.White,
            Left = 24,
            Top = 20,
            Width = 420,
            Height = 30
        };

        var subtitle = new Label
        {
            Text = $"Version {Program.AppVersion}  •  8 Themes, Multi-Clock & Time Zones",
            ForeColor = Color.FromArgb(148, 163, 184),
            Left = 24,
            Top = 52,
            Width = 420,
            Height = 20
        };

        var pathLbl = new Label
        {
            Text = "Install Location:",
            ForeColor = Color.FromArgb(203, 213, 225),
            Left = 24,
            Top = 88,
            Width = 420,
            Height = 20
        };

        string defaultDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "ModernClockWidget");

        _pathBox = new TextBox
        {
            Text = defaultDir,
            Left = 24,
            Top = 110,
            Width = 340,
            BackColor = Color.FromArgb(34, 37, 48),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var btnBrowse = new Button
        {
            Text = "Browse...",
            Left = 372,
            Top = 109,
            Width = 76,
            Height = 25,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(45, 49, 62),
            ForeColor = Color.White
        };
        btnBrowse.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog { SelectedPath = _pathBox.Text };
            if (fbd.ShowDialog(this) == DialogResult.OK) _pathBox.Text = fbd.SelectedPath;
        };

        _chkDesktop = new CheckBox { Text = "Create Desktop Shortcut", Checked = true, Left = 24, Top = 150, Width = 220, ForeColor = Color.White };
        _chkStartMenu = new CheckBox { Text = "Create Start Menu Shortcut", Checked = true, Left = 24, Top = 178, Width = 220, ForeColor = Color.White };
        _chkStartup = new CheckBox { Text = "Run at Windows Startup", Checked = true, Left = 24, Top = 206, Width = 220, ForeColor = Color.White };
        _chkLaunch = new CheckBox { Text = "Launch after installation", Checked = true, Left = 24, Top = 234, Width = 220, ForeColor = Color.White };

        _progress = new ProgressBar
        {
            Left = 24,
            Top = 272,
            Width = 424,
            Height = 10,
            Style = ProgressBarStyle.Continuous
        };

        _statusLabel = new Label
        {
            Text = "Ready to install.",
            ForeColor = Color.FromArgb(148, 163, 184),
            Left = 24,
            Top = 290,
            Width = 260,
            Height = 22
        };

        _btnInstall = new Button
        {
            Text = "Install",
            Left = 348,
            Top = 292,
            Width = 100,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(2, 132, 199),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        _btnInstall.FlatAppearance.BorderSize = 0;
        _btnInstall.Click += (_, _) => RunInstall();

        Controls.AddRange([title, subtitle, pathLbl, _pathBox, btnBrowse, _chkDesktop, _chkStartMenu, _chkStartup, _chkLaunch, _progress, _statusLabel, _btnInstall]);
        AcceptButton = _btnInstall;
    }

    private void RunInstall()
    {
        _btnInstall.Enabled = false;
        string targetDir = _pathBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(targetDir))
        {
            MessageBox.Show("Please select a valid install folder.", "Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _btnInstall.Enabled = true;
            return;
        }

        try
        {
            _statusLabel.Text = "Stopping running instances...";
            _progress.Value = 15;
            foreach (var p in Process.GetProcessesByName("ModernClockWidget"))
            {
                try { p.Kill(true); p.WaitForExit(2000); } catch { }
            }
            Thread.Sleep(250);

            _statusLabel.Text = "Extracting application files...";
            _progress.Value = 45;
            Directory.CreateDirectory(targetDir);
            Directory.CreateDirectory(Path.Combine(targetDir, "fonts"));

            ExtractBinary("ModernClockWidgetSetup.ModernClockWidget.exe", Path.Combine(targetDir, "ModernClockWidget.exe"));
            ExtractBinary("ModernClockWidgetSetup.guide.html", Path.Combine(targetDir, "guide.html"));
            ExtractBinary("ModernClockWidgetSetup.Vazirmatn.woff2", Path.Combine(targetDir, "fonts", "Vazirmatn.woff2"));

            string exePath = Path.Combine(targetDir, "ModernClockWidget.exe");
            string guidePath = Path.Combine(targetDir, "guide.html");

            // Copy Setup itself as Uninstaller
            string? selfExe = Environment.ProcessPath;
            string uninstallerPath = Path.Combine(targetDir, "Uninstall.exe");
            if (!string.IsNullOrEmpty(selfExe) && File.Exists(selfExe))
            {
                File.Copy(selfExe, uninstallerPath, overwrite: true);
            }

            _statusLabel.Text = "Creating shortcuts...";
            _progress.Value = 75;

            if (_chkDesktop.Checked)
            {
                CreateShortcut(
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Analog Clock Widgets.lnk"),
                    exePath,
                    targetDir);
            }

            if (_chkStartMenu.Checked)
            {
                string startFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Analog Clock Widgets");
                Directory.CreateDirectory(startFolder);
                CreateShortcut(Path.Combine(startFolder, "Analog Clock Widgets.lnk"), exePath, targetDir);
                CreateShortcut(Path.Combine(startFolder, "Usage Guide.lnk"), guidePath, targetDir);
            }

            if (_chkStartup.Checked)
            {
                using var runKey = Registry.CurrentUser.OpenSubKey(Program.RunKeyPath, true);
                runKey?.SetValue(Program.StartupValueName, $"\"{exePath}\"");
            }

            // Register in Windows Installed Apps
            using (var uninst = Registry.CurrentUser.CreateSubKey(Program.UninstallKeyPath))
            {
                uninst.SetValue("DisplayName", Program.AppName);
                uninst.SetValue("DisplayVersion", Program.AppVersion);
                uninst.SetValue("Publisher", "AmirRezaEskandarani");
                uninst.SetValue("InstallLocation", targetDir);
                uninst.SetValue("UninstallString", $"\"{uninstallerPath}\" --uninstall");
                uninst.SetValue("NoModify", 1);
                uninst.SetValue("NoRepair", 1);
            }

            _progress.Value = 100;
            _statusLabel.Text = "Installation complete!";

            if (_chkLaunch.Checked)
            {
                Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
            }

            MessageBox.Show("Installation completed successfully!", "Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Installation failed:\n{ex.Message}", "Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _btnInstall.Enabled = true;
        }
    }

    private static void ExtractBinary(string resourceName, string destinationPath)
    {
        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing embedded resource: {resourceName}");
        using var fs = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.CopyTo(fs);
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null) return;
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetPath;
        shortcut.WorkingDirectory = workingDir;
        shortcut.IconLocation = targetPath;
        shortcut.Save();
    }

    private static Icon CreateIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        using var bg = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var ring = new Pen(Color.FromArgb(34, 197, 94), 2.5f);
        g.FillEllipse(bg, 2, 2, 28, 28);
        g.DrawEllipse(ring, 2, 2, 28, 28);
        using var hand = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(hand, 16, 16, 16, 8);
        g.DrawLine(hand, 16, 16, 22, 16);
        return Icon.FromHandle(bmp.GetHicon());
    }
}
