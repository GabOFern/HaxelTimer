namespace HaxelTimer.Core.Configs;

public interface IConfigRepository
{
    Task<SavedConfig> AddAsync(SavedConfig config, CancellationToken cancellationToken = default);

    Task<SavedConfig?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SavedConfig>> ListByTypeAsync(
        FeatureType featureType,
        CancellationToken cancellationToken = default);

    Task<SavedConfig> UpdateAsync(SavedConfig config, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
