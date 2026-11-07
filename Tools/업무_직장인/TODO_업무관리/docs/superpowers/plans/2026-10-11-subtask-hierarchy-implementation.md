# 하위 업무 편집 및 계층 표시 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` or `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 기존 업무 편집 창에서 하위 업무를 관리하고, 저장된 전역 깊이와 카드별 펼침을 모든 기본 뷰와 사용자 탭에 적용한다.

**Architecture:** `WorkspaceData`에 루트만을 기본으로 하는 전역 깊이를 저장하고, 공통 계층 서비스가 부모 관계·필터·깊이를 반영한 뷰별 투영을 만든다. 편집 창은 하위 업무 변경을 임시 작업본으로 모아 상위 업무 저장 시 워크스페이스 복사본에 한 번에 반영한다. 목록·대시보드·보드는 업무별 상태와 펼침을 유지하고, 캘린더는 깊이에 포함된 항목을 독립 일정으로 표시한다.

**Tech Stack:** .NET 8 WPF, C#, `System.Text.Json`; 새로운 외부 패키지 없이 구현한다.

**Spec:** `docs/superpowers/specs/2026-10-11-subtask-hierarchy-design.md`

**Base project spec:** `docs/superpowers/specs/2026-10-08-deskflow-design.md`

## Global Constraints

- 유료 API, 계정, 서버, 클라우드 동기화는 사용하지 않는다.
- 현재 개발 PC에 설치된 .NET 8 WPF 도구체인을 사용해 빌드 가능한 MVP를 만든다. .NET 8 지원은 2026-11-10에 끝나므로 Store 제출 전 지원 중인 LTS로 업그레이드한다.
- 프로젝트의 구현 의존성은 .NET/WPF 기본 기능으로 제한하고, 유료 SDK·API 및 외부 서버 의존성을 추가하지 않는다.
- 각 구현 단계가 완료되면 `dotnet build DeskFlow.sln`을 실행하고 해당 기능 파일만 커밋한다.
- 자동화 테스트를 추가하거나 실행하지 않는다. 변경 diff와 수동 인수 확인으로 검토한다.
- 사용자가 지정한 현재 워크스페이스 브랜치 `WinApp/AdvancedTODO`에서 작업한다.

## Review Focus

- 새 JSON 속성이 없는 기존 데이터: 표시 단계가 `0`으로 유지되는지 Task 1에서 기존 데이터 호환 동작을 검토한다.
- 부모가 없는 업무와 순환 `ParentId`: 표시상 루트로 안전하게 드러나고 저장된 관계가 유지되는지 Task 1에서 알고리즘과 변경 diff를 검토한다.
- 부모는 필터에서 제외되고 자식은 포함되는 경우: 깊이 범위 내 자식이 최상위로 올라오는지 Task 3에서 상태·유형 필터 조합으로 수동 확인한다.
- 부모와 상태가 다른 하위 업무: 보드에서 하위 업무가 자기 상태 열에 남고 부모 접기 상태가 그 하위 표시를 제어하는지 Task 4에서 수동 확인한다.
- 중첩 편집 중 취소 또는 저장 실패: 상위와 하위 변경이 부분 적용되지 않는지 Task 2에서 저장·취소 흐름과 후보 워크스페이스 커밋을 수동 확인한다.

---

### Task 1: 전역 깊이 데이터와 안전한 계층 구성

**Files:**
- Modify: `src/DeskFlow/Models/WorkspaceData.cs`
- Modify: `src/DeskFlow/Views/TaskListView.xaml.cs`
- Create: `src/DeskFlow/Services/WorkItemHierarchyService.cs`

