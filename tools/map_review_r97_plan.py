"""J4572 junction surface (map r96 -> r97, 2026-11-28).

J052-1: the J4572_8649 junction surface is drawn by two 20 m junction pieces (road:...:1659, :681) on the
south-west / east road; they bulge about 4-5 m past the arms (8.8 m south-west, 13.8 m east) into the plaza
south of the junction, while the aerial shows a compact crossing about 15 m across. The pieces narrow to
12.5 m and 14 m; the turning paths keep their dark lane strips.
J052-4 (north-west arm "bends west"): the aerial shows the road leaving the junction to the north-west as the
game does; no change.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r97_plan.py
Output: config/maps/review/r97-j4572-junction.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r97-j4572-junction.json'
WIDTHS = {'road:37612023:A0020000:1659:0': 12.5, 'road:37612023:A0020000:681:0': 14.0}


def build():
    assert E.DOC['revision'] == 96, E.DOC['revision']
    P = E.LanePatch([], 96, 97)
    for oid, w in WIDTHS.items():
        o = next(o for o in E.DOC['scene']['objects'] if o['id'] == oid)
        P.objects[oid] = dict(id=oid, width=w, points=o['points'])
    return P


if __name__ == '__main__':
    print(build().write(OUT)['objects'])
