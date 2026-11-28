# 반도체 자료 허브 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 채용게시판에 반도체 직무 준비 자료를 5개 주제로 분류·검색하고, 확인 가능한 원문 페이지로 연결한다.

**Architecture:** 기존 정적 앱과 `data/jobs.json`의 `guides` 배열을 유지한다. 카드 데이터는 주제, 독립 요약, 출처, 확인일, 페이지 범위를 가진다. 화면은 기존 준비 자료 영역에 주제 필터·검색을 추가한다.

**Tech Stack:** HTML, CSS, Vanilla JavaScript, JSON, 생성형 PNG 도식.

**Spec:** [2026-11-28-semiconductor-resource-hub-design.md](../specs/2026-11-28-semiconductor-resource-hub-design.md)

## Global Constraints

- `data/jobs.json`만 공고와 자료의 원본으로 유지한다.
- 허가되지 않은 공고 본문·PDF 문구·이미지를 복사하거나 재게시하지 않는다.
- 공개 원문은 링크만 제공하고 `reuseStatus: "link_only"`로 구분한다.
- 광고 설정은 계속 비활성화한다.
- FlashMemory/Drive 내용은 독립된 레코드로 분할하고 원문을 확인하도록 연결한다.
- 직전 공고 수집 관련 지시는 TODO로 남기며, 권한 없는 출처에 수집 자동화를 실행하지 않는다.

## Review Focus

- JSON에서 설명·URL이 빠진 자료: 기본 설명·안전한 링크 처리 동작을 자료 데이터 정리 단계에서 확인한다.
- 입력 검색어의 대소문자/한글: 검색과 카테고리 필터 동작을 화면 검토 단계에서 확인한다.
- 5개 분류와 빈 결과: 동적 필터와 빈 결과 문구를 화면 검토 단계에서 확인한다.
- 긴 PDF 페이지 앵커와 FlashMemory 링크: 링크 원문·대상 URL이 레코드별로 일치하는지 자료 데이터 단계에서 확인한다.
- 작은 화면 및 이미지 대체텍스트: 반응형 화면 검토와 접근성 텍스트 확인 단계에서 확인한다.

---

### Task 1: TODO 및 자료 데이터 정리

**Files:**
- Create: `APP/job-board/TODO.md`
- Modify: `APP/job-board/data/jobs.json`
- Modify: `APP/job-board/AGENTS.md`

**Interfaces:**
- Produces `guides[]` 레코드 필드: `id`, `title`, `category`, `description`, `url`, `industry`, `sourceName`, `sourceUrl`, `sectionLabel`, `verifiedAt`, `reuseStatus`.
- `category` 허용값: `면접 준비`, `기업 정보`, `기술 학습`, `경험·교육`, `직무 탐색`.

- [x] 직전 스크래핑 자료 비교·인디스워크 검토·공식 채용 홈페이지 대안·도구화·권한 확인을 `TODO.md`로 기록한다.
- [x] FlashMemory 공개 페이지 및 PDF 목차를 주제별 개별 자료 레코드로 나누고, PDF 링크에는 `#page=<page>`를 붙인다.
- [x] 안내 요약은 독립된 문장으로 쓰고 출처와 확인일을 기록한다.
- [x] AGENTS 지침에 새 자료 필드와 링크 전용 출처 준수 규칙을 덧붙인다.

### Task 2: 자료 탐색 UI

**Files:**
- Modify: `APP/job-board/index.html`
- Modify: `APP/job-board/app.js`
- Modify: `APP/job-board/styles.css`

**Interfaces:**
- Consumes Task 1의 `guides[]` 스키마.
- Produces 검색 입력 `#guide-search`, 필터 컨테이너 `#guide-categories`, 결과 수 `#guide-result-count`, 카드 목록 `#guide-list`.

- [x] HTML 자료 영역에 설명, 검색 입력, 동적 카테고리 필터, 결과 수와 빈 결과 영역을 둔다.
- [x] `app.js` 상태에 선택된 카테고리와 검색어를 추가하고 `category`, `title`, `description`으로 자료를 필터링한다.
- [x] 카드에 출처명, 페이지 범위, 확인일을 표시하고 `url`로 링크를 생성한다.
- [x] 초기화 버튼과 필터 선택 상태(ARIA)를 구현한다.

### Task 3: 독립 생태계 도식

**Files:**
- Create: `APP/job-board/assets/semiconductor-ecosystem.png`
- Modify: `APP/job-board/index.html`
- Modify: `APP/job-board/styles.css`

**Interfaces:**
- Produces 독립적으로 구성한 semiconductor ecosystem illustration with descriptive `alt` text.

- [x] PDF 지도를 그대로 복사하지 않고 회사·공정 생태계 개념을 다르게 재구성한 도식을 자료 영역에 삽입한다.
- [x] 화면 너비에 맞게 크기를 제한하고 대체텍스트와 모바일 규칙을 적용한다.

### Task 4: 사용·출처 문서 갱신

**Files:**
- Modify: `APP/job-board/README.md`
- Modify: `docs/취준게시판_최소기능_구현계획.md`
- Modify: `docs/취준게시판_사전설계.md`
- Create: `docs/superpowers/specs/2026-11-28-semiconductor-resource-hub-design.md`
- Create: `docs/superpowers/plans/2026-11-28-semiconductor-resource-hub.md`

- [x] 자료 허브, 원문 링크 전용 처리, PDF 다운로드 제한, 미구현 스크래핑 TODO를 명시한다.
- [x] 변경된 JSON 구문을 확인하고 로컬 정적 페이지에서 자료 검색·카테고리·링크·빈 결과·이미지 표시를 살펴본다. 별도 테스트 스위트는 추가하거나 실행하지 않는다.
