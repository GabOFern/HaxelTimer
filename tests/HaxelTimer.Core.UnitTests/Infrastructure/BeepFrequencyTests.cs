using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Infrastructure.Audio;

namespace HaxelTimer.Core.UnitTests.Infrastructure;

public sealed class BeepFrequencyTests
{
    [Fact]
    public void FromCue_DefaultPitch_IsBaseHz()
    {
        var cue = new SoundCue(SoundCueKind.Completion);
        BeepFrequency.FromCue(cue).Should().Be(BeepFrequency.BaseHz);
    }

    [Fact]
    public void FromCue_LowerPitch_IsStrictlyLowerFrequency()
    {
        var high = new SoundCue(SoundCueKind.NearEndTick, Pitch: 1.0);
        var low = new SoundCue(SoundCueKind.NearEndTick, Pitch: 0.7);
        BeepFrequency.FromCue(low).Should().BeLessThan(BeepFrequency.FromCue(high));
    }

    [Fact]
    public void FromCue_HigherPitch_IsStrictlyHigherFrequency()
    {
        var baseCue = new SoundCue(SoundCueKind.StartSequenceBeep, Pitch: 1.0);
        var high = new SoundCue(SoundCueKind.StartSequenceBeep, Pitch: 1.4);
        BeepFrequency.FromCue(high).Should().BeGreaterThan(BeepFrequency.FromCue(baseCue));
    }

    [Fact]
    public void ResolveDurationMs_StartSequenceThirdIsLongerThanFirst()
    {
        var first = RoutineSoundCues.StartSequence()[0];
        var third = RoutineSoundCues.StartSequence()[2];
        BeepFrequency.ResolveDurationMs(third).Should().BeGreaterThan(BeepFrequency.ResolveDurationMs(first));
    }
}
