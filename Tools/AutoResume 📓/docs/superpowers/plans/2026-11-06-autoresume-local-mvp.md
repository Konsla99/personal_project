# AutoResume 로컬 MVP Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 사용자의 이력서와 편집 가능한 선택안을 브라우저에 계속 저장하고, 공통 섹션을 다섯 채용 사이트에 매핑하는 로컬 웹앱을 만든다. 브라우저 확장 프로그램의 페이지 읽기·입력·저장은 각 사이트 정책상 허용이 확인된 경우에만 활성화한다.

**Architecture:** React 웹앱은 공통 이력서, 출처가 있는 섹션 대안, 프로필 선택안, 사이트별 선택안 조합을 IndexedDB에 저장한다. 개발 모드의 localhost 서버는 지정된 네 Markdown 파일을 첫 미리보기에 읽어 주며, 정적 빌드에서는 사용자가 파일을 직접 선택한다. Manifest V3 확장 프로그램은 localhost 앱에서 온 사용자 요청만 받는다. 모든 사이트의 공통 섹션 매핑을 제공하되, Wanted는 사전 허가 확인 전까지 페이지 권한을 받지 않는다. 나머지 네 사이트에서는 사용자가 검사·적용을 명시한 경우에만 레이블이 일치하는 입력란을 채운다. 사이트 저장은 사용자가 직접 한다. 확장 프로그램은 Chrome/Edge에서 자체 실행되므로 Codex CLI나 Computer Use에 의존하지 않는다.

**Tech Stack:** React, TypeScript, Vite, browser IndexedDB, Chrome/Edge Manifest V3, Vitest, jsdom.

**Spec:** `docs/features/resume-management-sync.md`

## Global Constraints

- 첫 버전은 브라우저 IndexedDB에 자동 저장한다.
- 저장 범위는 현재 브라우저 프로필이다. 다른 기기나 브라우저와 자동 동기화하지 않는다.
- 원본 폴더와 파일은 읽기만 하며 수정하지 않는다.
- 개인 자료를 배포 패키지에 포함하지 않는다.
- 잡사이트 비밀번호와 인증 정보는 수집하거나 저장하지 않는다.
- 사이트 제공 공식 API를 통한 프로필 수정은 하지 않는다.
- 유료 AI API를 사용하지 않는다.
- 다섯 사이트는 잡코리아, 사람인, 캐치, 리멤버, 원티드다.
- 개발 모드에서는 지정된 네 원본 Markdown 파일을 localhost가 미리보기에 제공한다. 정적 빌드에서는 사용자가 네 파일을 순위별로 선택한다. 원격 서버에 보내지 않으며 빌드·확장 패키지에 넣지 않는다.
- 원본 파일의 빈 필드·템플릿 안내·예시 문구는 실제 이력서 값으로 가져오지 않는다. 수정 시각으로 값을 우선하지 않는다.
- 잡코리아·사람인·캐치·리멤버는 사용자가 본인 이력서 동기화를 직접 시작한 경우에만 필드 매핑·입력·저장을 수행한다. 타 회원·채용공고 데이터 수집, 자동 로그인, CAPTCHA 우회, 백그라운드 대량 요청은 하지 않는다.
- Wanted 약관은 사전 허락 없는 자동 게시를 금지하므로, 서면 허가가 확인되기 전에는 Wanted 페이지 자동 입력·저장을 차단하고 매핑·복사만 제공한다.
- 배포 패키지와 저장소에 사용자의 개인 이력서 원문·기본안을 넣지 않는다.

## Review Focus

