using HaxelTimer.Core.Navigation;

namespace HaxelTimer.Core.UnitTests.Navigation;

public class AppNavigationCatalogTests
{
    [Fact]
    public void PrimaryItems_HasExpectedOrderAndNonEmptyFields()
    {
        var expected = new[]
        {
            AppSection.Stopwatch,
            AppSection.Countdown,
            AppSection.Pomodoro,
            AppSection.Alarm,
            AppSection.Routine,
            AppSection.Adhd
        };

        Assert.Equal(expected, AppNavigationCatalog.PrimaryItems.Select(i => i.Section));
        Assert.All(AppNavigationCatalog.PrimaryItems, i =>
        {
            Assert.False(string.IsNullOrWhiteSpace(i.Title));
            Assert.False(string.IsNullOrWhiteSpace(i.Glyph));
        });
    }

    [Fact]
    public void FooterItems_ContainsOnlySettings()
    {
        Assert.Single(AppNavigationCatalog.FooterItems);
        var item = AppNavigationCatalog.FooterItems[0];
        Assert.Equal(AppSection.Settings, item.Section);
        Assert.Equal("Ajustes", item.Title);
        Assert.False(string.IsNullOrWhiteSpace(item.Glyph));
    }

    [Fact]
    public void Find_Countdown_ReturnsContagem()
    {
        var item = AppNavigationCatalog.Find(AppSection.Countdown);
        Assert.NotNull(item);
        Assert.Equal("Contagem", item!.Title);
    }

    [Fact]
    public void AllItems_CoversEveryAppSection()
    {
        var covered = AppNavigationCatalog.AllItems.Select(i => i.Section).ToHashSet();
        foreach (AppSection section in Enum.GetValues<AppSection>())
            Assert.Contains(section, covered);
    }
}
