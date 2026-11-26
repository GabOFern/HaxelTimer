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

    private sealed record CountdownDto(int Hours, int Minutes, int Seconds);

    private sealed record RoutineStepDto(string Name, int Minutes, int Seconds);

    private sealed record RoutineDto(string Name, List<RoutineStepDto> Steps);

    private sealed record AdhdDto(int AwaySeconds, string WindowId);
}
