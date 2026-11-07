using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Threading;
using DeskFlow.Services;
using WpfList = System.Windows.Documents.List;

namespace DeskFlow.Controls;

public partial class MarkdownLiveEditor : UserControl
{
    private string _markdown = string.Empty;
    private string _committedMarkdown = string.Empty;
    private string _emptyMessage = string.Empty;
    private MarkdownSourceRange? _activeRange;
    private MarkdownRenderResult? _renderResult;
    private IReadOnlyList<MarkdownRenderedBlock> _renderedBlocks = [];
    private TextBox? _activeEditor;
    private BlockUIContainer? _activeEditorContainer;
    private bool _isEditing;
    private bool _isSaving;
    private long _revision;

    public MarkdownLiveEditor()
    {
        InitializeComponent();
        RenderMarkdown();
    }

    public string Markdown => _markdown;

    public bool IsEditing => _isEditing;

    public Func<string, bool>? SaveMarkdownRequested { get; set; }

    public Func<bool>? BeginEditRequested { get; set; }

    public event EventHandler? EditingStateChanged;

    public event EventHandler<RequestNavigateEventArgs>? MarkdownLinkRequested;

    public string EmptyMessage
    {
        get => _emptyMessage;
        set
        {
            if (_emptyMessage == value)
                return;

            _emptyMessage = value ?? string.Empty;
            if (!_isEditing)
                RenderMarkdown();
        }
    }

    public void SetMarkdown(string? markdown)
    {
        _markdown = markdown ?? string.Empty;
        _committedMarkdown = _markdown;
        _activeRange = null;
        _revision++;
        SetEditing(false);
        RenderMarkdown();
    }

    public bool CommitPendingEdit()
    {
        if (!_isEditing || _isSaving)
            return true;

        return SaveDraft();
    }

    public void CancelEdit()
    {
        if (!_isEditing)
            return;

        _markdown = _committedMarkdown;
        _activeRange = null;
        _revision++;
        SetEditing(false);
        RenderMarkdown();
    }

    private void RenderMarkdown(int? caretIndex = null, int selectionLength = 0)
    {
        if (_activeEditorContainer is not null)
            RemoveBlock(_activeEditorContainer);

        try
        {
            _renderResult = MarkdownFlowDocumentRenderer.RenderWithSourceMap(_markdown, TaskListToggled);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException
                                          and not StackOverflowException
                                          and not AccessViolationException)
        {
            Debug.WriteLine(exception);
            RenderPlainMarkdownFallback(caretIndex, selectionLength);
            return;
        }

        var blocks = _renderResult.Blocks.ToList();
        if (string.IsNullOrWhiteSpace(_markdown))
        {
            _renderResult.Document.Blocks.Clear();
            var placeholder = new Paragraph(new Run(_emptyMessage))
            {
                Foreground = new SolidColorBrush(Color.FromRgb(138, 151, 169)),
                Margin = new Thickness(0, 0, 0, 7)
            };
            _renderResult.Document.Blocks.Add(placeholder);
            blocks.Add(new MarkdownRenderedBlock(
                placeholder,
                new MarkdownSourceRange(0, _markdown.Length)));
        }

        AttachMarkdownLinkHandlers(_renderResult.Document.Blocks);
        if (_isEditing
            && _activeRange is MarkdownSourceRange activeRange
            && _activeEditor is not null
            && _activeEditorContainer is not null)
        {
            InsertEditor(_renderResult.Document, blocks, activeRange, _activeEditorContainer);
        }

        _renderedBlocks = blocks;
        RenderedDocument.Document = _renderResult.Document;

        if (!_isEditing)
        {
            _activeEditor = null;
            _activeEditorContainer = null;
            return;
        }

        if (caretIndex is int caret && _activeEditor is not null)
            RestoreCaret(_activeEditor, caret, selectionLength);
    }

