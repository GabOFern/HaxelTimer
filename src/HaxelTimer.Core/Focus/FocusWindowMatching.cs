namespace HaxelTimer.Core.Focus;

/// <summary>
/// Matching de alvo ADHD: igualdade exata do window id, ou mesmo processo
/// (<c>process</c> / <c>process:title</c>), comparação <see cref="StringComparison.OrdinalIgnoreCase"/>.
/// </summary>
public static class FocusWindowMatching
{
    public static bool IsOnFocusTarget(string? focusedWindowId, string targetId)
    {
        if (string.IsNullOrWhiteSpace(focusedWindowId) || string.IsNullOrWhiteSpace(targetId))
            return false;

        if (string.Equals(focusedWindowId, targetId, StringComparison.OrdinalIgnoreCase))
            return true;

        var focusedProcess = WindowIdFormatter.GetProcessName(focusedWindowId);
        var targetProcess = WindowIdFormatter.GetProcessName(targetId);
        return string.Equals(focusedProcess, targetProcess, StringComparison.OrdinalIgnoreCase);
    }
}
