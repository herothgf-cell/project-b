# 2026-12-04 게임 화면 F2 스샷·문제 제보 (은계 싱글·PvP 공통)

## 요구 (사용자, 2026-12-04)

"스샷 누르면 지하철 프로젝트(subway)처럼 현재 스샷과 문제점 텍스트로 편집해서 복사할 수 있도록 기능 추가해줘. 단, 현재 위치도 같이 첨부가 되어야 겠지?"

참고한 subway 기능(`C:\git\subway\index.html`, `shotTake`/`shotFinal`): F2로 화면을 찍고 멈춘 뒤 펜·네모·화살표·번호·텍스트로 표시, 여러 줄 메모, 사진 아래 띠에 메모와 상황 정보를 넣어 클립보드 복사 또는 PNG 저장. 번호를 찍으면 메모에 그 번호 줄이 생긴다.

## 구현

UI 설명은 [F2 스샷·문제 제보](../ui/2026-12-04-f2-screenshot-report.md).

| 파일 (`unity/EungyeTaxi/Assets/` 기준) | 내용 |
|---|---|
| `Scripts/GameScreenshotReport.cs` (새) | F2 → 프레임 끝에서 화면 전체(3D+HUD) 캡처 → 일시정지(온라인 LAN 제외) → 편집기. 위치 줄(지역·x/z·방향·도로·차로·가까운 교차로)과 상황 줄(모드·일차·게임 시각·운행 상태·속도·지도 판·찍은 시각)을 만든다. 모달 창으로 그려 뒤 HUD 클릭을 막는다. Esc는 글 칸 → 게임 순서. 닫으면 찍기 전 일시정지 상태로 되돌린다. |
| `Scripts/RoadScreenshotEditor.cs` | 개발용 도로 캡처 편집기를 공용으로 바꿨다. 네모·번호 도구, 흰색, 사진 아래 문제점 메모 칸(제자리 편집, 복사본과 같은 배치), 번호 줄 추가·빈 줄 되돌리기, PNG+txt 저장, 제목·버튼 이름·닫힘 알림. 펜·화살표·텍스트 번호(0·1·2)와 기존 API는 그대로. 드래그 없는 클릭은 점·네모·화살표를 남기지 않는다. |
| `Scripts/DriveSession.cs` | 구성 요소 등록, `ReportOpen`(열림 또는 닫힌 프레임)을 `FullMapOpen`에 포함해 운전·HUD 입력을 막는다. 열려 있으면 Esc 메뉴·기록·설정 처리 전에 반환. |
| `Scripts/FullMapOverlay.cs`, `DrivingCamera.cs`, `KeyHints.cs`(EscapeShortcuts), `ServiceStops.cs` | 편집 중 M 지도, C/V 시점, Esc 닫기, F7 시설 Esc가 같이 반응하지 않게 막았다. |
| `Scripts/DriveHUD.cs` | F1 도움말 마지막 줄에 `F2 스샷·문제 제보`. |
| `Scripts/DevRoadOverviewProbe.cs` | 사진 영역을 편집기의 `Picture`로 읽게 바꿨다(띠 높이가 이제 고정 68이 아니다). |
| `Editor/ScreenshotReportTests.cs` (새) | 모델 16검사 + 기존 도로 주석·제보·보기·메뉴 검사 → `PrototypeBuild.BuildHybrid`. |
| `Scripts/ScreenshotReportProbe.cs` (새) | 실제 실행본 검사 `-screenshotReportCheck`. |

## 검증

로그와 화면은 `artifacts/screenshot-report/`(Git 제외).

| 검사 | 종류 | 결과 |
|---|---|---|
| `ScreenshotReportTests.Build` | 모델 + 빌드 | 스샷 모델 16, 도로 주석 4, 도로 제보 4, 도로 보기 6, 메뉴·도움말 19 통과 → `PROTOTYPE_BUILD_OK` (`build3.log`). 첫 빌드는 문자 리터럴 오타로 컴파일 실패(`build.log`)해서 고쳤다. |
| `-screenshotReportCheck` | 실제 실행본, 위치 제어 | **23검사 통과**(`player2.log`, `SCREENSHOT_REPORT_PLAYER_OK checks=23`). 1600×1000 화면 전체 캡처, 일시정지·영업 시계 정지, 운전 입력 차단, 위치·상황 줄, 번호 줄 추가·빈 줄 되돌리기, 클립보드에 이미지만(글자 없음), 클립보드 PNG를 다시 읽어 캔버스 크기와 같음, 메모·위치 띠가 사진 아래 60px 이상, PNG+txt 저장, 닫으면 운전으로 복귀, 일시정지 중 찍으면 닫은 뒤에도 일시정지, 도로 위로 옮기면 도로명·차로 ID, F1 도움말 F2. |
| 클립보드 PNG 눈으로 확인 | 화면 | `player/…/clipboard-report.png`: 사진 위 네모·화살표·① 표시, 아래 띠에 메모 2줄과 위치·상황 2줄이 함께 들어 있다. |
| `-devRoadOverviewCheck` | 실제 실행본(공용 편집기 회귀) | 1회차 실패: 바꾸지 않은 "지점 클릭 → 좌표 글자 복사"에서 클립보드가 빈 값(`devoverview.log`). 같은 실행본 2회차 **16검사 통과**(`devoverview2.log`). 창 포커스·클립보드 점유에 따른 일시 실패로 본다(2026-11-17에도 실행 방식에 따라 클립보드 거부가 있었다). |

