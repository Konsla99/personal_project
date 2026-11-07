# Markdown Detail Toolbar and Line Rendering Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add bold, highlight, and checklist toolbar actions to the existing in-place Markdown editor and render a completed line after Enter without leaving the memo surface.

**Architecture:** Keep the WPF `MarkdownLiveEditor`, Markdown source map, Markdig 1.3.2 pipeline, and current save/cancel callbacks. Toolbar actions edit Markdown source in the active block. While editing, render the Markdown prefix and suffix around the active source range as separate source-mapped segments, adjusting their offsets back to the full source. Enter finalizes the source prefix before the caret and leaves the suffix in the active editor with its caret restored.

**Tech Stack:** .NET 8 WPF, Markdig 1.3.2, `FlowDocument`, existing `MarkdownRenderResult` source ranges.

**Spec:** [`docs/superpowers/specs/2026-11-07-label-hierarchy-markdown-upgrade-design.md`](../specs/2026-11-07-label-hierarchy-markdown-upgrade-design.md)

## Global Constraints

- Keep `TargetFramework` at `net8.0-windows` and Markdig at version `1.3.2`; add no editor or WebView dependency.
- Keep Markdown source as the saved value, retain `.DisableHtml()`, and preserve HTTP(S) link handling.
- Preserve existing Ctrl+Enter/focus-loss save, Escape cancel, failed-save draft retention, and clickable task-list behavior.
- Preserve existing CRLF/LF choice when inserting line breaks; correctly retain Korean and emoji source offsets.
- Do not add or run automated tests; build the DeskFlow project and inspect the scoped diff.

## Review Focus

- A toolbar click with a selection wraps only the selected Korean/emoji text and restores the selection/caret.
- A toolbar click without a selection inserts balanced syntax and places the caret inside it.
- Checklist conversion does not duplicate an existing task marker and preserves the selected line text.
- Enter at the start, middle, and end of a block renders the completed prefix and keeps typing in the same control.
- Save failure and Escape preserve their existing draft/baseline behavior after one or more Enter splits.

---

### Task 1: Render Markdig marked text as a highlight

**Files:**
- Modify: `src/DeskFlow/Services/MarkdownFlowDocumentRenderer.cs`

**Interfaces:**
- Keep the `MarkdownFlowDocumentRenderer.RenderWithSourceMap(string?, Action<MarkdownTaskListMarker>?)` interface unchanged.
- Extend the existing pipeline with `EmphasisExtraOptions.Marked` and render Markdig's marked-text inline as a WPF `Span` with a readable highlight background.

- [ ] **Step 1: Enable Markdig's marked-text emphasis extra and hard line breaks** in the existing pipeline using `.UseEmphasisExtras(EmphasisExtraOptions.Marked)` and `.UseSoftlineBreakAsHardlineBreak()`; retain `.UseTaskLists()`, `.DisableHtml()`, and `.UsePreciseSourceLocation()`.
- [ ] **Step 2: Add a marked-text renderer branch** that recursively renders children and applies the highlight background without changing source ranges or other emphasis rendering.
- [ ] **Step 3: Build DeskFlow** with the command in Task 4 and run `git diff --check` for the renderer change.

### Task 2: Add toolbar actions to the in-place editor

**Files:**
- Modify: `src/DeskFlow/Controls/MarkdownLiveEditor.xaml`
- Modify: `src/DeskFlow/Controls/MarkdownLiveEditor.xaml.cs`
- Modify: `src/DeskFlow/Resources/Strings.resx`
- Modify: `src/DeskFlow/Resources/Strings.en.resx`

**Interfaces:**
- Add private editor operations `ApplyInlineFormatting(string prefix, string suffix)` and `InsertChecklistForSelection()`.
- Keep the active `TextBox` private to `MarkdownLiveEditor`; toolbar events operate on `_activeEditor`, `_activeRange`, and `_markdown`.

