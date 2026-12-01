"""J074-1: the curved connector at 임시 HD 교차로 89 joined to the ground road beside the Mayu-ro deck
(map r123 -> r124, 2026-12-02). See tools/map_road_add.py.

The curved connector (A2218G611526:0) runs from (1061.6, 78.7) east-south-east to the arterial's south-east exit at
(1096.3, 69.2), but no lane leads into it: its west end stops rounded beside the NNE road. The aerial shows the connector
leaving that road's east (ground) carriageway, with yellow hatching in the gore. In the game the NNE lanes
(local:10300 / local:10347) are the Mayu-ro deck (MayuOverpass raises them from z 8 to 6.2 m by z 105); the ground
carriageway beside it (mayu:frontage:1, drawn surface only) has no lanes south of the two NGII stubs that start at
z about 101 with no entry (A2218G611511 / A2218G611759).
- one ground lane leaves the end of deck lane 2 at z 12 (where the deck is still at ground level), moves out beside the
  deck edge (11.6 m right of the deck centreline) and from z about 70 follows the frontage centreline (the game's own
  MayuOverpass.Frontage offsets) to the stub A2218G611511 at (1060.6, 100.7), which it now feeds;
- the J074 ramp leaves the ground lane and curves (cubic) into the connector's west end;
- road surface along both (copy of the connector's road strip); sidewalk pieces they cross are cut, those left inside
  the gore are switched off; yellow hatch strokes across the gore (copy of the r49 J6478 median hatch stroke).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r124_plan.py [--check <dir>]
Output: config/maps/review/r124-j074-ramp.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r124-j074-ramp.json'
DECK_ROAD = 'road:37612023:A0020000:232:0'
DECK2_SOUTH = 'local:10347:20:10603:1275'          # deck lane 2, z 2 -> 12 (ground level)
STUB = 'A2218G611511:0'
CURVE = 'A2218G611526:0'
GROUND, RAMP = 'review:r124:mayu:ground-east', 'review:r124:J074:ramp'
STYLE_ROAD = 'road:A2218G611526'
HATCH = 'r49:suinro:J6478:median:hatch:0'
LANE_W = 3.5
EDGE_OFF = 11.6                                     # deck half width 9.35 + half lane + 0.5 m
RAMP_FROM_Z = 60.0


def pts(i):
    return [(q['x'], q['z']) for q in E.LANES[i]['points']]


def height(z):
    il = lambda a, b, v: max(0.0, min(1.0, (v - a) / (b - a)))
    t = min(il(8, 105, z), il(290, 190, z))
    return 6.2 * t * t * (3 - 2 * t)


def ground_line():
    """right of the deck centreline (MayuOverpass.Frontage, side +1), kept clear of the deck edge"""
    p = [(q['x'], q['z']) for q in E.OBJECTS[DECK_ROAD]['points']]
    out = []
    for i, q in enumerate(p):
        if not 25 <= q[1] <= 101:
            continue
        a, b = p[max(0, i - 1)], p[min(i + 1, len(p) - 1)]
        n = R.unit(b, a); r = (n[1], -n[0])
        off = max(EDGE_OFF, 3 + 12.6 * height(q[1]) / 6.2)
        out.append((q[0] + r[0] * off, q[1] + r[1] * off))
    return sorted(out, key=lambda c: c[1])


def build():
    assert E.DOC['revision'] == 123, E.DOC['revision']
    P = R.JunctionPatch([], 123, 124)
    d2 = pts(DECK2_SOUTH); a, fa = d2[-1], R.unit(d2[-2], d2[-1])
    s = pts(STUB); b, fb = s[0], R.unit(s[0], s[1])
    mid = [c for c in ground_line() if 40 <= c[1] <= 95]
    lead = R.curve(a, fa, mid[0], R.unit(mid[0], mid[1]), steps=14)
    tail = R.curve(mid[-1], R.unit(mid[-2], mid[-1]), b, fb, steps=6)
    ground = E.resample(lead + mid[1:-1] + tail, 1.0)
    # smooth the joins (a light moving average keeps both ends fixed)
    sm = [ground[0]] + [tuple(sum(ground[j][k] for j in range(i - 2, i + 3)) / 5 for k in (0, 1)) for i in range(2, len(ground) - 2)] + [ground[-1]]
    ground = [ground[0]] + sm[1:-1] + [ground[-1]] if len(sm) > 4 else ground
    P.lane(GROUND, ground, CURVE, 'mayu:frontage:1', width=LANE_W, number=1, prev=[DECK2_SOUTH], next=[STUB], road_name='마유로')
    # ramp off the ground lane into the connector
    gs = min(range(len(ground)), key=lambda i: abs(ground[i][1] - RAMP_FROM_Z))
    head, rest = ground[:gs + 1], ground[gs:]
    split_at = E.length(head)
    gtail = P.split(GROUND, split_at, 'r124-ramp') if False else None   # new lanes cannot be split in the same patch
    c = pts(CURVE)
    ramp = R.curve(ground[gs], R.unit(ground[gs - 1], ground[gs]), c[0], R.unit(c[0], c[1]), steps=24)
    # the ramp leaves the ground lane's end: the ground lane ends at the fork, its continuation is a second lane
    P.new[GROUND]['points'] = G._mp(head); P.new[GROUND]['next'] = []
    cont = GROUND + ':north'
    P.lane(cont, rest, CURVE, 'mayu:frontage:1', width=LANE_W, number=1, prev=[GROUND], next=[STUB], road_name='마유로')
    P.lane(RAMP, ramp, CURVE, 'A2218G611526', width=LANE_W, number=1, prev=[GROUND], next=[CURVE])
    P.strip('road:' + GROUND, ground[::2] + [ground[-1]], 3.8, STYLE_ROAD)
    P.strip('road:' + RAMP, ramp, 3.8, STYLE_ROAD)
    cut = []
    for tag, path in (('g', ground), ('r', ramp)):
        for k, (p, q) in enumerate(zip(path[::2], path[2::2])):
            cut += P.clip_sidewalks(p, q, LANE_W / 2 + .2, f'r124{tag}-{k}')
    # gore hatch: strokes from the ramp's left edge to the ground lane's right edge while the gap is open
    L = E.length(ramp); u = 3.0; k = 0; left, right = [], []
    while u < L - 2:
        p, f = E.at(ramp, u); r = E.right(f); e1 = (p[0] - r[0] * LANE_W / 2, p[1] - r[1] * LANE_W / 2)
        st = R.station(rest, e1); q, h = E.at(rest, st); rr = E.right(h); e2 = (q[0] + rr[0] * LANE_W / 2, q[1] + rr[1] * LANE_W / 2)
        gap = math.dist(e1, e2)
        if gap > 8:
            break
        left.append(e2); right.append(e1)
        if gap > .8:
            m = ((e1[0] + e2[0]) / 2, (e1[1] + e2[1]) / 2); dv = (e2[0] - e1[0], e2[1] - e1[1])
            P.addFacilities.append(dict(id=f'review:r124:J074:gore:{k}', copyOf=HATCH, x=round(m[0], 3), z=round(m[1], 3),
                                        yaw=round(math.degrees(math.atan2(dv[0], dv[1])) % 360, 3), width=.22, length=round(gap, 3)))
            k += 1
        u += 2.0
    import map_island as I
    gore = right + left[::-1]
    for o in E.DOC['scene']['objects']:
        if o['kind'] != 'sidewalk' or not o.get('enabled', True) or o['id'] in P.disableObjects:
            continue
        poly = [(q['x'], q['z']) for q in (P.objects.get(o['id']) or o)['points']]
        cx, cz = sum(x for x, _ in poly) / len(poly), sum(z for _, z in poly) / len(poly)
        if len(gore) >= 3 and I.inside((cx, cz), gore):
            P.disableObjects.append(o['id']); P.objects.pop(o['id'], None); cut.append(o['id'])
    P.cut = cut
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'cut', len(P.cut))
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r124.jpg', (1045, 60), 90, 'r124 J074-1')
