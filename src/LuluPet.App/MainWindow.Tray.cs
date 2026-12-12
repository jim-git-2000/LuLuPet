using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Media.Imaging;
using LuluPet.App.Controls;
using LuluPet.Core;
using LuluPet.Core.Behavior;
using LuluPet.Win32;
using Forms = System.Windows.Forms;

namespace LuluPet.App;

public partial class MainWindow
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ToolStripMenuItem _showMenuItem;
    private readonly Forms.ToolStripMenuItem _hideMenuItem;
    private readonly Forms.ToolStripMenuItem _settingsMenuItem;
    private readonly Forms.ToolStripMenuItem _tutorialMenuItem;
    private readonly Forms.ToolStripMenuItem _clickThroughMenuItem;
    private readonly Forms.ToolStripMenuItem _walkModeMenuItem;
    private readonly Forms.ToolStripMenuItem _autoStartMenuItem;

    private Forms.NotifyIcon CreateNotifyIcon()
    {
        var exitMenuItem = new Forms.ToolStripMenuItem("退出", null, (_, _) => ExitApplication());
        var contextMenu = new Forms.ContextMenuStrip();
        contextMenu.Items.Add(_showMenuItem);
        contextMenu.Items.Add(_hideMenuItem);
        contextMenu.Items.Add(_settingsMenuItem);
        contextMenu.Items.Add(_tutorialMenuItem);
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add(_clickThroughMenuItem);
        contextMenu.Items.Add(_walkModeMenuItem);
        contextMenu.Items.Add(_autoStartMenuItem);
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add(exitMenuItem);

        var notifyIcon = new Forms.NotifyIcon
        {
            ContextMenuStrip = contextMenu,
            Icon = LoadTrayIcon(),
            Text = "LuluPet",
            Visible = true
        };

        notifyIcon.DoubleClick += (_, _) => ShowPetWindow();
        return notifyIcon;
    }

    private Icon LoadTrayIcon()
    {
        var executableIcon = TryLoadIconFromExecutable();
        if (executableIcon is not null)
        {
            return executableIcon;
        }

        var iconPath = FindFirstExistingIconPath("tray_light.ico", "app.ico");
        if (iconPath is null)
        {
            return SystemIcons.Application;
        }

        try
        {
            return new Icon(iconPath);
        }
        catch (ArgumentException)
        {
            return SystemIcons.Application;
        }
        catch (IOException)
        {
            return SystemIcons.Application;
        }
    }

    private static Icon? TryLoadIconFromExecutable()
    {
        var executablePath = Environment.ProcessPath
            ?? Process.GetCurrentProcess().MainModule?.FileName;

        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
        {
            return null;
        }

        try
        {
            return System.Drawing.Icon.ExtractAssociatedIcon(executablePath);
        }
        catch (Exception exception) when (exception is ArgumentException
            or IOException
            or UnauthorizedAccessException
            or InvalidOperationException
            or Win32Exception)
        {
            Debug.WriteLine($"Failed to extract tray icon from executable '{executablePath}': {exception.Message}");
            return null;
        }
    }

    private static string? FindFirstExistingIconPath(params string[] fileNames)
    {
        foreach (var fileName in fileNames)
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "icons", fileName);
            if (File.Exists(iconPath))
            {
                return iconPath;
            }
        }

        return null;
    }

    private void ApplyWindowIcon()
    {
        var iconPath = FindFirstExistingIconPath("app.ico");
        if (iconPath is null)
        {
            return;
        }

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(iconPath, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            Icon = image;
        }
        catch (Exception exception) when (exception is IOException
            or ArgumentException
            or NotSupportedException
            or InvalidOperationException)
        {
            Debug.WriteLine($"Failed to load window icon '{iconPath}': {exception.Message}");
        }
    }

    private bool _exitPending;

    private async void ExitApplication()
    {
        if (_exitPending) return;
        _exitPending = true;
        await _transit.CompleteWritesAsync();
        _isExitRequested = true;
        Close();
    }

    private void UpdateTrayMenuState()
    {
        _showMenuItem.Enabled = !IsVisible;
        _hideMenuItem.Enabled = IsVisible;
        _clickThroughMenuItem.Checked = _settings.Interaction.ClickThrough;
        _walkModeMenuItem.Checked = _settings.Interaction.WalkMode;
        _autoStartMenuItem.Checked = _settings.Startup.AutoStart;
        if (ToolPanelHost.Content is SettingsBubblePanel panel) panel.ApplySettings(_settings);
        UpdateCompanionTrayText();
    }

    private void DisposeTrayIcon()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Icon?.Dispose();
        _notifyIcon.Dispose();
    }

    private void ToggleClickThrough()
    {
        SetClickThrough(!_settings.Interaction.ClickThrough);
    }

    private void ToggleAutoStart()
    {
        SetAutoStart(!_settings.Startup.AutoStart);
    }

    private void ToggleWalkMode()
    {
        SetWalkMode(!_settings.Interaction.WalkMode);
    }

    private void ShowTrayToolPanel(ToolPanelKind panel)
    {
        if (_settings.Interaction.ClickThrough)
        {
            SetClickThrough(false);
        }

        ShowPetWindow();
        ShowToolPanel(panel);
    }

    private void SetClickThrough(bool enabled)
    {
        if (enabled)
        {
            CancelDrag();
            HideActiveToolPanel();
        }

        _settings.Interaction.ClickThrough = enabled;
        ApplyWindowStyles();
        SaveSettings();
        UpdateTrayMenuState();
    }

    private void SetWalkMode(bool enabled)
    {
        _settings.Interaction.WalkMode = enabled;
        _stateMachine.AllowAutomaticWalk = enabled;
        if (!enabled && _stateMachine.CurrentState == PetState.Walk && !_movement.IsOnLap)
        {
            ForceState(PetState.Idle);
            HideSpeechBubble();
        }

        ScheduleStateTick();
        SaveSettings();
        UpdateTrayMenuState();
    }

    private void SetAutoStart(bool enabled)
    {
        _settings.Startup.AutoStart = enabled;
        ApplyAutoStartSetting();
        SaveSettings();
        UpdateTrayMenuState();
    }

    private void ApplyWindowStyles()
    {
        if (_windowHandle == nint.Zero)
        {
            return;
        }

        try
        {
            WindowStyleService.ApplyPetWindowStyles(_windowHandle, _settings.Interaction.ClickThrough);
        }
        catch (Win32Exception exception)
        {
            Debug.WriteLine($"Failed to apply pet window styles: {exception.Message}");
        }
    }

    private void ApplyAutoStartSetting()
    {
        try
        {
            StartupRegistryService.SetEnabled(
                ProjectInfo.ProductName,
                Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty,
                _settings.Startup.AutoStart);
        }
        catch (Exception exception) when (exception is ArgumentException
            or UnauthorizedAccessException
            or IOException
            or System.Security.SecurityException)
        {
            Debug.WriteLine($"Failed to update auto-start registry value: {exception.Message}");
        }
    }

    private void UpdateCompanionTrayText()
    {
        if (_companionTracker is null)
        {
            return;
        }

        try
        {
            _notifyIcon.Text = _companionTracker.FormatTrayText();
        }
        catch (Exception exception) when (exception is ArgumentException
            or InvalidOperationException)
        {
            Debug.WriteLine($"Failed to update tray text: {exception.Message}");
        }
    }
}
