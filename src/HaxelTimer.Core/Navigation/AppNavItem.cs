namespace HaxelTimer.Core.Navigation;

/// <summary>
/// Item de navegação: glyph Segoe MDL2 Assets (ex. "\uE916") + título localizado.
/// </summary>
public sealed record AppNavItem(AppSection Section, string Title, string Glyph);
