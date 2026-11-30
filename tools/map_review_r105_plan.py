"""J074 (임시 HD 교차로 89) crosswalks (map r104 -> r105, 2026-11-30). See tools/map_review_r103_plan.py.

J074-2: the aerial shows three white crosswalks the game lacks; each lands on the game road in the r104 view:
- across the curved connector near its top (stripes about (1072.9, 83.9)): map_review_marks.crossing, 6 m wide;
- the wide oblique crossing over the arterial's north entry, read off the aerial as a band from (1070.4, 110.3) to
  (1080.6, 131.3) (23 m, 5 m deep), from the island tip to the east kerb;
- across the two ramp lanes beside the island tip (A2218G611729 / 611760, t -0.7 / +2.9 at (1062.3, 113.6),
  heading 20.3 deg): 8 m centred on the pair.
Paint only (no junction), as r90 / r103. J074-3 (bent yellow pieces on the ramp) is a code change: the NGII source
lines B2218G610451 / B2218G610454 join ReviewedMarkSuppression.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r105_plan.py
Output: config/maps/review/r105-j074-crosswalks.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_review_marks as M  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r105-j074-crosswalks.json'
CROSSWALK = 'review:r56:J055:crosswalk:020'
A, B = (1070.4, 110.3), (1080.6, 131.3)
RAMP, RAMP_YAW, RAMP_T = (1062.3, 113.6), 20.34, 1.1


def build():
    assert E.DOC['revision'] == 104, E.DOC['revision']
    P = E.LanePatch([], 104, 105)
    g = M.crossing((1072.9, 83.9))
    P.copy_mark(CROSSWALK, 'review:r105:J074:crosswalk:connector').update(
        x=round(g['x'], 3), z=round(g['z'], 3), yaw=round(g['yaw'], 3), width=6.0, length=4.0)
    L = math.dist(A, B); u = ((B[0] - A[0]) / L, (B[1] - A[1]) / L); f = (u[1], -u[0])
    P.copy_mark(CROSSWALK, 'review:r105:J074:crosswalk:arterial').update(
        x=round((A[0] + B[0]) / 2, 3), z=round((A[1] + B[1]) / 2, 3), yaw=round(math.degrees(math.atan2(f[0], f[1])) % 360, 3),
        width=round(L, 3), length=5.0)
    y = math.radians(RAMP_YAW); r = (math.cos(y), -math.sin(y))
    P.copy_mark(CROSSWALK, 'review:r105:J074:crosswalk:ramp').update(
        x=round(RAMP[0] + r[0] * RAMP_T, 3), z=round(RAMP[1] + r[1] * RAMP_T, 3), yaw=RAMP_YAW, width=8.0, length=4.0)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f['x'], f['z'], f['yaw'], f['width']) for f in r['addFacilities']])
