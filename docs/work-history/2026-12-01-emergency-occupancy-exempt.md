# 2026-12-01 응급 손님은 정차 칸 점유 이벤트에서 제외 (은계 싱글)

## 요구 (사용자, 2026-12-01)

"응급 손님은 제외". 배포 실행본 r114 회귀에서 분실물 검사가 3회 중 2회 실패했다([기록](2026-12-01-ship-r114.md)). 원인은 게임 전용 정류장에 생기는 일시 정차 차량 이벤트가 응급실 하차 칸을 막은 것이었다. 검사를 고치는 대신 응급 손님 운행에는 이 이벤트가 걸리지 않게 게임을 바꾼다.

## 구현

`StopOccupancySystem.cs`:

| 내용 | 동작 |
|---|---|
| 운행 시작 시 이벤트 | 운행 종류가 응급(`CallBoardRules.Emergency`)이면 승차·하차 정차 칸 모두 점유 이벤트를 걸지 않는다 |
| 응급실 정차 칸 | `Spawn`이 응급실에 가장 가까운 정류장(`PassengerJobs.HospitalStop`)에는 점유 차량을 세우지 않는다. 손님 없이 달릴 때 2분마다 생기는 이벤트가 미리 응급실 칸을 막아 두는 경우까지 막는다. 이 정류장을 다른 손님의 승하차에 써도 점유 이벤트는 생기지 않는다 |

이 변경 전에 이미 생겨 있던 점유는 그대로 둔다. 저장에서 복원된 점유도 마찬가지다.

## 변경 파일

- `unity/EungyeTaxi/Assets/Scripts/StopOccupancySystem.cs`
- 이 파일, `LATEST.md`

## 검증

시험 빌드 `artifacts/occupancy-trial`에서 확인했다. `BuildHybridTrial`, 소스는 HEAD `d2ff69c9`(지도 r115) + 이 변경이다.

다른 세션의 미커밋 `TrafficSystem.cs`·`LiveTrafficValidationTest.cs`·`ShiftDevEndProbe.cs`는 빌드 동안 백업한 뒤 `git stash`로 치웠다. 빌드 뒤 되돌려 백업본과 `cmp`로 같음을 확인했다.

| 검사 | 결과 |
|---|---|
| `-lostCheck` | 6회 모두 29건 통과. 수정 전 배포 실행본은 3회 중 2회가 25번째(응급실 하차)에서 실패했다 |
| `-missionCheck` | 96건 통과 |
| `-callBoardCheck` | 114건 통과 |
| `-feedback6Check` | 14건 통과 |

## 미검증 / 남은 것

- 배포 실행본에는 아직 들어가지 않았다. 다음 "빌드·푸시"에 지도 r115와 함께 넣는다.
- 사람이 직접 플레이해서 확인하지 않았다.

## 실행·재현

- `artifacts/occupancy-trial/EungyeTaxi.exe -batchmode -contentTest -lostCheck -lostOutput <폴더> -logFile <파일>`
