using FluentAssertions;
using HaxelTimer.Core.Configs;
using HaxelTimer.Infrastructure.Persistence;

namespace HaxelTimer.RegressionTests;

public sealed class JsonConfigPersistRegressionTests
{
    [Fact]
    public async Task Config_JsonPersist_RoundTrip_SurvivesReload()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "configs.json");

        try
        {
            var original = new SavedConfig(
                "Wake",
                FeatureType.Alarm,
                """{"target":"07:00","volume":70}""");

            {
                IConfigRepository repo = new JsonConfigRepository(path);
                await repo.AddAsync(original);
                await repo.AddAsync(new SavedConfig("Sprint", FeatureType.Countdown, """{"duration":"00:25:00"}"""));
            }

            IConfigRepository reloaded = new JsonConfigRepository(path);

            var alarm = await reloaded.GetAsync(original.Id);
            alarm.Should().NotBeNull();
            alarm!.Name.Should().Be("Wake");
            alarm.FeatureType.Should().Be(FeatureType.Alarm);
            alarm.OptionsJson.Should().Be("""{"target":"07:00","volume":70}""");

            var countdowns = await reloaded.ListByTypeAsync(FeatureType.Countdown);
            countdowns.Should().ContainSingle()
                .Which.Name.Should().Be("Sprint");
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Config_JsonCorruptFile_StartsEmpty()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "configs.json");

        try
        {
            await File.WriteAllTextAsync(path, "{ not valid json !!!");

            JsonConfigRepository? repo = null;
            var act = () => repo = new JsonConfigRepository(path);
            act.Should().NotThrow();

            var alarms = await repo!.ListByTypeAsync(FeatureType.Alarm);
            alarms.Should().BeEmpty();

            (await repo.GetAsync(Guid.NewGuid())).Should().BeNull();
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
