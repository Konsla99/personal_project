# User-Defined Label Memo App Implementation Plan

> **For agentic workers:** Follow this plan task by task. Commit each completed task with only its listed files.

**Goal:** Build a Korean Android app where users define arbitrary label types and their fields, store searchable cards and memos under each label, and receive an installable debug APK.

**Architecture:** Use one Android application module. Keep Room persistence and transactions in `data/`, user flows in `ui/` grouped by labels and cards, and app-wide navigation/state in a small root composable and ViewModel. Store all user data in Room under app-private internal storage and disable cloud/device-transfer backup.

**Tech Stack:** Kotlin 2.4.21, Jetpack Compose Material 3, Activity Compose 1.13.0, Room 2.8.5 with KSP 2.3.6, Android Gradle Plugin 9.5.2, Gradle 9.6.0, JDK 17.

**Spec:** `Tools/APP/memo/docs/design.md`

## Global Constraints

- The user creates every label name and every field name; the app ships with no preset label or field.
- During label creation the user enters the number of information fields and names each one; editing a saved label lets the user add, rename, reorder, or delete any field.
- A card title is required and separate from the user-defined fields of its label.
- Adding, renaming, reordering, or deleting any chosen field applies to the shared schema for that label; deleting a field also removes its values from all cards under that label after confirmation.
- Deleting a label removes its cards, field values, and memos; deleting a card removes its values and memos; confirm destructive actions.
- Search and sort labels by name; search cards by title, field name/value, and memo title/body; detail swipes stay within the selected label's current card ordering.
- Keep all records in Room in app-private internal storage, disable backup/restore for cloud and device transfer, and create no external backup file.
- Minimum Android version is API 23. Produce a debug-signed APK at `Tools/APP/memo/outputs/PeopleNotes.apk`.
- Keep source, project guidance, design, implementation plan, UI mockup, and APK under `Tools/APP/memo`.

## Review Focus

- Blank or whitespace-only label, field, card, and memo titles: reject saving and keep the editor open.
- Add, rename, reorder, and delete a middle field after cards already exist: preserve remaining field identities and values; remove only the deleted field's values after confirmation.
- Search text containing Korean, quotes, `%`, `_`, or whitespace: match literal text and keep filtering predictable.
- Delete the currently viewed card or label: return to a valid screen without a stale detail or pager index.
- Empty database and empty search results: show actionable empty states and no seeded example labels.

---

### Task 1: Relocate the approved design and capture the implementation plan

**Files:**
- Move: `docs/superpowers/specs/2026-11-21-people-notes-android-design.md` to `Tools/APP/memo/docs/design.md`
- Create: `Tools/APP/memo/docs/ui-mockup.html`
- Create: `Tools/APP/memo/docs/implementation-plan.md`

**Interfaces:**
- Produces: the agreed behavior and UI reference used by every later task.

- [x] Move the design and copy the approved UI mockup into the app folder.
- [x] Update the design's status and mockup link to reflect the user's implementation request.
- [x] Review the plan against every design requirement and commit the docs as `docs: 라벨 메모 설계와 UI 예시를 앱 폴더로 이동`.

### Task 2: Add app-local instructions and the minimal Android project skeleton

**Files:**
- Create: `Tools/APP/memo/AGENTS.md`
- Create: `Tools/APP/memo/README.md`
- Create: `Tools/APP/memo/.gitignore`
- Create: `Tools/APP/memo/gradle.properties`
- Create: `Tools/APP/memo/settings.gradle.kts`
- Create: `Tools/APP/memo/build.gradle.kts`
- Create: `Tools/APP/memo/gradle/libs.versions.toml`
- Create: `Tools/APP/memo/gradle/wrapper/gradle-wrapper.properties` and wrapper scripts/JAR
- Create: `Tools/APP/memo/app/build.gradle.kts`
- Create: `Tools/APP/memo/app/src/main/AndroidManifest.xml`
- Create: `Tools/APP/memo/app/src/main/res/xml/backup_rules.xml`
- Create: `Tools/APP/memo/app/src/main/res/xml/data_extraction_rules.xml`
- Create: `Tools/APP/memo/app/src/main/res/values/strings.xml` and `styles.xml`
- Create: `Tools/APP/memo/app/src/main/java/com/vtoree/memo/MainActivity.kt`
- Create: `Tools/APP/memo/app/src/main/java/com/vtoree/memo/ui/theme/MemoTheme.kt`

