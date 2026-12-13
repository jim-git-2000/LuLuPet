using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using LuluPet.Core.Animation;
using LuluPet.Core.Behavior;
using LuluPet.Core.Reminders;

namespace LuluPet.App;

public partial class MainWindow
{
    private readonly DispatcherTimer _trickTimer = new();
    private readonly IPetRandom _random = new SystemPetRandom();
    private PetAction? _lastTrick;
    private bool _reminderVisible;
    private int _speechVersion;
    private string Line(PetAction action) => _dialogueLineProvider.GetLine(Character, action, DateTime.Now.Hour);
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
        InitializeGestures();
        _trickTimer.Tick += (_, _) =>
        {
            ScheduleTrick();
            if (!CanChat()) return;
            _lastTrick = PetInteractions.NextTrick(_lastTrick, _random);
            PlayInteraction(_lastTrick.Value, PetAction.Idle);
            ShowSpeech(Line(_lastTrick.Value));
        };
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
            if (_stateMachine.CurrentState == PetState.Walk && !_isPotentialDrag) _movement.Resume();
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

    private bool CanChat() => IsVisible && !_isExitRequested && !_movement.IsOnLap &&
        _stateMachine.CurrentState == PetState.Idle && !_interactionTimer.IsEnabled &&
        !_isPotentialDrag && !_clickTimer.IsEnabled && _activeToolPanel == ToolPanelKind.None &&
        SpeechBubble.Visibility != Visibility.Visible;

    private void ScheduleTrick()
    {
        _trickTimer.Stop();
        if (!IsVisible || _isExitRequested) return;
        _trickTimer.Interval = TimeSpan.FromSeconds(_random.NextInt(45, 121));
        _trickTimer.Start();
    }

    private void ResumeBehavior()
    {
        ScheduleStateTick();
        _periodicSpeechTimer.Start();
        ScheduleTrick();
        if (_movement.IsOnLap || _stateMachine.CurrentState == PetState.Walk)
        {
            _movement.Resume();
            ShowSpeech(_lapMessage ?? Line(PetAction.Walk), autoHide: false);
        }
    }

    private void PauseBehavior()
    {
        CancelDrag();
        _trickTimer.Stop();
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
        _clickTimer.Stop();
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
        if (!_reminderVisible) ShowSpeech(Line(PetAction.Walk), autoHide: false);
    }

    private bool TryPlay(PetAction action)
    {
        if (!PetImage.TryPlay(action, Character)) return false;
        MissingAssetFallback.Visibility = Visibility.Collapsed;
        return true;
    }

    private PetAction StateAction => _stateMachine.CurrentState switch
    {
        PetState.Sleep => PetAction.Sleep,
        PetState.Walk => PetAction.Walk,
        _ => PetAction.Idle
    };

    private void PlayStateAnimation()
    {
        if (_isDraggingWindow || _movement.IsOnLap || _interactionTimer.IsEnabled) return;
        var action = StateAction;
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

        StartInteractionTimer();
    }

    private void StartInteractionTimer()
    {
        _interactionTimer.Interval = PetImage.Motion!.Duration;
        _interactionTimer.Start();
        ScheduleStateTick();
    }

    private void Respond(PetAction action, string kind)
    {
        PlayInteraction(action, action == PetAction.Happy ? PetAction.Surprised : PetAction.Happy);
        RecordInteraction(kind, _reminderVisible ? null : ShowSpeech(Line(action)));
    }

    private void HandlePetClick(PetAction? hit)
    {
        var action = hit ?? (_random.NextInt(0, 2) == 0 ? PetAction.Happy : PetAction.Surprised);
        Respond(action, action switch
        {
            PetAction.HeadPat => "head_pat",
            PetAction.BellyPoke => "belly_poke",
            _ => "click"
        });
    }

    private void TriggerEat() => Respond(PetAction.Eat, "feed");

    private void HandlePetDoubleClick() => Respond(PetAction.Angry, "double_click");

    private void ShowReminder(ReminderEvent reminder)
    {
        CancelDrag();
        reminder = reminder with { Message = reminder.Message.Replace("噜噜", CharacterName) };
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

        var action = Enum.TryParse<PetAction>(reminder.PreferredAction, out var preferred)
            ? preferred : PetAction.Happy;
        PlayInteraction(action, PetAction.Happy);
        ShowSpeech(reminder.Message, reminder: true);
    }

    private void EndScreenLap()
    {
        var message = _lapMessage;
        _lapMessage = null;
        ForceState(PetState.Idle);
        if (message is not null) ShowSpeech(message, reminder: true);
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
            if (CanChat()) ShowSpeech(Line(PetAction.Idle));
        };
        _bubbleHideTimer.Tick += (_, _) =>
        {
            _bubbleHideTimer.Stop();
            var version = _speechVersion;
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180));
            fade.Completed += (_, _) =>
            {
                if (version == _speechVersion) HideSpeechBubble();
            };
            SpeechBubble.BeginAnimation(OpacityProperty, fade);
        };
    }

    private string ShowSpeech(string line, bool autoHide = true, bool reminder = false)
    {
        _speechVersion++;
        _reminderVisible = reminder || _movement.IsOnLap;
        _isWalkSpeechVisible = !autoHide && !_movement.IsOnLap;
        SpeechBubble.SetText(line);
        SpeechBubble.Visibility = Visibility.Visible;
        SpeechBubble.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        _bubbleHideTimer.Stop();
        if (autoHide) _bubbleHideTimer.Start();
        return line;
    }

    private void HideSpeechBubble()
    {
        _speechVersion++;
        _reminderVisible = false;
        _bubbleHideTimer.Stop();
        _isWalkSpeechVisible = false;
        SpeechBubble.Visibility = Visibility.Collapsed;
        SpeechBubble.BeginAnimation(OpacityProperty, null);
    }
}
