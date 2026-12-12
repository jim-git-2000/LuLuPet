namespace LuluPet.Core.Behavior;

public sealed class PetStateMachine
{
    private readonly PetStateMachineOptions _options;
    private readonly IPetRandom _random;
    private TimeSpan _awakeElapsed;
    private TimeSpan _nextIdleDecision;
    private TimeSpan _stateDurationLimit;

    public PetStateMachine(PetStateMachineOptions? options = null, IPetRandom? random = null)
    {
        _options = options ?? new PetStateMachineOptions();
        _options.Validate();
        _random = random ?? new SystemPetRandom();
        ResetTimers(PetState.Idle);
    }

    public PetState CurrentState { get; private set; } = PetState.Idle;

    public bool AllowAutomaticWalk { get; set; } = true;

    public TimeSpan StateElapsed { get; private set; }

    /// <summary>Time until a tick could change state, or null if no automatic transition is enabled.</summary>
    public TimeSpan? NextUpdateIn
    {
        get
        {
            if (CurrentState != PetState.Idle) return _stateDurationLimit - StateElapsed;

            var remaining = _nextIdleDecision - StateElapsed;
            if (!AllowAutomaticWalk || _options.WalkProbability == 0)
            {
                if (_options.SleepProbability == 0) return null;
                var untilSleep = _options.LongIdleBeforeSleep - _awakeElapsed;
                if (untilSleep > remaining) remaining = untilSleep;
            }

            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    public event EventHandler<PetStateChangedEventArgs>? StateChanged;

    public void Tick(TimeSpan elapsed)
    {
        if (elapsed <= TimeSpan.Zero)
        {
            return;
        }

        StateElapsed += elapsed;
        if (CurrentState != PetState.Sleep)
        {
            _awakeElapsed += elapsed;
        }

        switch (CurrentState)
        {
            case PetState.Idle:
                TickIdle();
                break;
            case PetState.Walk:
            case PetState.Sleep:
                if (StateElapsed >= _stateDurationLimit)
                {
                    ChangeState(PetState.Idle);
                }

                break;
        }
    }

    public void Wake()
    {
        if (CurrentState == PetState.Sleep)
        {
            ChangeState(PetState.Idle);
        }
    }

    public void ForceState(PetState state)
    {
        if (CurrentState == state)
        {
            ResetTimers(state);
            return;
        }

        ChangeState(state);
    }

    private void TickIdle()
    {
        if (NextUpdateIn != TimeSpan.Zero) return;
        _nextIdleDecision = StateElapsed + _options.IdleDecisionInterval;

        if (_awakeElapsed >= _options.LongIdleBeforeSleep
            && _random.NextDouble() < _options.SleepProbability)
        {
            ChangeState(PetState.Sleep);
            return;
        }

        if (AllowAutomaticWalk && _random.NextDouble() < _options.WalkProbability)
        {
            ChangeState(PetState.Walk);
        }
    }

    private void ChangeState(PetState nextState)
    {
        if (CurrentState == nextState)
        {
            return;
        }

        var previousState = CurrentState;
        CurrentState = nextState;
        ResetTimers(nextState);

        if (previousState == PetState.Sleep && CurrentState == PetState.Idle)
        {
            _awakeElapsed = TimeSpan.Zero;
        }

        StateChanged?.Invoke(this, new PetStateChangedEventArgs(previousState, CurrentState));
    }

    private void ResetTimers(PetState state)
    {
        StateElapsed = TimeSpan.Zero;
        _nextIdleDecision = _options.MinIdleBeforeWalk + _options.IdleDecisionInterval;
        _stateDurationLimit = state switch
        {
            PetState.Walk => NextDuration(_options.MinWalkDuration, _options.MaxWalkDuration),
            PetState.Sleep => NextDuration(_options.MinSleepDuration, _options.MaxSleepDuration),
            _ => TimeSpan.Zero
        };
    }

    private TimeSpan NextDuration(TimeSpan minDuration, TimeSpan maxDuration)
    {
        if (minDuration == maxDuration)
        {
            return minDuration;
        }

        var minMilliseconds = checked((int)Math.Ceiling(minDuration.TotalMilliseconds));
        var maxMilliseconds = checked((int)Math.Ceiling(maxDuration.TotalMilliseconds));
        return TimeSpan.FromMilliseconds(_random.NextInt(minMilliseconds, maxMilliseconds + 1));
    }
}
