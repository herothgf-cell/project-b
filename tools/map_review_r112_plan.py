"""J5057 corner traffic islands (map r111 -> r112, 2026-11-30). See tools/map_island.py.

J008-4: the aerial shows a triangular island at each of the four corners of J5057_4449, between the channelised right
turn and the junction. The game's right turns (reviewed:J5057-N:right + its join, and the three turn-1 joins of the
east, south and west approaches) already follow the real slip roads, but the corner between them and the junction is
open asphalt. map_island.island() finds, between each slip path and the junction centre, the free piece at least
0.4 m from every lane edge and outside every crosswalk / stop line; each becomes one paved island polygon (sidewalk,
copied from sidewalk:generated:3639). They are smaller than the real islands, because the game's through lanes and
crossings sit closer to the corners. No lane, signal or crossing changes.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r112_plan.py
Output: config/maps/review/r112-j5057-islands.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_island as I  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r112-j5057-islands.json'
SRC = 'sidewalk:generated:3639'
CENTRE = (506.0, 445.0)
SLIPS = {'north-west': ['reviewed:J5057-N:right', 'join:reviewed:J5057-N:right'],
         'north-east': ['join:local:6283:4335:5335:4564:1'],
         'south-east': ['join:local:5121:2697:5122:4210:1'],
         'south-west': ['join:local:2123:4953:4780:4331:1']}


def build():
    assert E.DOC['revision'] == 111, E.DOC['revision']
    P = E.LanePatch([], 111, 112)
    out = {}
    for name, ids in SLIPS.items():
        poly, obs = I.island(ids, CENTRE)
        assert poly, name
        gap = min(obs.lane_gap(p)[0] for p in poly)
        assert gap >= I.CLEAR - 1e-6, (name, gap)
        P.addObjects.append(dict(id=f'sidewalk:review:r112:J5057:island:{name}', copyOf=SRC, width=E.OBJECTS[SRC]['width'],
                                 points=G._mp(poly)))
        out[name] = (round(I.area(poly), 1), round(gap, 2))
    return P, out


if __name__ == '__main__':
    P, out = build()
    P.write(OUT)
    print(OUT, out)
