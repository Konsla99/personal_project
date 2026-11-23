# 라벨 카드 시각 개선 구현 계획

> **For agentic workers:** 앱의 기존 `AGENTS.md` 커밋 경계를 지키며 아래 작업을 순서대로 수행한다.

**Goal:** 라벨별 색상·카드 그리드·정보 가독성·메모 카드 표현·명확한 목록 복귀 버튼을 제공한다.

**Architecture:** Room의 라벨 행에 색상을 저장하고 기존 데이터베이스를 마이그레이션한다. 카드 목록과 상세 화면은 같은 라벨 색상 값을 받아 표시하며, 목록 보기 상태는 ViewModel이 보관해 상세 화면을 다녀와도 유지한다.

**Tech Stack:** Kotlin, Jetpack Compose Material 3, Room, 기존 Gradle 설정. 새 의존성은 추가하지 않는다.

**Spec:** `docs/superpowers/specs/2026-11-23-label-card-visual-design.md`

## 제약

- 기본 라벨·기본 정보 항목은 만들지 않는다.
- 색상은 라벨 단위로 저장하고 같은 라벨의 모든 카드·메모에 공통 적용한다.
- 기존 Room 1 데이터와 사용자 입력은 마이그레이션 후 보존한다.
- 사용자 제공 APK는 삭제하거나 덮어쓰지 않고 새 빌드 결과로 교체한다.
- 소스·설정 변경 후 `.\gradlew.bat :app:assembleDebug`를 실행하고, 테스트는 요청되지 않았으므로 추가하거나 실행하지 않는다.

## 작업

### Task 1: 라벨별 색상 저장과 Room 마이그레이션

**파일:**
- 수정: `app/src/main/java/com/vtoree/memo/data/MemoEntities.kt`
- 수정: `app/src/main/java/com/vtoree/memo/data/MemoDatabase.kt`
- 수정: `app/src/main/java/com/vtoree/memo/data/MemoRepository.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/MemoViewModel.kt`

- [x] 라벨에 기본 색상 값을 추가하고 Room 데이터베이스를 버전 2로 올린다.
- [x] `MIGRATION_1_2`에서 기존 라벨에 기본 색상을 추가하고 기존 행을 보존한다.
- [x] 라벨 저장 인터페이스에 선택 색상을 전달한다.
- [x] 앱 빌드로 Room 스키마와 코드가 컴파일되는지 확인한다.
- [x] `feat: 라벨별 색상 저장과 데이터 마이그레이션 추가`로 커밋한다.

### Task 2: 라벨 색상 선택 및 공유 표시

**파일:**
- 생성 또는 수정: `app/src/main/java/com/vtoree/memo/ui/labels/LabelColorPalette.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/labels/LabelHomeScreen.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/MemoApp.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/cards/CardListScreen.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/cards/CardDetailScreen.kt`

- [x] 라벨 추가·수정 화면에서 밝은 색상 팔레트 중 하나를 선택하고 저장한다.
- [x] 라벨 목록 카드, 카드 목록, 카드 상세와 메모가 선택한 라벨 색상을 공유한다.
- [x] 정보 항목 이름과 값을 별도 배경·타이포그래피로 구분한다.
- [x] 빌드해 컴파일을 확인한다.
- [x] `feat: 라벨 색상과 정보 항목 표시 강화`로 커밋한다.

### Task 3: 카드 그리드, 메모 카드, 복귀 안내 개선

**파일:**
- 수정: `app/src/main/java/com/vtoree/memo/ui/MemoViewModel.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/cards/CardListScreen.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/cards/CardDetailScreen.kt`
- 수정: `docs/ui-mockup.html`
- 수정: `docs/design.md`

- [x] 목록과 그리드 보기 전환을 제공하고 화면 이동 후 선택 상태를 유지한다.
- [x] 그리드 카드에 정보 항목과 메모 개수를 간결하게 표시한다.
- [x] 상세 메모를 제목·내용·동작이 구분되는 카드로 표시한다.
- [x] 카드 목록 복귀 버튼을 `라벨 목록`, 상세 복귀 버튼을 `카드 목록`으로 명확하게 표시한다.
- [x] HTML UI 예시와 설계 문서를 실제 구현에 맞춘다.
- [x] 빌드해 컴파일을 확인한다.
- [x] `feat: 카드 그리드와 메모 가독성 개선`으로 커밋한다.

### Task 4: APK 재빌드와 검토

**파일:**
- 수정: `outputs/PeopleNotes.apk`
- 수정: `README.md`
- 수정: `docs/implementation-plan.md`

- [x] 최신 디버그 APK를 `outputs/PeopleNotes.apk`로 복사한다.
- [x] APK 패키지 ID, 최소 API, 백업 제외 설정을 확인한다.
- [x] 문서의 완료 항목을 갱신하고 `git diff --check`를 확인한다.
- [x] `build: 화면 개선 APK 갱신`으로 커밋한다.

### Task 5: 카드 템플릿·상세 그룹·신규 메모 입력 개선

**파일:**
- 수정: `app/src/main/java/com/vtoree/memo/ui/cards/CardListScreen.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/cards/CardDetailScreen.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/cards/CardEditorDialog.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/labels/LabelHomeScreen.kt`
- 수정: `app/src/main/java/com/vtoree/memo/ui/MemoViewModel.kt`
- 수정: `app/src/main/java/com/vtoree/memo/data/MemoRepository.kt`
- 수정: `docs/ui-mockup.html`
- 수정: `docs/design.md`
- 수정: `README.md`
- 수정: `docs/superpowers/specs/2026-11-23-label-card-visual-design.md`

- [x] 카드 제목을 더 크게 보이고, 좌측 정보·우측 넓은 메모 미리보기를 묶음 배경 안에 나란히 표시한다.
- [x] 카드 상세의 정보와 메모를 넓은 화면에서 좌우, 좁은 화면에서 세로로 놓고 각자 공유 컨테이너로 묶는다.
- [x] 라벨 필드 이동·삭제 조작을 입력란 오른쪽에 가로 배치하고 접근성 이름을 추가한다.
- [x] 카드 추가에서 선택적 상세 메모를 입력하고, 카드와 메모를 단일 Room 트랜잭션으로 저장한다.
- [x] HTML UI 예시와 설계 문서, README를 새 화면에 맞춘다.
- [x] 빌드해 컴파일을 확인한다. 자동화 테스트는 추가하거나 실행하지 않는다.
- [x] `feat: 카드 템플릿과 생성 메모 입력 개선`으로 커밋한다.

### Task 6: 카드 입력·화면 개선 APK 갱신

**파일:**
- 수정: `outputs/PeopleNotes.apk`
- 수정: `docs/implementation-plan.md`

- [ ] 빌드 산출물을 `outputs/PeopleNotes.apk`로 복사하고 해시가 일치하는지 확인한다.
- [ ] 패키지 ID, min/target API, 백업 제외 설정과 디버그 서명을 확인한다.
- [ ] 완료 기록과 `git diff --check`를 갱신한다.
- [ ] `build: 카드 화면 변경 APK 갱신`으로 커밋한다.
