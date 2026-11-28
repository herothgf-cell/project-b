"""J2262 west road: yellow school crosswalk and crosswalk-ahead diamond (map r94 -> r95, 2026-11-28).
See tools/map_review_marks.py (r56 helpers).

J041-2: the aerial shows a yellow school-zone crosswalk across the road west of J2262_11010, near its west end at
the big road (about (184, 1084)), and a crosswalk-ahead diamond about 15 m east of it (about (197, 1095)) on the
westbound lane; the game has neither. The crosswalk is placed across the lanes (M.crossing, the road runs at
bearing 74.7) and the diamond on the nearest lane (M.on_lane).
J041-3 (white rectangles along the south edge): they are the game's sidewalk pieces, not road paint; no change.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r95_plan.py
Output: config/maps/review/r95-j2262-crosswalk.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_review_marks as M  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r95-j2262-crosswalk.json'
YELLOW, DIAMOND = 'review:r55:J2145_15970:a0:s-1:crosswalk', 'review:r56:J055:line:332'
ROAD_BEARING = 74.7


def build():
    assert E.DOC['revision'] == 94, E.DOC['revision']
    P = E.LanePatch([], 94, 95)
    b = math.radians(ROAD_BEARING)
    g = M.crossing((184.0, 1084.0), direction=(math.sin(b), math.cos(b)))
    P.copy_mark(YELLOW, 'review:r95:J041:crosswalk').update(
        x=round(g['x'], 3), z=round(g['z'], 3), yaw=round(g['yaw'], 3), width=round(g['width'], 3), length=round(g['length'], 3))
    d = M.on_lane((197.0, 1095.0), width=1.6, length=5.0)
    P.copy_mark(DIAMOND, 'review:r95:J041:ahead').update(x=round(d['x'], 3), z=round(d['z'], 3), yaw=round(d['yaw'], 3))
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f['x'], f['z'], f.get('width')) for f in r['addFacilities']])
