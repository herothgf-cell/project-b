# 2026-12-02 건물 벽면 실외기·상가 간판틀 (Fab Megascans 적용 후보 4순위)

## 요구사항

- 3D 에셋 작업의 다음 항목인 4순위를 진행한다. 진행하면서 적용 화면도 함께 보여 준다(사용자 요청).
- [적용 후보 문서](../proposals/2026-11-28-fab-megascans-application-candidates.md)의 4순위: 건물 외벽 실외기·간판틀. 상가 1층 정면은 셔터를 취소했으므로 간판·유리문 방식으로 한다.

## 구현

`FacadeProps.Draw`가 은계 지도의 저층 건물 벽면에 소품을 붙인다. `WorldBuilder.BuildStatic`에서 `UtilityPoles.Draw` 다음에 부른다.

| 항목 | 내용 |
|---|---|
| 대상 건물 | 높이 3.5~24 m. 24 m 넘는 아파트는 실외기가 발코니 안에 있으므로 뺀다. 숨긴 건물과 집 차고 건물도 뺀다. 벽 길이는 2.5~70 m |
| 상가 정면 | 길 쪽 벽(길이 4.5 m 이상, 벽 바깥 1.5~12 m 안에 차도)의 1층. 진한 유리 0.2~2.7 m, 창틀 기둥은 약 2.4 m 간격, 문 자리 하나. 위 2.85~3.8 m에 간판틀. 간판틀은 벽 길이에 따라 1~3칸이고, 칸마다 6색 중 하나의 틀, 밝은 바탕, 글자 자리. 상한 900면 |
| 글자 자리 | 실제 상호는 넣지 않는다. 블록 2~4개짜리 단어 1~2개를 촘촘히 붙이고 높이를 조금씩 달리해 한글 간판처럼 읽히게 했다. 세 칸 중 하나꼴로 틀 색 글자, 나머지는 검정 |
| 실외기 | 0.82×0.62×0.30 m 밝은 외함, 한쪽에 검은 둥근 팬, 반대쪽에 통풍 줄, 아래 받침 2개. 층(2.8 m)마다 약 3.6 m 칸에 길 쪽 벽 7%, 다른 벽 11% 확률(건물·벽·층·칸 해시). 벽마다 3개까지, 상가 1층에는 두지 않고 그 위층은 간판 위 4.3 m. 상한 3,600 |
| 그리기 | 150 m 구역마다 메시 하나(하위 메시 12: 유리·창틀·외함·팬·바탕·글자·간판 6색). 충돌체 없음 |

Megascans 원본(일본형 실외기)은 넣지 않았다. 크기만 참고해 직접 만든 저폴리 모양이다.

`UtilityPoles.SegmentGrid`(차도 근접 판정)를 `internal`로 열어 함께 쓴다.

확인용 `-facadePropsShot`(`FacadePropsProbe`)은 다음을 한다.
- 상가 정면 수(>30)와 실외기 수(>100)를 확인한다.
- 상가가 가장 모인 곳에서 길 높이·정면·높은 시점 3장을 `artifacts/facade-props/`에 저장한다.

## 다듬은 과정 (시험 화면 확인 3회)

1. 첫 화면에서 고칠 점이 세 가지 나왔다.
   - 2층 실외기가 간판틀과 겹쳤다.
   - 실외기가 상한 3,200에 걸려 지도 뒤쪽 건물에는 하나도 없었다.
   - 길 높이 카메라가 건물 모서리에 붙었다.
   - 고친 내용: 간판 위 4.3 m로 올림, 확률 낮춤(24%→11%, 길 쪽 14%→7%), 벽당 3개, 카메라 위치 이동.
2. 간판 글자 자리가 창문이나 "일시정지 기호"처럼 보였다. 단어 블록 방식으로 바꿨다.
3. 최종: 상가 정면 403면, 실외기 2,129개(상한 아래, 지도 전체에 고르게), 구역 96개.

## 변경 파일

- `unity/EungyeTaxi/Assets/Scripts/FacadeProps.cs`(+ `.meta`)
- `unity/EungyeTaxi/Assets/Scripts/WorldBuilder.cs`(1줄)
- `unity/EungyeTaxi/Assets/Scripts/UtilityPoles.cs`(`SegmentGrid` 공개 범위)
- `docs/proposals/2026-11-28-fab-megascans-application-candidates.md`(4순위 상태)
- `docs/content-design/images/2026-12-02-facade-props-{front,raised,street}.png`
- 이 파일, `LATEST.md`

## 검증

시험 빌드: `PrototypeBuild.BuildHybridTrial`로 `artifacts/facade-trial`에 만들었다. 작업 트리에 있던 다른 세션의 미커밋 변경도 함께 들어간 빌드다.

| 검사 | 결과 |
|---|---|
| `-contentTest -facadePropsShot` | `FACADE_PROPS_OK`: 상가 정면 403, 실외기 2,129, 구역 96. 화면 3장을 눈으로 확인했다 |
| `-contentTest -missionCheck` | 96건 통과 |
| `-contentTest -constructionPropsTest` | `CONSTRUCTION_PROPS_OK`(7곳 소품 17개). 같은 실행에서 전신주 341·전선 282 |
| 시작 시간 | `STARTUP_WORLD geometry_ms` 3,246(전신주만 있던 시험 빌드 3,453). 차이 없음 |

## 미검증·남은 항목

- 사람이 직접 운전하며 보지 않았다. 밤 화면도 보지 않았다(유리·간판은 불이 켜지지 않는다).
- 프레임 시간은 재지 않았다. 늘어나는 삼각형은 약 25만 개로 추정한다(실외기 2,129×약 100, 상가 403면×약 150).
- 상가 판정은 "길 쪽 벽"만 본다. 공장·창고 벽에도 간판이 붙을 수 있다. 건물 이름으로 거르는 것은 다음에 정한다.
- 배포 실행본에는 다음 배포 빌드에 들어간다.

## 실행·재현

    Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod PrototypeBuild.BuildHybridTrial -trialOutput ../../artifacts/facade-trial/EungyeTaxi.exe -logFile artifacts/facade-trial-build.log
    mkdir -p artifacts/facade-run && cd artifacts/facade-run
    ../facade-trial/EungyeTaxi.exe -contentTest -facadePropsShot -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile run.log
