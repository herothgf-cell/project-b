"""은행로173번길 north-east arm of J1847: school-zone red paving and a crosswalk-ahead diamond (map r93 -> r94,
2026-11-28). See tools/map_review_marks.py (r56 helpers).

J034-2 (review, "2번 로드뷰로 검토"): Kakao roadview (2026-06, from about (195, 1315) looking north-east) shows the
road one lane each way under red school-zone paving with a crosswalk-ahead diamond in the north-east-bound
lane; the aerial shows the red paving up to the yellow school crosswalks of the next junction (about 45 m
out). The game had no marks there. Paving pieces cover both lanes 14-48 m out along the arm (bearing 39.8);
one diamond sits in the north-east-bound lane 24 m out.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r94_plan.py
Output: config/maps/review/r94-j1847-school-paving.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_review_marks as M  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r94-j1847-school-paving.json'
CENTRE, BEARING = (184.663, 1305.493), 39.8
PAVING, DIAMOND = 'review:r56:J018:line:039', 'review:r56:J055:line:332'


def build():
    assert E.DOC['revision'] == 93, E.DOC['revision']
    P = E.LanePatch([], 93, 94)
    for k, g in enumerate(M.paving_arm(CENTRE, BEARING, 14, 48, None)):
        P.copy_mark(PAVING, f'review:r94:J034:paving:{k:02d}').update(
            x=round(g['x'], 3), z=round(g['z'], 3), yaw=round(g['yaw'], 3), width=round(g['width'], 3), length=round(g['length'], 3))
    for k, g in enumerate(M.lane_points_on_arm(CENTRE, BEARING, 24, False)):
        P.copy_mark(DIAMOND, f'review:r94:J034:ahead:{k}').update(x=round(g['x'], 3), z=round(g['z'], 3), yaw=round(g['yaw'], 3))
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, len(r['addFacilities']), [(f['id'][-12:], f['x'], f['z']) for f in r['addFacilities']][:4])
