namespace HaxelTimer.Core.Navigation;

/// <summary>Catálogo estático da barra lateral (estilo Relógio do Windows).</summary>
public static class AppNavigationCatalog
{
    public static IReadOnlyList<AppNavItem> PrimaryItems { get; } =
    [
        // Glyphs Segoe Fluent Icons / MDL2 (PUA) — códigos estáveis do cheatsheet MDL2
        new(AppSection.Stopwatch, "Cronômetro", "\uE916"), // Timer
        new(AppSection.Countdown, "Contagem", "\uE917"), // World / clock-adjacent
        new(AppSection.Pomodoro, "Pomodoro", "\uE734"), // FavoriteStar
        new(AppSection.Alarm, "Alarme", "\uE7EE"), // Ringer
        new(AppSection.Routine, "Rotina", "\uE8FD"), // BulletedList2
        new(AppSection.Adhd, "ADHD", "\uE7B3") // View
    ];

    public static IReadOnlyList<AppNavItem> FooterItems { get; } =
    [
        new(AppSection.Settings, "Ajustes", "\uE713")
    ];

    public static IReadOnlyList<AppNavItem> AllItems { get; } =
        PrimaryItems.Concat(FooterItems).ToArray();

    public static AppNavItem? Find(AppSection section) =>
        AllItems.FirstOrDefault(i => i.Section == section);
}
