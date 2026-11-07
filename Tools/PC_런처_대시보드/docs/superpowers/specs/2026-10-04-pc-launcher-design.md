# PC 런처·대시보드 설계

## 목표

Windows 사용자가 자주 여는 폴더, 파일, 프로그램을 그룹으로 정리하고 한 화면에서 실행하는 설치형 데스크톱 앱을 만든다. 앱은 파일 탐색기를 대체하거나 실제 파일을 변경하지 않고, 사용자가 등록한 로컬 항목을 실행하는 대시보드로 동작한다.

## 요구사항과 범위

### MVP 기능

- 이름과 표시 순서를 편집할 수 있는 그룹을 제공한다.
- 파일, 폴더, 프로그램 경로를 즐겨찾기에 등록하고 제거한다.
- 로컬 드라이브에 있는 파일 시스템 경로만 등록한다. URL, UNC 경로, 네트워크 드라이브는 거부한다.
- 파일·폴더·프로그램의 아이콘은 Windows Shell에서 가져와 파일 탐색기와 같은 시스템 아이콘을 표시한다.
- 별칭은 카탈로그에만 저장한다. 원본 파일명, 폴더명, 경로는 변경하지 않는다.
- 파일은 기본 연결 앱으로 열거나, 파일 탐색기에서 선택해 위치를 표시할 수 있다.
- 폴더와 프로그램은 Windows 기본 Shell 동작으로 실행한다.
- 창의 항상 위 표시를 사용자가 켜고 끌 수 있다.
- 그룹과 즐겨찾기는 앱의 로컬 데이터에 저장하며 인터넷 연결 없이 사용할 수 있다.

### 첫 버전에서 제외

자동 시작, 전역 단축키, 파일 복사·이동·이름 변경, 클라우드 동기화, 계정, 원격 분석, 사용자 정의 아이콘, Microsoft Store 게시 자동화는 MVP에 포함하지 않는다.

### 오프라인 경계

실행 중인 앱은 네트워크 기능이나 원격 서비스를 호출하지 않는다. URL, UNC 경로, 네트워크 드라이브는 등록하지 않으며 파일 경로, 별칭, 그룹 정보는 로컬에만 저장한다. Microsoft Store 설치와 업데이트는 Windows/Store가 관리하는 별도 네트워크 동작이다. Explorer, Shell 확장, 앱이 실행한 기본 프로그램의 네트워크 동작은 이 앱이 통제하지 않는다. MSIX 데스크톱 앱을 OS 수준의 네트워크 샌드박스로 간주하지 않는다.

## 기술 선택

- C# / .NET 10 LTS
- WPF / XAML
- Store 대상 MSIX, Windows SDK `MakePri` + `MakeAppx` 로컬 빌드 스크립트
- .NET self-contained 배포로 .NET 런타임을 패키지에 포함
- MVVM 구조, 기본 .NET 기능 중심으로 구현
- `System.Text.Json`을 사용해 패키지 앱의 로컬 데이터 폴더에 카탈로그 JSON 저장
- C# P/Invoke 기반 Windows Shell 서비스로 아이콘 추출, 파일 실행, 탐색기 위치 열기

파일 시스템·Shell 연동과 작은 위젯 창이 핵심이므로 WPF를 선택한다. WPF는 `Window.Topmost`와 `Imaging.CreateBitmapSourceFromHIcon`을 제공해 항상 위 표시 및 Shell 아이콘 표시에 필요한 연결 코드가 단순하다. 현재 개발 환경에 설치된 Visual Studio DesktopBridge 도구는 .NET 8 프로젝트까지 참조 호환을 선언하고 있어 .NET 10 프로젝트를 WAP로 바로 패키징하지 못한다. 공개 미리보기 도구를 배포 빌드의 필수 조건으로 넣지 않고, Windows SDK `MakePri`와 `MakeAppx`를 로컬 PowerShell 스크립트로 호출해 MSIX를 만든다. 패키지 크기가 커지는 대신 self-contained 배포로 .NET 런타임 의존성을 패키지 안에 둔다.

## 구성과 데이터 흐름

```text
WPF 화면
  └─ ViewModel (그룹·즐겨찾기 명령과 표시 상태)
      ├─ CatalogStore (로컬 JSON 읽기·원자적 저장)
      └─ WindowsShellService
          ├─ Shell 아이콘 조회
          ├─ 기본 앱으로 열기
          └─ Explorer에서 파일 선택
```

앱은 WPF 프로젝트와 별도 패키징 자산·스크립트 폴더로 구성하고, WPF 프로젝트 안에서 UI, 모델, 저장소, Shell 연동을 책임별 폴더로 나눈다. MVP 수준에서 별도 데이터베이스나 서버는 두지 않는다.

`LauncherGroup`은 `Id`, `Name`, `SortOrder`를 가진다. `LauncherItem`은 `Id`, `GroupId`, `Kind`, `TargetPath`, `Alias`, `SortOrder`를 가진다. `Kind`는 `File`, `Folder`, `Program` 중 하나다. 파일이나 프로그램이 이동·삭제되면 카탈로그에서 자동 삭제하지 않고 사용할 수 없는 상태를 보여준다.

저장 시 임시 파일에 완성된 JSON을 쓴 뒤 교체해 중단 시 기존 카탈로그 손상을 줄인다. 저장 실패나 대상 경로 없음은 사용자가 이해할 수 있는 상태 메시지로 표시한다.

Shell 아이콘 조회는 UI 스레드를 막지 않도록 백그라운드에서 수행하고, 반환된 아이콘 핸들은 `Imaging.CreateBitmapSourceFromHIcon`으로 WPF `ImageSource`로 변환한 뒤 `DestroyIcon`으로 해제한다. 앱 실행은 Shell의 기본 연결을 사용한다. 위치 열기는 Explorer의 `/select,` 동작을 사용한다.

## 패키징과 개발 도구

- Microsoft Store 배포 형식은 MSIX다.
- WPF 앱 게시 출력물과 패키지 매니페스트·자산을 모아 `MakePri`로 `resources.pri`를 만들고 `MakeAppx`로 MSIX를 생성한다.
- 앱 프로젝트는 self-contained로 게시해 .NET 런타임을 포함한다. MSIX는 x64를 우선 대상으로 한다.
- 로컬 경로 검사에서 URL, UNC 경로와 `DriveType.Network`를 차단한다.
- 개발 PC에는 .NET SDK 8.0.200, Visual Studio 2022 17.9.2, Windows SDK 10.0.22621이 설치되어 있다. .NET 10 SDK와 Windows SDK의 MakePri/MakeAppx를 사용한다.
- Store에 올리거나 게시하는 일은 이 작업 범위에 포함하지 않는다.

## 완료 기준

1. 새 그룹 생성, 이름 변경, 정렬이 가능하다.
2. 파일·폴더·프로그램 등록, 별칭 변경, 제거가 가능하다.
3. 등록 항목이 재실행 후에도 유지된다.
4. 아이콘이 Windows Shell에서 조회되고 UI가 조회 완료를 기다리며 멈추지 않는다.
5. 파일 열기와 탐색기 위치 열기가 서로 다른 동작으로 실행된다.
6. 항상 위 표시를 설정할 수 있다.
7. 앱 코드와 패키지 구성에 앱 자체 네트워크 요청, 계정, 분석, 클라우드 종속성이 없다.
8. 로컬 개발 identity를 사용한 서명되지 않은 MSIX를 만들고 매니페스트에 네트워크 capability가 없다.
