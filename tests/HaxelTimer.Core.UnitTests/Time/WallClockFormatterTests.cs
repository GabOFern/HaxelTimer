using FluentAssertions;
using HaxelTimer.Core.Time;

namespace HaxelTimer.Core.UnitTests.Time;

public sealed class WallClockFormatterTests
{
    [Theory]
    [InlineData(14, 30, 0, "14:30:00")]
    [InlineData(9, 5, 7, "09:05:07")]
    [InlineData(0, 0, 0, "00:00:00")]
    [InlineData(23, 59, 59, "23:59:59")]
    public void Format_ReturnsHHmmss(int hour, int minute, int second, string expected)
    {
        var local = new DateTimeOffset(2026, 11, 26, hour, minute, second, TimeSpan.FromHours(-3));

        WallClockFormatter.Format(local).Should().Be(expected);
    }

    [Theory]
    [InlineData(2026, 11, 26, "26/11/2026")]
    [InlineData(2024, 1, 5, "05/01/2024")]
    [InlineData(2000, 12, 31, "31/12/2000")]
    public void FormatDate_ReturnsDdMmYyyy(int year, int month, int day, string expected)
    {
        var local = new DateTimeOffset(year, month, day, 14, 30, 0, TimeSpan.FromHours(-3));

        WallClockFormatter.FormatDate(local).Should().Be(expected);
    }

    [Fact]
    public void Format_IgnoresDateComponent()
    {
        var a = new DateTimeOffset(2020, 1, 1, 8, 15, 42, TimeSpan.Zero);
        var b = new DateTimeOffset(2099, 12, 31, 8, 15, 42, TimeSpan.FromHours(5));

        WallClockFormatter.Format(a).Should().Be(WallClockFormatter.Format(b));
    }
}
