using FluentAssertions;
using HaxelTimer.Core.Configs;
using HaxelTimer.Infrastructure.Persistence;

namespace HaxelTimer.Core.UnitTests.Configs;

public sealed class JsonConfigRepositoryTests
{
    [Fact]
    public void DefaultFilePath_points_to_LocalAppData_HaxelTimer()
    {
        var expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HaxelTimer",
            "configs.json");

        JsonConfigRepository.DefaultFilePath.Should().Be(expected);
    }

    [Fact]
    public async Task Missing_file_starts_empty_without_throwing()
    {
        var path = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"), "missing.json");

        var act = () => new JsonConfigRepository(path);
        act.Should().NotThrow();

        var repo = new JsonConfigRepository(path);
        (await repo.ListByTypeAsync(FeatureType.Alarm)).Should().BeEmpty();
    }

    [Fact]
    public async Task Add_Update_Delete_persist_to_disk()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "configs.json");

        try
        {
            var id = Guid.NewGuid();
            var repo = new JsonConfigRepository(path);

            await repo.AddAsync(new SavedConfig("Focus", FeatureType.Pomodoro, "{}", id));
            File.Exists(path).Should().BeTrue();

            await repo.UpdateAsync(new SavedConfig("Deep Focus", FeatureType.Pomodoro, """{"focus":50}""", id));
            await repo.DeleteAsync(id);

            var reloaded = new JsonConfigRepository(path);
            (await reloaded.GetAsync(id)).Should().BeNull();
            (await reloaded.ListByTypeAsync(FeatureType.Pomodoro)).Should().BeEmpty();
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Duplicate_name_same_type_throws_without_writing_duplicate()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "configs.json");

        try
        {
            var repo = new JsonConfigRepository(path);
            await repo.AddAsync(new SavedConfig("Morning", FeatureType.Alarm, "{}"));

            var act = async () => await repo.AddAsync(new SavedConfig("morning", FeatureType.Alarm, """{"v":1}"""));
            await act.Should().ThrowAsync<InvalidOperationException>();

            var reloaded = new JsonConfigRepository(path);
            var alarms = await reloaded.ListByTypeAsync(FeatureType.Alarm);
            alarms.Should().ContainSingle().Which.OptionsJson.Should().Be("{}");
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
