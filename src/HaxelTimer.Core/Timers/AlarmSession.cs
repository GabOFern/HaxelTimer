using HaxelTimer.Core.Abstractions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;

namespace HaxelTimer.Core.Timers;

public sealed class AlarmSession
{
    private readonly IClock _clock;
    private readonly TimeOnly _targetTime;
    private readonly int _volume;
    private readonly ISoundPlayer? _soundPlayer;
    private readonly string _soundId;

    public AlarmSession(
        IClock clock,
        TimeOnly targetTime,
        int volume,
        ISoundPlayer? soundPlayer = null,
        string soundId = "default")
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(soundId);
        if (volume is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(volume), volume, "Volume must be between 0 and 100.");

        _clock = clock;
        _targetTime = targetTime;
        _volume = volume;
        _soundPlayer = soundPlayer;
        _soundId = soundId;
    }

    /// <summary>
    /// Next local occurrence after <see cref="Schedule"/>. Null while Idle / after Cancel.
    /// </summary>
    public DateTimeOffset? ScheduledAt { get; private set; }

    /// <summary>
    /// Idle = unscheduled; Running = scheduled waiting; Fired / Cancelled / Acknowledged as named.
    /// </summary>
    public SessionState State { get; private set; } = SessionState.Idle;

    public void Schedule()
    {
        if (State is SessionState.Running or SessionState.Fired)
            return;

        var localNow = _clock.LocalNow;
        var targetTod = _targetTime.ToTimeSpan();
        var day = DateOnly.FromDateTime(localNow.DateTime);

        if (localNow.TimeOfDay >= targetTod)
            day = day.AddDays(1);

        ScheduledAt = new DateTimeOffset(day.ToDateTime(_targetTime), localNow.Offset);
        State = SessionState.Running;
    }

    public void Tick() => Check();

    public void Check()
    {
        if (State != SessionState.Running || ScheduledAt is not { } scheduled)
            return;

        if (_clock.LocalNow < scheduled)
            return;

        State = SessionState.Fired;
        _soundPlayer?.Play(new SoundCue(SoundCueKind.Alarm, _soundId, _volume));
    }

    public void Cancel()
    {
        if (State is SessionState.Cancelled or SessionState.Acknowledged or SessionState.Idle)
            return;

        State = SessionState.Cancelled;
        ScheduledAt = null;
        _soundPlayer?.Stop();
    }

    public void Acknowledge() => Silence();

    public void Silence()
    {
        if (State != SessionState.Fired)
            return;

        State = SessionState.Acknowledged;
        _soundPlayer?.Stop();
    }
}
