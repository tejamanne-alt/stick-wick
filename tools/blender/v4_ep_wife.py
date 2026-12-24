"""CHAPTER 3 · HOME: the kitchen, he finds Elena (StoryHome H8-H11). Two bodies, one clock.

    /home/user/.venv-blender/bin/python tools/blender/v4_ep_wife.py [--preview=DIR]      the report (hands on her, knees on the floor)

  elena_lie    on her back, face up, one arm flung towards the back door, the other hand on her (still: one pose)
  wife_find    he stands over her; his knees go; his hands hover, shaking; one to her cheek, one to her hand; he bends to her
  wife_stay    there, breathing badly (a loop, on wife_find's last frame)
  wife_eyes    his palm to her brow and down over her eyes, and back to her cheek (the game holds the clock for PRESS AND HOLD;
               her lids go with it: LIDS)
  wife_home / elena_home     her hand taken in both his, up to his forehead; he bows over it
  wife_rise / elena_rise     his head comes up at the voice upstairs; her hand laid back; he stands

THE FRAME is his: he is at the origin facing +x with her across in front of him, her head to his left. In the room he is on her
far side, facing the camera (StoryHome.WifeSpot, yaw 90); she lies facing -x, SCALE her size, HER from him."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (every clip module, the way the build loads them; this one with them)
    import v4_ep_wife
    v4_ep_wife.report()
    d = next((a.split("=", 1)[1] for a in sys.argv if a.startswith("--preview=")), None)
    if d:
        v4_ep_wife.preview(d)
    sys.exit(0)

import v4_escape as E
import v4_pose as vp
import v4_rig as r4
from v4_pose import P

SCALE = 0.94
HER = Vector((0.50, -0.35, 0.0))          # her root from his, in his frame (x: across her, y: along her, + to her head)


def to_her(p):
    """A point in his frame -> in hers (she is turned a quarter: her +x is his -y, her +y his +x)."""
    d = (Vector(p) - HER) / SCALE
    return Vector((-d.y, d.x, d.z))


def from_her(p):
    p = Vector(p) * SCALE
    return Vector((p.y, -p.x, p.z)) + HER


# ================================================================ a pose with its wrists put where they should be
EXTRA = ("wL", "wR", "poL", "poR", "beL", "beR")


def body(k):
    """A design key's values -> the body: legs from their ankles, the knees and the feet kept on the floor, the wrists solved."""
    k = dict(k)
    for _ in range(3):                              # a foot turned over never goes through the floor: its ankle comes up
        lb = E.lows(E.final({a: b for a, b in k.items() if a not in EXTRA}))
        for s in ("L", "R"):
            low = min(lb["foot." + s][0], lb["toes." + s][0])
            if low < -0.002 and len(k["f" + s]) == 3:
                a = k["f" + s]
                k["f" + s] = (a[0], a[1] - low, a[2])
    p = {a: b for a, b in k.items() if a not in EXTRA}
    p = E.final(p)
    for _ in range(12):
        f = vp.fk(p)
        low = min(f["kneeL"].z, f["kneeR"].z)
        if low >= 0.071:
            break
        q = {a: b for a, b in k.items() if a not in EXTRA}
        q["hz"] = p["hz"] + (0.0715 - low) * 0.6
        p = E.final(q)
    for s in ("L", "R"):
        w = k.get("w" + s)
        if w is None:
            continue
        p = E.arm_ik(dict(p), s, tuple(w), k.get("po" + s, (-0.3, 0.8 if s == "L" else -0.8, -0.5)))
        p["ha" + s] = p["fa" + s] + k.get("be" + s, 0.0)
        p["fi" + s] = k.get("fi" + s, 25.0)
        p["tw" + s] = k.get("tw" + s, 0.0)
    return p


def springs(frames):
    """The head and the neck riding on the chest a beat late (the engine's overlap, on frames made here)."""
    sp, out = {}, []
    for p in frames:
        p = dict(p)
        for ch, hz, dmp in (("neck", 9.0, 0.6), ("head", 7.0, 0.6), ("tw_head", 7.0, 0.6)):
            if ch in p:
                p[ch] = sp.setdefault(ch, vp.Spring(hz, dmp)).step(p[ch], 1 / 30.0)
        out.append(p)
    return out


def track(keys, n, extra=None):
    out = []
    for f in range(n + 1):
        k = E.interp(keys, f)
        if extra:
            extra(k, f)
        out.append(body(k))
    return springs(out)


