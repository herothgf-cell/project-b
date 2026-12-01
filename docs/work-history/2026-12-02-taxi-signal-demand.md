# 2026-12-02 감응 신호가 정지선 앞 택시를 못 받는 문제 (진행 중, 미커밋)

## 요구 (사용자, 2026-12-02)

"이어받기". "3D 에셋 무료 링크 정리" 세션이 넘긴 "교차로 맞물림 해결" 작업을 이어받았다.

증상: 공사 카드 날 주행에서 택시가 정지선 1 m 앞에 섰다. 직진 빨간불이 끝까지 초록이 되지 않았다.
- J4396 (457.9, 1328.3), 대기 수 `demand=[0,0,1,3,0,0,1]`
- J7801 (802.3, 979.6)

## 이번에 한 것

- 새 검사 `TaxiSignalDemandProbe.cs`(`-taxiDemandCheck -taxiDemandOutput <폴더>`)를 만들었다(미커밋).
  - 일반 차 경로의 감응 신호 정지선마다 1 m·2.5 m 앞에 택시를 세운 것으로 보고 `TaxiDemandApproach`를 확인한다.
  - 위 두 위치도 같은 방식으로 확인한다.
- 시험 빌드 `artifacts/taxi-demand-trial2`(HEAD `1664e606` + 진단 코드). 결과는 `TAXI_DEMAND_OK`, 차로 126개, 교차로 16곳, 실패 0.
  - J4396 위치: J4396/0/-1을 정확히 골랐다. along 3.0, lateral 2.0, half 20.
  - J7801 위치: J7801/0/1을 정확히 골랐다. along 2.8, lateral 7.6, half 10.
- 결론: 인계에서 의심한 두 가설은 모두 아니다.
  - (a) 옆 교차로가 택시를 가져감
  - (b) 차로를 옮겨 lateral 조건을 벗어남

## 원인 (trial3, 2026-12-02)

`TaxiLaneDiagnostic`으로 두 위치에 실제 택시를 세워 확인했다.

- J4396: 택시는 `reviewed:T1-SE:pocket` 차로에 있었다. 나가는 길은 좌회전과 유턴뿐이다. 길안내 경로는 그 뒤 좌회전 연결선으로 꺾인다.
  - 게임의 감응 신호는 택시를 좌회전 단계(S2)의 대기로 바르게 셌다.
  - 그런데 시험 운전기 `LiveTrafficValidationTest.Limit`은 경로에서 그 교차로 ruleId를 가진 첫 차선의 turn을 진행 방향으로 썼다. 그 첫 차선은 진입 차로라 turn=0이었고, 운전기는 직진 초록만 기다렸다.
- 다른 세션의 J6858 재현도 같은 모양이다. 직진을 기다렸지만 대기는 좌회전 단계에 들어갔다.
- 결론: 게임 신호는 정상이고, 시험 운전기가 틀렸다.

## 수정 (미커밋, 확인 중)

`LiveTrafficValidationTest.Limit`이 그 교차로의 회전 연결선(turn≠0)을 진행 방향으로 쓰게 했다. 연결선이 없으면 직진이다.

확인 중인 것: trial4(`artifacts/taxi-demand-trial4`)로 공사 2·6번 지점 하루 주행(창 모드).

## 상태

미커밋 파일:
- `LiveTrafficValidationTest.cs`: 위 수정과 lastHold·SignalDump 진단
- `TaxiSignalDemandProbe.cs`: 새 검사
- `TrafficSignalDemand.cs`·`TrafficSystem.cs`·`ShiftDevEndProbe.cs`: 진단

배포 r120에는 들어가지 않았다.
