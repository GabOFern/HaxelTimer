using FluentAssertions;
using HaxelTimer.Core.Focus;

namespace HaxelTimer.Core.UnitTests.Focus;

public sealed class WindowIdFormatterTests
{
    [Fact]
    public void Format_with_title_uses_colon()
    {
        WindowIdFormatter.Format("chrome", "YouTube").Should().Be("chrome:YouTube");
    }

    [Fact]
    public void Format_without_title_is_process_only()
    {
        WindowIdFormatter.Format("chrome", null).Should().Be("chrome");
        WindowIdFormatter.Format("chrome", "").Should().Be("chrome");
    }

    [Fact]
    public void GetProcessName_splits_on_first_colon()
    {
        WindowIdFormatter.GetProcessName("notepad:Doc:extra").Should().Be("notepad");
        WindowIdFormatter.GetProcessName("notepad").Should().Be("notepad");
    }
}
