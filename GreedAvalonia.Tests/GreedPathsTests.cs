using Greed;

namespace GreedAvalonia.Tests;

public class GreedPathsTests
{
    static string FakeGame()
    {
        string root = Directory.CreateTempSubdirectory("game").FullName;
        string mod = Path.Combine(root, GreedPaths.ModRelative);
        Directory.CreateDirectory(mod);
        File.WriteAllText(Path.Combine(mod, "ServerValueModifier.dll"), "");
        return root;
    }

    [Fact]
    public void PrefersExeFolder_WhenItHoldsTheMod()
    {
        string game = FakeGame();
        Assert.Equal(game, GreedPaths.Resolve(null, game, "/home/user"));
    }

    [Fact]
    public void FallsBackToCurrentDir_WhenExeFolderHasNoMod()
    {
        string game = FakeGame();
        Assert.Equal(game, GreedPaths.Resolve(null, "/tmp/bin", game));
    }

    [Fact]
    public void OverrideWins()
    {
        string game = FakeGame();
        Assert.Equal(game, GreedPaths.Resolve(game, "/x", "/y"));
    }

    [Fact]
    public void NoModAnywhere_UsesExeFolder()
    {
        Assert.Equal("/opt/greed", GreedPaths.Resolve("", "/opt/greed", "/home/user"));
    }
}
