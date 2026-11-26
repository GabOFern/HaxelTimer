using HaxelTimer.Core.Abstractions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;

namespace HaxelTimer.Core.Timers;

public sealed class CountdownSession
{
    private readonly IClock _clock;
    private readonly TimeSpan _duration;
    private readonly ISoundPlayer? _soundPlayer;
    private readonly SoundCue? _completionCue;
    private DateTimeOffset? _deadline;
    private TimeSpan _remainingWhenPaused;
    private bool _completionCuePlayed;

    public CountdownSession(
        IClock clock,
        TimeSpan duration,
        ISoundPlayer? soundPlayer = null,
        SoundCue? completionCue = null)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration must be greater than zero.");

        _clock = clock;
        _duration = duration;
        _soundPlayer = soundPlayer;
        _completionCue = completionCue;
        _remainingWhenPaused = duration;
    }

    public SessionState State { get; private set; } = SessionState.Idle;

    public TimeSpan Remaining
    {
        get
        {
            Refresh();
            return State switch
            {
                SessionState.Running when _deadline is { } deadline =>
                    MaxZero(deadline - _clock.UtcNow),
                SessionState.Paused => _remainingWhenPaused,
                SessionState.Completed => TimeSpan.Zero,
                _ => _duration
            };
        }
    }

    public void Start()
    {
        if (State is SessionState.Completed or SessionState.Cancelled)
            throw new InvalidOperationException(
                "Cannot start a completed or cancelled countdown. Create a new session or call Reset().");

        if (State is SessionState.Running or SessionState.Paused)
            return;

        _remainingWhenPaused = _duration;
        _deadline = _clock.UtcNow + _duration;
        _completionCuePlayed = false;
        State = SessionState.Running;
    }

    /// <summary>
    /// Returns the session to <see cref="SessionState.Idle"/> so <see cref="Start"/> can be called again.
    /// </summary>
    public void Reset()
    {
        _deadline = null;
        _remainingWhenPaused = _duration;
        _completionCuePlayed = false;
        State = SessionState.Idle;
        _soundPlayer?.Stop();
    }

    public void Pause()
    {
        Refresh();
        if (State != SessionState.Running || _deadline is not { } deadline)
            return;

        _remainingWhenPaused = MaxZero(deadline - _clock.UtcNow);
        _deadline = null;
        State = SessionState.Paused;
    }

    public void Resume()
    {
        if (State != SessionState.Paused)
            return;

        _deadline = _clock.UtcNow + _remainingWhenPaused;
        State = SessionState.Running;
    }

    public void Cancel()
    {
        if (State is SessionState.Completed or SessionState.Cancelled or SessionState.Idle)
            return;

        _deadline = null;
        State = SessionState.Cancelled;
        _soundPlayer?.Stop();
    }

    /// <summary>
    /// Evaluates whether the countdown has reached zero and transitions to Completed.
    /// Call this (or read <see cref="Remaining"/> / <see cref="State"/>) to observe completion.
    /// </summary>
    public void Tick() => Refresh();

    private void Refresh()
    {
        if (State != SessionState.Running || _deadline is not { } deadline)
            return;

        if (_clock.UtcNow < deadline)
            return;

        State = SessionState.Completed;
        _deadline = null;
        _remainingWhenPaused = TimeSpan.Zero;

        if (_completionCuePlayed || _soundPlayer is null || _completionCue is null)
            return;

        _soundPlayer.Play(_completionCue);
        _completionCuePlayed = true;
    }

    private static TimeSpan MaxZero(TimeSpan value) =>
        value < TimeSpan.Zero ? TimeSpan.Zero : value;
}
