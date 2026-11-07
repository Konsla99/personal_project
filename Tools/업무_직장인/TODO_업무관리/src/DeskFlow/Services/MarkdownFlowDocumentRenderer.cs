using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MarkdownBlock = Markdig.Syntax.Block;
using MarkdownInline = Markdig.Syntax.Inlines.Inline;
using WpfList = System.Windows.Documents.List;

namespace DeskFlow.Services;

public static class MarkdownFlowDocumentRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseTaskLists()
        .UseEmphasisExtras(EmphasisExtraOptions.Marked)
        .UseSoftlineBreakAsHardlineBreak()
        .DisableHtml()
        .UsePreciseSourceLocation()
        .Build();

    public static FlowDocument Render(string? markdown) => RenderWithSourceMap(markdown).Document;

    public static MarkdownRenderResult RenderWithSourceMap(
        string? markdown,
        Action<MarkdownTaskListMarker>? taskListToggled = null)
    {
        var source = markdown ?? string.Empty;
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            PagePadding = new Thickness(0),
            ColumnWidth = double.MaxValue
        };

        var renderedBlocks = new List<MarkdownRenderedBlock>();
        var parsed = Markdown.Parse(source, Pipeline);
        foreach (var block in parsed)
            AppendBlock(document.Blocks, block, source, renderedBlocks, taskListToggled);

        if (document.Blocks.Count == 0 && source.Length > 0)
        {
            var fallback = CreatePlainSourceParagraph(source);
            document.Blocks.Add(fallback);
            renderedBlocks.Add(new MarkdownRenderedBlock(fallback, new MarkdownSourceRange(0, source.Length)));
        }
        else if (document.Blocks.Count == 0)
        {
            document.Blocks.Add(new Paragraph());
        }

        return new MarkdownRenderResult(document, renderedBlocks);
    }

    private static void AppendBlock(
        BlockCollection target,
        MarkdownBlock source,
        string markdown,
        ICollection<MarkdownRenderedBlock> renderedBlocks,
        Action<MarkdownTaskListMarker>? taskListToggled)
    {
        switch (source)
        {
            case HeadingBlock heading:
                var headingParagraph = new Paragraph
                {
                    FontSize = heading.Level switch
                    {
                        1 => 20,
                        2 => 18,
                        3 => 16,
                        4 => 14,
                        _ => 13
                    },
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, heading.Level == 1 ? 8 : 6, 0, 5)
                };
                AppendInlines(headingParagraph.Inlines, heading.Inline, markdown, taskListToggled);
                target.Add(headingParagraph);
                AddRenderedBlock(renderedBlocks, headingParagraph, heading.Span, markdown.Length);
                break;

            case ParagraphBlock paragraphBlock:
                var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, 7) };
                AppendInlines(paragraph.Inlines, paragraphBlock.Inline, markdown, taskListToggled);
                target.Add(paragraph);
                AddRenderedBlock(renderedBlocks, paragraph, paragraphBlock.Span, markdown.Length);
                break;

            case ListBlock listBlock:
                AppendList(target, listBlock, markdown, renderedBlocks, taskListToggled);
                break;

            case QuoteBlock quoteBlock:
                var quote = new Section
                {
                    Margin = new Thickness(4, 1, 0, 7),
                    Padding = new Thickness(8, 0, 0, 0),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(205, 213, 224)),
                    BorderThickness = new Thickness(2, 0, 0, 0),
                    Foreground = new SolidColorBrush(Color.FromRgb(82, 98, 122))
                };
                AppendBlocks(quote.Blocks, quoteBlock, markdown, renderedBlocks, taskListToggled);
                target.Add(quote);
                AddRenderedBlock(renderedBlocks, quote, quoteBlock.Span, markdown.Length);
                break;

            case CodeBlock codeBlock:
                var codeParagraph = AppendCodeBlock(codeBlock);
                target.Add(codeParagraph);
                AddRenderedBlock(renderedBlocks, codeParagraph, codeBlock.Span, markdown.Length);
                break;

            case ThematicBreakBlock:
                var thematicBreakParagraph = new Paragraph(new Run(" "))
                {
                    Margin = new Thickness(0, 4, 0, 8),
                    Padding = new Thickness(0, 0, 0, 3),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(220, 226, 235)),
                    BorderThickness = new Thickness(0, 0, 0, 1)
                };
                target.Add(thematicBreakParagraph);
                AddRenderedBlock(renderedBlocks, thematicBreakParagraph, source.Span, markdown.Length);
                break;

            case ContainerBlock container:
                AppendBlocks(target, container, markdown, renderedBlocks, taskListToggled);
                break;
        }
    }

    private static void AppendBlocks(
        BlockCollection target,
        ContainerBlock source,
        string markdown,
        ICollection<MarkdownRenderedBlock> renderedBlocks,
        Action<MarkdownTaskListMarker>? taskListToggled)
    {
        foreach (var child in source)
            AppendBlock(target, child, markdown, renderedBlocks, taskListToggled);
    }

    private static void AppendList(
        BlockCollection target,
        ListBlock source,
        string markdown,
        ICollection<MarkdownRenderedBlock> renderedBlocks,
        Action<MarkdownTaskListMarker>? taskListToggled)
    {
        var list = new WpfList
        {
            MarkerStyle = source.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
            StartIndex = source.IsOrdered
                && int.TryParse(source.OrderedStart, NumberStyles.Integer, CultureInfo.InvariantCulture, out var start)
                    ? start
                    : 1,
            Margin = new Thickness(0, 0, 0, 7),
            Padding = new Thickness(18, 0, 0, 0)
        };

        foreach (var child in source)
        {
            if (child is not ListItemBlock listItemBlock)
                continue;

            var listItem = new ListItem { Margin = new Thickness(0, 1, 0, 1) };
            AppendBlocks(listItem.Blocks, listItemBlock, markdown, renderedBlocks, taskListToggled);
            list.ListItems.Add(listItem);
            AddRenderedBlock(renderedBlocks, listItem, listItemBlock.Span, markdown.Length);
        }

        target.Add(list);
        AddRenderedBlock(renderedBlocks, list, source.Span, markdown.Length);
    }

    private static Paragraph AppendCodeBlock(CodeBlock source)
    {
        var text = source.Lines.ToString();
        var paragraph = new Paragraph
        {
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11,
            Background = new SolidColorBrush(Color.FromRgb(245, 247, 250)),
            Padding = new Thickness(8, 5, 8, 5),
            Margin = new Thickness(0, 2, 0, 8)
        };

        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            paragraph.Inlines.Add(new Run(lines[index]));
            if (index < lines.Length - 1)
                paragraph.Inlines.Add(new LineBreak());
        }

        return paragraph;
    }

    private static Paragraph CreatePlainSourceParagraph(string source)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, 7) };
        var lines = source.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            paragraph.Inlines.Add(new Run(lines[index]));
            if (index < lines.Length - 1)
                paragraph.Inlines.Add(new LineBreak());
        }

        return paragraph;
    }

    private static void AppendInlines(
        InlineCollection target,
        ContainerInline? source,
        string markdown,
        Action<MarkdownTaskListMarker>? taskListToggled)
    {
        for (var inline = source?.FirstChild; inline is not null; inline = inline.NextSibling)
            AppendInline(target, inline, markdown, taskListToggled);
    }

    private static void AppendInline(
        InlineCollection target,
        MarkdownInline source,
        string markdown,
        Action<MarkdownTaskListMarker>? taskListToggled)
    {
        switch (source)
        {
            case TaskList taskList:
                target.Add(new InlineUIContainer(CreateTaskListCheckBox(taskList, markdown, taskListToggled))
                {
                    BaselineAlignment = BaselineAlignment.Center
                });
                break;

            case LiteralInline literal:
                target.Add(new Run(literal.Content.ToString()));
                break;

            case CodeInline code:
                target.Add(new Run(code.Content)
                {
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 11,
                    Background = new SolidColorBrush(Color.FromRgb(245, 247, 250))
                });
                break;

            case EmphasisInline emphasis:
                var isMarkedText = emphasis.DelimiterChar == '=';
                var span = new Span
                {
                    FontWeight = !isMarkedText && emphasis.DelimiterCount >= 2
                        ? FontWeights.Bold
                        : FontWeights.Normal,
                    FontStyle = !isMarkedText
                        && (emphasis.DelimiterCount == 1 || emphasis.DelimiterCount >= 3)
                        ? FontStyles.Italic
                        : FontStyles.Normal,
                    Background = isMarkedText
                        ? new SolidColorBrush(Color.FromRgb(255, 239, 143))
                        : null
                };
                AppendInlines(span.Inlines, emphasis, markdown, taskListToggled);
                target.Add(span);
                break;

            case LinkInline link:
                AppendLink(target, link, markdown, taskListToggled);
                break;

            case AutolinkInline autolink:
                AppendAutolink(target, autolink);
                break;

            case LineBreakInline:
                target.Add(new LineBreak());
                break;

            case ContainerInline container:
                AppendInlines(target, container, markdown, taskListToggled);
                break;
        }
    }

    private static CheckBox CreateTaskListCheckBox(
        TaskList source,
        string markdown,
        Action<MarkdownTaskListMarker>? taskListToggled)
    {
        var markerRange = new MarkdownSourceRange(0, 0);
        var isInteractive = taskListToggled is not null
            && TryGetTaskListMarker(source.Span, markdown, out markerRange);
        var checkBox = new CheckBox
        {
            IsChecked = source.Checked,
            IsEnabled = isInteractive,
            IsHitTestVisible = isInteractive,
            Focusable = isInteractive,
            Width = 15,
            Height = 15,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 5, 0),
            UseLayoutRounding = true,
            SnapsToDevicePixels = true
        };

        if (isInteractive)
        {
            checkBox.Click += (_, _) => taskListToggled!(new MarkdownTaskListMarker(
                markerRange.Start,
                markerRange.Length,
                checkBox.IsChecked == true));
        }

        return checkBox;
    }

    private static bool TryGetTaskListMarker(
        SourceSpan span,
        string markdown,
        out MarkdownSourceRange range)
    {
        if (TryGetSourceRange(span, markdown.Length, out range)
            && range.Length == 3
            && markdown.AsSpan(range.Start, range.Length) is var marker
            && marker[0] == '['
            && marker[2] == ']'
            && marker[1] is ' ' or 'x' or 'X')
            return true;

        range = new MarkdownSourceRange(0, 0);
        return false;
    }

    private static void AddRenderedBlock(
        ICollection<MarkdownRenderedBlock> renderedBlocks,
        TextElement element,
        SourceSpan span,
        int markdownLength)
    {
        if (TryGetSourceRange(span, markdownLength, out var range))
            renderedBlocks.Add(new MarkdownRenderedBlock(element, range));
    }

    private static bool TryGetSourceRange(SourceSpan span, int markdownLength, out MarkdownSourceRange range)
    {
        if (!span.IsEmpty && span.Start >= 0 && span.Length > 0
            && span.Start <= markdownLength - span.Length)
        {
            range = new MarkdownSourceRange(span.Start, span.Length);
            return true;
        }

        range = new MarkdownSourceRange(0, 0);
        return false;
    }

    private static void AppendLink(
        InlineCollection target,
        LinkInline source,
        string markdown,
        Action<MarkdownTaskListMarker>? taskListToggled)
    {
        if (source.IsImage)
        {
            AppendInlines(target, source, markdown, taskListToggled);
            if (source.FirstChild is null && !string.IsNullOrWhiteSpace(source.Label))
                target.Add(new Run(source.Label));
            return;
        }

        Span link = TryGetSafeWebUri(source.Url, out var uri)
            ? CreateHyperlink(uri, source.Title)
            : CreateNonNavigableLink(source.Url, source.Title);
        AppendInlines(link.Inlines, source, markdown, taskListToggled);
        if (link.Inlines.Count == 0)
            link.Inlines.Add(new Run(source.Label));
        target.Add(link);
    }

    private static void AppendAutolink(InlineCollection target, AutolinkInline source)
    {
        Span link = TryGetSafeWebUri(source.Url, out var uri)
            ? CreateHyperlink(uri, null)
            : CreateNonNavigableLink(source.Url, null);
        link.Inlines.Add(new Run(source.Url));
        target.Add(link);
    }

    private static Hyperlink CreateHyperlink(Uri uri, string? title)
    {
        var hyperlink = new Hyperlink
        {
            NavigateUri = uri,
            Foreground = new SolidColorBrush(Color.FromRgb(38, 98, 176)),
            TextDecorations = TextDecorations.Underline
        };
        if (!string.IsNullOrWhiteSpace(title))
            hyperlink.ToolTip = title;
        return hyperlink;
    }

    private static Span CreateNonNavigableLink(string? destination, string? title)
    {
        var link = new Span
        {
            Foreground = new SolidColorBrush(Color.FromRgb(38, 98, 176)),
            TextDecorations = TextDecorations.Underline
        };
        ToolTipService.SetToolTip(link, string.IsNullOrWhiteSpace(title) ? destination : title);
        return link;
    }

    private static bool TryGetSafeWebUri(string? value, out Uri uri)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var parsed)
            && parsed.Scheme is "http" or "https")
        {
            uri = parsed;
            return true;
        }

        uri = null!;
        return false;
    }
}
