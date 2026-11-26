using System.Text.Json;
using System.Text.Json.Serialization;
using HaxelTimer.Core.Configs;

namespace HaxelTimer.Infrastructure.Persistence;

public sealed class JsonConfigRepository : IConfigRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly object _gate = new();
    private readonly string _filePath;
    private InMemoryConfigRepository _inner;

    public JsonConfigRepository(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        _inner = new InMemoryConfigRepository();
        LoadFromDisk();
    }

    public static string DefaultFilePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HaxelTimer",
            "configs.json");

    public Task<SavedConfig> AddAsync(SavedConfig config, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var result = _inner.AddAsync(config, cancellationToken).GetAwaiter().GetResult();
            FlushUnlocked();
            return Task.FromResult(result);
        }
    }

    public Task<SavedConfig?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return _inner.GetAsync(id, cancellationToken);
        }
    }

    public Task<IReadOnlyList<SavedConfig>> ListByTypeAsync(
        FeatureType featureType,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return _inner.ListByTypeAsync(featureType, cancellationToken);
        }
    }

    public Task<SavedConfig> UpdateAsync(SavedConfig config, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var result = _inner.UpdateAsync(config, cancellationToken).GetAwaiter().GetResult();
            FlushUnlocked();
            return Task.FromResult(result);
        }
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _inner.DeleteAsync(id, cancellationToken).GetAwaiter().GetResult();
            FlushUnlocked();
            return Task.CompletedTask;
        }
    }

    private void LoadFromDisk()
    {
        if (!File.Exists(_filePath))
            return;

        try
        {
            var json = File.ReadAllText(_filePath);
            var file = JsonSerializer.Deserialize<ConfigFileDto>(json, SerializerOptions);
            if (file?.Configs is null)
            {
                _inner = new InMemoryConfigRepository();
                return;
            }

            foreach (var entry in file.Configs)
            {
                if (entry is null || string.IsNullOrWhiteSpace(entry.Name) || entry.OptionsJson is null)
                    continue;

                _inner.AddAsync(new SavedConfig(entry.Name, entry.FeatureType, entry.OptionsJson, entry.Id))
                    .GetAwaiter()
                    .GetResult();
            }
        }
        catch (JsonException)
        {
            _inner = new InMemoryConfigRepository();
        }
        catch (IOException)
        {
            _inner = new InMemoryConfigRepository();
        }
        catch (UnauthorizedAccessException)
        {
            _inner = new InMemoryConfigRepository();
        }
        catch (ArgumentException)
        {
            // Entrada inválida no arquivo → inicia vazio
            _inner = new InMemoryConfigRepository();
        }
        catch (InvalidOperationException)
        {
            // Duplicatas / inconsistências no arquivo → inicia vazio
            _inner = new InMemoryConfigRepository();
        }
    }

    private void FlushUnlocked()
    {
        var configs = Enum.GetValues<FeatureType>()
            .SelectMany(type => _inner.ListByTypeAsync(type).GetAwaiter().GetResult())
            .Select(c => new ConfigEntryDto
            {
                Id = c.Id,
                Name = c.Name,
                FeatureType = c.FeatureType,
                OptionsJson = c.OptionsJson
            })
            .ToList();

        var file = new ConfigFileDto
        {
            Version = 1,
            Configs = configs
        };

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(file, SerializerOptions);
        File.WriteAllText(_filePath, json);
    }

    private sealed class ConfigFileDto
    {
        public int Version { get; set; }

        public List<ConfigEntryDto>? Configs { get; set; }
    }

    private sealed class ConfigEntryDto
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = "";

        public FeatureType FeatureType { get; set; }

        public string OptionsJson { get; set; } = "{}";
    }
}
