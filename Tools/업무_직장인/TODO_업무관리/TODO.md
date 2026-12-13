# DeskFlow 후속 TODO

2026-11-21 기준. 핵심 기능 구현은 끝났습니다. 1.0.3.0 이하 Submission 기록은 당시 작업 이력이며, 현재 공개 버전은 사용자 확인에 따라 1.0.5.0입니다.

## Tavlo 기능 로드맵

- [x] 마우스 휠 스크롤 속도 개선: 긴 업무 목록과 업무 편집창의 휠 이동을 2배로 조정한다.
- [x] 우측 업무 상세 사이드바 너비 조절: 드래그로 폭을 조절하고 사용자 설정에 저장한다.
- [ ] **유료 기능 · 별도 승인 후 개발:** 완료 업무 보관 및 검색.
- [ ] **유료 기능 · 별도 승인 후 개발:** 오늘·이번 주 위젯 화면과 사용자 지정.

## Store 제출 및 심사

- [x] .NET 10 Windows 대상으로 전환하고 Release 빌드를 생성한다.
- [x] Windows Application Packaging Project, Tavlo Store identity, 최소 Windows 버전, 아이콘·타일 이미지를 설정한다.
- [x] self-contained x64 `.msixupload`를 만들고 package identity·버전·아키텍처·지원 언어를 확인한다. 결과: `artifacts/microsoft-store/Tavlo_1.0.3.0_x64.msixupload` (`Konsla99.Tavlo`, `1.0.3.0`, `ko-KR`·`en-US`; Partner Center Submission 2에 업로드·검증).
- [x] Windows App Certification Kit 검사를 수행한다. `en-US` manifest 리소스를 추가하기 전 1.0.3.0 DPI 후보의 전체 결과는 `PASS`; DPI 인식 검사 통과. 선택 검사인 차단 실행 파일 분석은 `Process.Start` 및 런타임 참조를 보고했다. 최종 이중 언어 패키지의 WACK 검사는 다시 수행하지 않았다.
- [x] 개발 빌드의 업무 데이터 경로와 JSON 백업·복원 왕복을 확인한다. `%LOCALAPPDATA%\DeskFlow\workspace.json`에 임시 테스트 데이터를 저장하고 Markdown 메모·라벨·참조를 복원하는 하네스 검사를 추가했다.
- [x] Store MSIX 경로 선택을 코드와 manifest에서 확인한다. `JsonWorkspaceStore`가 같은 `LocalApplicationData\DeskFlow\workspace.json`을 사용하고 패키지가 `Windows.FullTrustApplication`/`runFullTrust`를 선언한다. Windows 문서 기준 full-trust 앱의 사용자 프로필 쓰기는 그대로 전달된다.
- [x] 1.0.3.0 후보 MSIX를 로컬 설치·업데이트·제거·재설치하고 데이터 보존을 확인한다. Publisher가 일치하는 임시 자체 서명 인증서로 기존 1.0.1.0에서 업데이트한 뒤 제거·재설치했다. `workspace.json`과 `user-settings.json`의 SHA-256은 전후 동일했다. 임시 인증서 신뢰·개인 키와 테스트 파일은 정리했다. 이 설치 검증은 최종 `en-US` manifest 리소스를 추가하기 전 후보를 대상으로 했다.
- [x] Windows에서 UI 흐름을 직접 확인한다: 업무 CRUD, 재실행 후 저장, 캘린더, 필터, 하위 업무, 기한 단계 색, 누락 파일 재연결, JSON 복원, 한글 CSV.
  - 업무 추가·수정·삭제를 확인했다. 첫 재실행 때 당시 화면의 7건이 나타나지 않아 앱에서 JSON으로 내보내 보존한 뒤 원본 5건을 복원했다. 이후 임시 업무는 저장 후 재실행해도 표시됐고, 앱에서 삭제한 뒤 원본 5건이 복원 기준 JSON과 일치했다.
  - 캘린더 표시, 라벨 필터, 하위 업무 2건, 파란 기한 단계, 누락 파일 다시 연결, JSON 복원, UTF-8 한글 CSV 7행을 확인했다.
- [x] 기존 Partner Center 제품의 Submission 1이 현재 공개 버전 `1.0.1.0`임을 확인하고, 기존 개인정보 처리방침 전문을 보존한다. 업데이트는 새 Submission 2에서 진행한다. 공개 지원 연락처는 받지 않았으며 Windows Desktop 앱의 선택 항목이므로 임의 입력하지 않는다.
- [x] Store listing에 한국어·영어 설명과 구체적인 What's new를 작성하고 개발일지에 반영한다. `docs/store-listing-draft.md`, `개발일지/개발일지/AdvacedTODO/Tavlo 1.0.3.0 배포 노트.md`.
- [x] 공개용 예시 데이터로 한국어·영어 Store 스크린샷을 촬영해 각 listing에 업로드한다. 한국어 listing은 기존 7장에 새 캡처 1장을 더해 8장, 영어 listing은 1장이다. 촬영 후 업무·설정 JSON의 SHA-256이 원본과 일치함을 확인했다.
- [x] 새 Submission 2에 `1.0.3.0` 패키지, `ko-KR`·`en-US` 언어별 설명·What's new와 스크린샷을 저장했다. Partner Center에서 두 언어 listing이 모두 완료이고 패키지 상태가 `Validated`임을 확인했다.
- [x] 2026-10-25 Partner Center에서 Submission 2 (`1152921505702226735`)의 `1.0.3.0` 업데이트를 인증에 제출했다. 현재 상태는 `인증 중`이며 인증 통과·게시 전이다. 공개 Store 버전은 Submission 1 `1.0.1.0`이다.
- [x] Submission 2 `1.0.3.0`의 인증·게시 확인 작업은 후속 Submission 4 `1.0.5.0` 배포로 대체됐다.
- [x] 2026-11-20 Submission 4에 `1.0.5.0` 패키지를 업로드·검증하고 인증에 제출했다.
- [x] 2026-11-21 사용자 확인: Submission 4 `1.0.5.0` 게시 완료, 현재 공개 버전이다.
- [ ] Store 서명 `1.0.5.0` 설치본의 설치·업데이트·제거·재설치 뒤 `%LOCALAPPDATA%\DeskFlow` 데이터 보존을 확인한다. 기존 설치 수명주기 확인은 Developer 서명 `1.0.3.0` 후보였다.

## 핵심 개발 이후 광고 검토

- [ ] 상단·하단 광고 API/SDK를 검토한다. 비용 없는 사용 조건, 광고 네트워크 약관, Windows Store 정책, 개인정보·동의 요구사항을 확인한다.
- [ ] 무료 조건과 데이터 처리 방식을 충족하는 선택지가 있을 때만 광고 영역을 구현한다. 광고 연동은 현재 앱에 포함되어 있지 않다.
