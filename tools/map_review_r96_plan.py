"""Remove the r95 J041 crosswalk (map r95 -> r96, 2026-11-28).

r95 added a yellow crosswalk for J041-2 at about (183.5, 1085.9), reading the aerial's yellow stripes at the
west end of the J2262 west road as a school crosswalk. The trial capture (and -mapAuditObjects) showed that
the skewed yellow/white stripes next to it are the game's speed bump korean:은행로149번길@191,1092: the aerial
stripes are that speed bump (the user's note "노란색은 과속방지턱" on the neighbouring items), so no crosswalk
belongs here. This removes the r95 crosswalk; the r95 crosswalk-ahead diamond stays (it matches the aerial
diamond at about (197, 1095)).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r96_plan.py
Output: config/maps/review/r96-j041-duplicate.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r96-j041-duplicate.json'


def build():
    assert E.DOC['revision'] == 95, E.DOC['revision']
    P = E.LanePatch([], 95, 96)
    P.remove_mark(['review:r95:J041:crosswalk'])
    return P


if __name__ == '__main__':
    print(build().write(OUT)['removeFacilities'])
