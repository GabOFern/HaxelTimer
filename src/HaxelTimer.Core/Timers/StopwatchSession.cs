using HaxelTimer.Core.Abstractions;
using HaxelTimer.Core.Common;

namespace HaxelTimer.Core.Timers;

public sealed class StopwatchSession
{
    private readonly IClock _clock;
    private DateTimeOffset? _segmentStartedAt;
    private TimeSpan _accumulated;

    public StopwatchSession(IClock clock) =>
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    public SessionState State { get; private set; } = SessionState.Idle;

    public TimeSpan Elapsed =>
        State == SessionState.Running && _segmentStartedAt is { } started
            ? _accumulated + (_clock.UtcNow - started)
            : _accumulated;

    public void Start()
    {
        if (State == SessionState.Running)
            return;

        if (State == SessionState.Paused)
        {
            Resume();
            return;
        }

        _accumulated = TimeSpan.Zero;
        _segmentStartedAt = _clock.UtcNow;
        State = SessionState.Running;
    }

    public void Pause()
    {
        if (State != SessionState.Running || _segmentStartedAt is not { } started)
            return;

        _accumulated += _clock.UtcNow - started;
        _segmentStartedAt = null;
        State = SessionState.Paused;
    }

    public void Resume()
    {
        if (State != SessionState.Paused)
            return;

        _segmentStartedAt = _clock.UtcNow;
        State = SessionState.Running;
    }

    public void Reset()
    {
        _accumulated = TimeSpan.Zero;
        _segmentStartedAt = null;
        State = SessionState.Idle;
    }
}
