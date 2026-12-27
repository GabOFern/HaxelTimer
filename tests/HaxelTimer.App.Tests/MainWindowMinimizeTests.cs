using System.Windows;
using static HaxelTimer.App.Tests.WpfTestHost;

namespace HaxelTimer.App.Tests;

public sealed class MainWindowMinimizeTests
{
    [Theory]
    [Trait("TestId", "T-MIN-01")]
    [InlineData(WindowState.Normal)]
    [InlineData(WindowState.Maximized)]
    public void T_MIN_01_Minimize_KeepsWindowInTaskbar_AndNativeRestoreReturnsPreviousState(WindowState initialState)
    {
        WithWindow(window =>
        {
            Minimize(window);
            AssertMinimized(window);

            Restore(window);
            AssertRestored(window, initialState);
        }, initialState);
    }
}
