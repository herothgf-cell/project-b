"""J002 (J1919_877) east arm school-zone road text (map r107 -> r108, 2026-11-30).

J002-3: behind the east arm's stop line the aerial shows a group of white road text, one block per lane: the
"어린이 보호구역" text the game already paints at other school zones (type 노면 글자). This arm is a school zone in the
game (yellow crossings, red paving). Read off the aerial (view centred on (192, 88), 0.0962 m/px): the westbound
blocks lie at x about 215.6..221.3, the eastbound one at x about 219.5..225.4. One text per lane, on the lane centre
(westbound reviewed:P03:38:left z 89.7 and p03-through-right z 92.85, eastbound local:2050:827:4943:827 z 82.8),
facing the lane's travel direction like the existing texts (yaw = lane heading).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r108_plan.py
Output: config/maps/review/r108-j002-school-text.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r108-j002-school-text.json'
TEXT = 'review:r56:J021:line:299'
MARKS = [('west-left', 218.5, 89.7, 270.0), ('west-right', 218.5, 92.85, 270.0), ('east', 222.5, 82.8, 90.0)]


def build():
    assert E.DOC['revision'] == 107, E.DOC['revision']
    P = E.LanePatch([], 107, 108)
    for name, x, z, yaw in MARKS:
        P.copy_mark(TEXT, f'review:r108:J002:schoolText:{name}').update(x=x, z=z, yaw=yaw, width=2.6, length=4.2)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f['x'], f['z'], f['yaw'], f.get('text')) for f in r['addFacilities']])
