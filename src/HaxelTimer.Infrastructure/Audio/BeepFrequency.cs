using HaxelTimer.Core.Audio;

namespace HaxelTimer.Infrastructure.Audio;

/// <summary>
/// Maps a <see cref="SoundCue"/> pitch multiplier to a Console.Beep frequency.
/// </summary>
public static class BeepFrequency
{
    public const int BaseHz = 880;
    public const int MinHz = 37;
    public const int MaxHz = 32767;

    public static int FromCue(SoundCue cue)
    {
        ArgumentNullException.ThrowIfNull(cue);
        var hz = (int)Math.Round(BaseHz * cue.Pitch, MidpointRounding.AwayFromZero);
        return Math.Clamp(hz, MinHz, MaxHz);
    }

    public static int ResolveDurationMs(SoundCue cue)
    {
        ArgumentNullException.ThrowIfNull(cue);
        var ms = Math.Max(1, cue.DurationMilliseconds);
        return cue.Kind switch
        {
            SoundCueKind.Alarm => Math.Max(ms, 600),
            SoundCueKind.Completion => Math.Max(ms, 350),
            SoundCueKind.Notification => Math.Max(ms, 250),
            _ => ms
        };
    }
}
