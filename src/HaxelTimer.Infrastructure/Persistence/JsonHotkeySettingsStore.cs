using System.Text.Json;
using System.Text.Json.Serialization;
using HaxelTimer.Core.Hotkeys;

namespace HaxelTimer.Infrastructure.Persistence;

/// <summary>
/// Persists <see cref="HotkeySettings"/> to JSON under LocalAppData (SPEC-V2 §8).
/// Missing or corrupt files yield <see cref="HotkeySettings.Defaults"/>.
/// </summary>
public sealed class JsonHotkeySettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly object _gate = new();
    private readonly string _filePath;

    public JsonHotkeySettingsStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public static string DefaultFilePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HaxelTimer",
            "hotkeys.json");

    public HotkeySettings Load()
    {
        lock (_gate)
        {
            if (!File.Exists(_filePath))
                return HotkeySettings.Defaults;

            try
            {
                var json = File.ReadAllText(_filePath);
                var dto = JsonSerializer.Deserialize<HotkeySettingsDto>(json, SerializerOptions);
                if (dto is null)
                    return HotkeySettings.Defaults;

                var advance = string.IsNullOrWhiteSpace(dto.RoutineAdvanceKey)
                    ? HotkeySettings.Defaults.RoutineAdvanceKey
                    : dto.RoutineAdvanceKey.Trim();
                var stopwatch = string.IsNullOrWhiteSpace(dto.StopwatchToggleKey)
                    ? HotkeySettings.Defaults.StopwatchToggleKey
                    : dto.StopwatchToggleKey.Trim();

                return new HotkeySettings(advance, stopwatch);
            }
            catch (JsonException)
            {
                return HotkeySettings.Defaults;
            }
            catch (IOException)
            {
                return HotkeySettings.Defaults;
            }
            catch (UnauthorizedAccessException)
            {
                return HotkeySettings.Defaults;
            }
        }
    }

    public void Save(HotkeySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        lock (_gate)
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var dto = new HotkeySettingsDto
            {
                Version = 1,
                RoutineAdvanceKey = settings.RoutineAdvanceKey,
                StopwatchToggleKey = settings.StopwatchToggleKey
            };

            var json = JsonSerializer.Serialize(dto, SerializerOptions);
            File.WriteAllText(_filePath, json);
        }
    }

    private sealed class HotkeySettingsDto
    {
        public int Version { get; set; }

        public string? RoutineAdvanceKey { get; set; }

        public string? StopwatchToggleKey { get; set; }
    }
}
