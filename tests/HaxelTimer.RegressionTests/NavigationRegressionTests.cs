using HaxelTimer.Core.Navigation;

namespace HaxelTimer.RegressionTests;

public class NavigationRegressionTests
{
    [Fact]
    public void Navigation_PrimaryOrder_MatchesClockStyleSections()
    {
        // Relógio: itens primary à esquerda; Ajustes no rodapé — não misturado no primary.
        Assert.Equal(6, AppNavigationCatalog.PrimaryItems.Count);
        Assert.DoesNotContain(AppNavigationCatalog.PrimaryItems, i => i.Section == AppSection.Settings);
        Assert.Contains(AppNavigationCatalog.FooterItems, i => i.Section == AppSection.Settings);

        Assert.Equal(
            new[]
            {
                "Cronômetro",
                "Contagem",
                "Pomodoro",
                "Alarme",
                "Rotina",
                "ADHD"
            },
            AppNavigationCatalog.PrimaryItems.Select(i => i.Title));
    }
}
