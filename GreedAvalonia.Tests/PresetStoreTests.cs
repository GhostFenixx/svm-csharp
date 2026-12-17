using Greed;
using Greed.Models;

namespace GreedAvalonia.Tests;

public class PresetStoreTests : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("svm").FullName;
    PresetStore Store => new(Path.Combine(_root, "Presets"), Path.Combine(_root, "Loader"));

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public async Task SaveThenLoad_RoundTrips()
    {
        var config = new MainClass.MainConfig { PresetNotes = "привет & <notes>" };
        config.PMC.PMCRatio = 77;
        config.Items.EnableItems = true;
        await Store.SaveAsync("Mine", config);

        var loaded = await Store.LoadAsync("Mine");
        Assert.Equal("привет & <notes>", loaded.PresetNotes);
        Assert.Equal(77, loaded.PMC.PMCRatio);
        Assert.True(loaded.Items.EnableItems);
    }

    [Fact]
    public async Task SavedJson_IsWhatWpfGreedWrites()
    {
        var config = new MainClass.MainConfig { PresetNotes = "ü <b>" };
        await Store.SaveAsync("Mine", config);
        string json = await File.ReadAllTextAsync(Path.Combine(_root, "Presets", "Mine.json"));
        // WPF Greed: JsonSerializer with UnsafeRelaxedJsonEscaping + WriteIndented, UTF-8
        var wpf = System.Text.Json.JsonSerializer.Serialize(config, new System.Text.Json.JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true,
        });
        Assert.Equal(wpf, json.TrimStart('﻿'));
        Assert.Contains("\"PresetNotes\": \"ü <b>\"", json);
    }

    [Fact]
    public async Task Apply_WritesLoaderJsonExactlyLikeWpfGreed()
    {
        await Store.ApplyAsync("Mine");
        Assert.Equal("{\n\"CurrentlySelectedPreset\":\"Mine\"\n}", await File.ReadAllTextAsync(Path.Combine(_root, "Loader", "loader.json")));
    }

    [Fact]
    public async Task Apply_ReplacesPreviousLoader()
    {
        await Store.ApplyAsync("One");
        await Store.ApplyAsync("Two");
        Assert.Equal("{\n\"CurrentlySelectedPreset\":\"Two\"\n}", await File.ReadAllTextAsync(Path.Combine(_root, "Loader", "loader.json")));
    }

    [Fact]
    public async Task List_SortedNamesWithoutExtension_JsonOnly()
    {
        var config = new MainClass.MainConfig();
        await Store.SaveAsync("b", config);
        await Store.SaveAsync("a", config);
        File.WriteAllText(Path.Combine(_root, "Presets", "readme.txt"), "");
        Assert.Equal(["a", "b"], Store.List());
    }

    [Fact]
    public async Task Load_PartialPreset_KeepsDefaultsForMissingSections()
    {
        Directory.CreateDirectory(Path.Combine(_root, "Presets"));
        await File.WriteAllTextAsync(Path.Combine(_root, "Presets", "old.json"), "{\"PresetNotes\":\"x\"}");
        var loaded = await Store.LoadAsync("old");
        Assert.Equal("x", loaded.PresetNotes);
        Assert.Equal(new MainClass.MainConfig().PMC.PMCRatio, loaded.PMC.PMCRatio);
    }

    [Fact]
    public void Exists()
    {
        Assert.False(Store.Exists("nope"));
    }
}
