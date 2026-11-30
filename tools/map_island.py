"""Traffic islands inside channelised right-turn (slip) lanes (2026-11-30, map review J007-5 / J008-4 / J020-4).

island(slip_lane_ids, junction_centre, ...) returns a convex polygon for the paved island between a slip lane and the junction:
cells of a 0.25 m grid between the slip curve and the junction centre, at least CLEAR m from every enabled
lane edge (lane centre minus half width) and outside every crosswalk / stop line, the connected piece nearest the
slip's middle; its convex hull is shrunk until it keeps the clearance too. Paint-free, lane-free: driving is unchanged.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_lane_edit as E  # noqa: E402

CLEAR = 0.4
CELL = 0.25


def _segd(p, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]; L = dx * dx + dy * dy
    t = 0 if L == 0 else max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / L))
    return math.dist(p, (a[0] + t * dx, a[1] + t * dy))


def inside(p, poly):
    x, y = p; c = False
    for i in range(len(poly)):
        a, b = poly[i], poly[i - 1]
        if (a[1] > y) != (b[1] > y) and x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]:
            c = not c
    return c


def hull(pts):
    pts = sorted(set(pts))
    if len(pts) < 3:
        return pts
    cross = lambda o, a, b: (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lo, up = [], []
    for p in pts:
        while len(lo) >= 2 and cross(lo[-2], lo[-1], p) <= 0:
            lo.pop()
        lo.append(p)
    for p in reversed(pts):
        while len(up) >= 2 and cross(up[-2], up[-1], p) <= 0:
            up.pop()
        up.append(p)
    return lo[:-1] + up[:-1]


def area(poly):
    return abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(poly, poly[1:] + poly[:1]))) / 2


def _rect(f):
    y = math.radians(f['yaw']); fw = (math.sin(y), math.cos(y)); rt = (fw[1], -fw[0])
    hw, hl = f['width'] / 2, f['length'] / 2; c = (f['x'], f['z'])
    return [(c[0] + rt[0] * u + fw[0] * v, c[1] + rt[1] * u + fw[1] * v) for u, v in ((-hw, -hl), (hw, -hl), (hw, hl), (-hw, hl))]


class Obstacles:
    def __init__(self, centre, radius, skip=()):
        self.lanes = []
        for l in E.DOC['lanes']:
            if l.get('disabled') or l['id'] in skip:
                continue
            pts = [(q['x'], q['z']) for q in l['points']]
            if min(math.dist(p, centre) for p in pts) > radius + 40 and len(pts) > 1:
                # long lanes: test segments, not only points
                if min(_segd(centre, a, b) for a, b in zip(pts, pts[1:])) > radius + 5:
                    continue
            self.lanes.append((l['id'], l['width'] / 2, pts))
        self.marks = [_rect(f) for f in E.DOC['facilities'] if f['kind'] in ('crosswalk', 'stopLine')
                      and math.dist((f['x'], f['z']), centre) < radius + 30]

    def lane_gap(self, p):
        best = (9e9, '')
        for i, hw, pts in self.lanes:
            d = min(_segd(p, a, b) for a, b in zip(pts, pts[1:])) - hw
            if d < best[0]:
                best = (d, i)
        return best

    def free(self, p, clear=CLEAR):
        return self.lane_gap(p)[0] >= clear and not any(inside(p, r) for r in self.marks)


def slip_path(ids):
    pts = []
    for i in ids:
        q = [(p['x'], p['z']) for p in E.LANES[i]['points']]
        pts += q if not pts else q[1:]
    return pts


def island(ids, junction, clear=CLEAR, min_area=4.0):
    path = slip_path(ids)
    region = path[:] + [tuple(junction)]                 # between the slip curve and the junction centre
    xs = [p[0] for p in region]; zs = [p[1] for p in region]
    centre = ((min(xs) + max(xs)) / 2, (min(zs) + max(zs)) / 2)
    obs = Obstacles(centre, max(max(xs) - min(xs), max(zs) - min(zs)))
    cells = []
    x = min(xs)
    while x <= max(xs):
        z = min(zs)
        while z <= max(zs):
            p = (x, z)
            if inside(p, region) and obs.free(p, clear):
                cells.append(p)
            z += CELL
        x += CELL
    if not cells:
        return None, obs
    # connected piece nearest the middle of the slip
    mid = E.at(path, E.length(path) / 2)[0]
    key = lambda p: (round(p[0] / CELL), round(p[1] / CELL))
    have = {key(p): p for p in cells}
    start = min(cells, key=lambda p: math.dist(p, mid))
    seen, stack = {key(start)}, [key(start)]
    while stack:
        k = stack.pop()
        for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (k[0] + d[0], k[1] + d[1])
            if n in have and n not in seen:
                seen.add(n); stack.append(n)
    piece = [have[k] for k in seen]
    poly = hull(piece)
    # shrink the hull toward its centroid until every edge sample is clear
    for _ in range(40):
        samples = []
        for a, b in zip(poly, poly[1:] + poly[:1]):
            n = max(1, int(math.dist(a, b) / .25))
            samples += [(a[0] + (b[0] - a[0]) * t / n, a[1] + (b[1] - a[1]) * t / n) for t in range(n)]
        if all(obs.free(p, clear) for p in samples):
            break
        cx = sum(p[0] for p in poly) / len(poly); cz = sum(p[1] for p in poly) / len(poly)
        poly = [(cx + (p[0] - cx) * .95, cz + (p[1] - cz) * .95) for p in poly]
    else:
        return None, obs
    if area(poly) < min_area:
        return None, obs
    return [(round(p[0], 3), round(p[1], 3)) for p in poly], obs
