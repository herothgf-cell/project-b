"""Leftovers outside the review cards (map r127 -> r128, 2026-12-02). See tools/map_road_add.py.

1. 은행로 one-way sections (r84 north-bound, r115-r118 west / south-bound): roadview shows a yellow double line on the
   left kerb (r84 / r115 / r116 / r118 records); the game paints its white road edge there. The generated left edge
   sits 1.6 m left of lane 1's centre (RoadPaintGeometry: lane offset - min(3.5, width) / 2 + 0.15). A narrow
   replacement mask ("검토 도색 교체 영역", 0.9 m) hides that white edge and two "검토 중앙선" yellow lines 0.36 m apart
   replace it, outside junction through pieces and crosswalks.
2. Crosswalk-ahead diamonds ("횡단보도 예고", copy of the r56 mark) 28 m before each junction box or crosswalk
   in every lane, unless a diamond is already within 10 m.
3. r116 school junction J1135_14285 (113.5, 1428.5): the 2026 skyview shows two diagonal yellow crosswalks forming an
   X through the junction (bands (111.8, 1440) -> (114.0, 1417.5) and (104.5, 1423) -> (122.5, 1431)); unbound yellow
   crosswalks copied from the r116 west crosswalk.
4. The r124 ground lane beside the Mayu-ro deck took the 12 m frontage road as its paint source, so the game drew its
   right road edge 5.7 m off the lane, on the grass (x about 1048, z 30-55). Its two pieces now name their own 3.8 m
   strip as source.
(The retired J048 east segment keeps its 6 m strip: the skyview has a paved alley there, 2026-12-02 game view.)
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r128_plan.py [--check <dir>]
Output: config/maps/review/r128-leftovers.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
import map_island as I  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r128-leftovers.json'
MEDIAN_SRC, MASK_SRC = 'reviewed:r47:B:median:west', 'reviewed:r47:A:mask:0'
DIAMOND_SRC = 'review:r56:J041:line:327'
CROSS_SRC = 'review:r116:J1135_14285:west:crosswalk'
EDGE, HALF_GAP, STROKE = 1.6, .18, 4.0
# one-way 은행로 sections: id prefix, lane-number format, through-piece suffixes (inside junction boxes), metres to
# skip at the start of the chain (r117 starts inside the J1135 box)
SECTIONS = {
    'r84': ('review:r84:{k}:', ('through',), 0.0, 4),
    'r115': ('review:r115:blvd:{k}:', ('b',), 0.0, 3),
    'r116': ('review:r116:{k}:', ('a', 'c'), 0.0, 3),
    'r117': ('review:r117:{k}', (), 20.0, 3),
    'r118': ('review:r118:{k}:', ('1', '3', '5', '7'), 0.0, 3),
}
DIAGONALS = [((111.8, 1440.0), (114.0, 1417.5)), ((104.5, 1423.0), (122.5, 1431.0))]
GROUND = ['review:r124:mayu:ground-east', 'review:r124:mayu:ground-east:north']
GROUND_SOURCE = 'review:r124:mayu:ground-east'


def pts(i):
    return [(q['x'], q['z']) for q in E.LANES[i]['points']]


def chain(prefix):
    """the pieces of one lane in travel order (followed through `next`), excluding turn connectors"""
    ids = [l['id'] for l in E.DOC['lanes'] if not l.get('disabled') and l['id'].startswith(prefix)
           and (prefix.endswith(':') or l['id'] == prefix)]
    ids = [i for i in ids if ':turn:' not in i]
    first = [i for i in ids if not any(i in E.LANES[j]['next'] for j in ids)]
    assert len(first) == 1, (prefix, first)
    out = [first[0]]
    while True:
        nxt = [n for n in E.LANES[out[-1]]['next'] if n in ids]
        if not nxt:
            break
        out.append(nxt[0])
    return out


def rect(f, grow=0.0):
    y = math.radians(f['yaw']); fw = (math.sin(y), math.cos(y)); rt = E.right(fw)
    hw, hl = f['width'] / 2 + grow, f['length'] / 2 + grow
    return [(f['x'] + rt[0] * u + fw[0] * v, f['z'] + rt[1] * u + fw[1] * v) for u, v in ((-hw, -hl), (hw, -hl), (hw, hl), (-hw, hl))]


def yaw(d):
    return round(math.degrees(math.atan2(d[0], d[1])) % 360, 3)


def build():
    assert E.DOC['revision'] == 127, E.DOC['revision']
    P = R.JunctionPatch([], 127, 128)
    crosswalks = [f for f in E.DOC['facilities'] if f.get('kind') == 'crosswalk' and 'x' in f]
    zones = [rect(f, 1.5) for f in crosswalks]
    diamonds = [(f['x'], f['z']) for f in E.DOC['facilities'] if f.get('type') == '횡단보도 예고' and 'x' in f]
    stats = {}
    for key, (fmt, through, skip, count) in SECTIONS.items():
        lanes = {k: chain(fmt.format(k=k)) for k in range(1, count + 1)}
        # lane 1 must be the left one (travel direction)
        a = pts(lanes[1][0]); b = pts(lanes[2][0]); m = a[len(a) // 2]; s = R.station(b, m); q, h = E.at(b, s)
        rt = E.right(h)
        assert (m[0] - q[0]) * rt[0] + (m[1] - q[1]) * rt[1] < 0, key + ' lane 1 is not on the left'
        path, keep = [], []
        for i in lanes[1]:
            p = E.resample(pts(i), 1.0)
            inside = any(i.endswith(':' + t) for t in through)
            path += p if not path else p[1:]
            keep += [not inside] * (len(p) if len(keep) == 0 else len(p) - 1)
        L = E.length(path); run = [0.0]
        for u, v in zip(path, path[1:]):
            run.append(run[-1] + math.dist(u, v))

        # junction boxes along the chain (through pieces); most crosswalks here are generated at run time from the
        # source data (not document facilities), so the boxes plus 6 m either side stand for them
        boxes, j = [], 0
        while j < len(keep):
            if not keep[j]:
                k0 = j
                while j < len(keep) and not keep[j]:
                    j += 1
                boxes.append((run[k0], run[j - 1]))
            j += 1

        def kept(s_):
            return s_ >= skip and not any(b0 - 6 <= s_ <= b1 + 6 for b0, b1 in boxes)

        # 1. yellow double line on the left kerb, in 4 m strokes; masks per stroke
        n_lines = 0; s_ = skip
        while s_ + STROKE <= L:
            c, f = E.at(path, s_ + STROKE / 2); rt = E.right(f)
            e = (c[0] - rt[0] * EDGE, c[1] - rt[1] * EDGE)
            if kept(s_) and kept(s_ + STROKE) and not any(I.inside(e, z) for z in zones):
                P.addFacilities.append(dict(id=f'review:r128:{key}:edge-mask:{n_lines}', copyOf=MASK_SRC, x=round(e[0], 3), z=round(e[1], 3),
                                            yaw=yaw(f), width=.9, length=STROKE + .1))
                for side, off in (('in', EDGE - HALF_GAP), ('out', EDGE + HALF_GAP)):
                    g = (c[0] - rt[0] * off, c[1] - rt[1] * off)
                    P.addFacilities.append(dict(id=f'review:r128:{key}:kerb-yellow:{side}:{n_lines}', copyOf=MEDIAN_SRC, x=round(g[0], 3),
                                                z=round(g[1], 3), yaw=yaw(f), width=.14, length=STROKE + .02))
                n_lines += 1
            s_ += STROKE
        # 2. crosswalk-ahead diamonds, 30 m before each junction box (its crosswalks) and each document crosswalk
        n_d = 0; entries = [b0 for b0, _ in boxes]
        for cw in crosswalks:
            hits = [run[j] for j, p in enumerate(path) if I.inside(p, rect(cw))]
            if hits:
                entries.append(min(hits))
        if key == 'r117':
            entries = [e for e in entries if e > skip]
        for k_, s_e in enumerate(sorted(set(round(e, 1) for e in entries))):
            s_d = s_e - 28.0                     # the aerial r115 diamonds sit about 25 m before the crosswalk
            if s_d < 3 or not kept(s_d):
                continue
            c, f = E.at(path, s_d)
            if any(I.inside(c, z) for z in zones) or any(math.dist(c, d) < 10 for d in diamonds):
                continue
            for k in range(1, count + 1):
                lp = []
                for i in lanes[k]:
                    lp += pts(i)
                st = R.station(lp, c); q, h = E.at(lp, st)
                P.addFacilities.append(dict(id=f'review:r128:{key}:ahead:{k_}:{k}', copyOf=DIAMOND_SRC, x=round(q[0], 3), z=round(q[1], 3),
                                            yaw=yaw(h), width=1.6, length=5.0))
                diamonds.append(q)
            n_d += 1
        stats[key] = (round(L), n_lines, n_d)
    # 3. diagonal crosswalks at J1135
    for k, (a, b) in enumerate(DIAGONALS):
        d = R.unit(a, b); fw = (d[1], -d[0])
        P.addFacilities.append(dict(id=f'review:r128:J1135:diagonal:{k}', copyOf=CROSS_SRC, x=round((a[0] + b[0]) / 2, 3),
                                    z=round((a[1] + b[1]) / 2, 3), yaw=yaw(fw), width=round(math.dist(a, b), 2), length=4.0))
    # 4. the r124 ground lane's paint source
    for i in GROUND:
        P.attrs = getattr(P, 'attrs', []); P.attrs.append(dict(id=i, sourceId=GROUND_SOURCE))
    P.stats = stats
    return P


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'sections (m, strokes, diamond sets)', P.stats)
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r128-r115.jpg', (275, 1320), 80, 'r128 r115')
        P.check(out / 'r128-j1135.jpg', (113.5, 1428.5), 50, 'r128 J1135')
