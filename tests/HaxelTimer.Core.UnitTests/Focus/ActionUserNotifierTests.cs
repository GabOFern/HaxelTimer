using FluentAssertions;
using HaxelTimer.Core.Focus;

namespace HaxelTimer.Core.UnitTests.Focus;

public sealed class ActionUserNotifierTests
{
    [Fact]
    public void NotifyReturnToFocus_InvokesCallbackOnce()
    {
        string? gotId = null;
        TimeSpan? gotAway = null;
        var calls = 0;
        var notifier = new ActionUserNotifier((id, away) =>
        {
            calls++;
            gotId = id;
            gotAway = away;
        });

        notifier.NotifyReturnToFocus("code:MyApp", TimeSpan.FromSeconds(12));

        calls.Should().Be(1);
        gotId.Should().Be("code:MyApp");
        gotAway.Should().Be(TimeSpan.FromSeconds(12));
    }

    [Fact]
    public void Ctor_NullAction_Throws()
    {
        var act = () => new ActionUserNotifier(null!);
        act.Should().Throw<ArgumentNullException>();
    }
}
