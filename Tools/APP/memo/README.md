# 라벨 메모

사용자가 직접 라벨 종류와 각 라벨의 정보 항목을 정하고, 라벨별 카드와 상세 메모를 관리하는 Android 앱입니다. 기본 라벨이나 기본 정보 항목은 없습니다.

## 기능

- 라벨명과 정보 항목 수·항목명을 직접 정하고, 저장된 항목을 추가·수정·삭제·순서 변경합니다.
- 라벨별 카드 색상을 지정하고, 카드 목록을 목록 또는 화면 크기에 맞는 그리드로 확인합니다.
- 라벨을 이름으로 검색·정렬하고, 라벨마다 카드를 추가·수정·삭제합니다.
- 카드 제목을 강조하고 정보 패널과 넓은 메모 패널을 좌우로 확인합니다. 새 카드 추가 때 선택 메모도 함께 저장할 수 있습니다.
- 카드 상세는 정보와 메모를 그룹으로 표시하며, 같은 라벨의 카드를 좌우로 이동합니다.
- 라벨·필드·카드·메모 삭제 시 삭제 범위를 확인합니다.

## 빌드

Windows에서 JDK 17과 Android SDK를 준비한 뒤 프로젝트 폴더에서 실행합니다.

```powershell
.\gradlew.bat :app:assembleDebug
New-Item -ItemType Directory -Force outputs | Out-Null
Copy-Item app\build\outputs\apk\debug\app-debug.apk outputs\PeopleNotes.apk
```

설치용 APK는 `outputs/PeopleNotes.apk`입니다. 디버그 서명 APK이므로 개발·개인 설치용입니다.
패키지 ID는 `com.vtoree.memo`이며 Android 6.0(API 23) 이상에서 설치할 수 있습니다.

## PC 에뮬레이터에서 확인

Android Studio의 Device Manager에서 Android Emulator를 실행한 뒤, 이 프로젝트 폴더의 PowerShell에서 설치하고 실행합니다.
아래 명령은 기본 Android SDK 경로를 사용합니다. SDK를 다른 위치에 설치했다면 `$adb` 경로를 바꿉니다.

```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
& $adb devices -l
& $adb install -r .\outputs\PeopleNotes.apk
& $adb shell monkey -p com.vtoree.memo 1
```

여러 기기나 에뮬레이터가 연결되어 있으면 설치·실행 명령에 `-s 기기ID`를 추가해 대상을 지정합니다.

## 자료 보관

카드와 설정은 앱 전용 내부 저장소의 Room 데이터베이스에 저장합니다. Android 앱 삭제 시 시스템이 앱 전용 자료를 삭제하며, 앱 백업과 기기 간 전송은 꺼져 있습니다.

설계와 UI 예시는 [`docs/design.md`](docs/design.md), [`docs/ui-mockup.html`](docs/ui-mockup.html)에 있습니다.
