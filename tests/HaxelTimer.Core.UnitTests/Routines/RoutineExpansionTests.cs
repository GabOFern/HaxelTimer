using FluentAssertions;
using HaxelTimer.Core.Routines;

namespace HaxelTimer.Core.UnitTests.Routines;

public sealed class RoutineExpansionTests
{
    [Fact]
    public void Expand_RepeatThree_ProducesThreeSequentialCopies()
    {
        var expanded = RoutineExpansion.Expand(
        [
            ("Work", TimeSpan.FromMinutes(2), 3),
            ("Rest", TimeSpan.FromMinutes(1), 1)
        ]);

        expanded.Should().HaveCount(4);
        expanded.Take(3).Should().AllSatisfy(s =>
        {
            s.Name.Should().Be("Work");
            s.Duration.Should().Be(TimeSpan.FromMinutes(2));
        });
        expanded[3].Name.Should().Be("Rest");
        expanded[3].Duration.Should().Be(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Expand_DefaultRepeatOne_LeavesSingleStep()
    {
        var expanded = RoutineExpansion.Expand(
        [
            ("Only", TimeSpan.FromSeconds(30), 1)
        ]);

        expanded.Should().ContainSingle();
        expanded[0].Name.Should().Be("Only");
        expanded[0].Duration.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Expand_RepeatLessThanOne_Throws(int repeat)
    {
        var act = () => RoutineExpansion.Expand(
        [
            ("Bad", TimeSpan.FromSeconds(10), repeat)
        ]);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Expand_NullSteps_Throws()
    {
        var act = () => RoutineExpansion.Expand(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void EffectiveRepeat_Null_ReturnsOne()
    {
        RoutineExpansion.EffectiveRepeat(null).Should().Be(1);
    }

    [Fact]
    public void EffectiveRepeat_Value_ReturnsSame()
    {
        RoutineExpansion.EffectiveRepeat(3).Should().Be(3);
    }
}
