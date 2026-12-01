"""J059-3: Suin-ro east-bound fourth lane retired at J6478 (map r119 -> r120, 2026-12-02). See tools/map_lane_edit.py.

Kakao roadview (2026-06, x about 598) shows three straight east-bound lanes and a kerb-side stopping bay. Against the
aerial lane lines (x 575-645) the game's east-bound lanes 1-3 (lateral -8.0 / -4.7 / -1.45 m from (600, 410)) sit on the
real lanes; lane 4 (A2218G611418, +1.7 m) runs on the real white edge line and lane 5 (local:5252:..., +6.0 m, into the
P10 junction) on the bay. User decision (2026-12-02, after a marked game view): retire lane 4.
- A2218G611418:1 (x 541.6-572.8) and :2 (x 572.8-655.2) are retired with the lane change from lane 3 into lane 4;
  A2218G611418:0 keeps its lane change into lane 3, so lane-4 traffic merges into lane 3 at x 542-573;
- A2218G611419:0 (east of the junction) keeps its other feed (join:reviewed:P10:mainline-east from lane 5).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r120_plan.py
Output: config/maps/review/r120-j059-lane4.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r120-j059-lane4.json'
RETIRE = ['A2218G611418:1', 'A2218G611418:2', 'change:A2218G611417:A2218G611418']


def build():
    assert E.DOC['revision'] == 119, E.DOC['revision']
    P = E.LanePatch([], 119, 120)
    P.disable(RETIRE, closure=False)
    return P


if __name__ == '__main__':
    r = build().write(OUT)
    print(OUT, r['disableLanes'])
