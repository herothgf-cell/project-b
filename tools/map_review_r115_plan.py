"""은행로 one-way north-west boulevard from the r114 Daeeun-ro junction to 은행로173번길 (map r114 -> r115, 2026-12-01).
See tools/map_road_add.py (JunctionPatch) and tools/map_review_r114_plan.py.

West downtown, second part (J048-1, user request "북서 대로 이어서"). North of the r114 junction the aerial has a
boulevard running north-west between the building rows (the game has grass there). Kakao roadview (2026-06, panoramas
1211611970 / 1211611964 / 1211611976, looking north-west) shows it is one-way north-west-bound like the r84 은행로 part:
double yellow along the left (south-west) kerb, three white dashed lanes, "30" school-zone text for north-west-bound
drivers. Kerb to kerb it is about 11.6 m (lateral -3.3..+8.3 m from the r114 junction centre line).
- a 12 m road strip and three 3.4 m north-west-bound lanes (lane centres -1.3 / 2.3 / 5.9 m) from the r114 junction's
  north crosswalk to 은행로173번길 (about 125 m out);
- r114 junction (review:r114:J3077_12576): the north arm is an exit. East-bound Daeeun-ro turns left, west-bound turns
  right and the south arm goes straight on into it; its signal program is replaced by one with those movements; the
  north arm gets an unbound white crosswalk on the aerial stripes (no approach there, the road is one-way);
- 66 m out the two-lane road of J048 crosses (roadview: stop line and crosswalk, no signal heads): an unsignalised
  reviewed T junction. J048-2: east of the boulevard that road ran between buildings where the aerial has only a narrow
  alley, so its east lanes (to / from J3063_13458) and their connectors are retired. The boulevard turns left into the
  west part and the north-east-bound west part turns left into the boulevard;
- 125 m out the boulevard meets 은행로173번길 (yellow school-zone crosswalks, no signal heads at this crossing): an
  unsignalised reviewed junction where the boulevard turns left and right for now. Its north-west continuation to the
  (170, 1405) junction is the next part; the middle lane turns left until then;
- sidewalk pieces across the new road and the turns are cut back.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r115_plan.py [--check <dir>]
Output: config/maps/review/r115-eungye-ro-boulevard.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
import map_review_r114_plan as P114  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r115-eungye-ro-boulevard.json'
J0 = (307.67, 1257.88)                             # r114 junction centre (P114.J0 drifts once r114 shortened its lanes)
HEAD = P114.unit((0, 0), (-0.646, 0.763))           # north-west, along the boulevard
RIGHT = (HEAD[1], -HEAD[0])                           # north-east
LANES = (-1.3, 2.3, 5.9)                              # lane centres right of the J0 line (1 = left)
CENTRE_OFF, ROAD_W, LANE_W = 2.3, 12.0, 3.4
U_START, U_END = 23.0, 117.0                          # after the r114 north crosswalk; before 은행로173번길
X1, X1_BOX = 66.0, 6.5                                # J048 cross road: crossing station, boulevard box half-length
X2 = 125.0                                            # 은행로173번길
CROSS_HALF = 7.0                                      # cross-road box half-length (boulevard half width + 1 m)
STRIP, STYLE_ROAD = 'road:review:r115:eungye-ro-nw', 'road:37612022:A0020000:1200:0'
SOURCE = STRIP[len('road:'):]
NAME = '은행로'
STYLE_LANE = P114.R80_NB
R1, R2 = 'review:r115:J2650_13090', 'review:r115:J2285_13542'
X1_NE, X1_SW = 'local:2280:12741:3009:13392', 'local:2989:13414:2260:12764'      # J048 cross road
X2_NE, X2_SW = 'local:1927:13115:2569:13829', 'local:2535:13859:1893:13144'      # 은행로173번길
CROSSWALK_SRC = 'review:r64:J046:crosswalk:005'
NORTH_CROSSWALK_U = 18.7                              # r114 north arm stripes (u 15..22.5)


def at(u, v):
    return (J0[0] + HEAD[0] * u + RIGHT[0] * v, J0[1] + HEAD[1] * u + RIGHT[1] * v)


def line(v, u0, u1):
    n = max(2, int(abs(u1 - u0)) + 1)
    return [at(u0 + (u1 - u0) * k / (n - 1), v) for k in range(n)]


def evidence(note):
    return dict(state='observed', appearanceConfirmed=True, ruleConfirmed=False, checkedAt='2026-12-01', month='2026-06',
                url='https://map.kakao.com/?panoid=1211611964&pan=319.7&zoom=0&map_type=TYPE_MAP&map_attribute=ROADVIEW&urlX=455436.0&urlY=1096250.0',
                note=note)


def marker(P, rule, u, note):
    """unsignalised reviewed junction: heading = the boulevard. Approach bits are travel directions into it:
    1 = north-west-bound boulevard, 4 / 8 = the cross road (north-east / south-west-bound)."""
    src = next(f['id'] for f in E.DOC['facilities'] if f['kind'] == 'midblockControl')
    c = at(u, CENTRE_OFF)
    P.addFacilities.append(dict(id=f'{rule}:junction', copyOf=src, type='검토 교차로', junctionId=rule, text='', axis=1 | 4 | 8,
                                x=round(c[0], 3), z=round(c[1], 3), yaw=round(math.degrees(math.atan2(HEAD[0], HEAD[1])) % 360, 3),
                                width=ROAD_W, length=9.0, evidence=evidence(note)))
    return c


def signal_program():
    """r114 program with the north arm's movements: west-bound right, east-bound left, south arm straight"""
    prog = P114.signal_program()
    extra = {'1:1': 1, '1:-1': -1, '0:-1': 0}
    for key, t in extra.items():
        g0 = next(g for g in prog['groups'] if g['id'].startswith(f'{P114.RULE}:{key}:vehicle:'))
        gid = f'{P114.RULE}:{key}:vehicle:{t}'
        prog['groups'].append(dict(g0, id=gid, turn=t))
        next(s for s in prog['stages'] if g0['id'] in s['groups'])['groups'].append(gid)
    return prog


