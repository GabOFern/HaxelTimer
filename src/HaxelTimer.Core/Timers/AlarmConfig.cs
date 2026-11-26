namespace HaxelTimer.Core.Timers;

public sealed record AlarmConfig
{
    public TimeOnly TargetTime { get; init; }
    public int Volume { get; init; }
    public string SoundId { get; init; }

    public AlarmConfig(TimeOnly targetTime, int volume = 100, string soundId = "default")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(soundId);
        if (volume is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(volume), volume, "Volume must be between 0 and 100.");

        TargetTime = targetTime;
        Volume = volume;
        SoundId = soundId;
    }
}
