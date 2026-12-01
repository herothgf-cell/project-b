# 2026-12-02 지도 r113·r114 뒤 공사 지점 2곳 교체

## 요구사항

- 공사 1번 지점(대은로 우석타워 앞)의 소품이 17개가 아니라 5개만 서는 문제를 고친다(사용자 요청 "대은로 지점 고쳐줘").
- 이 문제는 전신주 작업([기록](2026-12-02-utility-poles.md))의 회귀 검사에서 발견했다.

## 원인

| 지점 | 지도 변경 | 결과 |
|---|---|---|
| 1 대은로/우석타워 (`local:3323:12871:2647:12412:part:1`) | r114(`73809da8`, 대은로 신호 교차로·남쪽 팔)가 편집 문서의 이 차로를 32 m → 8.8 m로 잘랐다 | 소품 5개. 편집기 검사 `site 1 preview`(차로 20 m 이상) 실패 |
| 2 은계로/은행우남아파트 (`local:4457:13181:5915:11994:part:1`) | r113(`72e31250`, J4396 차로를 실제 차로 중심으로)이 이 차로를 약 3 m 옮겼다 | 소품은 17개였지만, 1번을 바꾼 뒤 편집기 검사가 `site 2 predecessors keep another way`로 실패했다. 이 차로를 닫으면 앞 차로가 다른 길로 빠질 수 없다 |

- 두 지점 모두 지도 정비가 공사 지점을 건드렸는데, 지도 세션의 회귀 검사에는 공사 검사가 들어 있지 않아 놓쳤다.
- 편집기 검사(`DailyRoadConstructionChecks`)는 두 문제를 모두 잡았다. 차로 길이 하한도 이미 이 검사에 있다.

## 수정

지점 찾기 도구(`DailyRoadConstructionSiteFinder`)를 현재 지도(r119)로 다시 돌렸다. 조건을 모두 통과한 후보는 13곳이고, 그중 아직 안 쓰인 곳을 골랐다.

| 번호 | 바뀌기 전 | 바뀐 뒤 | 열렸을 때 지나는 승하차 경로 |
|---|---|---|---|
| 1 | 대은로 우석타워 앞 | 은계로 제일풍경채더숲아파트 앞 (`local:8218:6563:8012:9449:part:1`, (822,666)→(822,698) 북행) | 42 |
| 2 | 은계로 은행우남아파트 앞 | 은계로 우평라비엔 앞 (`local:6118:12259:4679:13430:part:1`, (604,1232)→(579,1252) 북서행) | 6 |

- 지점 이름은 차로 오른쪽(닫히는 바깥 차로 쪽)에서 가장 가까운 이름 있는 건물이다(각 50 m, 78 m).
- 이제 7곳 중 4곳이 은계로다. 다른 도로 후보는 다음 이유로 쓰지 않았다:
  - 계수로 두 곳: 0번 지점과 55~60 m 거리
  - 이름 없는 J1927 도로: 집 차고 진입로
- 카드·라디오 문구는 `{road} {place}` 틀로 바뀌므로 저장된 문구는 따로 고칠 필요가 없다.

### 같은 날 2차: 승하차 지점 되살리기와 겹친 1·6번 교체

- 지도 세션이 r122 검사에서 `DailyRoadConstructionChecks`가 "site 1 unreachable=38"로 실패하는 것을 알려 왔다.
- 원인은 [승하차 지점 되살리기](2026-12-02-passenger-stop-refit.md)에서 옮긴 두 지점이다.
  - `EG-GAME-10-B`가 1번 지점 차로 바로 다음 조각(`local:8218:6563:8012:9449:part:2`)에 놓였다.
  - `S06-B`도 6번 지점 차로 다음 조각(`local:6266:11718:7563:9778:part:2`)에 놓였다.
  - 그래서 공사일에 그 지점이 한 방향으로 갇혔다.
- 지점 찾기 도구를 39곳 기준으로 다시 돌렸다. 후보 12곳 중에서 두 곳을 바꿨다.

| 번호 | 바뀐 뒤 | 열렸을 때 지나는 경로 |
|---|---|---|
| 1 | 수인로 골드웨이1차 앞 (`A2218G611417:1`, (542,425)→(574,418)) | 24 |
| 6 | 은계로 은계네이처포레 서쪽 (`editor:segment:…c6993f31…`, (819,560)→(820,592)) | 12 |

