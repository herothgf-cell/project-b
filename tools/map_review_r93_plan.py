"""은계번영길 (J5750 - J6480 - J7204) westbound to one lane, north kerb and straight centre line
(map r92 -> r93, 2026-11-28). See tools/map_geometry_edit.py and tools/map_lane_edit.py.

J023-1 / J023-2: Kakao roadview (2026-06, x 620 looking west) and the aerial show one westbound lane between a
straight centre line (z about 258.3) and the north kerb (z about 261.5), with a wide sidewalk beyond it. The game
had two westbound lanes: the outer one (local:7087:2635:5869:2642, z 261.4-263.9) on the real sidewalk and an
r47 second lane (reviewed:r47:D:west-inner, x 667-596) that rejoins it; the r47 centre line curved between them
(z 255.5-259.3) and the carriageway reached z 265.8.
- westbound: one 3.2 m lane at z 259.7 from x 603 to 700, easing to the existing ends (x 708.6 z 261.3 at J7204,
  x 595.8 z 261.9 before J5750); the r47 second lane and its dark strip are switched off;
- the north kerb moves from z 265.8 to 261.75 between x 610 and 700, easing back over x 600-610 where the lane
  returns to its J5750 end (Edit on the road strip and sidewalks only; the sidewalk keeps its
  outer edge, so it widens as in the aerial); lanes, paint and the signal poles stay;
- paint: the r47 curved centre line and the two-lane westbound dividers are removed; a straight centre line at
  z 257.9 (gap at the mid-block crosswalk), the north edge line on the new lane edge (z 261.3);
- the mid-block crosswalk spans the new carriageway (z 248.8-261.75); the westbound stop line covers one lane.
The eastbound lanes stay as reviewed in r47 (the user note for this street: check lanes, centre line and poles).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r93_plan.py [--check <dir>]
Output: config/maps/review/r93-eungye-beonyeong-gil.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r93-eungye-beonyeong-gil.json'
REF = [(560.0, 257.7), (730.0, 256.85)]          # eastward: + = north
KERB_OLD, KERB_NEW = 8.5, 4.45
OBJECTS = [o['id'] for o in E.DOC['scene']['objects']]
KEEP = ['road:reviewed:r47:D:west-inner', 'road:37612023:A0020000:965:0', 'road:37612023:A0020000:1092:0']   # off / J7204 cross road
EDIT_K = G.Edit(REF, s0=50.0, s1=140.0, controls=[(-KERB_OLD, -KERB_OLD), (KERB_OLD, KERB_NEW)], taper=(10, 6), fade=1.5,
                skip=list(E.LANES) + [f['id'] for f in E.DOC['facilities']] + [o for o in OBJECTS if o.startswith('road:polish:')] + KEEP)
WB = ['local:7087:2635:5869:2642', 'local:7087:2635:5869:2642:part:1', 'local:7087:2635:5869:2642:part:2']
INNER = 'reviewed:r47:D:west-inner'
WB_Z, WB_W = 259.7, 3.2
CENTRE_Z, EDGE_Z = 257.9, 261.3
REMOVE = [f['id'] for f in E.DOC['facilities'] if f['id'].startswith(('reviewed:r47:D:median', 'reviewed:r47:D:west'))]
EDGES = [f['id'] for f in E.DOC['facilities'] if f['id'].startswith('reviewed:r47:D:edge:1:')]
LINE_SRC = 'reviewed:r47:D:median:east:0'


def wb_z(x):
    """target westbound lane line: flat at WB_Z, easing to the existing ends"""
    if x >= 700:
        u = G.smooth((x - 700) / 8.6); return WB_Z + (261.3 - WB_Z) * u
    if x <= 603:
        u = G.smooth((603 - x) / 7.2); return WB_Z + (261.9 - WB_Z) * u
    return WB_Z


def line(P, new_id, a, b, width=.15):
    item = P.copy_mark(LINE_SRC, new_id)
    item.update(x=round((a[0] + b[0]) / 2, 4), z=round((a[1] + b[1]) / 2, 4), width=width,
                yaw=round(math.degrees(math.atan2(b[0] - a[0], b[1] - a[1])) % 360, 3), length=round(math.dist(a, b), 4))


def build():
    assert E.DOC['revision'] == 92, E.DOC['revision']
    P = E.LanePatch([EDIT_K], 92, 93)
    # westbound: one lane
    for lid in WB:
        pts = P.pts(lid)
        x0, x1 = pts[0][0], pts[-1][0]
        n = max(2, int(abs(x1 - x0) / 1.0) + 1)
        P.set_points(lid, [(x0 + (x1 - x0) * i / (n - 1), wb_z(x0 + (x1 - x0) * i / (n - 1))) for i in range(n)], width=WB_W)
    P.exits('local:7087:2635:5869:2642:part:1', ['local:7087:2635:5869:2642:part:2'])
    P.disable([INNER], closure=False)
    if 'road:' + INNER in OBJECTS:
        P.disableObjects.append('road:' + INNER)
    # paint
    P.remove_mark(REMOVE)
    for k, (a, b) in enumerate(((590.0, 619.0), (619.0, 644.0), (652.0, 680.0), (680.0, 708.0))):
        line(P, f'review:r93:J023:centre:{k}', (a, CENTRE_Z), (b, CENTRE_Z))
    for e in EDGES:
        f = dict(E.FACILITIES[e]); f.update(z=EDGE_Z); P.facilities[e] = f
    cw = dict(E.FACILITIES['observed:commercial-midblock:crosswalk'])
    cw.update(z=round((248.8 + 261.75) / 2, 3), width=round(261.75 - 248.8, 3)); P.facilities[cw['id']] = cw
    st = dict(E.FACILITIES['observed:commercial-midblock:west-stop'])
    st.update(z=WB_Z, width=WB_W); P.facilities[st['id']] = st
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list) and v})
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'west.jpg', (615, 258), 50, 'r93 은계번영길 west')
        P.check(out / 'east.jpg', (675, 258), 50, 'r93 은계번영길 east')
