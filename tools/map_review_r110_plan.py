"""J028 gas-station driveway without road paint (map r109 -> r110, 2026-11-30).

J028-1: north-west of J11723_16107 a short two-way stub (local:11645:16201:11462:16323 out, local:11451:16290:11622:16174
in, about 21 m, rounded end) carries a yellow centre line and direction arrows. Kakao roadview (2026-06, panorama
1211613687 looking north-west) shows a plain paved driveway into the Hyundai Oilbank station: no centre line, no lane
line, no arrows. Rule Q6 (short building entrance, no centre line, no widening) and the user's note ("건물 진입로라 자세히
구현 X") keep the stub as it is and only drop its paint: each lane gets 차선 없는 생활도로 (whole lineage, 3.8 m: the
opposing-lane spacing plus 0.3 m paint allowance) and the junction-bound lane gets 방향 화살표 없음 (the validator only takes it on approach lanes). Driving is unchanged.
J028-2 (construction barriers) is a reject.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r110_plan.py
Output: config/maps/review/r110-j028-driveway.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r110-j028-driveway.json'
JID = 'J11723_16107'
UNMARKED = 'reviewed:pink-east-unmarked:lines:local:8785:940:8785:1578'
NO_ARROWS = 'reviewed:cyan-north:no-arrows:local:7388:12954:7347:13670'
URL = 'https://map.kakao.com/?panoid=1211613687&pan=320&zoom=0&map_type=TYPE_MAP&map_attribute=ROADVIEW&urlX=457665.0&urlY=1097055.0'
LANES = ['local:11645:16201:11462:16323', 'local:11451:16290:11622:16174']


def evidence(note):
    return dict(state='observed', url=URL, month='2026-06', checkedAt='2026-11-30', note=note,
                appearanceConfirmed=True, ruleConfirmed=False)


def build():
    assert E.DOC['revision'] == 109, E.DOC['revision']
    P = E.LanePatch([], 109, 110)
    for lid in LANES:
        pts = [(p['x'], p['z']) for p in E.LANES[lid]['points']]
        mid, _ = E.at(pts, E.length(pts) / 2)
        L = round(E.length(pts) - 0.01, 3)
        P.copy_mark(UNMARKED, f'review:r110:J028:unmarked:{lid}', lane_id=lid).update(
            junctionId=JID, axis=0, sign=1, text='게임 설정', x=round(mid[0], 3), z=round(mid[1], 3), yaw=0.0, width=3.8, length=1.0,
            range=True, startAt=0.0, endAt=L,
            evidence=evidence('J028-1 gas-station driveway: roadview 2026-06 shows plain paving, no centre or lane line. '
                              'startAt/endAt cover the whole stub lineage; width is opposing-lane spacing plus 0.3 m.'))
        if lid != LANES[1]:  # arrows are only painted on (and hidden from) the lane entering the junction
            continue
        P.copy_mark(NO_ARROWS, f'review:r110:J028:noArrows:{lid}', lane_id=lid).update(
            junctionId=JID, axis=0, sign=1, text='게임 설정', x=round(mid[0], 3), z=round(mid[1], 3), yaw=0.0, width=3.0, length=2.4,
            evidence=evidence('J028-1 gas-station driveway: roadview 2026-06 shows no direction arrows. Movement unchanged.'))
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f.get('endAt')) for f in r['addFacilities']])
