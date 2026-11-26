using HaxelTimer.Core.Focus;

namespace HaxelTimer.RegressionTests.TestDoubles;

public sealed class FakeFocusMonitor : IFocusMonitor
{
    private string? _focusedWindowId;

    public FakeFocusMonitor(string? initialWindowId = null) => _focusedWindowId = initialWindowId;

    public string? FocusedWindowId
    {
        get => _focusedWindowId;
        set
        {
            if (string.Equals(_focusedWindowId, value, StringComparison.Ordinal))
                return;

            var previous = _focusedWindowId;
            _focusedWindowId = value;
            FocusChanged?.Invoke(this, new FocusChangedEventArgs(previous, value));
        }
    }

    public string? GetFocusedWindowId() => _focusedWindowId;

    public event EventHandler<FocusChangedEventArgs>? FocusChanged;
}