| 기존 게임 회귀(같은 실행본 복사본, `-batchmode -contentTest`) | 위치 제어 검사 | `-missionCheck` 96, `-callBoardCheck` 115, `-lostCheck` 29, `-speedLimitCheck` 35, `-feedback6Check` 14건 모두 OK·종료0(`regress/*.log`). 호출판 건수는 12-02 시험 빌드 116, r126 112로 실행마다 다르다. |

실제 위치 줄 예(도로 위, 검사에서 택시를 옮긴 자리):
`위치 · 시흥 은계지구 (eungye) · x 121.54, z 520.22 · 방향 95° 동 · 도로 수인로 · 차로 A2218G611312:0 · 가까운 교차로 J866_5285 (35.9m)`
`상황 · 은계 영업 · 1일차 08:01 · 빈차 · 0km/h · 일시정지 중 · 은계 프로젝트 지도 · r128 · 2026-12-04 11:53:36`

시작 주차 칸(실내)에서는 가까운 차로가 4m 안에 없어 도로·차로 칸이 빠진다.

## 미검증 / 남은 것

- 사람이 직접 F2를 누르고, 마우스로 그리고, 한글 IME로 메모를 쓰고, 채팅에 Ctrl+V 하는 확인은 하지 않았다. 검사는 편집기 함수를 직접 불러 표시와 메모를 넣었다.
- Esc 두 단계(글 칸 → 게임)는 키 입력을 흉내 낼 수 없어 실행본에서 확인하지 않았다(`Close()`와 일시정지 복원은 확인).
- PvP 연습 경기와 온라인 LAN에서의 F2는 돌려보지 않았다. LAN은 멈추지 않는 설계라, 메모에 F 같은 글자를 칠 때 일부 게임 키(F 승하차 등)가 반응할 수 있다.
- 처음 만든 테스트 없이 구현부터 했다(RED 단계 없음). 모델 검사는 구현 뒤에 썼다.

## 배포 (실행본 r128)

- 소스 `f1a2f4f9`(이 기능) 위 작업 트리에서 `ScreenshotReportTests.Build` → `PrototypeBuild.BuildHybrid`로 `builds/EungyeTaxi/`를 다시 만들었다. 직전 배포 r126 뒤의 지도 r127·r128과 유턴 단속 차로 수정(`d38c7e9b`)도 이 실행본에 들어간다. 그 수정의 회귀 결과는 [유턴 기록](2026-12-02-uturn-law-lane.md)과 위 회귀 5종이다.
- 빌드가 매번 다시 저장한 `Assets/Scenes/FirstDrive.unity`(파일 ID만 바뀜)는 커밋된 상태로 되돌렸다.
- `pwsh -File tools/update_distribution_manifest.ps1 -SourceCommit f1a2f4f9… -ValidatedOn 2026-12-04 -ValidationReport artifacts/screenshot-report/validation.json` → 145파일. `-VerifyOnly` → `DISTRIBUTION_OK`(사용자 content 프로필은 별도 검증). `check_workspace.ps1 -Strict` → Input issues 0.
- 작업 중 같은 폴더에 다른 세션의 미커밋 변경(`TrafficSignalDemand.cs`, `LeftArrowDemandProbe.cs`, `LeftSignalAuditRunner.cs`, 12:00 이후)이 생겼다. 제 빌드(11:51) 뒤라 실행본에는 없고(DLL에 해당 클래스 없음) 커밋에도 넣지 않았다. 사용자 `PackageManagerSettings.asset`, `builds/EungyeTaxi/content/`도 그대로다(SHA256 같음).
- 11:11부터 켜져 있던 사용자 게임 창(예전 실행본)은 건드리지 않았다. F2를 쓰려면 게임을 다시 켜야 한다.

## 실행·재현

1. `builds/EungyeTaxi/EungyeTaxi.exe` → 은계 싱글 → 운전 중 **F2**.
2. 펜·네모·화살표·번호·텍스트로 표시하고, 사진 아래 칸에 문제점을 적는다(번호 도구를 쓰면 `1. ` 줄이 생긴다).
3. `이미지 복사` → 채팅에 Ctrl+V. 사진 아래에 문제점과 위치·상황 두 줄이 함께 붙는다. 또는 `PNG 저장`(사진 폴더/EungyeTaxi).
4. Esc(글 칸에서 나오기) → Esc(게임으로).

검사 재현: 실행 폴더를 임시 폴더에 복사하고 탐색기로 연 바로 가기에서
`EungyeTaxi.exe -force-d3d11 -singlePlayer -contentTest -screenshotReportCheck -screen-fullscreen 0 -screen-width 1600 -screen-height 1000 -logFile <파일>`.
결과는 작업 폴더의 `artifacts/screenshot-report/result.txt`. 서비스·배치 셸에서 직접 실행하면 Windows 클립보드가 거부(오류 5)될 수 있다(2026-11-17 기록과 같음).