- 편집기 검사: `DAILY_ROAD_CONSTRUCTION_OK`. 열렸을 때 지나는 경로는 9 / 24 / 7 / 22 / 92 / 75 / 12다.

### 지도 r127(J7973) 뒤 하루 주행 (같은 날)

조건: 시험 운전기 수정 `7ca147fe`, 지도 r127 `ea4872b7`, 시험 빌드 `artifacts/construction-day-trial`.

- 5·6번이 11-29부터 J7973 (803.2, 407.2)에서 차선 유지 보조가 꺼져 멈추던 문제는 지도 세션이 r127에서 고쳤다(직각 포털 제거).

| 지점 | 결과 |
|---|---|
| 5 은계중앙로/은계네이처포레 | **하루 끝까지 통과** 34건. 구간 옆 2.2 m, 닫힌 차로 진입 0, 요금 6,710원, 정산·다음 날 열림 |
| 6 은계로/은계네이처포레 서쪽 | **하루 끝까지 통과** 34건. 구간 옆 2.1 m, 닫힌 차로 진입 0, 요금 6,710원 |
| 1 수인로/골드웨이1차 | 1회차: 픽업 길 (335.9, 497.5)에서 충돌 1회 뒤 보조 해제. 2회차: 이 충돌은 다시 나지 않았지만, 배달 중 J866_5285 초록불 유턴 감점 20으로 실패. 시험 운전기의 유턴 허용 판정으로 보여 "2차 테스트 채팅" 세션에 알렸다. 로그는 `artifacts/construction-day/keep-site1-r127*/` |

- 플레이어 저장은 매번 같았다.

## 변경 파일

- `unity/EungyeTaxi/Assets/Scripts/DailyRoadConstruction.cs`(지점 2개)
- `docs/prototype-development-checklist.md`(공사 지점 줄)
- 이 파일, `LATEST.md`

## 검증

| 검사 | 결과 |
|---|---|
| 편집기 `DailyRoadConstructionChecks.Run` | 종료 0, `DAILY_ROAD_CONSTRUCTION_OK`. 7곳 모두 32 m(5번 29 m). 열렸을 때 지나는 경로: 5 / 42 / 6 / 16 / 31 / 55 / 18. 교체 전에는 1번 preview, 2번 predecessors에서 실패 |
| 시험 빌드 `-contentTest -constructionPropsTest` | 7곳 모두 소품 17개, 문구에 지점 이름이 들어감, 다시 열기·분리봉 통과. `success=True` |
| 시험 빌드 `-constructionDayDrive -constructionSite 1`, `2` | 카드 문구·소품 17개·차로 닫힘은 두 지점 모두 통과했다. 하루 끝까지는 가지 못했다. 1번: 공사 구간 옆을 지나는 손님(픽업 6 → 하차 5)을 받았지만, 픽업 길 (630,409)에서 앞이 막혀 멈췄다(신호 대기 아님). 2번: 손님 운행이 구간을 지나지 않아 옆 지나가기 구간을 달리다가 J6858_12618 빨간불에서 멈췄다. 감응 신호는 택시를 좌회전 단계(S5) 대기로 셌다. 택시가 좌회전 연결선으로 꺾을 차로에 있었으므로 게임 쪽은 맞다. 잘못은 자동 주행 쪽이었다. 그 교차로의 진입 차로(turn=0)를 진행 방향으로 읽어 직진 신호만 기다렸다. "2차 테스트 채팅" 세션이 시험 운전기를 고치는 중이다(로그 `artifacts/construction-day/keep-j6858/`). 공사 구간 안이나 옆에서 멈춘 지점은 없다 |

## 미검증·남은 항목

- 사람이 직접 운전해 보지 않았다.
- 바뀐 두 지점에서 하루 끝까지 간 자동 주행은 아직 없다. 교차로 신호 대기 문제가 고쳐진 뒤 다시 돌려야 한다.
- 배포 실행본에는 다음 배포 빌드에 들어간다.
- 지도 세션의 지도 회귀 검사에 `DailyRoadConstructionChecks.Run`을 넣으면 이런 일을 커밋 전에 잡을 수 있다(제안만, 바꾸지 않음).

## 실행·재현

    Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod DailyRoadConstructionSiteFinder.Run -logFile artifacts/construction-sites/finder.log
    Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod DailyRoadConstructionChecks.Run -logFile artifacts/construction-checks.log
    artifacts/construction-day-trial/EungyeTaxi.exe -batchmode -contentTest -constructionPropsTest -logFile <파일>
