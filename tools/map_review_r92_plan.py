"""J790 west-arm width taper and the J065 main-road north arm kerbs (map r91 -> r92, 2026-11-28).
See tools/map_geometry_edit.py (Edit) and tools/map_road_add.py.

J064-2 (J790_2695 west arm): the carriageway steps from 8 m (road:...:2545) to 13.7 m (road:...:3466 / 3960)
at x 33.6. The step becomes a taper over x 33.6-51.2: 3466 is switched off, 3960 starts at its second
vertex (x 51.2), and six short strips widen 8.4 -> 13.2 m in between; the sidewalk pieces along the taper
follow the new edges (Edit, strips and lanes left alone). The two lanes (+-2 m, 3.5 m) fit the narrowest piece.
J065-5 (main road north of the J065 crossroads, z 108-150): the strip is 26.6 m between kerbs at x 772.2 and
798.8; the aerial shows about 23 m (x 774.5-797.5). One Edit moves the west kerb 772.2 -> 773.6 with its
sidewalks and draws the southbound outer lanes in toward the fixed southbound inner lane (lanes stay 2.6 m or
more; a larger move put the outer lane on the kerb). The east side, the centre line (r91) and both inner lanes
stay: moving the northbound outer lane broke the G04 U-turn check. The move fades out before J7876
(z 108-145, taper 8 m).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r92_plan.py [--check <dir>]
Output: config/maps/review/r92-j790-j065-kerbs.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r92-j790-j065-kerbs.json'
OBJECTS = [o['id'] for o in E.DOC['scene']['objects']]
FAC = [f['id'] for f in E.DOC['facilities']]
STRIPS = [o for o in OBJECTS if o.startswith('road:')]
SIDEWALKS = [o for o in OBJECTS if o.startswith('sidewalk:')]

# --- J064-2: taper on the J790 west arm -------------------------------------------------------------
W_REF = [(0.0, 291.3), (13.0, 287.9), (25.9, 284.5), (33.6, 281.9), (39.8, 280.2), (51.2, 277.3), (62.7, 274.3), (74.1, 271.4)]
STYLE = 'road:37612022:A0020000:3960:0'
OLD_H, NEW_W0, NEW_W1 = 6.85, 8.4, 13.2
_e = G.Edit(W_REF, 0, 1, [(-1, -1), (1, 1)])
S_STEP = _e.project((33.6, 281.9))[0]        # station of the step
S_END = _e.project((51.2, 277.3))[0]
# sidewalks along the taper: their kerb edge (old +-6.85) comes in to the taper edge
taper = []
for k in range(5):
    s = S_STEP + (S_END - S_STEP) * k / 4
    h = (NEW_W0 + (NEW_W1 - NEW_W0) * k / 4) / 2
    taper.append((s, [(-OLD_H - 2.5, -h - 2.5), (-OLD_H, -h), (OLD_H, h), (OLD_H + 2.5, h + 2.5)]))
EDIT_W = G.Edit(W_REF, s0=S_STEP + .3, s1=S_END, controls=taper, taper=(.2, 3), fade=1.0,
                skip=list(E.LANES) + STRIPS + FAC)

# --- J065-5: main road north arm ----------------------------------------------------------------------
N_REF = [(785.5, 95.0), (785.5, 175.0)]      # northward: + = west
CTRL = [(-15.3, -15.3), (-13.3, -13.3), (-11.5, -11.5), (-3.9, -3.9), (-1.2, -1.2), (2.4, 2.4), (11.35, 10.2), (13.3, 11.9), (15.5, 14.1)]
EDIT_N = G.Edit(N_REF, s0=13.0, s1=45.0, controls=CTRL, taper=(6, 8), fade=1.5, min_lane=2.6,
                skip=[i for i in FAC if not i.startswith('reviewed:r47:A:')] + ['road:37612023:A0020000:688:0'])


def build():
    assert E.DOC['revision'] == 91, E.DOC['revision']
    P = R.RoadPatch([EDIT_W, EDIT_N], 91, 92)
    P.disableObjects.append('road:37612022:A0020000:3466:0'); P.objects.pop('road:37612022:A0020000:3466:0', None)
    o = next(o for o in E.DOC['scene']['objects'] if o['id'] == STYLE)
    P.objects[STYLE] = dict(id=STYLE, width=o['width'], points=o['points'][1:])
    line = E.resample([(33.6, 281.9), (39.8, 280.2), (51.2, 277.3)], .5)
    L = E.length(line)
    for k in range(6):
        a, b = L * k / 6, L * (k + 1) / 6 + (.3 if k < 5 else 0)
        w = NEW_W0 + (NEW_W1 - NEW_W0) * (k + .5) / 6
        P.strip(f'road:review:r92:J790-west-taper:{k}', R.cut(line, a, min(b, L)), w, STYLE)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list) and v})
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'j790.jpg', (45, 279), 50, 'r92 J790 west taper')
        P.check(out / 'j065.jpg', (785, 125), 60, 'r92 J065 north arm')
