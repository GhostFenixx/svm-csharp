using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Greed.Rtf;

/// <summary>Shows an <see cref="RtfDocument"/> (replaces the read-only WPF RichTextBox).</summary>
public static class RtfView
{
    public static void Show(SelectableTextBlock target, RtfDocument document)
    {
        var inlines = new InlineCollection();
        bool first = true;
        foreach (var paragraph in document.Paragraphs)
        {
            if (!first)
                inlines.Add(new LineBreak());
            first = false;
            foreach (var run in paragraph.Runs)
                inlines.Add(ToInline(run));
        }
        target.Inlines = inlines;
    }

    static Inline ToInline(RtfRun run)
    {
        if (run.Image != null)
        {
            var image = new Image { Source = new Bitmap(new MemoryStream(run.Image)), Stretch = Stretch.Uniform };
            if (run.ImageWidth > 0) image.Width = run.ImageWidth;
            if (run.ImageHeight > 0) image.Height = run.ImageHeight;
            return new InlineUIContainer(image);
        }
        var inline = new Run(run.Text)
        {
            FontSize = run.FontSize * 96 / 72, // points -> device independent pixels
            FontWeight = run.Bold ? FontWeight.Bold : FontWeight.Normal,
            FontStyle = run.Italic ? FontStyle.Italic : FontStyle.Normal,
        };
        if (run.Underline)
            inline.TextDecorations = TextDecorations.Underline;
        if (run.Color is RtfColor c)
            inline.Foreground = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
        return inline;
    }
}
