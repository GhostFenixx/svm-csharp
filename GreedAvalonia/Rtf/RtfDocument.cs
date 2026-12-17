using System.Globalization;
using System.Text;

namespace Greed.Rtf;

public readonly record struct RtfColor(byte R, byte G, byte B);

public sealed class RtfRun
{
    public string Text { get; init; } = "";
    public bool Bold { get; init; }
    public bool Italic { get; init; }
    public bool Underline { get; init; }
    /// <summary>Points.</summary>
    public double FontSize { get; init; } = 12;
    /// <summary>Null = automatic (theme) color.</summary>
    public RtfColor? Color { get; init; }
    /// <summary>PNG bytes when this run is a picture; Text is empty then.</summary>
    public byte[] Image { get; init; }
    public double ImageWidth { get; init; }
    public double ImageHeight { get; init; }
}

public sealed class RtfParagraph
{
    public List<RtfRun> Runs { get; } = [];
}

/// <summary>
/// A small RTF reader for Greed's help files (Hello*.rtf, faq*.rtf, saved by Word). WPF loaded
/// them into a RichTextBox; Avalonia has no RTF support, so this extracts what those files use:
/// paragraphs, bold/italic/underline, font size, colors, Unicode and code-page text, PNG pictures.
/// Everything else (styles, lists metadata, themes, fields' instructions...) is skipped.
/// </summary>
public sealed class RtfDocument
{
    public List<RtfParagraph> Paragraphs { get; } = [new RtfParagraph()];

    static RtfDocument()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    enum Destination { Normal, Skip, FontTable, ColorTable, Picture }

    sealed class State
    {
        public Destination Dest;
        public bool Bold, Italic, Underline;
        public int FontSizeHalfPoints = 24;
        public int ColorIndex;
        public int Font = -1;
        public int Uc = 1;
        public Picture Picture;

        public State Clone() => (State)MemberwiseClone();
    }

    sealed class Picture
    {
        public bool IsPng;
        public int WidthGoal, HeightGoal, PicW, PicH;
        public int ScaleX = 100, ScaleY = 100;
        public readonly StringBuilder Hex = new();
    }

    // Destinations whose content is never shown.
    static readonly HashSet<string> SkippedDestinations =
    [
        "stylesheet", "info", "listtable", "listoverridetable", "rsidtbl", "revtbl", "generator",
        "xmlnstbl", "mmathPr", "latentstyles", "themedata", "colorschememapping", "datastore",
        "header", "footer", "headerl", "headerr", "headerf", "footerl", "footerr", "footerf",
        "pgdsctbl", "nonshppict", "object", "fldinst", "filetbl", "defchp", "defpap",
        "wgrffmtfilter", "pnseclvl", "sp", "footnote", "annotation", "bkmkstart", "bkmkend",
    ];

    // Font charset → Windows code page.
    static readonly Dictionary<int, int> CharsetCodePages = new()
    {
        [0] = 1252, [2] = 1252, [77] = 10000, [128] = 932, [129] = 949, [130] = 1361, [134] = 936,
        [136] = 950, [161] = 1253, [162] = 1254, [163] = 1258, [177] = 1255, [178] = 1256,
        [186] = 1257, [204] = 1251, [222] = 874, [238] = 1250,
    };

    readonly Dictionary<int, int> _fontCodePages = [];
    readonly List<RtfColor?> _colors = [];
    int _ansiCodePage = 1252;

    // text being collected for the current run
    readonly StringBuilder _text = new();
    State _textFormat;
    readonly List<byte> _bytes = [];
    int _bytesCodePage;

    /// <param name="rtf">The file decoded byte-for-byte (Latin-1); RTF itself is 7-bit.</param>
    public static RtfDocument Parse(string rtf)
    {
        var doc = new RtfDocument();
        doc.Run(rtf);
        return doc;
    }

