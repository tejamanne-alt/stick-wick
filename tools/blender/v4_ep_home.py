"""CHAPTER 7 · HOME: the hall, the book put away in the drawer under Elena's photo (StoryEpilogue 7.5).

    /home/user/.venv-blender/bin/python tools/blender/v4_ep_home.py      the report (the hand on the knob, the book, the front)

  ep_drawer   he looks up at her photo; looks down, steps in and pulls the drawer open by its knob; takes the book
              from inside his coat and looks at it; leans in and lays it in the drawer, his hand resting on it; his
              hand to the drawer's front, ready (the game holds the clip there for the drag); pushes it shut,
              stepping in; lets go, stands, and looks up at her again

THE FRAME: he stands at the origin facing +x. The drawer's front (closed) is F0 in front of him, open F0 - TRAVEL; its
knob (the middle of the front) Y to his left, at KNOB_Z. His LEFT hand does the work: the side the camera sees, Maya's
ribbon on its wrist. The game stands him there (EpiloguePlan.HallSpot, facing -x: build_epilogue_set.STAND is F0, Y)
and moves the drawer and the book by the clip's clock with this module's numbers (StoryEpilogue: EpDrawerOpen, the
book's frames): the drawer's travel is open(f); the book rides with his wrist, at BOOK - WRIST_LAY from it, from
BOOK_ON (out of his coat) to BOOK_OFF (laid in the drawer), then lies at BOOK in the drawer and goes in with it.

Every frame the hand touches something (the knob, the book, the front), the arm is solved onto it (the escape's arm
IK, on the frame's own body): the hand never slides over the knob, and the drawer moves with it."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (every clip module, the way the build loads them; this one with them)
    import v4_ep_home
    v4_ep_home.report()
    sys.exit(0)

import v4_clips as c4
import v4_escape as E
import v4_fin_warden as W
import v4_pose as vp
from v4_pose import P

# ================================================================ the cabinet, in his frame (build_epilogue_set.build_cabinet)
F0, TRAVEL, Y = 0.56, 0.28, 0.08          # the drawer's front (closed), how far it comes out, its middle to his left
FLOOR = 0.12                              # the hall's floor (world): the cabinet's numbers are world heights
KNOB_Z = 0.68 - FLOOR                     # the knob: on the front, its middle 1.5 cm proud of it
KNOB_OUT = 0.015
BOOK = Vector((F0 - TRAVEL + 0.14, Y, 0.631 - FLOOR + 0.0175))    # the book in the drawer (open): its middle, flat on the bottom
FRONT_Z = 0.585                           # where his palm meets the front to push it (its upper half)

# ================================================================ the beats (frames at 30 fps)
N = 430
LOOK_UP, ON_HER, LOOK_DOWN = 26, 70, 84   # up at her photo; still on her; down to the drawer
GRIP, OPEN = 104, 124                     # the hand closes on the knob; the drawer is open
COAT, OUT_, LOOKED = 146, 156, 216        # the hand inside his coat (the book in it); drawn out; looked at (Forty-one names.)
BOOK_ON, BOOK_OFF = 146, 238              # the book in his hand from, to (laid)
RESTED = 320                              # his hand on it till here (Somebody should remember them. It'll be me.)
READY, SHUT, SHUT_HOLD = 336, 356, 366    # the hand on the front (the game holds here for the drag); pushed shut
LET_GO, STOOD, UP_AGAIN = 378, 382, 402


def open_(f):
    """How far out the drawer is (0 shut, 1 open) at frame f: the game's EpDrawerOpen."""
    if f <= GRIP:
        return 0.0
    if f <= OPEN:
        return E.smooth((f - GRIP) / float(OPEN - GRIP))
    if f <= READY:
        return 1.0
    if f <= SHUT:
        return 1.0 - E.smooth((f - READY) / float(SHUT - READY))
    return 0.0


def front(f):
    return F0 - TRAVEL * open_(f)


def knob(f):
    return Vector((front(f) - KNOB_OUT, Y, KNOB_Z))


# ================================================================ the body
LOOSE = P(hx=0.0, hz=0.676, hips=180, spine=178, spine_mid=177, chest=176, neck=174, head=178,
          clL=(0, 0), clR=(0, 0), uaL=4, faL=12, haL=8, uaR=-4, faR=6, haR=2, fiL=55, fiR=55,
          fL=(0.12, 0), fR=(-0.04, 0))


def B(**kw):
    return P(LOOSE, **kw)


