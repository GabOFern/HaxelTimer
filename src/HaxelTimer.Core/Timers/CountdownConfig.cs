namespace HaxelTimer.Core.Timers;

public sealed record CountdownConfig
{
    public TimeSpan Duration { get; init; }
    public string? CompletionSoundId { get; init; }
    public int CompletionVolume { get; init; }

    public CountdownConfig(TimeSpan duration, string? completionSoundId = null, int completionVolume = 100)
    {
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration must be greater than zero.");
        if (completionVolume is < 0 or > 100)
            throw new ArgumentOutOfRangeException(
                nameof(completionVolume),
                completionVolume,
                "CompletionVolume must be between 0 and 100.");

        Duration = duration;
        CompletionSoundId = completionSoundId;
        CompletionVolume = completionVolume;
    }
}
