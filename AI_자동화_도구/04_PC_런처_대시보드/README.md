# DeskNest

Windows에서 자주 쓰는 폴더, 파일, 프로그램을 그룹별로 모아 빠르게 여는 설치형 데스크톱 앱입니다. Windows 파일 탐색기와 함께 동작하며, 등록한 항목의 실제 파일명이나 위치는 바꾸지 않습니다. 앱 이름은 DeskNest입니다.

## 제품 요구사항

- 그룹을 만들고 이름과 표시 순서를 관리합니다.
- 폴더, 파일, 프로그램을 즐겨찾기에 등록합니다.
- Windows 파일 탐색기와 같은 Shell 아이콘을 표시합니다.
- 별칭은 앱 안에서만 보이는 이름이며 실제 경로와 파일명은 유지합니다.
- 로컬 드라이브의 항목만 등록하고 URL, UNC 경로, 네트워크 드라이브는 받지 않습니다.
- 파일에서 `파일 열기`를 선택하면 Windows 기본 앱으로 엽니다.
- 파일에서 `위치 열기`를 선택하면 파일 탐색기에서 해당 파일을 선택해 보여줍니다.
- 폴더와 프로그램은 기본 연결 동작으로 실행합니다.
- 즐겨찾기와 그룹 정보는 PC 안에만 저장합니다.
- 앱 자체는 인터넷 기능, 계정, 클라우드 동기화, 분석·텔레메트리를 사용하지 않습니다.
- Microsoft Store를 통해 설치할 수 있도록 MSIX로 패키징합니다.

Microsoft Store에서 앱을 설치하고 업데이트하는 과정에는 인터넷 연결이 필요합니다. 앱 자체는 실행 중 네트워크 요청을 보내지 않습니다. Explorer, Shell 확장, 기본 앱으로 실행한 프로그램의 네트워크 동작은 Windows와 해당 프로그램의 설정을 따릅니다.

## 기술 스택 결정

| 선택지 | 장점 | 비용·제약 | 판단 |
|---|---|---|---|
| C# + WPF + MSIX | 성숙한 데스크톱 생태계, `Window.Topmost`, 파일 대화상자, Win32 아이콘 핸들을 WPF 이미지로 연결하기 쉬움 | 별도 패키징 단계에서 리소스 인덱스와 MSIX를 생성해야 함 | **채택** |
| C# + WinUI 3 + MSIX | Fluent UI와 기본 MSIX 프로젝트, Windows App SDK 기능을 사용하기 좋음 | 이 앱의 필수 기능에는 Windows App SDK가 필요하지 않고, Shell 아이콘을 WinUI 이미지로 변환하는 interop이 추가됨 | 현대 UI가 핵심 우선순위가 될 때 대안 |
| Tauri | 웹 기술로 화면을 빠르게 구성할 수 있음 | Rust와 웹 런타임을 추가하며 Windows Shell interop은 별도 구현해야 함 | C# 중심의 Windows 앱 요구와 맞지 않아 제외 |

### 선택 스택

- **언어·런타임:** C# / .NET 10 LTS
- **UI:** WPF / XAML
- **설치·배포:** MSIX, Windows SDK `MakePri` + `MakeAppx` PowerShell 스크립트
- **런타임 배포:** self-contained로 .NET 런타임을 패키지에 포함
- **화면 구조:** MVVM 패턴, 기본 .NET 기능을 우선 사용하고 불필요한 런타임 패키지는 추가하지 않음
- **로컬 데이터:** 앱 로컬 데이터 폴더의 JSON 파일과 `System.Text.Json`
- **파일 탐색기 연동:** Windows Shell API를 호출하는 C# interop 서비스

이 앱은 파일 탐색기와의 연동 및 작은 창의 동작이 중심이므로 WPF를 선택합니다. WPF 창에는 항상 위 표시 속성이 있고, Shell에서 받은 아이콘 핸들을 WPF 이미지 소스로 변환할 수 있어 핵심 기능의 구현 경로가 짧습니다. .NET 10은 LTS 지원 중이며 2028년 11월까지 지원됩니다. 앱 런타임에는 외부 패키지나 네트워크 기능을 추가하지 않습니다. 현재 개발 환경의 Visual Studio WAP 도구는 .NET 8까지의 프로젝트 참조 호환 규칙을 사용하므로, .NET 10 앱을 패키징할 때 버전 의존성을 피하도록 Windows SDK의 `MakePri`와 `MakeAppx`를 직접 호출합니다. 이 방식은 앱 실행 시 개발 도구나 네트워크를 요구하지 않습니다. self-contained 배포는 패키지 크기를 늘리는 대신 .NET 런타임을 앱에 포함해 별도 .NET 설치 의존성을 줄입니다. [WPF와 .NET 10](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net100) · [.NET 지원 정책](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) · [MakePri/MakeAppx 수동 패키징](https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-manual-conversion)

