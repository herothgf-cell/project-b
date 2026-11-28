# 2026-11-28 길가 손님 F가 null 오류를 내던 문제 (은계 싱글)

## 요구 (사용자, 2026-11-28)

r91 배포 회귀에서 `-missionCheck`가 3회 모두 `PassengerJobs.Interact`의 NullReferenceException으로 실패했다. 사용자가 원인을 지금 조사하라고 했다("지금해").

## 원인

- `MissionProbe`에 null이 나면 그때 비어 있는 참조를 모두 기록하는 진단을 넣고 시험 빌드로 다시 돌렸다. 운행이 끝난(Complete) 직후 F를 누르는 단계에서 `jobs.current`가 null이었다.
- 운행이 끝난 뒤 F를 누르면 `PrepareForNextCall`이 운행을 비우고 Idle로 돌아간다. 이어서 같은 정류장에 길가 손님이 있으면 새 운행을 만든다. 목적지는 `(정류장+3+완료 수×7) % 정류장 수`로 뽑는데, 그 정류장이 간식 가게 전용(`ShopOnly`)이면 `Make`가 null을 돌려준다. 코드는 그 null인 `current.distance`를 바로 읽었다.
- 실제 플레이에서도 날 수 있다. 내린 곳에 길가 손님이 있고, 뽑힌 목적지가 가게 전용 정류장이면 F가 오류로 끝난다. 지도에 정류장이 늘거나 바뀌면 뽑히는 목적지가 달라져 검사에서 더 자주 보였다.

## 구현

| 내용 | 동작 |
|---|---|
| 목적지 고르기 | 길가 손님의 기본 목적지를 고를 때 타는 곳·맞은편과 함께 간식 가게 전용 정류장도 건너뛴다(정류장 수만큼만 반복) |
| null 방어 | 그래도 운행을 만들지 못하면(지정 목적지가 가게 전용이거나 길이 없음) 오류 대신 "이 손님의 목적지로 가는 길을 찾지 못했어요"를 띄우고 태우지 않는다 |
| 검사 진단 | `MissionProbe`는 F 처리에서 null이 나면 `MISSION_NULL` 줄에 단계·운행 상태·비어 있는 참조를 남긴다 |

## 변경 파일

- `PassengerJobs.cs`, `MissionProbe.cs`
- 이 파일, `LATEST.md`

## 검증 (시험 빌드 `artifacts/mission-trial`, 소스 17ab39c1(지도 r92) + 이 수정 + 다른 세션의 미커밋 공사 지점 변경)

| 검사 | 결과 |
|---|---|
| 수정 전 `-missionCheck` | 4회 모두 실패(34번째 3회, 59번째 1회). 모두 `MISSION_NULL step=after state=Idle`에서 `jobs.current`가 null |
| 수정 후 `-missionCheck` | 5회 모두 96건 통과 |
| `-lostCheck` / `-feedback6Check` / `-speedLimitCheck` / `-callBoardCheck` | 29 / 14 / 35 / 114건 통과 |

## 미검증 / 남은 것

- 배포: 배포 실행본 r92(소스 8b062582)에 들어갔다. 미션 3회 96건 통과([기록](2026-11-28-ship-r92.md)).
- 사람이 직접 플레이해서 재현해 보지는 않았다.

## 실행·재현

- `EungyeTaxi.exe -batchmode -contentTest -missionCheck -logFile <파일>`. 실패하면 로그에 `MISSION_NULL` 줄이 남는다.
