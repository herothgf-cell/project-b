"""J048 north-west to south-east road: longer taper into the r98 re-centring (map r98 -> r99, 2026-11-29).
See tools/map_review_r98_plan.py and tools/map_geometry_edit.py (Edit with sections).

The r98 Edit reached its full cross-section 10 m after its taper start (s 8 -> 18), which put a visible S-bend
into the yellow centre line and a kink into the north-east sidewalk near the J3063 school-zone crossing. The
aerial centre drifts only about 0.5 m over that stretch, so the change is spread over 20 m (s -2 -> 18) instead.
This Edit maps the r98 positions onto the 20 m taper: at each station (every metre) each r98 control maps its
r98 offset to the offset the 20 m taper gives, so the result equals r98's cross-section with the longer taper.
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r99_plan.py [--check <dir>]
Output: config/maps/review/r99-j048-taper.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402
import map_road_add as R  # noqa: E402
from map_review_r98_plan import REF, CTRL  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r99-j048-taper.json'
FULL, OLD_TAPER, NEW_TAPER = 18.0, 10.0, 20.0


def factor(s, taper):
    return G.smooth(1 - (FULL - s) / taper) if s < FULL else 1.0


SECTIONS = []
for k in range(int(NEW_TAPER) + 1):
    s = FULL - NEW_TAPER + k
    f, g = (max(0.0, factor(s, OLD_TAPER)) if s > FULL - OLD_TAPER else 0.0), (factor(s, NEW_TAPER) if s > FULL - NEW_TAPER else 0.0)
    SECTIONS.append((s, [(t0 + f * (t1 - t0), t0 + g * (t1 - t0)) for t0, t1 in CTRL]))
EDIT = G.Edit(REF, s0=FULL - NEW_TAPER, s1=FULL, controls=SECTIONS, taper=(.1, .1), fade=1.0, min_lane=3.0)


def build():
    assert E.DOC['revision'] == 98, E.DOC['revision']
    return R.RoadPatch([EDIT], 98, 99)


if __name__ == '__main__':
    P = build()
    r = P.write(OUT)
    print(OUT, {k: len(v) for k, v in r.items() if isinstance(v, list) and v})
    if '--check' in sys.argv:
        out = Path(sys.argv[sys.argv.index('--check') + 1]); out.mkdir(parents=True, exist_ok=True)
        P.check(out / 'j048-taper.jpg', (318, 1330), 40, 'r99 J048 taper')