def baked_clip(fr, note, loop=False):
    c = E.clip(len(fr) - 1, E.baked(fr, loop), loop=loop, note=note)
    c["baked"] = fr
    return c


# ================================================================ HER
LIE0 = {k: v for k, v in vp.frames(E.CLIPS["lie"])[0].items() if not k.startswith("_reach")}
HER_HAND = Vector((-0.085, -0.035, 0.262))        # her right wrist, on her


def her(wrist=None, bend=-12.0):
    p = dict(LIE0)
    p.update(head=264.0, neck=264.0, tw_head=32.0, tw_neck=6.0, yw_thR=-13.0, yw_shR=-9.0, yw_thL=5.0, yw_shL=9.0)
    p = E.arm_ik(p, "L", (-0.70, 0.30, 0.052), (0.1, 1.0, 0.0))                       # flung up past her head, to the door
    p["haL"], p["fiL"], p["twL"] = p["faL"] + 4.0, 34.0, 0.0
    w = HER_HAND if wrist is None else wrist
    p = E.arm_ik(p, "R", tuple(w), (0.2, -1.0, -0.25))
    p["haR"], p["fiR"], p["twR"] = p["faR"] + bend, 30.0, 0.0
    return p


HEAD_C = from_her(vp.fk(her())["head"])            # the middle of her head, in his frame
HR = 0.21 * SCALE

# ================================================================ HIM
STAND = P(hx=0.02, hz=0.672, hips=180, spine=177, spine_mid=174, chest=170, neck=160, head=146, clL=(0, 0), clR=(0, 0),
          fL=(0.0, 0.06, 0.0), fR=(-0.05, 0.06, 0.0), wL=(0.06, 0.20, 0.53), wR=(0.05, -0.20, 0.53), beL=4.0, beR=4.0, fiL=48.0, fiR=48.0,
          poL=(-1.0, 0.35, 0.0), poR=(-1.0, -0.35, 0.0), twL=0.0, twR=0.0, tw_head=0.0, tw_neck=0.0, tw_chest=0.0)


def K(b=STAND, **kw):
    k = dict(b)
    k.update(kw)
    return k


KN = 0.13                                          # where his knees come down
KNEEL = K(hx=-0.03, hz=0.372, spine=176, spine_mid=172, chest=166, neck=156, head=140,
          fL=(KN - 0.30, 0.07, 158.0), fR=(KN - 0.30, 0.07, 158.0))
LOW = K(KNEEL, hx=-0.10, hz=0.335, hips=172, spine=162, spine_mid=154, chest=146, neck=136, head=122)
CHEEK = HEAD_C + Vector((-0.74, -0.06, 0.62)).normalized() * (HR + 0.016)          # his palm on the near side of her face
W_CHEEK = CHEEK + Vector((-0.042, -0.012, 0.004))
W_HAND = from_her(HER_HAND) + Vector((-0.045, 0.02, 0.055))                          # his right on her hand
OUT_L, OUT_R = (-0.55, 0.75, -0.25), (-0.55, -0.75, -0.25)
OVER_L, OVER_R = HEAD_C + Vector((-0.20, -0.06, 0.34)), from_her(HER_HAND) + Vector((-0.12, 0.06, 0.20))
BENT = K(LOW, hx=-0.085, hz=0.342, hips=170, spine=155, spine_mid=146, chest=139, neck=134, head=126, tw_head=8.0,
         wL=tuple(W_CHEEK), wR=tuple(W_HAND), poL=OUT_L, poR=OUT_R, beL=20.0, beR=16.0, fiL=16.0, fiR=38.0, twL=-20.0, twR=20.0)

