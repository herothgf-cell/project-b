"""J5852 junction surface: the south bulge straightened (map r100 -> r101, 2026-11-30).

J056-3: the J5852_16963 junction surface bulges about 12-15 m south of the arterial's south kerb (D4~E4 on the
card) and about 7 m past its north kerb. The surface is the hull of the road ends at the junction; r87 brought the
west arm strip to the aerial kerbs (about 19-21 m) through five tapering pieces but left the junction piece
road:...:2226:0 at 35.5 m and the first three taper pieces at 33.9 / 29.1 / 23.0 m. Along the arterial axis
(heading WNW, n = x*0.447 + z*0.894) the aerial kerbs run at n about 1766.5 (south) and 1785-1788 (north); the
south-east arm (2228, 21.9 m) and the junction pieces 2235 / 2236 already end at 1766-1767.
- 2226:0 narrows to 21 m and the taper pieces geo1-geo3 to 20.6 / 20.2 / 19.9 m (centres unchanged), so both
  edges run straight from the south-east arm into the west arm (south about 1767.4-1769.3);
- the south sidewalk tiles that followed the old bulge (10524-10527, 10210-10220) become rectangles over the
  same stretch with their kerb edge on the new road edge, as deep as the untouched tiles next to them;
- the north side stays open: the left turn from the north-east connector into the west arm
  (join:local:10539:16004:5952:17147:1) sweeps out to n 1789-1797 there, and the north sidewalk tiles keep
  clear of it. Three fill strips (road:review:r101:J056-north:0-2) cover the band between the narrowed pieces
  and those tiles (s 237-257), so the turn stays on asphalt. No lane changes.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r101_plan.py
Output: config/maps/review/r101-j5852-junction.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r101-j5852-junction.json'
_K = (0.894 ** 2 + 0.447 ** 2) ** .5
D, N = (-0.894 / _K, 0.447 / _K), (0.447 / _K, 0.894 / _K)   # along the arterial (WNW) / across (+ = NNE)
BASE = 'road:37612023:A0020000:2226:0'
WIDTHS = {BASE: 21.0, BASE + ':geo1': 20.6, BASE + ':geo2': 20.2, BASE + ':geo3': 19.9}
SOUTH = ['sidewalk:generated:%d' % i for i in (10524, 10525, 10527, 10210, 10212, 10214, 10216, 10218, 10220)]
# north fill strips: (s, n) centre line on the unit axis, width
FILL = [([(237.0, 1793.0), (247.0, 1793.0)], 7.0), ([(247.0, 1793.0), (252.0, 1791.6)], 5.0), ([(252.0, 1791.4), (257.0, 1790.4)], 2.6)]
OBJ = {o['id']: o for o in E.DOC['scene']['objects']}


def sn(p):
    return p[0] * D[0] + p[1] * D[1], p[0] * N[0] + p[1] * N[1]


def xz(s, n):
    return s * D[0] + n * N[0], s * D[1] + n * N[1]


def interp(table, s):
    if s <= table[0][0]:
        return table[0][1]
    for (a, u), (b, v) in zip(table, table[1:]):
        if s <= b:
            return u + (v - u) * (s - a) / (b - a) if b > a else v
    return table[-1][1]


def edges():
    """(s, n) of the south and north road edges along the stretch: the new piece edges (centre n 1778-1779.7
    plus / minus half the width), smoothed over the junction pieces 2235 (19 m) / 2236 (24 m) where the hull
    joins them"""
    south = [(225.0, 1766.0), (236.0, 1766.6), (245.0, 1767.4), (250.0, 1767.8), (255.0, 1768.5), (258.0, 1769.3), (262.0, 1769.9)]
    north = [(236.0, 1787.8), (245.0, 1788.4), (252.0, 1788.5), (256.0, 1789.2), (259.0, 1789.6), (262.0, 1789.6)]
    # (read with the unnormalised axis 0.894 / 0.447: scale to the unit axis)
    return [(s / _K, n / _K) for s, n in south], [(s / _K, n / _K) for s, n in north]


def build():
    assert E.DOC['revision'] == 100, E.DOC['revision']
    P = E.LanePatch([], 100, 101)
    for oid, w in WIDTHS.items():
        P.objects[oid] = dict(id=oid, width=w, points=OBJ[oid]['points'])
    south, north = edges()
    for ids, table, lo, hi in ((SOUTH, south, -3.0, .3),):
        for oid in ids:
            o = OBJ[oid]; ss = [sn((q['x'], q['z']))[0] for q in o['points']]
            s0, s1 = min(ss), max(ss)
            k0, k1 = interp(table, s0), interp(table, s1)
            poly = [xz(s0, k0 + lo), xz(s1, k1 + lo), xz(s1, k1 + hi), xz(s0, k0 + hi)]
            P.objects[oid] = dict(id=oid, width=o.get('width', 4), points=G._mp(poly))
    for k, (line, w) in enumerate(FILL):
        P.addObjects.append(dict(id=f'road:review:r101:J056-north:{k}', copyOf=BASE, width=w, points=G._mp([xz(s, n) for s, n in line])))
    # every lane edge stays north of the new south edge (the north side opens into the north-east connector)
    for lid, l in E.LANES.items():
        if l.get('disabled'):
            continue
        w = l.get('width', 3.5) / 2
        for q in l['points']:
            s, n = sn((q['x'], q['z']))
            if south[0][0] <= s <= south[-1][0] and 1750 < n < 1810:
                assert n - w >= interp(south, s) - .3, (lid, s, n)
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list) and v})
    s, n = edges()
    print('south', [(round(a, 1), round(b, 1)) for a, b in s])
    print('north', [(round(a, 1), round(b, 1)) for a, b in n])
