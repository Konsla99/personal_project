# MSIX 패키징

`Build-Msix.ps1`은 WPF 앱을 Release self-contained x64로 게시하고 Windows SDK `MakePri`와 `MakeAppx`로 로컬 MSIX를 만듭니다. WAP 프로젝트나 WinApp CLI를 앱 의존성에 추가하지 않습니다.

## 준비물

- .NET 10 SDK
- Windows 10 SDK 10.0.22621 이상, x64 `makepri.exe`와 `makeappx.exe`
- PowerShell 7 또는 Windows PowerShell 5.1

## 빌드

최신 Windows SDK 10.0.22621 이상을 자동으로 찾으며, .NET 10 SDK가 `PATH`에 있으면 다음을 실행합니다.

```powershell
.\Build-Msix.ps1
```

특정 .NET SDK 실행 파일이나 Windows SDK 버전을 지정할 수도 있습니다.

```powershell
.\Build-Msix.ps1 `
  -DotnetPath 'C:\path\to\dotnet.exe' `
  -WindowsSdkVersion '10.0.22621.0'
```

산출물은 `bin\Release\DeskNest-x64.msix`와 Partner Center 권장 형식인 `bin\Release\DeskNest-x64.msixupload`입니다. 패키지는 Partner Center에서 예약한 앱 identity를 사용하고 서명하지 않습니다. Microsoft Store는 제출된 패키지를 인증하고 서명합니다.

## Store 제출 상태 및 유의사항

- 앱 identity는 Partner Center의 `Konsla99.DeskNest`, 게시자 `CN=06409E94-4485-4E9D-9EE1-3749DB747A79`를 사용합니다.
- DeskNest 브랜드 아이콘의 매니페스트용 크기별 이미지가 `Images`에 포함됩니다.
- 이 스크립트는 로컬에서 MSIX와 `.msixupload`를 생성할 뿐, Partner Center에 업로드하거나 제출하지 않습니다.

앱 실행 시에는 이 빌드 도구들이 필요하지 않습니다. MSIX의 `runFullTrust`는 Shell/파일 시스템 연동에 필요한 데스크톱 실행을 선언하며, 매니페스트에는 `internetClient` capability가 없습니다. 다만 Store 설치·업데이트, Explorer, Shell 확장 및 실행한 기본 프로그램이 수행하는 통신까지 앱이 통제하는 것은 아닙니다.
