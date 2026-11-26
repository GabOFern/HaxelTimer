namespace HaxelTimer.Core.Hotkeys;

/// <summary>
/// Configurable window/global hotkey bindings (SPEC-V2 §8). Values are WPF <c>Key</c> names (e.g. "F8").
/// </summary>
public sealed record HotkeySettings(
    string RoutineAdvanceKey = "F8",
    string StopwatchToggleKey = "F9")
{
    public static HotkeySettings Defaults { get; } = new();
}
