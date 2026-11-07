# DeskFlow 피드백 구현 계획

> **구현자 안내:** REQUIRED SUB-SKILL: superpowers:executing-plans. 현재 브랜치에서 직접 실행한다. 각 단계는 독립 커밋으로 마무리하고, 커밋 후 사용자 확인을 기다린다.

**목표:** 유형·상태·라벨 관리, 달력과 업무 입력 흐름을 개선하고 앱 전반의 입력 컨트롤과 편집 화면을 같은 디자인으로 정리한다.

**구조:** WorkItem을 로컬 업무 데이터의 단일 원본으로 유지한다. 상태는 WorkspaceData의 ID 기반 정의를 참조하며 기존 숫자형 JSON 상태는 기본 상태 ID로 변환해 읽는다. 공통 WPF 입력 컨트롤을 재사용해 유형·라벨 관리와 업무 편집 화면을 일관되게 구성한다.

**기술:** C# 12, WPF, .NET 8, System.Text.Json. 사용자 지정 색상 선택에는 Windows Desktop SDK에 포함된 Windows Forms ColorDialog를 사용하고 새 NuGet 패키지나 외부 서비스를 추가하지 않는다.

**설계:** docs/superpowers/specs/2026-10-09-deskflow-feedback-design.md

## 전체 제약

- 데이터는 로컬 JSON으로 저장하며 기존 WorkItem과 사용자 지정 뷰를 유지한다.
- 기본 상태는 미착수, 진행 중, 대기, 완료이고 각각 안정적인 ID, 이름, HEX 색상, 완료 여부를 가진다.
- 상태 ID는 JSON의 기존 Status와 StatusFilter 필드에 저장한다. 기존 숫자 0~3은 기본 상태 ID로 읽고 저장 형식 버전은 1을 유지한다.
- 완료 상태는 최소 하나 유지한다. 완료 상태에 들어가면 CompletedAt을 기록하고 완료 상태에서 벗어나면 값을 지운다.
- 색상 코드는 입력하지 않는다. 관리 라벨·상태와 기한 단계 색은 클릭식 팔레트 또는 색상 대화상자로 정한다.
- 날짜는 달력 선택과 키보드 입력을 모두 지원하고 20200102, 2020.01.12, 2020-01-12 형식을 허용한다.
- 모든 ComboBox에는 공통 선택 목록과 팝업 스타일을 적용하되 편집 가능한 콤보의 텍스트 입력 기능을 유지한다.
- 월간·주간 달력은 월요일부터 일요일까지 표시한다. 업무 날짜가 있으면 해당 날짜 범위를, 없으면 기한 단계 범위를 사용한다.
- 자동화 테스트를 추가하거나 실행하지 않는다. 각 단계에서 dotnet build로 컴파일을 확인한다.
- 각 단계의 변경 파일만 스테이징하고 커밋한다. 기존의 무관한 변경은 보존하고 커밋에 넣지 않는다.
- 단계별 커밋 뒤 사용자가 결과를 확인할 때까지 다음 단계로 진행하지 않는다.
- Store/MSIX 제출, 로그인, 팀 공유, 클라우드 동기화, 광고 API, 외부 서비스는 범위에서 제외한다.

## 주요 검토 항목

