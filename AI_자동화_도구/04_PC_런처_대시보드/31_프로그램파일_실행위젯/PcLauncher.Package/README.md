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

산출물은 `bin\Release\PcLauncher-x64.msix`입니다. Windows SDK가 매니페스트를 검증해 패키지를 생성하지만, 이 로컬 패키지는 서명되지 않아 일반적인 Store 밖 설치용이 아닙니다.

## Store 제출 전

- Partner Center에 앱 이름을 예약하고 매니페스트의 `Identity`와 게시자 값을 Store가 발급한 값으로 바꿉니다.
- 현재 이미지 파일은 개발용 템플릿 자산이므로 Store 규격의 최종 브랜드 자산으로 교체합니다.
- Store 제출용 `.msixupload`를 생성하고 Partner Center에서 제출·인증합니다. 이 스크립트는 Store와 통신하거나 제출하지 않습니다.

앱 실행 시에는 이 빌드 도구들이 필요하지 않습니다. MSIX의 `runFullTrust`는 Shell/파일 시스템 연동에 필요한 데스크톱 실행을 선언하며, 매니페스트에는 `internetClient` capability가 없습니다. 다만 Store 설치·업데이트, Explorer, Shell 확장 및 실행한 기본 프로그램이 수행하는 통신까지 앱이 통제하는 것은 아닙니다.
