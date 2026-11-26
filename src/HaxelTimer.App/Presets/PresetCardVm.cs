using HaxelTimer.Core.Configs;

namespace HaxelTimer.App.Presets;

public sealed class PresetCardVm
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public SavedConfig Config { get; init; } = null!;
}
