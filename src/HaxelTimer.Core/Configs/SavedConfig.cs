namespace HaxelTimer.Core.Configs;

public sealed class SavedConfig
{
    public SavedConfig(string name, FeatureType featureType, string optionsJson, Guid? id = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(optionsJson);

        Id = id ?? Guid.NewGuid();
        Name = name.Trim();
        FeatureType = featureType;
        OptionsJson = optionsJson;
    }

    public Guid Id { get; }

    public string Name { get; }

    public FeatureType FeatureType { get; }

    /// <summary>
    /// Feature-specific options serialized as JSON (typed records live alongside each feature).
    /// </summary>
    public string OptionsJson { get; }
}
