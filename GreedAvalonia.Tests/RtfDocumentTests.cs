using Greed.Rtf;

namespace GreedAvalonia.Tests;

public class RtfDocumentTests
{
    static string Text(RtfDocument d) => string.Join("\n", d.Paragraphs.Select(p => string.Concat(p.Runs.Select(r => r.Text))));

    [Fact]
    public void PlainTextAndParagraphs()
    {
        var d = RtfDocument.Parse(@"{\rtf1\ansi Hello\par World}");
        Assert.Equal("Hello\nWorld", Text(d));
    }

    [Fact]
    public void BoldItalicUnderlineAndReset()
    {
        var d = RtfDocument.Parse(@"{\rtf1 a{\b b}\i c\i0 d\ul e\ulnone\b f\plain g}");
        var runs = d.Paragraphs[0].Runs;
        Assert.Equal(["a", "b", "c", "d", "e", "f", "g"], runs.Select(r => r.Text));
        Assert.True(runs[1].Bold);
        Assert.False(runs[2].Bold);   // group closed
        Assert.True(runs[2].Italic);
        Assert.True(runs[4].Underline);
        Assert.True(runs[5].Bold);
        Assert.False(runs[6].Bold);   // \plain
    }

    [Fact]
    public void FontSizeAndColor()
    {
        var d = RtfDocument.Parse(@"{\rtf1{\colortbl;\red255\green0\blue0;\red0\green128\blue255;}\fs32\cf1 big red\cf2\fs20  blue\cf0  auto}");
        var runs = d.Paragraphs[0].Runs;
        Assert.Equal(16, runs[0].FontSize);
        Assert.Equal((byte)255, runs[0].Color!.Value.R);
        Assert.Equal((byte)128, runs[1].Color!.Value.G);
        Assert.Equal(10, runs[1].FontSize);
        Assert.Null(runs[2].Color);
    }

    [Fact]
    public void SkipsDestinationsAndFontTable()
    {
        var d = RtfDocument.Parse(@"{\rtf1{\fonttbl{\f0\froman Times New Roman;}}{\stylesheet{\s0 Normal;}}{\info{\author X}}{\*\generator Word;}{\*\themedata 0102}Body}");
        Assert.Equal("Body", Text(d));
    }

    [Fact]
    public void HexEscapesUseFontCharsetCodePage()
    {
        // fcharset204 = Cyrillic (cp1251): \'cf\'f0\'e8 = "При"
        var d = RtfDocument.Parse(@"{\rtf1\ansi\ansicpg1252{\fonttbl{\f1\fcharset204 Arial;}}\f1 \'cf\'f0\'e8}");
        Assert.Equal("При", Text(d));
    }

    [Fact]
    public void HexEscapesFallBackToAnsiCodePage()
    {
        var d = RtfDocument.Parse(@"{\rtf1\ansi\ansicpg1251 \'cf\'f0\'e8}");
        Assert.Equal("При", Text(d));
    }

    [Fact]
    public void UnicodeEscapesSkipFallbackChars()
    {
        const string U = @"\u"; // kept apart so no tool turns it into a character
        var d = RtfDocument.Parse(@"{\rtf1\uc1 " + U + "1055\\'3f" + U + "-3922?x\\uc2" + U + "1088\\'3f\\'3fy}");
        Assert.Equal("П\uF0AEx" + "рy", Text(d));
    }

    [Fact]
    public void SymbolsAndEscapes()
    {
        var d = RtfDocument.Parse(@"{\rtf1 a\{b\}c\\d\~e\emdash f\line g\tab h\lquote i\rquote\ldblquote j\rdblquote\bullet}");
        Assert.Equal("a{b}c\\d\u00A0e\u2014f\ng\th\u2018i\u2019\u201Cj\u201D\u2022", Text(d));
    }

    [Fact]
    public void HyperlinkKeepsResultTextOnly()
    {
        var d = RtfDocument.Parse(@"{\rtf1 see {\field{\*\fldinst HYPERLINK ""https://x.y""}{\fldrslt site}} now}");
        Assert.Equal("see site now", Text(d));
    }

    [Fact]
    public void PngPicturesBecomeImages_OtherPicturesAreSkipped()
    {
        var d = RtfDocument.Parse(@"{\rtf1 a{\*\shppict{\pict\pngblip\picwgoal1500\pichgoal750 89504e47}}{\nonshppict{\pict\wmetafile8 0102}}b}");
        var images = d.Paragraphs[0].Runs.Where(r => r.Image != null).ToList();
        Assert.Single(images);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4e, 0x47 }, images[0].Image);
        Assert.Equal(100, images[0].ImageWidth);   // 1500 twips = 100 px
        Assert.Equal(50, images[0].ImageHeight);
        Assert.Equal("ab", string.Concat(d.Paragraphs[0].Runs.Select(r => r.Text)));
    }

    static string Repo([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, ".."));

    [Theory]
    [InlineData("English/HelloEN.rtf", false)]
    [InlineData("English/faqEN.rtf", false)]
    [InlineData("Russian/HelloRU.rtf", true)]
    [InlineData("Russian/faqRU.rtf", true)]
    [InlineData("Ukrainian/faqUA.rtf", true)]
    [InlineData("Korean/faqKR.rtf", false)]
    [InlineData("Chinese/faqCN.rtf", false)]
    [InlineData("Spanish/faqES.rtf", false)]
    public void RealFilesParseCleanly(string file, bool cyrillic)
    {
        var d = RtfDocument.Parse(File.ReadAllText(Path.Combine(Repo(), "Greed", "Languages", file), System.Text.Encoding.Latin1));
        string text = Text(d);
        Assert.True(text.Length > 500, $"only {text.Length} chars");
        Assert.DoesNotContain("Times New Roman", text);
        Assert.DoesNotContain(@"\", text.Replace("\\\\", ""));
        Assert.DoesNotContain("\uFFFD", text);
        if (cyrillic)
            Assert.Contains(text, c => c is >= (char)0x0410 and <= (char)0x044F);
    }
}
