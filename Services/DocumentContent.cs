using System.IO;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows;
using System.Windows.Media;

namespace Kursach.Services;

public static class DocumentContent
{
    public static byte[] Serialize(RichTextBox editor)
    {
        using var stream = new MemoryStream();
        var document = editor.Document;
        var background = document.ReadLocalValue(TextElement.BackgroundProperty);
        var foreground = document.ReadLocalValue(TextElement.ForegroundProperty);
        document.ClearValue(TextElement.BackgroundProperty);
        document.ClearValue(TextElement.ForegroundProperty);
        try
        {
            new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.XamlPackage);
        }
        finally
        {
            if (background != DependencyProperty.UnsetValue)
                document.SetValue(TextElement.BackgroundProperty, background);
            if (foreground != DependencyProperty.UnsetValue)
                SetBaseForeground(document);
        }
        return stream.ToArray();
    }

    public static void Load(RichTextBox editor, byte[]? content)
    {
        editor.Document = new FlowDocument
        {
            PagePadding = new Thickness(0)
        };
        if (content is not { Length: > 0 })
        {
            SetBaseForeground(editor.Document);
            return;
        }

        using var stream = new MemoryStream(content, writable: false);
        new TextRange(editor.Document.ContentStart, editor.Document.ContentEnd).Load(stream, DataFormats.XamlPackage);
        editor.Document.ClearValue(TextElement.BackgroundProperty);
        editor.Document.ClearValue(TextElement.ForegroundProperty);
        NormalizeLegacyBaseColors(editor.Document);
        SetBaseForeground(editor.Document);
        editor.Document.PagePadding = new Thickness(0);
    }

    private static void SetBaseForeground(FlowDocument document) =>
        document.SetResourceReference(TextElement.ForegroundProperty, "Theme.Editor.Foreground");

    private static void NormalizeLegacyBaseColors(FlowDocument document)
    {
        var baseForeground = Application.Current.TryFindResource("Theme.Editor.Foreground") as Brush
            ?? throw new InvalidOperationException("Не найден цвет базового текста статьи для текущей темы.");

        for (var pointer = document.ContentStart;
             pointer.CompareTo(document.ContentEnd) < 0;
             pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
        {
            if (pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart &&
                pointer.GetAdjacentElement(LogicalDirection.Forward) is TextElement element &&
                element.ReadLocalValue(TextElement.ForegroundProperty) is SolidColorBrush brush &&
                (brush.Color == Colors.Black || brush.Color == Colors.White))
            {
                element.SetValue(TextElement.ForegroundProperty, baseForeground);
            }
        }
    }

    public static string GetPlainText(byte[]? content)
    {
        if (content is not { Length: > 0 })
            return string.Empty;

        var document = new FlowDocument();
        using var stream = new MemoryStream(content, writable: false);
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.XamlPackage);
        return new TextRange(document.ContentStart, document.ContentEnd).Text;
    }

    public static string GetSummary(string plainText, int maxLength = 180)
    {
        var firstLine = plainText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.Length > 0) ?? string.Empty;
        if (firstLine.Length <= maxLength) return firstLine;
        return $"{firstLine[..(maxLength - 1)].TrimEnd()}…";
    }
}
