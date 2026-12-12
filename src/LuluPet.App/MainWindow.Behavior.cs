using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using LuluPet.Core.Animation;
using LuluPet.Core.Behavior;
using LuluPet.Core.Reminders;

namespace LuluPet.App;

public partial class MainWindow
{
    private const string WalkSpeechText = "（桌面巡逻中）";
    private const string AngrySpeechText = "人，再敲打你哦！";
    private const string EatSpeechText = "开饭啦！";
    private readonly PetStateMachine _stateMachine = new();
    private readonly DispatcherTimer _stateTimer = new();
    private readonly Stopwatch _stateClock = new();
    private readonly DispatcherTimer _interactionTimer = new();
    private readonly DispatcherTimer _periodicSpeechTimer = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly DispatcherTimer _bubbleHideTimer = new() { Interval = TimeSpan.FromSeconds(4) };
    private PetState _initialPetState = PetState.Idle;
    private string? _lapMessage;
    private bool _isWalkSpeechVisible;

    private void InitializeBehavior()
    {
        _stateMachine.AllowAutomaticWalk = _settings.Interaction.WalkMode;
        _stateMachine.StateChanged += (_, args) =>
        {
            if (args.PreviousState == PetState.Walk)
            {
                _movement.Stop();
                if (_isWalkSpeechVisible) HideSpeechBubble();
            }

            SavePetStatus();
        };

        _interactionTimer.Tick += (_, _) =>
        {
            _interactionTimer.Stop();
            PlayStateAnimation();
            ScheduleStateTick();
        };
        _stateTimer.Tick += (_, _) =>
        {
            var elapsed = _stateClock.Elapsed;
            _stateClock.Reset();
            var previous = _stateMachine.CurrentState;
            _stateMachine.Tick(elapsed);
            if (_stateMachine.CurrentState != previous) EnterState(_stateMachine.CurrentState);
            ScheduleStateTick();
        };

        ForceState(_initialPetState);
    }

    private void ScheduleStateTick()
    {
        _stateTimer.Stop();
        if (!IsVisible || _isExitRequested || _movement.IsOnLap || _isPotentialDrag || _interactionTimer.IsEnabled)
        {
            _stateClock.Stop();
            return;
        }

        _stateClock.Start();
        if (_stateMachine.NextUpdateIn is not { } remaining) return;
        var delay = remaining - _stateClock.Elapsed;
        _stateTimer.Interval = delay > TimeSpan.FromMilliseconds(1) ? delay : TimeSpan.FromMilliseconds(1);
        _stateTimer.Start();
    }

    private void ResumeBehavior()
    {
        ScheduleStateTick();
        _periodicSpeechTimer.Start();
        if (_movement.IsOnLap || _stateMachine.CurrentState == PetState.Walk)
        {
            _movement.Resume();
            ShowSpeech(_lapMessage ?? WalkSpeechText, autoHide: false);
        }
    }

    private void PauseBehavior()
    {
        _movement.Pause();
        _stateTimer.Stop();
        _stateClock.Stop();
        _periodicSpeechTimer.Stop();
        if (_interactionTimer.IsEnabled)
        {
            _interactionTimer.Stop();
            PlayStateAnimation();
        }

        HideSpeechBubble();
    }

    private void ForceState(PetState state)
    {
        _interactionTimer.Stop();
        StopScreenLap(restore: false);
        _stateClock.Reset();
        _stateMachine.ForceState(state);
        EnterState(state);
        ScheduleStateTick();
    }

    private void EnterState(PetState state)
    {
        PlayStateAnimation();
        if (state != PetState.Walk) return;
        _movement.BeginWalk();
        ShowSpeech(WalkSpeechText, autoHide: false);
    }

    private bool TryPlay(PetAction action)
    {
        if (!PetImage.TryPlay(action)) return false;
        MissingAssetFallback.Visibility = Visibility.Collapsed;
        return true;
    }

    private void PlayStateAnimation()
    {
        if (_isDraggingWindow || _movement.IsOnLap || _interactionTimer.IsEnabled) return;
        var action = _stateMachine.CurrentState switch
        {
            PetState.Sleep => PetAction.Sleep,
            PetState.Walk => PetAction.Walk,
            _ => PetAction.Idle
        };
        if (TryPlay(action) || (action != PetAction.Idle && TryPlay(PetAction.Idle))
            || (action != PetAction.Walk && TryPlay(PetAction.Walk))
            || (action != PetAction.Sleep && TryPlay(PetAction.Sleep))) return;
        MissingAssetFallback.Visibility = Visibility.Visible;
    }