    void Run(string s)
    {
        var stack = new Stack<State>();
        var state = new State();
        int skipChars = 0; // fallback characters to drop after \uN
        int i = 0;
        bool starNext = false;

        while (i < s.Length)
        {
            char c = s[i];
            switch (c)
            {
                case '{':
                    FlushBytes(state);
                    stack.Push(state);
                    state = state.Clone();
                    skipChars = 0;
                    i++;
                    continue;
                case '}':
                    FlushBytes(state);
                    if (state.Dest == Destination.Picture && (stack.Count == 0 || stack.Peek().Dest != Destination.Picture))
                        EmitPicture(state);
                    if (stack.Count == 0)
                        return;
                    state = stack.Pop();
                    skipChars = 0;
                    i++;
                    continue;
                case '\r':
                case '\n':
                    i++;
                    continue;
                case '\\':
                    break;
                default:
                    if (skipChars > 0)
                    {
                        skipChars--;
                    }
                    else
                    {
                        FlushBytes(state);
                        Text(state, c);
                    }
                    i++;
                    continue;
            }

            // control word or symbol
            i++;
            if (i >= s.Length)
                break;
            char n = s[i];
            if (!char.IsAsciiLetter(n))
            {
                i++;
                switch (n)
                {
                    case '\'':
                        if (i + 2 <= s.Length && byte.TryParse(s.AsSpan(i, 2), NumberStyles.HexNumber, null, out byte b))
                        {
                            if (skipChars > 0)
                                skipChars--;
                            else
                                Byte(state, b);
                        }
                        i += 2;
                        break;
                    case '*':
                        starNext = true;
                        break;
                    case '~': Symbol(state, ref skipChars, (char)0x00A0); break;
                    case '_': Symbol(state, ref skipChars, (char)0x2011); break;
                    case '-': break; // optional hyphen
                    case '\r':
                    case '\n':
                        NewParagraph(state);
                        break;
                    default: // \\ \{ \} and anything else literal
                        Symbol(state, ref skipChars, n);
                        break;
                }
                continue;
            }

            int start = i;
            while (i < s.Length && char.IsAsciiLetter(s[i]))
                i++;
            string word = s[start..i];
            int? param = null;
            int numStart = i;
            if (i < s.Length && (s[i] == '-' || char.IsAsciiDigit(s[i])))
            {
                i++;
                while (i < s.Length && char.IsAsciiDigit(s[i]))
                    i++;
                if (int.TryParse(s.AsSpan(numStart, i - numStart), out int p))
                    param = p;
            }
            if (i < s.Length && s[i] == ' ')
                i++;

            if (word == "bin" && param is > 0)
            {
                i += param.Value;
                continue;
            }

            bool star = starNext;
            starNext = false;
            if (state.Dest == Destination.Skip)
                continue;

            if (star && word != "shppict")
            {
                FlushBytes(state);
                state.Dest = Destination.Skip;
                continue;
            }
            if (SkippedDestinations.Contains(word))
            {
                FlushBytes(state);
                state.Dest = Destination.Skip;
                continue;
            }

            Control(state, word, param, ref skipChars);
        }
        FlushBytes(state);
        FlushText();
    }

    void Control(State state, string word, int? param, ref int skipChars)
    {
        int value = param ?? 1;
        switch (state.Dest)
        {
            case Destination.FontTable:
                if (word == "f") state.Font = value;
                else if (word == "fcharset" && state.Font >= 0 && CharsetCodePages.TryGetValue(value, out int cp)) _fontCodePages[state.Font] = cp;
                return;
            case Destination.ColorTable:
                var color = _colors.Count > 0 ? _colors[^1] : null;
                if (word is "red" or "green" or "blue" && _colors.Count > 0)
                {
                    var current = color ?? new RtfColor(0, 0, 0);
                    _colors[^1] = word switch
                    {
                        "red" => current with { R = (byte)value },
                        "green" => current with { G = (byte)value },
                        _ => current with { B = (byte)value },
                    };
                }
                return;
            case Destination.Picture:
                var pic = state.Picture;
                switch (word)
                {
                    case "pngblip": pic.IsPng = true; break;
                    case "picwgoal": pic.WidthGoal = value; break;
                    case "pichgoal": pic.HeightGoal = value; break;
                    case "picw": pic.PicW = value; break;
                    case "pich": pic.PicH = value; break;
                    case "picscalex": pic.ScaleX = value; break;
                    case "picscaley": pic.ScaleY = value; break;
                }
                return;
        }

        switch (word)
        {
            case "ansicpg": _ansiCodePage = value; break;
            case "fonttbl": state.Dest = Destination.FontTable; break;
            case "colortbl":
                state.Dest = Destination.ColorTable;
                _colors.Clear();
                _colors.Add(null); // entry before the first ';' is "auto"
                break;
            case "pict":
                FlushBytes(state);
                state.Dest = Destination.Picture;
                state.Picture = new Picture();
                break;
            case "par":
            case "sect":
            case "page":
            case "row":
                NewParagraph(state);
                break;
            case "line": Symbol(state, ref skipChars, '\n'); break;
            case "tab":
            case "cell":
                Symbol(state, ref skipChars, '\t');
                break;
            case "emdash": Symbol(state, ref skipChars, (char)0x2014); break;
            case "endash": Symbol(state, ref skipChars, (char)0x2013); break;
            case "bullet": Symbol(state, ref skipChars, (char)0x2022); break;
            case "lquote": Symbol(state, ref skipChars, (char)0x2018); break;
            case "rquote": Symbol(state, ref skipChars, (char)0x2019); break;
            case "ldblquote": Symbol(state, ref skipChars, (char)0x201C); break;
            case "rdblquote": Symbol(state, ref skipChars, (char)0x201D); break;
            case "u":
                FlushBytes(state);
                int code = param ?? 0;
                if (code < 0) code += 65536;
                Text(state, (char)code);
                skipChars = state.Uc;
                break;
            case "uc": state.Uc = Math.Max(0, value); break;
            case "plain":
                FlushBytes(state);
                state.Bold = state.Italic = state.Underline = false;
                state.FontSizeHalfPoints = 24;
                state.ColorIndex = 0;
                break;
            case "b": FlushBytes(state); state.Bold = value != 0; break;
            case "i": FlushBytes(state); state.Italic = value != 0; break;
            case "ul": FlushBytes(state); state.Underline = value != 0; break;
            case "ulnone": FlushBytes(state); state.Underline = false; break;
            case "fs": FlushBytes(state); state.FontSizeHalfPoints = value; break;
            case "cf": FlushBytes(state); state.ColorIndex = value; break;
            case "f": FlushBytes(state); state.Font = value; break;
        }
    }