- 모든 콤보박스의 닫힌 상태, 팝업, 항목 선택, 키보드 포커스가 공통 디자인으로 보이고 편집 가능한 업무 유형 콤보에서 직접 입력이 된다.
- HEX 입력 없이 라벨·상태·단계 색을 클릭으로 고르고 사용자 지정 색상도 색상 대화상자에서 선택할 수 있다.
- 날짜 입력이 20200102, 2020.01.12, 2020-01-12를 같은 날짜로 처리하고 잘못된 입력을 남긴 채 형식 안내를 보인다.
- 관리 페이지의 미저장 변경에서 저장·취소·머무르기 선택이 각각 올바르게 동작한다.
- Status/StatusFilter가 숫자형인 기존 파일과 사용자 지정 뷰가 기본 상태 ID로 정상 변환된다.
- 신규 상태가 업무, 필터, 보드, 달력, 요약, CSV에 같은 이름과 색으로 표시되고 저장 후에도 ID 참조가 유지된다.
- 삭제할 상태를 사용하는 업무와 저장 뷰 필터는 선택한 대체 상태로 함께 바뀌며 마지막 완료 상태는 삭제할 수 없다.
- 시작일·완료 기한의 조합, 단계만 있는 업무, 날짜가 없는 업무가 설계한 달력 표시 규칙을 따른다.
- 겹치거나 여러 주에 걸친 업무가 겹치지 않는 레인으로 나타나며 항목이 많아도 스크롤로 모두 확인할 수 있다.
- 달력에서 업무 추가를 취소하면 저장되지 않고 날짜에서 추가하면 시작일과 완료 기한이 그 날짜로 초기화된다.
- 담당자 없이 저장된 과거 JSON도 빈 담당자로 읽히며 편집·내보내기가 가능하다.

---

### 1단계: 공통 입력 컨트롤과 업무 편집 UI

**파일:**
- 생성: src/DeskFlow/Controls/ColorPickerControl.xaml
- 생성: src/DeskFlow/Controls/ColorPickerControl.xaml.cs
- 생성: src/DeskFlow/Controls/DateEntryControl.xaml
- 생성: src/DeskFlow/Controls/DateEntryControl.xaml.cs
- 수정: src/DeskFlow/App.xaml
- 수정: src/DeskFlow/DeskFlow.csproj
- 수정: src/DeskFlow/Views/WorkItemEditorWindow.xaml
- 수정: src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs

**인터페이스:**
- ColorPickerControl.SelectedColor는 #RRGGBB 문자열 DependencyProperty다. 클릭 시 앱 색상 팔레트를 열고 사용자 지정 색상 버튼은 Windows Forms ColorDialog를 연다. HEX 입력란은 제공하지 않는다.
- DateEntryControl.SelectedDate는 nullable DateTime DependencyProperty다. DateEntryControl.TryCommitInput(out DateTime? value)는 현재 텍스트를 yyyyMMdd, yyyy.MM.dd, yyyy-MM-dd 중 하나로 파싱하고 유효 여부를 반환한다.
- 날짜 컨트롤은 입력 힌트 “날짜 선택 또는 입력 (예: 2020.01.12)”와 날짜 팝업을 제공한다. 잘못된 값은 텍스트를 보존하고 형식 안내를 표시한다. 저장 전에 TryCommitInput을 호출해 잘못된 입력이 있으면 저장을 중단한다.
- App.xaml의 ComboBox/ComboBoxItem 공통 스타일을 암시적 기본 스타일로 적용한다. 기존 ModernComboBoxStyle의 팝업·선택 항목 스타일을 재사용하고 PART_EditableTextBox를 지원한다.
- 업무 편집창의 시작일·완료 기한·기한 단계 시작/종료일은 DateEntryControl을 사용하고 기한 단계 색은 ColorPickerControl을 사용한다.

