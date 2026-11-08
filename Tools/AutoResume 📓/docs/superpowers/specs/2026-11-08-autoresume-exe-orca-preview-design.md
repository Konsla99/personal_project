# AutoResume 실행 파일과 Orca 브라우저 미리보기 설계

## 의도

AutoResume의 웹앱을 매번 터미널 명령으로 시작하지 않고 실행 파일로 열고, Orca에서 UI를 수정할 때 Orca 내장 브라우저에서 로컬 페이지를 바로 확인한다. 잡사이트 동기화는 기존 Chrome/Edge 확장 흐름을 유지한다.

## 목표와 제외 범위

- Windows 실행 파일 실행 시 로컬 웹앱 서버를 시작하고 `http://localhost:4173`을 연다.
- 실행 파일은 기본 브라우저를 연다. Chrome/Edge 확장 프로그램 연결과 기존 로그인 프로필을 사용하기 위함이다.
- Orca UI 개발 명령은 Vite dev server를 시작하고 같은 작업 공간의 Orca Browser 탭을 연다.
- 실행 패키지에서 .NET 런타임과 UI 정적 파일을 제공한다. 이력서 원문 경로와 개인 사이트 URL은 패키지에 넣지 않는다.
- `localhost:4173`을 개발·실행의 기준 origin으로 사용해 IndexedDB 저장소를 공유한다.
- Windows 로그인 시 자동 실행 등록, 공개 웹 호스팅, Orca Browser에서의 잡사이트 동기화는 범위 밖이다.

## 구현 접근

1. Electron 전체 앱: Node/Web 런타임은 포함되지만 Chrome 확장 프로그램 로그인·동기화 흐름이 Orca/Electron 창과 분리된다.
2. 실행 파일이 Node/Vite를 호출: 구현은 작지만 Node.js, npm 의존성, 저장소 체크아웃에 의존해 사용자 배포 패키지가 되지 않는다.
3. .NET self-contained 로컬 서버 실행 파일: Vite 빌드 UI와 로컬 설정 endpoint를 loopback에서 제공하고 Orca CLI로 미리보기 탭을 연다. Chrome/Edge 확장은 기존 origin과 통신한다.

선택한 접근은 3번이다. 공개 배포를 설정하지 않고도 Windows에서 실행 파일로 시작할 수 있고, 계정 쿠키나 사이트 로그인은 기존 Chrome/Edge에 남는다. 배포 폴더에는 실행 파일과 정적 `wwwroot`가 함께 들어가며, 개인별 원본·URL 설정은 별도 로컬 파일로 둔다.

## 계약과 제약

- 서버는 `localhost:4173` loopback에만 바인딩한다.
- 정적 파일은 패키지 `wwwroot`에서만 제공하고, `/__autoresume/sources` 및 `/__autoresume/site-urls`는 앱과 동일한 localhost origin 요청만 허용하며 `no-store`로 응답한다.
- 로컬 자료 경로는 Git ignore 대상 `autoresume.local.json`, 사이트 편집 링크는 기존 `site-urls.local.json`에서만 읽는다. 두 파일은 exe 패키지에 복사하지 않는다.
- Orca preview 개발 명령은 Orca 프로젝트 설정에서 현재 폴더와 일치하는 작업 공간을 찾아 기존 Browser 탭을 재사용하거나 새 탭을 만들고 포커스한다. 설정이 없으면 실행 디렉터리가 속한 작업 트리로 대체한다. 이 preview는 개발 중 시각 확인용이며 실제 AutoResume 사용과 사이트 sync는 Chrome/Edge에서 수행한다.
- 사용자가 실행 파일을 닫을 수 있도록 알림 영역 메뉴에서 로컬 서버를 종료한다.
