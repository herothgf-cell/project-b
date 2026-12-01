"""J7973 north exit: the right-angle portal at (803, 408) removed (map r126 -> r127, 2026-12-02).
See tools/map_lane_edit.py.

Construction-day drives (2026-12-02, sites 5, 1 and 6) stopped three times at (803.2, 407.2): the lane assist dropped
out with "안내 차로 이탈 · 수동 복귀" (no signal involved). The north-bound NGII lane A2218G611453:0 (x 804.0 -> 804.5,
fed by A2218G611106 from J7973 and the left turn A2218G611452) ends 2.1 m east of the local corridor it continues into
(local:8017:3985:8089:6162:part:1 starts at (802.4, 408.4)); the generated portal:A2218G611453:0:out bridges the gap
by running 2.1 m due west, a right-angle jog in a north-bound route.
- A2218G611453:0 is redrawn as an S-curve (cubic, north-bound at both ends) from its start onto (802.4, 408.4);
- the portal is retired and A2218G611453:0 exits directly to the portal's exits (the part:1 lane and its lane change).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r127_plan.py
Output: config/maps/review/r127-j7973-portal.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r127-j7973-portal.json'
LANE, PORTAL = 'A2218G611453:0', 'portal:A2218G611453:0:out'


def pts(i):
    return [(q['x'], q['z']) for q in E.LANES[i]['points']]


def build():
    assert E.DOC['revision'] == 126, E.DOC['revision']
    P = E.LanePatch([], 126, 127)
    a = pts(LANE); exits = list(E.LANES[PORTAL]['next'])
    target = pts(exits[0])[0]
    fa = R.unit(a[0], a[1]); fb = R.unit(target, pts(exits[0])[1])
    P.set_points(LANE, R.curve(a[0], fa, target, fb, steps=10), E.LANES[LANE]['width'])
    P.disable([PORTAL], closure=False)
    P.exits(LANE, exits)
    return P


if __name__ == '__main__':
    r = build().write(OUT)
    print(OUT, r['lanes'][0]['points'][0], r['lanes'][0]['points'][-1], r['nexts'], r['disableLanes'])