FIND = [
    (0, STAND, "smooth"),
    (16, K(hz=0.668, chest=168, neck=157, head=140), "smooth"),                                       # a breath that doesn't come
    (30, K(hx=0.0, hz=0.58, spine=174, spine_mid=170, chest=162, neck=152, head=134, fL=(-0.02, 0.075, 14.0), fR=(-0.13, 0.14, 62.0),
           wL=(0.10, 0.23, 0.46), wR=(0.08, -0.23, 0.45)), "in"),                                      # his legs go
    (42, K(KNEEL, hx=-0.01, hz=0.42, fL=(-0.05, 0.10, 40.0), fR=(KN - 0.30, 0.085, 120.0), chest=160, neck=146, head=128,
           wL=(0.15, 0.24, 0.32), wR=(0.13, -0.24, 0.31)), "in"),                                      # one knee
    (52, K(KNEEL, hz=0.385, chest=158, neck=140, head=122, wL=(0.16, 0.22, 0.28), wR=(0.14, -0.22, 0.27)), "out"),   # and the other
    (66, K(LOW, wL=(0.11, 0.20, 0.25), wR=(0.10, -0.20, 0.25), chest=150, head=128), "smooth"),        # he sinks back on his heels
    (84, K(LOW, wL=(0.12, 0.19, 0.27), wR=(0.11, -0.19, 0.27), chest=152, neck=140, head=126), "smooth"),
    (112, K(LOW, hx=-0.085, chest=142, wL=tuple(OVER_L), wR=tuple(OVER_R), beL=14.0, beR=14.0, fiL=20.0, fiR=22.0,
            poL=OUT_L, poR=OUT_R), "smooth"),                                                          # his hands, over her; not touching
    (140, K(LOW, hx=-0.085, chest=144, neck=138, head=128, wL=tuple(OVER_L + Vector((0.01, 0.0, -0.05))), wR=tuple(OVER_R + Vector((0.02, -0.02, -0.05))),
            beL=16.0, beR=14.0, fiL=18.0, fiR=24.0, poL=OUT_L, poR=OUT_R), "smooth"),
    (166, K(BENT, chest=144, neck=138, head=130), "smooth"),                                           # her cheek; her hand
    (196, BENT, "smooth"),
    (300, BENT, "smooth"),
]


def tremble(f, a=1.0):
    return Vector((0.0035 * math.sin(f * 1.9) + 0.002 * math.sin(f * 3.1 + 1.0), 0.003 * math.sin(f * 2.3 + 0.6),
                   0.004 * math.sin(f * 2.7 + 2.0))) * a


SOB = 90                                           # one breath of the loop: in, held, out in three catches


def sob(k, f, a=1.0):
    """His breath, on the kneeling body: the chest and the shoulders lift, hang, and come down in catches."""
    u = (f % SOB) / float(SOB)
    b = math.sin(math.pi * min(1.0, u / 0.42)) if u < 0.42 else 0.0
    if u >= 0.42:
        v = (u - 0.42) / 0.58
        b = -0.28 * math.sin(math.pi * v) + 0.22 * (1 - v) * math.sin(v * math.pi * 6) * math.sin(math.pi * v)
    k["chest"] += 5.0 * b * a
    k["spine_mid"] += 2.5 * b * a
    k["head"] += 3.0 * b * a
    k["hz"] += 0.006 * b * a
    k["clL"] = k["clR"] = (0.0, 9.0 * max(b, -0.2) * a)


def find_x(k, f):
    h = E.smooth((f - 96) / 14.0) * (1.0 - E.smooth((f - 156) / 12.0))
    k["wL"] = tuple(Vector(k["wL"]) + tremble(f, 1.6 * h))
    k["wR"] = tuple(Vector(k["wR"]) + tremble(f + 40, 1.6 * h))
    k["tw_head"] = k.get("tw_head", 0.0) + 7.0 * h * math.sin((f - 100) * 0.17)       # no
    sob(k, f - 30, E.smooth((f - 60) / 40.0))


def stay_x(k, f):
    sob(k, f)                                      # (find ends on a whole breath: 300 - 30 = 3 breaths)


# ---------------------------------------------------------------- the palm over her eyes
BROW = HEAD_C + Vector((-0.03, 0.115, 0.0))
LIDS = (24, 40)                                     # her eyes close between these frames, under his hand


def over(y):
    """His wrist with the palm on her face's front, y along her face from its middle (+ the brow)."""
    z = math.sqrt(max(0.0, (HR + 0.035) ** 2 - y * y))
    return HEAD_C + Vector((-0.055, y, z + 0.012))


FACE = dict(beL=26.0, fiL=6.0, twL=-8.0, chest=137, neck=131, head=122)
EYES = [
    (0, BENT, "smooth"),
    (12, K(BENT, wL=tuple(HEAD_C + Vector((-0.10, 0.06, HR + 0.10))), beL=20.0, fiL=12.0, twL=-12.0, chest=139, neck=133, head=124), "smooth"),
    (20, K(BENT, wL=tuple(over(0.12)), **FACE), "smooth"),
    (44, K(BENT, wL=tuple(over(-0.10)), **FACE), "smooth"),
    (50, K(BENT, wL=tuple(over(-0.13) + Vector((-0.02, 0.0, 0.03))), beL=22.0, fiL=12.0, twL=-14.0, chest=138), "smooth"),
    (60, BENT, "smooth"),
]