- 예상하지 못한 Markdown 제목이나 형식: 원문과 출처를 보존하고 검토 필요로 둔다. Task 2 가져오기 테스트에서 보장한다.
- 같은 섹션의 서로 다른 문안: 자동 병합하지 않고 별도 대안으로 보존한다. Task 2 가져오기 테스트에서 보장한다.
- 손상되거나 다른 버전의 JSON 백업: 현재 저장 데이터를 덮어쓰지 않고 오류를 표시한다. Task 2 저장소 테스트에서 보장한다.
- 빈 값·템플릿 안내·예시 문구: 초기 기본안에서 제외하고 원문/출처와 함께 검토 가능하게 둔다. Task 2 가져오기 테스트에서 보장한다.
- Wanted 사전 허가가 없는 상태, 허용되지 않은 출처·사이트 URL, 레이블 없는 필드, 알 수 없는 편집 화면: 해당 사이트 페이지를 열거나 값을 입력·저장하지 않고 차단 사유를 반환한다. Task 4·5 테스트에서 보장한다.
- 나머지 네 사이트: 사용자의 직접 동기화 요청 없이 탭을 열지 않고, 편집 폼 밖의 데이터는 읽지 않는다. Task 4·5 테스트에서 보장한다.
- IndexedDB 삭제 또는 다른 브라우저로 이동: JSON 백업에서 프로필, 선택안, 매핑, 출처를 복원한다. Task 2 저장소 테스트와 Task 6 수동 확인에서 보장한다.

## Technical References

- Chrome 웹페이지-확장 프로그램 메시지: https://developer.chrome.com/docs/extensions/develop/concepts/messaging
- Chrome localhost 및 포트별 match pattern: https://developer.chrome.com/docs/extensions/develop/concepts/match-patterns
- Chrome tabs API 권한 범위: https://developer.chrome.com/docs/extensions/reference/api/tabs
- Wanted 개인회원 약관: https://help.wanted.co.kr/hc/ko/articles/60842177334041-%EA%B0%9C%EC%9D%B8%ED%9A%8C%EC%9B%90-%EC%9D%B4%EC%9A%A9%EC%95%BD%EA%B4%80-2026-08-06-%EB%B3%B8
- Remember 서비스 약관: https://page.rememberapp.co.kr/terms/service?locale=kr
- Catch 이용약관: https://www.catch.co.kr/Member/AccessTerms
- Saramin 개인회원 약관: https://m.saramin.co.kr/index/clause?target=location
- JobKorea 개인회원 약관: https://m.jobkorea.co.kr/Service_JK/Provision_LOC.asp

---

### Task 1: 로컬 앱과 확장 프로그램 골격

**Files:**
- Create: `package.json`, `index.html`, `vite.config.ts`, `tsconfig.json`, `.gitignore`, `README.md`
- Create: `src/main.tsx`, `src/App.tsx`
- Create: `extension/manifest.json`, `extension/src/service-worker.js`, `scripts/package-extension.mjs`

**Interfaces:**
- Produces: 웹앱 개발 서버는 http://localhost:4173, 로컬 preview 서버는 http://127.0.0.1:4173에서 실행한다. 확장 프로그램의 externally_connectable.matches는 두 loopback origin만 허용하고, 사이트 host_permissions와 content script matches는 다섯 대상 host만 허용한다. 탭 URL 전체를 읽는 tabs 권한은 요청하지 않는다.
- Produces: `npm run dev`, `npm run build`, `npm run package:extension`, `npm run test` 명령을 제공한다. `npm run build`는 웹앱과 확장 프로그램 ZIP을 모두 만든다.

- [ ] **Step 1: 앱 실행과 확장 프로그램 패키징의 기본 구조를 만든다**

`package.json`에 React, TypeScript, Vite와 Vitest/jsdom 개발 의존성을 등록한다. Vite 서버는 localhost의 4173 포트를 고정하고, 확장 프로그램 패키저는 `extension/`의 런타임 파일만 ZIP으로 만든다. `.gitignore`는 `node_modules/`, 빌드 산출물, `.env.local`, 개인 이력서 데이터를 제외한다.

- [ ] **Step 2: 기본 앱과 확장 프로그램을 빌드한다**

Run: `npm run build`
Expected: 오류 없이 웹앱 산출물과 확장 프로그램 ZIP이 생성된다.

### Task 2: 이력서 모델, Markdown 가져오기, 로컬 저장

**Files:**
- Create: `src/features/profile/model.ts`, `src/features/profile/repository.ts`
- Create: `src/features/import/markdown-import.ts`, `src/features/import/section-mapping.ts`
- Create: `src/features/backup/json-backup.ts`
- Create: `tests/unit/markdown-import.test.ts`, `tests/unit/repository.test.ts`, `tests/unit/json-backup.test.ts`

