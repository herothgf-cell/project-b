"""J030-1~4: J14455 grade separation, 건지물길 under the Mayu-ro bridge (map r124 -> r125, 2026-12-02).
See tools/map_road_add.py; the bridge itself is game code (MayuOverpass.ApplyNorth / NorthDeckId).

Kakao roadview (2026-06) from 건지물길: the main line crosses on a bridge (4.5 m clearance sign) and the east-west road
runs under it and on west-south-west to a Y junction of farm roads at about (1364, 1314). The game has an at-grade T:
the main line's straight lanes plus turns into / out of the east road (road 1072).
- the four turning connectors between the main line and the east road are retired;
- the main line's straight connectors and approaches, and the east road's west-bound approach, leave junction rule
  J14455_13437 (ruleId cleared): nothing crosses at grade any more (MayuOverpass raises the main line over 건지물길);
- J030-1: a 7 m two-way road (2 x 3.5 m) continues the east road west under the bridge along the aerial
  (centreline read off the 2026 skyview), ending at the farm-road Y (no lanes beyond in the game); its west-bound lane
  follows the east road's west-bound approach, its east-bound lane feeds the east road's east-bound lane;
- road surface strip (copy of the east road's), sidewalk pieces crossed are cut;
- J030-4: a crosswalk across the new road at the bridge's west side (unbound white crosswalk, as r115).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r125_plan.py [--check <dir>]
Output: config/maps/review/r125-j030-underpass.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
import map_island as I  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r125-j030-underpass.json'
RULE = 'J14455_13437'
TURNS = ['join:local:10688:1507:14469:13299:1', 'join:local:15340:13471:14576:13452:-1',
         'join:local:15340:13471:14576:13452:1', 'join:local:13874:17470:14472:13559:-1']
EAST_WB, EAST_EB = 'local:15340:13471:14576:13452', 'local:14575:13417:15336:13436'
EAST_ROAD = 'road:37612023:A0020000:1072:0'
STRIP = 'road:review:r125:geonjimul-gil'
SOURCE = STRIP[len('road:'):]
NAME = '건지물길'
# centreline, east -> west (2026 skyview, 10 px/m crop at (1360, 1320) and (1420, 1348))
CENTRE = [(1447.0, 1343.6), (1436.0, 1342.6), (1425.0, 1341.6), (1413.0, 1340.3), (1402.0, 1338.9),
          (1390.0, 1336.6), (1379.5, 1331.6), (1371.0, 1324.4), (1365.0, 1317.0)]   # x 1375-1405 kept 1.2 m north-west of the warehouse
HALF = 1.75
CROSSWALK_SRC = 'review:r64:J046:crosswalk:005'
CROSS_AT = (1428.0, 1341.8)


def pts(i):
    return [(q['x'], q['z']) for q in E.LANES[i]['points']]


def build():
    assert E.DOC['revision'] == 124, E.DOC['revision']
    P = R.JunctionPatch([], 124, 125)
    P.disable(TURNS, closure=False)
    for l in E.DOC['lanes']:
        if not l.get('disabled') and l.get('ruleId') == RULE and l['id'] not in TURNS:
            P.attr(l['id'], rule_id='')
    wb_end, eb_start = pts(EAST_WB)[-1], pts(EAST_EB)[0]
    mid = ((wb_end[0] + eb_start[0]) / 2, (wb_end[1] + eb_start[1]) / 2)
    centre = E.resample([mid] + CENTRE, 1.0)
    wb = R.offset_line(centre, HALF)       # travelling west, right of the east -> west centreline is north
    eb = R.offset_line(centre, -HALF)[::-1]
    # weld the ends onto the east road's lanes (the offset lands within a few cm; snap exactly)
    wb[0] = wb_end; eb[-1] = eb_start
    wb = E.resample(wb, 1.0); eb = E.resample(eb, 1.0)
    P.lane('review:r125:geonjimul-gil:wb', wb, EAST_WB, SOURCE, width=3.5, number=1, prev=[EAST_WB], road_name=NAME)['ruleId'] = ''
    P.lane('review:r125:geonjimul-gil:eb', eb, EAST_EB, SOURCE, width=3.5, number=1, next=[EAST_EB], road_name=NAME)['ruleId'] = ''
    P.strip(STRIP, centre[::3] + [centre[-1]], 7.0, EAST_ROAD)
    cut = []
    for k, (a, b) in enumerate(zip(centre[::2], centre[2::2])):
        cut += P.clip_sidewalks(a, b, 3.7, f'r125-{k}')
    # J030-4: crosswalk across the new road west of the bridge
    s = R.station(centre, CROSS_AT); c, f = E.at(centre, s)
    P.addFacilities.append(dict(id='review:r125:J030:crosswalk:west', copyOf=CROSSWALK_SRC, x=round(c[0], 3), z=round(c[1], 3),
                                yaw=round(math.degrees(math.atan2(f[0], f[1])) % 360, 3), width=8.0, length=4.0))
    # clearance to buildings (the validator rejects a lane over a building)
    near = []
    for o in E.DOC['scene']['objects']:
        if o['kind'] != 'building' or not o.get('enabled', True):
            continue
        poly = [(q['x'], q['z']) for q in o['points']]
        for path in (wb, eb):
            for q in path:
                if I.inside(q, poly) or min(math.dist(q, v) for v in poly) < HALF + .3:
                    near.append(o['id']); break
    P.cut, P.near = cut, sorted(set(near))
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'cut', len(P.cut), 'buildings near', P.near)
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r125.jpg', (1410, 1335), 100, 'r125 J030')