    void Symbol(State state, ref int skipChars, char ch)
    {
        if (state.Dest is Destination.Skip or Destination.FontTable or Destination.Picture)
            return;
        if (skipChars > 0)
        {
            skipChars--;
            return;
        }
        FlushBytes(state);
        Text(state, ch);
    }

    void Text(State state, char ch)
    {
        switch (state.Dest)
        {
            case Destination.Normal:
                if (_textFormat != null && !SameFormat(_textFormat, state))
                    FlushText();
                _textFormat ??= state.Clone();
                _text.Append(ch);
                break;
            case Destination.ColorTable:
                if (ch == ';')
                    _colors.Add(null);
                break;
            case Destination.Picture:
                if (char.IsAsciiHexDigit(ch))
                    state.Picture.Hex.Append(ch);
                break;
        }
    }

    void Byte(State state, byte b)
    {
        if (state.Dest != Destination.Normal)
            return;
        int cp = state.Font >= 0 && _fontCodePages.TryGetValue(state.Font, out int fcp) ? fcp : _ansiCodePage;
        if (_bytes.Count > 0 && cp != _bytesCodePage)
            FlushBytes(state);
        _bytesCodePage = cp;
        _bytes.Add(b);
    }

    void FlushBytes(State state)
    {
        if (_bytes.Count == 0)
            return;
        string decoded;
        try
        {
            decoded = Encoding.GetEncoding(_bytesCodePage).GetString(_bytes.ToArray());
        }
        catch (Exception)
        {
            decoded = Encoding.Latin1.GetString(_bytes.ToArray());
        }
        _bytes.Clear();
        foreach (char ch in decoded)
            Text(state, ch);
    }

    static bool SameFormat(State a, State b) =>
        a.Bold == b.Bold && a.Italic == b.Italic && a.Underline == b.Underline &&
        a.FontSizeHalfPoints == b.FontSizeHalfPoints && a.ColorIndex == b.ColorIndex;

    void FlushText()
    {
        if (_text.Length == 0 || _textFormat == null)
        {
            _text.Clear();
            _textFormat = null;
            return;
        }
        var f = _textFormat;
        Paragraphs[^1].Runs.Add(new RtfRun
        {
            Text = _text.ToString(),
            Bold = f.Bold,
            Italic = f.Italic,
            Underline = f.Underline,
            FontSize = f.FontSizeHalfPoints / 2.0,
            Color = f.ColorIndex > 0 && f.ColorIndex < _colors.Count ? _colors[f.ColorIndex] : null,
        });
        _text.Clear();
        _textFormat = null;
    }

    void NewParagraph(State state)
    {
        if (state.Dest != Destination.Normal)
            return;
        FlushBytes(state);
        FlushText();
        Paragraphs.Add(new RtfParagraph());
    }

    void EmitPicture(State state)
    {
        var pic = state.Picture;
        if (pic is not { IsPng: true } || pic.Hex.Length < 2)
            return;
        byte[] bytes;
        try
        {
            bytes = Convert.FromHexString(pic.Hex.Length % 2 == 0 ? pic.Hex.ToString() : pic.Hex.ToString(0, pic.Hex.Length - 1));
        }
        catch (FormatException)
        {
            return;
        }
        FlushText();
        // goal sizes are twips (1/1440 inch); at 96 dpi a pixel is 15 twips.
        double w = pic.WidthGoal > 0 ? pic.WidthGoal / 15.0 : pic.PicW;
        double h = pic.HeightGoal > 0 ? pic.HeightGoal / 15.0 : pic.PicH;
        Paragraphs[^1].Runs.Add(new RtfRun
        {
            Image = bytes,
            ImageWidth = w * pic.ScaleX / 100.0,
            ImageHeight = h * pic.ScaleY / 100.0,
        });
    }
}
