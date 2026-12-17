using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Greed.Localization;

/// <summary>
/// Reads Greed's WPF language dictionaries (Languages/*/Dictionary-*.xaml) as plain XML, so the
/// Avalonia port uses the very same translation files the WPF app and the SVM release ship.
/// Only the two entry kinds those files contain are supported: System:String and BitmapImage.
/// </summary>
public sealed partial class LanguageDictionary
{
    static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";
    const string PackPrefix = "pack://application:,,,/";

    public Dictionary<string, string> Strings { get; } = [];

    /// <summary>Key → avares:// URI of the image inside the app.</summary>
    public Dictionary<string, string> Images { get; } = [];

    public static LanguageDictionary Parse(Stream xaml)
    {
        var doc = XDocument.Load(xaml, LoadOptions.PreserveWhitespace);
        var result = new LanguageDictionary();
        foreach (XElement e in doc.Root!.Elements())
        {
            string key = (string)e.Attribute(X + "Key");
            if (key == null)
                continue;
            switch (e.Name.LocalName)
            {
                case "String":
                    bool preserve = (string)e.Attribute(XNamespace.Xml + "space") == "preserve";
                    result.Strings[key] = preserve ? e.Value : Whitespace().Replace(e.Value, " ").Trim();
                    break;
                case "BitmapImage":
                    string uri = (string)e.Attribute("UriSource") ?? "";
                    result.Images[key] = uri.StartsWith(PackPrefix, StringComparison.OrdinalIgnoreCase)
                        ? "avares://Greed/" + uri[PackPrefix.Length..]
                        : uri;
                    break;
            }
        }
        return result;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
