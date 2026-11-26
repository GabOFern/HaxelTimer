namespace HaxelTimer.Core.Focus;

public interface IFocusMonitor
{
    string? GetFocusedWindowId();

    event EventHandler<FocusChangedEventArgs>? FocusChanged;
}
