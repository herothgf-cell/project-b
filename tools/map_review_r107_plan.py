"""J026 (J10580_1415) crosswalks under the overpass (map r106 -> r107, 2026-11-30). See tools/map_review_r105_plan.py.

J026-1 lists five crosswalks. Three are already in the game: (1) the north-west approach is the J076 arterial crossing
(r103 / r104), (4) and (5) are the J074 arterial and ramp crossings (r105). The two left:
- (2) across the two NNE ramp lanes east of the overpass: the aerial band is centred about (1074.4, 144.9) with 5 m
  stripes along the ramp (heading about 20 deg). Game lanes A2218G611760 / 611729 pass 3.6 m apart there; the crossing
  is centred on the pair, 8 m wide, 5 m deep, across the lanes (as the r105 ramp crossing further south).
- (3) the small crossing over the eastern one-lane road: aerial (1080.6..1085.9, 134.3..138.4); game lane
  A222BC004212 (heading 351 deg) at (1083.9, 136.4). 4.4 m wide, 4 m deep.
The game's ground road beside the overpass sits west of the real one here (see the J074-1 note), so both are placed on
the game lanes. Paint only. J026-2 (floating yellow pieces) is a code change: ReviewedMarkSuppression.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r107_plan.py
Output: config/maps/review/r107-j026-crosswalks.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r107-j026-crosswalks.json'
CROSSWALK = 'review:r56:J055:crosswalk:020'
AERIAL2, AERIAL3 = (1074.35, 144.9), (1083.25, 136.3)


def nearest(lane_id, p):
    pts = E.resample([(q['x'], q['z']) for q in E.LANES[lane_id]['points']], 0.2)
    return min(pts, key=lambda q: math.dist(q, p))


def heading(lane_id, p):
    pts = [(q['x'], q['z']) for q in E.LANES[lane_id]['points']]
    i = min(range(len(pts) - 1), key=lambda k: math.dist(pts[k], p) + math.dist(pts[k + 1], p))
    a, b = pts[i], pts[i + 1]
    return math.degrees(math.atan2(b[0] - a[0], b[1] - a[1])) % 360


def build():
    assert E.DOC['revision'] == 106, E.DOC['revision']
    P = E.LanePatch([], 106, 107)
    a, b = nearest('A2218G611760:0', AERIAL2), nearest('A2218G611729:0', AERIAL2)
    assert 3.0 < math.dist(a, b) < 4.2, math.dist(a, b)
    P.copy_mark(CROSSWALK, 'review:r107:J026:crosswalk:ramp').update(
        x=round((a[0] + b[0]) / 2, 3), z=round((a[1] + b[1]) / 2, 3), yaw=round(heading('A2218G611760:0', a), 3),
        width=8.0, length=5.0)
    c = nearest('A222BC004212:0', AERIAL3)
    P.copy_mark(CROSSWALK, 'review:r107:J026:crosswalk:east').update(
        x=round(c[0], 3), z=round(c[1], 3), yaw=round(heading('A222BC004212:0', c), 3), width=4.4, length=4.0)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f['x'], f['z'], f['yaw'], f['width']) for f in r['addFacilities']])
