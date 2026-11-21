# Tavlo Microsoft Store 패키징

## 현재 상태

- WPF 앱과 테스트 하네스는 `net8.0-windows10.0.19041.0`을 대상으로 빌드한다.
- `src/DeskFlow.Package`의 Windows Application Packaging Project가 Partner Center identity를 사용해 x64 MSIX를 만든다.
- 최신 로컬 업로드 파일: `artifacts/microsoft-store/Tavlo_1.0.5.0_x64.msixupload` (77,431,757 bytes, SHA-256 `74277FCCF206980660F4D0DE8895D38F263DC6107B8891F6AF735AAE33108029`)
- 현재 공개 버전은 Submission 4 `1.0.5.0`이다 (2026-11-21 사용자 확인). 이전 공개 Submission 1 버전은 `1.0.1.0`이다. 과거 Submission 2 (`1152921505702226735`)에는 `1.0.3.0` 패키지를 업로드해 Partner Center 검증을 통과했다.
- 2026-11-12 기록: Submission 3 (`1152921505702346172`)에 .NET 8 대상 `1.0.4.0` 패키지를 교체·저장했다. 당시 Partner Center 패키지 상태는 `Validated`, Store 목록은 `업데이트됨`이며 인증 제출 전이었다.
- 현재 앱·패키지 소스 버전은 `1.0.5.0`이다. 빌드 스크립트는 버전에 맞는 WAP 출력만 선택해 오래된 업로드 파일을 제출하는 문제를 방지한다.
- 1.0.5.0 MSIX는 로컬에 생성되어 있다. 2026-11-21 로컬 파일에서 내부 MSIX의 identity `Konsla99.Tavlo`, version `1.0.5.0`, publisher, x64 아키텍처와 `ko-KR`·`en-US` 패키지 언어를 확인했다.
- 2026-11-20 배포 기록: 1.0.5.0 패키지를 Submission 4에 업로드·검증하고 인증에 제출했다. 2026-11-21 사용자가 게시 완료를 확인했으며, 현재 공개 버전은 `1.0.5.0`이다.
- 앱 identity: `Konsla99.Tavlo`
- 현재 Store 패키지 언어: 한국어 `ko-KR`, 영어 `en-US`. 패키지 빌드 스크립트가 업로드 파일 안의 manifest에서 두 언어를 확인한다.
- Publisher: `CN=06409E94-4485-4E9D-9EE1-3749DB747A79` (`Konsla99`)
- 패키지는 self-contained x64이며 .NET 런타임을 패키지에 포함한다.
- 업무 데이터 저장소는 개발·Store 빌드 모두 `Environment.SpecialFolder.LocalApplicationData\DeskFlow\workspace.json` 경로를 계산한다. 현재 package manifest의 entry point는 `Windows.FullTrustApplication`이고 `runFullTrust` capability를 선언한다. Windows 문서상 full-trust 앱은 사용자 프로필 경로 쓰기를 그대로 전달하므로, Store 설치본도 같은 `%LOCALAPPDATA%\DeskFlow` 경로를 사용하는 것으로 판단한다. 기존 로컬 설치·재설치 확인은 `en-US` 리소스 추가 전 후보에서 수행했으며, 최종 이중 언어 패키지를 설치해 경로를 다시 관찰하지는 않았다.
- Partner Center 제품 ID: `9N1J43WC24KH` (Tavlo)
- 2026-10-14 확인: `Tavlo_1.0.1.0_x64.msixupload`를 Partner Center `Submission 1` 패키지 페이지에 저장했다. 기존 `1.0.0.0` 패키지는 같은 고객 범위를 지원하는 높은 버전 패키지가 추가되어 제거됐다.
- 2026-10-25 당시 Submission 2의 한국어·영어 설명, What's new와 스크린샷을 저장했고 두 listing은 `완료`, 패키지는 `Validated`로 확인했다. 같은 날 인증 제출 후 `인증 중`으로 표시됐으며, 이후 Submission 3·4가 생성됐다.
- 2026-10-25 확인: .NET 10 SDK 10.0.402로 `Tavlo_1.0.2.0_x64.msixupload`를 새로 빌드했다. 패키지 내부 `.msix`와 `.appxsym`, Store identity, 버전, x64 아키텍처와 실행 파일을 검증했다. Partner Center에는 업로드하지 않았다.
- 2026-10-25 확인: WPF 실행 파일의 `app.manifest`에 `PerMonitorV2` DPI 인식을 선언하고 `Tavlo_1.0.3.0_x64.msixupload`를 다시 빌드했다. WACK 배포 없는 명령줄 검사의 전체 결과는 `PASS`; DPI 인식 검사는 통과했다. 선택 검사인 차단 실행 파일 분석은 앱의 `Process.Start`와 .NET/WPF 런타임 참조를 보고해 `FAIL`로 표시했으나 전체 결과에는 영향을 주지 않았다. Partner Center에는 업로드하지 않았다.
- 2026-10-25 확인: `Package.appxmanifest`에 `ko-KR`과 `en-US`를 선언하고 .NET SDK 10.0.402로 x64 `1.0.3.0` `.msixupload`를 재생성했다. 빌드 스크립트가 패키지 identity·버전·아키텍처·실행 파일과 두 지원 언어를 확인했다. Partner Center Submission 2 (`1152921505702226735`)에 업로드한 패키지가 `Validated`로 표시됐다.
- 2026-11-12 확인: .NET 8 SDK 8.0.200, Visual Studio MSBuild 17.9.5로 x64 `1.0.4.0` `.msixupload`를 빌드했다. 이전 버전 패키지가 남아 있어도 현재 manifest 버전과 일치하는 WAP 출력만 선택하도록 빌드 스크립트를 수정했다. 로컬 identity·버전·아키텍처·실행 파일·지원 언어 검증, localization harness, Partner Center Submission 3 패키지 검증과 초안 저장을 완료했다. 로컬 파일 SHA-256은 `6AA8C70FC6D8224ECAD3FC9A2BE82F1F0142023B8042A3E75FB2348CCF5EF5E8`이다.
- 2026-10-25 확인: Submission 2에 한국어·영어 listing 설명 및 What's new를 저장했다. 합성 업무 데이터로 촬영한 새 캡처를 각 언어 listing에 추가했다. 기존 한국어 스크린샷 7장에 새 캡처 1장을 더했고, 영어 listing에는 캡처 1장을 등록했다. 언어 관리 화면에서 한국어와 영어 모두 `완료`로 확인했다. 업무·설정 파일은 촬영 후 원본 SHA-256과 일치하게 복원했다. 기존 개인정보 처리방침은 보존했다.
- 2026-10-25 확인: Partner Center에서 Submission 2 (`1152921505702226735`)를 인증에 제출했다. 제출 직후 제품 업데이트가 `인증 중`으로 표시됐다. 이 기록은 이후 제출의 현재 상태를 뜻하지 않는다.
- 로컬 `1.0.3.0` 설치·업데이트·제거·재설치 데이터 보존 검사는 `en-US` manifest 리소스 추가 전 후보에서 수행했다. manifest만 바뀐 최종 이중 언어 패키지의 재설치 검증은 아직 수행하지 않았다.
- 이전 로컬 설치 검증 당시 설치본은 Developer 서명 `1.0.3.0` 후보였다. 임시 자체 서명 인증서와 컴퓨터 신뢰는 테스트 후 정리했다. 최종 이중 언어 패키지의 로컬 재설치 확인과 Store 인증 제출은 별개의 검증 단계다.
- 1.0.5.0 업로드 패키지의 identity·version·publisher·x64·두 지원 언어를 2026-11-21 로컬에서 확인했다. 이 검사는 Partner Center의 현재 제출 상태나 인증 결과를 대신하지 않는다.
- 최종 이중 언어 패키지의 WACK 검사는 수행하지 않았다. Submission 4 `1.0.5.0`은 2026-11-21 사용자 확인에 따라 게시 완료됐다. WACK 검사는 별도로 완료되지 않았다.

