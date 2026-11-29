"""J048 north-west to south-east road re-centred on the aerial (map r97 -> r98, 2026-11-29).
See tools/map_geometry_edit.py (Edit).

J048-4: the review card has the road about 4 m east of the aerial at E4~F5. Against the aerial (grid drawn
along the road, t + = north-east) the real carriageway runs between kerbs at about t -4.3 and +4.5 with the
yellow centre line at t 0; the game strip (9.3 m) is centred at t +0.9..+1.5, the north-west-bound lane at
t +3.2..+4.2 (its outer half over the north-east kerb) and the south-east-bound lane at t -1.3..-2.2.
One Edit along the road (s 18..50 full, tapering in over 10 m from the north and out over 4 m into the
J3516 junction) maps the cross-section onto the aerial: strip centre +1.0 -> 0, lanes -1.6 -> -2.1 and
+3.8 -> +2.1, kerbs -3.5 -> -4.3 and +5.5 -> +4.5, sidewalks with them; buildings stay.
J047-4 is closed without change (the current lanes lie within 1.5 m of the aerial centre line east of r80).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r98_plan.py [--check <dir>]
Output: config/maps/review/r98-j048-road.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r98-j048-road.json'
REF = [(309.8, 1340.6), (344.5, 1297.5)]   # south-eastward: + = north-east
CTRL = [(-9.0, -9.0), (-6.5, -7.0), (-3.5, -4.3), (-1.6, -2.1), (1.0, 0.0), (3.8, 2.1), (5.5, 4.5), (8.0, 7.0), (10.0, 10.0)]
EDIT = G.Edit(REF, s0=18.0, s1=50.0, controls=CTRL, taper=(10, 4), fade=1.0, min_lane=3.0)


def build():
    assert E.DOC['revision'] == 97, E.DOC['revision']
    return R.RoadPatch([EDIT], 97, 98)


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list) and v})
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'j048.jpg', (328, 1318), 55, 'r98 J048 NW-SE road')
