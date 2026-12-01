"""은행로 south-bound half: from the west map edge across Daeeun-ro to the r84 start (map r117 -> r118, 2026-12-01).
See tools/map_road_add.py (JunctionPatch) and tools/map_review_r114..r117_plan.py.

West downtown, remaining part (J001-4, J038-1; user request "서쪽 도심 남은 거 이어서, 쭉"). 은행로 is a one-way loop: the
north-west-bound half is r114..r117 (and r84 / r80 further south-east); the south-bound half is missing from the game.
Aerial and Kakao roadview (2024-01, panoramas 1175531572 north of Daeeun-ro and 1175752386 south of it, looking
south-east / south-south-east): yellow line on the left kerb, white dashed lanes, signal heads at Daeeun-ro. It runs
from the west map edge (z about 1262) east-south-east, past the north-north-east road (T at about (22, 1249)), south-east
past 은행로173번길 (T at about (88, 1200)), across Daeeun-ro at a signalised four-arm junction (about (135, 1145), the
junction J001-4 describes), south-south-east past the J038 east-north-east road (T at about (166, 1083), J038-1), and on
to (238, 900), where it meets the r84 start: the r84 north-bound lanes 1 / 2 have no feed there ("a road from the west
joins", r84), and the J2338 road continues south.
- three 3.4 m lanes on an aerial centre line, a 13 m road strip;
- the three side roads (all on the loop's inside, the left): their lanes ran into the 은행로 carriageway and dead-ended;
  they are cut back to the kerb (2.8 m: the changed lanes are checked against the sidewalks they brushed) and joined by
  left turns both ways (unsignalised reviewed T junctions);
- Daeeun-ro: both directions cut 16 m either side (stop lines before the crosswalks), the two lane changes that end in
  the box retired; signalised reviewed junction (south-bound 은행로 left / straight / right, Daeeun-ro right / left into
  the south arm) with a program and bound crosswalks on the north, east and west arms, an unbound one on the south arm;
- the south end: lanes 1 / 2 continue into r84 lanes 1 / 2, lane 3 turns right into the J2338 road's south-bound lane;
- sidewalk pieces across the new road and the turns are cut back.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r118_plan.py [--check <dir>]
Output: config/maps/review/r118-eungye-ro-south-bound.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
import map_review_r116_plan as P116  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r118-eungye-ro-south-bound.json'
P115 = P116.P115
KEY = [(2.0, 1262.0), (22.0, 1249.0), (40.0, 1237.0), (55.0, 1227.3), (72.0, 1213.3), (84.0, 1201.0), (100.0, 1182.0),
       (117.0, 1165.0), (128.0, 1154.0), (135.5, 1144.5), (145.5, 1130.5), (150.0, 1115.0), (156.0, 1100.0),
       (163.0, 1085.0), (168.75, 1075.0), (174.0, 1050.0), (177.5, 1025.0), (180.0, 1000.0), (185.0, 975.0),
       (195.0, 950.0), (210.0, 928.0), (226.0, 912.0), (236.0, 903.0)]
OFFS = (-3.4, 0.0, 3.4)                   # right of the south-bound centre line (1 = left)
LANE_W, ROAD_W = 3.4, 13.0
NAME = '은행로'
STRIP = 'road:review:r118:eungye-ro-south-bound'
SOURCE = STRIP[len('road:'):]
JD = (135.5, 1144.5)                      # Daeeun-ro junction
D_HALF = 16.0                             # approach / exit ends along both roads (crosswalks at about 13 m)
T_HALF, KERB = 6.5, 8.5
SIDE = {  # T name: (point, in-lane (towards 은행로, cut at its end), out-lane (from 은행로, cut at its start), rule)
    'nne': ((22.0, 1249.0), 'editor:segment:bG9jYWw6MTk1MzoxNTg2MToyMDQ6MTI0NTg:r116-x4:exit', 'local:271:12424:2001:15803',
            'review:r118:J220_12490'),
    'r173': ((88.0, 1200.0), 'local:1228:12395:880:12012', 'local:923:11971:1273:12356', 'review:r118:J880_12000'),
    'ene': ((166.0, 1082.0), 'local:2161:11010:1660:10827', 'local:1680:10771:2181:10953', 'review:r118:J1660_10820')}
RD = 'review:r118:J1355_11445'
D_EB = 'local:33:10578:1758:11679:part:2'
D_WB = ['local:1725:11732:1:10631:part:1', 'local:1725:11732:1:10631:part:2']
D_WB2 = ['local:1692:11785:-31:10685:part:1', 'local:1692:11785:-31:10685:part:2']
D_EB2 = 'local:65:10524:1791:11626:part:2'
D_CHANGES = ['change:local:1725:11732:1:10631:local:1692:11785:-31:10685', 'change:local:1692:11785:-31:10685:local:1725:11732:1:10631']
R84 = ['review:r84:1:south', 'review:r84:2:south']
J2338_SB, J2338_RULE = 'local:2590:8760:2361:8090', 'J2627_8762'
ZEBRA = 'reviewed:Y05:44:0:1:zebra'
D_CROSS = [('0:1', 0, 1, (126.0, 1158.0), 'sb', 15.0), ('1:1', 1, 1, (147.0, 1152.0), 'dae', 22.0),
           ('1:-1', 1, -1, (125.0, 1127.5), 'dae', 22.0)]
S_CROSS = (145.5, 1130.5)


def unit(a, b):
    d = (b[0] - a[0], b[1] - a[1]); L = math.hypot(*d); return (d[0] / L, d[1] / L)


def yaw(d):
    return round(math.degrees(math.atan2(d[0], d[1])) % 360, 3)


CENTRE = P116.smooth(E.resample(KEY, 1.0))
SB_HEAD = unit(D_CROSS[0][3], S_CROSS)
DAE_HEAD = unit([(q['x'], q['z']) for q in E.LANES[D_EB]['points']][0], [(q['x'], q['z']) for q in E.LANES[D_EB]['points']][-1])


def evidence(note, url='https://map.kakao.com/?panoid=1175531572&pan=136.2&zoom=0&map_type=TYPE_MAP&map_attribute=ROADVIEW&urlX=455011.0&urlY=1095954.0',
             month='2024-01'):
    return dict(state='observed', appearanceConfirmed=True, ruleConfirmed=False, checkedAt='2026-12-01', month=month, url=url, note=note)


def seg_dist(p):
    return min(P116.I_seg(p, a, b) for a, b in zip(CENTRE, CENTRE[1:]))


def program():
    groups, stages = [], []
    arms = [('0:1', 0, 1, '은행로 남행', (-1, 0, 1), 22), ('1:1', 1, 1, '대은로 서행', (0, -1), 24), ('1:-1', 1, -1, '대은로 동행', (0, 1), 24)]
    for key, axis, sign, name, turns, green in arms:
        ids = []
        for t in turns:
            gid = f'{RD}:{key}:vehicle:{t}'; ids.append(gid)
            groups.append(dict(id=gid, name=name, crosswalkId='', pedestrian=False, axis=axis, sign=sign, turn=t, laneIds=[]))
        stages.append(dict(name=name, green=float(green), yellow=3.0, clearance=2.0, groups=ids))
    walks = []
    for key, axis, sign, *_r in D_CROSS:
        gid = f'{RD}:{key}:walk'; walks.append(gid)
        groups.append(dict(id=gid, name='보행', crosswalkId=f'{RD}:{key}:zebra', pedestrian=True, axis=axis, sign=sign, turn=0, laneIds=[]))
    stages.append(dict(name='보행', green=20.0, yellow=0.0, clearance=2.0, groups=walks))
    return dict(junctionId=RD, groups=groups, stages=stages)


def build():
    assert E.DOC['revision'] == 117, E.DOC['revision']
    P = R.JunctionPatch([], 117, 118)
    L = E.length(CENTRE)
    P.strip(STRIP, CENTRE[::3] + [CENTRE[-1]], ROAD_W, P115.STYLE_ROAD)
    st = lambda p: R.station(CENTRE, p)
    lanes = {k: E.resample(R.offset_line(CENTRE, o), .5) for k, o in enumerate(OFFS, 1)}

    def piece(k, s0, s1):
        full = lanes[k]
        return R.cut(full, R.station(full, E.at(CENTRE, s0)[0]), R.station(full, E.at(CENTRE, s1)[0]))
    # breaks along the road: T boxes, the Daeeun-ro box
    s_d = st(JD)
    cuts = [(0.0, None)]
    for name, (pt, *_r) in SIDE.items():
        cuts.append((st(pt), name))
    cuts.sort()
    # pieces: [start .. first box) / box / ... ; the Daeeun-ro box inserted between r173 and ene
    marks = [(st(SIDE['nne'][0]), 'nne', T_HALF), (st(SIDE['r173'][0]), 'r173', T_HALF), (s_d, 'dae', D_HALF),
             (st(SIDE['ene'][0]), 'ene', T_HALF)]
    s_end = L
    bounds = [0.0]
    for s, name, h in marks:
        bounds += [s - h, s + h]
    bounds.append(s_end)
    rules = ['review:r118:open']   # placeholder, replaced below
    seg_rule = [SIDE['nne'][3], SIDE['nne'][3], SIDE['r173'][3], SIDE['r173'][3], RD, RD, SIDE['ene'][3], SIDE['ene'][3], J2338_RULE]
    ids = {k: [] for k in (1, 2, 3)}
    for k in (1, 2, 3):
        prev = None
        for i, (a, b) in enumerate(zip(bounds, bounds[1:])):
            if b - a < .5:
                continue
            item = P.lane(f'review:r118:{k}:{i}', piece(k, a, b), P115.STYLE_LANE, SOURCE, width=LANE_W, road_name=NAME,
                          prev=[prev] if prev else [])
            item['ruleId'] = seg_rule[i] if i < len(seg_rule) else J2338_RULE
            ids[k].append(item['id']); prev = item['id']
    # piece index per box: before nne = 0, nne box = 1, between = 2, r173 box = 3, between = 4, dae box = 5, ...
    def pc(k, i):
        return f'review:r118:{k}:{i}'
    turns = []
    # side roads: cut back to the kerb at 2.8 m, joined by left turns both ways
    for j, (name, (pt, lin, lout, rule)) in enumerate(SIDE.items()):
        box_in = {'nne': 0, 'r173': 2, 'ene': 6}[name]; box_out = box_in + 2   # approach piece / piece after the box
        pin = [(q['x'], q['z']) for q in E.LANES[lin]['points']]
        keep = []
        for q in pin:
            if seg_dist(q) < KERB:
                break
            keep.append(q)
        P.set_points(lin, keep, 2.8)
        pout = [(q['x'], q['z']) for q in E.LANES[lout]['points']]
        dense = E.resample(pout, .25)
        k0 = next(i for i, q in enumerate(dense) if seg_dist(q) >= KERB)
        s0 = E.length(dense[:k0 + 1]); start = E.at(pout, s0)[0]; run = 0.0; tail = [start]
        for a_, b_ in zip(pout, pout[1:]):
            run += math.dist(a_, b_)
            if run > s0 + .3:
                tail.append(b_)
        P.disable([lout], closure=False)
        new_out = P.add(f'review:r118:{name}:out', lout, tail, 2.8, E.LANES[lout]['number'], next=E.LANES[lout]['next'], polish=False)['id']
        turns += [(f'{name}-in', lin, pc(1, box_out), -1, rule), (f'{name}-out', pc(1, box_in), new_out, -1, rule)]
        src = next(f['id'] for f in E.DOC['facilities'] if f['kind'] == 'midblockControl')
        sp = st(pt); c = E.at(CENTRE, sp)[0]; h = unit(E.at(CENTRE, sp - 3)[0], E.at(CENTRE, sp + 3)[0])
        P.addFacilities.append(dict(id=f'{rule}:junction', copyOf=src, type='검토 교차로', junctionId=rule, text='', axis=1 | 4,
                                    x=round(c[0], 3), z=round(c[1], 3), yaw=yaw(h), width=ROAD_W, length=8.0,
                                    evidence=evidence(f'은행로 south-bound T with the {name} side road (aerial); unsignalised with a stop '
                                                      'line is a game estimate.')))
    # Daeeun-ro: approach / through / exit
    import map_review_r114_plan as P114

    def along(p):
        return (p[0] - JD[0]) * DAE_HEAD[0] + (p[1] - JD[1]) * DAE_HEAD[1]

    def cut_wb(chain, tag, split_exit=True):
        first, second = chain
        a = P.pts(first)
        s_in = R.station(a, min(a, key=lambda p: abs(along(p) - D_HALF)))
        s_in += (along(E.at(a, s_in)[0]) - D_HALF)
        through0 = P.split(first, s_in, f'r118-{tag}-through')
        b = P.pts(second)
        s_out = R.station(b, min(b, key=lambda p: abs(along(p) + D_HALF)))
        s_out += (along(E.at(b, s_out)[0]) + D_HALF)
        if not split_exit:   # the outer lane's second piece runs past the map edge (x -3): a cut tail would be a new
            for lane in (first, through0):          # lane outside the map, so it stays whole and keeps its rule
                P.attr(lane, rule_id=RD)
            return first, None
        exit_ = P.split(second, s_out, f'r118-{tag}-exit')
        for lane in (first, through0, second):
            P.attr(lane, rule_id=RD)
        return first, exit_
    P.disable(D_CHANGES, closure=False)
    wb_in, wb_out = cut_wb(D_WB, 'wb')
    wb2_in, wb2_out = cut_wb(D_WB2, 'wb2', split_exit=False)
    eb_in, eb_mid, eb_out = P.cross_existing(D_EB, JD, D_HALF, 'r118-d', RD)
    eb2_in, eb2_mid, eb2_out = P.cross_existing(D_EB2, JD, D_HALF, 'r118-d', RD)
    P.attr(eb_in, rule_id=RD); P.attr(eb2_in, rule_id=RD)
    # which Daeeun-ro lanes are inner (next to the centre line): inner = closer to the junction centre line
    turns += [('d-left', pc(1, 4), eb_out, -1, RD), ('d-right', pc(3, 4), wb_out, 1, RD),
              ('d-wb-left', wb_in, pc(1, 6), -1, RD), ('d-eb-right', eb2_in, pc(3, 6), 1, RD)]
    # the r84 start and the J2338 road
    last = len(bounds) - 2
    turns += [('end-r84-1', pc(1, last), R84[0], 0, J2338_RULE), ('end-r84-2', pc(2, last), R84[1], 0, J2338_RULE),
              ('end-j2338', pc(3, last), J2338_SB, 1, J2338_RULE)]
    for name, src, dst, t, rule in turns:
        P.turn(f'review:r118:turn:{name}', src, dst, P114.EW_EB, rule, t, source=SOURCE)
    # Daeeun-ro marker, crosswalks, program
    src = next(f['id'] for f in E.DOC['facilities'] if f['kind'] == 'midblockControl')
    P.addFacilities.append(dict(id=f'{RD}:junction', copyOf=src, type='검토 교차로', junctionId=RD, text='신호', axis=1 | 4 | 8,
                                x=JD[0], z=JD[1], yaw=yaw(SB_HEAD), width=ROAD_W, length=22.0,
                                evidence=evidence('J001-4: 은행로 south-bound across Daeeun-ro, signal heads in the roadview, crosswalks '
                                                  'on all arms (aerial). Signal timing is a game estimate.')))
    for key, axis, sign, c, head, w in D_CROSS:
        P.addFacilities.append(dict(id=f'{RD}:{key}:zebra', copyOf=ZEBRA, junctionId=RD, axis=axis, sign=sign, text='', x=c[0], z=c[1],
                                    yaw=yaw(SB_HEAD if head == 'sb' else DAE_HEAD), width=w, length=4.0,
                                    evidence=evidence('Crosswalk centre read off the aerial.')))
    P.addFacilities.append(dict(id=f'{RD}:south:crosswalk', copyOf=P115.CROSSWALK_SRC, x=S_CROSS[0], z=S_CROSS[1], yaw=yaw(SB_HEAD),
                                width=ROAD_W, length=4.0))
    cut = []
    for a, b in zip(CENTRE[::4], CENTRE[4::4] + [CENTRE[-1]]):
        cut += P.clip_sidewalks(a, b, ROAD_W / 2 + .2, f'r118-{len(cut)}')
    for k, (name, *_r) in enumerate(turns):
        path = E.resample(P.pts(f'review:r118:turn:{name}'), 2.0)
        for i, (a, b) in enumerate(zip(path, path[1:])):
            cut += P.clip_sidewalks(a, b, 1.7, f'r118t{k}-{i}')
    # slivers the cut leaves (under 1.5 m2) are switched off: sidewalk:generated:535 kept 0.6 m2 on the end of the
    # road north of Daeeun-ro (local:1518:12116:1135:11770)
    import map_island as I
    for oid, o in list(P.objects.items()):
        pts_ = [(q['x'], q['z']) for q in o['points']]
        if oid.startswith('sidewalk') and I.area(pts_) < 1.5:
            P.objects.pop(oid); P.disableObjects.append(oid)
    P.cut = sorted(set(cut))
    P.signals = [program()]
    P.info = dict(length=round(L, 1), bounds=[round(b, 1) for b in bounds], pieces=len(ids[1]))
    return P


if __name__ == '__main__':
    P = build()
    r = P.result(); r['addSignals'] = P.signals
    OUT.write_text(json.dumps(r, ensure_ascii=False, indent=1), encoding='utf-8')
    print(OUT, P.info, {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'cut', len(P.cut), 'off', len(P.disableObjects))
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r118-n.jpg', (70, 1215), 130, 'r118 north')
        P.check(out / 'r118-d.jpg', JD, 50, 'r118 Daeeun-ro')
        P.check(out / 'r118-s.jpg', (200, 990), 190, 'r118 south')
        P.check(out / 'r118-end.jpg', (245, 905), 50, 'r118 end')