**Interfaces:**
- Produces: `ResumeSectionId`, `SourceRef`, `SectionVariant`, `ProfilePreset`, `SiteId`, `SiteConfig`, `ResumeWorkspace` 타입을 `model.ts`에서 내보낸다.
- Produces: `ResumeSectionId`는 `profile | selfIntroduction | career | education | skills | experience | projects | unclassified`, `SiteId`는 `jobkorea | saramin | catch | remember | wanted`로 고정한다. `ResumeWorkspace`는 `schemaVersion`, 섹션 대안, 프로필 선택안, 사이트 설정, extension ID, 동기화 이력을 가진다.
- Produces: `CanonicalFieldId`는 `name | email | phone | location | github | blog | headline | introduction | careerSummary | organization | department | role | period | institution | degree | major | skills | responsibilities | achievements | category | objective | details | technologies`다. `SourceRef = { sourceLabel: string; fileName: string; headingPath: string[]; modifiedAt: number }`, `ResumeField = { id: string; key: CanonicalFieldId | custom:<label>; label: string; value: string; sourceRefs: SourceRef[] }`, `ResumeEntry = { id: string; title: string; fields: ResumeField[]; rawMarkdown: string; sourceRefs: SourceRef[] }`, `SectionVariant = { id: string; sectionId: ResumeSectionId; label: string; entries: ResumeEntry[]; sourceRefs: SourceRef[] }`, `ProfilePreset = { id: string; name: string; sectionVariantIds: Partial<Record<ResumeSectionId, string>> }`, `SiteConfig = { siteId: SiteId; editUrl: string; presetId: string; enabledSections: ResumeSectionId[]; fieldMappings: Record<string, string> }`를 사용한다. 미인식 필드 키는 `custom:<정규화된 원문 라벨>`로 저장한다.
- Produces: `ImportPreview = { variants: SectionVariant[]; duplicateCandidates: Array<{ firstVariantId: string; secondVariantId: string }>; conflicts: FieldConflict[]; sourceOrder: SourceRef[] }`. `importMarkdownFiles(files: File[]): ImportPreview`는 문서별 구조화 필드, 원문, 출처, 중복 후보와 필드 충돌을 반환한다. `createInitialPreset(preview): ResumeWorkspace`는 지정된 소스 순서에서 첫 번째 비어 있지 않은 실제 값을 기본안에 넣고, 다른 값은 별도 대안으로 보존한다. 수정 시각으로 선택 우선순위를 만들지 않는다.
- Produces: `loadWorkspace(): Promise<ResumeWorkspace | null>`, `saveWorkspace(workspace): Promise<void>`, `exportWorkspace(workspace): Blob`, `importWorkspace(file): Promise<ResumeWorkspace>`를 제공한다.

- [ ] **Step 1: 공통 모델과 Markdown 가져오기 테스트를 작성한다**

`기본안`이 지정된 4개 파일 순서를 기본 우선순위로 삼아 각 키의 첫 비어 있지 않은 실제 값을 선택하고, 뒤 소스의 충돌 값은 별도 대안으로 보존하는지 검증한다. 빈 필드와 입력 안내·예시 문구는 값으로 가져오지 않는다. 개인 프로필·자기소개·경력·학력·기술·경험·프로젝트 섹션을 인식하고 `AI 활용 및 워크플로우`를 경험으로 분류하는지 검증한다. 레이블 alias는 `이름/name`, `이메일/email`, `전화번호/phone`, `거주지/location`, `깃허브/github`, `소속/organization`, `부서/소속 부서/department`, `직무/직급·역할/role`, `기간/재직 기간/period`, `수행 업무/responsibilities`, `주요 성과/성과/achievements`, `프로젝트 목적/objective`, `상세 기능 소개/details`, `사용 기술/technologies`를 확인한다. 값 비교는 Unicode NFC 정규화, 앞뒤 공백 제거, 각 줄 내부 연속 공백 축약 후 수행한다. 동일 후보는 삭제하지 않고 중복 표시하며, 알 수 없는 제목·필드도 원문 및 출처를 보존한다.

- [ ] **Step 2: 가져오기 테스트가 실패하는지 확인한다**

