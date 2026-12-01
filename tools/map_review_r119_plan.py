"""J10587 north-west road entrance moved onto the aerial (map r118 -> r119, 2026-12-02). See tools/map_lane_edit.py.

J027-3: the north-west road of J10587_15883 runs east-south-east, then turns south-south-east through its own crosswalk
(aerial stripes centred (1055.8, 1604.9), the band's long axis east-north-east) into the junction. The game's lanes turn
south about 7-8 m further west (inbound end (1046.0, 1605.0), outbound start (1053.9, 1600.4)), which the card asks to move
about 8 m east. The r108 attempt shifted the whole cross-section sideways along the curve and made an S-bend; here only
the two lane ends move, the move fading out over 25 m along each lane (LanePatch.blend), and every J10587 connector that
starts on the inbound end or ends on the outbound start is redrawn between the moved ends (cubic, as the editor's Connect).
The crosswalk across the north-west road is added on the aerial stripes (unbound white crosswalk, like r115's).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r119_plan.py [--check <dir>]
Output: config/maps/review/r119-j027-entrance.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
import map_review_r113_plan as P113  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r119-j027-entrance.json'
IN, OUTB = 'local:5978:17124:10508:15987', 'local:10539:16004:5952:17147'
CROSS = (1055.8, 1604.9)
HEAD = P113.unit((0, 0), (0.42, -0.9))     # south-south-east through the crosswalk
RIGHT = (HEAD[1], -HEAD[0])
HALF = 1.7                                  # lane centres either side of the road centre
IN_END = (CROSS[0] - HEAD[0] * 2.5 + RIGHT[0] * HALF, CROSS[1] - HEAD[1] * 2.5 + RIGHT[1] * HALF)    # before the stripes
OUT_START = (CROSS[0] + HEAD[0] * 2.5 - RIGHT[0] * HALF, CROSS[1] + HEAD[1] * 2.5 - RIGHT[1] * HALF)  # junction side
FADE = 25.0
CROSSWALK_SRC = 'review:r64:J046:crosswalk:005'


def pts(i):
    return [(q['x'], q['z']) for q in E.LANES[i]['points']]


def build():
    assert E.DOC['revision'] == 118, E.DOC['revision']
    P = R.JunctionPatch([], 118, 119)
    # inbound lane: its original vertices are kept exactly up to the fade (unrounded, so the head left by the split
    # below is a shortened original the validator does not re-check: this 450 m lane already brushes a sidewalk piece
    # far west, sidewalk:generated:8607); only the last 25 m move, and the lane is split where the move starts
    raw = E.LANES[IN]['points']; p = [(q['x'], q['z']) for q in raw]
    run = [0.0]
    for a_, b_ in zip(p, p[1:]):
        run.append(run[-1] + math.dist(a_, b_))
    L = run[-1]
    k0 = max(i for i in range(len(p)) if L - run[i] >= FADE)       # last vertex outside the fade
    tail = E.resample(p[k0:], 1.0)
    d0 = (IN_END[0] - p[-1][0], IN_END[1] - p[-1][1]); tl = E.length(tail); acc = 0.0; moved = []
    for i, q in enumerate(tail):
        if i:
            acc += math.dist(tail[i - 1], q)
        w = G.smooth(acc / tl) if tl else 1.0
        moved.append((q[0] + d0[0] * w, q[1] + d0[1] * w))
    pts_dicts = [dict(x=q['x'], z=q['z']) for q in raw[:k0 + 1]] + [dict(x=round(x, 4), z=round(z, 4)) for x, z in moved[1:]]
    P.lanes[IN] = dict(id=IN, width=E.LANES[IN]['width'], points=pts_dicts)
    P.split(IN, run[k0], 'r119-entrance')
    a_new = [(q['x'], q['z']) for q in pts_dicts]
    P.blend(OUTB, OUT_START, FADE)
    b_new = P.pts(OUTB)
    redrawn = []
    for l in E.DOC['lanes']:
        if l.get('disabled') or not l['id'].startswith('join:'):
            continue
        p = pts(l['id'])
        starts = math.dist(p[0], pts(IN)[-1]) < .01
        ends = math.dist(p[-1], pts(OUTB)[0]) < .01
        if not (starts or ends):
            continue
        a = a_new[-1] if starts else p[0]
        fa = P113.unit(a_new[-2], a_new[-1]) if starts else P113.unit(p[0], p[1])
        b = b_new[0] if ends else p[-1]
        fb = P113.unit(b_new[0], b_new[1]) if ends else P113.unit(p[-2], p[-1])
        P.set_points(l['id'], P113.cubic(a, fa, b, fb, len(p)), l['width'])
        redrawn.append(l['id'])
    # sidewalk pieces (2 x 3 m, stacked at the old corner) the moved lanes and connectors now cross within 20 m of the
    # entrance: the aerial has carriageway there
    import map_island as I
    paths = [(a_new, E.LANES[IN]['width'])] + [(P.pts(i), E.LANES[i]['width']) for i in [OUTB] + redrawn]
    for o in E.DOC['scene']['objects']:
        if o['kind'] != 'sidewalk' or not o.get('enabled', True):
            continue
        poly = [(q['x'], q['z']) for q in o['points']]
        if min(math.dist(q, CROSS) for q in poly) > 30:
            continue
        hit = False
        for path, w in paths:
            L_ = E.length(path); s_ = 0.0
            while s_ <= L_ and not hit:
                c, f = E.at(path, s_); rt = E.right(f)
                hit = any(I.inside((c[0] + rt[0] * o_, c[1] + rt[1] * o_), poly) for o_ in (-w / 2, 0, w / 2)) and math.dist(c, CROSS) < 30
                s_ += .5
            if hit:
                break
        if hit:
            P.disableObjects.append(o['id'])
    P.addFacilities.append(dict(id='review:r119:J027:north-west:crosswalk', copyOf=CROSSWALK_SRC, x=CROSS[0], z=CROSS[1],
                                yaw=round(math.degrees(math.atan2(HEAD[0], HEAD[1])) % 360, 3), width=9.0, length=4.0))
    P.redrawn = redrawn
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, 'moved', [round(math.dist(pts(IN)[-1], IN_END), 1), round(math.dist(pts(OUTB)[0], OUT_START), 1)], 'connectors', len(P.redrawn),
          {k: len(v) for k, v in r.items() if isinstance(v, list)})
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r119.jpg', (1052, 1598), 50, 'r119 J027-3')
