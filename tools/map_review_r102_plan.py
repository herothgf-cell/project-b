"""J6199 main-road crosswalks onto the aerial stripes (map r101 -> r102, 2026-11-30). See tools/map_review_r57_plan.py.

J013-3: the two crosswalks across the main road at J6199_11987 (r55, 2.4 m deep, bicycle strip outside) lie at the
inner edge of the aerial stripes. Averaging the aerial brightness across each crossing (29 samples along the
stripes, every metre along the approach, outward = negative) gives the white stripes at
- north-west (a0 s1):  -11.5 .. -3.5 m from the game centre, red bicycle band outside;
- south-east (a0 s-1): -9.5 .. -1.5 m.
Both crossings move outward onto the stripe centres (7.5 / 5.5 m) and become 8 m deep. Their stop lines, generated
3.2 m outside the old outer stripe edge (over the real stripes), become document stop lines moved outward by the
same amount plus the extra depth (10.3 / 8.3 m), so they stay 3.2 m outside the bicycle strip as before
(TrafficSystem reads document stop lines as the stop distance; r57 does the same).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r102_plan.py <r101 dump map-audit.txt>
Output: config/maps/review/r102-j013-crosswalks.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r102-j013-crosswalks.json'
JID, CENTRE, DEPTH, STOP_SRC = 'J6199_11987', (619.9, 1198.7), 8.0, 'reviewed:J5057-N:stop'
# (crosswalk id, sign, outward move of the centre)
MOVES = [(f'review:r55:{JID}:a0:s1:crosswalk', 1, 7.5), (f'review:r55:{JID}:a0:s-1:crosswalk', -1, 5.5)]


def stops(audit):
    out = []
    for line in Path(audit).read_text(encoding='utf-8', errors='replace').splitlines():
        m = re.match(r'PAINT Stop line ' + JID + r' at=\(([-\d.]+), [-\d.]+, ([-\d.]+)\) dir=\(([-\d.]+), [-\d.]+, ([-\d.]+)\) w=([-\d.]+)', line)
        if m:
            out.append(tuple(map(float, m.groups())))
    return out


def build(audit):
    assert E.DOC['revision'] == 101, E.DOC['revision']
    P = E.LanePatch([], 101, 102)
    fac = {f['id']: f for f in E.DOC['facilities']}
    gen = stops(audit)
    for cid, sign, d in MOVES:
        c = fac[cid]; y = math.radians(c['yaw']); f = (math.sin(y), math.cos(y))
        if (CENTRE[0] - c['x']) * f[0] + (CENTRE[1] - c['z']) * f[1] < 0:
            f = (-f[0], -f[1])                      # f points toward the junction
        P.facilities[cid] = dict(id=cid, text=c['text'], x=round(c['x'] - f[0] * d, 3), z=round(c['z'] - f[1] * d, 3), yaw=c['yaw'],
                                 width=c['width'], length=DEPTH)
        # the generated stop line of this approach: same direction as f (traffic heads into the junction), nearest
        s = min((g for g in gen if g[2] * f[0] + g[3] * f[1] > .9), key=lambda g: math.dist(g[:2], (c['x'], c['z'])))
        move = d + (DEPTH - c['length']) / 2
        item = P.copy_mark(STOP_SRC, f'review:r102:J013:a0:s{sign}:stopLine')
        item.update(junctionId=JID, axis=0, sign=sign, text='게임 설정', x=round(s[0] - f[0] * move, 3), z=round(s[1] - f[1] * move, 3),
                    yaw=round(math.degrees(math.atan2(f[0], f[1])) % 360, 3), width=s[4], length=.4)
    return P


if __name__ == '__main__':
    P = build(sys.argv[1])
    r = P.write(OUT)
    print(OUT, r['facilities'], r['addFacilities'])