**Interfaces:**
- Produces: `WorkspaceData.SubtaskDisplayDepth` (`int`), 허용 값 `0`, `1`, `2`, `-1`; `NormalizeSubtaskDisplayDepth()`는 그 외 값을 `0`으로 바꾼다.
- Produces: `WorkItemHierarchyService.RebuildChildren(IReadOnlyCollection<WorkItem> items) -> IReadOnlyList<WorkItem>`는 모든 `Children`을 초기화하고 표시 가능한 루트 목록을 반환한다. `ParentId`가 없거나 누락되면 해당 업무를 루트로 두며, 순환 집합의 내부 연결을 화면 구성에서 모두 생략해 순환 항목을 루트로 표시하고 저장된 `ParentId`는 바꾸지 않는다.
- Consumes: 현재 `TaskListView.SetItems`의 중복 ID 선택 및 기한/제목 정렬 동작.

- [ ] `WorkspaceData`에 `SubtaskDisplayDepth = 0` 속성과 정규화 메서드를 추가하고, 워크스페이스 초기화 경로에서 정규화한다. JSON에 속성이 없으면 속성 초기값이 적용되도록 둔다.
- [ ] `WorkItemHierarchyService.RebuildChildren`를 구현한다. 먼저 ID별 업무를 구성하고 기존 자식 컬렉션을 비운 뒤, 누락 부모와 순환 집합 내부 연결을 제외한다. 제외한 관계의 `ParentId` 값은 수정하지 않는다. 반환 루트와 자식 모두 기존 기한·제목 정렬을 유지한다.
- [ ] `TaskListView.SetItems`에서 로컬 `WouldCreateCycle` 및 재구성 코드를 제거하고 공통 서비스 결과를 사용한다.
- [ ] 프로젝트 폴더에서 `dotnet build DeskFlow.sln`을 실행한다. 빌드 성공과 고아/순환 연결을 부모 ID 변경 없이 루트로 표시하는 코드를 확인한다.
- [ ] 다음 파일만 스테이징하고 커밋한다: `WorkspaceData.cs`, `TaskListView.xaml.cs`, `WorkItemHierarchyService.cs`.

```text
feat : 하위 업무 계층 구성 공통화
body :
- 전역 하위 업무 표시 깊이 기본값과 범위 정규화 추가
- 목록의 계층 구성 로직을 공통 서비스로 이동
- 고아·순환 부모 관계를 안전하게 표시
```

### Task 2: 하위 업무 편집과 원자적 임시 저장

**Files:**
- Modify: `src/DeskFlow/Models/WorkItem.cs`
- Modify: `src/DeskFlow/Models/WorkspaceData.cs`
- Modify: `src/DeskFlow/Views/WorkItemEditorWindow.xaml`
- Modify: `src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs`
- Modify: `src/DeskFlow/Views/ManagementView.xaml.cs`
- Modify: `src/DeskFlow/MainWindow.xaml.cs`

**Interfaces:**
- Produces: `WorkItemEditorWindow.SubtaskChanges : IReadOnlyCollection<WorkItem>` contains all newly added or modified descendants staged in the editor session; `Result` remains the edited primary `WorkItem`.
- Produces: `WorkItemEditorWindow(WorkspaceData workspace, WorkItem? item = null, Guid? fixedParentId = null)`; `fixedParentId` is supplied only for the add-child path and disables parent selection for that new child.
- Produces: `WorkspaceData.Copy() -> WorkspaceData` deep-copies persisted fields, including `SubtaskDisplayDepth`, all work items, taxonomies, statuses, and view tabs.
- Produces: `MainWindow.TryCommitWorkItem(WorkItem item, IReadOnlyCollection<WorkItem> subtaskChanges, bool isNew) -> bool` applies edits to a workspace copy and writes it with `_store.Save`; only after success does it swap the task/type/label collections into the existing `_workspace`, preserving `ViewTab` references held by `_views`.
- Consumes: current `WorkItem.Copy()`, `WorkItemEditorWindow.Result`, and explicit main-window `선택 업무 수정` action.

