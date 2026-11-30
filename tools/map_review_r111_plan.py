"""J058 second crosswalk-ahead diamond (map r110 -> r111, 2026-11-30). See tools/map_review_r90_plan.py.

J058-2: the aerial shows two white diamonds in the south-east-bound lane of the north-west branch before the junction
crosswalk, about 6.5 m apart; the game has one (review:r90:J058:ahead:0, lane local:5802:14035:6279:13464). A second
one goes 6.5 m upstream on the same lane. The 3 m yellow hatched zone of the card (C1) comes with the real left-turn
pocket, where the centre line opens; the game branch is one lane each way with a single centre line, so the hatch
waits for a lane relayout (checklist).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r111_plan.py
Output: config/maps/review/r111-j058-diamond.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r111-j058-diamond.json'
SRC = 'review:r90:J058:ahead:0'


def build():
    assert E.DOC['revision'] == 110, E.DOC['revision']
    P = E.LanePatch([], 110, 111)
    P.copy_mark(SRC, 'review:r111:J058:ahead:1', along=-6.5)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f['x'], f['z'], f['yaw']) for f in r['addFacilities']])
