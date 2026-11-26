using FluentAssertions;
using HaxelTimer.Core.Configs;

namespace HaxelTimer.Core.UnitTests.Configs;

public sealed class InMemoryConfigRepositoryTests
{
    private readonly InMemoryConfigRepository _sut = new();

    [Fact]
    public async Task Add_Get_Update_Delete_round_trips()
    {
        var created = new SavedConfig("Morning", FeatureType.Alarm, """{"target":"07:00"}""");

        var added = await _sut.AddAsync(created);
        added.Id.Should().Be(created.Id);

        var loaded = await _sut.GetAsync(created.Id);
        loaded.Should().NotBeNull();
        loaded!.Name.Should().Be("Morning");
        loaded.FeatureType.Should().Be(FeatureType.Alarm);
        loaded.OptionsJson.Should().Be("""{"target":"07:00"}""");

        var updated = new SavedConfig("Morning Alarm", FeatureType.Alarm, """{"target":"07:30"}""", created.Id);
        var result = await _sut.UpdateAsync(updated);
        result.Name.Should().Be("Morning Alarm");
        result.OptionsJson.Should().Be("""{"target":"07:30"}""");

        (await _sut.GetAsync(created.Id))!.Name.Should().Be("Morning Alarm");

        await _sut.DeleteAsync(created.Id);
        (await _sut.GetAsync(created.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Add_rejects_duplicate_name_same_type_case_insensitive()
    {
        await _sut.AddAsync(new SavedConfig("Focus", FeatureType.Pomodoro, "{}"));

        var act = async () => await _sut.AddAsync(new SavedConfig("focus", FeatureType.Pomodoro, "{}"));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*focus*Pomodoro*");
    }

    [Fact]
    public async Task Add_allows_same_name_on_different_types()
    {
        await _sut.AddAsync(new SavedConfig("Focus", FeatureType.Pomodoro, "{}"));
        await _sut.AddAsync(new SavedConfig("Focus", FeatureType.Countdown, """{"duration":"00:05:00"}"""));

        var pomodoros = await _sut.ListByTypeAsync(FeatureType.Pomodoro);
        var countdowns = await _sut.ListByTypeAsync(FeatureType.Countdown);

        pomodoros.Should().ContainSingle().Which.Name.Should().Be("Focus");
        countdowns.Should().ContainSingle().Which.Name.Should().Be("Focus");
    }

    [Fact]
    public async Task ListByType_returns_only_that_type()
    {
        await _sut.AddAsync(new SavedConfig("A1", FeatureType.Alarm, "{}"));
        await _sut.AddAsync(new SavedConfig("A2", FeatureType.Alarm, "{}"));
        await _sut.AddAsync(new SavedConfig("S1", FeatureType.Stopwatch, "{}"));

        var alarms = await _sut.ListByTypeAsync(FeatureType.Alarm);

        alarms.Select(c => c.Name).Should().BeEquivalentTo(["A1", "A2"]);
        alarms.Should().OnlyContain(c => c.FeatureType == FeatureType.Alarm);
    }

    [Fact]
    public void SavedConfig_rejects_whitespace_name()
    {
        var act = () => new SavedConfig("   ", FeatureType.Alarm, "{}");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public async Task Update_rejects_duplicate_name_same_type()
    {
        var first = await _sut.AddAsync(new SavedConfig("Alpha", FeatureType.Routine, "{}"));
        var second = await _sut.AddAsync(new SavedConfig("Beta", FeatureType.Routine, "{}"));

        var act = async () => await _sut.UpdateAsync(
            new SavedConfig("alpha", FeatureType.Routine, "{}", second.Id));

        await act.Should().ThrowAsync<InvalidOperationException>();
        (await _sut.GetAsync(first.Id))!.Name.Should().Be("Alpha");
    }

    [Fact]
    public async Task Get_unknown_id_returns_null()
    {
        (await _sut.GetAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task Delete_unknown_id_throws()
    {
        var act = async () => await _sut.DeleteAsync(Guid.NewGuid());

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }
}
