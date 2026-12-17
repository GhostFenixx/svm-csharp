using System.Text;
using Greed.Localization;

namespace GreedAvalonia.Tests;

public class LanguageDictionaryTests
{
    const string Header = """
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                            xmlns:System="clr-namespace:System;assembly=mscorlib">
        """;

    static LanguageDictionary Parse(string body) =>
        LanguageDictionary.Parse(new MemoryStream(Encoding.UTF8.GetBytes(Header + body + "</ResourceDictionary>")));

    [Fact]
    public void PreservedStringsKeepNewlinesAndSpaces()
    {
        var d = Parse("<System:String xml:space=\"preserve\" x:Key=\"A\">line one\n  line two </System:String>");
        Assert.Equal("line one\n  line two ", d.Strings["A"]);
    }

    [Fact]
    public void NonPreservedStringsCollapseWhitespaceLikeWpf()
    {
        var d = Parse("<System:String x:Key=\"B\">\n   Some   text\n here  </System:String>");
        Assert.Equal("Some text here", d.Strings["B"]);
    }

    [Fact]
    public void XmlEntitiesAreDecoded()
    {
        var d = Parse("<System:String x:Key=\"C\">a &amp; b &lt;c&gt;</System:String>");
        Assert.Equal("a & b <c>", d.Strings["C"]);
    }

    [Fact]
    public void BitmapPackUrisBecomeAvaloniaResourceUris()
    {
        var d = Parse("<BitmapImage x:Key=\"PMCIcon\" UriSource=\"pack://application:,,,/Resources/Icons/icon_bear.png\" />");
        Assert.Equal("avares://Greed/Resources/Icons/icon_bear.png", d.Images["PMCIcon"]);
    }

    static string Repo([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, ".."));

    [Theory]
    [InlineData("English/Dictionary-en-US.xaml")]
    [InlineData("Russian/Dictionary-ru-RU.xaml")]
    [InlineData("Ukrainian/Dictionary-uk-UA.xaml")]
    [InlineData("Korean/Dictionary-ko-KR.xaml")]
    [InlineData("Chinese/Dictionary-zh-CN.xaml")]
    [InlineData("Spanish/Dictionary-es-ES.xaml")]
    public void RealDictionariesParse(string file)
    {
        using var s = File.OpenRead(Path.Combine(Repo(), "Greed", "Languages", file));
        var d = LanguageDictionary.Parse(s);
        Assert.True(d.Strings.Count > 600, $"only {d.Strings.Count} strings");
        Assert.Contains("ApplyButton", d.Strings.Keys);
        Assert.Contains("HealthImage", d.Images.Keys);
        Assert.Contains("PMCIcon", d.Images.Keys);
    }
}
