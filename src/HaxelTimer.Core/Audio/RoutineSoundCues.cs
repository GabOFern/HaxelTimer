namespace HaxelTimer.Core.Audio;

public static class RoutineSoundCues
{
    private const double NearEndPitch = 1.0;
    private const double NearEndLowPitch = 0.7;
    private const int NearEndDurationMs = 80;

    private const double StartSequencePitch = 1.0;
    private const double StartSequenceHighPitch = 1.4;
    private const int StartSequenceDurationMs = 100;
    private const int StartSequenceLongDurationMs = 250;

    /// <summary>
    /// BIP for the last seconds of a step. Seconds 3 and 2 share pitch; second 1 is strictly lower.
    /// </summary>
    public static SoundCue NearEnd(int secondRemaining)
    {
        if (secondRemaining is < 1 or > 3)
            throw new ArgumentOutOfRangeException(
                nameof(secondRemaining),
                secondRemaining,
                "Near-end cue is only defined for seconds 1, 2, and 3.");

        var pitch = secondRemaining == 1 ? NearEndLowPitch : NearEndPitch;
        return new SoundCue(
            SoundCueKind.NearEndTick,
            "near-end",
            Volume: 100,
            Pitch: pitch,
            DurationMilliseconds: NearEndDurationMs);
    }

    /// <summary>
    /// Three BIPs before the next step; the third is higher pitch and longer.
    /// </summary>
    public static IReadOnlyList<SoundCue> StartSequence() =>
    [
        new SoundCue(
            SoundCueKind.StartSequenceBeep,
            "start-seq",
            Volume: 100,
            Pitch: StartSequencePitch,
            DurationMilliseconds: StartSequenceDurationMs),
        new SoundCue(
            SoundCueKind.StartSequenceBeep,
            "start-seq",
            Volume: 100,
            Pitch: StartSequencePitch,
            DurationMilliseconds: StartSequenceDurationMs),
        new SoundCue(
            SoundCueKind.StartSequenceBeep,
            "start-seq",
            Volume: 100,
            Pitch: StartSequenceHighPitch,
            DurationMilliseconds: StartSequenceLongDurationMs)
    ];
}
