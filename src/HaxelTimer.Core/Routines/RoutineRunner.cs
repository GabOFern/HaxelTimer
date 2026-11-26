using HaxelTimer.Core.Abstractions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.Core.Routines;

public sealed class RoutineRunner
{
    private readonly IClock _clock;
    private readonly ISoundPlayer? _soundPlayer;
    private RoutineDefinition? _definition;
    private CountdownSession? _stepCountdown;
    private readonly HashSet<int> _nearEndPlayed = [];

    public RoutineRunner(IClock clock, ISoundPlayer? soundPlayer = null)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
        _soundPlayer = soundPlayer;
    }

    public RoutineRunState State { get; private set; } = RoutineRunState.Idle;

    public int CurrentStepIndex { get; private set; }

    public RoutineDefinition? Definition => _definition;

    public RoutineStep? CurrentStep =>
        _definition is not null &&
        CurrentStepIndex >= 0 &&
        CurrentStepIndex < _definition.Steps.Count
            ? _definition.Steps[CurrentStepIndex]
            : null;

    public TimeSpan RemainingInCurrentStep
    {
        get
        {
            SyncStep();
            return State switch
            {
                RoutineRunState.RunningStep => _stepCountdown?.Remaining ?? TimeSpan.Zero,
                RoutineRunState.AwaitingAdvance => TimeSpan.Zero,
                _ => TimeSpan.Zero
            };
        }
    }

    public void Load(RoutineDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (State is RoutineRunState.RunningStep or RoutineRunState.AwaitingAdvance)
            throw new InvalidOperationException("Cannot load a routine while one is in progress. Stop it first.");

        _definition = definition;
        _stepCountdown = null;
        _nearEndPlayed.Clear();
        CurrentStepIndex = 0;
        State = RoutineRunState.Idle;
    }

    public void Start()
    {
        if (_definition is null)
            throw new InvalidOperationException("Load a routine before Start().");

        if (_definition.Steps.Count == 0)
            throw new InvalidOperationException("Cannot start a routine with no steps.");

        if (State is RoutineRunState.RunningStep or RoutineRunState.AwaitingAdvance)
            return;

        CurrentStepIndex = 0;
        BeginCurrentStep(playStartSequence: true);
    }

    public void Tick() => SyncStep();

    public void Advance()
    {
        SyncStep();
        if (State != RoutineRunState.AwaitingAdvance)
            throw new InvalidOperationException("Advance() is only valid while AwaitingAdvance.");

        if (_definition is null)
            throw new InvalidOperationException("No routine loaded.");

        var nextIndex = CurrentStepIndex + 1;
        if (nextIndex >= _definition.Steps.Count)
        {
            _stepCountdown = null;
            State = RoutineRunState.Completed;
            return;
        }

        CurrentStepIndex = nextIndex;
        BeginCurrentStep(playStartSequence: true);
    }

    public void Stop()
    {
        if (State is RoutineRunState.Idle or RoutineRunState.Completed or RoutineRunState.Stopped)
            return;

        _stepCountdown?.Cancel();
        _stepCountdown = null;
        _nearEndPlayed.Clear();
        State = RoutineRunState.Stopped;
        _soundPlayer?.Stop();
    }

    private void BeginCurrentStep(bool playStartSequence)
    {
        if (_definition is null)
            throw new InvalidOperationException("No routine loaded.");

        if (playStartSequence && _soundPlayer is not null)
        {
            foreach (var cue in RoutineSoundCues.StartSequence())
                _soundPlayer.Play(cue);
        }

        var step = _definition.Steps[CurrentStepIndex];
        _nearEndPlayed.Clear();
        _stepCountdown = new CountdownSession(_clock, step.Duration);
        _stepCountdown.Start();
        State = RoutineRunState.RunningStep;
        MaybePlayNearEnd();
    }

    private void SyncStep()
    {
        if (State != RoutineRunState.RunningStep || _stepCountdown is null)
            return;

        _stepCountdown.Tick();
        MaybePlayNearEnd();

        if (_stepCountdown.State == SessionState.Completed)
        {
            State = RoutineRunState.AwaitingAdvance;
            _nearEndPlayed.Clear();
        }
    }

    private void MaybePlayNearEnd()
    {
        if (State != RoutineRunState.RunningStep || _stepCountdown is null || _soundPlayer is null)
            return;

        var remaining = _stepCountdown.Remaining;
        if (remaining <= TimeSpan.Zero)
            return;

        var secondsRemaining = (int)Math.Ceiling(remaining.TotalSeconds);
        if (secondsRemaining is < 1 or > 3)
            return;

        if (!_nearEndPlayed.Add(secondsRemaining))
            return;

        _soundPlayer.Play(RoutineSoundCues.NearEnd(secondsRemaining));
    }
}
