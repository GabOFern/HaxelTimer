namespace HaxelTimer.Core.Assets;

/// <summary>
/// Caminhos do ícone de app (SPEC-V2 §7). Puro / testável; UI monta a partir de <see cref="AppContext.BaseDirectory"/>.
/// </summary>
public static class AppIconPaths
{
    public const string FolderName = "Assets";
    public const string FileName = "app.ico";

    public static string ResolveRelativeToBase(string baseDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);
        return Path.Combine(baseDirectory, FolderName, FileName);
    }
}
