namespace HaxelTimer.Core.Focus;

public sealed class FocusChangedEventArgs : EventArgs
{
    public FocusChangedEventArgs(string? previousWindowId, string? currentWindowId)
    {
        PreviousWindowId = previousWindowId;
        CurrentWindowId = currentWindowId;
    }

    public string? PreviousWindowId { get; }

    public string? CurrentWindowId { get; }
}
