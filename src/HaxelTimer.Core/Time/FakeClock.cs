using HaxelTimer.Core.Abstractions;

namespace HaxelTimer.Core.Time;

/// <summary>
/// Mutable clock for tests. Uses a single stored offset for both
/// <see cref="UtcNow"/> and <see cref="LocalNow"/> (they are always equal).
/// </summary>
public sealed class FakeClock : IClock
{
    private DateTimeOffset _now;

    public FakeClock(DateTimeOffset start) => _now = start;

    public DateTimeOffset UtcNow => _now;

    /// <summary>
    /// Same value as <see cref="UtcNow"/>; FakeClock does not model a separate local offset.
    /// </summary>
    public DateTimeOffset LocalNow => _now;

    public void Advance(TimeSpan delta) => _now += delta;

    public void Set(DateTimeOffset value) => _now = value;
}