**작업 단계:**
- [ ] 재사용 가능한 ColorPickerControl과 DateEntryControl을 만든다. 팔레트 색과 클릭식 사용자 지정 색상 대화상자를 제공한다. 날짜 선택, 표시 형식, 입력 파싱과 오류 상태를 구현한다.
- [ ] DeskFlow.csproj에서 Windows Forms 참조를 활성화해 기본 제공 ColorDialog를 사용한다. NuGet 패키지는 추가하지 않는다.
- [ ] App.xaml의 모든 ComboBox를 공통 템플릿으로 전환한다. 편집 가능한 콤보의 입력부, 항목 호버/선택, 팝업 배경, 키보드 포커스 표시를 포함한다.
- [ ] 업무 편집창을 제목·상세, 상태/유형, 날짜, 상위 업무, 기한 단계, 참조 항목 섹션으로 재배치하고 공통 버튼·텍스트 입력·표 스타일을 적용한다.
- [ ] 시작일·완료 기한·기한 단계 날짜를 DateEntryControl에 연결하고 기한 단계 색 HEX 입력을 ColorPickerControl로 바꾼다. 기존 날짜 검증, 편집, 취소 동작을 유지한다.
- [ ] 빌드 확인: 저장소 루트에서 dotnet build .\AI_자동화_도구\업무_직장인\TODO_업무관리\DeskFlow.sln -p:OutDir=D:\Temp\DeskFlowFeedbackBuild\ 실행, 종료 코드 0과 컴파일 오류 0을 확인한다.
- [ ] 변경 파일만 검토·스테이징하고 feat : 공통 입력 컨트롤과 업무 편집 UI 개선으로 커밋한다.
- [ ] 커밋과 빌드 결과를 사용자에게 보고하고 확인을 기다린다.

---

### 2단계: 유형·라벨 관리 페이지

**파일:**
- 생성: src/DeskFlow/Views/ManagementView.xaml
- 생성: src/DeskFlow/Views/ManagementView.xaml.cs
- 수정: src/DeskFlow/MainWindow.xaml
- 수정: src/DeskFlow/MainWindow.xaml.cs
- 수정: src/DeskFlow/App.xaml
- 수정: src/DeskFlow/Views/WorkspaceContextPanel.xaml.cs
- 삭제: src/DeskFlow/Views/TaxonomyWindow.xaml
- 삭제: src/DeskFlow/Views/TaxonomyWindow.xaml.cs

**인터페이스:**
- ManagementView(WorkspaceData source)는 원본을 직접 변경하지 않는 편집 초안을 만든다.
- ManagementView.DraftWorkspace, ManagementView.IsDirty, ManagementView.ResetDraft(WorkspaceData source), Action<WorkspaceData> SaveRequested, Action CancelRequested를 제공한다. 페이지 저장은 초안 데이터를 호스트에 전달하고, 취소는 마지막 저장 데이터로 초안을 되돌린다.
- 관리 페이지 목록은 선택·호버·키보드 포커스 상태가 있는 스크롤 목록이다. 유형과 라벨 탭은 같은 목록-편집 패널 배치, 제목, 입력 간격과 버튼 위계를 사용한다.
- 유형·라벨 이름 및 추가·수정·삭제를 관리 페이지에서 수행한다. 라벨 색상은 1단계 ColorPickerControl을 사용한다.

**작업 단계:**
- [ ] 기존 유형·라벨 편집과 데이터 복사 동작을 모달에서 관리 페이지로 옮긴다.
- [ ] 유형과 라벨 목록에 통일된 행 높이, 선택/호버 스타일, 빈 목록 안내를 적용한다. 편집 패널은 공통 폼과 버튼 스타일을 사용한다.
- [ ] 유형/라벨 추가·수정·삭제를 연결한다. 유형 삭제는 남은 유형으로 업무를 재분류하고 필터를 해제한다. 라벨 삭제는 업무 연결과 필터를 제거한다.
- [ ] 라벨 HEX 입력란을 ColorPickerControl로 교체한다. 목록의 라벨 견본과 편집 패널의 선택색을 같은 값으로 표시한다.
- [ ] 관리 페이지를 기본 내비게이션으로 연결하고 분류 관리 팝업을 제거한다. 저장·취소·머무르기 선택으로 초안을 적용·폐기·유지하며 업무 보기와 저장 뷰로 이동할 때도 미저장 변경을 확인한다.
- [ ] 빌드 확인: 앞 단계와 같은 dotnet build 명령으로 종료 코드 0과 컴파일 오류 0을 확인한다.
- [ ] 변경 파일만 검토·스테이징하고 feat : 유형·라벨 관리 페이지 추가로 커밋한다.
- [ ] 커밋과 빌드 결과를 사용자에게 보고하고 확인을 기다린다.

