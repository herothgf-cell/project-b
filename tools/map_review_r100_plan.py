"""J024 straight yellow centre line (map r99 -> r100, 2026-11-30). See tools/map_review_r59_plan.py.

J024-2: the yellow centre line north of reviewed:P22:56 (x 508, z 188.7..243.7) is drawn halfway between the
southbound lanes and the northbound lane. The southbound left pocket (reviewed:P22:56:south:left) leaves the
through lane at z 211 and reaches x 506.6 by z 195, so the line slides from x 507.8 to 509.5 over z 196..211 and
runs at a slant to the lanes. The aerial centre line runs straight at about x 508.2..508.6 down the whole stretch.
r59 skipped this arm (its straight chord between the two ends stayed within 0.4 m of the drawn line).
Two "검토 중앙선 직선" bands (ReviewedCentreLine) along bearing 0 at x 508.4 cover the whole stretch, so every
drawn piece moves onto that axis; the line ends at both junctions, so there is no step. The axis clears every lane
by at least CLEAR m (checked below; the closest is the left pocket's east edge at x 508.2).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r100_plan.py
Output: config/maps/review/r100-j024-centre.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r100-j024-centre.json'
SRC = 'review:r59:J002:centre:90:1'
AXIS_X, Z0, Z1, WIDTH, CLEAR = 508.4, 188.2, 244.2, 3.0, .15


def clearance():
    best, worst = 99.0, ''
    for lid, l in E.LANES.items():
        if l.get('disabled') or str(lid).startswith('join:'):
            continue
        w = l.get('width', 3.5) / 2
        for q in l['points']:
            if Z0 <= q['z'] <= Z1 and abs(q['x'] - AXIS_X) < 12:
                v = abs(q['x'] - AXIS_X) - w
                if v < best:
                    best, worst = v, lid
    return best, worst


def build():
    assert E.DOC['revision'] == 99, E.DOC['revision']
    c, worst = clearance()
    assert c >= CLEAR, (c, worst)
    P = E.LanePatch([], 99, 100)
    n = 2; piece = (Z1 - Z0) / n
    for k in range(n):
        P.copy_mark(SRC, f'review:r100:J024:centre:0:{k + 1}').update(
            x=AXIS_X, z=round(Z0 + piece * (k + .5), 3), yaw=0.0, width=WIDTH, length=round(piece + .02, 3))
    print('lane clearance', round(c, 2), worst)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, [(f['id'], f['x'], f['z'], f.get('length')) for f in r['addFacilities']])
