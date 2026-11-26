namespace HaxelTimer.Core.Audio;

/// <summary>
/// Maps <see cref="SoundCue.Volume"/> (0–100) to a linear playback amplitude (0.0–1.0).
/// </summary>
public static class SoundVolume
{
    public static bool IsSilent(int volume0To100) => volume0To100 <= 0;

    /// <summary>
    /// Normalizes a cue volume to 0.0–1.0. Values outside 0–100 are clamped.
    /// </summary>
    public static double Normalize(int volume0To100)
    {
        var clamped = Math.Clamp(volume0To100, 0, 100);
        return clamped / 100.0;
    }
}
