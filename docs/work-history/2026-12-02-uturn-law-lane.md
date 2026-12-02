# 2026-12-02 유턴 단속 판정의 차로와 시험 운전기의 유턴 정지 위치 (은계 싱글)

## 요구 (사용자, 2026-12-02)

"지금 고치기". "3D 에셋 무료 링크 정리" 세션이 지도 r127과 시험 운전기 수정(`7ca147fe`) 기준으로 공사 날 주행을 돌렸다. 1번 지점 배달 중 J866_5285 유턴에서 신호 감점 20을 받았다. 게임 단속이 합법 유턴을 잘못 감점하는지 확인하고 고친다.

## 원인

유턴 판정은 두 갈래다.

1. **정지선에서 시작하는 유턴(J2145 등).** 정지선 통과 판정(`DrivingLaw` 157행, `DrivingManners` 118행)이 택시 앞부분(중심 + 2 m)이 정지선을 넘는 순간 `EditorLaneId(택시 중심)`으로 차선을 찾는다.
   - 그 순간 택시 중심은 이미 유턴 연결선 위에 있다.
   - 유턴 보조표지는 진입 차로에 붙어 있어서, 연결선에서는 표지를 못 찾는다(`uturnSigned=false`).
   - 새 검사로 J2145에서 확인했다. 정지선 +0·0.5·1·2 m 모두 가장 가까운 차선이 `join:draft:green31:A:uturn`이었다(표지 없음).
   - **게임 버그다. 플레이어도 합법 유턴에 감점받을 수 있다.**
2. **정지선 앞에서 갈라지는 유턴(J866).** J866 서쪽 진입로의 정지선은 x≈115에 있다. 유턴 연결선 `join:reviewed:J866-W:uturn`은 그보다 약 15 m 앞(130.8, 526.2)에서 시작한다.
   - 이런 유턴은 `UpstreamUturnObserver`가 연결선 입구에서 표지 붙은 진입 차로 기준으로 판정한다. 게임 쪽은 맞다.
   - 시험 운전기가 정지 위치를 교차로 정지선으로 잡아서, 유턴 입구를 금지 신호에 지나갔다. 감점은 정당했다.
   - **시험 운전기 버그다.**

## 구현

| 파일 | 내용 |
|---|---|
| `TrafficSystem.cs` | `ApproachLaneId(교차로, 위치, 방향)` 추가. 가장 가까운 차선이 그 교차로의 진입 차로(같은 ruleId, turn=0)가 아니면, 그 차선으로 들어오는 그 교차로의 진입 차로 중 택시에 가장 가까운 것을 돌려준다. 없으면 원래 차선을 돌려준다 |
| `DrivingLaw.cs` · `DrivingManners.cs` | 정지선 통과 순간의 차선을 `ApproachLaneId`로 읽는다. 유턴 표지·좌회전 차로 신호에 쓰인다 |
| `LiveTrafficValidationTest.cs` | 경로의 유턴 연결선이 정지선보다 앞에서 시작하면, 신호 대기 위치를 그 연결선 입구로 한다 |
| `ShiftDevEndProbe.cs` | 하차 요금 검사가 실패하면 운행 상태·정차 판정·안내 문구를 남긴다 |
| `TaxiSignalDemandProbe.cs` | J2145 정지선 +0·0.5·1·2 m에서 읽은 차선이 표지 붙은 진입 차로인지 확인한다 |

## 검증 (시험 빌드)

시험 빌드는 `artifacts/uturn-law-trial3`이다. 기준은 HEAD `ea4872b7`(지도 r127)에 이 변경을 더한 것이다.

| 검사 | 결과 |
|---|---|
| `-taxiDemandCheck` | `TAXI_DEMAND_OK` 117차로 실패 0. J2145 네 위치 모두 approach=`draft:green31:A:left`, 표지 있음. 수정 전 trial에서는 표지를 찾지 못했다 |
| 공사 날 1번(골드웨이1차) | J866 유턴 `deduction=0 signal=Red`. 시험 운전기가 입구에서 기다렸다가 허용 때 돌았다. 수정 전에는 2회 모두 감점 20 |
| 공사 날 1번 | 그 뒤 하차에서 `fare paid 0 at drop 6`로 실패했다. 원인은 모른다. 이번 빌드에는 진단이 없었고, 진단은 다음 빌드부터 남는다 |
| 공사 날 2번(우평라비엔, J2145 유턴 경로) | `CONSTRUCTION_DAY_DRIVE_OK` 33건 |
| `-missionCheck` / `-callBoardCheck` / `-speedLimitCheck` | 96 / 116 / 35건 통과 |
| `-lostCheck` / `-feedback6Check` / `-signalCountdownCheck` | 29 / 14건 통과 / 정상 |
| `-districtTrafficTest` | 정체 0대. 기존 green queue 3건 실패만 그대로 |
| `-additionalUturnTest` · `-worldFollowupTest` · `-uturnIntegrationTest` | 배포 r126 실행본과 결과가 같다 |

`-additionalUturnTest`·`-worldFollowupTest`·`-uturnIntegrationTest`의 실패는 배포 r126 실행본에도 있다.
- `-additionalUturnTest`: PASS 19 / FAIL 2. J7254-SW·J7973-E 경로 찾기 실패.
- `-worldFollowupTest`: FAIL 1(service zones).
- `-uturnIntegrationTest`: 시작 단계 예외로 멈춤.

이 실패들은 원래 있던 것이고 이번 변경과 무관하다.

## 미검증 / 남은 것

- 사람이 직접 플레이해서 확인하지 않았다. 정지선에서 시작하는 표지 유턴(J2145 등)에서 감점이 사라졌는지 사람 운전으로 보지 않았다.
- 공사 1번 지점의 하차 실패(요금 0)는 원인을 모른다.
- 기존 유턴 검사 3종의 실패는 지도 변경 뒤 갱신되지 않은 검사로 보이며, 이번 범위 밖이다.
- 배포 실행본에는 아직 들어가지 않았다.

## 실행·재현

- `<실행본> -batchmode -contentTest -taxiDemandCheck -taxiDemandOutput <폴더> -logFile <파일>`
- 공사 날 주행: 실행 폴더 안에 `artifacts/`를 만든 뒤 그 폴더에서 `<실행본> -constructionDayDrive -constructionSite 1 -shiftCaptureOutput <절대경로> -logFile <파일>`(창 모드)
