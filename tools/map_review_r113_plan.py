"""J4396 lanes on the real lane centres, corner traffic islands (map r112 -> r113, 2026-11-30).

J007-5 (user choice "J4396 차로 옮기기"): the aerial shows a paved island at the north, west and south corners of
J4396_13458, between the separated right turn (reviewed:T1-NE/NW/SW-right) and the junction, with a small
crossing on each slip. The game carries Eungye-ro / Gyesu-ro / Daeeun-ro with three source lanes a direction spread
over the whole NGII road width (about 6.2 m apart), so the outer through lanes and their connectors run where the
islands (and, upstream, the sidewalks) are. The card note asks to check the lane widths for the same reason.

What this patch does, only around J4396:
- Lane centres: on each arm the lanes (and their lane changes) move sideways to the real lane centres read off the
  aerial lane lines (3.1-3.4 m spacing, ARMS below) and get 3.2 m wide (the 3.05 m Daeeun-ro approach keeps its
  width). The full move holds up to 24 m from the junction centre (stop lines are at 22-23 m) and fades out
  (smoothstep) by 56 m on approaches, before the slip forks at 57-59 m, and by 63 m on exits, before their source pieces end. Further out nothing moves.
- Connectors: every junction connector of J4396 is redrawn between the moved lane ends (cubic, as the editor's Connect
  draws them; U-turns keep their shape and take the end moves linearly).
- Paint attached to lanes moves with them: the r58 left-turn guide dashes, the zigzag lines and red paving of the
  north-west approach are redrawn from the moved lanes with the r58 rules; the U-turn condition signs follow their lane.
- Islands: the north, west and south islands traced from the aerial become paved islands (sidewalk polygons, copied
  from sidewalk:generated:3639), each cut back to stay 0.4 m from every lane edge (map_island grid). The east corner has
  no separated right turn in the game, so its island stays out (the right turn passes there).
- Crossings: the four J4396 crosswalks are trimmed to end 0.2 m off the islands; the west slip gets the small crossing
  the north and south slips already have (copy of reviewed:Y05:west-island:crosswalk, on the slip connector).
Stop lines are generated from the lane ends and move with them. Signals and lane ids are unchanged.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r113_plan.py [check.jpg]
Output: config/maps/review/r113-j4396-lanes.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import copy
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_island as I  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as RA  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r113-j4396-lanes.json'
JID = 'J4396_13458'
C = (440.5, 1346.5)
FULL, END_IN, END_OUT = 24.0, 56.0, 63.0
WIDTH = 3.2
SLIP = ('reviewed:T1-NE-right:', 'reviewed:T1-NW-right:', 'reviewed:T1-SW-right:')  # the slip lanes themselves (prefixes)
ISLAND_SRC = 'sidewalk:generated:3639'
SLIP_CROSSWALK = 'reviewed:Y05:west-island:crosswalk'
CLEAR = 0.4

# outward unit heading of each arm (from its long exit lane) and lane slots: old lateral offset -> real lane centre
# (lateral = right of the outward heading, measured from C; real centres from the aerial lane lines 28-52 m out)
ARM_REF = {'NE': 'local:4608:13553:5519:14095:part:1', 'NW': 'local:4258:13644:2301:15817:part:1',
           'SW': 'local:4187:13357:3637:12998', 'SE': 'local:4546:13281:5996:12100:part:1'}
SLOTS = {
    ('NE', 'in'): [(-15.26, -8.75), (-9.08, -5.45), (-2.99, -2.05)],
    ('NE', 'out'): [(3.07, 1.35), (9.15, 4.6), (15.23, 8.15)],
    ('NW', 'in'): [(-16.75, -12.6), (-10.5, -10.1), (-4.25, -6.9), (-1.25, -3.55)],
    ('NW', 'out'): [(2.0, -0.25), (8.25, 2.95), (14.5, 6.65)],
    ('SE', 'in'): [(-15.6, -7.7), (-8.9, -4.55), (-2.3, -1.3), (0.78, 2.05)],
    ('SE', 'out'): [(4.45, 5.45), (11.12, 8.65), (17.78, 12.15)],
    ('SW', 'in'): [(-9.08, -6.2), (-6.13, -2.8), (-3.08, 0.6)],
    ('SW', 'out'): [(2.92, 4.05), (8.92, 7.4)],
}
# islands traced on the aerial (world x, z); cut back to the lane clearance below
ISLANDS = {
    'north': [(434.3, 1365.6), (450.0, 1365.3), (443.1, 1360.0)],
    'west': [(411.4, 1354.4), (413.5, 1354.0), (421.6, 1346.0), (414.5, 1340.0), (412.5, 1340.5)],
    'south': [(428.8, 1328.3), (435.0, 1332.5), (441.8, 1327.3), (429.5, 1327.4)],
}
WEST_SLIP_CROSSING = (410.2, 1348.3)  # zebra on the west slip, aerial
# separated right turns merge past the island: into the exit lane's next piece (north, south) or into the tail of
# the 23 m west exit lane, split 8 m from its start (west)
SLIP_VIA = {'join:reviewed:T1-NW-right:right': ((409.9, 1347.8), (0.1, -1.0))}  # real slip centre at its zebra, heading
SLIP_MERGE = {'join:reviewed:T1-NE-right:right': ('local:4347:13732:2398:15897:part:1', None),
              'join:reviewed:T1-SW-right:right': ('local:4457:13181:5915:11994:part:1', None),
              'join:reviewed:T1-NW-right:right': ('local:4154:13408:3604:13048', 8.0)}
# crosswalk centres moved toward the junction onto the aerial zebra stripes (stripe band centre 15.0 / 13.0 / 17.7 m
# from C on NE / SE / SW; the north-west one was moved in r73)
CROSSWALK_IN = {'review:r55:J4396_13458:a1:s1:crosswalk': ('NE', 3.4), 'review:r55:J4396_13458:a0:s-1:crosswalk': ('SE', 4.4),
                'review:r55:J4396_13458:a1:s-1:crosswalk': ('SW', 2.9)}
# U-turns end on the outer exit lane: with real lane widths only that one is the 9.9 m UturnMovement needs from the
# pocket (the outer exit centres sit 0.35 m out from the aerial lane centre for that)
UTURN = {'join:reviewed:T1-NE:uturn': 'local:4672:13449:5581:13990', 'join:reviewed:T1-NW:uturn': 'local:4347:13732:2398:15897',
         'join:reviewed:T1-SE:uturn': 'local:4457:13181:5915:11994'}
CROSSWALKS = ['review:r55:J4396_13458:a0:s-1:crosswalk', 'review:r55:J4396_13458:a0:s1:crosswalk',
              'review:r55:J4396_13458:a1:s-1:crosswalk', 'review:r55:J4396_13458:a1:s1:crosswalk']


def unit(a, b):
    d = (b[0] - a[0], b[1] - a[1]); L = math.hypot(*d); return (d[0] / L, d[1] / L)


def pts_of(l):
    return [(q['x'], q['z']) for q in l['points']]


ARMS = {k: unit(pts_of(E.LANES[v])[0], pts_of(E.LANES[v])[-1]) for k, v in ARM_REF.items()}


def uv(arm, p):
    d = ARMS[arm]; r = (p[0] - C[0], p[1] - C[1])
    return r[0] * d[0] + r[1] * d[1], r[0] * d[1] - r[1] * d[0]


def shift(arm, way, p):
    """displacement of a lane point of this arm / direction"""
    u, v = uv(arm, p)
    end = END_IN if way == 'in' else END_OUT
    g = 1.0 if u <= FULL else 1 - G.smooth((u - FULL) / (end - FULL))
    if g <= 0:
        return (0.0, 0.0)
    s = sorted(SLOTS[(arm, way)])
    if v <= s[0][0]:
        dv = s[0][1] - s[0][0]
    elif v >= s[-1][0]:
        dv = s[-1][1] - s[-1][0]
    else:
        for (a, na), (b, nb) in zip(s, s[1:]):
            if a <= v <= b:
                dv = na + (v - a) * (nb - na) / (b - a) - v
                break
    d = ARMS[arm]; r = (d[1], -d[0])
    return (r[0] * dv * g, r[1] * dv * g)


def arm_lanes():
    """lanes (not connectors, not slips) along one of the four arms: id -> (arm, way)"""
    out = {}
    for l in E.DOC['lanes']:
        if l.get('disabled') or l['id'].startswith('join:') or l['id'].startswith(SLIP):
            continue
        pts = pts_of(l)
        if len(pts) < 2 or math.dist(pts[0], pts[-1]) < 1:
            continue
        for arm, d in ARMS.items():
            a, b = pts[0], pts[-1]; L = math.dist(a, b)
            cos = ((b[0] - a[0]) * d[0] + (b[1] - a[1]) * d[1]) / L
            if abs(cos) < .95:
                continue
            UV = [uv(arm, p) for p in pts]
            if not all(abs(v) <= 18 for _, v in UV) or max(u for u, _ in UV) < 8 or min(u for u, _ in UV) > 130:
                continue
            if min(u for u, _ in UV) > END_OUT:
                continue
            out[l['id']] = (arm, 'out' if cos > 0 else 'in')
    # lanes that continue a member lane inside the fade (an exit lane bending away from the arm, a lane change) move too
    grew = True
    while grew:
        grew = False
        ends = {}
        for lid, aw in out.items():
            pts = pts_of(E.LANES[lid])
            for q in (pts[0], pts[-1]):
                if any(shift(*aw, q)):
                    ends[(round(q[0], 3), round(q[1], 3))] = aw
        for l in E.DOC['lanes']:
            if l['id'] in out or l.get('disabled') or l['id'].startswith('join:') or l['id'].startswith(SLIP):
                continue
            pts = pts_of(l)
            for q in (pts[0], pts[-1]):
                aw = ends.get((round(q[0], 3), round(q[1], 3)))
                if aw:
                    out[l['id']] = aw; grew = True
                    break
    return out


def cubic(a, fa, b, fb, n):
    h = math.dist(a, b) * .4; c1 = (a[0] + fa[0] * h, a[1] + fa[1] * h); c2 = (b[0] - fb[0] * h, b[1] - fb[1] * h)
    out = []
    for i in range(n):
        t = i / (n - 1); u = 1 - t
        out.append(tuple(u ** 3 * a[k] + 3 * u * u * t * c1[k] + 3 * u * t * t * c2[k] + t ** 3 * b[k] for k in (0, 1)))
    return out


def uturn(a, f, b, h):
    """UturnMovement.Geometry: two cubic quarter loops through the point radius ahead of the median"""
    left = (-f[1], f[0]); d = (b[0] - a[0], b[1] - a[1])
    across = d[0] * left[0] + d[1] * left[1]; along = d[0] * f[0] + d[1] * f[1]
    assert f[0] * h[0] + f[1] * h[1] <= -.985 and 9.9 <= across <= 40 and abs(along) <= across * .5, (across, along)
    r = across * .5; k = .55228475
    mid = ((a[0] + b[0]) / 2 + f[0] * r, (a[1] + b[1]) / 2 + f[1] * r)
    out = []
    for i in range(65):
        t = i / 32 if i <= 32 else (i - 32) / 32; u = 1 - t
        if i <= 32:
            p, q, c1, c2 = a, mid, (a[0] + f[0] * r * k, a[1] + f[1] * r * k), (mid[0] - left[0] * r * k, mid[1] - left[1] * r * k)
        else:
            p, q, c1, c2 = mid, b, (mid[0] + left[0] * r * k, mid[1] + left[1] * r * k), (b[0] - h[0] * r * k, b[1] - h[1] * r * k)
        out.append(tuple(u ** 3 * p[j] + 3 * u * u * t * c1[j] + 3 * u * t * t * c2[j] + t ** 3 * q[j] for j in (0, 1)))
    return out, across


def moved_lanes():
    """new geometry of every moved lane and J4396 connector: id -> (points, width)"""
    member = arm_lanes()
    new = {}
    for lid, (arm, way) in member.items():
        l = E.LANES[lid]; pts = pts_of(l)
        if any(math.dist(a, b) > 1.05 for a, b in zip(pts, pts[1:])):
            pts = E.resample(pts, 1.0)  # the fade needs points along it
        out = [(p[0] + shift(arm, way, p)[0], p[1] + shift(arm, way, p)[1]) for p in pts]
        keep = [0] + [i for i in range(1, len(out) - 1) if math.dist(out[i], out[i - 1]) >= .002] + [len(out) - 1]
        pts = [pts[i] for i in keep]; out = [out[i] for i in keep]  # source lanes carry sub-millimetre point pairs
        if math.dist(out[-1], out[-2]) < .002:
            del pts[-2], out[-2]
        if max(math.dist(a, b) for a, b in zip(pts, out)) < 1e-3:
            continue
        w = l['width'] if l['width'] < 3.2 else WIDTH
        new[lid] = (out, w)
    prev = {}
    for l in E.DOC['lanes']:
        if not l.get('disabled'):
            for n in l.get('next', []):
                prev.setdefault(n, []).append(l['id'])

    def cur(lid):
        return new[lid][0] if lid in new else pts_of(E.LANES[lid])

    for l in E.DOC['lanes']:
        if l.get('disabled') or not l['id'].startswith('join:') or l.get('ruleId') != JID:
            continue
        pts = pts_of(l); a0, b0 = pts[0], pts[-1]
        p = [q for q in prev.get(l['id'], []) if math.dist(pts_of(E.LANES[q])[-1], a0) < .01]
        n = [q for q in l['next'] if math.dist(pts_of(E.LANES[q])[0], b0) < .01]
        assert p and n, (l['id'], p, n)
        pa, nb = cur(p[0]), cur(n[0])
        a, b = pa[-1], nb[0]
        if math.dist(a, a0) < 1e-3 and math.dist(b, b0) < 1e-3:
            continue
        if l['turn'] == -2:  # U-turn: keep the loop, carry the end moves along it
            da = (a[0] - a0[0], a[1] - a0[1]); db = (b[0] - b0[0], b[1] - b0[1]); L = E.length(pts); s = 0.0; out = []
            for i, q in enumerate(pts):
                if i:
                    s += math.dist(pts[i - 1], q)
                t = s / L
                out.append((q[0] + da[0] * (1 - t) + db[0] * t, q[1] + da[1] * (1 - t) + db[1] * t))
        else:
            out = cubic(a, unit(pa[-2], pa[-1]), b, unit(nb[0], nb[1]), len(pts))
        w = l['width'] if l['width'] < 3.2 else WIDTH
        new[l['id']] = (out, w)
    return new, member


def lane_list(new):
    """the full lane list with the new geometry (for paint regeneration and clearance checks)"""
    out = []
    for l in E.DOC['lanes']:
        if l.get('disabled'):
            continue
        if l['id'] in new:
            l = dict(l, points=G._mp(new[l['id']][0]), width=new[l['id']][1])
        out.append(l)
    return out


class Lanes(I.Obstacles):
    def __init__(self, lanes, centre, radius, marks):
        self.lanes = []
        for l in lanes:
            pts = pts_of(l)
            if len(pts) > 1 and min(I._segd(centre, a, b) for a, b in zip(pts, pts[1:])) <= radius + 5:
                self.lanes.append((l['id'], l['width'] / 2, pts))
        self.marks = marks


def island(poly, obs):
    xs = [p[0] for p in poly]; zs = [p[1] for p in poly]
    cells = []
    x = min(xs)
    while x <= max(xs):
        z = min(zs)
        while z <= max(zs):
            if I.inside((x, z), poly) and obs.free((x, z), CLEAR + .2):  # the margin keeps hull chords clear
                cells.append((x, z))
            z += I.CELL
        x += I.CELL
    if not cells:
        return None
    key = lambda p: (round(p[0] / I.CELL), round(p[1] / I.CELL))
    have = {key(p): p for p in cells}; best = []
    left = set(have)
    while left:  # largest connected piece
        k0 = left.pop(); seen, stack = {k0}, [k0]
        while stack:
            k = stack.pop()
            for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nk = (k[0] + d[0], k[1] + d[1])
                if nk in left:
                    left.discard(nk); seen.add(nk); stack.append(nk)
        if len(seen) > len(best):
            best = list(seen)
    hull = I.hull([have[k] for k in best])
    for _ in range(40):
        samples = []
        for a, b in zip(hull, hull[1:] + hull[:1]):
            n = max(1, int(math.dist(a, b) / .25))
            samples += [(a[0] + (b[0] - a[0]) * t / n, a[1] + (b[1] - a[1]) * t / n) for t in range(n)]
        if all(obs.free(p, CLEAR) for p in samples):
            break
        cx = sum(p[0] for p in hull) / len(hull); cz = sum(p[1] for p in hull) / len(hull)
        hull = [(cx + (p[0] - cx) * .95, cz + (p[1] - cz) * .95) for p in hull]
    else:
        return None
    return [(round(p[0], 3), round(p[1], 3)) for p in hull] if I.area(hull) >= 4 else None


def trim_crosswalk(f, polys, lanes):
    """shorten a crosswalk so both ends stop 0.2 m off the islands; it must still cover every lane crossing it"""
    y = math.radians(f['yaw']); fw = (math.sin(y), math.cos(y)); rt = (fw[1], -fw[0]); c = (f['x'], f['z'])
    hw, hl = f['width'] / 2, f['length'] / 2 + .2

    def blocked(t):
        for s in (-hl, 0, hl):
            p = (c[0] + rt[0] * t + fw[0] * s, c[1] + rt[1] * t + fw[1] * s)
            if any(I.inside(p, q) or min(I._segd(p, a, b) for a, b in zip(q, q[1:] + q[:1])) < .2 for q in polys):
                return True
        return False
    ts = [-hw + k * .05 for k in range(int(2 * hw / .05) + 1)]
    free = [t for t in ts if not blocked(t)]
    # the free interval around the lanes that cross the crosswalk line
    need = []
    for l in lanes:
        pts = pts_of(l)
        for a, b in zip(pts, pts[1:]):
            da = ((a[0] - c[0]) * fw[0] + (a[1] - c[1]) * fw[1]); db = ((b[0] - c[0]) * fw[0] + (b[1] - c[1]) * fw[1])
            if da * db <= 0 and da != db:
                t = da / (da - db); p = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
                o = (p[0] - c[0]) * rt[0] + (p[1] - c[1]) * rt[1]
                if abs(o) <= hw:
                    need += [o - l['width'] / 2, o + l['width'] / 2]
    lo, hi = min(need), max(need)
    t0 = max([t for t in ts if t <= lo and blocked(t)] or [-hw - .05]) + .05
    t1 = min([t for t in ts if t >= hi and blocked(t)] or [hw + .05]) - .05
    # an end that reaches no island keeps its place (a right turn may run past it, as it does today)
    assert free and (t0 <= lo + 1e-6 or t0 <= -hw + .01) and (t1 >= hi - 1e-6 or t1 >= hw - .01), (f['id'], t0, lo, hi, t1)
    t0, t1 = max(t0, -hw), min(t1, hw)
    m = (t0 + t1) / 2
    return dict(x=round(c[0] + rt[0] * m, 4), z=round(c[1] + rt[1] * m, 4), width=round(t1 - t0, 3)), (lo, hi, t0, t1)


def paint(lanes, moved_facilities=()):
    """r58 J007 guide dashes, zigzag lines and red paving redrawn on the moved lanes"""
    import map_review_marks as M
    import map_review_r58_plan as R58
    saved = M.LANES, M.DOC
    M.LANES = lanes
    moved = {f['id']: f for f in moved_facilities}
    M.DOC = dict(M.DOC, lanes=lanes, facilities=[dict(f, **moved.get(f['id'], {})) for f in M.DOC['facilities'] if not f['id'].startswith('review:r58:J007:')])
    try:
        areas = [dict(x=f['x'], z=f['z'], yaw=f['yaw'], width=f['width'], length=f['length']) for f in M.DOC['facilities']
                 if f['kind'] in ('crosswalk', 'stopLine') and f['type'] != M.REMOVED]
        out = []
        lefts = [l for l in lanes if l.get('turn') == -1 and l.get('ruleId') == JID and len(l['points']) > 1]
        drawn = []
        for l in lefts:
            pts = pts_of(l); w = l.get('width', 3.5) / 2
            for side in (-1, 1):
                edge = R58.walk(pts, side * w); mid = edge[len(edge) // 2]
                if any(math.dist(mid, m) < .8 for m in drawn):
                    continue
                drawn.append(mid)
                for x, z, yaw, length in R58.dashes(edge):
                    if not R58.inside_area((x, z), areas):
                        out.append(dict(type=R58.GUIDE, x=x, z=z, yaw=yaw, width=R58.STROKE, length=length))
        c = (M.ITEMS['J007']['x'], M.ITEMS['J007']['z'])
        for g in M.paving_arm(c, 316, 20, 50, inbound=True):
            out.append(dict(type=M.PAVING, **{k: g[k] for k in ('x', 'z', 'yaw', 'width', 'length')}))
        inside, keep = M.arm_lanes(c, 316, 20, 50, 16.0, True)
        for l in lanes:
            pts = pts_of(l)
            run = [p for a, p in zip(pts, pts[1:]) if keep(M.unit(a, p)) and inside(p)]
            if len(run) < 4:
                continue
            w = l.get('width', 3.5) / 2
            for side in (-1, 1):
                edge = R58.walk(run, side * (w - .25))
                total = sum(math.dist(a, b) for a, b in zip(edge, edge[1:])); s = 0.0; k = 0
                while s + 2.5 <= total:
                    a = R58.point_at(edge, s); b = R58.point_at(edge, s + 2.5); d = M.unit(a, b); r = (d[1], -d[0])
                    o0, o1 = (.3, -.3) if k % 2 == 0 else (-.3, .3)
                    p0 = (a[0] + r[0] * o0, a[1] + r[1] * o0); p1 = (b[0] + r[0] * o1, b[1] + r[1] * o1)
                    out.append(dict(type='지그재그 서행선', x=(p0[0] + p1[0]) / 2, z=(p0[1] + p1[1]) / 2, yaw=M.yaw_of(M.unit(p0, p1)),
                                    width=R58.STROKE, length=math.dist(p0, p1)))
                    s += 2.5; k += 1
        return out
    finally:
        M.LANES, M.DOC = saved


def build():
    assert E.DOC['revision'] == 112, E.DOC['revision']
    P = RA.JunctionPatch([], 112, 113)
    new, member = moved_lanes()
    for lid, (pts, w) in new.items():
        P.set_points(lid, pts, w)
    for jid, (target, at) in SLIP_MERGE.items():
        if at is not None:
            target = P.split(target, at, 'r113-west-slip-merge')
        slip = pts_of(E.LANES[[l['id'] for l in E.DOC['lanes'] if jid in l.get('next', []) and not l.get('disabled')][0]])
        tp = P.pts(target)
        if jid in SLIP_VIA:  # follow the real slip road through its crossing, then turn into the exit
            m, h = SLIP_VIA[jid]; h = unit((0, 0), h)
            pts = cubic(slip[-1], unit(slip[-2], slip[-1]), m, h, 33)[:-1] + cubic(m, h, tp[0], unit(tp[0], tp[1]), 33)
        else:
            pts = cubic(slip[-1], unit(slip[-2], slip[-1]), tp[0], unit(tp[0], tp[1]), 65)
        P.set_points(jid, pts, E.LANES[jid]['width'])
        P.exits(jid, [target])
        new[jid] = (pts, E.LANES[jid]['width'])
    for jid, target in UTURN.items():
        prev = [l['id'] for l in E.DOC['lanes'] if jid in l.get('next', []) and not l.get('disabled')][0]
        pa = new[prev][0] if prev in new else pts_of(E.LANES[prev]); tb = P.pts(target)
        pts, across = uturn(pa[-1], unit(pa[-2], pa[-1]), tb[0], unit(tb[0], tb[1]))
        P.set_points(jid, pts, E.LANES[jid]['width']); new[jid] = (pts, E.LANES[jid]['width'])
        if E.LANES[jid]['next'] != [target]:
            P.exits(jid, [target])
    # the west slip runs over the last two pieces of the generated sidewalk strip along Daeeun-ro's north side
    # (sidewalk:generated:3417..3423); the aerial shows slip asphalt there, the strip ends at the slip kerb
    P.disableObjects += ['sidewalk:generated:3422', 'sidewalk:generated:3423']
    lanes = lane_list(new)
    # facilities bound to a moved lane follow it (U-turn condition signs)
    for f in E.DOC['facilities']:
        lid = f.get('laneId', '')
        if lid in member and f['kind'] != 'crosswalk':
            dx, dz = shift(*member[lid], (f['x'], f['z']))
            if abs(dx) + abs(dz) > 1e-3:
                P.facilities[f['id']] = dict(id=f['id'], x=round(f['x'] + dx, 4), z=round(f['z'] + dz, 4), yaw=f['yaw'], width=f['width'],
                                             length=f['length'])
    # west slip crossing on the slip connector, oriented like the north and south ones (yaw = lane heading)
    slip = new['join:reviewed:T1-NW-right:right'][0]
    k = min(range(len(slip) - 1), key=lambda i: math.dist(slip[i], WEST_SLIP_CROSSING))
    a, b = slip[k], slip[k + 1]; m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
    item = P.copy_mark(SLIP_CROSSWALK, 'review:r113:J007:west-slip:crosswalk')
    item.update(x=round(m[0], 4), z=round(m[1], 4), yaw=round(math.degrees(math.atan2(b[0] - a[0], b[1] - a[1])) % 360, 3))
    # islands: traced polygons cut back from the moved lanes and the slip crossings
    slip_marks = [I._rect(dict(E.FACILITIES[i])) for i in ('reviewed:Y05:west-island:crosswalk', 'reviewed:Y04:43:island:crosswalk')]
    slip_marks.append(I._rect(dict(E.FACILITIES[SLIP_CROSSWALK], x=item['x'], z=item['z'], yaw=item['yaw'])))
    obs = Lanes(lanes, C, 45, slip_marks)
    polys = {}
    for name, traced in ISLANDS.items():
        poly = island(traced, obs)
        assert poly, name
        gap = min(obs.lane_gap(p)[0] for p in poly)
        assert gap >= CLEAR - 1e-6, (name, gap)
        polys[name] = poly
        P.addObjects.append(dict(id=f'sidewalk:review:r113:J4396:island:{name}', copyOf=ISLAND_SRC,
                                 width=E.OBJECTS[ISLAND_SRC]['width'], points=G._mp(poly)))
    crossings = {}
    walk_lanes = [l for l in lanes if (l['id'] in new or l['id'] in member) and l['id'] not in SLIP_MERGE]
    for cid in CROSSWALKS:
        f = dict(E.FACILITIES[cid])
        if cid in CROSSWALK_IN:
            arm, d_in = CROSSWALK_IN[cid]; d = ARMS[arm]
            f.update(x=f['x'] - d[0] * d_in, z=f['z'] - d[1] * d_in)
        upd, info = trim_crosswalk(f, list(polys.values()), walk_lanes)
        P.facilities[cid] = dict(id=cid, yaw=f['yaw'], length=f['length'], **upd)
        crossings[cid] = (E.FACILITIES[cid]['width'], upd['width'], [round(v, 2) for v in info])
    # r58 J007 paint redrawn on the moved lanes
    # r58 J007 paint redrawn on the moved lanes: the existing pieces of each type are reused in order (set in place),
    # leftovers removed, extra pieces copied from a kept piece of the same type
    old = [f for f in E.DOC['facilities'] if f['id'].startswith('review:r58:J007:')]
    marks = paint(lanes, [P.facilities[c] for c in CROSSWALKS])
    for t in sorted({f['type'] for f in old} | {g['type'] for g in marks}):
        have = [f['id'] for f in old if f['type'] == t]; want = [g for g in marks if g['type'] == t]
        assert have, t
        for n, g in enumerate(want):
            item = dict(x=round(g['x'], 3), z=round(g['z'], 3), yaw=round(g['yaw'], 3), width=round(g['width'], 3), length=round(g['length'], 3))
            if n < len(have):
                P.facilities[have[n]] = dict(id=have[n], **item)
            else:
                P.addFacilities.append(dict(id=f'review:r113:J007:{t}:{n + 1:03d}', copyOf=have[0], **item))
        P.remove_mark(have[len(want):])
    return P, new, polys, crossings, (len(old), len(marks))


if __name__ == '__main__':
    P, new, polys, crossings, nmarks = build()
    P.write(OUT)
    print(OUT, 'lanes', len(new), 'marks old/new', nmarks)
    for k, v in polys.items():
        print(' island', k, round(I.area(v), 1), 'm2')
    for k, v in crossings.items():
        print(' crosswalk', k[-12:], v)
