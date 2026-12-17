using System.Globalization;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Greed.Rtf;

namespace Greed.Localization;

/// <summary>
/// Language switching, same rules as MainWindow.LangSwitch in WPF Greed: English is built in, the
/// other languages come from the mod's Languages folder. English stays underneath as the fallback
/// for keys a translation lacks; the selected language is layered on top of it.
/// </summary>
public static class Localizer
{
    public sealed record Texts(RtfDocument Hello, RtfDocument Faq);

    sealed record Language(string Folder, string Dictionary, string Hello, string Faq);

    static readonly Language English = new("English", "Dictionary-en-US.xaml", "HelloEN.rtf", "faqEN.rtf");

    static Language For(string culture) => culture switch
    {
        "ru-RU" or "ru-UA" => new("Russian", "Dictionary-ru-RU.xaml", "HelloRU.rtf", "faqRU.rtf"),
        "ko-KR" => new("Korean", "Dictionary-ko-KR.xaml", "HelloKR.rtf", "faqKR.rtf"),
        "uk-UA" => new("Ukrainian", "Dictionary-uk-UA.xaml", "HelloUA.rtf", "faqUA.rtf"),
        "zh-CHS" or "zh-CN" => new("Chinese", "Dictionary-zh-CN.xaml", "HelloCN.rtf", "faqCN.rtf"),
        "es-ES" => new("Spanish", "Dictionary-es-ES.xaml", "HelloES.rtf", "faqES.rtf"),
        _ => English,
    };

    static ResourceDictionary _english;
    static ResourceDictionary _current;

    /// <summary>Applies the language for a culture name ("ru-RU"...) and returns its help texts.</summary>
    public static Texts Apply(string culture)
    {
        var resources = Application.Current!.Resources;
        if (_english == null || !resources.MergedDictionaries.Contains(_english))
        {
            // (re)built per Application: a ResourceDictionary can only have one owner
            _english = Build(LanguageDictionary.Parse(OpenEmbedded(English.Dictionary)));
            resources.MergedDictionaries.Add(_english);
        }
        if (_current != null)
            resources.MergedDictionaries.Remove(_current);
        _current = null;

        var cultureInfo = TryCulture(culture);
        var language = For(culture);
        Texts texts;
        if (language == English || !TryLoadFromMod(language, out _current, out texts))
            texts = new Texts(ReadRtf(OpenEmbedded(English.Hello)), ReadRtf(OpenEmbedded(English.Faq)));
        if (_current != null)
            resources.MergedDictionaries.Add(_current);

        // WPF Greed forces '.' as the decimal separator whatever the language.
        var numbers = (CultureInfo)cultureInfo.Clone();
        numbers.NumberFormat.NumberDecimalSeparator = ".";
        CultureInfo.CurrentCulture = numbers;
        CultureInfo.CurrentUICulture = cultureInfo;
        return texts;
    }

    static CultureInfo TryCulture(string name)
    {
        try { return new CultureInfo(name); }
        catch (CultureNotFoundException) { return CultureInfo.InvariantCulture; }
    }

    static bool TryLoadFromMod(Language language, out ResourceDictionary dictionary, out Texts texts)
    {
        string folder = Path.Combine(GreedPaths.ModFolder, "Languages", language.Folder);
        try
        {
            using (var dict = File.OpenRead(Path.Combine(folder, language.Dictionary)))
                dictionary = Build(LanguageDictionary.Parse(dict));
            texts = new Texts(
                ReadRtf(File.OpenRead(Path.Combine(folder, language.Hello))),
                ReadRtf(File.OpenRead(Path.Combine(folder, language.Faq))));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            // Missing or broken translation: stay in English rather than crash like WPF Greed did.
            Console.Error.WriteLine($"Greed: couldn't load {language.Folder} from {folder}: {ex.Message}");
            dictionary = null;
            texts = null;
            return false;
        }
    }

    static ResourceDictionary Build(LanguageDictionary source)
    {
        var dictionary = new ResourceDictionary();
        foreach (var (key, value) in source.Strings)
            dictionary[key] = value;
        foreach (var (key, uri) in source.Images)
        {
            try
            {
                dictionary[key] = new Bitmap(AssetLoader.Open(new Uri(uri)));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Greed: image {key} ({uri}) not found: {ex.Message}");
            }
        }
        return dictionary;
    }

    static Stream OpenEmbedded(string file) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream("Greed.Languages.English." + file)
        ?? throw new FileNotFoundException("Embedded resource missing: " + file);

    static RtfDocument ReadRtf(Stream stream)
    {
        using (stream)
        using (var reader = new StreamReader(stream, Encoding.Latin1))
            return RtfDocument.Parse(reader.ReadToEnd());
    }
}