---

### 3단계: ID 기반 사용자 정의 상태

**파일:**
- 생성: src/DeskFlow/Models/TaskStatusDefinition.cs
- 생성: src/DeskFlow/Services/StatusIdJsonConverter.cs
- 수정: src/DeskFlow/Models/WorkStatus.cs
- 수정: src/DeskFlow/Models/WorkItem.cs
- 수정: src/DeskFlow/Models/ViewTab.cs
- 수정: src/DeskFlow/Models/WorkspaceData.cs
- 수정: src/DeskFlow/Views/ManagementView.xaml
- 수정: src/DeskFlow/Views/ManagementView.xaml.cs
- 수정: src/DeskFlow/Views/WorkItemEditorWindow.xaml
- 수정: src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs
- 수정: src/DeskFlow/Views/ITaskView.cs
- 수정: src/DeskFlow/Views/BoardView.xaml
- 수정: src/DeskFlow/Views/BoardView.xaml.cs
- 수정: src/DeskFlow/Views/TaskListView.xaml
- 수정: src/DeskFlow/Views/DashboardView.xaml
- 수정: src/DeskFlow/Views/DashboardView.xaml.cs
- 수정: src/DeskFlow/Views/WorkspaceContextPanel.xaml
- 수정: src/DeskFlow/Views/WorkspaceContextPanel.xaml.cs
- 수정: src/DeskFlow/Views/CalendarView.xaml.cs
- 수정: src/DeskFlow/MainWindow.xaml
- 수정: src/DeskFlow/MainWindow.xaml.cs
- 수정: src/DeskFlow/Services/WorkspaceTransferService.cs

**인터페이스:**
- TaskStatusDefinition은 Id, Name, Color, IsCompleted를 제공한다. 기본 ID는 not-started, in-progress, waiting, completed이며 이름은 미착수, 진행 중, 대기, 완료다. 기본 색은 순서대로 #64748B, #4968E8, #D97706, #35A66F다.
- WorkspaceData.Statuses는 정의를 업무 데이터와 함께 보관한다. 정의 순서는 동적 보드 열의 순서다.
- WorkItem.Status와 ViewTab.StatusFilter는 문자열 ID를 사용하되 JSON 필드명은 그대로 유지한다. 필드 전용 변환기는 기존 숫자 0~3과 새 문자열 ID를 읽고 쓴다.
- WorkspaceData.BindStatusDefinitions()는 업무의 비직렬화 상태 정의 참조를 연결한다. StatusLabel, 상태 색상, 완료 판정은 정의의 이름·색상·완료 여부를 사용한다. MainWindow는 로드·복원 뒤와 뷰 갱신 전에 이를 호출한다.
- ITaskView.SetItems는 업무 목록과 상태 정의 목록을 받는다. 보드는 전달된 정의마다 열을 만든다.
- ManagementView 상태 탭은 이름·색상·완료 여부를 편집한다. 사용 중 상태 삭제 시 대체 상태 ID를 필수 선택하고 저장 시 업무·저장 뷰 참조를 함께 치환한다.