- [ ] Add a direct-child list and `하위 업무 추가` / `하위 업무 수정` buttons to `WorkItemEditorWindow.xaml`; selection alone must not open an editor.
- [ ] In `WorkItemEditorWindow`, keep a copied workspace draft and a changed-item map keyed by `Guid`. Open the existing full editor for a selected child; open the same editor for additions with the current item fixed as `ParentId`. Only the add path fixes the parent; editing an existing child retains the normal parent selector and cycle prevention. Merge accepted nested editor results into the draft map; discard them when the outer editor is cancelled.
- [ ] Expose `SubtaskChanges` when the top-level editor is accepted. Preserve every descendant row while copying the flat work-item collection and keep new-child parent IDs fixed to the owning task.
- [ ] Add `WorkspaceData.Copy()` and switch `ManagementView.CopyWorkspace` to it so the global depth and every persisted field survive draft copies.
- [ ] Route new/edit task acceptance through `TryCommitWorkItem`. Build a candidate workspace, upsert the main item and staged descendants, merge new type/labels from all changed items into the candidate, save the candidate, and only then swap task/type/label collections into the existing `_workspace` and refresh views. Keep its saved-view collection references intact. A failed save leaves the live workspace unchanged.
- [ ] Preserve the existing parent deletion rule: deleting a parent detaches its direct children to roots.
- [ ] Build `DeskFlow.sln`; manually inspect add-child, edit-child, nested-child, cancel, and commit paths, including that only an explicit edit action opens an editor.
- [ ] Commit only the files in this task as `feat : 업무 편집 창에서 하위 업무 관리` with a Korean body describing staged descendants and atomic save/cancel behavior.

### Task 3: 전역 단계 설정과 목록·대시보드 투영

**Files:**
- Create: `src/DeskFlow/Models/WorkItemViewNode.cs`
- Modify: `src/DeskFlow/Services/WorkItemHierarchyService.cs`
- Modify: `src/DeskFlow/MainWindow.xaml`
- Modify: `src/DeskFlow/MainWindow.xaml.cs`
- Modify: `src/DeskFlow/Views/ITaskView.cs`
- Modify: `src/DeskFlow/Views/TaskListView.xaml`, `src/DeskFlow/Views/TaskListView.xaml.cs`
- Modify: `src/DeskFlow/Views/DashboardView.xaml`, `src/DeskFlow/Views/DashboardView.xaml.cs`
- Modify: `src/DeskFlow/Views/BoardView.xaml.cs`, `src/DeskFlow/Views/CalendarView.xaml.cs`

**Interfaces:**
- Produces: `WorkItemViewNode` with `WorkItem Item`, visual `int Depth`, `IReadOnlyList<WorkItemViewNode> Children`, and two-way `bool IsExpanded` state.
- Produces: `WorkItemHierarchyService.GetDepthEligibleItems(IReadOnlyCollection<WorkItem> allItems, IReadOnlyCollection<WorkItem> filteredItems, int maxDepth) -> IReadOnlyList<WorkItem>` and `BuildViewTree(IReadOnlyCollection<WorkItem> allItems, IReadOnlyCollection<WorkItem> filteredItems, int maxDepth, IReadOnlySet<Guid> expandedIds) -> IReadOnlyList<WorkItemViewNode>`; eligibility uses stored ancestry depth, while node `Depth` is relative to its projected tree. A matching descendant whose parent is filtered out becomes a root. At depth `0`, direct children are available in the root node for its expander but remain collapsed.
- Produces: `ITaskView.SetItems(IReadOnlyCollection<WorkItem> allItems, IReadOnlyCollection<WorkItem> filteredItems, IReadOnlyList<TaskStatusDefinition> statuses, int displayDepth)` plus a per-view `IReadOnlySet<Guid> ExpandedItemIds`.

