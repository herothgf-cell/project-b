# 2026-12-02 전신주·변압기·전선 (Fab Megascans 적용 후보 3순위)

## 요구사항

- 교차로 맞물림 작업은 "2차 테스트 채팅" 세션으로 넘기고, 이 세션은 3D 에셋 작업의 다음 항목을 진행한다(사용자 요청).
- 다음 항목은 [적용 후보 문서](../proposals/2026-11-28-fab-megascans-application-candidates.md)의 3순위 "전신주·변압기·전선"이다.

## 구현

`UtilityPoles.Draw`가 은계 지도에서 길가에 전신주를 세운다. `WorldBuilder.BuildStatic`에서 `ReviewedRoadFacilities.Draw` 다음에 부른다.

| 항목 | 내용 |
|---|---|
| 어디에 | 폭 8.5 m 이하 도로(골목·좁은 주택가 길, 주로 은행동)만. 은계 신도시는 전선이 땅에 묻혀 있어 넓은 길에는 세우지 않는다. 고가 도로는 뺀다 |
| 배치 | 길마다 한쪽(도로 ID 해시로 정함)을 따라 30 m 간격. 차도 가장자리에서 0.6 m 바깥부터 2 m 안쪽까지 찾는다. 조건: 차도 위·건물 안·벽에서 0.45 m 이내는 피함, 승하차 지점·표지·신호와 3 m 이상 떨어짐, 26 m 안에 건물이 있음, 다른 전주와 12 m 이상 떨어짐. 최대 1,400개 |
| 모양 | 한국형 회색 콘크리트 전주(높이 10 m, 아래 지름 0.38 m에서 위로 가늘어짐). 9.2 m 높이에 완금(길 방향과 직각, 1.95 m)과 버팀대 2개, 완금 양끝과 꼭대기에 애자. 7.15 m에 길 쪽 통신선 받침 |
| 변압기 | 5개 중 하나꼴(길·순번 해시)로 건물 쪽에 주상 변압기 통, 받침 2개, 완금까지 짧은 인입선 |
| 전선 | 같은 길의 이웃 전주(42 m 이내)를 4가닥으로 잇는다(완금 양끝·꼭대기·아래 통신선). 길이에 비례해 0.35~0.9 m 처지고, 통신선은 1.25배 더 처진다. 길 끝이나 교차로에서 전선이 없는 전주는 36 m 안의 가장 가까운 전주와 잇는다. 단, 건물을 지나는 선은 빼고, 전주 하나에 전선은 3구간까지 |
| 그리기 | 150 m 구역마다 메시 하나(재질 5개 하위 메시)로 묶는다. 충돌체 없음, 그림자는 드리운다 |

Megascans 일본형 전주 원본은 넣지 않았다. 크기와 구성만 참고해 직접 만든 저폴리 메시다(후보 문서 원칙).

확인용 `-utilityPoleShot` 검사(`UtilityPolesProbe`)는 다음을 한다.
- 전주 수(>50), 전선 수(>전주/3)를 확인한다.
- 차도 위 전주가 0인지 본다.
- 이웃이 가장 많은 전주를 골라 길 높이·가까이·높은 시점 3장을 `artifacts/utility-poles/`에 저장한다.

## 변경 파일

- `unity/EungyeTaxi/Assets/Scripts/UtilityPoles.cs`(+ `.meta`)
- `unity/EungyeTaxi/Assets/Scripts/WorldBuilder.cs`(1줄)
- `docs/proposals/2026-11-28-fab-megascans-application-candidates.md`(3순위 상태)
- `docs/content-design/images/2026-12-02-utility-poles-{street,close,raised}.png`
- 이 파일, `LATEST.md`

## 검증

시험 빌드: `PrototypeBuild.BuildHybridTrial`로 `artifacts/poles-trial`에 만들었다. 작업 트리에 있던 다른 세션의 미커밋 변경도 함께 들어간 빌드다.

| 검사 | 결과 |
|---|---|
| `-contentTest -utilityPoleShot` | `UTILITY_POLES_OK`: 전주 341, 전선 구간 282, 변압기 63, 구역 71. 차도 위 전주 0 |
| 화면 | 길 높이·가까이·높은 시점 3장을 눈으로 확인했다. 전선 잇기를 넣기 전에는 전선 구간이 134개라 전선 없는 전주가 많았고, 이를 고친 뒤 282개가 됐다 |
| `-contentTest -missionCheck` | 96건 통과 |
| `-contentTest -constructionPropsTest` | **실패.** 1번 지점(대은로 우석타워 앞)의 소품이 17개가 아니라 5개였다. 나머지 6곳, 다시 열기, 분리봉은 통과했다. 전주와 무관하다. 이번 작업 전 진단 빌드에서도 같은 값(props=5)이 나왔다. 배포 r104 때는 17개였으므로, 그 뒤 지도 변경(r114 대은로 신호 교차로 재구성으로 추정)으로 이 지점 차로가 짧아진 것으로 보인다 |

## 미검증·남은 항목

- 사람이 직접 운전하며 전주가 시야·길 찾기를 방해하지 않는지 보지 않았다.
- 프레임 시간은 따로 재지 않았다. 늘어나는 삼각형은 대략 7만~8만 개(전주 341×약 150, 전선 282구간×4가닥×6마디×8)이고, 메시는 71개로 묶었다.
- 밤 화면(전주가 어둡게 보이는지)은 보지 않았다.
- 공사 1번 지점(대은로) 소품 5개 문제는 따로 고쳐야 한다. 지점 찾기 도구로 대은로 지점을 다시 고르거나, 다른 지점으로 바꾼다.
- 배포 실행본에는 다음 배포 빌드에 들어간다.

## 실행·재현

    Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod PrototypeBuild.BuildHybridTrial -trialOutput ../../artifacts/poles-trial/EungyeTaxi.exe -logFile artifacts/poles-trial-build.log
    mkdir -p artifacts/poles-run && cd artifacts/poles-run
    ../poles-trial/EungyeTaxi.exe -contentTest -utilityPoleShot -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile run.log
    # 결과: artifacts/poles-run/artifacts/utility-poles/utility-poles.txt와 PNG 3장
