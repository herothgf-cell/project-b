"""Daeeun-ro junction and the road from it south to the r80 road (map r113 -> r114, 2026-12-01).
See tools/map_road_add.py (JunctionPatch) and tools/map_review_r80_plan.py.

West downtown, first part (J006-2, user choice "서쪽 도심부터"). The aerial has a signalised four-way junction on
Daeeun-ro about 55 m west of J3516_12881 (crosswalks on all four arms). Its south arm is a two-way road (13.2 m between
kerbs, two lanes each way, lane lines 3.3 m apart) running south-south-east to the north end of the r80 road
(은행로 남북길, T junction J3395_12007 with the 은행로149번길 east-west road); its north arm is the north-west boulevard
of J048-1 (next part). The game has neither arm: Daeeun-ro runs straight through and the r80 road ends at the T.
- Daeeun-ro: both directions' lanes are cut 7.5 m either side of the junction centre into approach / through / exit
  pieces (approach and through on the new rule); the four lane changes that end inside the junction are retired;
- the south arm: a 13.5 m road strip and four 3.3 m lanes (1.65 / 4.95 m either side of the centre line read off the
  aerial), from the Daeeun-ro carriageway edge to the T;
- the new junction: a reviewed signalised junction marker (south arm and both Daeeun-ro arms for now; the north arm
  comes with the boulevard) with a T signal program (added through the patch's addSignals), turns: south arm left / right into Daeeun-ro, Daeeun-ro right (eastbound outer lane) and
  left (westbound inner lane) into the south arm;
- the T (J3395_12007): r80 northbound goes straight on into the south arm's outer lane, the east-west road's eastbound
  lane turns left into its inner lane; the south arm's inner southbound lane goes straight on into r80 and its outer
  lane turns right into the westbound east-west road; the r80 T turns stay;
- sidewalk pieces across the new road are cut back.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r114_plan.py [--check <dir>]
Output: config/maps/review/r114-daeeun-junction.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r114-daeeun-junction.json'
T_END = (340.0, 1201.0)            # r80 centre line end (J3395_12007 T)
LINK_AT = (307.2, 1258.7)          # aerial centre line of the south arm near Daeeun-ro
EB = ['local:2721:12299:3399:12760:part:1', 'local:2721:12299:3399:12760:part:2']   # Daeeun-ro east-bound inner
EB_OUT = ['local:2757:12242:3437:12704:part:1', 'local:2757:12242:3437:12704:part:2']  # east-bound outer
WB = ['local:3361:12816:2684:12355:part:1', 'local:3361:12816:2684:12355:part:2']   # west-bound inner
WB_OUT = ['local:3323:12871:2647:12412:part:1', 'local:3323:12871:2647:12412:part:2']  # west-bound outer
CHANGES = ['change:local:2721:12299:3399:12760:local:2757:12242:3437:12704', 'change:local:2757:12242:3437:12704:local:2721:12299:3399:12760',
           'change:local:3361:12816:2684:12355:local:3323:12871:2647:12412', 'change:local:3323:12871:2647:12412:local:3361:12816:2684:12355']
R80_NB, R80_SB = 'review:r80:nb:north', 'review:r80:sb:north'
EW_EB, EW_WB = 'local:2920:11757:3386:11981', 'local:3369:12015:2904:11791'
STRIP, STYLE_ROAD, STYLE_LANE = 'road:review:r114:daeeun-south', 'road:37612022:A0020000:1200:0', R80_NB
SOURCE = STRIP[len('road:'):]
RULE, T_RULE = 'review:r114:J3077_12576', 'J3395_12007'
HALF_MAIN = 18.0     # approaches end here along Daeeun-ro: stop line before the crosswalks (13-15 m from the centre)
LINK_START = 21.0    # south-arm lanes start / end this far from the junction centre (before its crosswalk at 17 m)
T_GAP = 8.0          # and this far before the T centre
OFFS = {'nb1': -1.65, 'nb2': -4.95, 'sb1': 1.65, 'sb2': 4.95}   # right of the south-going centre line
LANE_W, ROAD_W = 3.3, 13.5
NAME = '은행로 남북길'
ZEBRA = 'reviewed:Y05:44:0:1:zebra'
# (group key, axis, sign, centre, yaw = road heading, width): east arm (west-bound traffic), west arm, south arm
# the east and west ones replace the r57 mid-block crossings at the same stripes (their aerial position, angle, width)
CROSSWALKS = [('1:1', 1, 1, (317.512, 1264.663), 42.965, 25.84), ('1:-1', 1, -1, (294.577, 1248.952), 55.714, 25.35),
              ('0:-1', 0, -1, (315.5, 1243.5), 150.0, 14.0)]
R57_CROSSWALKS = ['review:r57:J006:crosswalk:165-770', 'review:r57:J005:crosswalk:870-260']


def unit(a, b):
    d = (b[0] - a[0], b[1] - a[1]); L = math.hypot(*d); return (d[0] / L, d[1] / L)


def pts(i):
    return [(q['x'], q['z']) for q in E.LANES[i]['points']]


def intersect(p, d, q, e):
    den = d[0] * e[1] - d[1] * e[0]
    t = ((q[0] - p[0]) * e[1] - (q[1] - p[1]) * e[0]) / den
    return (p[0] + d[0] * t, p[1] + d[1] * t)


DAE = unit(pts(EB_OUT[0])[0], pts(EB_OUT[1])[-1])   # east-north-east
# Daeeun-ro centre: midway between the inner east- and west-bound lanes
_e, _w = pts(EB[0])[-1], pts(WB[0])[-1]
DAE_MID = ((_e[0] + _w[0]) / 2, (_e[1] + _w[1]) / 2)
LINK = unit(LINK_AT, T_END)                          # south-south-east
J0 = intersect(DAE_MID, DAE, T_END, LINK)


def along_dae(p):
    return (p[0] - J0[0]) * DAE[0] + (p[1] - J0[1]) * DAE[1]


def cut_chain(P, chain, eastbound, tag):
    """approach / through / exit around the box: returns (approach, [through...], exit)"""
    lo, hi = (-HALF_MAIN, HALF_MAIN) if eastbound else (HALF_MAIN, -HALF_MAIN)   # entry and exit stations
    first, second = chain
    a = P.pts(first)
    s_in = R.station(a, min(a, key=lambda p: abs(along_dae(p) - lo)))
    s_in = s_in + (lo - along_dae(E.at(a, s_in)[0])) * (1 if eastbound else -1)
    through0 = P.split(first, s_in, f'r114-{tag}-through')
    b = P.pts(second)
    s_out = R.station(b, min(b, key=lambda p: abs(along_dae(p) - hi)))
    s_out = s_out + (hi - along_dae(E.at(b, s_out)[0])) * (1 if eastbound else -1)
    if s_out > E.length(b) - 1.0:   # the piece ends inside the box (a fork): its first successor is the exit
        exit_ = E.LANES[second]['next'][0]
    else:
        exit_ = P.split(second, s_out, f'r114-{tag}-exit')
    for lane in (first, through0, second):
        P.attr(lane, rule_id=RULE)
    return first, [through0, second], exit_


def build():
    assert E.DOC['revision'] == 113, E.DOC['revision']
    P = R.JunctionPatch([], 113, 114)
    P.disable(CHANGES, closure=False)
    eb_in, eb_mid, eb_exit = cut_chain(P, EB, True, 'eb')
    ebo_in, ebo_mid, ebo_exit = cut_chain(P, EB_OUT, True, 'ebo')
    wb_in, wb_mid, wb_exit = cut_chain(P, WB, False, 'wb')
    wbo_in, wbo_mid, wbo_exit = cut_chain(P, WB_OUT, False, 'wbo')
    # south arm
    length = math.dist(J0, T_END)
    right = (LINK[1], -LINK[0])

    def line(off, s0, s1):
        n = max(2, int(abs(s1 - s0)) + 1)
        return [(J0[0] + LINK[0] * s + right[0] * off, J0[1] + LINK[1] * s + right[1] * off)
                for s in (s0 + (s1 - s0) * k / (n - 1) for k in range(n))]
    P.strip(STRIP, line(0, 9.0, length), ROAD_W, STYLE_ROAD)

    def lane(key, pts_, rule, prev=(), next=()):
        item = P.lane(f'review:r114:{key}', pts_, STYLE_LANE, SOURCE, width=LANE_W, prev=prev, next=next, road_name=NAME)
        item['ruleId'] = rule
        return item['id']
    nb1 = lane('nb:inner', line(OFFS['nb1'], length - T_GAP, LINK_START), RULE)
    nb2 = lane('nb:outer', line(OFFS['nb2'], length - T_GAP, LINK_START), RULE)
    sb1 = lane('sb:inner', line(OFFS['sb1'], LINK_START, length - T_GAP), T_RULE)
    sb2 = lane('sb:outer', line(OFFS['sb2'], LINK_START, length - T_GAP), T_RULE)
    turns = [  # (name, from, to, turn, rule)
        ('nb-west', nb1, wb_exit, -1, RULE), ('nb-east', nb2, ebo_exit, 1, RULE),
        ('eb-south', ebo_in, sb2, 1, RULE), ('wb-south', wb_in, sb1, -1, RULE),
        ('t-r80-north', R80_NB, nb2, 0, T_RULE), ('t-east-north', EW_EB, nb1, -1, T_RULE),
        ('t-south-r80', sb1, R80_SB, 0, T_RULE), ('t-south-west', sb2, EW_WB, 1, T_RULE)]
    for name, src, dst, t, rule in turns:
        P.turn(f'review:r114:turn:{name}', src, dst, EW_EB, rule, t, source=SOURCE)
    # junction marker: heading = towards the south arm. Approach bits are travel directions into the junction:
    # 2 = north-bound (from the south arm), 4 / 8 = Daeeun-ro; 1 (south-bound, from the north arm) comes later
    main_w = min(math.dist(p, q) for p in P.pts(ebo_mid[-1]) for q in P.pts(wbo_mid[-1])) + 3.5
    src = next(f['id'] for f in E.DOC['facilities'] if f['kind'] == 'midblockControl')
    P.addFacilities.append(dict(id=f'{RULE}:junction', copyOf=src, type='검토 교차로', junctionId=RULE, text='신호',
                                axis=2 | 4 | 8, x=round(J0[0], 3), z=round(J0[1], 3), yaw=round(math.degrees(math.atan2(LINK[0], LINK[1])) % 360, 3),
                                width=ROAD_W, length=round(main_w, 2),
                                evidence=dict(state='observed', appearanceConfirmed=True, ruleConfirmed=False, checkedAt='2026-12-01',
                                              month='', url='', note='J006-2: four-way junction and its south arm from the Kakao aerial '
                                              '(crosswalks on all arms, signal heads); the game signal timing is an estimate.')))
    cut = P.clip_sidewalks(line(0, 0, 0)[0], line(0, length - T_GAP + 2, length - T_GAP + 2)[0], ROAD_W / 2 + .2, 'r114')
    # corner pieces the turns sweep over (a turn is 3 m wide)
    for k, (name, *_rest) in enumerate(turns):
        path = E.resample(P.pts(f'review:r114:turn:{name}'), 2.0)
        for i, (a, b) in enumerate(zip(path, path[1:])):
            cut += P.clip_sidewalks(a, b, 1.7, f'r114t{k}-{i}')
    P.cut = sorted(set(cut))
    # crosswalks bound to the junction (aerial stripe centres); each pedestrian group points at its own
    for key, axis, sign, (x, z), yaw, width in CROSSWALKS:
        P.addFacilities.append(dict(id=f'{RULE}:{key}:zebra', copyOf=ZEBRA, junctionId=RULE, axis=axis, sign=sign, text='',
                                    x=x, z=z, yaw=round(yaw, 3), width=width, length=4.0,
                                    evidence=dict(state='observed', appearanceConfirmed=True, ruleConfirmed=False, checkedAt='2026-12-01',
                                                  month='', url='', note='J006-2: zebra centre read off the Kakao aerial.')))
    P.remove_mark(R57_CROSSWALKS)
    P.signals = [signal_program()]
    return P


def signal_program():
    """T junction program in the Y05:44 form. Axis 0 = the marker heading (south-south-east), axis 1 = its right
    (west-south-west); sign = travel direction along the axis: west-bound Daeeun-ro 1:+1, east-bound 1:-1,
    north-bound south arm 0:-1. Stage times are game estimates."""
    groups, stages = [], []
    arms = [('1:1', 1, 1, '대은로 서행', (0, -1), 26), ('1:-1', 1, -1, '대은로 동행', (0, 1), 26), ('0:-1', 0, -1, '남북길 북행', (-1, 1), 16)]
    for key, axis, sign, name, turns, green in arms:
        ids = []
        for t in turns:
            gid = f'{RULE}:{key}:vehicle:{t}'; ids.append(gid)
            groups.append(dict(id=gid, name=name, crosswalkId='', pedestrian=False, axis=axis, sign=sign, turn=t, laneIds=[]))
        stages.append(dict(name=name, green=float(green), yellow=3.0, clearance=2.0, groups=ids))
    walks = []
    for key, axis, sign, name, _t, _g in arms:
        gid = f'{RULE}:{key}:walk'; walks.append(gid)
        groups.append(dict(id=gid, name='보행 ' + name, crosswalkId=f'{RULE}:{key}:zebra', pedestrian=True, axis=axis, sign=sign, turn=0, laneIds=[]))
    stages.append(dict(name='보행', green=20.0, yellow=0.0, clearance=2.0, groups=walks))
    return dict(junctionId=RULE, groups=groups, stages=stages)


if __name__ == '__main__':
    P = build()
    r = P.result(); r['addSignals'] = P.signals
    OUT.write_text(__import__('json').dumps(r, ensure_ascii=False, indent=1), encoding='utf-8')
    print(OUT, 'J0', [round(v, 2) for v in J0], 'length', round(math.dist(J0, T_END), 1),
          {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'cut', P.cut, 'off', P.disableObjects)
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r114.jpg', (322, 1230), 90, 'r114 J006-2')
        P.check(out / 'r114-junction.jpg', J0, 40, 'r114 Daeeun-ro junction')
        P.check(out / 'r114-t.jpg', T_END, 30, 'r114 T')