- [ ] **Step 1: Add a toolbar row** above `RenderedDocument` with bold, highlight, and checkbox buttons; show it only while `_isEditing` and keep buttons from taking focus from the active selection.
- [ ] **Step 2: Implement bold and highlight wrapping** with `**` and `==`; for an empty selection insert paired markers and restore the caret between them.
- [ ] **Step 3: Implement checklist insertion** by converting selected lines or the caret line to `- [ ] ` entries; convert an existing unordered-list prefix instead of duplicating it, and leave existing task markers unchanged.
- [ ] **Step 4: Update the Markdown draft and rerender** after each toolbar command while preserving the active source range, selection, and caret.
- [ ] **Step 5: Add localized content and automation names** for the three toolbar buttons to both resource files.
- [ ] **Step 6: Build DeskFlow** with the command in Task 4 and run `git diff --check` for this task's files.

### Task 3: Render completed lines on Enter and continue editing in place

**Files:**
- Modify: `src/DeskFlow/Controls/MarkdownLiveEditor.xaml.cs`
- Modify: `src/DeskFlow/Services/MarkdownFlowDocumentRenderer.cs` only if source-range handling needs a focused correction.

**Interfaces:**
- Add `Editor_PreviewKeyDown` for ordinary Enter; preserve `Root_PreviewKeyDown` behavior for Escape and Ctrl+Enter.
- Keep `_committedMarkdown` as the save/cancel baseline; Enter changes only `_markdown` draft.

- [ ] **Step 1: Compose the editing document from source segments** in `RenderMarkdown`: render `_markdown[..activeRange.Start]`, insert the active editor, then render `_markdown[(activeRange.Start + activeRange.Length)..]`; offset each segment's `MarkdownRenderedBlock.SourceRange` and task-list marker callback into the full `_markdown` source.
- [ ] **Step 2: Rerender the non-editing segments on `Editor_TextChanged`** while preserving the active `TextBox`, `_activeRange`, selection, and caret.
- [ ] **Step 3: Handle ordinary Enter in `Editor_PreviewKeyDown`** by replacing the active selection with the source's newline sequence, then set `_activeRange` to the suffix beginning at the resulting caret offset.
- [ ] **Step 4: Render the completed prefix** and keep the same active editor on the suffix; call `RenderMarkdown` with the restored suffix caret position.
- [ ] **Step 5: Preserve source offsets and line endings** when computing the split; do not call `SaveMarkdownRequested` merely because Enter was pressed.
- [ ] **Step 6: Confirm existing save/cancel paths** still operate on the entire edited Markdown draft after multiple Enter splits.
- [ ] **Step 7: Build DeskFlow** with the command in Task 4 and run `git diff --check` for this task's files.

### Task 4: Document and verify the Markdown editor change

**Files:**
- Create: `docs/features/markdown-detail-toolbar.md`
- Create: `docs/releases/2026-11-07-current-feature-upgrade.md`
- Create: `docs/releases/images/task-label-assignment.png`
- Create: `docs/releases/images/board-subtask-drag.png`
- Create: `docs/releases/images/markdown-detail-toolbar.png`
- Modify: files listed in Tasks 1–3.

- [ ] **Step 1: Create the feature note** with toolbar syntax, Enter split behavior, save/cancel behavior, line-ending preservation, and HTML/link constraints.
- [ ] **Step 2: Build DeskFlow** from `Tools/업무_직장인/TODO_업무관리`:

```powershell
dotnet build src/DeskFlow/DeskFlow.csproj --no-restore -p:UseAppHost=false -p:BaseOutputPath=bin/codex-verification/
```

Expected: build succeeds with zero errors.

- [ ] **Step 3: Run `git diff --check`** and inspect only Markdown editor, renderer, resources, and feature-document changes.
- [ ] **Step 4: Capture `docs/releases/images/markdown-detail-toolbar.png`** for the combined release note using the repository's `@Computer-Use` requirement; use synthetic data and do not retain user data.
- [ ] **Step 5: Create `docs/releases/2026-11-07-current-feature-upgrade.md`** after the label and board plans produce their screenshots; include all three feature summaries and only the build/UI evidence actually obtained.
- [ ] **Step 6: Stage only the Markdown feature files, combined release note, and screenshots**, then commit with `feat : 상세 메모 Markdown 도구막대`.
