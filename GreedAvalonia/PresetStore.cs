using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Greed.Models;

namespace Greed;

/// <summary>
/// Preset files and loader.json, written exactly like WPF Greed does so SVM (and WPF Greed) read them unchanged.
/// </summary>
public sealed class PresetStore(string presetsFolder, string loaderFolder)
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
    };

    public static PresetStore Default => new(GreedPaths.PresetsFolder, GreedPaths.LoaderFolder);

    public string PresetPath(string name) => Path.Combine(presetsFolder, name + ".json");

    public bool Exists(string name) => File.Exists(PresetPath(name));

    public List<string> List() =>
        !Directory.Exists(presetsFolder)
            ? []
            : new DirectoryInfo(presetsFolder)
                .GetFiles("*.json", SearchOption.AllDirectories)
                .OrderBy(f => f.Name, StringComparer.Ordinal)
                .Select(f => Path.GetFileNameWithoutExtension(f.Name))
                .ToList();

    public async Task SaveAsync(string name, MainClass.MainConfig config)
    {
        Directory.CreateDirectory(presetsFolder);
        await File.WriteAllTextAsync(PresetPath(name), JsonSerializer.Serialize(config, JsonOptions), Encoding.UTF8);
    }

    public async Task<MainClass.MainConfig> LoadAsync(string name)
    {
        await using var stream = File.OpenRead(PresetPath(name));
        return await JsonSerializer.DeserializeAsync<MainClass.MainConfig>(stream)
            ?? throw new JsonException("Empty preset.");
    }

    /// <summary>Selects the preset SVM loads on the next server start.</summary>
    public async Task ApplyAsync(string name)
    {
        Directory.CreateDirectory(loaderFolder);
        // Same text as WPF Greed (it built the JSON by hand; SVM only reads CurrentlySelectedPreset).
        await File.WriteAllTextAsync(Path.Combine(loaderFolder, "loader.json"), "{\n\"CurrentlySelectedPreset\":\"" + name + "\"\n}");
    }
}
