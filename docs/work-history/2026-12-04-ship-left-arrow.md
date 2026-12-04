# 2026-12-04 배포 실행본 r128 재빌드: 감응 신호 좌회전 화살표 수정 (은계 싱글)

## 요구 (사용자, 2026-12-04)

"Ship build". 좌회전 의도 판정 수정(`d0cd8204`, [기록](2026-12-04-left-arrow-demand.md))을 배포 실행본에 넣는다.

| 커밋 | 지도 | 내용 |
|---|---|---|
| `d0cd8204` | r128(변경 없음) | 방향지시등 없는 택시의 좌회전 의도를 연결선 위·조각 차로·좌회전 신호 유턴까지 읽는다. 검사 `-leftArrowCheck`, 편집기 좌회전 검사 4종 갱신 |

## 진행

1. HEAD `d0cd8204`(작업 트리에 다른 미커밋 소스 없음)에서 `PrototypeBuild.BuildHybrid`로 `builds/EungyeTaxi/`를 다시 만들었다(`PROTOTYPE_BUILD_OK`).
2. 빌드가 다시 저장한 `Assets/Scenes/FirstDrive.unity`(파일 ID만 바뀜)는 커밋된 상태로 되돌렸다.
3. 사용자 content 프로필 `builds/EungyeTaxi/content/active-profile.json`은 빌드 전에 백업했다. 빌드 뒤 SHA256이 같았다(ec0d3155…). 미추적 `PackageManagerSettings.asset`도 그대로 두었다.
4. 회귀는 저장소 루트에서 배포 실행본을 실행했다. 검사가 쓰는 `artifacts/`가 실행 폴더 밖에 생기게 하기 위해서다.
5. manifest를 다시 만들고 검증했다.

## 변경 파일

- `builds/EungyeTaxi/`
- `distribution/EungyeTaxi-build-manifest.json`
- 이 파일, `LATEST.md`, `../CURRENT-STATE.md`

## 검증 (배포 실행본, 소스 d0cd8204 · 지도 r128)

| 검사 | 결과 |
|---|---|
| manifest | `DISTRIBUTION_MANIFEST_WRITTEN files=145`. `-VerifyOnly` → `DISTRIBUTION_OK`(사용자 content 프로필은 선택 사용자 파일로 별도 검증). `check_workspace.ps1 -Strict` → Input issues 0 |
| `-leftArrowCheck` | `LEFT_ARROW_OK`. 72 진입로, 놓침 0. J4396 화살표: 1 m 전 8.3초, 제보 자세(Q 없음) 8.0초, 제보 자세+Q 8.0초. 모두 램프 켜짐 |
| `-taxiDemandCheck` | `TAXI_DEMAND_OK lanes=131 failed=0` |
| `-missionCheck` / `-lostCheck` / `-callBoardCheck` | 96 / 29 / 114건 통과 |
| `-speedLimitCheck` / `-feedback6Check` | 35 / 14건 통과 |
| `-signalCountdownCheck` | `SIGNAL_COUNTDOWN_DONE ok` |
| `-districtTrafficTest` | 정체 0대. 실패는 기존 "green queue clears" 3건(차 100~102)뿐이라 `success=False` |
| `-mapAudit`(정착 25 s·관찰 35 s, 기본값) | 87곳. 적신호 직진·좌회전 진입 0, 황색 31, 녹색 1,033. 멈춤·겹침·보행자 근접 0 |

`-mapAudit` 결과 설명:
- 막 바뀐 적신호(lateRed) 1건은 J7973_3744에서 정지해 있던 차다(speed=0.0, redFor=-1). 적신호 통과가 아니다.
- 이전 배포 기록들처럼 `-mapAuditSettle 1 -mapAuditObserve 1`로 먼저 돌렸더니 진입이 0건이었다(녹색도 0).
  - 수정 전 시험 빌드(HEAD `4de94179` + 진단, r128과 게임 동작 같음)도 같은 인자에서 0이었다. 이번 수정과 무관하다.
  - 1초 관찰로는 이 환경에서 진입이 잡히지 않아 기본값으로 다시 돌렸다.

결과 묶음: `artifacts/ship-left-arrow/validation.json`(manifest `validation`에 들어감), 로그는 `artifacts/ship-left-arrow/reg/`.

## 미검증 / 남은 것

- 사람이 직접 운전해서 좌회전 화살표를 확인하지 않았다. 특히 J4396 제보 자세와 정지선 앞에서 연결선이 시작하는 7개 교차로가 대상이다.
- 공사 날 하루 주행은 이 배포본으로 돌리지 않았다.
- NPC 유턴의 단계 요청은 바뀌지 않았다([기록](2026-12-04-left-arrow-demand.md) 남은 것).

## 실행·재현

- 저장소 루트에서 `builds/EungyeTaxi/EungyeTaxi.exe -batchmode -contentTest -leftArrowCheck -leftArrowOutput <폴더> -logFile <파일>`
- 신호 감사: `builds/EungyeTaxi/EungyeTaxi.exe -singlePlayer -contentTest -dayLightDayProbe -mapAudit -mapAuditSettle 1 -mapAuditObserve 1 -mapAuditOutput <절대경로> -batchmode -logFile <파일>`
