"""J009-3: pink roundabout central island widened to the aerial's 20 m (map r122 -> r123, 2026-12-02).
See tools/map_lane_edit.py.

The card measures the real central island at about 20 m across; the game island
(reviewed:pink-roundabout:island) is a 16 m circle. Kakao aerial at (507.4, 87.7), 10.4 px/m: the planted island with its
kerb spans about 220 px, 21 m. The circulating lanes run at radius 13.2 m (3.5 m wide, inner edge 11.45 m) and the
ring's lane-edge dashes are at 11.5 m, so a 10 m radius island leaves 1.5 m of carriageway inside the lanes and moves
no lane or paint: only the island polygon is redrawn, same centre and point count.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r123_plan.py
Output: config/maps/review/r123-j009-island.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r123-j009-island.json'
ISLAND = 'reviewed:pink-roundabout:island'
RADIUS = 10.0


def build():
    assert E.DOC['revision'] == 122, E.DOC['revision']
    P = E.LanePatch([], 122, 123)
    o = E.OBJECTS[ISLAND]
    p = [(q['x'], q['z']) for q in o['points']]
    c = (sum(x for x, _ in p) / len(p), sum(z for _, z in p) / len(p))
    n = len(p)
    ring = [(c[0] + RADIUS * math.cos(2 * math.pi * k / n), c[1] + RADIUS * math.sin(2 * math.pi * k / n)) for k in range(n)]
    P.objects[ISLAND] = dict(id=ISLAND, width=o['width'], points=G._mp(ring))
    return P


if __name__ == '__main__':
    r = build().write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list)})