def eyes_x(k, f):
    if 20 <= f <= 44:                               # on the round of her face, not through it
        u = E.smooth((f - 20) / 24.0)
        k["wL"] = tuple(over(0.12 - 0.22 * u))
    sob(k, 0)


# ---------------------------------------------------------------- her hand, up to his forehead
UPW = Vector((0.27, -0.035, 0.505))                 # her wrist there, in his frame
N_HOME, HELD, LIFTED = 210, 34, 82


def her_wrist(f):
    """Her right wrist through wife_home, in his frame."""
    a = from_her(HER_HAND)
    u = E.smooth((f - HELD) / float(LIFTED - HELD))
    return a.lerp(UPW, u) + Vector((-0.05, 0.0, 0.03)) * math.sin(math.pi * u)


BOW = K(BENT, hx=-0.10, hz=0.335, hips=170, spine=156, spine_mid=144, chest=131, neck=112, head=92, tw_head=0.0,
        beL=34.0, beR=34.0, fiL=70.0, fiR=70.0, twL=-55.0, twR=55.0, poL=(-0.35, 0.8, -0.6), poR=(-0.35, -0.8, -0.6))
HOME = [
    (0, BENT, "smooth"),
    (HELD, K(BENT, chest=138, neck=130, head=121, tw_head=-8.0, beL=20.0, beR=20.0, fiL=60.0, fiR=60.0, twL=-40.0, twR=30.0), "smooth"),
    (LIFTED, BOW, "smooth"),
    (N_HOME, K(BOW, chest=129, neck=109, head=89), "smooth"),
]
GRIP_L, GRIP_R = Vector((-0.035, 0.055, 0.012)), Vector((-0.045, -0.05, 0.0))        # his wrists from hers, both hands round it


def home_x(k, f):
    h = her_wrist(f)
    u = E.smooth((f - 4) / float(HELD - 4))
    arc = Vector((-0.07, 0.0, 0.10)) * math.sin(math.pi * u)
    k["wL"] = tuple(Vector(W_CHEEK).lerp(h + GRIP_L, u) + arc)
    k["wR"] = tuple(Vector(W_HAND).lerp(h + GRIP_R, u))
    sob(k, f, 0.8)


# ---------------------------------------------------------------- the voice upstairs; he lays it down, and stands
N_RISE, HEARD, LAY0, LAID, UP0 = 210, 14, 84, 122, 132
HOME_END = K(BOW, chest=129, neck=109, head=89)
LISTEN = K(BOW, hz=0.342, hips=175, spine=170, spine_mid=164, chest=158, neck=162, head=172, tw_head=-30.0, tw_neck=-12.0, tw_chest=-8.0)
DOWN = K(LISTEN, hips=170, spine=157, spine_mid=147, chest=139, neck=134, head=126, tw_head=-6.0, tw_neck=-2.0, tw_chest=0.0,
         beL=18.0, beR=18.0, fiL=40.0, fiR=40.0, twL=-25.0, twR=25.0)
SIDE = dict(poL=(-1.0, 0.35, 0.0), poR=(-1.0, -0.35, 0.0), beL=4.0, beR=4.0, twL=0.0, twR=0.0)
RISE = [
    (0, HOME_END, "smooth"),
    (HEARD, K(HOME_END, head=92), "smooth"),
    (30, LISTEN, "out"),                                                             # up, to the ceiling
    (LAY0, K(LISTEN, chest=160, head=174), "smooth"),
    (LAID, DOWN, "smooth"),
    (UP0, K(DOWN, chest=146, neck=144, head=140), "smooth"),
    (152, K(KNEEL, hx=0.02, hz=0.40, chest=156, neck=152, head=150, fL=(0.16, 0.06, 0.0), fR=(KN - 0.30, 0.12, 100.0),
            wL=(0.16, 0.20, 0.40), wR=(0.10, -0.22, 0.34), fiL=90.0, fiR=100.0, **SIDE), "smooth"),   # a foot under him
    (180, K(hx=0.03, hz=0.62, spine=172, spine_mid=168, chest=164, neck=162, head=162, fL=(0.10, 0.06, 0.0), fR=(-0.10, 0.09, 26.0),
            wL=(0.12, 0.23, 0.50), wR=(0.10, -0.23, 0.48), fiL=140.0, fiR=145.0, **SIDE), "smooth"),
    (N_RISE, K(hx=0.0, hz=0.674, spine=179, spine_mid=178, chest=177, neck=175, head=177, fL=(0.08, 0.06, 0.0), fR=(-0.06, 0.06, 0.0),
               wL=(0.03, 0.22, 0.53), wR=(0.02, -0.22, 0.53), fiL=165.0, fiR=165.0, **SIDE), "smooth"),   # his fists closed
]


