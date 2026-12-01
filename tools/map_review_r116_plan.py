"""은행로 one-way north-west road from 은행로173번길 to the school-zone crossing at (113.5, 1428.5) (map r115 -> r116,
2026-12-01). See tools/map_road_add.py (JunctionPatch) and tools/map_review_r115_plan.py.

West downtown, third part (user request "큰 교차로까지 이어서"). Kakao roadview (2026-06, panoramas 1211611986 and
1211611996, looking north-west / west-north-west) shows 은행로 stays one-way past 은행로173번길: double yellow on the
left kerb, white dashed lanes, a wide section that bends west, then three red school-zone lanes up to a signalised
crossing with the north-north-east road (yellow crosswalks on every arm and diagonals). The game has none of it: the
road from the north (local:2026 / local:1783) runs across the real carriageway and dead-ends in it.
- three 3.4 m lanes along a centre line read off the aerial (continuing the r115 lanes), a 12 m road strip;
- 은행로173번길 (review:r115:J2285_13542): the r115 lanes go straight on across it (the r115 middle-lane left turn is
  retired);
- the road from the north: both lanes are cut back to the 은행로 north kerb (the north-east-bound one is replaced by a
  2.8 m copy from the kerb on, which clears the building corner and sidewalk piece the 3.5 m lane brushes). Its south-west-bound lane turns right into
  은행로 and 은행로's right lane turns right into it (unsignalised reviewed T);
- the crossing: the north-north-east road's lanes are cut into approach / through / exit pieces; 은행로 turns left and
  right into it; signalised (reviewed marker + program: 은행로, the cross road, pedestrians) with bound yellow
  crosswalks on the east, north and south arms. 은행로's west continuation to the map edge and the diagonal crossings
  are not modelled yet;
- sidewalk pieces across the new road and the turns are cut back.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r116_plan.py [--check <dir>]
Output: config/maps/review/r116-eungye-ro-west.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
import map_review_r115_plan as P115  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r116-eungye-ro-west.json'
at = P115.at
# centre of the three through lanes (aerial): the r115 lanes' centre, the wide section, the bend, the red lanes
KEY = [at(117, 2.3), at(128, 1.8), at(140, 0.5), at(160, -2.8), at(178, -6.2), at(192, -9.0), (168.6, 1402.1),
       (155.0, 1407.6), (138.0, 1415.0), (124.0, 1421.3), (113.5, 1426.2)]
OFFS = (-3.6, 0.0, 3.6)              # lane centres right of the centre line (1 = left)
LANE_W, ROAD_W = 3.4, 12.0
X2_END = 133.0                       # 은행로173번길 box exit (blvd station)
T_HALF = 6.5                         # T box half-length along 은행로
J4 = (113.5, 1428.5)                 # crossing centre
J4_STOP = 13.0                       # 은행로 lanes end this far before the crossing centre (east crosswalk edge)
CROSS_HALF = 9.0                     # cross-road box half-length (은행로 east crosswalk + carriageway)
N_SW, N_NE = 'local:2026:14348:1758:13952', 'local:1783:13935:2051:14331'       # road from the north
C_SSW, C_NNE = 'local:1953:15861:204:12458', 'local:271:12424:2001:15803'       # north-north-east road
KERB = 8.0                           # north kerb: lateral distance from the centre line where the north road stops
R2, R3, R4 = P115.R2, 'review:r116:J1780_13980', 'review:r116:J1135_14285'
STRIP = 'road:review:r116:eungye-ro-west'
SOURCE = P115.SOURCE                 # one source with the r115 lanes: one paint family
YELLOW = 'reviewed:Y04:43:island:crosswalk'
CROSSWALKS = [  # (group key, axis, sign, centre, yaw, width): east arm (은행로), north arm, south arm (cross road)
    ('0:1', 0, 1, (126.5, 1421.0), None, 13.0), ('1:-1', 1, -1, (119.1, 1441.3), 'cross', 9.0),
    ('1:1', 1, 1, (107.0, 1416.0), 'cross', 9.0)]
WEST_CROSSWALK = ((103.0, 1432.4), 9.0)


def smooth(pts, k=3, n=2):
    for _ in range(n):
        pts = [pts[0]] + [tuple(sum(q[j] for q in pts[max(0, i - k):i + k + 1]) / len(pts[max(0, i - k):i + k + 1]) for j in (0, 1))
                          for i in range(1, len(pts) - 1)] + [pts[-1]]
    return pts


CENTRE = smooth(E.resample(KEY, 1.0))
HEAD_J4 = P115.P114.unit(CENTRE[-6], CENTRE[-1])                     # 은행로 heading into the crossing (west-north-west)
CROSS_DIR = P115.P114.unit(CROSSWALKS[2][3], CROSSWALKS[1][3])       # north-north-east


def yaw(d):
    return round(math.degrees(math.atan2(d[0], d[1])) % 360, 3)


def evidence(note):
    return dict(state='observed', appearanceConfirmed=True, ruleConfirmed=False, checkedAt='2026-12-01', month='2026-06',
                url='https://map.kakao.com/?panoid=1211611996&pan=301.2&zoom=0&map_type=TYPE_MAP&map_attribute=ROADVIEW&urlX=455135.0&urlY=1096509.0',
                note=note)


def station_of(p):
    return R.station(CENTRE, p)


def signal_program():
    groups, stages = [], []
    arms = [('0:1', 0, 1, '은행로', (-1, 1), 24), ('1:1', 1, 1, '북행', (0,), 22), ('1:-1', 1, -1, '남행', (0,), 22)]
    for key, axis, sign, name, turns, green in arms:
        ids = []
        for t in turns:
            gid = f'{R4}:{key}:vehicle:{t}'; ids.append(gid)
            groups.append(dict(id=gid, name=name, crosswalkId='', pedestrian=False, axis=axis, sign=sign, turn=t, laneIds=[]))
        if key == '1:-1':   # both cross-road directions in one stage
            stages[-1]['groups'] += ids; stages[-1]['name'] = '교차로 남북'
        else:
            stages.append(dict(name=name, green=float(green), yellow=3.0, clearance=2.0, groups=ids))
    walks = []
    for key, axis, sign, *_r in CROSSWALKS:
        gid = f'{R4}:{key}:walk'; walks.append(gid)
        groups.append(dict(id=gid, name='보행', crosswalkId=f'{R4}:{key}:zebra', pedestrian=True, axis=axis, sign=sign, turn=0, laneIds=[]))
    stages.append(dict(name='보행', green=20.0, yellow=0.0, clearance=2.0, groups=walks))
    return dict(junctionId=R4, groups=groups, stages=stages)


def build():
    assert E.DOC['revision'] == 115, E.DOC['revision']
    P = R.JunctionPatch([], 115, 116)
    L = E.length(CENTRE)
    P.strip(STRIP, CENTRE[::3] + [CENTRE[-1]], ROAD_W, P115.STYLE_ROAD)
    # stations along the centre line
    s_x2 = station_of(at(X2_END, 2.0))
    n_line = [(q['x'], q['z']) for q in E.LANES[N_SW]['points']]
    t_pt = min(E.resample(n_line, .25), key=lambda q: min(I_seg(q, a, b) for a, b in zip(CENTRE, CENTRE[1:])))
    s_t = station_of(t_pt)
    s_j4 = station_of(J4) - J4_STOP
    lanes = {k: E.resample(R.offset_line(CENTRE, o), .5) for k, o in enumerate(OFFS, 1)}

    def piece(k, s0, s1):
        full = lanes[k]
        return R.cut(full, R.station(full, E.at(CENTRE, s0)[0]), R.station(full, E.at(CENTRE, s1)[0]))

    def lane(key, pts_, rule, prev=(), next=()):
        item = P.lane(f'review:r116:{key}', pts_, P115.STYLE_LANE, SOURCE, width=LANE_W, prev=prev, next=next, road_name=P115.NAME)
        item['ruleId'] = rule
        return item['id']
    ids = {}
    for k in (1, 2, 3):
        d = lane(f'{k}:d', piece(k, s_t + T_HALF, s_j4), R4)
        c = lane(f'{k}:c', piece(k, s_t - T_HALF, s_t + T_HALF), R3, next=[d])
        b = lane(f'{k}:b', piece(k, s_x2, s_t - T_HALF), R3, next=[c])
        first = piece(k, 0.0, s_x2)
        end = [(q['x'], q['z']) for q in E.LANES[f'review:r115:blvd:{k}:c']['points']][-1]
        d0 = (end[0] - first[0][0], end[1] - first[0][1]); run = 0.0; out = []
        for i, q in enumerate(first):   # start exactly on the r115 lane end, the offset fading over 10 m
            if i:
                run += math.dist(first[i - 1], q)
            w = max(0.0, 1 - run / 10.0)
            out.append((q[0] + d0[0] * w, q[1] + d0[1] * w))
        a = lane(f'{k}:a', out, R2, prev=[f'review:r115:blvd:{k}:c'], next=[b])
        ids[k] = (a, b, c, d)
    P.disable(['review:r115:turn:x2-left-2'], closure=False)
    # the road from the north: cut back to the north kerb
    # the road from the north. Its lanes already brush a sidewalk piece and the building corner further up; changed
    # lanes are checked against both, so: the south-west-bound lane keeps a prefix of its points at 2.8 m,
    # ending at the last point outside the kerb band and before sidewalk:generated:1103; the north-east-bound
    # lane is retired and replaced from the kerb on by a 2.8 m lane along the same points (3.0 m and less clear both)
    dist = lambda q: min(I_seg(q, a, b) for a, b in zip(CENTRE, CENTRE[1:]))
    sw = [(q['x'], q['z']) for q in E.LANES[N_SW]['points']]
    keep = []
    for q in sw:
        if dist(q) < KERB + 2.0:
            break
        keep.append(q)
    P.set_points(N_SW, keep, 2.8)   # 3.5 m runs over the sidewalk strip along it (sidewalk:generated:1092..1102)
    ne = [(q['x'], q['z']) for q in E.LANES[N_NE]['points']]
    dense = E.resample(ne, .25)
    k0 = next(i for i, q in enumerate(dense) if dist(q) >= KERB + 2.0)
    s0 = E.length(dense[:k0 + 1])
    start = E.at(ne, s0)[0]; run = 0.0; tail = [start]
    for a_, b_ in zip(ne, ne[1:]):
        run += math.dist(a_, b_)
        if run > s0 + .3:
            tail.append(b_)
    P.disable([N_NE], closure=False)
    north_ne = P.add('review:r116:north:ne', N_NE, tail, 2.8, E.LANES[N_NE]['number'], next=E.LANES[N_NE]['next'], polish=False)['id']
    # the crossing: cut the cross road
    ssw_in, ssw_mid, ssw_out = P.cross_existing(C_SSW, J4, CROSS_HALF, 'r116-x4', R4)
    nne_in, nne_mid, nne_out = P.cross_existing(C_NNE, J4, CROSS_HALF, 'r116-x4', R4)
    P.attr(ssw_in, rule_id=R4); P.attr(nne_in, rule_id=R4)
    turns = [('t-north-in', N_SW, ids[3][2], 1, R3), ('t-north-out', ids[3][1], north_ne, 1, R3),
             ('x4-left-1', ids[1][3], ssw_out, -1, R4), ('x4-left-2', ids[2][3], ssw_out, -1, R4),
             ('x4-right', ids[3][3], nne_out, 1, R4)]
    for name, src, dst, t, rule in turns:
        P.turn(f'review:r116:turn:{name}', src, dst, P115.P114.EW_EB, rule, t, source=SOURCE)
    # junction markers (heading = 은행로; bit 1 = 은행로 traffic; 4 / 8 = north-east- / south-west-bound side traffic)
    src = next(f['id'] for f in E.DOC['facilities'] if f['kind'] == 'midblockControl')
    th = P115.P114.unit(E.at(CENTRE, s_t - 3)[0], E.at(CENTRE, s_t + 3)[0])
    tc = E.at(CENTRE, s_t)[0]
    P.addFacilities.append(dict(id=f'{R3}:junction', copyOf=src, type='검토 교차로', junctionId=R3, text='', axis=1 | 8,
                                x=round(tc[0], 3), z=round(tc[1], 3), yaw=yaw(th), width=ROAD_W, length=8.0,
                                evidence=evidence('은행로 north-side T with the road from the north (aerial); unsignalised with a stop line '
                                                  'is a game estimate.')))
    P.addFacilities.append(dict(id=f'{R4}:junction', copyOf=src, type='검토 교차로', junctionId=R4, text='신호', axis=1 | 4 | 8,
                                x=J4[0], z=J4[1], yaw=yaw(HEAD_J4), width=11.0, length=9.0,
                                evidence=evidence('School-zone crossing of 은행로 and the north-north-east road: signal heads in the '
                                                  'roadview, yellow crosswalks on every arm (aerial). Signal timing is a game estimate.')))
    for key, axis, sign, c, y, w in CROSSWALKS:
        P.addFacilities.append(dict(id=f'{R4}:{key}:zebra', copyOf=YELLOW, junctionId=R4, axis=axis, sign=sign, text='', x=c[0], z=c[1],
                                    yaw=yaw(HEAD_J4) if y is None else yaw(CROSS_DIR), width=w, length=4.0,
                                    evidence=evidence('Yellow school-zone crosswalk, centre read off the aerial.')))
    (wc, ww) = WEST_CROSSWALK
    P.addFacilities.append(dict(id='review:r116:J1135_14285:west:crosswalk', copyOf=YELLOW, x=wc[0], z=wc[1], yaw=yaw(HEAD_J4),
                                width=ww, length=4.0))
    cut = []
    for a, b in zip(CENTRE[::4], CENTRE[4::4] + [CENTRE[-1]]):
        cut += P.clip_sidewalks(a, b, ROAD_W / 2 + .2, f'r116-{len(cut)}')
    for k, (name, *_r) in enumerate(turns):
        path = E.resample(P.pts(f'review:r116:turn:{name}'), 2.0)
        for i, (a, b) in enumerate(zip(path, path[1:])):
            cut += P.clip_sidewalks(a, b, 1.7, f'r116t{k}-{i}')
    P.cut = sorted(set(cut))
    P.signals = [signal_program()]
    P.stations = dict(x2=round(s_x2, 1), t=round(s_t, 1), j4=round(s_j4, 1), length=round(L, 1))
    return P


def I_seg(p, a, b):
    dx, dz = b[0] - a[0], b[1] - a[1]; L2 = dx * dx + dz * dz
    t = 0 if L2 == 0 else max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dz) / L2))
    return math.dist(p, (a[0] + t * dx, a[1] + t * dz))


if __name__ == '__main__':
    P = build()
    r = P.result(); r['addSignals'] = P.signals
    OUT.write_text(json.dumps(r, ensure_ascii=False, indent=1), encoding='utf-8')
    print(OUT, P.stations, {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'cut', len(P.cut), 'off', len(P.disableObjects))
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r116.jpg', (165, 1395), 140, 'r116 은행로 west')
        P.check(out / 'r116-t.jpg', (178, 1398), 40, 'r116 T')
        P.check(out / 'r116-x4.jpg', J4, 45, 'r116 crossing')