**Interfaces:**
- Produces: package `com.vtoree.memo`, Compose application entry point/theme, backup exclusions, and documented file/commit boundaries for later tasks. `MemoDatabase` is produced in Task 3 with the persistence layer.

- [x] Write `AGENTS.md` with the minimum architecture, small scoped commit rules, build command, and app-specific invariants.
- [x] Configure AGP 9.5.2, Gradle 9.6.0, Kotlin 2.4.21, Compose BOM 2026.09.00, Activity Compose 1.13.0, Lifecycle 2.11.1, Room 2.8.5/KSP 2.3.6, JDK 17, `compileSdk 37`, `targetSdk 36`, and `minSdk 23`. Use the documented AGP 9 opt-out flags for built-in Kotlin/new DSL while the versioned Kotlin Android and Compose compiler plugins are paired; these flags require migration before AGP 10.
- [x] Configure Room data files to remain in internal app storage; turn off app backup and exclude app data from legacy backup, cloud backup, and device transfer.
- [x] Build the app project with `.\gradlew.bat :app:assembleDebug`; expect `BUILD SUCCESSFUL`.
- [x] Commit only the project skeleton and instructions as `chore: Android 앱 기본 프로젝트와 개발 지침 구성`.

### Task 3: Implement persistent label schemas, cards, values, and memos

**Files:**
- Create: `app/src/main/java/com/vtoree/memo/data/MemoEntities.kt`
- Create: `app/src/main/java/com/vtoree/memo/data/MemoDao.kt`
- Create: `app/src/main/java/com/vtoree/memo/data/MemoDatabase.kt`
- Create: `app/src/main/java/com/vtoree/memo/data/MemoRepository.kt`

**Interfaces:**
- Consumes: application package and dependency versions from Task 2.
- Produces: `LabelType`, `LabelField`, `DataCard`, `FieldValue`, `DetailMemo` Room records; flows for label/card/detail views; transactional label/schema/card/memo CRUD methods.

- [x] Define stable IDs and foreign keys with cascade deletion for label → cards/fields and card/field → values/memos.
- [x] Implement transactions for schema edits, card creation/value initialization, card edits, and destructive deletes.
- [x] Expose ordered snapshots needed by label home and card detail, with card search fields available to the UI layer.
- [x] Build with `.\gradlew.bat :app:assembleDebug`; expect `BUILD SUCCESSFUL`.
- [x] Commit only the persistence layer as `feat: Room 기반 로컬 데이터 저장소 구현`.

### Task 4: Implement label home and user-defined schema editing

**Files:**
- Create: `app/src/main/java/com/vtoree/memo/ui/MemoViewModel.kt`
- Create: `app/src/main/java/com/vtoree/memo/ui/MemoApp.kt`
- Create: `app/src/main/java/com/vtoree/memo/ui/labels/LabelHomeScreen.kt` (includes the label editor dialog)
- Modify: `app/src/main/java/com/vtoree/memo/MainActivity.kt`

**Interfaces:**
- Consumes: repository flows and CRUD operations from Task 3.
- Produces: first screen with only user-created labels, name search/sort, create/edit/delete label, and a schema editor that adds, renames, reorders, and deletes arbitrary fields.

- [x] Render the empty state without sample labels and show each label's card count and field names.
- [x] On label creation, accept an explicit field count and render that many field-name inputs; keep the count synchronized as the user adds or removes rows.
- [x] Validate nonempty label/field names; keep stable field IDs when editing an existing schema.
- [x] Confirm removal of saved fields and labels, including the affected card data scope.
- [x] Build with `.\gradlew.bat :app:assembleDebug`; expect `BUILD SUCCESSFUL`.
- [x] Commit only label flow UI/state as `feat: 사용자 정의 라벨과 정보 항목 관리 구현`.

### Task 5: Implement label cards, editable detail, memos, and swipe navigation

**Files:**
- Create: `app/src/main/java/com/vtoree/memo/ui/cards/CardListScreen.kt`
- Create: `app/src/main/java/com/vtoree/memo/ui/cards/CardEditorDialog.kt`
- Create: `app/src/main/java/com/vtoree/memo/ui/cards/CardDetailScreen.kt`
- Create: `app/src/main/java/com/vtoree/memo/ui/cards/MemoEditorDialog.kt`
- Modify: `app/src/main/java/com/vtoree/memo/ui/MemoViewModel.kt`
- Modify: `app/src/main/java/com/vtoree/memo/ui/MemoApp.kt`