def her_wrist_rise(f):
    u = E.smooth((f - LAY0) / float(LAID - LAY0))
    return UPW.lerp(from_her(HER_HAND), u) + Vector((-0.04, 0.0, 0.03)) * math.sin(math.pi * u)


def rise_x(k, f):
    h = her_wrist_rise(f)
    u = E.smooth((f - LAID - 2) / 16.0)
    wl, wr = h + GRIP_L, h + GRIP_R
    if f <= 152:
        k["wL"] = tuple((wl + Vector((0, 0, 0.0))).lerp(Vector(E.interp(RISE_W, f)["wL"]), u))
        k["wR"] = tuple(wr.lerp(Vector(E.interp(RISE_W, f)["wR"]), u))
    sob(k, f, 0.8 * (1.0 - E.smooth(f / 24.0)))


RISE_W = [(LAID, dict(wL=tuple(from_her(HER_HAND) + GRIP_L + Vector((-0.05, 0.02, 0.10))), wR=tuple(from_her(HER_HAND) + GRIP_R + Vector((-0.05, -0.02, 0.10)))), "smooth"),
          (152, dict(wL=(0.16, 0.20, 0.40), wR=(0.10, -0.22, 0.34)), "smooth")]


def _clips():
    out = {}
    lie = her()
    out["elena_lie"] = baked_clip([dict(lie) for _ in range(3)], "Elena on the kitchen floor: on her back, face up, still")
    out["wife_find"] = baked_clip(track(FIND, 300, find_x), "he stands over her; his knees go; his hands over her, shaking; her cheek, her hand")
    out["wife_stay"] = baked_clip([body(_with(BENT, stay_x, f)) for f in range(SOB + 1)], "bent over her, breathing badly", loop=True)
    out["wife_eyes"] = baked_clip([body(_with(E.interp(EYES, f), eyes_x, f)) for f in range(61)], "his palm down over her eyes, and back to her cheek")
    out["wife_home"] = baked_clip(track(HOME, N_HOME, home_x), "her hand in both his, up to his forehead; he bows over it")
    out["elena_home"] = baked_clip([her(to_her(her_wrist(f)), -12.0 + 30.0 * E.smooth((f - HELD) / float(LIFTED - HELD))) for f in range(N_HOME + 1)],
                                   "wife_home's other half: her hand goes up with his")
    out["wife_rise"] = baked_clip(track(RISE, N_RISE, rise_x), "his head comes up at the voice; her hand laid back; he stands, his fists closed")
    out["elena_rise"] = baked_clip([her(to_her(her_wrist_rise(f)), 18.0 - 30.0 * E.smooth((f - LAY0) / float(LAID - LAY0))) for f in range(N_RISE + 1)],
                                   "wife_rise's other half: her hand laid back on her")
    return out


def _with(k, fn, f):
    k = dict(k)
    fn(k, f)
    return k


CLIPS = _clips()
PAIR = {"wife_find": "elena_lie", "wife_stay": "elena_lie", "wife_eyes": "elena_lie", "wife_home": "elena_home", "wife_rise": "elena_rise"}


