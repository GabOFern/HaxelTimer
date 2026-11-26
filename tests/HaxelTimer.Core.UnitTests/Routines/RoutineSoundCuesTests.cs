using FluentAssertions;
using HaxelTimer.Core.Audio;

namespace HaxelTimer.Core.UnitTests.Routines;

public sealed class RoutineSoundCuesTests
{
    [Fact]
    public void NearEnd_seconds_3_and_2_share_pitch_second_1_is_lower()
    {
        var at3 = RoutineSoundCues.NearEnd(3);
        var at2 = RoutineSoundCues.NearEnd(2);
        var at1 = RoutineSoundCues.NearEnd(1);

        at3.Kind.Should().Be(SoundCueKind.NearEndTick);
        at2.Kind.Should().Be(SoundCueKind.NearEndTick);
        at1.Kind.Should().Be(SoundCueKind.NearEndTick);

        at3.Pitch.Should().Be(at2.Pitch);
        at1.Pitch.Should().BeLessThan(at3.Pitch);
    }

    [Fact]
    public void StartSequence_third_cue_is_higher_pitch_and_longer()
    {
        var cues = RoutineSoundCues.StartSequence();

        cues.Should().HaveCount(3);
        cues.Should().OnlyContain(c => c.Kind == SoundCueKind.StartSequenceBeep);

        cues[2].Pitch.Should().BeGreaterThan(cues[0].Pitch);
        cues[2].Pitch.Should().BeGreaterThan(cues[1].Pitch);
        cues[2].DurationMilliseconds.Should().BeGreaterThan(cues[0].DurationMilliseconds);
        cues[2].DurationMilliseconds.Should().BeGreaterThan(cues[1].DurationMilliseconds);
    }
}
