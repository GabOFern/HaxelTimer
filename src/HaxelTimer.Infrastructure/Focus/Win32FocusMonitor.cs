using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using HaxelTimer.Core.Focus;

namespace HaxelTimer.Infrastructure.Focus;

/// <summary>
/// Windows foreground-window monitor via user32.
/// <para>
/// Window id format: <c>{processName}:{title}</c> when title is non-empty; otherwise <c>{processName}</c>.
/// Chosen so ADHD Start can capture the current FG id and compare with ordinal equality on each Tick.
/// </para>
/// <para>
/// <see cref="GetFocusedWindowId"/> queries the live foreground window each call (no internal timer);
/// <see cref="FocusChanged"/> is unused (poll-driven session).
/// </para>
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32FocusMonitor : IFocusMonitor
{
#pragma warning disable CS0067 // Event optional; AdhdFocusSession polls GetFocusedWindowId
    public event EventHandler<FocusChangedEventArgs>? FocusChanged;
#pragma warning restore CS0067

    public string? GetFocusedWindowId()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return null;

        _ = GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == 0)
            return null;

        string? processName = null;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            processName = process.ProcessName;
        }
        catch (ArgumentException)
        {
            // Process exited between FG query and GetProcessById.
        }
        catch (InvalidOperationException)
        {
        }

        if (string.IsNullOrWhiteSpace(processName))
            return null;

        var title = GetWindowTitle(hwnd);
        return string.IsNullOrEmpty(title)
            ? processName
            : $"{processName}:{title}";
    }

    private static string GetWindowTitle(IntPtr hwnd)
    {
        var length = GetWindowTextLength(hwnd);
        if (length <= 0)
            return string.Empty;

        var buffer = new StringBuilder(length + 1);
        _ = GetWindowText(hwnd, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
}