Run: `npm run test -- tests/unit/markdown-import.test.ts`
Expected: 가져오기 모듈이 아직 없어 실패한다.

- [ ] **Step 3: 모델과 로컬 Markdown 변환을 구현한다**

H2 제목은 표준 섹션으로 분류하고 H3/H4 제목은 경력·프로젝트 등의 항목 경로로 보존한다. Markdown 라벨 값을 `ResumeField`로 읽고 표준 alias만 canonical key에 연결한다. 미인식 라벨은 사용자 정의 key로 보존하며, 교육처럼 라벨 없이 작성된 본문·표·목록은 `rawMarkdown`과 검토 가능한 entry로 남긴다. `SourceRef`는 사용자가 지정한 출처 라벨, 파일명, 제목 경로, 파일 수정 시각을 보존해 두 `portfolio_input.md` 파일도 구별한다. 기본 소스 순서는 `Konsla99.git.io/portfolio_input.md`, `Konsla99.git.io/other_input.md`, `AI/ppt/input/portfolio_input.md`, `AI/ppt/input/portfolio_AI_input.md`다. 가져오기 화면에서 순서를 바꿀 수 있고 앱은 파일 내용을 서버로 전송하지 않는다.

- [ ] **Step 4: 가져오기 테스트를 통과시킨다**

Run: `npm run test -- tests/unit/markdown-import.test.ts`
Expected: 섹션 분류, 필드 alias 연결, 지정 소스 우선순위, 공란/템플릿 제외, 충돌 대안·중복 표시, 미분류 필드·원문 보존 검증이 통과한다.

- [ ] **Step 5: IndexedDB와 JSON 백업 테스트를 작성한다**

저장소 테스트는 재초기화 후 데이터가 유지되는 것, 잘못된 파일에서 현재 데이터가 보존되는 것, 출처와 사이트 매핑이 백업 왕복에서 유지되는 것을 확인한다.

- [ ] **Step 6: 저장소와 백업 테스트를 먼저 실행한다**

Run: `npm run test -- tests/unit/repository.test.ts tests/unit/json-backup.test.ts`
Expected: 아직 구현되지 않은 저장소와 JSON 백업에서 실패한다.

- [ ] **Step 7: IndexedDB 저장과 JSON 백업·복원을 구현한다**

저장소는 `ResumeWorkspace`를 브라우저 IndexedDB에 저장한다. JSON 가져오기는 `schemaVersion`과 필수 필드를 검증한 후에만 현재 데이터를 교체한다. 브라우저 데이터베이스를 새로 열어도 프로필과 선택안이 복원되어야 한다.

- [ ] **Step 8: 저장소와 백업 테스트를 통과시킨다**

Run: `npm run test -- tests/unit/repository.test.ts tests/unit/json-backup.test.ts`
Expected: IndexedDB 저장·복원 및 잘못된 JSON의 무손실 거부 검증이 통과한다.

### Task 3: 단일 편집 화면과 선택안 관리

**Files:**
- Create: `src/features/resume/ResumeWorkspacePage.tsx`, `src/features/resume/SectionEditor.tsx`
- Create: `src/features/resume/PresetEditor.tsx`, `src/features/resume/SiteMappingPanel.tsx`
- Create: `src/features/backup/BackupControls.tsx`
- Create: `tests/unit/resume-workspace.test.tsx`
- Modify: `src/App.tsx`

**Interfaces:**
- Consumes: Task 2의 `ResumeWorkspace`, `saveWorkspace`, `importMarkdownFiles`, JSON 백업 계약.
- Produces: 한 화면에서 섹션 편집, 대안 복제·추가·이름 변경·삭제, 프로필 선택안 조합, 사이트별 편집 URL·적용 선택안·섹션 선택, 가져오기 미리보기, JSON 백업을 제공한다.

- [x] **Step 1: 화면 동작 테스트를 작성한다**

`tests/unit/resume-workspace.test.tsx`는 기본안의 경력 기간·직무 저장 및 재열기, 독립 선택안 복제, 다섯 사이트별 프로필 선택, 섹션 대안 선택, 네 Markdown 파일의 미리보기와 출처·충돌·중복 표시를 synthetic 자료로 확인한다.

