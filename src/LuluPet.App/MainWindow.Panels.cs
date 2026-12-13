using System.Windows;
using System.Windows.Input;
using LuluPet.App.Controls;
using LuluPet.App.Services;
using LuluPet.Core.Reminders;

namespace LuluPet.App;

public partial class MainWindow
{
    private ToolPanelKind _activeToolPanel;
    private enum ToolPanelKind { None, Reminder, Clipboard, FileTransit, Settings, Tutorial }

    private void ToggleToolPanel(ToolPanelKind panel)
    {
        if (_activeToolPanel == panel) HideActiveToolPanel();
        else ShowToolPanel(panel);
    }

    private void ShowToolPanel(ToolPanelKind panel)
    {
        if (_settings.Interaction.ClickThrough) return;
        CancelDrag();
        DetachToolPanel();
        if (!_movement.IsOnLap) HideSpeechBubble();

        FrameworkElement element = panel switch
        {
            ToolPanelKind.Reminder => CreateReminderPanel(),
            ToolPanelKind.Clipboard => _clipboard.CreatePanel(HideActiveToolPanel),
            ToolPanelKind.FileTransit => _transit.CreatePanel(_settings.ToolPanels.FileTransitFolderPath, HideActiveToolPanel),
            ToolPanelKind.Settings => CreateSettingsPanel(),
            ToolPanelKind.Tutorial => CreateTutorialPanel(),
            _ => throw new ArgumentOutOfRangeException(nameof(panel))
        };

        element.Loaded += (_, _) =>
        {
            if (ToolPanelHost.Content == element) Keyboard.Focus(element);
        };
        ToolPanelHost.Content = element;
        ToolPanelHost.Visibility = Visibility.Visible;
        _activeToolPanel = panel;
        ApplyVisualSettings();
        if (panel == ToolPanelKind.Reminder) TickReminders();
    }

    private void DetachToolPanel()
    {
        if (_activeToolPanel == ToolPanelKind.None) return;
        if (_activeToolPanel == ToolPanelKind.Clipboard) _clipboard.DetachPanel();
        if (_activeToolPanel == ToolPanelKind.FileTransit) _transit.DetachPanel();
        ToolPanelHost.Content = null;
        _activeToolPanel = ToolPanelKind.None;
        ScheduleReminders();
    }

    private void HideActiveToolPanel()
    {
        if (_activeToolPanel == ToolPanelKind.None) return;
        DetachToolPanel();
        ToolPanelHost.Visibility = Visibility.Collapsed;
        ApplyVisualSettings();
        Keyboard.Focus(this);
    }

    private ReminderBubblePanel CreateReminderPanel()
    {
        var panel = new ReminderBubblePanel();
        panel.ApplySettings(_settings.Reminders);
        panel.CloseRequested += (_, _) => HideActiveToolPanel();
        panel.PomodoroEnabledChanged += (_, enabled) =>
        {
            AdvanceReminders();
            _settings.Reminders.PomodoroEnabled = enabled;
            var reminder = _reminderScheduler.SetPomodoroEnabled(enabled);
            if (reminder is not null)
            {
                RecordInteraction(reminder.InteractionType, reminder.Message.Replace("噜噜", CharacterName));
                ShowReminder(reminder);
            }
            SaveSettings();
            ScheduleReminders();
        };
        panel.PomodoroMinutesChanged += (_, v) => ChangeReminder(s => s.PomodoroMinutes = v);
        panel.PomodoroRestMinutesChanged += (_, v) => ChangeReminder(s => s.PomodoroRestMinutes = v);
        panel.WaterReminderEnabledChanged += (_, v) => ChangeReminder(s => s.WaterReminderEnabled = v);
        panel.WaterReminderMinutesChanged += (_, v) => ChangeReminder(s => s.WaterReminderMinutes = v);
        panel.StandReminderEnabledChanged += (_, v) => ChangeReminder(s => s.StandReminderEnabled = v);
        panel.StandReminderMinutesChanged += (_, v) => ChangeReminder(s => s.StandReminderMinutes = v);
        return panel;
    }

    private void ChangeReminder(Action<ReminderSettings> change)
    {
        AdvanceReminders();
        change(_settings.Reminders);
        ReminderSettings.Normalize(_settings.Reminders);
        _reminderScheduler.ApplySettings(_settings.Reminders);
        ScheduleSettingsSave();
        ScheduleReminders();
    }

    private SettingsBubblePanel CreateSettingsPanel()
    {
        var panel = new SettingsBubblePanel();
        panel.ApplySettings(_settings);
        panel.CloseRequested += (_, _) => HideActiveToolPanel();
        panel.ScaleChanged += value =>
        {
            _settings.Appearance.Scale = value;
            ApplyVisualSettings();
            ScheduleSettingsSave();
        };
        panel.OpacityChanged += value =>
        {
            _settings.Appearance.Opacity = Opacity = value;
            PetImage.RefreshPlacement();
            ScheduleSettingsSave();
        };
        panel.VolumeChanged += value =>
        {
            _settings.Audio.Volume = value;
            ScheduleSettingsSave();
        };
        panel.ClickThroughChanged += SetClickThrough;
        panel.WalkModeChanged += SetWalkMode;
        panel.AutoStartChanged += SetAutoStart;
        panel.FileTransitFolderChanged += path =>
        {
            _settings.ToolPanels.FileTransitFolderPath = path;
            SaveSettings();
        };
        return panel;
    }

    private TutorialBubblePanel CreateTutorialPanel()
    {
        var panel = new TutorialBubblePanel();
        panel.CloseRequested += (_, _) => HideActiveToolPanel();
        return panel;
    }
}