**작업 단계:**
- [ ] 기본 상태 정의와 ID 기반 WorkItem.Status, ViewTab.StatusFilter, WorkspaceData.Statuses를 추가한다. Statuses가 없는 기존 파일은 기본 네 정의로 초기화한다.
- [ ] StatusIdJsonConverter로 기존 숫자 상태 0~3을 기본 상태 ID에 매핑하고 새 파일에는 ID 문자열을 쓴다. SchemaVersion = 1을 유지한다.
- [ ] 업무 상태 이름·색상·완료 판정을 연결한다. 완료 날짜, 하위 업무 완료 수, 지연 업무 판정, 대시보드와 컨텍스트 집계가 IsCompleted를 사용한다.
- [ ] 업무 편집 상태, 전역 필터, 사용자 지정 뷰 필터를 정의에서 구성한다. 상태 선택은 이름·색상을 함께 표시하고 완료 상태 사이를 이동하면 완료 날짜를 유지한다. 완료 상태를 벗어나면 비운다.
- [ ] 보드 열을 고정 4개에서 상태 정의 순서의 동적 열로 바꾸고 업무 목록·대시보드·달력·컨텍스트 패널에서 동적 상태 이름과 색상을 사용한다.
- [ ] 관리 페이지에 상태 탭을 추가하고 이름·색상·완료 여부 입력을 공통 UI로 맞춘다. 색은 ColorPickerControl로 고르고 마지막 완료 상태 삭제를 막는다.
- [ ] 사용 중 상태 삭제 때 대체 상태를 선택하게 하고 업무와 저장 뷰 필터 참조를 함께 치환한다. 삭제된 상태는 정의 순서와 필터 선택에서도 제거한다.
- [ ] JSON 백업 가져오기 검증을 상태 ID와 참조에 맞춘다. 중복/미존재 ID, 잘못된 색상, 완료 상태가 없는 정의 목록은 명확한 오류로 처리한다. 이전 JSON에는 기본 정의를 채운다.
- [ ] CSV 상태 출력에 동적 상태 이름을 사용하고 상태 정의 변경 뒤 필터와 모든 뷰를 새로고침한다.
- [ ] 빌드 확인: 앞 단계와 같은 dotnet build 명령으로 종료 코드 0과 컴파일 오류 0을 확인한다.
- [ ] 변경 파일만 검토·스테이징하고 feat : 사용자 정의 업무 상태 추가로 커밋한다.
- [ ] 커밋과 빌드 결과를 사용자에게 보고하고 확인을 기다린다.

---

### 4단계: 월간·주간 달력 레이아웃

**파일:**
- 수정: src/DeskFlow/Views/CalendarView.xaml
- 수정: src/DeskFlow/Views/CalendarView.xaml.cs
- 수정: src/DeskFlow/Views/CalendarOccurrence.cs
- 생성: src/DeskFlow/Views/CalendarRangeLayout.cs

**인터페이스:**
- CalendarRangeLayout.BuildWeek(DateTime monday, IReadOnlyList<WorkItem> items)는 주에 잘린 날짜 범위, 시작 열, 열 너비, 충돌 레인과 날짜별 색상 조각을 가진 CalendarOccurrence 목록을 반환한다.
- CalendarOccurrence는 업무, 주 내 시작/끝 날짜, 시작 열, 열 너비, 레인 번호와 요일별 단계 색 정보를 가진다.
- CalendarView는 SelectedDate와 SelectionChanged를 제공하고 선택된 업무가 바뀔 때 ITaskView 계약을 유지한다.

**작업 단계:**
- [ ] 내장 WPF Calendar와 선택 날짜 목록을 월/주 전환, 기간 이동, 오늘 이동, 월요일~일요일 열이 있는 주 행 컨테이너로 바꾼다.
- [ ] 날짜가 있는 업무는 시작일/기한의 포함 범위로 만든다. 두 날짜가 모두 없을 때는 기한 단계의 최소 시작일~최대 종료일을 사용하며 날짜 정보가 없으면 생략한다.
- [ ] 주 안에서 범위를 자르고 시작일·종료일·제목·ID 순으로 정렬한 뒤 겹치지 않는 첫 레인을 배정한다. 날짜별 색은 해당 날짜에 처음 일치하는 기한 단계 색을 사용한다.
- [ ] 월간 보기에는 표시 월이 걸치는 4~6주를, 주간 보기에는 선택 날짜가 속한 한 주를 표시한다. 주 행은 항목 수만큼 높아지고 본문 스크롤로 모든 막대를 노출한다.
- [ ] 막대에 제목·유형·상태·라벨을 공간이 허용하는 만큼 표시하고 전체 값은 툴팁에 둔다. 상태는 상태 정의 색으로 표시하고 기한 단계 색은 해당 날짜 구간에 표시한다.
- [ ] 업무 선택을 우측 컨텍스트 패널과 연결한다. 월/주 이동, 오늘 이동, 기본 월간 모드와 선택 날짜를 연결하며 보기 모드는 저장하지 않는다.
- [ ] 빌드 확인: 앞 단계와 같은 dotnet build 명령으로 종료 코드 0과 컴파일 오류 0을 확인한다.
- [ ] 변경 파일만 검토·스테이징하고 feat : 월간·주간 달력과 기간별 업무 표시로 커밋한다.
- [ ] 커밋과 빌드 결과를 사용자에게 보고하고 확인을 기다린다.