패키지 매니페스트는 Partner Center에서 발급한 DeskNest identity를 사용합니다. 스크립트는 서명되지 않은 로컬 MSIX와 Store 업로드용 `.msixupload`를 생성하지만 Partner Center에 업로드하거나 게시하지 않습니다. DeskNest 브랜드 아이콘의 매니페스트용 크기별 이미지가 패키지에 포함됩니다.

아이콘은 `SHGetFileInfo`로 Windows Shell에서 얻고, WPF의 `Imaging.CreateBitmapSourceFromHIcon`으로 표시합니다. 아이콘 핸들은 사용 후 해제하며 API 호출은 UI를 막지 않도록 백그라운드에서 처리합니다. [SHGetFileInfo 공식 문서](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetfileinfow)

## 프로그램 아키텍처

```text
사용자
  │ 클릭·입력
  ▼
MainWindow (WPF / XAML)
  │ 데이터 바인딩·화면 이벤트
  ▼
MainViewModel ─────────────── LauncherGroupViewModel / LauncherItemViewModel
  ├─ CatalogStore
  │    └─ %LOCALAPPDATA%\PcLauncher\catalog.json
  │       그룹, 경로, 별칭, 표시 순서, 항상 위 설정을 로컬 JSON으로 저장
  ├─ LocalPathValidator
  │    └─ 로컬 절대 경로 확인, URL·UNC·네트워크 드라이브 차단
  └─ WindowsShellService
       ├─ SHGetFileInfo → Windows Shell 아이콘
       ├─ Process.Start → 파일·폴더·프로그램 기본 연결로 열기
       └─ explorer.exe /select → 파일 위치 표시

배포 빌드
  WPF 앱 (.NET 10, self-contained x64)
       └─ Windows SDK MakePri + MakeAppx → 로컬 MSIX
```

화면은 입력과 표시를 담당하고, `MainViewModel`이 선택된 그룹과 항목 상태를 관리합니다. `CatalogStore`는 저장 중 기존 JSON이 잘리지 않도록 같은 폴더에 임시 파일을 만든 뒤 교체합니다. Shell 호출은 별도 서비스에 모아 UI 로직과 Windows 파일 열기 동작을 분리했습니다.

앱은 경로·별칭·그룹 정보를 이 PC의 로컬 JSON에만 저장하며 네트워크 요청 기능을 포함하지 않습니다. 네트워크 위치는 즐겨찾기로 등록할 수 없습니다. 다만 Store 설치·업데이트, Explorer/Shell 확장 또는 이 앱에서 실행한 다른 프로그램의 통신까지 런처가 차단하는 것은 아닙니다.

## 사용법

1. 앱을 실행하면 기본 그룹이 열립니다. `그룹 추가`로 그룹을 만들고, 선택된 그룹의 이름을 바꾸거나 위·아래 버튼으로 순서를 조정할 수 있습니다.
2. `파일`, `폴더`, `프로그램` 버튼으로 즐겨찾기를 추가합니다. 프로그램은 `.exe` 또는 `.lnk`를 선택하며, URL·UNC 경로·네트워크 드라이브는 등록할 수 없습니다.
3. 카드에는 Windows Shell 아이콘과 항목 이름이 표시됩니다. `별칭`은 런처 화면의 표시 이름만 바꾸며 실제 파일명과 경로는 변경하지 않습니다. 별칭을 비우면 원래 이름으로 돌아갑니다.
4. `열기`는 파일을 기본 앱으로 열고, 폴더나 프로그램은 Windows 기본 연결로 실행합니다. 파일 카드의 `위치 열기`는 탐색기를 열어 해당 파일을 선택합니다.
5. `삭제`는 런처 즐겨찾기에서만 항목을 제거하며 실제 파일·폴더를 삭제하지 않습니다. 등록한 경로가 사라진 경우에도 목록은 보존되고 사용할 수 없는 항목으로 표시됩니다.
6. `항상 위에 표시`를 켜면 런처 창을 다른 창 위에 유지합니다. 그룹과 항목, 별칭, 이 설정은 `%LOCALAPPDATA%\PcLauncher\catalog.json`에 저장됩니다.

