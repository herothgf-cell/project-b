"""J076 arterial crosswalk onto the game lanes (map r103 -> r104, 2026-11-30). See tools/map_review_r103_plan.py.

r103 placed the long oblique crossing where the aerial shows it. In the game the arterial's lanes here run a few metres
east of the aerial ones, so the band crossed the game's yellow centre line and ended in the middle of the
south-east-bound lanes. The aerial crossing spans the east (north-west-bound) carriageway from the centre line to the
traffic island; in the game that carriageway lies at t -0.9 .. -8.2 m (t across the arterial at (1040.5, 172.0),
+ = west-south-west; lanes A2218G611102 / 507 / 508). The band keeps its oblique direction and moves onto it:
centre t -4.5, 13 m long (its t extent is 0.64 of its length).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r104_plan.py
Output: config/maps/review/r104-j076-crosswalk.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r104-j076-crosswalk.json'
CID = 'review:r103:J076:crosswalk:arterial'
P0, D, R = (1040.5, 172.0), (0.447214, -0.894427), (-0.894427, -0.447214)
ALONG, ACROSS, LENGTH = 0.67, -4.5, 13.0


def build():
    assert E.DOC['revision'] == 103, E.DOC['revision']
    P = E.LanePatch([], 103, 104)
    c = next(f for f in E.DOC['facilities'] if f['id'] == CID)
    x = P0[0] + D[0] * ALONG + R[0] * ACROSS; z = P0[1] + D[1] * ALONG + R[1] * ACROSS
    P.facilities[CID] = dict(id=CID, text=c['text'], x=round(x, 3), z=round(z, 3), yaw=c['yaw'], width=LENGTH, length=c['length'])
    return P


if __name__ == '__main__':
    P = build()
    print(P.write(OUT)['facilities'])
