# 2026-12-02 승하차 지점·승강장·시설의 자판기와 휴지통 (Fab Megascans 적용 후보 5순위)

## 요구사항

- 3D 에셋 작업 5순위를 진행하고, 적용 화면을 함께 보여 준다(사용자 요청).
- [적용 후보 문서](../proposals/2026-11-28-fab-megascans-application-candidates.md)의 5순위는 "승강장·생활시설 주변 자판기·휴지통"이다. 승강장과 편의 시설을 멀리서 알아보게 하는 것이 목적이다.

## 구현

`StreetFurniture`(새 파일) 한 곳에서 세 종류의 자리에 소품을 놓는다.

| 자리 | 놓는 것 | 위치 |
|---|---|---|
| 게임 승하차 지점(카탈로그 `PassengerStopCatalog.Stops`, 29곳) | 분리수거 휴지통 하나 | 연석 기준으로 진행 방향 3.5 m 뒤, 보도 쪽으로 1.2~4.2 m 안에서 찾음 |
| 택시 승강장(`TaxiRanks.Initialize`에서 승강장이 정해진 뒤) | 자판기 2대와 휴지통 | 승강장 정지 지점 4.5 m 앞 보도 |
| 식당·휴게소·주차장 시설 | 자판기 1대와 휴지통 | 입구 옆 4.2 m 보도 |

- 자리 조건: 차도에서 0.45 m 이상 떨어지고, 건물 밖이고, 전신주와 0.9 m 이상 떨어진 곳이다.
- 모양: 직접 만든 저폴리 모양이다. 상표는 넣지 않았다.
  - 휴지통: 회색 몸체(0.86×0.94×0.42 m), 진회색 뚜껑, 투입구 두 개, 재활용(파랑)·일반(초록) 띠
  - 자판기: 1.84 m 몸체(빨강·파랑·흰색·주황 중 하나), 위 띠, 진열창 안 음료 15개(5색), 버튼 줄, 투출구
- 그리기: 200 m 구역마다 메시를 하나로 묶는다. 충돌체는 없다. 승강장 쪽은 따로 묶는다(`승강장 자판기`).
- 연결: `WorldBuilder.BuildStatic`(`FacadeProps` 다음)과 `TaxiRanks.Initialize`(승강장 준비 직후)에서 부른다.

확인용 `-streetFurnitureShot`(`StreetFurnitureProbe`)은 다음을 한다.
- 수를 확인한다(휴지통 ≥ 승하차 지점의 절반, 시설 자판기 > 0, 승강장마다 자판기).
- 차도 위에 놓인 소품이 0인지 본다.
- 승강장 화면과 소품 가까이 화면을 저장한다.

## 다듬은 과정

1. 처음에는 휴지통을 `map.stops`(옛 시나리오 정류장 12곳)에 놓아, 실제 게임 승하차 지점 다수에 휴지통이 없었다(14개).
2. 게임 카탈로그 승하차 지점으로 바꿔 29곳 모두에 놓았다(시설 포함 31개).

## 변경 파일

- `unity/EungyeTaxi/Assets/Scripts/StreetFurniture.cs`(+ `.meta`)
- `unity/EungyeTaxi/Assets/Scripts/WorldBuilder.cs`(1줄)
- `unity/EungyeTaxi/Assets/Scripts/TaxiRanks.cs`(1줄)
- `docs/proposals/2026-11-28-fab-megascans-application-candidates.md`(5순위 상태)
- `docs/content-design/images/2026-12-02-street-furniture-{rank,stop-bin}.png`
- 이 파일, `LATEST.md`

## 검증

시험 빌드: `PrototypeBuild.BuildHybridTrial`로 `artifacts/furniture-trial`에 만들었다. 다른 세션의 미커밋 변경도 함께 들어간 빌드다.

| 검사 | 결과 |
|---|---|
| `-contentTest -streetFurnitureShot` | `STREET_FURNITURE_OK`: 승하차 지점 29, 휴지통 32(지점 29·시설 2·승강장 1), 시설 자판기 3, 승강장 1곳 자판기 2, 차도 위 0. 승강장(호수공원) 화면과 휴지통 화면을 눈으로 확인했다 |
| `-contentTest -missionCheck` | 96건 통과 |
| `-contentTest -constructionPropsTest` | `CONSTRUCTION_PROPS_OK` |
| `-contentTest -rankCheck` | **실패:** "three game-only ranks (1)". 이번 변경과 무관하다. 자판기 코드가 없는 현재 배포 실행본(`builds/EungyeTaxi`)도 같은 메시지로 실패한다. 승강장 3곳 중 은계 상가 앞(`EG-GAME-10`)·대야역 방향(`EG-GAME-01`)이 게임 승하차 카탈로그에서 빠져, 준비된 승강장이 호수공원 1곳뿐이다. 최근 지도 변경 영향으로 보이며 원인은 확인하지 않았다 |

## 미검증·남은 항목

- 사람이 직접 운전하며 보지 않았다. 밤 화면도 보지 않았다(자판기 불빛은 없다).
- 승강장 2곳이 빠진 문제는 같은 날 고쳤다([기록](2026-12-02-passenger-stop-refit.md)). 이제 승강장 3곳에 자판기 6대가 선다.
- 배포 실행본에는 다음 배포 빌드에 들어간다.

## 실행·재현

    Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod PrototypeBuild.BuildHybridTrial -trialOutput ../../artifacts/furniture-trial/EungyeTaxi.exe -logFile artifacts/furniture-trial-build.log
    mkdir -p artifacts/furniture-run && cd artifacts/furniture-run
    ../furniture-trial/EungyeTaxi.exe -contentTest -streetFurnitureShot -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile run.log
