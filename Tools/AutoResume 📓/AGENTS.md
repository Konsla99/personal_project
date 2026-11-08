# AutoResume 작업 지침

## UI 변경 확인

- UI 레이아웃, 스타일 또는 상호작용을 바꾸면 프로젝트 루트에서 `npm run dev:orca`를 실행한다.
- AutoResume Orca 작업 공간의 Browser 탭에서 `http://localhost:4173` 화면을 확인하고, 수정한 화면 변화와 브라우저 오류를 살핀다. `dev:orca`는 해당 탭을 포커스하며, 캐시가 의심되면 Hard Reload를 한다.
- 개발 서버를 시작한 명령의 `Ctrl+C`로 종료한다. 기본 `npm run dev`와는 `localhost:4173` 포트를 공유하므로 둘을 함께 실행하지 않는다.

## 사용자 실행과 사이트 동기화

- 사용자가 실행하는 앱은 빌드 후 `dist/launcher/AutoResume.exe`다. 실행 파일, `wwwroot`, Windows runtime sidecar 파일이 있는 `dist/launcher` 폴더 전체를 함께 둔다.
- 실행 파일은 `localhost:4173`에서 로컬 앱을 열고 기본 브라우저를 시작한다. 지원 사이트 동기화는 확장 프로그램을 설치한 Chrome/Edge에서 수행한다.
- Orca Browser는 UI 미리보기용이다. Orca와 Chrome/Edge의 브라우저 프로필, IndexedDB 저장소 및 확장 설치 상태가 공유된다고 가정하지 않는다.
- 로컬 resume 경로와 사이트 URL은 `autoresume.local.json`, `site-urls.local.json`에서만 읽고 두 파일을 Git 또는 패키지에 넣지 않는다.