---

### 5단계: 달력 업무 추가와 담당자

**파일:**
- 수정: src/DeskFlow/Models/WorkItem.cs
- 수정: src/DeskFlow/Views/WorkItemEditorWindow.xaml
- 수정: src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs
- 수정: src/DeskFlow/Views/CalendarView.xaml
- 수정: src/DeskFlow/Views/CalendarView.xaml.cs
- 수정: src/DeskFlow/Views/CalendarOccurrence.cs
- 수정: src/DeskFlow/Views/TaskListView.xaml
- 수정: src/DeskFlow/Views/WorkspaceContextPanel.xaml
- 수정: src/DeskFlow/Views/WorkspaceContextPanel.xaml.cs
- 수정: src/DeskFlow/MainWindow.xaml.cs
- 수정: src/DeskFlow/Services/WorkspaceTransferService.cs
- 수정: README.md
- 수정: TODO.md

**인터페이스:**
- WorkItem.Assignee는 선택적인 단일 이름 문자열이다.
- WorkItemEditorWindow(WorkspaceData workspace, WorkItem? item = null, DateTime? initialDate = null)는 기존 편집 호출을 보존한다. 새 업무의 initialDate가 있으면 시작일과 완료 기한을 그 날짜로 초기화한다.
- CalendarView.AddTaskRequested는 날짜를 전달한다. 날짜 셀의 추가 동작과 캘린더 상단 추가 동작은 선택 날짜를 전달한다.

**작업 단계:**
- [ ] 업무 모델과 복사 흐름에 Assignee를 추가한다. JSON에 필드가 없는 업무는 빈 값으로 읽는다.
- [ ] 업무 편집창에 담당자 입력을 추가하고 기존 업무에 등록된 이름을 제안한다. 편집 중인 업무는 제안 목록에서 제외한다.
- [ ] 편집창 생성 날짜 인수를 추가한다. 달력에서 새 업무를 열 때만 시작일과 기한을 선택 날짜로 초기화하고 취소는 저장을 발생시키지 않는다.
- [ ] 날짜 셀과 캘린더 상단의 새 업무 동작을 AddTaskRequested로 연결한다. 성공적으로 저장한 뒤에만 유형·라벨 등록, JSON 저장, 필터와 모든 뷰 새로고침을 수행한다.
- [ ] 달력 막대, 업무 목록, 우측 컨텍스트 패널에서 담당자를 표시하고 CSV에 Assignee 열을 추가한다. JSON 백업/복원은 모델 직렬화를 사용한다.
- [ ] README.md와 TODO.md를 월/주 달력, 날짜 기반 업무 추가, 단계별 색, 담당자와 남은 배포 작업에 맞춰 갱신한다.
- [ ] 빌드 확인: 앞 단계와 같은 dotnet build 명령으로 종료 코드 0과 컴파일 오류 0을 확인한다.
- [ ] 변경 파일만 검토·스테이징하고 feat : 달력 업무 추가와 담당자 지정으로 커밋한다.
- [ ] 커밋, 빌드 결과, 화면 검토 한계를 사용자에게 보고하고 최종 확인을 기다린다.
