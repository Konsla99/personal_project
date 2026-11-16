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
    private bool _isRendering;
    private bool _suppressTextChanged;
    private long _revision;
    private long _caretRestoreRevision;

    public MarkdownLiveEditor()
    {
        InitializeComponent();
        RenderMarkdown();
    }

    public string Markdown => _markdown;

    public bool IsEditing => _isEditing;

    public Func<string, bool>? SaveMarkdownRequested { get; set; }

    public Func<bool>? BeginEditRequested { get; set; }

    public double EditorHeight { get; set; } = double.NaN;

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

    public bool BeginEdit(bool focusEditor = true)
    {
        if (_isEditing)
            return true;
        if (!TryBeginParentEdit())
            return false;

        BeginEditing(new MarkdownSourceRange(0, _markdown.Length), focusEditor);
        return _isEditing;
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
        _isRendering = true;
        try
        {
            if (_activeEditorContainer is not null)
                RemoveBlock(_activeEditorContainer);

            try
            {
                _renderResult = _isEditing
                    && _activeRange is MarkdownSourceRange activeRange
                    && IsValidRange(activeRange, _markdown.Length)
                    && _activeEditor is not null
                    && _activeEditorContainer is not null
                        ? RenderEditingMarkdown(activeRange, _activeEditorContainer)
                        : MarkdownFlowDocumentRenderer.RenderWithSourceMap(_markdown, TaskListToggled);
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
            if (!_isEditing && string.IsNullOrWhiteSpace(_markdown))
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
                _renderResult = new MarkdownRenderResult(_renderResult.Document, blocks);
            }

            AttachMarkdownLinkHandlers(_renderResult.Document.Blocks);
            _renderedBlocks = blocks;
            RenderedDocument.Document = _renderResult.Document;

            if (!_isEditing)
            {
                _activeEditor = null;
                _activeEditorContainer = null;
            }
        }
        finally
        {
            _isRendering = false;
        }

        if (caretIndex is int caret && _isEditing && _activeEditor is not null)
            RestoreCaret(_activeEditor, caret, selectionLength);
    }

    private MarkdownRenderResult RenderEditingMarkdown(
        MarkdownSourceRange editRange,
        BlockUIContainer editorContainer)
    {
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            PagePadding = new Thickness(0),
            ColumnWidth = double.MaxValue
        };
        var blocks = new List<MarkdownRenderedBlock>();
        AppendRenderedSegment(document.Blocks, blocks, _markdown[..editRange.Start], 0);
        document.Blocks.Add(editorContainer);

        var suffixStart = editRange.Start + editRange.Length;
        AppendRenderedSegment(document.Blocks, blocks, _markdown[suffixStart..], suffixStart);
        return new MarkdownRenderResult(document, blocks);
    }

    private void AppendRenderedSegment(
        BlockCollection target,
        ICollection<MarkdownRenderedBlock> renderedBlocks,
        string source,
        int sourceOffset)
    {
        if (source.Length == 0)
            return;

        var segment = MarkdownFlowDocumentRenderer.RenderWithSourceMap(
            source,
            marker => TaskListToggled(marker with { Start = marker.Start + sourceOffset }));
        var documentBlocks = segment.Document.Blocks.ToList();
        segment.Document.Blocks.Clear();
        foreach (var block in documentBlocks)
            target.Add(block);

        foreach (var block in segment.Blocks)
        {
            renderedBlocks.Add(new MarkdownRenderedBlock(
                block.Element,
                new MarkdownSourceRange(
                    block.SourceRange.Start + sourceOffset,
                    block.SourceRange.Length)));
        }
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

    private void Editor_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter
            || e.ImeProcessedKey == Key.Enter
            || Keyboard.Modifiers != ModifierKeys.None
            || sender is not TextBox editor
            || !ReferenceEquals(editor, _activeEditor))
            return;

        SplitActiveEditorAtSelection(editor);
        e.Handled = true;
    }

    private void BoldButton_Click(object sender, RoutedEventArgs e) =>
        ApplyInlineFormatting("**", "**");

    private void HighlightButton_Click(object sender, RoutedEventArgs e) =>
        ApplyInlineFormatting("==", "==");

    private void ChecklistButton_Click(object sender, RoutedEventArgs e) =>
        InsertChecklistForSelection();

    private void ApplyInlineFormatting(string prefix, string suffix)
    {
        if (_activeEditor is not TextBox editor)
            return;

        var text = editor.Text;
        var selectionStart = editor.SelectionStart;
        var selectionLength = editor.SelectionLength;
        var selectionEnd = selectionStart + selectionLength;
        string updatedText;
        int restoredSelectionStart;
        int restoredSelectionLength;

        if (selectionLength == 0)
        {
            updatedText = text.Insert(selectionStart, prefix + suffix);
            restoredSelectionStart = selectionStart + prefix.Length;
            restoredSelectionLength = 0;
        }
        else
        {
            updatedText = text.Insert(selectionEnd, suffix).Insert(selectionStart, prefix);
            restoredSelectionStart = selectionStart + prefix.Length;
            restoredSelectionLength = selectionLength;
        }

        ApplyEditorText(editor, updatedText, restoredSelectionStart, restoredSelectionLength);
    }

    private void InsertChecklistForSelection()
    {
        if (_activeEditor is not TextBox editor)
            return;

        var text = editor.Text;
        var selectionStart = editor.SelectionStart;
        var selectionEnd = selectionStart + editor.SelectionLength;
        var firstLineStart = FindLineStart(text, selectionStart);
        var lastSelectedPosition = editor.SelectionLength == 0
            ? selectionStart
            : Math.Max(selectionStart, selectionEnd - 1);
        var lastLineStart = FindLineStart(text, lastSelectedPosition);
        var edits = new List<(int Start, int Length, string Replacement)>();

        for (var lineStart = firstLineStart; lineStart <= lastLineStart;)
        {
            var lineEnd = FindLineEnd(text, lineStart);
            var indentationLength = 0;
            while (lineStart + indentationLength < lineEnd
                   && text[lineStart + indentationLength] is ' ' or '\t')
                indentationLength++;

            var contentStart = lineStart + indentationLength;
            var contentLength = lineEnd - contentStart;
            var lineContent = text.AsSpan(contentStart, contentLength);
            if (!IsTaskListLine(lineContent))
            {
                var hasUnorderedPrefix = lineContent.Length >= 2
                    && lineContent[0] is '-' or '*' or '+'
                    && char.IsWhiteSpace(lineContent[1]);
                edits.Add(hasUnorderedPrefix
                    ? (contentStart, 2, "- [ ] ")
                    : (contentStart, 0, "- [ ] "));
            }

            if (lineStart == lastLineStart)
                break;

            lineStart = lineEnd + GetLineBreakLength(text, lineEnd);
        }

        if (edits.Count == 0)
            return;

        var updatedText = text;
        foreach (var edit in edits.OrderByDescending(edit => edit.Start))
            updatedText = updatedText.Remove(edit.Start, edit.Length).Insert(edit.Start, edit.Replacement);

        int MapOffset(int offset)
        {
            var delta = 0;
            foreach (var edit in edits.OrderBy(edit => edit.Start))
            {
                if (offset < edit.Start)
                    break;

                var replacedEnd = edit.Start + edit.Length;
                if (offset <= replacedEnd)
                    return edit.Start + delta + edit.Replacement.Length;

                delta += edit.Replacement.Length - edit.Length;
            }

            return offset + delta;
        }

        var mappedSelectionStart = MapOffset(selectionStart);
        var mappedSelectionEnd = MapOffset(selectionEnd);
        ApplyEditorText(
            editor,
            updatedText,
            mappedSelectionStart,
            mappedSelectionEnd - mappedSelectionStart);
    }

    private void SplitActiveEditorAtSelection(TextBox editor)
    {
        if (_activeRange is not MarkdownSourceRange range
            || !IsValidRange(range, _markdown.Length))
            return;

        var editorText = editor.Text;
        var sourceText = NormalizeEditorNewLines(editorText);
        var selectionStart = GetNormalizedEditorOffset(editorText, editor.SelectionStart);
        var selectionEnd = GetNormalizedEditorOffset(
            editorText,
            editor.SelectionStart + editor.SelectionLength);
        var newLine = GetPreferredMarkdownNewLine();
        var updatedSource = sourceText
            .Remove(selectionStart, selectionEnd - selectionStart)
            .Insert(selectionStart, newLine);
        var suffixStart = selectionStart + newLine.Length;
        var suffix = updatedSource[suffixStart..];

        _markdown = _markdown.Remove(range.Start, range.Length).Insert(range.Start, updatedSource);
        _activeRange = new MarkdownSourceRange(range.Start + suffixStart, suffix.Length);
        _revision++;

        _suppressTextChanged = true;
        try
        {
            editor.Text = suffix;
        }
        finally
        {
            _suppressTextChanged = false;
        }

        RenderMarkdown(0, 0);
    }

    private void ApplyEditorText(TextBox editor, string text, int selectionStart, int selectionLength)
    {
        _suppressTextChanged = true;
        try
        {
            editor.Text = text;
        }
        finally
        {
            _suppressTextChanged = false;
        }

        if (UpdateMarkdownFromEditor(editor))
            RenderMarkdown(selectionStart, selectionLength);
    }

    private bool UpdateMarkdownFromEditor(TextBox editor)
    {
        if (!_isEditing
            || !ReferenceEquals(editor, _activeEditor)
            || _activeRange is not MarkdownSourceRange range
            || !IsValidRange(range, _markdown.Length))
            return false;

        var previousRangeEnd = range.Start + range.Length;
        var editorText = NormalizeEditorNewLines(editor.Text);
        var sourceLengthDelta = editorText.Length - range.Length;
        _markdown = _markdown.Remove(range.Start, range.Length).Insert(range.Start, editorText);
        _activeRange = new MarkdownSourceRange(range.Start, editorText.Length);
        if (sourceLengthDelta != 0)
        {
            _renderedBlocks = _renderedBlocks.Select(block => block.SourceRange.Start >= previousRangeEnd
                ? new MarkdownRenderedBlock(
                    block.Element,
                    new MarkdownSourceRange(
                        block.SourceRange.Start + sourceLengthDelta,
                        block.SourceRange.Length))
                : block).ToList();
        }

        _revision++;
        return true;
    }

    private void BeginEditing(MarkdownSourceRange range, bool restoreCaret = true)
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
        if (restoreCaret)
            RestoreCaret(_activeEditor, _activeEditor.Text.Length, 0);
    }

    private TextBox CreateEditor(string text)
    {
        var editor = new TextBox
        {
            Text = text,
            Height = EditorHeight,
            IsReadOnly = false,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = double.IsNaN(EditorHeight)
                ? ScrollBarVisibility.Disabled
                : ScrollBarVisibility.Auto,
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
        editor.PreviewKeyDown += Editor_PreviewKeyDown;
        return editor;
    }

    private void Editor_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressTextChanged
            || !_isEditing
            || sender is not TextBox editor
            || !ReferenceEquals(editor, _activeEditor)
            || _activeRange is not MarkdownSourceRange range
            || !IsValidRange(range, _markdown.Length))
            return;

        UpdateMarkdownFromEditor(editor);
    }

    private void Editor_LostFocus(object sender, RoutedEventArgs e)
    {
        if (!_isRendering && ReferenceEquals(sender, _activeEditor))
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
            saved = SaveMarkdownRequested?.Invoke(markdown) ?? true;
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
        MarkdownToolbar.Visibility = isEditing && _activeEditor is not null
            ? Visibility.Visible
            : Visibility.Collapsed;
        _caretRestoreRevision++;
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
        var restoreRevision = ++_caretRestoreRevision;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (restoreRevision != _caretRestoreRevision
                || !ReferenceEquals(editor, _activeEditor)
                || !_isEditing)
                return;

            editor.Focus();
            var safeCaret = Math.Clamp(caretIndex, 0, editor.Text.Length);
            var safeSelection = Math.Clamp(selectionLength, 0, editor.Text.Length - safeCaret);
            editor.Select(safeCaret, safeSelection);
        }), DispatcherPriority.Input);
    }

    private string NormalizeEditorNewLines(string text)
    {
        var newLine = GetPreferredMarkdownNewLine();
        return text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", newLine, StringComparison.Ordinal);
    }

    private string GetPreferredMarkdownNewLine()
    {
        var originalBlock = _activeRange is MarkdownSourceRange range && IsValidRange(range, _markdown.Length)
            ? _markdown.Substring(range.Start, range.Length)
            : _markdown;
        return originalBlock.Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : originalBlock.Contains('\n') ? "\n"
            : originalBlock.Contains('\r') ? "\r"
            : _markdown.Contains("\r\n", StringComparison.Ordinal) ? "\r\n"
            : _markdown.Contains('\n') ? "\n"
            : _markdown.Contains('\r') ? "\r"
            : Environment.NewLine;
    }

    private int GetNormalizedEditorOffset(string text, int editorOffset)
    {
        var safeOffset = Math.Clamp(editorOffset, 0, text.Length);
        return NormalizeEditorNewLines(text[..safeOffset]).Length;
    }

    private static int FindLineStart(string text, int offset)
    {
        var lineStart = Math.Clamp(offset, 0, text.Length);
        while (lineStart > 0 && text[lineStart - 1] is not ('\r' or '\n'))
            lineStart--;
        return lineStart;
    }

    private static int FindLineEnd(string text, int offset)
    {
        var lineEnd = Math.Clamp(offset, 0, text.Length);
        while (lineEnd < text.Length && text[lineEnd] is not ('\r' or '\n'))
            lineEnd++;
        return lineEnd;
    }

    private static int GetLineBreakLength(string text, int offset)
    {
        if (offset >= text.Length || text[offset] is not ('\r' or '\n'))
            return 0;

        return text[offset] == '\r'
            && offset + 1 < text.Length
            && text[offset + 1] == '\n'
                ? 2
                : 1;
    }

    private static bool IsTaskListLine(ReadOnlySpan<char> line)
    {
        if (line.Length < 4
            || line[0] is not ('-' or '*' or '+')
            || !char.IsWhiteSpace(line[1]))
            return false;

        var markerStart = 1;
        while (markerStart < line.Length && char.IsWhiteSpace(line[markerStart]))
            markerStart++;

        return markerStart + 2 < line.Length
            && line[markerStart] == '['
            && line[markerStart + 2] == ']'
            && line[markerStart + 1] is (' ' or 'x' or 'X')
            && (markerStart + 3 == line.Length || char.IsWhiteSpace(line[markerStart + 3]));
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
