# Tavlo Microsoft Store listing 초안

작성일: 2026-10-25

상태: 기존 Tavlo 제품의 Partner Center Submission 2 인증 제출 완료. 2026-10-25 현재 `인증 중`이며 인증 통과·게시 전이다. 공개 Store 버전은 Submission 1 `1.0.1.0`이다.

## 제품 정보

| 항목 | 초안 |
| --- | --- |
| Store 이름 | Tavlo (`Package.appxmanifest`의 `DisplayName`) |
| 게시자 표시명 | Konsla99 |
| 제품 ID | `9N1J43WC24KH` |
| 앱 identity | `Konsla99.Tavlo` |
| 버전 | 현재 공개 Submission 1 `1.0.1.0`; 업데이트 Submission 2 `1.0.3.0` |
| 기본 가격 | 무료, 체험판 없음 |
| 주 범주 | 생산성(Productivity), 하위 범주 없음 |
| Store listing 언어 | 한국어 (`ko-KR`), 영어 (`en-US`); MSIX 패키지에도 두 언어를 선언하고 언어별 listing을 저장 |
| 대상 | Windows Desktop, x64 |
| 배포 시장 | 미결정. Partner Center에서 선택하기 전에는 전체 시장으로 가정하지 않는다. |

앱 이름과 identity는 기존 패키지와 제품 기록을 따른다. Partner Center 개발자 계정과 Tavlo 제품이 이미 존재하므로 계정을 새로 만들지 않는다. 무료 가격은 현재 TODO의 결정이며, 범주는 앱의 업무·기한 관리 기능에 맞춰 생산성으로 제안한다.

## 한국어 Store listing

### 짧은 설명

업무와 개인 프로젝트를 이 PC에서 정리하고 기한·하위 업무·메모를 관리하세요.

### 설명

Tavlo는 업무와 개인 프로젝트를 PC에서 관리하는 Windows 앱입니다. 업무와 하위 업무에 상태와 기한을 지정하고, 목록·카드 보드·월간 캘린더에서 진행 상황을 확인하세요.

업무 상세에는 Markdown 메모, 라벨, 업무 유형, 색상 기한 단계를 추가할 수 있습니다. 관련 파일·폴더 경로와 웹 링크를 연결해 필요한 자료를 빠르게 엽니다. 파일과 폴더는 사용자가 선택한 경로만 저장하며 원본을 복사하지 않습니다.

업무 데이터는 PC의 사용자 데이터 폴더에 저장됩니다. JSON 백업·복원과 UTF-8 CSV 내보내기를 제공합니다. 계정, 서버 동기화 또는 구독은 필요하지 않습니다. 앱 UI는 한국어와 영어를 지원합니다.

### 주요 기능

- 목록·보드·캘린더에서 업무 상태와 기한 확인
- 하위 업무와 색상 기한 단계로 진행 상황 관리
- Markdown 상세 메모, 업무 유형, 라벨 지원
- 파일·폴더 경로와 웹 링크 연결
- 로컬 JSON 백업·복원 및 UTF-8 CSV 내보내기
- 저장되는 한국어·영어 UI 선택

## 이번 업데이트 내용 (1.0.3.0)

### 한국어 — What's new

- 메인 상단에서 한국어와 English를 즉시 바꾸고 선택을 저장합니다. 언어 전환은 화면 문구에만 적용되며 기존 업무와 메모 내용은 그대로 유지됩니다.
- 필터와 상태 표시를 선택한 언어로 정리해 내부 옵션 이름이 화면에 노출되던 문제를 수정했습니다.
- 상세 메모를 한 영역에서 Markdown으로 작성하면 바로 렌더링합니다. 체크리스트 `[ ]`와 `[x]`를 눌러 상태를 바꾸고 저장할 수 있으며, 한글 입력기 조합·Enter 줄바꿈·체크박스 잘림 문제를 보완했습니다.
- 파일이나 폴더를 업무 상세에 끌어 놓으면 원본을 복사하지 않고 경로 참조를 연결합니다. 경로가 바뀐 항목은 다시 연결할 수 있습니다.
- 카드 보드의 빈 상태 열에서 업무를 빠르게 추가하고, 기한 단계 표시 순서와 고해상도 화면 DPI 인식을 개선했습니다.

### English — What's new

- Switch between Korean and English instantly from the main screen and keep the selected language after restart. This changes interface text only; existing task and note content stays as entered.
- Localized filter and status labels so internal option names no longer appear in the interface.
- Write Markdown in the task detail note area and see it rendered as you type. Checklist boxes can be toggled and saved. Korean IME input, Enter key line breaks, and checkbox clipping have also been corrected.
- Drop a file or folder onto task details to save a path reference; Tavlo does not copy the original item. Relink a reference when its path changes.
- Add tasks directly from an empty board column. Deadline phase ordering and high-DPI display recognition have been improved.

