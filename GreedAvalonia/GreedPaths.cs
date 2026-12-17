namespace Greed;

/// <summary>
/// Where the game is. WPF Greed used the current directory, which on Windows is the exe's folder
/// when double-clicked. On Linux a launcher or file manager may start it from ~, so the exe's own
/// folder is checked first. GREED_GAME_DIR overrides both (handy for `dotnet run`).
/// </summary>
public static class GreedPaths
{
    public static readonly string ModRelative = Path.Combine("SPT_Runtime", "user", "mods", "[SVM] Server Value Modifier");

    public static string GameRoot { get; } = Resolve(
        Environment.GetEnvironmentVariable("GREED_GAME_DIR"),
        AppContext.BaseDirectory,
        Directory.GetCurrentDirectory());

    public static string Runtime => Path.Combine(GameRoot, "SPT_Runtime");
    public static string ModFolder => Path.Combine(GameRoot, ModRelative);
    public static string PresetsFolder => Path.Combine(ModFolder, "Presets");
    public static string LoaderFolder => Path.Combine(ModFolder, "Loader");
    public static string ConfigFile => Path.Combine(GameRoot, "GreedConfig");

    public static string Resolve(string overrideDir, string exeDir, string currentDir)
    {
        if (!string.IsNullOrWhiteSpace(overrideDir))
            return Path.GetFullPath(overrideDir);
        foreach (string candidate in new[] { exeDir, currentDir })
        {
            if (File.Exists(Path.Combine(candidate, ModRelative, "ServerValueModifier.dll")))
                return Path.GetFullPath(candidate);
        }
        return Path.GetFullPath(exeDir);
    }
}
