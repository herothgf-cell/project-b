"""J5852 main-road stop lines (map r108 -> r109, 2026-11-30). See tools/map_review_r102_plan.py.

J056-5: the aerial shows a white stop line on each main-road approach of J5852_16963 (west approach SE-bound,
east approach NW-bound), with lane arrows behind them. The game paints the arrows (two lanes each way since r87) but
no stop line: the junction has no signal program, so TrafficSystem generates none. Each approach gets a document stop
line across both lanes, 1 m before the lane ends (the junction surface starts there; the aerial lines lie 8..10 m
further in, where the game junction surface is). It carries the J5852 junction id so it is not taken for J5057's.
The arrows stay as they are (the real third lane's left arrow has no game lane).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r109_plan.py
Output: config/maps/review/r109-j056-stop-lines.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r109-j056-stop-lines.json'
JID, STOP_SRC, BACK, WIDTH = 'J5852_16963', 'reviewed:J5057-N:stop', 1.0, 7.0
APPROACHES = [('west', 1, ['local:4974:17454:5645:17011:part:2', 'local:4914:17388:5607:16931:part:2']),
              ('east', -1, ['local:7260:14995:6050:16894:part:2', 'local:7319:15001:6080:16946:part:2'])]


def build():
    assert E.DOC['revision'] == 108, E.DOC['revision']
    P = E.LanePatch([], 108, 109)
    for name, sign, lanes in APPROACHES:
        ends, dirs = [], []
        for lid in lanes:
            pts = [(p['x'], p['z']) for p in E.LANES[lid]['points']]
            a, b = pts[-2], pts[-1]; L = math.dist(a, b)
            ends.append(b); dirs.append(((b[0] - a[0]) / L, (b[1] - a[1]) / L))
        f = (sum(d[0] for d in dirs), sum(d[1] for d in dirs)); L = math.hypot(*f); f = (f[0] / L, f[1] / L)
        c = (sum(p[0] for p in ends) / 2 - f[0] * BACK, sum(p[1] for p in ends) / 2 - f[1] * BACK)
        P.copy_mark(STOP_SRC, f'review:r109:J056:{name}:stopLine').update(
            junctionId=JID, axis=0, sign=sign, text='게임 설정', x=round(c[0], 3), z=round(c[1], 3),
            yaw=round(math.degrees(math.atan2(f[0], f[1])) % 360, 3), width=WIDTH, length=.4)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f['x'], f['z'], f['yaw']) for f in r['addFacilities']])
