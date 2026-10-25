# Tavlo 1.0.3.0 배포 노트

작성일: 2026-10-25

상태: 기존 Microsoft Store 제품의 Submission 2 업데이트를 2026-10-25 인증 제출했다. 현재 Partner Center 상태는 `인증 중`이며 인증 통과·게시 전이다. 공개 Store 버전은 Submission 1 `1.0.1.0`이다.

## 업데이트 요약

### 한국어

- 메인 상단에서 한국어와 English를 즉시 전환하고 선택 언어를 저장합니다. 업무 데이터와 메모 원문은 언어 전환으로 변경되지 않습니다.
- 필터와 상태 표시 문구를 선택 언어에 맞게 정리했습니다.
- 상세 메모를 단일 영역에서 Markdown으로 작성하고 바로 렌더링합니다. 체크리스트 `[ ]`와 `[x]` 상태를 누르고 저장할 수 있습니다.
- 한글 입력기 조합과 Enter 줄바꿈, 체크박스 오른쪽 잘림, Markdown 링크 처리 문제를 수정했습니다.
- 파일·폴더를 업무 상세에 끌어 놓아 원본을 복사하지 않고 경로 참조를 연결합니다. 경로가 바뀐 항목은 다시 연결할 수 있습니다.
- 카드 보드의 빈 상태 열에서 업무를 빠르게 추가하고, 기한 단계 순서와 고해상도 화면 DPI 인식을 개선했습니다.
- MSIX manifest에 한국어 `ko-KR`와 영어 `en-US`를 선언해 Store 패키지 지원 언어를 앱 UI와 일치시켰습니다.

### English

- Switch between Korean and English from the main screen and keep the selected language after restart. Changing the interface language does not translate or modify task data or note content.
- Localized filter and status labels.
- Write Markdown in the task detail note area and see the rendered result immediately. Checklist items `[ ]` and `[x]` can be toggled and saved.
- Corrected Korean IME input, Enter key line breaks, checkbox clipping, and Markdown link handling.
- Drop a file or folder onto task details to save a path reference without copying the original item. Relink it if its path changes.
- Added quick task creation from an empty board column and improved deadline phase ordering and high-DPI recognition.
- Declared Korean `ko-KR` and English `en-US` in the MSIX manifest to match the available app interface languages.

## 버전 및 범위

- 제품: Tavlo (`Konsla99.Tavlo`, x64)
- 업데이트 버전: `1.0.3.0`
- 기존 Partner Center 제품 ID: `9N1J43WC24KH`
- Store에 공개된 Submission 1은 `1.0.1.0`이다. Partner Center의 업데이트는 새 Submission 2 (`1152921505702226735`)에서 진행했다.
- `Tavlo_1.0.3.0_x64.msixupload`를 업로드했고 패키지 상태는 `Validated`다. 패키지에는 한국어 `ko-KR`과 영어 `en-US` 리소스가 포함된다.
- 한국어·영어 listing에 설명과 이번 업데이트 내용을 저장했다. 두 언어 모두 상태 `완료`로 표시된다.
- 합성 업무 데이터로 한국어·영어 화면을 각각 촬영해 두 listing에 새 이미지 1장씩 추가했다. 한국어 listing은 기존 이미지 7장을 포함해 8장, 영어 listing은 1장이다. 파일은 `docs/store-listing-assets/ko-KR/01-calendar.png`, `docs/store-listing-assets/en-US/01-calendar.png`에 보관한다.
- 캡처 전 `%LOCALAPPDATA%\DeskFlow\workspace.json`과 `user-settings.json`을 백업하고 촬영 직후 바이트 단위로 복원했다. 복원 후 SHA-256은 각각 `19AE1854074726854E0014E95430AE2A0D09209A7C44CEDE03C315CFE3FB81B2`, `8C383C11F6CE550AE88C6CA7A240713098074BE20EB74D56EB0477EC634DD12B`로 촬영 전 값과 일치한다.
- 기존 개인정보 처리방침 전문은 보존했다. 공개 지원 연락처는 제공되지 않아 선택 입력란에 추가하지 않았다.
- 2026-10-25 Partner Center에서 Submission 2 (`1152921505702226735`)를 인증에 제출했고 상태가 `인증 중`으로 바뀐 것을 확인했다. 인증 통과나 Store 게시가 완료된 것은 아니다. 결과 확인 및 게시 전까지 공개 Store 버전은 Submission 1 `1.0.1.0`이다.
