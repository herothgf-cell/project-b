"""은행로 west of the school-zone crossing to the map's west edge (map r116 -> r117, 2026-12-01).
See tools/map_road_add.py and tools/map_review_r116_plan.py.

West downtown, fourth part (user request "지도 끝까지 은행로 이어서"). Kakao roadview (2026-06, panorama 1211612018,
looking west-north-west) shows 은행로 is still one-way past the crossing: yellow lines on both kerbs, white dashed lanes.
The aerial carriageway runs west-north-west from the crossing's west crosswalk (103, 1432.4) to the map edge (x 0) at
about z 1476 (kerb to kerb about 14 m). The game has nothing there.
- a 14 m road strip and three 3.3 m lanes (3.5 m apart) on the aerial centre line, from just past the west crosswalk to
  the map edge (centre x 2, left lane x 0.5); they end there like the cross road's south-west-bound lane does at the map edge;
- the crossing (review:r116:J1135_14285): the r116 lanes go straight on into them; its signal program gets the straight
  movement in the 은행로 stage;
- sidewalk pieces across the new road are cut back.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r117_plan.py [--check <dir>]
Output: config/maps/review/r117-eungye-ro-edge.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
import map_review_r116_plan as P116  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r117-eungye-ro-edge.json'
J4 = P116.J4
HEAD = P116.P115.P114.unit(J4, (20.0, 1471.0))     # west-north-west, aerial centre at x 55 (z 1455) and x 20 (z 1471)
RIGHT = (HEAD[1], -HEAD[0])
S_START = 15.5                                     # past the west crosswalk (centre 103, 1432.4; 4 m deep)
X_EDGE = 2.0                                       # centre line end: the left lane (3.5 m to the left) stays inside x >= 0
OFFS = (-3.5, 0.0, 3.5)
LANE_W, ROAD_W = 3.3, 14.0
STRIP = 'road:review:r117:eungye-ro-edge'
R4 = P116.R4


def at(s, v=0.0):
    return (J4[0] + HEAD[0] * s + RIGHT[0] * v, J4[1] + HEAD[1] * s + RIGHT[1] * v)


def build():
    assert E.DOC['revision'] == 116, E.DOC['revision']
    P = R.JunctionPatch([], 116, 117)
    s_end = (X_EDGE - J4[0]) / HEAD[0]
    P.strip(STRIP, [at(8.0), at(s_end)], ROAD_W, P116.P115.STYLE_ROAD)
    for k, v in enumerate(OFFS, 1):
        n = int(s_end - S_START) + 1
        pts = [at(S_START + (s_end - S_START) * i / (n - 1), v) for i in range(n)]
        item = P.lane(f'review:r117:{k}', pts, P116.P115.STYLE_LANE, P116.SOURCE, width=LANE_W, road_name=P116.P115.NAME)
        item['ruleId'] = R4
        P.turn(f'review:r117:turn:x4-straight-{k}', f'review:r116:{k}:d', item['id'], P116.P115.P114.EW_EB, R4, 0, source=P116.SOURCE)
    cut = P.clip_sidewalks(at(8.0), at(s_end), ROAD_W / 2 + .2, 'r117')
    for k in (1, 2, 3):
        path = E.resample(P.pts(f'review:r117:turn:x4-straight-{k}'), 2.0)
        for i, (a, b) in enumerate(zip(path, path[1:])):
            cut += P.clip_sidewalks(a, b, 1.7, f'r117t{k}-{i}')
    P.cut = sorted(set(cut))
    prog = P116.signal_program()
    g0 = next(g for g in prog['groups'] if g['id'] == f'{R4}:0:1:vehicle:-1')
    gid = f'{R4}:0:1:vehicle:0'
    prog['groups'].append(dict(g0, id=gid, turn=0))
    next(s for s in prog['stages'] if g0['id'] in s['groups'])['groups'].append(gid)
    P.set_signals = [prog]
    P.s_end = s_end
    return P


if __name__ == '__main__':
    P = build()
    r = P.result(); r['setSignals'] = P.set_signals
    OUT.write_text(json.dumps(r, ensure_ascii=False, indent=1), encoding='utf-8')
    print(OUT, 'length', round(P.s_end - S_START, 1), {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'cut', len(P.cut), 'off', len(P.disableObjects))
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r117.jpg', (60, 1452), 120, 'r117 은행로 to the map edge')
