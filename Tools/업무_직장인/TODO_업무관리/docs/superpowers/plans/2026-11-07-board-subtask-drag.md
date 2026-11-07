# Board Card-to-Subtask Drag Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let a board card dropped onto another card become that card's direct subtask while preserving empty-column status movement.

**Architecture:** Keep `WorkItem.ParentId` as the hierarchy source. The board distinguishes a card target from the empty column surface, validates moves against the complete work-item collection, and requests a parent change from `MainWindow`. `MainWindow` saves a candidate workspace before replacing the in-memory state so a failed save cannot leave an unsaved hierarchy change.

**Tech Stack:** .NET 8 WPF, C#, existing `WorkItemHierarchyService`, `JsonWorkspaceStore`.

**Spec:** [`docs/superpowers/specs/2026-11-07-label-hierarchy-markdown-upgrade-design.md`](../specs/2026-11-07-label-hierarchy-markdown-upgrade-design.md)

## Global Constraints

- Keep `TargetFramework` at `net8.0-windows` and use the existing WPF board.
- Keep `WorkItem.ParentId` as the persisted parent relation; do not add a schema or reorder cards.
- Dropping a card on a card changes only the dragged item's `ParentId` and `ModifiedAt`; its own fields and descendants remain intact.
- Dropping a draggable root card on an empty status-column area retains the current status-change behavior.
- Do not add or run automated tests; build the DeskFlow project and inspect the scoped diff.

## Review Focus

- A card cannot become its own parent or be moved beneath any descendant.
- Moving a parent with existing descendants preserves the entire descendant subtree.
- Dropping an item onto its current parent is a no-op and does not save.
- Child cards remain ineligible for empty-column status movement, matching the current stored/displayed status rules.
- A failed save leaves the original `ParentId`, selection, and displayed hierarchy intact.

---

### Task 1: Add hierarchy-move validation and card-target drop handling

**Files:**
- Modify: `src/DeskFlow/Services/WorkItemHierarchyService.cs`
- Modify: `src/DeskFlow/Views/BoardView.xaml`
- Modify: `src/DeskFlow/Views/BoardView.xaml.cs`
- Modify: `src/DeskFlow/Resources/Strings.resx`
- Modify: `src/DeskFlow/Resources/Strings.en.resx`

**Interfaces:**
- Add `WorkItemHierarchyService.CanReparent(IReadOnlyCollection<WorkItem> items, Guid itemId, Guid parentId) -> bool`.
- Add `BoardView.ParentChangeRequested` with type `Action<WorkItem, WorkItem>`; the arguments are the dragged item and target parent.
- Keep `BoardView.StatusChangeRequested` unchanged for empty-column drops.

- [ ] **Step 1: Implement `CanReparent`** using the full parent graph; return false for missing IDs, self-parenting, descendants, and the existing parent.
- [ ] **Step 2: Remove the root-only drag-source rejection** from `TaskList_PreviewMouseLeftButtonDown` while keeping expander controls excluded from dragging.
- [ ] **Step 3: Distinguish card and empty-area targets** in `TaskList_DragOver`. Allow a card target only when `CanReparent` succeeds; allow an empty-area target only for root cards whose status differs from that column.
- [ ] **Step 4: Route `TaskList_Drop`** to `ParentChangeRequested` for a valid card target and to the existing `StatusChangeRequested` for a valid root-to-empty-column drop. Reject all other drops.
- [ ] **Step 5: Add a localized card-drop hint and target feedback** in `BoardView.xaml` and both resource files; reset feedback on drag leave, drop, and invalid target.
- [ ] **Step 6: Build DeskFlow** with the command in Task 3 and run `git diff --check` for this task's files.

### Task 2: Persist parent changes through the existing workspace flow

**Files:**
- Modify: `src/DeskFlow/MainWindow.xaml.cs`
- Modify: `src/DeskFlow/Views/BoardView.xaml.cs`

**Interfaces:**
- Subscribe to `BoardView.ParentChangeRequested` in `MainWindow.AddView`.
- Add `BoardParentChangeRequested(ITaskView source, WorkItem item, WorkItem parent)` to reject inactive views and management mode.
- Add a parent-move handler that validates a copied candidate workspace, updates only the moved item's `ParentId` and `ModifiedAt`, calls `_store.Save(candidate)`, then replaces `_workspace` and refreshes views only on success.

- [ ] **Step 1: Wire the board event** alongside the existing status-change and quick-add events in `AddView`.
- [ ] **Step 2: Add active-view and management guards** to the board parent-change callback.
- [ ] **Step 3: Persist against a candidate workspace** and show the existing localized save-error message on failure without mutating the live workspace.
- [ ] **Step 4: Refresh the selected item and board tree** after a successful save while preserving the moved item's identity.
- [ ] **Step 5: Create `docs/features/board-card-subtask-drag.md`** documenting valid targets, cycle rejection, subtree preservation, persistence, and empty-column status movement.
- [ ] **Step 6: Build DeskFlow** with the command in Task 3 and run `git diff --check` for this task's files.

### Task 3: Verify the board hierarchy-drop change

**Files:**
- Modify: all files listed in Tasks 1 and 2.

- [ ] **Step 1: Build DeskFlow** from `Tools/업무_직장인/TODO_업무관리`:

```powershell
dotnet build src/DeskFlow/DeskFlow.csproj --no-restore -p:UseAppHost=false -p:BaseOutputPath=bin/codex-verification/
```

Expected: build succeeds with zero errors.

- [ ] **Step 2: Run `git diff --check`** and inspect only hierarchy, board, persistence, resource, and feature-document changes.
- [ ] **Step 3: Capture `docs/releases/images/board-subtask-drag.png`** for the combined release note using the repository's `@Computer-Use` requirement; use synthetic data and do not retain user data.
- [ ] **Step 4: Stage only the board hierarchy, persistence, resource, feature-note, and screenshot files**, then commit with `feat : 보드 카드 하위 업무 드롭`.
