# 2026-12-02 지도 정비로 빠진 승하차 지점·승강장 되살리기

## 요구사항

- 택시 승강장 3곳 중 2곳이 빠져 승강장 검사(`-rankCheck`)가 실패하던 문제를 고친다(사용자 요청 "승강장 고쳐줘").
- 이 문제는 자판기·휴지통 작업([기록](2026-12-02-street-furniture.md))에서 발견했다.

## 원인

- 게임 승하차 지점은 `Resources/eungye-passenger-stops.json`에 위치가 고정돼 있다. 차로 ID, 차로 위 거리, 좌표, 방향, 승객 자리가 들어 있다.
- 게임이 시작할 때 `PassengerStopCatalog.Validate`가 지금 지도와 맞는지 검사한다.
- 최근 지도 정비(r100번대)로 차로가 옮겨지거나 쪼개지고 횡단보도·정지선이 생기면서 **39곳 중 10곳이 검증에서 떨어졌다.** 승강장 2곳의 지점(`EG-GAME-01` 대야역 방향, `EG-GAME-10` 은계 상가 앞)도 그중에 있었다.
- 탈락은 조용히 일어나 로그에도 남지 않았다.

| 탈락 사유 | 지점 |
|---|---|
| 접근 차로 모양이 바뀜 | EG-GAME-01, S01-B, EG-GAME-10-B |
| 나뉜 차로 연결이 바뀜 | EG-GAME-10, EG-GAME-11 |
| 횡단보도·정지선 25 m 안 | EG-GAME-02, EG-GAME-12, EG-GAME-02-B, S03-B |
| 보도 연결 막힘 | S06-B |

## 수정

새 편집기 도구 두 개를 만들었다.

| 도구 | 하는 일 |
|---|---|
| `PassengerStopCatalogReport.Run` | 지금 지도에서 받아들여진 지점과 탈락 지점·사유를 `artifacts/passenger-stops/catalog.txt`에 쓴다 |
| `PassengerStopRefit.Run` | 탈락 지점을 원래 차로(또는 쪼개진 조각)를 따라 ±70 m 옮겨 보며, 게임 자신의 `Validate`로 받아들여지는 가장 가까운 자리를 찾는다. 못 찾으면 같은 연석 줄의 차로 조각(나란하고 옆으로 1.5 m 안, 150 m 이내)까지 넓히고, 그래도 없으면 작은 칸(`compactBay`)으로 찾는다. 결과는 제안만 `artifacts/passenger-stops/refit.json`에 쓴다 |

찾은 8곳을 카탈로그 JSON에 반영했다. 바꾼 값은 차로·거리·좌표·방향·승객 자리이고, 근거 문구에 "Refit 2026-12-02"를 붙였다. 카탈로그 리비전은 `eungye-game-laybys-2026-12-02-v4`로 올렸다.

| 지점 | 새 차로 @ 거리 | 옮긴 거리 |
|---|---|---|
| EG-GAME-01 (대야역 방향 승강장) | local:10539:16004:5952:17147 @ 462.5 | 0.2 m |
| EG-GAME-02 | local:2050:827:4943:827 @ 56 | 28.0 m |
| EG-GAME-10 (은계 상가 앞 승강장) | editor:segment:…:d0d20127… @ 51 | 89.2 m, 작은 칸 |
| EG-GAME-12 | editor:segment:…:p15-wb-departure @ 68.5 | 25.0 m |
| EG-GAME-02-B | local:4944:928:2049:928 @ 233.5 | 27.9 m |
| S03-B | local:3670:12947:4220:13307 @ 19.5 | 0.5 m |
| S06-B | local:6266:11718:7563:9778:part:2 @ 15 | 1.4 m |
| EG-GAME-10-B | local:8218:6563:8012:9449:part:2 @ 95 | 9.0 m |

- 은계 상가 앞 승강장은 원래 자리 근처의 차로가 30 m보다 짧은 조각으로 나뉘어, 같은 연석을 따라 89 m 앞으로 옮겨 작은 칸이 됐다. 지금 위치는 (790, 696)이다.
- 승강장 이름과 `eungye-taxi-ranks.json`은 그대로다.

## 변경 파일

- `unity/EungyeTaxi/Assets/Resources/eungye-passenger-stops.json`(8곳)
- `unity/EungyeTaxi/Assets/Editor/PassengerStopCatalogReport.cs`, `PassengerStopRefit.cs`(+ `.meta`)
- `docs/content-design/images/2026-12-02-taxi-rank-centre.png`
- 이 파일, `2026-12-02-street-furniture.md`, `LATEST.md`

## 검증

| 검사 | 결과 |
|---|---|
| 편집기 `PassengerStopCatalogReport.Run` | 고치기 전 받아들여짐 29 / 탈락 10, 고친 뒤 **37 / 2** |
| 시험 빌드 `-contentTest -rankCheck` | **통과 16건**, `TAXI_RANKS ready=3`(고치기 전 1). 같은 검사가 현재 배포 실행본에서는 실패한다 |
| `-contentTest -missionCheck` | 96건 통과 |
| `-contentTest -callBoardCheck` | 116건 통과 |
| `-contentTest -constructionPropsTest` | `CONSTRUCTION_PROPS_OK` |
| `-contentTest -streetFurnitureShot` | 승하차 지점 37, 휴지통 42, 승강장 3곳 자판기 6, 차도 위 0. 은계 상가 앞 승강장 화면을 눈으로 확인했다 |

## 미검증·남은 항목

- `EG-GAME-11`(나뉜 차로 연결)과 `S01-B`(승하차 칸이 막힘)는 자동으로 자리를 찾지 못해 아직 빠져 있다(37/39). 승강장은 아니다.
- 승하차 지점 수가 39인지 보는 편집기 검사 몇 개는 37이라 계속 실패한다. 이 검사들은 지도 편집 도구 안에 있다(`ApprovedEungyeRoads`, `ConfirmedCorridorsR43`, `EungyeCommerceLaneEdit`, `G05NorthWestMapEdit`).
- 옮긴 지점에서 사람이 직접 손님을 태워 보지 않았다.
- 지도 정비 커밋 전에 `PassengerStopCatalogReport.Run`으로 탈락을 확인하면 이런 일을 미리 잡을 수 있다(제안).
- 배포 실행본에는 다음 배포 빌드에 들어간다.

## 실행·재현

    Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod PassengerStopCatalogReport.Run -logFile artifacts/passenger-stops-report.log
    Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod PassengerStopRefit.Run -logFile artifacts/passenger-stops-refit.log
    artifacts/furniture-trial/EungyeTaxi.exe -batchmode -contentTest -rankCheck -rankOutput <폴더> -logFile <파일>
