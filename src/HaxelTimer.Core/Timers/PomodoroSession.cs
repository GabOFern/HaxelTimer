using HaxelTimer.Core.Abstractions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;

namespace HaxelTimer.Core.Timers;

public sealed class PomodoroSession
{
    private readonly IClock _clock;
    private readonly PomodoroConfig _config;
    private readonly ISoundPlayer? _soundPlayer;
    private readonly SoundCue? _phaseCompletionCue;
    private CountdownSession? _phaseCountdown;

    public PomodoroSession(
        IClock clock,
        PomodoroConfig config,
        ISoundPlayer? soundPlayer = null,
        SoundCue? phaseCompletionCue = null)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(config);

        _clock = clock;
        _config = config;
        _soundPlayer = soundPlayer;
        _phaseCompletionCue = phaseCompletionCue;
    }

    public PomodoroPhase CurrentPhase { get; private set; } = PomodoroPhase.Focus;

    public SessionState State { get; private set; } = SessionState.Idle;

    public int FocusCountCompleted { get; private set; }

    public TimeSpan Remaining
    {
        get
        {
            SyncPhase();
            return _phaseCountdown?.Remaining ?? PhaseDuration(CurrentPhase);
        }
    }

    public void Start()
    {
        if (State is SessionState.Running or SessionState.Paused or SessionState.WaitingNextPhase)
            return;

        FocusCountCompleted = 0;
        CurrentPhase = PomodoroPhase.Focus;
        BeginPhaseCountdown(CurrentPhase);
        State = SessionState.Running;
    }

    public void Pause()
    {
        SyncPhase();
        if (State != SessionState.Running)
            return;

        _phaseCountdown?.Pause();
        State = SessionState.Paused;
    }

    public void Resume()
    {
        if (State != SessionState.Paused)
            return;

        _phaseCountdown?.Resume();
        State = SessionState.Running;
    }

    public void ConfirmNextPhase()
    {
        SyncPhase();
        if (State != SessionState.WaitingNextPhase)
            return;

        AdvanceToNextPhase();
    }

    public void Cancel()
    {
        if (State is SessionState.Idle or SessionState.Cancelled or SessionState.Completed)
            return;

        _phaseCountdown?.Cancel();
        _phaseCountdown = null;
        State = SessionState.Cancelled;
    }

    public void Tick() => SyncPhase();

    private void SyncPhase()
    {
        if (_phaseCountdown is null)
            return;

        if (State is not (SessionState.Running or SessionState.Paused))
            return;

        _phaseCountdown.Tick();
        if (_phaseCountdown.State != SessionState.Completed)
            return;

        OnPhaseCompleted();
    }

    private void OnPhaseCompleted()
    {
        if (CurrentPhase == PomodoroPhase.Focus)
            FocusCountCompleted++;

        if (_config.AutoAdvance)
            AdvanceToNextPhase();
        else
            State = SessionState.WaitingNextPhase;
    }

    private void AdvanceToNextPhase()
    {
        CurrentPhase = NextPhaseAfter(CurrentPhase);
        BeginPhaseCountdown(CurrentPhase);
        State = SessionState.Running;
    }

    private PomodoroPhase NextPhaseAfter(PomodoroPhase completed)
    {
        if (completed != PomodoroPhase.Focus)
            return PomodoroPhase.Focus;

        return FocusCountCompleted > 0 && FocusCountCompleted % _config.LongBreakEvery == 0
            ? PomodoroPhase.LongBreak
            : PomodoroPhase.Break;
    }

    private void BeginPhaseCountdown(PomodoroPhase phase)
    {
        _phaseCountdown = new CountdownSession(
            _clock,
            PhaseDuration(phase),
            _soundPlayer,
            _phaseCompletionCue);
        _phaseCountdown.Start();
    }

    private TimeSpan PhaseDuration(PomodoroPhase phase) =>
        phase switch
        {
            PomodoroPhase.Focus => TimeSpan.FromMinutes(_config.FocusMinutes),
            PomodoroPhase.Break => TimeSpan.FromMinutes(_config.BreakMinutes),
            PomodoroPhase.LongBreak => TimeSpan.FromMinutes(_config.LongBreakMinutes),
            _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, null)
        };
}
