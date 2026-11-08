# AutoResume 실행 파일과 Orca 미리보기

## 요구사항 확정

- Windows 실행 파일을 실행하면 로컬 AutoResume 앱이 시작되고 기본 브라우저에서 열린다.
- Orca에서 UI를 수정할 때 프로젝트의 내장 브라우저에서 결과를 확인할 수 있다.
- 이력서 내용은 원격 서버로 보내지 않고 브라우저 IndexedDB에 저장한다.

## 구현

- .NET 8 Windows 실행 파일이 `localhost:4173`에 정적 UI와 로컬 자료·사이트 URL endpoint를 제공한다. 서버 종료는 작업 표시줄 알림 영역의 AutoResume 메뉴에서 할 수 있다.
- `npm run build`는 `dist/launcher/AutoResume.exe`와 같은 폴더의 `wwwroot` 및 Windows 실행에 필요한 파일들을 만든다. 실행 시 Node.js는 필요하지 않다.
- 로컬 Markdown 경로와 편집 URL은 Git 무시 대상 `autoresume.local.json`, `site-urls.local.json`에 둔다. 두 설정 파일과 이력서 원문은 빌드 패키지에 포함하지 않는다.
- `npm run dev:orca`는 기존 AutoResume Vite 서버가 있으면 재사용하고, Orca 프로젝트 설정에서 현재 프로젝트 경로를 찾아 해당 Browser 탭을 재사용하거나 생성한 뒤 화면에 표시한다. 새 Vite 서버를 시작한 경우 `Ctrl+C`로 종료한다.
- Orca는 UI 검토용이다. 실제 사이트 입력은 Chrome/Edge 확장 프로그램 흐름을 사용하며, 브라우저별 IndexedDB 데이터는 서로 공유되지 않는다.

## 빌드 및 확인

- `npm test -- --run`: 13개 테스트 파일, 66개 테스트 통과.
- `npm run build`: TypeScript, Vite, 확장 ZIP 및 self-contained Windows 실행 파일 패키징 통과.
- `tests/launcher/launcher-smoke.ps1`: 앱 화면 HTTP 200, 로컬 Markdown 원본 4개, 사이트 URL 5개, endpoint `no-store`, 비허용 Origin HTTP 403 확인.
- Launcher smoke test는 `--no-browser` 옵션으로 창을 열지 않고 서버와 endpoint를 확인했다. 일반 실행에서는 기본 브라우저 열기를 호출하도록 구현했다.
- `node --check`: 확장 프로그램 JavaScript 9개 파일 통과. `extension/manifest.json` JSON 파싱 통과.
- `npm run dev:orca`: AutoResume Orca 작업 공간에서 `localhost:4173` 탭을 열고 재사용하는 흐름 확인. Orca Browser의 접근성 트리에서 화면 제목, 공통 이력서·사이트 매핑·백업 메뉴 및 초기 자료 화면을 확인했다.
- `git diff --check`: 통과.

## 미리보기 화면

![Orca Browser에서 실행한 AutoResume 미리보기](images/2026-11-08-autoresume-orca-preview.png)

## 범위와 한계

- 실제 로그인된 잡코리아·사람인·캐치·리멤버 폼에서의 호환성은 이 변경에서 검증하지 않았다. 확장 프로그램은 기존처럼 사용자가 시작한 요청에만 입력하며, 최종 사이트 저장은 사용자가 직접 한다.
- 원티드는 사전 허가 확인 전까지 계속 잠금 상태다.
- Windows 로그인 시 자동 실행과 공개 웹 호스팅은 이 변경에 포함하지 않았다.
