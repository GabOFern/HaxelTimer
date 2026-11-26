namespace HaxelTimer.Core.Focus;

/// <summary>
/// Janela top-level aberta, para seleção na UI ADHD.
/// </summary>
public sealed record OpenWindowInfo(
    string WindowId,
    string ProcessName,
    string Title,
    string Display);
