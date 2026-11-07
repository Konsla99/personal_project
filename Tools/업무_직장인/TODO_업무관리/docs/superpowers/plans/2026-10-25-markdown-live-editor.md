# 업무 상세 Markdown 단일 영역 편집 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** 상세 메모를 한 영역에서 Obsidian식으로 편집하고 체크리스트 원문 상태를 클릭으로 변경한다.

**Architecture:** 기존 Markdig 렌더러가 Markdown AST의 원문 위치와 WPF 요소를 함께 반환한다. 새 WPF `MarkdownLiveEditor`가 해당 위치를 사용해 렌더링된 같은 영역에서 편집 caret을 유지하고, 현재 편집 블록은 원문 입력 상태로 보여주며 다른 블록은 렌더링한다. 체크박스 변경과 텍스트 커밋은 기존 업무 저장 콜백에 전달한다.

**Tech Stack:** .NET 8 WPF, Markdig 1.3.2, 기존 `WorkItem` 및 `SelectedTaskDetailsPanel.SaveRequested` 저장 흐름.

**Spec:** [`docs/superpowers/specs/2026-10-25-markdown-live-editor-design.md`](../specs/2026-10-25-markdown-live-editor-design.md)

## Global Constraints

- `TargetFramework`는 `net8.0-windows`로 유지한다.
- 기존 Markdig 파이프라인의 `UseTaskLists()`와 `DisableHtml()` 설정을 유지한다.
- 저장 값은 Markdown 원문이며, 체크박스 조작은 대상 `[ ]` / `[x]` 마커만 바꾼다.
- 링크 탐색은 기존 HTTP(S) 정책을 유지하고 외부 URL에서 렌더러나 편집기를 로드하지 않는다.
- 텍스트 편집은 Ctrl+Enter 또는 포커스 이탈 때 저장하고 Escape 때 취소한다.
- 자동화 테스트를 추가하거나 실행하지 않는다. 빌드와 변경 diff를 확인한다.

## Review Focus

- 불완전한 Markdown 입력 중 파싱 결과가 바뀌어도 원문 draft와 caret이 유지되는지 확인한다.
- CRLF, 한글, 이모지 앞뒤에서도 Markdig source span이 올바른 편집 위치와 연결되는지 확인한다.
- 같은 문구의 체크 항목이 여러 개일 때 클릭한 항목의 마커만 변경되는지 확인한다.
- 체크 저장이 실패했을 때 draft가 남아 재시도할 수 있고 저장된 원문은 바뀌지 않는지 확인한다.
- 링크 클릭과 블록 편집 입력이 구분되고 기존 HTTP(S) 이동 동작이 유지되는지 확인한다.

---

### Task 1: Markdown 렌더링 원문 위치와 체크박스 연결

**Files:**
- Create: `src/DeskFlow/Services/MarkdownRenderResult.cs`
- Modify: `src/DeskFlow/Services/MarkdownFlowDocumentRenderer.cs`

**Interfaces:**
- Produces `MarkdownSourceRange(int Start, int Length)` for each rendered editable block.
- Produces `MarkdownRenderedBlock(TextElement Element, MarkdownSourceRange SourceRange)` for each rendered editable block.
- Produces `MarkdownTaskListMarker(int Start, int Length, bool IsChecked)` for each task-list marker.
- Produces `MarkdownRenderResult(FlowDocument Document, IReadOnlyList<MarkdownRenderedBlock> Blocks)`.
- Adds `MarkdownFlowDocumentRenderer.RenderWithSourceMap(string? markdown, Action<MarkdownTaskListMarker>? taskListToggled = null)`; keeps `Render(string? markdown)` for existing callers.
- A `MarkdownRenderedBlock` contains the WPF `TextElement` and its exact Markdown source range.

