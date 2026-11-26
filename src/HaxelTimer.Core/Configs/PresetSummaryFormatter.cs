using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaxelTimer.Core.Configs;

/// <summary>
/// Pure helper: OptionsJson of a <see cref="SavedConfig"/> → short summary for preset cards (SPEC-V2 §1.4.1).
/// </summary>
public static class PresetSummaryFormatter
{
    private const string EmDash = "—";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static string Format(SavedConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        try
        {
            return config.FeatureType switch
            {
                FeatureType.Countdown => FormatCountdown(config.OptionsJson),
                FeatureType.Alarm => FormatAlarm(config.OptionsJson),
                FeatureType.Pomodoro => FormatPomodoro(config.OptionsJson),
                FeatureType.Routine => FormatRoutine(config.OptionsJson),
                FeatureType.Adhd => FormatAdhd(config.OptionsJson),
                _ => EmDash
            };
        }
        catch (JsonException)
        {
            return EmDash;
        }
    }

    private static string FormatCountdown(string optionsJson)
    {
        var dto = JsonSerializer.Deserialize<CountdownOptions>(optionsJson, JsonOptions);
        if (dto is null)
            return EmDash;

        if (dto.Hours > 0)
            return $"{dto.Hours}:{dto.Minutes:00}:{dto.Seconds:00}";

        return $"{dto.Minutes:00}:{dto.Seconds:00}";
    }

    private static string FormatAlarm(string optionsJson)
    {
        var dto = JsonSerializer.Deserialize<AlarmOptions>(optionsJson, JsonOptions);
        if (dto is null || string.IsNullOrWhiteSpace(dto.Time))
            return EmDash;

        return $"{dto.Time.Trim()} · vol {dto.Volume}";
    }

    private static string FormatPomodoro(string optionsJson)
    {
        var dto = JsonSerializer.Deserialize<PomodoroOptions>(optionsJson, JsonOptions);
        if (dto is null)
            return EmDash;

        var summary = $"{dto.FocusMinutes}m foco / {dto.BreakMinutes}m pausa";
        if (dto.LongBreakMinutes is int longBreak)
            summary += $" / {longBreak}m longa";

        return summary;
    }

    private static string FormatRoutine(string optionsJson)
    {
        var dto = JsonSerializer.Deserialize<RoutineOptions>(optionsJson, JsonOptions);
        if (dto?.Steps is null)
            return EmDash;

        // Count after expansion (SPEC-V2 §4): each step contributes EffectiveRepeat copies.
        var n = 0;
        var totalSeconds = 0;
        foreach (var s in dto.Steps)
        {
            var repeat = s.Repeat is int r && r >= 1 ? r : 1;
            n += repeat;
            totalSeconds += (s.Minutes * 60 + s.Seconds) * repeat;
        }

        if (totalSeconds <= 0)
            return $"{n} passos";

        var totalMinutes = totalSeconds / 60;
        return $"{n} passos · total {totalMinutes}m";
    }

    private static string FormatAdhd(string optionsJson)
    {
        var dto = JsonSerializer.Deserialize<AdhdOptions>(optionsJson, JsonOptions);
        if (dto is null)
            return EmDash;

        if (dto.AllowedWindowIds is { Count: > 0 })
        {
            var n = dto.AllowedWindowIds.Count;
            var appsLabel = n == 1 ? "1 app" : $"{n} apps";
            return $"{dto.AwaySeconds}s · {appsLabel}";
        }

        if (!string.IsNullOrWhiteSpace(dto.WindowId))
            return $"{dto.AwaySeconds}s · 1 app";

        return EmDash;
    }

    private sealed record CountdownOptions(int Hours, int Minutes, int Seconds);

    private sealed record AlarmOptions(string Time, int Volume);

    private sealed record PomodoroOptions(
        int FocusMinutes,
        int BreakMinutes,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? LongBreakMinutes = null);

    private sealed record RoutineStepOptions(int Minutes, int Seconds, int? Repeat = null);

    private sealed record RoutineOptions(List<RoutineStepOptions>? Steps);

    private sealed record AdhdOptions(
        int AwaySeconds,
        string? WindowId = null,
        List<string>? AllowedWindowIds = null);
}
