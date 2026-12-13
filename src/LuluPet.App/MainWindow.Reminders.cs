using System.Diagnostics;
using System.Windows.Threading;
using LuluPet.App.Controls;
using LuluPet.Core.Companion;

namespace LuluPet.App;

public partial class MainWindow
{
    private readonly DispatcherTimer _reminderTimer = new();
    private readonly DispatcherTimer _companionTimer = new() { Interval = TimeSpan.FromMinutes(1) };
    private CompanionTimeTracker? _companionTracker;
    private DateTimeOffset _lastCompanionTick;
    private long _lastReminderTick;

    private void InitializeReminders()
    {
        _lastReminderTick = Stopwatch.GetTimestamp();
        _reminderTimer.Tick += (_, _) => TickReminders();
        ScheduleReminders();
    }

    private void AdvanceReminders()
    {
        var now = Stopwatch.GetTimestamp();
        var elapsed = Stopwatch.GetElapsedTime(_lastReminderTick, now);
        _lastReminderTick = now;
        var due = _reminderScheduler.Tick(elapsed);
        if (due.Count == 0) return;
        // A single deadline can contain the end of a focus session, water and stretch reminders.
        // Record all events, then show one message and start the lap only once.
        foreach (var reminder in due)
        {
            RecordInteraction(reminder.InteractionType, reminder.Message.Replace("噜噜", CharacterName));
        }
        var message = due.Count == 1 ? due[0].Message : string.Concat(due.Select(r => r.Message));
        ShowReminder(due[0] with { Message = message });
    }

    private void TickReminders()
    {
        AdvanceReminders();
        ScheduleReminders();
    }

    private void ScheduleReminders()
    {
        _reminderTimer.Stop();
        var panel = ToolPanelHost.Content as ReminderBubblePanel;
        panel?.ApplyRuntimeState(_reminderScheduler.PomodoroPhase, _reminderScheduler.PomodoroRemaining,
            _reminderScheduler.WaterRemaining, _reminderScheduler.StandRemaining);
        if (_reminderScheduler.NextDueIn is not { } due) return;

        var delay = due - Stopwatch.GetElapsedTime(_lastReminderTick);
        if (panel is not null && delay > TimeSpan.FromSeconds(1)) delay = TimeSpan.FromSeconds(1);
        _reminderTimer.Interval = delay > TimeSpan.FromMilliseconds(1) ? delay : TimeSpan.FromMilliseconds(1);
        _reminderTimer.Start();
    }

    private void InitializeCompanionTime()
    {
        _lastCompanionTick = DateTimeOffset.UtcNow;
        var date = DateOnly.FromDateTime(_lastCompanionTick.LocalDateTime);
        _companionTracker = new CompanionTimeTracker(date, LoadTotalSeconds(date));
        UpdateCompanionTrayText();
        _companionTimer.Tick += (_, _) =>
        {
            SaveCompanionElapsed();
            UpdateCompanionTrayText();
        };
        _companionTimer.Start();
    }

    private long LoadTotalSeconds(DateOnly date)
    {
        try
        {
            return _petRepository.LoadCompanionDayStats(date).TotalSeconds;
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Failed to load companion time stats: {exception.Message}");
            return 0;
        }
    }

    private void SaveCompanionElapsed()
    {
        if (_companionTracker is null) return;
        var now = DateTimeOffset.UtcNow;
        var previous = _lastCompanionTick;
        _lastCompanionTick = now;
        foreach (var (day, elapsed) in CompanionTimeTracker.SplitDays(previous, now, TimeZoneInfo.Local))
        {
            if (day != _companionTracker.LocalDate)
                _companionTracker.Reset(day, LoadTotalSeconds(day));

            var added = _companionTracker.Tick(elapsed, day);
            if (added <= 0) continue;
            _databaseWrites.Enqueue(() => _petRepository.AddCompanionSeconds(day, added, now));
        }
    }
}
