using FluentAssertions;
using HaxelTimer.Core.Assets;

namespace HaxelTimer.RegressionTests;

/// <summary>
/// Named regression scenarios for Fluent visual assets (SPEC-V2 §7 / V2-M7).
/// </summary>
public sealed class FluentVisualRegressionTests
{
    [Fact]
    public void Fluent_AppIconPath_ResolvesUnderAssets()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "HaxelTimerFluent", Guid.NewGuid().ToString("N"));
        var expected = Path.Combine(baseDir, "Assets", "app.ico");

        var actual = AppIconPaths.ResolveRelativeToBase(baseDir);

        actual.Should().Be(expected);
        actual.Should().Contain(Path.DirectorySeparatorChar + "Assets" + Path.DirectorySeparatorChar);
        Path.GetFileName(actual).Should().Be("app.ico");
    }
}
