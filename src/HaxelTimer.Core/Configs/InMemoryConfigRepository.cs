namespace HaxelTimer.Core.Configs;

public sealed class InMemoryConfigRepository : IConfigRepository
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, SavedConfig> _byId = new();
    private readonly Dictionary<(FeatureType Type, string NameKey), Guid> _nameIndex = new();

    public Task<SavedConfig> AddAsync(SavedConfig config, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(config);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            EnsureNameAvailable(config.FeatureType, config.Name, excludingId: null);

            if (!_byId.TryAdd(config.Id, config))
                throw new InvalidOperationException($"A config with id '{config.Id}' already exists.");

            _nameIndex[NameKey(config.FeatureType, config.Name)] = config.Id;
        }

        return Task.FromResult(config);
    }

    public Task<SavedConfig?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _byId.TryGetValue(id, out var config);
            return Task.FromResult(config);
        }
    }

    public Task<IReadOnlyList<SavedConfig>> ListByTypeAsync(
        FeatureType featureType,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            IReadOnlyList<SavedConfig> list = _byId.Values
                .Where(c => c.FeatureType == featureType)
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return Task.FromResult(list);
        }
    }

    public Task<SavedConfig> UpdateAsync(SavedConfig config, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(config);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (!_byId.TryGetValue(config.Id, out var existing))
                throw new KeyNotFoundException($"Config '{config.Id}' was not found.");

            if (existing.FeatureType != config.FeatureType)
                throw new InvalidOperationException("Cannot change FeatureType of an existing config.");

            EnsureNameAvailable(config.FeatureType, config.Name, excludingId: config.Id);

            _nameIndex.Remove(NameKey(existing.FeatureType, existing.Name));
            _byId[config.Id] = config;
            _nameIndex[NameKey(config.FeatureType, config.Name)] = config.Id;
        }

        return Task.FromResult(config);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (!_byId.Remove(id, out var existing))
                throw new KeyNotFoundException($"Config '{id}' was not found.");

            _nameIndex.Remove(NameKey(existing.FeatureType, existing.Name));
        }

        return Task.CompletedTask;
    }

    private void EnsureNameAvailable(FeatureType featureType, string name, Guid? excludingId)
    {
        var key = NameKey(featureType, name);
        if (_nameIndex.TryGetValue(key, out var ownerId) && ownerId != excludingId)
            throw new InvalidOperationException(
                $"A config named '{name}' already exists for feature type '{featureType}'.");
    }

    private static (FeatureType Type, string NameKey) NameKey(FeatureType featureType, string name) =>
        (featureType, name.Trim().ToUpperInvariant());
}