LEAN = dict(hz=0.655, spine=173, spine_mid=169, chest=165, neck=166)      # bending to the drawer, the knees soft
KEYS = [
    (0, LOOSE, "smooth"),
    (LOOK_UP, B(head=194, neck=182, chest=177), "smooth"),                                       # up, at her
    (ON_HER, B(head=192, neck=181, chest=178, hz=0.678), "smooth"),                              # a breath, still on her
    (LOOK_DOWN, B(head=160, neck=170, chest=174), "smooth"),                                     # down, to the drawer
    (GRIP, B(hx=0.075, **LEAN, head=158, fL=(0.24, 0), liftL=0.03, fR=(-0.04, 14)), "smooth"),  # a step in, bending to the knob
    (OPEN, B(hx=-0.015, hz=0.668, spine=177, spine_mid=175, chest=172, neck=170, head=156,
             fL=(0.12, 0), liftL=0.025, fR=(-0.04, 0)), "smooth"),                               # it comes; he comes back with it
    (COAT, B(hx=0.0, chest=174, neck=168, head=164, tw_chest=6, tw_spine_mid=3), "smooth"),      # the hand into his coat
    (OUT_, B(hx=0.005, chest=173, neck=166, head=154), "out"),                                   # the book out; he looks at it
    (186, B(hx=0.007, hz=0.673, chest=172, neck=165, head=151), "smooth"),                       # (Forty-one names.)
    (LOOKED, B(hx=0.008, hz=0.675, chest=172, neck=165, head=153), "smooth"),
    (BOOK_OFF, B(hx=0.05, **LEAN, head=156, fR=(-0.04, 10)), "smooth"),                         # leaning in, laying it down
    (280, B(hx=0.05, **dict(LEAN, hz=0.651), head=152, fR=(-0.04, 10)), "smooth"),               # his hand on it, a while
    (RESTED, B(hx=0.048, **dict(LEAN, hz=0.653), head=155, fR=(-0.04, 10)), "smooth"),
    (READY, B(hx=0.0, hz=0.666, spine=176, spine_mid=174, chest=171, neck=168, head=158), "smooth"),  # the hand on the front
    (SHUT, B(hx=0.1, **LEAN, head=160, fL=(0.25, 0), liftL=0.03, fR=(-0.04, 18)), "smooth"),     # pushed shut, stepping in
    (SHUT_HOLD, B(hx=0.1, **dict(LEAN, hz=0.652), head=162, fL=(0.25, 0), fR=(-0.04, 18)), "smooth"),
    (STOOD, B(hx=0.0, head=170, neck=172, fL=(0.12, 0), liftL=0.025), "smooth"),                 # lets go, stands
    (UP_AGAIN, B(head=193, neck=182, chest=177), "smooth"),                                      # and looks up at her
    (N, B(head=192, neck=181, chest=178), "smooth"),
]

# ================================================================ the left hand's path (wrist targets, his frame)
#   (frame, wrist | callable(f), pole, bend (the hand on the forearm), fingers, twist)
OUTSIDE = (-0.5, 0.85, -0.45)             # the elbow out to his left, back and down
TUCKED = (-0.3, 0.7, -0.8)
GRIP_AT = Vector((-0.075, 0.0, 0.035))    # the wrist from the knob, gripping it from above
PUSH_AT = Vector((-0.065, 0.05, 0.0))     # the wrist from the front's face, the palm flat on it beside the knob
WRIST_LAY = BOOK + Vector((-0.07, 0.0, 0.0495))   # the wrist laying the book (the palm on its top)


def _push(f):
    return Vector((front(f) + PUSH_AT.x, Y + PUSH_AT.y, FRONT_Z))