- [ ] Extend the hierarchy service to build independent view nodes from the full workspace plus one tab’s filtered items. Do not mutate shared `WorkItem.Children` for view-specific filters or expansion state.
- [ ] Add a styled `하위 업무 단계` combo to the global filter bar with tags `0`, `1`, `2`, `-1` and labels `루트만`, `하위 1단계`, `하위 2단계`, `전체`. Initialize from workspace data; on selection, persist the value and refresh every view. The value remains global even for tabs with saved filters.
- [ ] Update `RefreshViews` and `ITaskView.SetItems` to pass all workspace items, the tab’s existing filtered items, statuses, and global depth. Rebuild persisted `WorkItem.Children` once from the full workspace before view projections so parent progress remains correct.
- [ ] Update `TaskListView` to bind hierarchical nodes, retain expansion by work-item ID within the current session, preserve due-date sorting, and return the selected node’s `WorkItem`.
- [ ] Update `DashboardView` to calculate due counts from depth-eligible filtered items, choose the eight most recently modified eligible tasks, then render that set as expandable hierarchy cards. Promote a recent child to the top when its parent is outside the recent set. Keep dashboard selection mapped to the node’s `WorkItem`.
- [ ] Update `BoardView` and `CalendarView` to accept the common `ITaskView` input and initially display the flat depth-eligible work-item projection; Task 4 adds board branch expansion and calendar ancestry context.
- [ ] Build `DeskFlow.sln`; manually confirm all four depth choices persist after restart, root-only can reveal a direct child by card expansion, and a filtered child is promoted when its parent is excluded.
- [ ] Commit only Task 3 files as `feat : 전역 하위 업무 단계와 목록·대시보드 표시 추가` with a Korean body naming the depth choices, filtering, and per-card expansion.

### Task 4: 보드와 캘린더 계층 표시

**Files:**
- Modify: `src/DeskFlow/Views/BoardView.xaml`, `src/DeskFlow/Views/BoardView.xaml.cs`
- Modify: `src/DeskFlow/Views/CalendarView.xaml.cs`
- Modify: `src/DeskFlow/Views/CalendarOccurrence.cs`
- Modify: `src/DeskFlow/Views/CalendarRangeLayout.cs`

**Interfaces:**
- Consumes: Task 3 `WorkItemViewNode`, `WorkItemHierarchyService.BuildViewTree`, `ITaskView.SetItems`, and global depth.
- Produces: `WorkItemHierarchyService.FlattenExpandedTree(IReadOnlyList<WorkItemViewNode> roots) -> IReadOnlyList<WorkItemViewNode>` for board rendering; board cards flatten only along expanded ancestor branches while retaining each task’s own status column. `GetParentPath(Guid itemId, IReadOnlyCollection<WorkItem> allItems) -> string` returns a cycle-safe parent title path. Calendar occurrences include each depth-eligible task separately and that path for child identification.
- Produces: `CalendarRangeLayout.BuildWeek(DateTime monday, IReadOnlyList<WorkItem> items, IReadOnlyDictionary<Guid, string> parentPaths) -> IReadOnlyList<CalendarOccurrence>` and `CalendarOccurrence.ParentPath`.

- [ ] Render board items from the hierarchical projection. Add an explicit per-card expander, store expansion by task ID, and include the expanded descendants in their own status columns. Keep drag-to-change-status behavior attached to the actual `WorkItem` and hide every descendant under a collapsed ancestor across columns.
- [ ] Keep board selection mapped to `WorkItemViewNode.Item`; ensure expanding, selecting, and dragging a card have separate handlers and semantics.
- [ ] Pass calendar the filtered, depth-eligible flat work-item set without board/list expansion state. Extend calendar occurrence display and tooltip with the safe parent path so a child date bar can be identified independently.
- [ ] Build `DeskFlow.sln`; manually verify a child with a different status appears in its own column and is hidden by a collapsed parent, and that calendar displays root/child bars at the selected depth without an expander.
- [ ] Commit only Task 4 files as `feat : 보드와 캘린더에 하위 업무 표시` with a Korean body describing status-column preservation and calendar child bars.

## 완료 후 확인

- `git status --short`에서 이 기능 작업이 남은 파일이나 임시 변경 없이 정리되었는지 확인한다. 사용자의 기존 무관한 변경은 건드리지 않는다.
- 각 구현 커밋이 해당 작업 파일만 포함하는지 `git show --stat --oneline HEAD`로 확인한다.
- 최종 `dotnet build DeskFlow.sln` 성공을 확인하고 수동 인수 항목의 결과를 사용자에게 보고한다.
