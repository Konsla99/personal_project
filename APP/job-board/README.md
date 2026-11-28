# 커리어맵 최소 기능

채용 공고, 취업 준비 자료, 커뮤니티를 각각 별도 페이지에서 이용하는 웹 앱이다. 화면은 호스트에 독립적인 HTML/CSS/JavaScript와 JSON으로 구성한다. 커뮤니티 게시물을 여러 방문자가 공유하려면 Cloudflare Pages Functions와 D1을 연결한다.

## 구현 범위

- 공고 제목·회사·직무·역량 검색, 산업군·직무 카테고리·경력 구분·고용 형태 필터
- 직무별·산업별 분류와 키워드 그룹 탐색
- 공고 상세의 운영자 요약, 확인일, 원문 출처, 실제 지원 링크, 관련 자료
- 공통 내비게이션이 있는 서비스 홈, 공고 목록, 취업 자료 목록, 커뮤니티 페이지
- 커뮤니티: 자유 이야기·취업 TIP·자료/공고 질문 및 회사별 질문, 서버 모드에서 승인 후 공개·신고 접수
- 정적 서버 단독 실행에서는 브라우저 로컬 저장 시연으로 동작
- AdSense 광고 슬롯은 목록·상세 페이지에 준비했으며 `config.js` 기본 비활성화 상태로 분리. 승인된 게시자 ID와 광고 단위 ID가 들어오기 전에는 광고 스크립트를 불러오지 않는다.

## 페이지 구성

| 경로 | 역할 |
|---|---|
| `index.html` | 서비스 홈과 세 기능으로 이동하는 허브 |
| `jobs.html` | 채용 공고 목록과 검색·필터 |
| `resources.html` | 전체 산업의 취업 준비 자료와 분야·주제 필터 |
| `community.html` | `?board=general`, `?board=tip`, `?board=resource` 게시판; `?company=`로 회사별 질문 |
| `job.html` | 채용 공고 상세 |
| `guide.html` | 취업 준비 자료 상세 |

공고와 준비 자료 목록은 `data/jobs.json`을 함께 사용한다. `app.js`는 페이지에 있는 목록 UI만 초기화한다. 모든 화면의 내비게이션에서 서비스 홈, 공고, 자료, 커뮤니티로 이동할 수 있다.

`data/jobs.json`에는 화면 예시용 가상 공고 3건과 실제 공고 1건이 있다. 실제 공고는 IN THIS WORK의 에코마케팅 게시글을 확인해 별도 문장으로 요약하고 공식 지원 페이지와 학습 자료를 연결했다. 상태와 조건은 `verifiedAt` 기준으로 달라질 수 있으므로 지원 전 공식 페이지에서 다시 확인한다. 이 실제 공고는 출처의 재게시·상업 이용 권한을 확인하기 전까지 시연 자료로만 둔다. 원문 이미지는 허가 전까지 사이트에 복제하지 않고, 상세 화면에서 원문 페이지를 열어 확인할 수 있게 한다.

공고 자동 수집은 아직 구현하지 않았다. 승인된 출처만 Codex computer use로 확인해 `data/jobs.json`을 갱신하는 방식으로 시작한다. Codex가 이 저장소에서 공고 갱신을 요청받으면 [.agents/skills/job-board-updater/SKILL.md](../../.agents/skills/job-board-updater/SKILL.md)를 따른다. 출처별 접근·요약·이미지·상업 이용 권한은 [data/source-policy.json](data/source-policy.json)에 기록하며, `pending`인 출처는 수집하거나 운영 공고로 게시하지 않는다. 현재 IN THIS WORK는 권한 확인 대기, 사람인은 명시적 사전 동의가 확인되기 전 자동 접근 금지 상태다. 기본 데이터 규칙은 [AGENTS.md](AGENTS.md)에 있다.

## 취업 준비 자료

`resources.html`에서 분야와 준비 주제를 각각 고르고 제목·키워드로 검색한다. 2026-11-28 현재 본문 107개(공통 3개, 반도체·전자 56개, 자동차·방산·조선·가전 48개)를 제공한다. 추가 4개 산업은 업종별 개요·기업 글 16개와 직무별 학습 글 32개(각 산업 8개)로 구성한다. 전체 중 37개는 개별 회사 사업과 직무 탐색 글이다. 각 카드를 선택하면 `guide.html`에서 본문, 연습 질문, 참고 출처와 관련 자료를 읽을 수 있다. 네 산업 개요에는 독립 제작한 설명 그림을 표시하고, 32개 직무 글에는 반응형 업무 흐름 도식을 제공한다. 반도체·전자 생태계 그림은 기존대로 해당 분야 개요에 표시한다. 자료 페이지 광고 위치와 출처별 상업 이용 권한 확인은 [TODO.md](TODO.md)에서 관리한다.

