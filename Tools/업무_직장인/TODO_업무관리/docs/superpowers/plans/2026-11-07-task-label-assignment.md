# Explicit Task Label Assignment Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Assign an existing label to a work item only after choosing it and pressing the separate `라벨 추가` button.

**Architecture:** Keep `WorkspaceData.Labels` as the label catalog and `WorkItem.Labels` as saved names. Replace free-text assignment in both the full editor and details panel with a catalog picker, explicit add action, and per-item relation removal. Preserve unknown legacy names and the existing global label management CRUD.

**Tech Stack:** .NET 8 WPF, C#, `ObservableCollection<T>`, existing Korean/English resource files.

**Spec:** [`docs/superpowers/specs/2026-11-07-label-hierarchy-markdown-upgrade-design.md`](../specs/2026-11-07-label-hierarchy-markdown-upgrade-design.md)

## Global Constraints

- Keep `TargetFramework` at `net8.0-windows`.
- Do not change the workspace JSON format or replace `WorkItem.Labels` string values.
- Keep global label name/color editing and label deletion in the existing Management screen.
- Add Korean and English strings in `Resources/Strings.resx` and `Resources/Strings.en.resx`.
- Do not add or run automated tests; build the DeskFlow project and inspect the scoped diff.

## Review Focus

- An empty catalog leaves `라벨 추가` unavailable and explains where labels are managed.
- Adding an already attached label cannot create a duplicate.
- A legacy work item with a name absent from `WorkspaceData.Labels` retains that name until the user removes it.
- A failed detail-panel save leaves the original assignment and picker state recoverable.
- English and Korean controls both expose the explicit add action and a distinguishable per-item unlink action.

---

### Task 1: Replace free-text assignment in the work-item editor

**Files:**
- Modify: `src/DeskFlow/Views/WorkItemEditorWindow.xaml`
- Modify: `src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs`
- Modify: `src/DeskFlow/Resources/Strings.resx`
- Modify: `src/DeskFlow/Resources/Strings.en.resx`

**Interfaces:**
- The editor consumes `_draftWorkspace.Labels` and `Result.Labels`.
- The editor keeps the selected labels in an editor-local `ObservableCollection<TaskLabel>`; adding/removing labels changes only the dialog draft.
- `SaveButton_Click` writes the selected names to `Result.Labels`, retaining unknown legacy names until explicitly unlinked.

- [ ] **Step 1: Replace `LabelsBox` in XAML** with the selected-label chip list, catalog `ComboBox`, and a separate `라벨 추가` button. Give each chip its own unlink control.
- [ ] **Step 2: Initialize label selection** from `Result.Labels`; resolve catalog entries by case-insensitive name and create display-only default-color entries for legacy names missing from the catalog.
- [ ] **Step 3: Implement explicit add and unlink handlers**. The add handler requires a selected catalog entry, rejects duplicate names case-insensitively, and resets the picker only after adding. The unlink handler removes only that work-item relation.
- [ ] **Step 4: Save the selected names** from the chip collection into `Result.Labels`; remove all reads from the old comma-separated text box.
- [ ] **Step 5: Add any new localized picker, empty-state, and unlink strings** to both resource files while reusing the existing `L_라벨_추가` string.
- [ ] **Step 6: Build DeskFlow** with the command in Task 3 and run `git diff --check` for this task's files.

### Task 2: Use the same assignment flow in the selected-task details panel

**Files:**
- Modify: `src/DeskFlow/Views/SelectedTaskDetailsPanel.xaml`
- Modify: `src/DeskFlow/Views/SelectedTaskDetailsPanel.xaml.cs`
- Modify: `src/DeskFlow/MainWindow.xaml.cs`
- Modify: `src/DeskFlow/Resources/Strings.resx`
- Modify: `src/DeskFlow/Resources/Strings.en.resx`

**Interfaces:**
- Extend `SelectedTaskDetailsPanel.SetTask` with `IReadOnlyCollection<TaskLabel> labels` after `workTypes`.
- `MainWindow.RefreshContextPanel` passes `_workspace.Labels` for both selected and null-task calls.
- Detail-panel add/unlink copies `_task`, updates `Labels` and `ModifiedAt`, then calls the existing `SaveRequested` callback. The displayed item changes only after a successful save.

- [ ] **Step 1: Pass the catalog to the detail panel** by extending `SetTask` and updating every call in `MainWindow.RefreshContextPanel`.
- [ ] **Step 2: Replace the labels edit/text/save controls** with a catalog picker and independent add button; render each connected label as a colored chip with a relation-unlink control.
- [ ] **Step 3: Implement add and unlink persistence** through `SaveRequested`, preserving the draft and current label display if saving fails.
- [ ] **Step 4: Remove only the `labels` cases** from `EditSectionButton_Click`, `SaveSectionButton_Click`, and `ApplyEditingState`; keep phase and reference editing unchanged.
- [ ] **Step 5: Update `TaskDetailsPanel.SetTask` localization refresh** and button enabled states for an empty catalog, no selection, and duplicate selection.
- [ ] **Step 6: Create `docs/features/task-label-assignment.md`** documenting catalog selection, explicit add, relation unlink, legacy-name handling, and save boundaries.
- [ ] **Step 7: Build DeskFlow** with the command in Task 3 and run `git diff --check` for this task's files.

### Task 3: Verify the combined label-assignment change

**Files:**
- Modify: all files listed in Tasks 1 and 2.

- [ ] **Step 1: Build DeskFlow** from `Tools/업무_직장인/TODO_업무관리`:

```powershell
dotnet build src/DeskFlow/DeskFlow.csproj --no-restore -p:UseAppHost=false -p:BaseOutputPath=bin/codex-verification/
```

Expected: build succeeds with zero errors.

- [ ] **Step 2: Run `git diff --check`** and inspect only the label-assignment source, resource, and feature-document changes.
- [ ] **Step 3: Capture `docs/releases/images/task-label-assignment.png`** for the combined release note using the repository's `@Computer-Use` requirement; use synthetic data and do not retain user data.
- [ ] **Step 4: Stage only the label-assignment source, resource, feature-note, and screenshot files**, then commit with `feat : 업무 라벨 명시적 연결`.