각 언어별 What's new 본문은 Partner Center의 1,500자 제한 이내다.

## English Store listing

### Short description

Organize tasks, deadlines, notes, and linked files locally on your Windows PC.

### Description

Tavlo is a Windows app for organizing work and personal projects on this PC. Set statuses and due dates for tasks and subtasks, then review progress in list, board, and monthly calendar views.

Add Markdown notes, labels, work types, and color-coded deadline phases. Link relevant files, folders, and web pages to a task. For files and folders, Tavlo saves the path you select and does not copy the source item.

Task data is saved in the local user profile. Export or restore JSON backups and export task lists as UTF-8 CSV. No account, server sync, or subscription is required. The app interface is available in Korean and English.

### Key features

- Track task status and deadlines in list, board, and calendar views
- Manage progress with subtasks and color-coded deadline phases
- Write Markdown notes and organize work with types and labels
- Link file paths, folders, and web pages to tasks
- Back up and restore locally with JSON; export UTF-8 CSV
- Choose a Korean or English interface with a saved preference

## 스크린샷 계획

MSIX 제출 화면의 최소 요구는 데스크톱 스크린샷 1장이고 Microsoft는 4장 이상을 권장한다. 현재 프로젝트에는 패키지 로고만 있으며 Store listing용 스크린샷은 없다. 아래 화면을 실제 앱에서 촬영한다.

| 순서 | 화면 | 캡션 초안 |
| --- | --- | --- |
| 1 | 업무 목록과 상세 패널 | 업무와 기한, 관련 메모를 한 화면에서 확인 |
| 2 | 월간 캘린더 | 월간 일정에서 업무별 기한과 단계를 확인 |
| 3 | 카드 보드 | 상태별 업무와 하위 업무 진행 상황을 정리 |
| 4 | 업무 상세 | Markdown 메모, 라벨, 하위 업무, 연결 항목을 관리 |

공개용 합성 업무 데이터로 한국어와 영어 화면을 촬영했다. 실제 사용자 업무명이나 파일 경로는 포함하지 않는다. 새 캡처는 데스크톱 PNG 2578×1398 px이며 Partner Center에 한국어 1장, 영어 1장을 추가했다. 한국어 listing은 기존 7장을 포함해 총 8장, 영어 listing은 총 1장이다. Microsoft는 장치별 4장을 권장하지만 현재 두 언어 모두 필수 최소 1장 이상이다.

캡처 파일은 `docs/store-listing-assets/ko-KR/01-calendar.png`, `docs/store-listing-assets/en-US/01-calendar.png`에 보관한다. `%LOCALAPPDATA%\DeskFlow\workspace.json`과 `user-settings.json`은 촬영 직후 원본 바이트를 복원했고, 두 파일의 SHA-256이 촬영 전 값과 일치했다. 패키지에는 `Square150x150Logo.png`, `Square44x44Logo.png`, `StoreLogo.png`가 포함되어 있다.

## 지원 및 개인정보 안내

- 기존 공개 Submission 1의 속성에 한국어·영어 개인정보 처리방침 전문이 저장되어 있다. Submission 2 업데이트에서도 기존 값을 보존하고 수정하지 않는다.
- 지원 연락처와 웹 사이트 입력란은 비어 있다. 제품의 Windows Desktop 범위에서는 선택 항목이며, 사용자에게서 공개 연락처를 받지 않았으므로 임의의 주소를 입력하지 않는다.
- Desktop Bridge/Win32 제품은 Microsoft Store 정책상 개인정보 처리방침을 제공해야 한다. 이번 업데이트에서는 새 URL을 지정하지 않고 기존 Partner Center의 개인정보 처리방침 전문을 보존한다. 아래 문안은 로컬 검토용 초안이다.

## 개인정보 처리방침 초안

### 한국어

**시행일: 2026-10-25**

Tavlo는 사용자가 입력한 업무 정보를 이 Windows PC의 사용자 프로필에 저장하는 업무 관리 앱입니다. Tavlo는 사용자 계정이나 클라우드 동기화 기능을 제공하지 않습니다.

**처리하는 정보와 저장 위치**<br>
앱은 사용자가 입력하거나 설정한 업무 제목, 상세 메모, 상태, 날짜, 업무 유형, 라벨, 하위 업무, 기한 단계, 사용자가 연결한 파일·폴더 경로와 웹 주소, 언어 및 패널 설정을 로컬에서 처리합니다. 업무 데이터는 `%LOCALAPPDATA%\DeskFlow\workspace.json`, UI 설정은 `%LOCALAPPDATA%\DeskFlow\user-settings.json`에 저장됩니다.

