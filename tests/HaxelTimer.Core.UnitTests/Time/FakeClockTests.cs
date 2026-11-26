using FluentAssertions;
using HaxelTimer.Core.Time;

namespace HaxelTimer.Core.UnitTests.Time;

public sealed class FakeClockTests
{
    [Fact]
    public void Advance_increments_UtcNow_and_LocalNow_by_delta()
    {
        var start = new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var clock = new FakeClock(start);

        clock.Advance(TimeSpan.FromSeconds(90));

        clock.UtcNow.Should().Be(start + TimeSpan.FromSeconds(90));
        clock.LocalNow.Should().Be(clock.UtcNow);
    }

    [Fact]
    public void Set_replaces_current_time()
    {
        var start = new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var clock = new FakeClock(start);
        var target = new DateTimeOffset(2024, 6, 15, 8, 30, 0, TimeSpan.Zero);

        clock.Set(target);

        clock.UtcNow.Should().Be(target);
        clock.LocalNow.Should().Be(target);
    }
}
