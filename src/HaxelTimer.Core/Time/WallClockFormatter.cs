using System.Globalization;

namespace HaxelTimer.Core.Time;

/// <summary>
/// Pure helper: local wall-clock display strings (SPEC-V2 §3).
/// </summary>
public static class WallClockFormatter
{
    /// <summary>Formats local time as <c>HH:mm:ss</c>.</summary>
    public static string Format(DateTimeOffset local) =>
        local.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>Optional date line as <c>dd/MM/yyyy</c>.</summary>
    public static string FormatDate(DateTimeOffset local) =>
        local.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