- [x] **Step 2: 화면 테스트를 실행해 기대한 실패를 확인한다**

초기 실행에서 오래된 IndexedDB 저장 요청의 성공 응답이 최신 편집의 `저장 중` 표시를 `저장됨`으로 덮는 회귀가 재현되었다. 화면 자체는 이 체크아웃에 이미 구현되어 있어, 계획의 원래 “편집 화면이 없음” 예상은 적용되지 않았다.

- [x] **Step 3: 편집·선택안·사이트 매핑 화면을 구현한다**

기존 편집 화면에 저장 세대 번호를 추가해 최신 편집 뒤 도착한 이전 성공·오류 응답이 저장 상태를 바꾸지 않게 했다. 섹션 대안은 이름을 바꾸거나 삭제할 수 있으며, 삭제 전 참조 영향을 확인하고 삭제 시 원본 문서·출처를 보존한다. 입력은 기존처럼 300ms 디바운스로 IndexedDB에 저장한다.

- [x] **Step 4: 화면 테스트를 통과시키고 로컬 실행 상태를 확인한다**

Run: `npm run test -- tests/unit/resume-workspace.test.tsx`
Expected: 편집 저장·재열기, 복제, 이름 변경·삭제·취소, 사이트별 선택, 가져오기 미리보기 검증이 통과한다. **9개 UI 테스트 통과.**

Run: `npm run test`, `npm run build`, local loopback preview HTTP audit.
Expected: 전체 테스트와 웹앱·확장 빌드 통과, `localhost:4173`과 `127.0.0.1:4173`의 앱 및 로컬 원본 endpoint 응답 확인. 사용자 브라우저의 실제 화면 캡처는 Task 6에 남아 있다.

### Task 4: 웹앱-확장 프로그램 메시지와 안전한 동기화 흐름

**Files:**
- Create: `src/features/sync/protocol.ts`, `src/features/sync/extension-client.ts`, `src/features/sync/SyncReviewPanel.tsx`
- Modify: `extension/manifest.json`, `extension/src/service-worker.js`
- Create: `extension/src/policy-registry.js`
- Create: `tests/unit/sync-client.test.ts`

**Interfaces:**
- Produces: `SyncRequest = { requestId: string; mode: 'inspect' | 'apply'; siteId: SiteId; editUrl: string; sections: SectionPayload[] }`, `SyncResult = { requestId: string; siteId: SiteId; status: SyncStatus; fieldResults: FieldResult[]; message: string }`를 정의한다.
- Produces: `FieldResult = { sectionId: ResumeSectionId; entryId: string; fieldKey: string; targetLabel: string; proposedValue: string; status: FieldStatus }`. `SyncStatus`는 `ready | unsupported | validation-error | saved | manual-step | policy-blocked | failed`, `FieldStatus`는 `ready | unsupported | validation-error | skipped`다. `SitePolicyStatus`는 `user-directed | permission-required`이며 앱에서 임의 변경할 수 없는 코드 정책 레지스트리로 관리한다.
- Consumes: `SiteId`와 사이트별 허용 host 목록은 Task 2의 모델 계약을 따른다. 앱 출처는 `http://localhost:4173` 또는 `http://127.0.0.1:4173`이다.

- [ ] **Step 1: 메시지·출처 검증 테스트를 작성한다**

등록 앱 출처의 요청만 수락되는 것, 허용되지 않은 출처·host에서는 탭을 열지 않는 것, Wanted는 `permission-required`라 탭 생성·DOM 접근 전에 `policy-blocked`로 끝나는 것, 다른 네 사이트는 직접 요청이 있을 때만 본인 편집 폼 작업을 수행하는 것, 사이트 요청이 순서대로 처리되고 한 사이트 실패 후 다음 결과도 기록되는 테스트를 작성한다.

- [ ] **Step 2: 연결 테스트를 실행해 기대한 실패를 확인한다**

Run: `npm run test -- tests/unit/sync-client.test.ts`
Expected: 동기화 클라이언트와 출처 검증이 아직 없어 실패한다.

- [ ] **Step 3: 요청·검토·결과 흐름을 구현한다**

