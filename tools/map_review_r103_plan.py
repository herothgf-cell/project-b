"""J076 (임시 HD 교차로 322) crosswalks (map r102 -> r103, 2026-11-30). See tools/map_review_r90_plan.py.

J076-1: the aerial shows white crosswalks where the curved connector meets the diagonal arterial, the game has none.
- across the connector mouth (stripes about (1048.4, 197.6)): placed with map_review_marks.crossing (lane direction),
  widened to the 7 m connector strip;
- the long oblique crossing over the arterial's east part: read off the aerial as a band from (1036.5, 157.6) to
  (1042.7, 184.0), 27 m long and 5 m deep.
The third one the card lists (E4, west lanes of the NNE road) is left out: its stripes run along the road there and
the band cannot be read reliably. Paint only (no junction), as r90.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r103_plan.py
Output: config/maps/review/r103-j076-crosswalks.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_review_marks as M  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r103-j076-crosswalks.json'
CROSSWALK = 'review:r56:J055:crosswalk:020'
A, B = (1036.5, 157.6), (1042.7, 184.0)


def build():
    assert E.DOC['revision'] == 102, E.DOC['revision']
    P = E.LanePatch([], 102, 103)
    g = M.crossing((1048.3, 198.4))
    P.copy_mark(CROSSWALK, 'review:r103:J076:crosswalk:connector').update(
        x=round(g['x'], 3), z=round(g['z'], 3), yaw=round(g['yaw'], 3), width=7.0, length=4.0)
    L = math.dist(A, B); u = ((B[0] - A[0]) / L, (B[1] - A[1]) / L); f = (u[1], -u[0])
    P.copy_mark(CROSSWALK, 'review:r103:J076:crosswalk:arterial').update(
        x=round((A[0] + B[0]) / 2, 3), z=round((A[1] + B[1]) / 2, 3), yaw=round(math.degrees(math.atan2(f[0], f[1])) % 360, 3),
        width=round(L, 3), length=5.0)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f['x'], f['z'], f['yaw'], f['width']) for f in r['addFacilities']])
