namespace HaxelTimer.Core.Common;

public static class ElapsedTime
{
    public static string ToDisplayString(TimeSpan value) =>
        value.Days > 0
            ? value.ToString(@"d\.hh\:mm\:ss")
            : value.ToString(@"hh\:mm\:ss");
}