- [ ] **Step 1: Define source-map result types** in `src/DeskFlow/Services/MarkdownRenderResult.cs`, using Markdig source spans as .NET string offsets.
- [ ] **Step 2: Populate source ranges while rendering** in `MarkdownFlowDocumentRenderer.RenderWithSourceMap`; record top-level blocks and list items from their Markdig `SourceSpan`, validate ranges against the source length, and retain the current rendered appearance.
- [ ] **Step 3: Connect task-list controls to their source markers** so the callback reports only the clicked marker range and new checked value; keep controls inert when no callback is supplied.
- [ ] **Step 4: Build DeskFlow** with `dotnet build src/DeskFlow/DeskFlow.csproj --no-restore -p:UseAppHost=false -p:BaseOutputPath=bin/codex-verification/`; expected result is 0 errors.
- [ ] **Step 5: Commit only the renderer and result files** with subject `feat : Markdown 원문 위치와 체크박스 연결` and a body describing block source mapping and checkbox marker callbacks.

### Task 2: Single-area live editor and detail-panel persistence

**Files:**
- Create: `src/DeskFlow/Controls/MarkdownLiveEditor.xaml`
- Create: `src/DeskFlow/Controls/MarkdownLiveEditor.xaml.cs`
- Modify: `src/DeskFlow/Views/SelectedTaskDetailsPanel.xaml`
- Modify: `src/DeskFlow/Views/SelectedTaskDetailsPanel.xaml.cs`

**Interfaces:**
- `MarkdownLiveEditor.SetMarkdown(string? markdown)` loads a saved source value and sets the cancel/commit baseline without starting an edit.
- `MarkdownLiveEditor.Markdown` returns the current raw Markdown draft.
- `MarkdownLiveEditor.SaveMarkdownRequested` has type `Func<string, bool>?` and delegates persistence to the parent.
- `MarkdownLiveEditor.IsEditing` and `CommitPendingEdit()` let the parent preserve the existing pending-edit behavior; `CommitPendingEdit()` returns `false` when persistence fails.
- `MarkdownLiveEditor.CancelEdit()` restores its last committed Markdown source.
- `MarkdownLiveEditor.MarkdownLinkRequested` forwards rendered hyperlink navigation to the existing detail-panel handler.

- [ ] **Step 1: Create `MarkdownLiveEditor`** with the documented `Markdown`, `SetMarkdown`, `SaveMarkdownRequested`, `IsEditing`, `CommitPendingEdit()`, `CancelEdit()`, and `MarkdownLinkRequested` interface.
- [ ] **Step 2: Create one composed memo surface**; map a click to the corresponding source block, edit at that block's location, re-render the updated draft on each change, and restore the caret using its Markdown source offset. Keep all other blocks rendered in the same surface.
- [ ] **Step 3: Wire task-list clicks** to replace only the corresponding `[ ]` or `[x]` source marker, then call `SaveMarkdownRequested` immediately. If saving fails, retain the current draft.
- [ ] **Step 4: Implement editing commands** so Ctrl+Enter and focus loss call `SaveMarkdownRequested`, successful saves update the baseline, failed saves retain the draft, Escape restores the baseline, and HTML remains disabled.
- [ ] **Step 5: Replace the separate `TaskDetailBox` and `TaskDetailPreview`** in `SelectedTaskDetailsPanel.xaml`; use the existing `SaveRequested` callback to copy the selected `WorkItem`, update `Detail` and `ModifiedAt`, and preserve the current HTTP(S) link handler.
- [ ] **Step 6: Route `CommitPendingInlineField`, `CancelInlineField`, and task selection changes** through the control so pending Markdown is committed or canceled before switching fields or tasks.
- [ ] **Step 7: Build DeskFlow** with the command from Task 1, then run `git diff --check` and inspect the scoped diff; do not add or run automated tests.
- [ ] **Step 8: Commit only the Markdown editor and detail-panel files** with subject `feat : 상세 메모 Obsidian식 단일 영역 편집` and a body describing in-place rendering, interactive checkboxes, and Markdown persistence.
