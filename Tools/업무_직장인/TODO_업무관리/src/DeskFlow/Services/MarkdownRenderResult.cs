using System.Windows.Documents;

namespace DeskFlow.Services;

public sealed record MarkdownSourceRange(int Start, int Length);

public sealed record MarkdownRenderedBlock(TextElement Element, MarkdownSourceRange SourceRange);

public sealed record MarkdownTaskListMarker(int Start, int Length, bool IsChecked);

public sealed record MarkdownRenderResult(
    FlowDocument Document,
    IReadOnlyList<MarkdownRenderedBlock> Blocks);
