using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using LuluPet.App.Services;
using LuluPet.Core.Behavior;
using LuluPet.Core.Config;
using LuluPet.Core.Dialogues;
using LuluPet.Core.Reminders;
using LuluPet.Core.Storage;
using LuluPet.Win32;
using Forms = System.Windows.Forms;

namespace LuluPet.App;

public partial class MainWindow : Window
{
    private readonly JsonSettingsStore _settingsStore;
    private readonly AppSettings _settings;
    private readonly DialogueLineProvider _dialogueLineProvider;
    private readonly SqlitePetRepository _petRepository;
    private readonly ReminderScheduler _reminderScheduler;
    private readonly WpfDesktopBoundsProvider _desktop;
    private readonly PetMovementController _movement;
    private readonly ClipboardController _clipboard;
    private readonly FileTransitController _transit = new();
    private readonly DispatcherTimer _settingsSaveTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private HwndSource? _source;
    private nint _windowHandle;
    private bool _isExitRequested;
    private bool _layoutPending;

    public MainWindow()
    {
        _settingsStore = new JsonSettingsStore(Path.Combine(AppContext.BaseDirectory, "settings.json"));
        _settings = _settingsStore.Load();
        _settingsSaveTimer.Tick += (_, _) => SaveSettings();
        _dialogueLineProvider = new DialogueLineProvider(
            Path.Combine(AppContext.BaseDirectory, "Assets", "dialogues", "lines.json"));
        _petRepository = new SqlitePetRepository(LuluPetDataPaths.GetDefaultDatabasePath());
        _clipboard = new ClipboardController(_settings.ToolPanels.ClipboardHistoryLimit);
        _reminderScheduler = new ReminderScheduler(_settings.Reminders);

        InitializeComponent();
        if (Environment.GetEnvironmentVariable("LULUPET_DIAGNOSTICS") == "1")
            PetImage.RendererChanged += () => Title = $"LuluPet [{PetImage.Renderer}]";
        _desktop = new WpfDesktopBoundsProvider(this);
        _movement = new PetMovementController(this, _desktop);
        _movement.FacingChanged += PetImage.SetFacing;
        _movement.WalkFinished += () => ForceState(PetState.Idle);
        _movement.LapFinished += EndScreenLap;
        ApplyWindowIcon();
        _showMenuItem = new Forms.ToolStripMenuItem("显示", null, (_, _) => ShowPetWindow());
        _hideMenuItem = new Forms.ToolStripMenuItem("隐藏", null, (_, _) => HidePetWindow());
        _settingsMenuItem = new Forms.ToolStripMenuItem("设置", null, (_, _) => ShowTrayToolPanel(ToolPanelKind.Settings));
        _tutorialMenuItem = new Forms.ToolStripMenuItem("教程", null, (_, _) => ShowTrayToolPanel(ToolPanelKind.Tutorial));
        _clickThroughMenuItem = new Forms.ToolStripMenuItem("点击穿透", null, (_, _) => ToggleClickThrough());
        _walkModeMenuItem = new Forms.ToolStripMenuItem("散步模式", null, (_, _) => ToggleWalkMode());
        _autoStartMenuItem = new Forms.ToolStripMenuItem("开机启动", null, (_, _) => ToggleAutoStart());
        _notifyIcon = CreateNotifyIcon();

        InitializeStorage();
        InitializeCompanionTime();
        RestoreWindowPosition();
        ApplyVisualSettings();
        InitializeSpeech();
        InitializeBehavior();
        InitializeReminders();
        InitializeWin32();
        UpdateTrayMenuState();
    }

    private void InitializeWin32()
    {
        SourceInitialized += (_, _) =>
        {
            _windowHandle = new WindowInteropHelper(this).Handle;
            _source = HwndSource.FromHwnd(_windowHandle);
            _source?.AddHook(WindowMessage);
            ApplyWindowStyles();
            _clipboard.Start(_windowHandle);
            _movement.Clamp();
        };

        LocationChanged += (_, _) =>
        {
            if (!_layoutPending && !_movement.IsPositioning) _movement.Clamp();
        };
        SizeChanged += (_, _) =>
        {
            if (!_layoutPending) _movement.Clamp();
        };
        DpiChanged += (_, _) => ScheduleLayoutRefresh();
        Loaded += (_, _) =>
        {
            Keyboard.Focus(this);
            _movement.Clamp();
            ResumeBehavior();
            ApplyAutoStartSetting();
            UpdateTrayMenuState();
        };
    }

    private nint WindowMessage(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmPaint)
        {
            // DirectComposition requests a repaint when its DXGI device is lost.
            PetImage.CheckDevice();
        }
        else if (msg == NativeMethods.WmDisplayChange)
        {
            _desktop.Invalidate();
            ScheduleLayoutRefresh();
        }

        return 0;
    }

    private void ShowPetWindow()
    {
        var wasHidden = !IsVisible;
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Keyboard.Focus(this);
        ApplyWindowStyles();
        if (wasHidden) ResumeBehavior();
        UpdateTrayMenuState();
    }

    private void HidePetWindow()
    {
        CancelDrag();
        HideActiveToolPanel();
        PauseBehavior();
        SaveWindowPosition();
        Hide();
        UpdateTrayMenuState();
    }

    private void ApplyVisualSettings()
    {
        var scale = _settings.Appearance.Scale;
        var hasPanel = _activeToolPanel != ToolPanelKind.None;
        var panelWidth = hasPanel ? 324 : 0;
        ScheduleLayoutRefresh();
        Width = 340 * scale + panelWidth;
        Height = Math.Max(390 * scale, hasPanel ? 390 : 0);
        PetColumn.Width = new GridLength(340 * scale);
        ToolPanelColumn.Width = new GridLength(panelWidth);
        PetImage.Width = PetImage.Height = 300 * scale;
        SpeechBubble.Width = 230 * scale;
        SpeechBubble.Height = 96 * scale;
        SpeechBubble.ApplyScale(scale);
        Opacity = _settings.Appearance.Opacity;
        _movement.Clamp(Width, Height);
    }

    private void ScheduleLayoutRefresh()
    {
        if (_layoutPending) return;
        _layoutPending = true;
        Dispatcher.InvokeAsync(() =>
        {
            _layoutPending = false;
            if (_isExitRequested) return;
            _movement.Clamp();
            PetImage.RefreshPlacement();
        }, DispatcherPriority.Loaded);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExitRequested)
        {
            e.Cancel = true;
            HidePetWindow();
            return;
        }

        _source?.RemoveHook(WindowMessage);
        PauseBehavior();
        PetImage.Dispose();
        _movement.Dispose();
        _reminderTimer.Stop();
        _companionTimer.Stop();
        _clipboard.Dispose();
        SaveCompanionElapsed();
        SaveWindowPosition();
        _settingsWrites.Dispose();
        _databaseWrites.Dispose();
        DisposeTrayIcon();
        base.OnClosing(e);
    }
}
