"""J059-4: Suin-ro bus stop marking at J6478 (map r120 -> r121, 2026-12-02). See tools/map_lane_edit.py.

The aerial shows the bus stop on the south edge of east-bound Suin-ro at x about 593-604, between the white edge line
(lateral +2.0 m from (600, 410); the r120-retired lane 4 ran on it) and the stopping lane (+6 m). The card asks for a
yellow bus-stop marking (zigzag / BUS). Drawn with existing paint kinds:
- a yellow zigzag along the stop's road-side boundary (x 591-606): "검토 황색 빗금" strokes (copy of the r49 J6478 median
  hatch stroke, 0.22 m), alternating 0.5 m either side of the +2.0 m line every 1.5 m;
- "BUS" road text in the middle of the stop (copy of the r56 school-zone text, its text set with the editor's new
  setText; RoadSurfaceMarks now draws road text containing BUS / 버스 yellow, like 보호).
Usage: PYTHONPATH=artifacts/py314-deps python tools/map_review_r121_plan.py
Output: config/maps/review/r121-j059-bus-stop.json (MapReviewGeometryEdit.ApplyFromCommandLine)
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import map_geometry_edit as G  # noqa: E402
import map_lane_edit as E  # noqa: E402

OUT = G.ROOT / 'config/maps/review/r121-j059-bus-stop.json'
C = (600.0, 410.0)
HEAD = (0.973, -0.233)                     # east-bound Suin-ro
RIGHT = (HEAD[1], -HEAD[0])                # south
HATCH = 'r49:suinro:J6478:median:hatch:0'
TEXT = 'review:r56:J018:line:274'


def at(u, v):
    return (C[0] + HEAD[0] * u + RIGHT[0] * v, C[1] + HEAD[1] * u + RIGHT[1] * v)


def yaw(d):
    return round(math.degrees(math.atan2(d[0], d[1])) % 360, 3)


def build():
    assert E.DOC['revision'] == 120, E.DOC['revision']
    P = E.LanePatch([], 120, 121)
    us = [-9.0 + 1.5 * k for k in range(11)]               # x about 591 .. 606
    vs = [2.0 + (.5 if k % 2 else -.5) for k in range(len(us))]
    for k, (u0, u1, v0, v1) in enumerate(zip(us, us[1:], vs, vs[1:])):
        a, b = at(u0, v0), at(u1, v1)
        m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); d = (b[0] - a[0], b[1] - a[1]); L = math.hypot(*d)
        P.addFacilities.append(dict(id=f'review:r121:J059:bus:zigzag:{k}', copyOf=HATCH, x=round(m[0], 3), z=round(m[1], 3),
                                    yaw=yaw(d), width=.22, length=round(L + .05, 3)))
    c = at(-1.5, 4.0)
    P.addFacilities.append(dict(id='review:r121:J059:bus:text', copyOf=TEXT, x=round(c[0], 3), z=round(c[1], 3), yaw=yaw(HEAD),
                                width=2.6, length=1.6, setText=True, text='BUS'))
    return P


if __name__ == '__main__':
    r = build().write(OUT)
    print(OUT, len(r['addFacilities']))