**파일, 폴더 및 웹 링크**<br>
파일이나 폴더를 연결하면 Tavlo는 사용자가 선택한 경로와 표시용 별칭을 저장합니다. 원본 파일·폴더를 앱 저장소로 복사하거나 내용을 인덱싱하지 않습니다. 사용자가 연결 항목을 열면 Windows가 해당 경로를 기본 앱으로 전달합니다. 웹 링크를 열면 기본 브라우저가 URL을 받으며, 브라우저는 해당 웹사이트와 통신할 수 있습니다.

**전송 및 제3자 제공**<br>
Tavlo는 업무 정보나 연결 경로를 개발자 서버로 전송하지 않으며 앱 계정, 광고, 분석 SDK 또는 클라우드 동기화를 포함하지 않습니다. JSON 백업과 CSV 내보내기는 사용자가 선택한 위치에 저장됩니다. Tavlo에서 웹 링크를 연 경우 해당 웹사이트의 데이터 처리는 그 웹사이트의 개인정보 처리방침을 따릅니다.

**보관 및 삭제**<br>
업무 데이터와 설정은 사용자가 삭제할 때까지 이 PC에 남습니다. 앱을 제거해도 사용자 데이터 폴더의 JSON 파일은 자동 삭제되지 않습니다. 삭제하려면 파일 탐색기 주소 표시줄에 `%LOCALAPPDATA%\DeskFlow`를 입력하고 `workspace.json`과 `user-settings.json`을 삭제하세요. 사용자가 별도로 내보낸 백업·CSV 파일은 저장한 위치에서 따로 삭제해야 합니다.

**문의**<br>
개인정보 또는 지원 문의: [공개 지원 URL 또는 이메일을 지정해야 함]

### English

**Effective date: 2026-10-25**

Tavlo is a task management app that stores information entered by the user in the user profile on this Windows PC. Tavlo does not provide user accounts or cloud synchronization.

**Information processed and storage**<br>
The app locally processes task titles, notes, statuses, dates, work types, labels, subtasks, deadline phases, file and folder paths and web addresses selected by the user, plus language and panel preferences. Task data is stored in `%LOCALAPPDATA%\DeskFlow\workspace.json`; UI preferences are stored in `%LOCALAPPDATA%\DeskFlow\user-settings.json`.

**Files, folders, and web links**<br>
When you link a file or folder, Tavlo stores the path you select and an optional display name. It does not copy the source item into the app or index its contents. When you open a linked item, Windows passes the path to the default app. When you open a web link, your default browser receives the URL and may communicate with that website.

**Transmission and sharing**<br>
Tavlo does not send task information or linked paths to a developer server. The app does not include user accounts, advertising, analytics SDKs, or cloud synchronization. JSON backups and CSV exports are saved to a location you choose. If you open a web link from Tavlo, that website's privacy policy governs its handling of data.

**Retention and deletion**<br>
Task data and preferences remain on this PC until you delete them. Uninstalling the app does not automatically delete the JSON files in the user data folder. To remove them, enter `%LOCALAPPDATA%\DeskFlow` in File Explorer and delete `workspace.json` and `user-settings.json`. Delete any exported backups or CSV files separately from the locations where you saved them.

**Contact**<br>
Privacy or support inquiries: [public support URL or email to be provided]

## 제출 및 상태 확인

- [x] 기존 Submission 1에 저장된 개인정보 처리방침 전문을 확인하고 Submission 2에서 보존한다.
- [x] 공개용 합성 업무로 한국어·영어 스크린샷을 촬영하고 각 listing에 업로드한다. 촬영 뒤 원본 사용자 데이터와 설정의 SHA-256이 일치함을 확인한다.
- [x] Submission 2 (`1152921505702226735`)에 패키지 `1.0.3.0`, `ko-KR`·`en-US`, 언어별 설명·What's new와 캡처를 저장한다. Partner Center에서 두 언어 listing이 모두 완료이며 패키지는 `Validated`다.
- [ ] 공개 지원 연락처가 정해지면 선택 입력란에 추가한다. 현재 값은 비어 있다.
- [x] 2026-10-25 Submission 2 (`1152921505702226735`)를 인증에 제출했다. 현재 Partner Center 상태는 `인증 중`이다.
- [ ] 인증 결과 확인 후 게시. 인증 통과와 게시 전까지 공개 제품은 Submission 1 상태를 유지한다.

## 공식 문서

- [MSIX Store listing 항목과 언어](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/add-and-edit-store-listing-info)
- [MSIX 제출 단계별 필수 항목](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/create-app-submission)
- [MSIX 범주와 하위 범주](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/categories-and-subcategories?pivots=store-installer-msix)
- [MSIX 스크린샷 사양](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images)
- [MSIX 개인정보 처리방침 및 지원 정보](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/support-info)
- [Microsoft Store 개인정보 처리 정책](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies)
- [Partner Center 개발자 계정](https://learn.microsoft.com/en-us/windows/apps/publish/partner-center/open-a-developer-account)
