namespace HaxelTimer.Core.Audio;

public sealed record SoundCue(
    SoundCueKind Kind,
    string SoundId = "default",
    int Volume = 100,
    double Pitch = 1.0,
    int DurationMilliseconds = 100);
