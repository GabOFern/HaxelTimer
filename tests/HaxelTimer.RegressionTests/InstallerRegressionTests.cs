namespace HaxelTimer.RegressionTests;

public class InstallerRegressionTests
{
    [Fact]
    public void Installer_InnoScript_DefinesStartMenuShortcutForWindowsSearch()
    {
        var repoRoot = FindRepoRoot();
        var issPath = Path.Combine(repoRoot, "installer", "HaxelTimer.iss");
        Assert.True(File.Exists(issPath), $"Script Inno Setup não encontrado em: {issPath}");

        var content = File.ReadAllText(issPath);

        Assert.Contains("AppId=", content);
        Assert.Contains("#define MyAppName \"HaxelTimer\"", content);
        Assert.Contains("#define MyAppExeName \"HaxelTimer.App.exe\"", content);
        Assert.Contains("{autoprograms}\\{#MyAppName}", content);
        Assert.Contains("{app}\\{#MyAppExeName}", content);
        Assert.Contains("app.ico", content);
        Assert.Contains("PrivilegesRequired=lowest", content);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "installer")) &&
                Directory.Exists(Path.Combine(dir.FullName, "src")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Raiz do repositório não encontrada a partir de AppContext.BaseDirectory.");
    }
}