자료 목록은 `data/jobs.json`의 `guides`에, 본문은 `data/guides/`의 분야·주제별 JSON에 둔다. 목록의 `contentFile`과 `id`로 본문을 찾는다. 각 본문은 `intro`, `sections`, `sources`, `related`를 사용하며 선택적으로 `figure`와 단계별 `diagram`을 포함한다. 새 자료를 추가할 때는 목록의 고유 ID와 본문 파일의 ID를 일치시키고 관련 자료 ID와 출처를 확인한다. 기업 정보·기술 학습·경험·교육·직무·면접 자료는 독립 글로 유지한다. 산업 개념 그림은 직접 제작하고 대체 텍스트를 제공한다. 직무 흐름은 텍스트도 함께 제공되는 HTML 도식으로 구성한다.

[FlashMemory](https://flashmemory.co.kr/)와 [반도체 기업 정리 PDF](https://drive.google.com/file/d/1p7-Y9fTtrt4r4_wg-7eoGqNdmFjuEOQY/view)의 목차와 주제를 참고해 삼성전자·SK하이닉스·LX세미콘·파운드리·장비·소재·테스트·패키징·OSAT 등에 관한 독립적인 글을 작성했다. PDF 원문 문장과 그림은 복사하지 않았으며 생태계 삽화는 별도로 구성했다. 현재 25개 회사별 글은 참고 PDF에서 확인한 50개 기업 소개를 전수 반영한 결과가 아니다. FlashMemory의 전체 글·문항을 그대로 옮긴 것도 아니며, 미수록 기업과 주제는 출처 확인 후 독립 자료로 계속 보강해야 한다. 참고 출처의 재사용·상업 이용 권한은 `data/source-policy.json`에서 계속 `pending`으로 관리한다.

직전 공고 수집 조사와 도구 구현 요청은 [TODO.md](TODO.md)에 보존했다. Thunderbit·WikiDocs·Velog의 방법 조사, 인디스워크의 게시 경로와 접근 정책 확인, 승인된 출처에 한정한 검토용 JSON 초안 도구는 별도 후속 항목이다.

## 로컬에서 보기

저장소 루트에서 PowerShell로 실행한다.

```powershell
python -m http.server 4174 --bind 127.0.0.1 --directory APP/job-board
```

그 다음 `http://localhost:4174`을 연다. 브라우저에서 JSON을 불러오므로 `file://`로 직접 열지 않는다. Pages Functions가 없는 로컬 정적 서버에서는 질문이 방문자 간 공유되지 않는다.

## 공용 질문 게시판 연결

서버 코드는 Cloudflare Pages의 `functions/api/`에 있고, 데이터베이스 마이그레이션은 `migrations/`에서 순서대로 적용한다. Pages 프로젝트 루트를 이 디렉터리로 두고 다음 순서로 설정한다.

1. Cloudflare에서 `career-map-questions` 이름으로 D1 데이터베이스를 만든다.
2. Wrangler CLI가 준비된 환경에서 이 디렉터리를 기준으로 `npx wrangler d1 execute career-map-questions --remote --file=./migrations/0001_questions.sql`을 실행한다.
3. 이어 `npx wrangler d1 execute career-map-questions --remote --file=./migrations/0002_question_categories.sql`을 실행해 게시판 분류 필드를 추가한다. 이미 `0001`을 적용한 DB에도 `0002`를 한 번 적용한다.
4. Pages의 Git 연결에서 저장소 루트는 `APP/job-board`, 빌드 명령은 비우고 출력 디렉터리는 `.`로 설정한다. 이 모노레포에서는 이 폴더가 정적 파일과 `functions/`를 함께 포함한다. 또는 Wrangler로 이 디렉터리를 Pages 프로젝트에 배포한다.
5. Pages 프로젝트의 **Settings → Bindings → D1 database bindings**에서 변수 이름을 `DB`로 지정해 데이터베이스를 연결한 뒤 다시 배포한다.
6. 배포 URL에서 커뮤니티 분류별 게시판과 회사별 질문의 서버 연결 상태를 확인한다.

Pages Functions가 `env.DB` 바인딩을 사용한다. 바인딩이 없거나 저장소가 응답하지 않으면 화면에 오류를 표시하고 게시글을 저장하지 않는다. 데이터베이스가 연결되면 회사 질문과 커뮤니티 글은 `pending` 상태로 저장되며, 공개 목록에는 운영자가 `published`로 바꾼 글만 나타난다. **현재는 프로젝트와 D1을 실제 계정에 배포·연결하지 않았다.**

### 운영자 검토

Cloudflare D1 콘솔에서 대기 글과 신고를 확인한다.

```sql
SELECT id, company, category, title, body, alias, created_at
FROM questions
WHERE status = 'pending'
ORDER BY created_at;

UPDATE questions
SET status = 'published'
WHERE id = '<검토한 글 ID>' AND status = 'pending';

SELECT r.id, r.question_id, r.reason, r.created_at, q.company, q.title, q.body
FROM question_reports AS r
JOIN questions AS q ON q.id = r.question_id
ORDER BY r.created_at DESC;

UPDATE questions SET status = 'hidden' WHERE id = '<숨길 글 ID>';
DELETE FROM questions WHERE id = '<삭제할 글 ID>';
```

계정·댓글·쪽지는 없다. 닉네임은 선택이며, 실명·학교·연락처·이메일·주소·지원서 내용을 입력하지 않도록 안내한다. 이메일·한국 휴대전화·주민등록번호 형식을 검사하지만 모든 개인정보를 찾지는 못한다. 회사 질문과 커뮤니티 글은 운영자 확인 전까지 공개되지 않고 개인정보·스팸·비방 신고를 받는다. 서버는 회사별 질문 또는 게시판 분류별 하루 대기 글 20건, 전체 하루 대기 글 100건, 글별 하루 신고 10건으로 제한하며 숨은 입력칸으로 단순 자동 등록을 줄인다. 이 제한은 전체 공격 방지를 보장하지 않으므로 운영자가 대기 글과 신고를 확인해야 한다. 앱 데이터베이스는 방문자 IP를 저장하지 않는다. 호스팅 사업자의 접속 로그 보관은 이 코드와 별도다.

## 공개 호스팅과 광고

### ChatGPT Sites (`@Sites`)

공개 배포는 계정·워크스페이스 설정에서 **Anyone on the internet** 공개가 허용될 때 가능하다. 기본 공개 범위는 비공개이며, 공개 설정을 켜면 ChatGPT 로그인이 없는 방문자도 볼 수 있다. Plus·Pro에는 현재 Sites 호스팅이 포함되지만 사이트 제작·수정은 Codex 사용량에 포함되고 트래픽·저장소는 사용량 제한을 받는다. 사용자 정의 도메인은 계정에서 제공되는 경우 연결할 수 있다. 공개 사이트 이용 약관상 사이트 내용과 방문자 제출물, 권리, 개인정보 처리는 사이트 운영자 책임이다.

광고 수익화는 현재 확인 가능한 공식 문서에 AdSense 코드·`ads.txt` 삽입이나 외부 광고 네트워크 심사 지원 절차가 안내되어 있지 않다. 따라서 **공개 사이트로는 사용할 수 있지만 광고 수익화 호스트로는 검증되지 않았다.** 공식 문서에는 결제 제공자를 이용한 자체 전자상거래 규정은 있지만, 이것이 AdSense 광고 지원을 뜻하지는 않는다. Sites는 사이트용 데이터베이스·파일 저장 기능을 제공하지만, 이 프로젝트의 Pages Functions 라우트와 D1 마이그레이션을 그대로 가져올 수 있는지는 확인되지 않아 별도 이식·검증이 필요하다.

따라서 `@Sites`는 미리보기·협업 편집 후보로 두고, 광고 스크립트·`ads.txt`와 서버 질문 기능이 필요한 공개 운영은 아래 Cloudflare 경로를 우선 후보로 둔다. Sites 공개와 광고 사용 가능성은 실제 계정 화면과 광고 사업자의 사이트 심사로 별도 확인한다. 조건과 공식 근거는 [게시·광고 가능성 검토](../../docs/취준게시판_게시_광고_가능성_검토.md)에 정리했다.

공고 원본과 갱신 기준은 이 저장소의 `data/jobs.json`과 `AGENTS.md`에 둔다. Sites에서 편집·소스 내보내기는 가능하지만, 현재 문서상 로컬 저장소의 `AGENTS.md`를 자동으로 동기화해 읽는 기능은 확인되지 않았다. Sites를 편집기로 쓰더라도 변경분을 저장소에 되돌리고 규칙 파일을 명시적으로 제공하는 방식이 필요하다.

### Cloudflare Pages + Pages Functions + D1

현재 코드에 가장 직접적으로 맞는 공개 경로다. 정적 화면은 Pages에 올리고 `functions/`는 질문 조회·등록·신고 API로, D1은 게시글 저장소로 사용한다. 자체 HTML·JavaScript와 사이트 파일을 관리할 수 있으므로 AdSense 검증 코드와 광고 슬롯 설정을 적용하기 쉬운 편이다. 광고 계정 승인, 원본성·권리 검토, 사이트 공개는 별도로 필요하며 광고 수익은 보장되지 않는다. 별도 도메인 등록은 비용이 들 수 있다.

2026-11-25 확인 기준 Cloudflare Free에는 Pages Functions/Workers 하루 요청 100,000건, 함수 호출당 CPU 10ms, D1 데이터베이스 10개, DB당 500MB, 계정당 D1 5GB, Free 호출당 D1 읽기 요청 50회, Time Travel 7일 한도가 있다. Free D1의 일일 행 읽기·쓰기 한도를 넘으면 그 시점부터 UTC 자정 전까지 쿼리가 실패할 수 있다. 초과·정책 변경·무료 사용량 제한에 대비해야 하며 “무료 서버”를 무제한 또는 항상 가동으로 보지 않는다.

공식 참고: [Sites 공개 설정·외부 공개 안내](https://help.openai.com/en/articles/20001339-creating-and-using-chatgpt-sites), [ChatGPT Sites 이용 약관](https://openai.com/policies/chatgpt-sites-terms/), [Pages Git 연결·빌드 설정](https://developers.cloudflare.com/pages/get-started/git-integration/), [Wrangler D1 명령](https://developers.cloudflare.com/d1/wrangler-commands/), [Pages Functions의 D1 바인딩](https://developers.cloudflare.com/pages/functions/bindings/), [Cloudflare Workers 요금·한도](https://developers.cloudflare.com/workers/platform/pricing/), [D1 한도](https://developers.cloudflare.com/d1/platform/limits/), [D1 Free 일일 한도 적용 안내](https://developers.cloudflare.com/changelog/post/2026-09-01-d1-free-tier-limit-enforcement/).

## 콘텐츠와 광고 설정

공고와 자료 목록은 `data/jobs.json`, 자료 본문은 `data/guides/`를 편집한다. 공고의 원문 조건과 운영자 요약을 구분하고, 원문 링크·지원 링크·확인일을 기록한다. 이미지의 `media.rightsStatus`는 이용 허가가 확인되기 전까지 `pending`으로 두며, `authorized`인 경우에만 화면에 노출된다.

`config.js`의 `ads.enabled`는 `false`다. 승인된 게시자 ID와 광고 단위 ID를 모두 입력하고 활성화하기 전까지 `ads.js`는 외부 스크립트를 불러오지 않는다. 호스트에서 소유 확인 코드·광고 태그·`ads.txt`를 설정하고, 광고 사업자의 심사를 통과한 뒤에만 켠다. Google 정책은 출처 내용을 조금 바꿔 다시 올리는 수준이나 가치가 더해지지 않은 복제·수집 콘텐츠 화면에 광고를 허용하지 않는다. 독립적인 직무·산업 정리, 편집 관점, 연결 자료 등 이용자에게 추가 가치를 제공하고, 원문 재사용 권한도 따로 확인한다. 광고 활성화 전 개인정보·쿠키 안내와 이용자 연령에 맞는 표시를 검토한다. AdSense 신청자는 만 18세 이상이어야 하며, 미성년자는 보호자가 자신의 계정으로 신청하고 지급도 보호자에게 받는다.

참고: [Google 복제 콘텐츠 광고 정책](https://support.google.com/publisherpolicies/answer/11190248?hl=ko), [AdSense 사이트 준비 및 콘텐츠 기준](https://support.google.com/adsense/answer/7299563?hl=ko).