def report():
    print("  her head's middle, his frame:", tuple(round(v, 3) for v in HEAD_C), " her", tuple(HER), "scale", SCALE, " lids", LIDS)
    for n in PAIR:
        fr = CLIPS[n]["baked"]
        kn = min(min(vp.fk(p)["kneeL"].z, vp.fk(p)["kneeR"].z) for p in fr)
        low = min(min(v[0] for v in E.parts(p).values()) if isinstance(next(iter(E.parts(p).values())), tuple) else min(E.parts(p).values()) for p in fr)
        inside = max(HR - ((E.joint(p, "hand." + s) - HEAD_C).length) for p in fr for s in ("L", "R"))
        head = min((vp.fk(p)["head"] - HEAD_C).length - 0.21 - HR for p in fr)
        jump = max((E.joint(a, "hand." + s) - E.joint(b, "hand." + s)).length for a, b in zip(fr, fr[1:]) for s in ("L", "R"))
        print(f"  {n:10s} {len(fr) - 1:3d}f  knees {kn:.3f}  lowest {low:+.3f}  wrist into her head {inside * 100:+.1f} cm  heads apart {head * 100:.0f} cm  fastest hand {jump * 100:.1f} cm/f")
    for a, b in (("wife_find", "wife_stay"), ("wife_stay", "wife_eyes"), ("wife_eyes", "wife_home"), ("wife_home", "wife_rise")):
        p, q = CLIPS[a]["baked"][-1], CLIPS[b]["baked"][0]
        d = max((E.joint(p, j) - E.joint(q, j)).length for j in ("hand.L", "hand.R", "head", "chest", "hips"))
        print(f"  {a} -> {b}: {d * 100:.1f} cm")


def preview(d, only=None, count=12):
    """Contact sheets of the pair from the two sides the game shows it from."""
    import os
    import bpy
    import build_stickman as bs
    import strike_lab as sl
    import v4_lab as lab
    from PIL import Image, ImageDraw
    bs.reset_scene()
    cam = sl.setup()
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = 420, 300
    if sc.render.engine == "CYCLES":
        sc.cycles.samples = 4
    he, she = lab.man("He", 0.03, 0.10), lab.man("She", 0.75, 0.65)
    she.scale = (SCALE,) * 3
    she.location = HER
    she.rotation_euler = (0, 0, -math.pi / 2)
    for o in bpy.data.objects:
        if o.name.endswith("Blade"):
            o.hide_render = True
    cam.data.type = "PERSP"
    cam.data.lens = 50
    eyes = []
    for arm, r, dark in ((he, 0.21, False), (she, 0.21, True)):
        for s in (1, -1):
            bpy.ops.mesh.primitive_uv_sphere_add(radius=0.03, segments=12, ring_count=8)
            e = bpy.context.active_object
            m = bpy.data.materials.new("e")
            m.diffuse_color = (0, 0, 0, 1) if dark else (1, 1, 1, 1)
            m.use_nodes = True
            for nd in list(m.node_tree.nodes):
                if nd.type == "BSDF_PRINCIPLED":
                    nd.inputs["Base Color"].default_value = m.diffuse_color
                    nd.inputs["Emission Color"].default_value = m.diffuse_color
                    nd.inputs["Emission Strength"].default_value = 1.0
            e.data.materials.append(m)
            eyes.append((e, arm, s))
    os.makedirs(d, exist_ok=True)
    views = {"front": ((1.9, 0.25, 0.85), (0.2, -0.05, 0.38)), "head": ((0.9, 1.35, 0.95), (0.3, 0.0, 0.35))}
    for n, v in PAIR.items():
        if only and n not in only:
            continue
        fr, ot = CLIPS[n]["baked"], CLIPS[v]["baked"]
        show = [round(i * (len(fr) - 1) / (count - 1.0)) for i in range(count)]
        sheet = Image.new("RGB", (4 * 420, 2 * (count // 4) * 300))
        for j, (vn, (pos, look)) in enumerate(views.items()):
            cam.location = pos
            cam.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
            for i, f in enumerate(show):
                a, b = fr[f], ot[min(f, len(ot) - 1)]
                vp.apply(he, a)
                vp.apply(she, b)
                for e, arm, s in eyes:
                    p = a if arm is he else b
                    q, _ = vp.world(p)
                    c = vp.fk(p)["head"]
                    w = c + q["head"] @ (Vector((0.84, 0.52 * s, 0.17)).normalized() * 0.21)
                    e.location = w if arm is he else from_her(w)
                bpy.context.view_layer.update()
                sc.render.filepath = os.path.join(d, "_t.png")
                bpy.ops.render.render(write_still=True)
                im = Image.open(sc.render.filepath).convert("RGB")
                ImageDraw.Draw(im).text((6, 4), f"{n} {f}", fill=(255, 60, 0))
                sheet.paste(im, (i % 4 * 420, (j * (count // 4) + i // 4) * 300))
        sheet.save(os.path.join(d, n + ".png"))
        print("  preview", n)
