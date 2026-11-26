using FluentAssertions;
using HaxelTimer.Core.Routines;

namespace HaxelTimer.Core.UnitTests.Routines;

public sealed class RoutineStepTests
{
    [Fact]
    public void Creates_with_positive_duration()
    {
        var step = new RoutineStep("Warm-up", TimeSpan.FromSeconds(30));

        step.Name.Should().Be("Warm-up");
        step.Kind.Should().Be(RoutineStepKind.Countdown);
        step.Duration.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejects_non_positive_duration(int seconds)
    {
        var act = () => new RoutineStep("Bad", TimeSpan.FromSeconds(seconds));

        act.Should().Throw<ArgumentOutOfRangeException>()
            .And.ParamName.Should().Be("duration");
    }
}
