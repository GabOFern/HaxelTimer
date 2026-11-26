using FluentAssertions;
using HaxelTimer.Core.Assets;

namespace HaxelTimer.Core.UnitTests.Assets;

public sealed class AppIconPathsTests
{
    [Fact]
    public void ResolveRelativeToBase_CombinesAssetsAndFileName()
    {
        var path = AppIconPaths.ResolveRelativeToBase(@"C:\App");

        path.Should().Be(Path.Combine(@"C:\App", "Assets", "app.ico"));
        Path.GetFileName(path).Should().Be(AppIconPaths.FileName);
        Path.GetFileName(Path.GetDirectoryName(path)).Should().Be(AppIconPaths.FolderName);
    }

    [Fact]
    public void ResolveRelativeToBase_WithTrailingSeparator_StillEndsUnderAssets()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "HaxelTimerBase") + Path.DirectorySeparatorChar;
        var path = AppIconPaths.ResolveRelativeToBase(baseDir);

        path.Should().EndWith(Path.Combine("Assets", "app.ico"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolveRelativeToBase_NullOrWhiteSpace_Throws(string? baseDirectory)
    {
        var act = () => AppIconPaths.ResolveRelativeToBase(baseDirectory!);
        act.Should().Throw<ArgumentException>();
    }
}