    private void PlayInteraction(PetAction action, PetAction fallback)
    {
        _interactionTimer.Stop();
        StopScreenLap(restore: false);
        if (_stateMachine.CurrentState != PetState.Idle)
        {
            _stateClock.Reset();
            _stateMachine.ForceState(PetState.Idle);
        }

        if (!TryPlay(action) && !TryPlay(fallback))
        {
            PlayStateAnimation();
            ScheduleStateTick();
            return;
        }

        _interactionTimer.Interval = PetImage.Motion!.Duration;
        _interactionTimer.Start();
        ScheduleStateTick();
    }

    private void HandlePetClick()
    {
        if (Random.Shared.Next(2) == 0) PlayInteraction(PetAction.Happy, PetAction.Surprised);
        else PlayInteraction(PetAction.Surprised, PetAction.Happy);
        RecordInteraction("click", ShowRandomSpeech());
    }

    private void TriggerEat()
    {
        PlayInteraction(PetAction.Eat, PetAction.Happy);
        RecordInteraction("feed", ShowSpeech(EatSpeechText));
    }

    private void HandlePetDoubleClick()
    {
        PlayInteraction(PetAction.Angry, PetAction.Surprised);
        RecordInteraction("double_click", ShowSpeech(AngrySpeechText));
    }

    private void ShowReminder(ReminderEvent reminder)
    {
        CancelDrag();
        if (reminder.Kind is ReminderKind.PomodoroFocusDone or ReminderKind.PomodoroRestDone
            or ReminderKind.Water or ReminderKind.Stand)
        {
            _interactionTimer.Stop();
            _stateClock.Reset();
            _stateMachine.ForceState(PetState.Idle);
            if (_movement.IsOnLap || _movement.BeginLap())
            {
                _lapMessage = reminder.Message;
                ShowSpeech(_lapMessage, autoHide: false);
                if (PetImage.Motion?.Action != PetAction.Walk && !TryPlay(PetAction.Walk))
                    TryPlay(PetAction.Idle);
                ScheduleStateTick();
                return;
            }
        }

        ShowSpeech(reminder.Message);
        var action = Enum.TryParse<PetAction>(reminder.PreferredAction, out var preferred)
            ? preferred : PetAction.Happy;
        PlayInteraction(action, PetAction.Happy);
    }

    private void EndScreenLap()
    {
        var message = _lapMessage;
        _lapMessage = null;
        ForceState(PetState.Idle);
        if (message is not null) ShowSpeech(message);
    }

    private void StopScreenLap(bool restore = true)
    {
        if (!_movement.IsOnLap) return;
        _movement.Stop();
        _lapMessage = null;
        HideSpeechBubble();
        if (restore) PlayStateAnimation();
    }

    private void InitializeSpeech()
    {
        SpeechBubble.TrySetBackgroundImage(
            Path.Combine(AppContext.BaseDirectory, "Assets", "ui", "bubble_default.png"));
        _periodicSpeechTimer.Tick += (_, _) =>
        {
            if (!_movement.IsOnLap && !_isWalkSpeechVisible && !_isDraggingWindow
                && !_interactionTimer.IsEnabled && _activeToolPanel == ToolPanelKind.None)
                ShowRandomSpeech();
        };
        _bubbleHideTimer.Tick += (_, _) => HideSpeechBubble();
    }

    private string? ShowRandomSpeech()
    {
        var line = _dialogueLineProvider.GetRandomLine();
        return string.IsNullOrWhiteSpace(line) || line.Trim() is WalkSpeechText or AngrySpeechText or EatSpeechText
            ? null : ShowSpeech(line);
    }

    private string ShowSpeech(string line, bool autoHide = true)
    {
        _isWalkSpeechVisible = !autoHide && line == WalkSpeechText;
        SpeechBubble.SetText(line);
        SpeechBubble.Visibility = Visibility.Visible;
        _bubbleHideTimer.Stop();
        if (autoHide) _bubbleHideTimer.Start();
        return line;
    }

    private void HideSpeechBubble()
    {
        _bubbleHideTimer.Stop();
        _isWalkSpeechVisible = false;
        SpeechBubble.Visibility = Visibility.Collapsed;
    }
}