def build():
    assert E.DOC['revision'] == 114, E.DOC['revision']
    P = R.JunctionPatch([], 114, 115)
    P.strip(STRIP, line(CENTRE_OFF, 10.0, X2 + 4.0), ROAD_W, STYLE_ROAD)

    def lane(key, pts_, rule, prev=(), next=()):
        item = P.lane(f'review:r115:{key}', pts_, STYLE_LANE, SOURCE, width=LANE_W, prev=prev, next=next, road_name=NAME)
        item['ruleId'] = rule
        return item['id']
    # boulevard pieces: a = to the J048 cross road, b = across it, c = to 은행로173번길
    pieces = {}
    for k, v in enumerate(LANES, 1):
        c = lane(f'blvd:{k}:c', line(v, X1 + X1_BOX, U_END), R2)
        b = lane(f'blvd:{k}:b', line(v, X1 - X1_BOX, X1 + X1_BOX), R1, next=[c])
        a = lane(f'blvd:{k}:a', line(v, U_START, X1 - X1_BOX), R1, next=[b])
        pieces[k] = (a, b, c)
    # cross roads: approach / through / exit around each crossing
    x1c, x2c = at(X1, CENTRE_OFF), at(X2, CENTRE_OFF)
    ne1_in, ne1_mid, ne1_out = P.cross_existing(X1_NE, x1c, CROSS_HALF, 'r115-x1', R1)
    sw1_in, sw1_mid, sw1_out = P.cross_existing(X1_SW, x1c, CROSS_HALF, 'r115-x1', R1)
    ne2_in, ne2_mid, ne2_out = P.cross_existing(X2_NE, x2c, CROSS_HALF, 'r115-x2', R2)
    sw2_in, sw2_mid, sw2_out = P.cross_existing(X2_SW, x2c, CROSS_HALF, 'r115-x2', R2)
    for l in (ne1_in, sw1_in, ne2_in, sw2_in):
        P.attr(l, rule_id=R1 if l in (ne1_in, sw1_in) else R2)
    turns = [  # (name, from, to, turn, rule)
        # r114 junction north arm (exit only)
        ('j0-eb-north', P114.EB[0], pieces[1][0], -1, P114.RULE), ('j0-wb-north', P114.WB_OUT[0], pieces[3][0], 1, P114.RULE),
        ('j0-south-north-1', 'review:r114:nb:inner', pieces[2][0], 0, P114.RULE),
        ('j0-south-north-2', 'review:r114:nb:outer', pieces[3][0], 0, P114.RULE),
        # J048 cross road
        ('x1-left', pieces[1][0], sw1_out, -1, R1), ('x1-ne-in', ne1_in, pieces[1][2], -1, R1),
        # 은행로173번길 (the boulevard's north-west continuation comes next)
        ('x2-left-1', pieces[1][2], sw2_out, -1, R2), ('x2-left-2', pieces[2][2], sw2_out, -1, R2),
        ('x2-right', pieces[3][2], ne2_out, 1, R2)]
    # J048-2: east of the boulevard the cross road runs between buildings where the aerial has only a narrow alley;
    # its two lanes to / from J3063_13458 (and the connectors on them) are retired, the crossing becomes a T
    joins = list(E.LANES[X1_NE]['next']) + [l['id'] for l in E.DOC['lanes'] if not l.get('disabled') and X1_SW in l.get('next', [])]
    P.disable([ne1_mid, ne1_out, sw1_in, sw1_mid] + joins, closure=False)   # through pieces lead only east / come only from the east
    P.retired = joins
    for name, src, dst, t, rule in turns:
        P.turn(f'review:r115:turn:{name}', src, dst, P114.EW_EB, rule, t, source=SOURCE)
    marker(P, R1, X1, 'J048-1: one-way boulevard crossing the J048 two-lane road; roadview shows a stop line and a crosswalk, '
           'no signal heads. Unsignalised with stop lines is a game estimate.')
    marker(P, R2, X2, 'J048-1: one-way boulevard at 은행로173번길; roadview shows yellow school-zone crosswalks and no signal heads '
           'at this crossing. Its north-west continuation is the next map part.')
    # r114 north arm crosswalk (unbound: the arm has no approach)
    c = at(NORTH_CROSSWALK_U, CENTRE_OFF)
    P.addFacilities.append(dict(id='review:r115:J3077_12576:north:crosswalk', copyOf=CROSSWALK_SRC, x=round(c[0], 3), z=round(c[1], 3),
                                yaw=round(math.degrees(math.atan2(HEAD[0], HEAD[1])) % 360, 3), width=ROAD_W, length=4.0))
    # sidewalks across the strip and under the turns
    cut = P.clip_sidewalks(at(10.0, CENTRE_OFF), at(X2 + 4.0, CENTRE_OFF), ROAD_W / 2 + .2, 'r115')
    for k, (name, *_r) in enumerate(turns):
        path = E.resample(P.pts(f'review:r115:turn:{name}'), 2.0)
        for i, (a, b) in enumerate(zip(path, path[1:])):
            cut += P.clip_sidewalks(a, b, 1.7, f'r115t{k}-{i}')
    # two 2 x 3 m pieces along the J048 cross road east of the boulevard, reshaped by the turn cut, touch its lanes;
    # the aerial has buildings and the J048-2 alley there
    for o in ('sidewalk:generated:984', 'sidewalk:generated:985'):
        if o not in P.disableObjects:
            P.disableObjects.append(o); P.objects.pop(o, None)
    P.cut = sorted(set(cut))
    P.set_signals = [signal_program()]
    return P


if __name__ == '__main__':
    P = build()
    r = P.result(); r['setSignals'] = P.set_signals
    OUT.write_text(json.dumps(r, ensure_ascii=False, indent=1), encoding='utf-8')
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list)}, 'cut', len(P.cut), 'off', len(P.disableObjects))
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'r115.jpg', at(70, 2), 150, 'r115 J048-1')
        P.check(out / 'r115-x1.jpg', at(X1, 2), 40, 'r115 J048 cross road')
        P.check(out / 'r115-x2.jpg', at(X2, 2), 40, 'r115 은행로173번길')
        P.check(out / 'r115-j0.jpg', J0, 50, 'r115 r114 north arm')
