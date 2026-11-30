"""J076 (임시 HD 교차로 322) paved traffic island (map r105 -> r106, 2026-11-30). See tools/map_review_r103_plan.py.

J076-2: in the game the connector mouth leaves a small kerbed triangle (about 10 m, green inside) south of the connector.
The aerial shows a paved plaza island instead, reaching about 10 m further west into the arterial's widened mouth and
about 6 m further south (read off the aerial at the r105 view centred on (1048, 197), 0.0962 m/px):
west tip (1036.5, 195.1), north-east along the connector kerb, south tip (1050.9, 177.8). No game lane runs through that
area (the nearest is the connector lane A2218G611517:0 north of it), so one paved sidewalk polygon covers the old triangle
and the new part; the old kerb pieces stay. The polygon keeps at least CLEAR m between every enabled lane edge and its
outline (the map validator rejects lane edges inside pavement). No lane, junction or signal change.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r106_plan.py
Output: config/maps/review/r106-j076-island.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r106-j076-island.json'
SRC = 'sidewalk:generated:3639'
CLEAR = 0.25
# Clockwise from the west tip: connector kerb, the old island's east kerb (inner side), the south tip.
RING = [(1037.4, 194.6), (1046.6, 195.0), (1052.6, 196.3), (1057.5, 197.6), (1059.1, 200.5),
        (1053.0, 184.6), (1050.8, 178.6)]


def _segd(p, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]; L = dx * dx + dy * dy
    t = 0 if L == 0 else max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / L))
    return math.dist(p, (a[0] + t * dx, a[1] + t * dy))


def _inside(p, poly):
    x, y = p; c = False
    for i in range(len(poly)):
        a, b = poly[i], poly[i - 1]
        if (a[1] > y) != (b[1] > y) and x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]:
            c = not c
    return c


def clearance():
    worst = []
    for l in E.DOC['lanes']:
        if l.get('disabled'):
            continue
        pts = [(p['x'], p['z']) for p in l['points']]
        if min(math.dist(p, RING[0]) for p in pts) > 80:
            continue
        d = 9e9
        for q in E.resample(pts, 0.5):
            if _inside(q, RING):
                d = -1; break
            d = min(d, min(_segd(q, RING[i], RING[i - 1]) for i in range(len(RING))))
        worst.append((d - l['width'] / 2, l['id']))
    return sorted(worst)[:4]


def build():
    assert E.DOC['revision'] == 105, E.DOC['revision']
    c = clearance()
    assert c[0][0] >= CLEAR, c
    P = E.LanePatch([], 105, 106)
    P.addObjects.append(dict(id='sidewalk:review:r106:J076:island', copyOf=SRC, width=E.OBJECTS[SRC]['width'],
                             points=G._mp(RING)))
    return P, c


if __name__ == '__main__':
    P, c = build()
    P.write(OUT)
    print(OUT, 'closest lane edges', [(round(d, 2), i) for d, i in c])