확장 프로그램은 `http://localhost:4173` 또는 `http://127.0.0.1:4173`에서 온 요청만 받고 허용된 사이트 host와 정책 상태를 재검증한다. Wanted가 `permission-required`면 어떤 페이지 정보도 읽지 않고 `policy-blocked`를 반환한다. 다른 네 사이트는 사용자가 `inspect`를 누른 경우 편집 화면을 열고, 검사 결과 확인 후 `apply`를 별도로 선택했을 때만 레이블이 일치하는 입력란을 채운다. 기존 개인정보 입력값은 수집하지 않으며 사이트에서 최종 검토와 저장은 사용자가 직접 한다. extension ID는 사용자가 확장 관리 화면에서 확인해 앱 설정에 등록한다. 사이트별 요청은 사용자가 선택한 순서대로 처리하고 결과 이력을 저장한다.

- [ ] **Step 4: 연결 테스트를 통과시킨다**

Run: `npm run test -- tests/unit/sync-client.test.ts`
Expected: 허용 출처·host, inspect 무변경, 순차 처리, 부분 실패 기록 검증이 통과한다.

### Task 5: 다섯 사이트 매핑과 자동화 정책 게이트

**Files:**
- Create: `extension/src/content.js`, `extension/src/adapters/common.js`
- Create: `extension/src/adapters/jobkorea.js`, `saramin.js`, `catch.js`, `remember.js`, `wanted.js`
- Create: `tests/unit/site-adapters.test.ts`, `tests/fixtures/site-forms/*.html`

**Interfaces:**
- Consumes: Task 4의 `SyncRequest`, `SyncResult`, `FieldResult` 계약.
- Produces: `SectionPayload = { sectionId: ResumeSectionId; variantId: string; entries: ResumeEntry[] }`. 다섯 어댑터는 공통 섹션의 사이트별 매핑 미리보기를 제공한다. `inspect(document, sections)`와 `apply(document, sections)`는 정책 상태가 `user-directed`인 사이트에서만 DOM에 접근하며 `permission-required`는 `policy-blocked`로 처리한다.
- Produces: 정책 레지스트리의 기본 상태는 잡코리아·사람인·캐치·리멤버 `user-directed`, 원티드 `permission-required`다. Wanted의 사전 서면 허가를 받으면 근거를 검토하고 코드 레지스트리를 갱신한다.
- Produces: 사이트 host allowlist는 `https://www.jobkorea.co.kr/*`, `https://www.saramin.co.kr/*`, `https://www.catch.co.kr/*`, `https://profile.rememberapp.co.kr/*`, `https://www.wanted.co.kr/*`다.

- [ ] **Step 1: 다섯 사이트의 폼 fixture 테스트를 작성한다**

다섯 사이트 각각의 대상 섹션·필드 매핑 미리보기를 fixture로 검증한다. Wanted는 `permission-required`일 때 URL을 열거나 DOM을 읽지 않는지 검증한다. 나머지 네 사이트는 사용자가 동기화를 직접 시작한 경우 본인 편집 폼의 레이블을 확인하고 대상 필드만 다루는지 검증한다. 실제 로그인 화면을 관찰할 수 없거나 레이블·필수 필드·저장 동작을 식별하지 못하면 실제 페이지 호환성을 미검증으로 표시하고 `unsupported` 또는 `manual-step`을 반환한다. 비어 있거나 미선택인 값은 건너뛰고 글자 수 제한을 넘으면 `validation-error`를 반환한다.

- [ ] **Step 2: 어댑터 테스트를 실행해 기대한 실패를 확인한다**

Run: `npm run test -- tests/unit/site-adapters.test.ts`
Expected: 사이트 어댑터가 아직 없어 실패한다.

- [ ] **Step 3: 공통 필드 탐색과 다섯 사이트 어댑터를 구현한다**

앱 화면에서는 다섯 사이트별 공통 섹션·필드 매핑을 모두 보여주고 선택안별 복사 기능을 제공한다. 확장 프로그램은 네 사이트에서 사용자가 시작한 요청에만 content script를 통해 본인 편집 폼을 조작한다. Wanted는 사전 허가가 확인되기 전 차단한다. 지원 사이트에서는 `label[for]`, 연결된 `<label>`, `aria-label`, placeholder의 명시적 레이블 별칭으로 필드를 찾는다. 레이블이 없거나 필드가 모호하면 입력을 중단한다. `input`, `textarea`, `select` 이벤트와 길이·형식 검증을 처리하며 사이트의 최종 저장은 사용자가 직접 한다.

