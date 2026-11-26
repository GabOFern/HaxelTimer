using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HaxelTimer.Core.Audio;

namespace HaxelTimer.Infrastructure.Audio;

/// <summary>
/// Plays cues as in-memory WAV tones via WinMM, with amplitude from <see cref="SoundCue.Volume"/>.
/// Volume ≤ 0 skips playback. Pitch uses <see cref="BeepFrequency"/> so routine cues stay relative.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class MediaSoundPlayer : ISoundPlayer
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;

    private readonly object _gate = new();
    private readonly Action<byte[]> _playWav;
    private readonly Action _stopWav;
    private byte[]? _activeWav;

    public MediaSoundPlayer()
        : this(PlayViaWinMm, StopViaWinMm)
    {
    }

    /// <summary>
    /// Test seam: inject playback delegates instead of WinMM.
    /// </summary>
    internal MediaSoundPlayer(Action<byte[]> playWav, Action stopWav)
    {
        _playWav = playWav ?? throw new ArgumentNullException(nameof(playWav));
        _stopWav = stopWav ?? throw new ArgumentNullException(nameof(stopWav));
    }

    public void Play(SoundCue cue)
    {
        ArgumentNullException.ThrowIfNull(cue);
        if (SoundVolume.IsSilent(cue.Volume))
            return;

        var frequency = BeepFrequency.FromCue(cue);
        var durationMs = BeepFrequency.ResolveDurationMs(cue);
        var amplitude = SoundVolume.Normalize(cue.Volume);
        var wav = WavToneGenerator.CreateSineWav(frequency, durationMs, amplitude);

        lock (_gate)
        {
            try
            {
                _stopWav();
            }
            catch
            {
                // Best-effort stop before replacing the buffer.
            }

            // Keep buffer rooted for the lifetime of async WinMM playback.
            _activeWav = wav;
            try
            {
                _playWav(wav);
            }
            catch
            {
                // Playback may fail on hosts without audio; swallow for desktop UX.
            }
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            try
            {
                _stopWav();
            }
            catch
            {
                // ignored
            }
        }
    }

    private static void PlayViaWinMm(byte[] wav)
    {
        _ = PlaySound(wav, IntPtr.Zero, SndAsync | SndMemory | SndNoDefault);
    }

    private static void StopViaWinMm()
    {
        _ = PlaySound(null, IntPtr.Zero, SndAsync);
    }

    // PlaySoundA: SND_MEMORY passes a raw PCM/WAV pointer (not a path string).
    [DllImport("winmm.dll", EntryPoint = "PlaySoundA", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(
        byte[]? pszSound,
        IntPtr hmod,
        uint fdwSound);
}