## 패키지 빌드

Visual Studio의 MSIX Packaging Tools와 .NET 8 SDK가 설치된 Windows에서 실행한다.

```powershell
./scripts/package-store.ps1
```

`dotnet` 명령이 .NET 10 SDK를 선택하지 않으면 SDK에 포함된 `dotnet.exe`를 지정한다.

```powershell
./scripts/package-store.ps1 -DotNetExe 'C:\path\to\dotnet.exe'
```

스크립트는 Release x64 self-contained WAP 빌드를 수행하고, `.msixupload` 안의 MSIX를 임시 폴더에 풀어 identity·버전·아키텍처·실행 파일 경로를 확인한다. MSIX 빌드의 MakeAppx 패키징 단계도 manifest와 페이로드를 검증한다.

## 검증 범위와 남은 확인

- 확인 완료: .NET 10 WPF Release 빌드, x64 패키징, `.msixupload` 내부의 `.msix`와 `.appxsym`, MakeAppx unpack, Store identity·1.0.3.0 버전·x64 아키텍처·실행 파일 경로, WACK 전체 검사 및 DPI 인식.
- 현재 Visual Studio `ValidateAppxPackage` MSBuild 작업은 .NET CLI 호스트에서 `System.Security.Permissions` 어셈블리를 찾지 못해 실행하지 않는다. MakeAppx가 패키징 중 manifest 검증을 수행하고, 별도로 생성된 MSIX를 MakeAppx로 unpack해 확인한다.
- WACK 선택 검사인 차단 실행 파일 분석은 `Process.Start` 및 번들된 .NET/WPF 어셈블리의 API·문자열 참조를 보고한다. 앱은 경로 참조를 열 때 `Process.Start`를 사용하며, 보고된 항목에는 앱 코드뿐 아니라 런타임 DLL도 포함된다.
- 설치 수명주기 동안 사용자 프로필의 두 데이터 파일 해시가 유지되는 것은 확인했다. 패키지 앱을 직접 실행해 데이터 파일을 읽고 쓰는 런타임 경로까지 관찰하지는 않았다. 소스 경로와 full-trust manifest는 `%LOCALAPPDATA%\DeskFlow\workspace.json`을 사용하도록 구성되어 있다.
- `tests/LocalizationHarness`에서 임시 파일 경로를 사용해 `JsonWorkspaceStore` 저장·불러오기와 JSON 내보내기·가져오기를 검사한다. 업무 제목, Markdown 상세 메모, 라벨, 참조 경로가 보존되고 임시 `.tmp` 파일이 남지 않는 것을 확인한다.
- 실제 Store 서명 1.0.3.0 설치는 하지 않았다. 로컬 수명주기 검증은 자체 서명 Developer 패키지로 진행했으며, 테스트 인증서는 검증 후 제거했다. 당시 로컬 테스트 설치본은 Developer 서명 1.0.3.0이었다.
- 1.0.5.0 한국어·영어 What's new는 `docs/releases/2026-11-16-tavlo-1.0.5.0.md`에 기록했다. 2026-10-25 촬영된 기존 스크린샷만 존재하며, 1.0.5.0 기능을 보여주는 캡처 업로드 여부는 Partner Center에서 확인해야 한다.

## Microsoft 공식 문서

- [WPF/WinForms .NET 앱 MSIX 패키징](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/dotnet/package-app)
- [Store 업로드 패키지 형식](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/upload-app-packages)
- [MSIX 패키지 요구 사항](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/app-package-requirements?pivots=store-installer-msix)
- [Windows App Certification Kit](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-certification-process)
- [MSIX full-trust app 파일 시스템 동작](https://learn.microsoft.com/en-us/windows/msix/msix-containerization-overview)
