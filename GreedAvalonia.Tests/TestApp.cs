using Avalonia;
using Avalonia.Headless;
using GreedAvalonia.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace GreedAvalonia.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
    {
        // A fake game folder, so MainWindow finds "the mod" and doesn't stop at the wrong-install popup.
        string game = Directory.CreateTempSubdirectory("greed-ui").FullName;
        string mod = Path.Combine(game, Greed.GreedPaths.ModRelative);
        Directory.CreateDirectory(Path.Combine(mod, "Presets"));
        File.WriteAllText(Path.Combine(mod, "ServerValueModifier.dll"), "");
        Environment.SetEnvironmentVariable("GREED_GAME_DIR", game);
        return AppBuilder.Configure<Greed.App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}