카탈로그 파일을 직접 수정할 필요는 없습니다. JSON이 손상된 경우 앱은 원본을 별도 백업한 뒤 기본 카탈로그로 시작합니다.

## MVP 범위

1. 그룹과 즐겨찾기 항목을 로컬 JSON에 저장합니다.
2. 폴더·파일·프로그램을 등록하고 별칭을 편집합니다.
3. 그룹별로 항목을 보여주고 이름과 순서를 관리합니다.
4. Shell 아이콘을 표시합니다.
5. 기본 앱으로 열기와 파일 위치를 탐색기에서 열기를 제공합니다.
6. 앱 창에서 항상 위 표시를 켜고 끌 수 있습니다.
7. 인터넷 요청이나 원격 분석 없이 실행되는지 코드와 패키지 설정을 확인합니다.

자동 시작, 전역 단축키, 파일 관리 기능, 클라우드 동기화는 첫 버전 범위에서 제외합니다.

## 현재 구현과 빌드

WPF MVP에는 그룹/즐겨찾기 관리, 별칭, Shell 아이콘, 파일 열기·탐색기 위치 열기, 로컬 JSON 저장, 항상 위 표시가 구현되어 있습니다. 명령줄 빌드에는 .NET 10 SDK와 Windows SDK가 필요합니다. Visual Studio IDE에서 `net10.0-windows`를 빌드하려면 공식 지원 버전인 Visual Studio 2026 18.0 이상과 .NET 10 SDK 구성이 필요합니다. Visual Studio가 SDK 8을 선택하면 `NETSDK1045`가 발생합니다. [Visual Studio와 .NET SDK 호환 안내](https://learn.microsoft.com/en-us/dotnet/core/porting/versioning-sdk-msbuild-vs)

```powershell
# 저장소 루트에서 실행 (dotnet 명령이 .NET 10 SDK를 가리키는 경우)
dotnet build .\31_프로그램파일_실행위젯\PcLauncher.sln -c Debug
.\31_프로그램파일_실행위젯\PcLauncher.Package\Build-Msix.ps1
```

`.NET 10 SDK`가 `PATH`에 없고 별도 위치에 설치되어 있다면 SDK 실행 파일을 지정해 빌드합니다.

```powershell
& 'C:\path\to\dotnet.exe' build .\31_프로그램파일_실행위젯\PcLauncher.sln -c Debug
```

개발 실행용 `run-test.bat`은 .NET 10 SDK가 있으면 기본 .NET 10 Debug 빌드를 사용합니다. .NET 8 SDK만 있는 경우 Debug 실행을 위해 `net8.0-windows`로 빌드하는 임시 호환 경로를 제공합니다. 이 경로는 개발 테스트 전용이며 프로젝트의 기본 타깃과 Release/MSIX는 계속 .NET 10입니다.

패키지 출력은 `31_프로그램파일_실행위젯/PcLauncher.Package/bin/Release/DeskNest-x64.msixupload`입니다. Partner Center의 정확한 identity와 DeskNest 아이콘을 사용하며 Store가 서명하도록 업로드용으로 패키징합니다. 자세한 내용은 [패키징 안내](31_프로그램파일_실행위젯/PcLauncher.Package/README.md)를 확인하세요.

## 계획 문서

- 설계: [PC 런처 설계](docs/superpowers/specs/2026-10-04-pc-launcher-design.md)
- 구현 계획: [PC 런처 구현 계획](docs/superpowers/plans/2026-10-04-pc-launcher.md)

## Microsoft 공식 참고 자료

- [WPF의 .NET 10 변경 사항](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net100)
- [.NET 지원 정책](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [WPF 앱 MSIX 패키징](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/dotnet/package-app)
- [Windows 앱 패키징·배포](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/)
- [MakeAppx.exe 패키지 생성](https://learn.microsoft.com/en-us/windows/msix/package/create-app-package-with-makeappx-tool)
- [MakePri를 이용한 수동 패키징](https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-manual-conversion)
- [SHGetFileInfo](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetfileinfow)