    private void RenderedDocument_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        if (IsWithin<Hyperlink>(source) || IsWithin<TextBox>(source, _activeEditor))
            return;

        var clickedCheckBox = IsWithin<CheckBox>(source);
        if (clickedCheckBox)
        {
            if (_isEditing)
            {
                CommitPendingEdit();
                e.Handled = true;
                return;
            }

            var checkboxRevision = _revision;
            if (!TryBeginParentEdit() || checkboxRevision != _revision)
            {
                e.Handled = true;
                return;
            }

            return;
        }

        var position = RenderedDocument.GetPositionFromPoint(e.GetPosition(RenderedDocument), true);
        var target = FindRenderedBlockAt(position);
        if (target is null)
            return;

        var targetStart = target.SourceRange.Start;
        if (_isEditing)
        {
            if (!CommitPendingEdit())
            {
                e.Handled = true;
                return;
            }

            target = FindRenderedBlockAtSourceOffset(targetStart);
            if (target is null)
            {
                e.Handled = true;
                return;
            }
        }

        var revision = _revision;
        if (!TryBeginParentEdit() || revision != _revision)
        {
            e.Handled = true;
            return;
        }

        BeginEditing(target.SourceRange);
        e.Handled = true;
    }

    private void Root_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_isEditing)
            return;

        if (e.Key == Key.Escape)
        {
            CancelEdit();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            CommitPendingEdit();
            e.Handled = true;
        }
    }

    private void BeginEditing(MarkdownSourceRange range)
    {
        if (!IsValidRange(range, _markdown.Length))
            return;

        _activeRange = range;
        _activeEditor = CreateEditor(_markdown.Substring(range.Start, range.Length));
        _activeEditorContainer = new BlockUIContainer(_activeEditor)
        {
            Margin = FindBlockForRange(range)?.Element is Block block
                ? block.Margin
                : new Thickness(0)
        };
        _revision++;
        SetEditing(true);
        RenderMarkdown();
        RestoreCaret(_activeEditor, _activeEditor.Text.Length, 0);
    }

    private TextBox CreateEditor(string text)
    {
        var editor = new TextBox
        {
            Text = text,
            IsReadOnly = false,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MinHeight = 28,
            Padding = new Thickness(6, 4, 6, 4),
            BorderBrush = new SolidColorBrush(Color.FromRgb(121, 166, 235)),
            BorderThickness = new Thickness(1),
            Background = Brushes.White,
            Foreground = new SolidColorBrush(Color.FromRgb(38, 54, 77)),
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12
        };
        editor.TextChanged += Editor_TextChanged;
        editor.LostFocus += Editor_LostFocus;
        editor.PreviewKeyDown += Root_PreviewKeyDown;
        return editor;
    }

    private void Editor_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isEditing
            || sender is not TextBox editor
            || !ReferenceEquals(editor, _activeEditor)
            || _activeRange is not MarkdownSourceRange range
            || !IsValidRange(range, _markdown.Length))
            return;

        var editorText = NormalizeEditorNewLines(editor.Text);
        _markdown = _markdown.Remove(range.Start, range.Length).Insert(range.Start, editorText);
        _activeRange = new MarkdownSourceRange(range.Start, editorText.Length);
        _revision++;
    }

    private void Editor_LostFocus(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(sender, _activeEditor))
            CommitPendingEdit();
    }

    private void TaskListToggled(MarkdownTaskListMarker marker)
    {
        if (!IsValidRange(new MarkdownSourceRange(marker.Start, marker.Length), _markdown.Length)
            || marker.Length != 3)
            return;

        var currentMarker = _markdown.AsSpan(marker.Start, marker.Length);
        if (currentMarker[0] != '[' || currentMarker[2] != ']'
            || currentMarker[1] is not (' ' or 'x' or 'X'))
            return;

        var isCurrentlyChecked = currentMarker[1] is 'x' or 'X';
        if (isCurrentlyChecked == marker.IsChecked)
            return;

        var replacement = marker.IsChecked ? "[x]" : "[ ]";
        _markdown = _markdown.Remove(marker.Start, marker.Length).Insert(marker.Start, replacement);
        _activeRange = null;
        _revision++;
        SetEditing(true);

        if (SaveDraft())
            return;

        RenderMarkdown();
    }

    private bool SaveDraft()
    {
        if (_isSaving)
            return true;

        var markdown = _markdown;
        var revision = _revision;
        _isSaving = true;
        bool saved;
        try
        {
            saved = SaveMarkdownRequested?.Invoke(markdown) == true;
        }
        finally
        {
            _isSaving = false;
        }

        if (!saved)
            return false;

        if (revision != _revision)
            return true;

        _committedMarkdown = markdown;
        _activeRange = null;
        _revision++;
        SetEditing(false);
        RenderMarkdown();
        return true;
    }

    private bool TryBeginParentEdit() => BeginEditRequested?.Invoke() != false;

    private void SetEditing(bool isEditing)
    {
        if (_isEditing == isEditing)
            return;

        _isEditing = isEditing;
        EditingStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void AttachMarkdownLinkHandlers(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            if (block is Paragraph paragraph)
                AttachMarkdownLinkHandlers(paragraph.Inlines);
            else if (block is Section section)
                AttachMarkdownLinkHandlers(section.Blocks);
            else if (block is System.Windows.Documents.List list)
            {
                foreach (var item in list.ListItems)
                    AttachMarkdownLinkHandlers(item.Blocks);
            }
        }
    }

    private void AttachMarkdownLinkHandlers(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline is Hyperlink hyperlink)
                hyperlink.RequestNavigate += (sender, e) => MarkdownLinkRequested?.Invoke(sender, e);
            if (inline is Span span)
                AttachMarkdownLinkHandlers(span.Inlines);
        }
    }

    private MarkdownRenderedBlock? FindRenderedBlockAt(TextPointer? position)
    {
        if (position is null)
            return null;

        return _renderedBlocks
            .Where(block => CanReplaceBlock(block.Element)
                && IsAttachedToDocument(block.Element)
                && IsPointerWithin(position, block.Element))
            .OrderByDescending(block => IsStructuralEditorBlock(block.Element))
            .ThenByDescending(block => block.SourceRange.Length)
            .FirstOrDefault();
    }

    private MarkdownRenderedBlock? FindRenderedBlockAtSourceOffset(int sourceOffset) => _renderedBlocks
        .Where(block => CanReplaceBlock(block.Element)
            && IsAttachedToDocument(block.Element)
            && sourceOffset >= block.SourceRange.Start
            && sourceOffset <= block.SourceRange.Start + block.SourceRange.Length)
        .OrderByDescending(block => IsStructuralEditorBlock(block.Element))
        .ThenByDescending(block => block.SourceRange.Length)
        .FirstOrDefault();

    private MarkdownRenderedBlock? FindBlockForRange(MarkdownSourceRange range) => _renderedBlocks
        .Where(block => CanReplaceBlock(block.Element)
            && range.Start >= block.SourceRange.Start
            && range.Start + range.Length <= block.SourceRange.Start + block.SourceRange.Length)
        .OrderBy(block => block.SourceRange.Length)
        .FirstOrDefault();

    private void InsertEditor(
        FlowDocument document,
        IReadOnlyList<MarkdownRenderedBlock> blocks,
        MarkdownSourceRange editRange,
        BlockUIContainer editorContainer)
    {
        var candidates = blocks
            .Where(block => CanReplaceBlock(block.Element)
                && IsRangeContained(block.SourceRange, editRange))
            .GroupBy(block => block.Element)
            .Select(group => group.First())
            .ToList();
        var exactTarget = candidates
            .Where(candidate => candidate.SourceRange == editRange)
            .OrderByDescending(candidate => IsStructuralEditorBlock(candidate.Element))
            .FirstOrDefault();
        List<MarkdownRenderedBlock> targets;
        if (exactTarget is not null)
        {
            targets = [exactTarget];
        }
        else
        {
            targets = candidates
                .Where(candidate => !candidates.Any(other =>
                    !ReferenceEquals(candidate.Element, other.Element)
                    && IsAncestor(other.Element, candidate.Element)))
                .OrderBy(block => block.SourceRange.Start)
                .ToList();
        }

        if (targets.Count == 0 && editRange.Length == 0)
        {
            var emptyBlock = blocks.FirstOrDefault(block => block.SourceRange.Start == editRange.Start
                && block.SourceRange.Length == 0
                && CanReplaceBlock(block.Element));
            if (emptyBlock is not null)
                targets.Add(emptyBlock);
        }

        if (targets.Count > 0 && targets[0].Element is Block firstBlock)
        {
            var firstCollection = GetBlockCollection(firstBlock);
            if (firstCollection is not null)
            {
                editorContainer.Margin = firstBlock.Margin;
                firstCollection.InsertBefore(firstBlock, editorContainer);
                firstCollection.Remove(firstBlock);
                foreach (var target in targets.Skip(1))
                {
                    if (target.Element is Block block)
                        RemoveBlock(block);
                }

                return;
            }
        }

        var insertionAnchor = blocks
            .Where(block => block.Element is Block candidate
                && ReferenceEquals(candidate.Parent, document)
                && (block.SourceRange.Start >= editRange.Start
                    || editRange.Start >= block.SourceRange.Start
                        && editRange.Start <= block.SourceRange.Start + block.SourceRange.Length))
            .OrderBy(block => block.SourceRange.Start)
            .FirstOrDefault();

        if (insertionAnchor?.Element is Block anchor)
        {
            editorContainer.Margin = anchor.Margin;
            document.Blocks.InsertBefore(anchor, editorContainer);
        }
        else
        {
            document.Blocks.Add(editorContainer);
        }
    }

    private static bool IsRangeContained(MarkdownSourceRange candidate, MarkdownSourceRange parent)
    {
        if (parent.Length == 0)
            return candidate.Length == 0 && candidate.Start == parent.Start;

        return candidate.Start >= parent.Start
            && candidate.Start + candidate.Length <= parent.Start + parent.Length;
    }

    private void RestoreCaret(TextBox editor, int caretIndex, int selectionLength)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!ReferenceEquals(editor, _activeEditor) || !_isEditing)
                return;

            editor.Focus();
            var safeCaret = Math.Clamp(caretIndex, 0, editor.Text.Length);
            var safeSelection = Math.Clamp(selectionLength, 0, editor.Text.Length - safeCaret);
            editor.Select(safeCaret, safeSelection);
        }), DispatcherPriority.Input);
    }

    private string NormalizeEditorNewLines(string text)
    {
        var originalBlock = _activeRange is MarkdownSourceRange range && IsValidRange(range, _markdown.Length)
            ? _markdown.Substring(range.Start, range.Length)
            : _markdown;
        var newLine = originalBlock.Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : originalBlock.Contains('\n') ? "\n"
            : originalBlock.Contains('\r') ? "\r"
            : _markdown.Contains("\r\n", StringComparison.Ordinal) ? "\r\n"
            : _markdown.Contains('\n') ? "\n"
            : _markdown.Contains('\r') ? "\r"
            : Environment.NewLine;
        return text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", newLine, StringComparison.Ordinal);
    }

    private void RenderPlainMarkdownFallback(int? caretIndex, int selectionLength)
    {
        _renderResult = null;
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            PagePadding = new Thickness(0),
            ColumnWidth = double.MaxValue
        };
        var blocks = new List<MarkdownRenderedBlock>();

        if (_isEditing
            && _activeRange is MarkdownSourceRange editRange
            && _activeEditor is not null
            && _activeEditorContainer is not null)
        {
            if (editRange.Start > 0)
            {
                var before = CreatePlainParagraph(_markdown[..editRange.Start]);
                document.Blocks.Add(before);
                blocks.Add(new MarkdownRenderedBlock(before, new MarkdownSourceRange(0, editRange.Start)));
            }

            document.Blocks.Add(_activeEditorContainer);

            var afterStart = editRange.Start + editRange.Length;
            if (afterStart < _markdown.Length)
            {
                var after = CreatePlainParagraph(_markdown[afterStart..]);
                document.Blocks.Add(after);
                blocks.Add(new MarkdownRenderedBlock(
                    after,
                    new MarkdownSourceRange(afterStart, _markdown.Length - afterStart)));
            }
        }
        else
        {
            var displayText = string.IsNullOrWhiteSpace(_markdown) ? _emptyMessage : _markdown;
            var paragraph = CreatePlainParagraph(displayText);
            document.Blocks.Add(paragraph);
            blocks.Add(new MarkdownRenderedBlock(paragraph, new MarkdownSourceRange(0, _markdown.Length)));
        }

        _renderedBlocks = blocks;
        RenderedDocument.Document = document;
        if (!_isEditing)
        {
            _activeEditor = null;
            _activeEditorContainer = null;
        }
        else if (caretIndex is int caret && _activeEditor is not null)
        {
            RestoreCaret(_activeEditor, caret, selectionLength);
        }
    }

    private static Paragraph CreatePlainParagraph(string text)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, 7) };
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal)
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

    private static bool IsValidRange(MarkdownSourceRange range, int sourceLength) =>
        range.Start >= 0 && range.Length >= 0 && range.Start <= sourceLength - range.Length;

    private static bool CanReplaceBlock(TextElement element) =>
        element is Block block && element is not ListItem && GetBlockCollection(block) is not null;

    private static bool IsStructuralEditorBlock(TextElement element) =>
        element is Section or WpfList;

    private static BlockCollection? GetBlockCollection(Block block) => block.Parent switch
    {
        FlowDocument document => document.Blocks,
        Section section => section.Blocks,
        ListItem listItem => listItem.Blocks,
        _ => null
    };

    private static void RemoveBlock(Block block) => GetBlockCollection(block)?.Remove(block);

    private static bool IsPointerWithin(TextPointer pointer, TextElement element) =>
        pointer.CompareTo(element.ContentStart) >= 0
        && pointer.CompareTo(element.ContentEnd) <= 0;

    private bool IsAttachedToDocument(TextElement element)
    {
        for (DependencyObject? current = element; current is not null; current = GetParent(current))
        {
            if (ReferenceEquals(current, RenderedDocument.Document))
                return true;
        }

        return false;
    }

    private static bool IsAncestor(TextElement ancestor, TextElement descendant)
    {
        for (DependencyObject? current = GetParent(descendant); current is not null; current = GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
                return true;
        }

        return false;
    }

    private static bool IsWithin<T>(DependencyObject? source, DependencyObject? expected = null)
        where T : DependencyObject
    {
        for (var current = source; current is not null; current = GetParent(current))
        {
            if (current is T && (expected is null || ReferenceEquals(current, expected)))
                return true;
            if (expected is not null && ReferenceEquals(current, expected))
                return true;
        }

        return false;
    }

    private static DependencyObject? GetParent(DependencyObject element)
    {
        var parent = element switch
        {
            TextElement textElement => textElement.Parent,
            FrameworkContentElement contentElement => contentElement.Parent,
            Visual visual => VisualTreeHelper.GetParent(visual),
            Visual3D visual3D => VisualTreeHelper.GetParent(visual3D),
            ContentElement contentElement => ContentOperations.GetParent(contentElement) as DependencyObject,
            _ => null
        };

        return parent ?? LogicalTreeHelper.GetParent(element);
    }
}