**Interfaces:**
- Consumes: label schema and repository contracts from Tasks 3–4.
- Produces: label-scoped card list/search; card add/edit/delete; editable title and all label fields; multiple titled body memos with CRUD; same-label horizontal pager and back-to-list behavior.

- [x] Keep list ordering title-ascending and filter by literal card title, field name/value, memo title/body.
- [x] Initialize new card values for the current label schema and retain blank values for newly added fields.
- [x] Confirm card and memo deletion and handle the currently selected card disappearing without a stale page.
- [x] Build with `.\gradlew.bat :app:assembleDebug`; expect `BUILD SUCCESSFUL`.
- [x] Commit only card/memo flow UI/state as `feat: 라벨별 카드 검색과 상세 메모 기능 구현`.

### Task 6: Package and inspect the installable APK

**Files:**
- Create: `Tools/APP/memo/outputs/PeopleNotes.apk`
- Modify: `Tools/APP/memo/README.md`
- Modify: `Tools/APP/memo/docs/design.md` only if implementation decisions materially differ from the approved design.

**Interfaces:**
- Consumes: complete Android app from Tasks 2–5.
- Produces: debug APK and concise local build/install instructions.

- [x] Run `.\gradlew.bat :app:assembleDebug` and copy `app/build/outputs/apk/debug/app-debug.apk` to `outputs/PeopleNotes.apk`.
- [x] Inspect the APK archive and package metadata; confirm nonzero file size, package `com.vtoree.memo`, min API 23, and backup exclusion resources.
- [x] Review the final changed files and `git diff --check`.
- [x] Commit the deliverable and README as `build: 디버그 APK 생성과 설치 정보 기록`.

## 후속 화면 개선 계획

- 2026-11-23 사용자 피드백에 따른 라벨 색상·카드 그리드·정보/메모 가독성·목록 복귀 안내 개선은 [`docs/superpowers/plans/2026-11-23-label-card-visual-plan.md`](superpowers/plans/2026-11-23-label-card-visual-plan.md)에서 별도로 추적한다.
- 색상 저장은 기존 Room 데이터베이스를 보존하는 마이그레이션을 포함하며, 구현 설계는 [`docs/superpowers/specs/2026-11-23-label-card-visual-design.md`](superpowers/specs/2026-11-23-label-card-visual-design.md)에 기록했다.

### 2026-11-23 구현 결과

- 사용자 피드백을 반영해 라벨 색상, 목록·그리드 보기, 정보·메모 가독성, 카드 목록 복귀 안내를 구현했다.
- 최신 디버그 APK는 `outputs/PeopleNotes.apk`에 있으며, 패키지 ID와 min/target API, 백업 제외 설정 및 서명을 확인했다.
- APK 빌드와 메타데이터 검증을 완료했다. 에뮬레이터에서의 화면 조작 확인과 자동화 테스트는 실행하지 않았다.

### 2026-11-23 추가 화면 피드백 반영

- 카드 제목을 크게 하고 정보 42%·메모 58%의 좌우 패널 템플릿으로 바꿨다. 카드 상세도 넓은 화면에서 정보와 메모 그룹을 좌우로, 좁은 화면에서 세로로 표시한다.
- 라벨 항목의 위·아래·삭제 버튼은 입력란 오른쪽에 나란히 배치했다. 새 카드 생성 대화상자에서 입력한 선택 메모는 카드·정보 값과 함께 Room 트랜잭션으로 저장한다.
- 최신 디버그 APK를 `outputs/PeopleNotes.apk`로 갱신했다. 패키지·API·백업 제외 설정·서명을 확인했고, 자동화 테스트와 에뮬레이터 화면 조작은 실행하지 않았다.

## Plan Self-Review

- **Coverage:** Covers arbitrary label kinds and per-label fields, CRUD/cascades, label and card search, label sorting, card detail memos, horizontal navigation/back, internal storage/uninstall behavior, source docs, project architecture, and APK.
- **Interfaces:** Repository returns typed label/card/detail flows; ViewModel coordinates route state and UI actions; screens remain grouped by feature.
- **Review focus:** The five input cases above are owned by Tasks 3–5 and inspected during implementation; no sample data is created.
- **Proportion:** The plan fixes file boundaries, behavior ownership, dependency versions, build command, and commit scopes without prescribing component implementation details.