- [ ] **Step 4: 어댑터 테스트와 웹앱·확장 빌드를 통과시킨다**

Run: `npm run test -- tests/unit/site-adapters.test.ts`
Expected: 다섯 사이트의 인식·제안과 미지원 폼 무변경 검증이 통과한다.

Run: `npm run build`
Expected: 웹앱과 확장 프로그램이 오류 없이 패키징된다.

### Task 6: 로컬 배포 안내와 MVP 검토 자료

**Files:**
- Modify: `README.md`
- Create: `docs/releases/2026-11-06-local-mvp.md`
- Create: `docs/releases/images/autoresume-local-mvp.png`

**Interfaces:**
- Produces: 로컬 서버 실행, 확장 프로그램 설치, extension ID 연결, Markdown 네 파일 가져오기, JSON 백업·복원, 사이트별 동기화 절차를 문서화한다.
- Produces: 릴리즈 노트는 확정 요구사항, 구현 완료, 검증 완료, 로그인된 사이트에서 추가 확인이 필요한 항목을 구분한다.

- [ ] **Step 1: 로컬 설치와 개인정보 범위를 문서화한다**

`README.md`에 `npm ci`, `npm run dev`, `npm run build`, 확장 프로그램 로드 방법, 다섯 URL 등록 방법, 첫 자료 가져오기 순서를 기록한다. 이력서 원문과 사이트 URL은 IndexedDB에만 저장되고 저장소·빌드 기본 파일에는 포함되지 않는다고 명시한다.

- [ ] **Step 2: 앱을 실행하고 로컬 흐름을 확인한다**

Run: `npm run test`
Expected: 전체 단위 테스트 통과.

Run: `npm run build`
Expected: 웹앱 산출물과 확장 프로그램 패키지 생성.

수동 확인: 네 파일 선택, 첫 `기본안`과 대안 검토, 한 섹션 수정, 새로고침, JSON 내보내기·가져오기, 사이트별 선택안 설정, 확장 프로그램 연결, 다섯 사이트 매핑 미리보기, 네 사이트 동기화 흐름, Wanted 사전 허가 미확인 상태의 차단·복사 기능. 실제 로그인 화면을 확인하지 못한 사이트는 릴리즈 노트에 미검증으로 표시한다.

- [ ] **Step 3: 실행 화면을 캡처하고 릴리즈 노트를 완성한다**

`@Computer-Use`로 실제 로컬 편집 화면을 캡처해 `docs/releases/images/autoresume-local-mvp.png`에 저장한다. 다섯 사이트의 실제 로그인 화면 검증을 수행하지 못한 경우 사이트별 미검증 상태를 릴리즈 노트에 남긴다.

## Review Focus — 2026-11-07

- IndexedDB 저장은 예상 `updatedAt` revision과 원자적으로 비교해 다중 탭의 낡은 자동 저장 및 `pagehide` flush가 최신 데이터를 덮지 못하게 한다. 브로드캐스트는 경고에 사용하고 IndexedDB 비교가 최종 차단이다.
- 사이트 적용은 검사된 `siteId`, 편집 URL, 섹션 payload, inspection ID, 탭 URL, 폼 요소와 입력값 fingerprint가 계속 일치하는 경우에만 허용한다. 앱의 이력서·선택안·매핑이 검사 뒤 변경되면 해당 검토를 폐기한다.
- 경력 병합은 정규화된 실제 근무 기간 기준으로 대응한다. 학력 구조화 필드에도 템플릿 필터를 적용하고, URL Markdown 링크의 주소를 보존하며, 알 수 없는 H1 이후 내용은 미분류로 둔다.
- 사이트 필드 매핑은 섹션별 키와 기존 전역 키 fallback을 사용한다. 저장 순번은 현재 반복 입력 수 안에서 고유하게 유지하며, 둘 이상의 이력서 필드가 같은 DOM 입력란을 찾으면 모두 적용하지 않는다.
