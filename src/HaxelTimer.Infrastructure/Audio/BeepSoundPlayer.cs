using System.Runtime.Versioning;
using HaxelTimer.Core.Audio;

namespace HaxelTimer.Infrastructure.Audio;

/// <summary>
/// Plays cues via <see cref="Console.Beep"/> on a background thread (Windows).
/// Volume 0 skips playback. <see cref="Stop"/> is best-effort (cannot interrupt an in-flight beep).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class BeepSoundPlayer : ISoundPlayer
{
    private readonly object _gate = new();
    private CancellationTokenSource? _cts;

    public void Play(SoundCue cue)
    {
        ArgumentNullException.ThrowIfNull(cue);
        if (SoundVolume.IsSilent(cue.Volume))
            return;

        var frequency = BeepFrequency.FromCue(cue);
        var durationMs = BeepFrequency.ResolveDurationMs(cue);

        CancellationToken token;
        lock (_gate)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            token = _cts.Token;
        }

        _ = Task.Run(() =>
        {
            try
            {
                if (token.IsCancellationRequested)
                    return;

                Console.Beep(frequency, durationMs);
            }
            catch (OperationCanceledException)
            {
                // ignored
            }
            catch
            {
                // Beep may fail on non-Windows hosts; swallow for desktop UX.
            }
        }, token);
    }

    public void Stop()
    {
        lock (_gate)
        {
            _cts?.Cancel();
        }
    }
}
