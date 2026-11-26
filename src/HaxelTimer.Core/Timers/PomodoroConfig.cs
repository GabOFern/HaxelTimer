namespace HaxelTimer.Core.Timers;

public sealed record PomodoroConfig
{
    public int FocusMinutes { get; init; }
    public int BreakMinutes { get; init; }
    public int LongBreakMinutes { get; init; }
    public int LongBreakEvery { get; init; }
    public bool AutoAdvance { get; init; }

    public PomodoroConfig(
        int focusMinutes,
        int breakMinutes,
        int longBreakMinutes = 15,
        int longBreakEvery = 4,
        bool autoAdvance = true)
    {
        if (focusMinutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(focusMinutes), focusMinutes, "FocusMinutes must be greater than zero.");
        if (breakMinutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(breakMinutes), breakMinutes, "BreakMinutes must be greater than zero.");
        if (longBreakMinutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(longBreakMinutes), longBreakMinutes, "LongBreakMinutes must be greater than zero.");
        if (longBreakEvery <= 0)
            throw new ArgumentOutOfRangeException(nameof(longBreakEvery), longBreakEvery, "LongBreakEvery must be greater than zero.");

        FocusMinutes = focusMinutes;
        BreakMinutes = breakMinutes;
        LongBreakMinutes = longBreakMinutes;
        LongBreakEvery = longBreakEvery;
        AutoAdvance = autoAdvance;
    }
}
