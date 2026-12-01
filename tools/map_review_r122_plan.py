"""J012-2: the east-west road between J010 and J012 inside its real outer lines (map r121 -> r122, 2026-12-02).
See tools/map_lane_edit.py.

The card notes continuous white solid lines on both outer sides (bicycle lanes). Game view against the aerial
(r121 trial, (565, 257)): east of J012 the game paints clean solid outer lines; between J010 and J012 (x 521-563) the
outer paint breaks into fragments, because the two approach-pocket splits run outside the real lines: the aerial's outer
solid lines are at z about 263.3 (north) and 251.8 (south), the yellow centre at about 257.4; the game's west-bound
pocket pair ends at z 264.5 / 260.1 (into J010) and the east-bound pair at 251.1 / 255.5 (into J012).
- the four pocket lanes keep their split point (x 541.3) and move their junction ends onto two 2.9 m lanes per side
  inside the real lines (west-bound 261.8 / 258.9, east-bound 253.2 / 255.9), the move fading over the lane;
  their J010 / J012 connectors are redrawn from the moved ends (cubic, as the editor's Connect);
- continuous white solid outer lines on z 263.3 and 251.8 between the J010 and J012 crosswalks (x 521-563), as
  1.5 m white line pieces (copy of an unbound white line facility).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r122_plan.py [--check <dir>]
Output: config/maps/review/r122-j012-outer-lines.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_review_r113_plan as P113  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r122-j012-outer-lines.json'
MOVES = {  # lane: new end z (x of the end stays)
    'editor:segment:bG9jYWw6NTYzMzoyNjQzOjUxOTU6MjY0NQ:p14-approach': 261.8,   # west-bound outer, into J010
    'local:5632:2599:5194:2601': 258.9,                                         # west-bound inner
    'editor:segment:bG9jYWw6NTE5NDoyNTEzOjU2MzI6MjUxMQ:p14-approach': 253.2,   # east-bound outer, into J012
    'local:5194:2557:5632:2555': 255.9,                                         # east-bound inner
}
LANE_W = 2.9
LINES = (263.3, 251.8)
X0, X1, PIECE = 521.0, 563.0, 1.5
LINE_SRC = 'reviewed:pink-roundabout:dash:0'


def pts(i):
    return [(q['x'], q['z']) for q in E.LANES[i]['points']]


def build():
    assert E.DOC['revision'] == 121, E.DOC['revision']
    P = E.LanePatch([], 121, 122)
    for lid, z in MOVES.items():
        p = pts(lid)
        P.blend(lid, (p[-1][0], z), E.length(p), end=True)
        P.set_points(lid, P.pts(lid), LANE_W)
        q = P.pts(lid)
        for j in E.LANES[lid]['next']:
            jp = pts(j); nb = pts(E.LANES[j]['next'][0])
            P.set_points(j, P113.cubic(q[-1], P113.unit(q[-2], q[-1]), jp[-1], P113.unit(jp[-2], jp[-1]), len(jp)), E.LANES[j]['width'])
    n = int((X1 - X0) / PIECE)
    for side, z in zip(('north', 'south'), LINES):
        for k in range(n):
            x = X0 + PIECE * (k + .5)
            P.addFacilities.append(dict(id=f'review:r122:J012:outer:{side}:{k}', copyOf=LINE_SRC, x=round(x, 3), z=z, yaw=90.0,
                                        width=.15, length=PIECE + .02))
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list)})
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r122.jpg', (545, 258), 60, 'r122 J012-2')
