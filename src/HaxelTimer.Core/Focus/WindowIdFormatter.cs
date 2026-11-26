namespace HaxelTimer.Core.Focus;

/// <summary>
/// Formato do window id: <c>{processName}:{title}</c> quando o título não é vazio; senão <c>{processName}</c>.
/// </summary>
public static class WindowIdFormatter
{
    public static string Format(string processName, string? title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(processName);

        return string.IsNullOrEmpty(title)
            ? processName
            : $"{processName}:{title}";
    }

    /// <summary>
    /// Extrai o nome do processo (parte antes do primeiro ':').
    /// </summary>
    public static string GetProcessName(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);

        var colon = windowId.IndexOf(':');
        return colon < 0 ? windowId : windowId[..colon];
    }
}
