using FluentAssertions;
using HaxelTimer.Core.Focus;

namespace HaxelTimer.Core.UnitTests.Focus;

public sealed class FocusWindowMatchingTests
{
    [Fact]
    public void Exact_match_returns_true()
    {
        FocusWindowMatching.IsOnFocusTarget("notepad:Doc", "notepad:Doc").Should().BeTrue();
    }

    [Fact]
    public void Process_only_target_matches_process_title_foreground()
    {
        FocusWindowMatching.IsOnFocusTarget("notepad:Other", "notepad").Should().BeTrue();
    }

    [Fact]
    public void Process_title_target_matches_same_process_different_title()
    {
        FocusWindowMatching.IsOnFocusTarget("notepad:Other", "notepad:Doc").Should().BeTrue();
    }

    [Fact]
    public void Different_process_returns_false()
    {
        FocusWindowMatching.IsOnFocusTarget("chrome:x", "notepad:Doc").Should().BeFalse();
    }

    [Fact]
    public void Null_or_whitespace_focused_returns_false()
    {
        FocusWindowMatching.IsOnFocusTarget(null, "notepad").Should().BeFalse();
        FocusWindowMatching.IsOnFocusTarget("  ", "notepad").Should().BeFalse();
    }

    [Fact]
    public void Case_insensitive_process_match()
    {
        FocusWindowMatching.IsOnFocusTarget("NOTEPAD:A", "notepad:B").Should().BeTrue();
    }
}
