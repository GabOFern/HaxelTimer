using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using HaxelTimer.Core.Focus;

namespace HaxelTimer.Infrastructure.Focus;

/// <summary>
/// Enumera janelas top-level visíveis no Windows via <c>EnumWindows</c>.
/// Inclui: visível, título não vazio, sem owner (<c>GW_OWNER==0</c>), sem <c>WS_EX_TOOLWINDOW</c>.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32OpenWindowEnumerator : IOpenWindowEnumerator
{
    private const int GwOwner = 4;
    private const int GwlExStyle = -20;
    private const int WsExToolwindow = 0x00000080;

    public IReadOnlyList<OpenWindowInfo> ListOpenWindows()
    {
        var results = new List<OpenWindowInfo>();

        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd))
                return true;

            if (GetWindow(hwnd, GwOwner) != IntPtr.Zero)
                return true;

            // GWL_EXSTYLE via GetWindowLongPtr (x64-safe).
            var exStyle = unchecked((int)(long)GetWindowLongPtr(hwnd, GwlExStyle));
            if ((exStyle & WsExToolwindow) != 0)
                return true;

            var title = GetWindowTitle(hwnd);
            if (string.IsNullOrWhiteSpace(title))
                return true;

            var processName = TryGetProcessName(hwnd);
            if (string.IsNullOrWhiteSpace(processName))
                return true;

            var windowId = WindowIdFormatter.Format(processName, title);
            var display = $"{processName} — {title}";
            results.Add(new OpenWindowInfo(windowId, processName, title, display));
            return true;
        }, IntPtr.Zero);

        return results
            .OrderBy(w => w.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(w => w.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string? TryGetProcessName(IntPtr hwnd)
    {
        _ = GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == 0)
            return null;

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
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

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, int uCmd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
}
