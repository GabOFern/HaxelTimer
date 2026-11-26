using System.Text.Json;
using FluentAssertions;
using HaxelTimer.Core.Configs;

namespace HaxelTimer.RegressionTests;

public sealed class PresetOptionsRegressionTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public void Preset_CountdownOptionsJson_RoundTrips()
    {
        var json = """{"hours":0,"minutes":1,"seconds":5}""";
        var dto = JsonSerializer.Deserialize<CountdownDto>(json, JsonOptions);
        dto.Should().NotBeNull();
        dto!.Minutes.Should().Be(1);
        dto.Seconds.Should().Be(5);

        var again = JsonSerializer.Serialize(dto, JsonOptions);
        JsonSerializer.Deserialize<CountdownDto>(again, JsonOptions).Should().BeEquivalentTo(dto);
    }

    [Fact]
    public void Preset_RoutineOptionsJson_RoundTripsSteps()
    {
        var json = """{"name":"Treino","steps":[{"name":"Agachar","minutes":2,"seconds":0},{"name":"Descanso","minutes":1,"seconds":0}]}""";
        var dto = JsonSerializer.Deserialize<RoutineDto>(json, JsonOptions);
        dto.Should().NotBeNull();
        dto!.Name.Should().Be("Treino");
        dto.Steps.Should().HaveCount(2);
        dto.Steps[0].Name.Should().Be("Agachar");

        var saved = new SavedConfig("Treino", FeatureType.Routine, JsonSerializer.Serialize(dto, JsonOptions));
        var reloaded = JsonSerializer.Deserialize<RoutineDto>(saved.OptionsJson, JsonOptions);
        reloaded.Should().BeEquivalentTo(dto);
    }

    [Fact]
    public void Preset_RoutineOptionsJson_RoundTripsRepeat()
    {
        var json = """{"name":"Circuito","steps":[{"name":"Work","minutes":2,"seconds":0,"repeat":3},{"name":"Rest","minutes":1,"seconds":0}]}""";
        var dto = JsonSerializer.Deserialize<RoutineDto>(json, JsonOptions);
        dto.Should().NotBeNull();
        dto!.Steps[0].Repeat.Should().Be(3);
        dto.Steps[1].Repeat.Should().BeNull();

        var saved = new SavedConfig("Circuito", FeatureType.Routine, JsonSerializer.Serialize(dto, JsonOptions));
        saved.OptionsJson.Should().Contain("\"repeat\":3");
        PresetSummaryFormatter.Format(saved).Should().Be("4 passos · total 7m");

        var reloaded = JsonSerializer.Deserialize<RoutineDto>(saved.OptionsJson, JsonOptions);
        reloaded!.Steps[0].Repeat.Should().Be(3);
    }

    [Fact]
    public void Preset_AdhdOptionsJson_RoundTripsAwaySecondsAndWindowId()
    {
        var json = """{"awaySeconds":30,"windowId":"process:title"}""";
        var dto = JsonSerializer.Deserialize<AdhdDto>(json, JsonOptions);
        dto.Should().NotBeNull();
        dto!.AwaySeconds.Should().Be(30);
        dto.WindowId.Should().Be("process:title");

        var saved = new SavedConfig("Foco Notepad", FeatureType.Adhd, JsonSerializer.Serialize(dto, JsonOptions));
        saved.OptionsJson.Should().Contain("awaySeconds");
        saved.OptionsJson.Should().Contain("windowId");

        var reloaded = JsonSerializer.Deserialize<AdhdDto>(saved.OptionsJson, JsonOptions);
        reloaded.Should().BeEquivalentTo(dto);
    }

    [Fact]
    public void Preset_AdhdOptionsJson_V2_AllowedWindowIds_RoundTrips()
    {
        var json = """{"awaySeconds":30,"allowedWindowIds":["Obsidian","msedge","Code"]}""";
        var dto = JsonSerializer.Deserialize<AdhdDto>(json, JsonOptions);
        dto.Should().NotBeNull();
        dto!.AwaySeconds.Should().Be(30);
        dto.AllowedWindowIds.Should().BeEquivalentTo("Obsidian", "msedge", "Code");
        dto.WindowId.Should().BeNull();

        var saved = new SavedConfig("Estudo", FeatureType.Adhd, JsonSerializer.Serialize(dto, JsonOptions));
        saved.OptionsJson.Should().Contain("allowedWindowIds");
        PresetSummaryFormatter.Format(saved).Should().Be("30s · 3 apps");
    }

    [Fact]
    public void Preset_AdhdOptionsJson_V1_WindowId_MigratesToSingleAllowListSummary()
    {
        var json = """{"awaySeconds":30,"windowId":"Obsidian"}""";
        var dto = JsonSerializer.Deserialize<AdhdDto>(json, JsonOptions);
        dto.Should().NotBeNull();

        var allowed = ResolveAllowed(dto!);
        allowed.Should().ContainSingle().Which.Should().Be("Obsidian");

        var saved = new SavedConfig("V1", FeatureType.Adhd, json);
        PresetSummaryFormatter.Format(saved).Should().Be("30s · 1 app");
    }

    private static IReadOnlyList<string> ResolveAllowed(AdhdDto dto)
    {
        if (dto.AllowedWindowIds is { Count: > 0 })
            return dto.AllowedWindowIds;
        if (!string.IsNullOrWhiteSpace(dto.WindowId))
            return new[] { dto.WindowId };
        return Array.Empty<string>();
    }

    private sealed record CountdownDto(int Hours, int Minutes, int Seconds);

    private sealed record RoutineStepDto(string Name, int Minutes, int Seconds, int? Repeat = null);

    private sealed record RoutineDto(string Name, List<RoutineStepDto> Steps);

    private sealed record AdhdDto(
        int AwaySeconds,
        string? WindowId = null,
        List<string>? AllowedWindowIds = null);
}
