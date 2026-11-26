using FluentAssertions;
using HaxelTimer.Core.Configs;

namespace HaxelTimer.RegressionTests;

public sealed class ConfigRegressionTests
{
    [Fact]
    public async Task Config_SaveAndListByType_ReturnsOnlyThatType()
    {
        IConfigRepository repo = new InMemoryConfigRepository();

        await repo.AddAsync(new SavedConfig("Wake", FeatureType.Alarm, """{"target":"07:00","volume":70}"""));
        await repo.AddAsync(new SavedConfig("Nap", FeatureType.Alarm, """{"target":"13:00","volume":50}"""));
        await repo.AddAsync(new SavedConfig("Sprint", FeatureType.Countdown, """{"duration":"00:25:00"}"""));
        await repo.AddAsync(new SavedConfig("Deep", FeatureType.Pomodoro, """{"focus":25,"break":5}"""));

        var alarms = await repo.ListByTypeAsync(FeatureType.Alarm);
        var countdowns = await repo.ListByTypeAsync(FeatureType.Countdown);
        var pomodoros = await repo.ListByTypeAsync(FeatureType.Pomodoro);
        var stopwatches = await repo.ListByTypeAsync(FeatureType.Stopwatch);

        alarms.Should().HaveCount(2);
        alarms.Should().OnlyContain(c => c.FeatureType == FeatureType.Alarm);
        alarms.Select(c => c.Name).Should().BeEquivalentTo(["Wake", "Nap"]);

        countdowns.Should().ContainSingle()
            .Which.Name.Should().Be("Sprint");

        pomodoros.Should().ContainSingle()
            .Which.Name.Should().Be("Deep");

        stopwatches.Should().BeEmpty();
    }

    [Fact]
    public async Task Config_DuplicateNameSameType_Fails()
    {
        IConfigRepository repo = new InMemoryConfigRepository();

        await repo.AddAsync(new SavedConfig("Morning", FeatureType.Alarm, "{}"));

        var act = async () => await repo.AddAsync(new SavedConfig("morning", FeatureType.Alarm, """{"v":1}"""));

        await act.Should().ThrowAsync<InvalidOperationException>();

        var alarms = await repo.ListByTypeAsync(FeatureType.Alarm);
        alarms.Should().ContainSingle()
            .Which.OptionsJson.Should().Be("{}");
    }
}
