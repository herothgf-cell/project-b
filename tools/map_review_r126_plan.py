"""J033-3 / J035-2 (optional): parking driveways west of the north-south road (map r125 -> r126, 2026-12-02).
See tools/map_road_add.py.

Both cards ask for a 6 m parking driveway on the junction's south-west side. The card's screen coordinates land on
the west side streets, which the game now has; the 2026 skyview shows what is still missing there:
- J035 (J1855_1391): a paved driveway leaving the north-south road's west kerb at about (178, 138) and running
  south-west down into the parking area (to about (163, 121));
- J033 (J1832_1891): the paved apron south-west of the junction, from the road's west kerb at about z 183 south
  past the green-roofed block into the parking lot (to about (172, 171)).
Paved surface only (copy of the 건지물길 / road 1072 strip, 5 m), no lanes: parking driveways carry no through
traffic; the player can drive in. Sidewalk pieces the driveways cross are cut.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r126_plan.py [--check <dir>]
Output: config/maps/review/r126-parking-driveways.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
import map_island as I  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r126-parking-driveways.json'
STYLE = 'road:37612023:A0020000:1072:0'
WIDTH = 5.0
DRIVEWAYS = {
    'J035': [(175.9, 140.5), (168.4, 131.5), (160.4, 122.0)],   # 0.8 m north-west of the shed (building 379)
    'J033': [(179.5, 183.5), (176.0, 180.0), (174.0, 175.0), (172.0, 171.0)],
}


def build():
    assert E.DOC['revision'] == 125, E.DOC['revision']
    P = R.JunctionPatch([], 125, 126)
    cut, near = [], []
    for key, line in DRIVEWAYS.items():
        line = E.resample(line, 1.0)
        P.strip(f'road:review:r126:{key}:parking-driveway', line, WIDTH, STYLE)
        for k, (a, b) in enumerate(zip(line[::2], line[2::2])):
            cut += P.clip_sidewalks(a, b, WIDTH / 2, f'r126{key}-{k}')
        for o in E.DOC['scene']['objects']:
            if o['kind'] != 'building' or not o.get('enabled', True):
                continue
            poly = [(q['x'], q['z']) for q in o['points']]
            if any(I.inside(q, poly) or min(math.dist(q, v) for v in poly) < WIDTH / 2 for q in line):
                near.append((key, o['id']))
    P.cut, P.near = cut, near
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'cut', len(P.cut), 'buildings near', P.near)
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r126-j035.jpg', (172, 132), 40, 'r126 J035-2')
        P.check(out / 'r126-j033.jpg', (174, 182), 40, 'r126 J033-3')
