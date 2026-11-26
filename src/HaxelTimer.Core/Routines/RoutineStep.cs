namespace HaxelTimer.Core.Routines;

public sealed class RoutineStep
{
    public RoutineStep(string name, TimeSpan duration, RoutineStepKind kind = RoutineStepKind.Countdown)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration must be greater than zero.");

        Name = name;
        Duration = duration;
        Kind = kind;
    }

    public string Name { get; }

    public RoutineStepKind Kind { get; }

    public TimeSpan Duration { get; }
}