PATH = [
    (LOOK_DOWN - 4, None, OUTSIDE, 0.0, 55.0, 0.0),                               # (the keyed hanging arm: blending in)
    (GRIP - 10, lambda f: knob(GRIP) + Vector((-0.11, 0.0, 0.1)), OUTSIDE, 20.0, 40.0, -20.0),
    (GRIP, lambda f: knob(f) + GRIP_AT, OUTSIDE, 28.0, 105.0, -30.0),
    (OPEN, lambda f: knob(f) + GRIP_AT, OUTSIDE, 28.0, 105.0, -30.0),
    (OPEN + 8, lambda f: knob(OPEN) + Vector((-0.1, 0.0, 0.07)), OUTSIDE, 15.0, 45.0, -20.0),
    (COAT, Vector((0.145, -0.005, 0.9)), TUCKED, 46.0, 70.0, -70.0),             # inside his coat (the book in his hand)
    (OUT_, Vector((0.235, 0.085, 0.875)), OUTSIDE, 4.0, 85.0, -40.0),             # out, held up before his chest
    (LOOKED, Vector((0.245, 0.09, 0.862)), OUTSIDE, 2.0, 85.0, -40.0),
    (BOOK_OFF, WRIST_LAY, OUTSIDE, 14.0, 22.0, -10.0),                           # laid
    (RESTED, WRIST_LAY + Vector((0.004, 0.0, -0.002)), OUTSIDE, 14.0, 18.0, -10.0),  # resting on it
    (READY, lambda f: _push(f), OUTSIDE, 10.0, 15.0, -10.0),                     # on the front
    (SHUT, lambda f: _push(f), OUTSIDE, 10.0, 15.0, -10.0),
    (SHUT_HOLD, lambda f: _push(SHUT), OUTSIDE, 10.0, 15.0, -10.0),
    (LET_GO, lambda f: _push(SHUT) + Vector((-0.06, 0.0, 0.07)), OUTSIDE, 6.0, 40.0, -10.0),
    (LET_GO + 12, None, OUTSIDE, 0.0, 55.0, 0.0),                                 # (back to the keyed arm)
]
# frames where the wrist IS on the thing (the path follows it frame by frame, no easing between)
HOLDS = ((GRIP, OPEN), (BOOK_OFF, RESTED), (READY, SHUT_HOLD))


def _at(entry, f):
    w = entry[1]
    return w(f) if callable(w) else w


def _target(f, keyed):
    """(wrist, pole, bend, fingers, twist, weight) for the left hand at frame f; keyed: the body's own wrist there."""
    if f <= PATH[0][0] or f >= PATH[-1][0]:
        return None
    for a, b in HOLDS:
        if a <= f <= b:
            e = next(x for x in PATH if x[0] == a)
            return _at(e, f), e[2], e[3], e[4], e[5], 1.0
    for i in range(1, len(PATH)):
        e0, e1 = PATH[i - 1], PATH[i]
        if e0[0] <= f <= e1[0]:
            u = E.smooth((f - e0[0]) / float(e1[0] - e0[0]))
            p0 = keyed if e0[1] is None else _at(e0, e0[0])
            p1 = keyed if e1[1] is None else _at(e1, e1[0])
            wt = u if e0[1] is None else (1.0 - u if e1[1] is None else 1.0)
            pole = Vector(e0[2]).lerp(Vector(e1[2]), u)
            mix = lambda a, b: a + (b - a) * u  # noqa: E731
            return p0.lerp(p1, u), tuple(pole), mix(e0[3], e1[3]), mix(e0[4], e1[4]), mix(e0[5], e1[5]), wt
    return None


def _drawer():
    keys = [(f, vp.solve(p), e) for f, p, e in KEYS]
    body = [vp.solve(vp.sample(keys, f)) for f in range(N + 1)]
    out = []
    for f, p in enumerate(body):
        keyed = E.joint(E.final(p), "hand.L")
        t = _target(f, keyed)
        if t is None:
            out.append(p)
            continue
        wrist, pole, bend, fi, tw, wt = t
        q = E.arm_ik(dict(p), "L", tuple(wrist), pole)
        q["haL"] = q["faL"] + bend
        q["fiL"], q["twL"] = fi, tw
        out.append(W.blend_arm(p, q, "L", wt))
    out = W.springs(out)
    return [W.toe_guard(W.step_guard(E.final(p))) for p in out]


def _clip():
    spec = c4.clip(N, KEYS, note="the hall: her photo; the drawer pulled open; the book from his coat, looked at, laid in it; "
                                 "the drawer pushed shut (the game holds it for the drag); her photo again")
    spec["baked"] = _drawer()
    spec["view"] = (0.6, 0.85, 2.6)
    return spec


CLIPS = {"ep_drawer": _clip()}


def report():
    """Where the left wrist is against where it should be, on every frame it holds something."""
    fr = CLIPS["ep_drawer"]["baked"]
    worst = 0.0
    for a, b in HOLDS:
        for f in range(a, b + 1):
            want = _target(f, Vector())[0]
            got = E.joint(fr[f], "hand.L")
            d = (got - want).length
            worst = max(worst, d)
            if f in (a, (a + b) // 2, b):
                print(f"  f{f:3d}  open {open_(f):.2f}  wrist {tuple(round(v, 3) for v in got)}  want {tuple(round(v, 3) for v in want)}  off {d * 100:.1f} cm")
    print(f"  worst wrist miss while holding: {worst * 100:.1f} cm")
    print("  book in the drawer (his frame):", tuple(round(v, 4) for v in BOOK), " from the wrist laying it:",
          tuple(round(v, 4) for v in (BOOK - WRIST_LAY)))
