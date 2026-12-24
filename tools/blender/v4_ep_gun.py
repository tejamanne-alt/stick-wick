"""CHAPTER 1 · THE ENDING: the Foreman's gun (StoryEnding 2-8). Two bodies and a pistol, one clock.

    /home/user/.venv-blender/bin/python tools/blender/v4_ep_gun.py [--preview=DIR]

  gun_talk_h / gun_talk_b      a loop: the Foreman sat up on one arm, breathing hard; the hero on one knee before him, his arm on the other
  gun_fight_h / gun_fight_b    his hand goes behind his hip; the pistol; up into the hero's face; held there, cocked; the hero has the wrist
                               and the slide; they fight for it, the barrel going over between them; round to the Foreman's chest; the shot; it
                               slips out of his hand; he sinks back (his last frame is `lie`); the hero sits back, sees his hands, gets up

Both in profile, face to face, with light between them: everything that matters happens in that gap, in the plane of the picture.

THE FRAME is the scene's: the Foreman's root at the origin, facing +x, SB his size; the hero at H facing -x, a little beyond him (+y is away
from the camera). GUN: the grip's middle and the barrel's angle (0 at the hero, 90 up, 180 back at the Foreman), frame by frame: StoryEnding
has the same table (GunKeys)."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401
    import v4_ep_gun
    v4_ep_gun.report()
    d = next((a.split("=", 1)[1] for a in sys.argv if a.startswith("--preview=")), None)
    if d:
        v4_ep_gun.preview(d)
    sys.exit(0)

import v4_ep_wife as WF
import v4_escape as E
import v4_pose as vp

SB = 1.45
H = Vector((0.77, 0.30, 0.0))
K, body, springs = WF.K, WF.body, WF.springs


def to_h(p):
    return Vector((H.x - p[0], -(p[1] - H.y), p[2]))


def to_b(p):
    return Vector(p) / SB


# ================================================================ the beats (30 fps)
N = 680
REACH, OUT_, LEVEL, FACE_, COCK = 16, 34, 58, 80, 98
SEES, GRAB, TURNED, SHOT = 68, 172, 332, 376
SLIP, SUNK = 408, 486                       # the gun leaves his hand; he's down
HANDS, NO_END, UP0 = 470, 596, 604          # the hero sees his hands; "no"; he gets up

#  frame, x, y, z, angle
GUN = [
    (0, -0.10, -0.33, 0.24, -70.0), (REACH, -0.16, -0.33, 0.24, -80.0), (OUT_, 0.06, -0.30, 0.30, -52.0), (LEVEL, 0.16, -0.16, 0.50, 8.0),
    (FACE_, 0.17, -0.02, 0.76, 20.0), (COCK, 0.17, -0.02, 0.765, 21.0), (GRAB, 0.17, -0.02, 0.765, 20.0), (GRAB + 8, 0.21, 0.0, 0.83, 66.0),
    (202, 0.17, 0.0, 0.80, 44.0), (222, 0.15, 0.0, 0.76, 22.0), (236, 0.17, 0.0, 0.77, 30.0), (256, 0.21, 0.0, 0.83, 78.0), (270, 0.19, 0.0, 0.82, 68.0),
    (292, 0.21, 0.0, 0.84, 112.0), (304, 0.20, 0.0, 0.83, 106.0), (TURNED, 0.17, 0.0, 0.78, 178.0), (SHOT - 2, 0.12, 0.0, 0.76, 206.0),
    (SHOT, 0.12, 0.0, 0.76, 206.0), (SHOT + 3, 0.20, 0.0, 0.81, 186.0), (SHOT + 14, 0.17, 0.0, 0.74, 200.0), (SLIP, 0.18, -0.02, 0.60, 218.0),
    (N, 0.18, -0.02, 0.60, 218.0),
]


def shake(f):
    """The strain in it: all through the fight, most at the end."""
    if f < GRAB or f > SHOT:
        return 0.0
    return 0.5 + 0.8 * E.smooth((f - GRAB) / float(SHOT - GRAB))


def gun(f):
    """(the grip's middle, the barrel's angle) at frame f."""
    r = GUN[0][1:]
    for (f0, *a), (f1, *b) in zip(GUN, GUN[1:]):
        if f0 <= f <= f1:
            u = (f - f0) / float(max(1, f1 - f0))
            u = u if f1 == SHOT + 3 else E.smooth(u)
            r = [x + (y - x) * u for x, y in zip(a, b)]
            break
        if f > f1:
            r = b
    s = shake(f)
    x, y, z, a = r
    return (Vector((x + 0.0045 * s * math.sin(f * 1.7), y, z + 0.005 * s * math.sin(f * 2.3 + 1.0))), a + 2.4 * s * math.sin(f * 2.0 + 0.5))


def along(a):
    return Vector((math.cos(math.radians(a)), 0.0, math.sin(math.radians(a))))


# ================================================================ THE FOREMAN (his own size: the scene's / SB)
LIE0 = WF.LIE0
TORSO = ("hips", "spine", "spine_mid", "chest", "neck", "head")
SAT = dict(LIE0, hz=0.158, hips=236.0, spine=229.0, spine_mid=223.0, chest=218.0, neck=205.0, head=186.0, tw_head=0.0, tw_neck=0.0)
PROP = Vector((-0.50, 0.27, 0.075))
REST = Vector((0.10, -0.25, 0.10))


def B(**kw):
    d = dict(SAT)
    d.update(kw)
    return d


def boss(k, wr, bend=0.0, fingers=60.0, prop=PROP, tw=0.0, wl=1.0, wrw=1.0):
    p = E.final(k)
    lb = E.lows(p)                                                                # sat on the floor, not in it
    low = min(v[0] for n, v in lb.items() if not n.startswith(("upperarm", "forearm", "hand", "fingers", "clavicle")))
    if low < 0.0:
        k = dict(k, hz=k["hz"] - low)
        p = E.final(k)
    q = E.arm_ik(dict(p), "L", tuple(prop), (-0.35, 0.8, 0.45))
    q["haL"], q["fiL"], q["twL"] = q["faL"] + 74.0, 12.0, 0.0
    if wl < 1.0:
        q = arm_mix(p, q, "L", wl)
    r = E.arm_ik(dict(q), "R", tuple(wr), (-0.1, -0.75, -0.75))
    r["haR"], r["fiR"], r["twR"] = r["faR"] + bend, fingers, tw
    return arm_mix(q, r, "R", wrw) if wrw < 1.0 else r


def arm_mix(a, b, s, w):
    """Arm s of a moved towards b's by w: the wrist in a straight line, the elbow solved."""
    if w <= 0.0:
        return a
    wa, wb = E.joint(a, "hand." + s), E.joint(b, "hand." + s)
    q = E.arm_ik(dict(b), s, tuple(wa.lerp(wb, w)), (-0.1, 0.8 if s == "L" else -0.8, 0.1))
    for c in ("ha", "fi", "tw"):
        x, y = a.get(c + s, 0.0), b.get(c + s, 0.0)
        q[c + s] = x + (y - x) * w
    return q


BKEYS = [
    (0, B(), "smooth"),
    (REACH, B(chest=214.0, neck=202.0, head=182.0, tw_chest=-8.0), "smooth"),                      # reaching behind his hip
    (OUT_, B(chest=219.0, head=187.0, tw_chest=-5.0), "smooth"),
    (LEVEL, B(chest=214.0, head=184.0, tw_chest=0.0), "smooth"),
    (FACE_, B(spine=226.0, spine_mid=218.0, chest=211.0, neck=199.0, head=182.0), "out"),           # up behind it
    (GRAB, B(spine=226.0, spine_mid=218.0, chest=212.0, neck=200.0, head=183.0), "smooth"),
    (GRAB + 8, B(chest=221.0, neck=210.0, head=194.0), "out"),                                       # jerked
    (222, B(spine=224.0, spine_mid=215.0, chest=206.0, neck=194.0, head=176.0), "smooth"),          # he drives it back
    (256, B(spine=230.0, spine_mid=225.0, chest=221.0, neck=212.0, head=198.0), "smooth"),
    (270, B(spine=227.0, spine_mid=220.0, chest=214.0, neck=203.0, head=186.0), "smooth"),
    (304, B(spine=231.0, spine_mid=227.0, chest=223.0, neck=214.0, head=200.0), "smooth"),
    (TURNED, B(spine=233.0, spine_mid=230.0, chest=227.0, neck=212.0, head=190.0), "smooth"),       # over; he sees where it's looking
    (SHOT, B(spine=234.0, spine_mid=231.0, chest=228.0, neck=211.0, head=186.0), "smooth"),
    (SHOT + 4, B(hips=239.0, spine=239.0, spine_mid=240.0, chest=240.0, neck=216.0, head=184.0), "out"),
    (SHOT + 20, B(spine=236.0, spine_mid=235.0, chest=233.0, neck=220.0, head=196.0), "smooth"),
    (SLIP, B(hips=240.0, spine=238.0, spine_mid=238.0, chest=237.0, neck=226.0, head=206.0), "smooth"),
    (SUNK - 12, dict(LIE0, head=268.0, neck=268.0), "in"),                                          # back, all of him, the head last
    (SUNK, dict(LIE0), "out"),
    (N, dict(LIE0), "smooth"),
]


def breath(p, f, period, a):
    b = math.sin(2 * math.pi * f / period)
    p["chest"] += 2.6 * a * b
    p["spine_mid"] += 1.4 * a * b
    p["head"] -= 1.6 * a * math.sin(2 * math.pi * f / period - 0.7)
    p["clL"] = p["clR"] = (0.0, 5.0 * a * b)


def boss_wrist(f):
    g, a = gun(f)
    return g - along(a * 0.62) * 0.085 + Vector((0.0, 0.0, -0.012))


def boss_frame(f):
    k = E.interp(BKEYS, f)
    live = 1.0 - E.smooth((f - SHOT) / 26.0)
    s = shake(f)
    if live > 0.0:
        breath(k, f, 60 if f < GRAB else 34, live)
    for c, ph in (("chest", 0.0), ("head", 1.3), ("neck", 0.7)):
        k[c] += 1.1 * s * math.sin(f * 1.9 + ph)
    w = to_b(boss_wrist(min(f, SLIP)))
    a = gun(min(f, SLIP))[1]
    u = E.smooth(f / float(REACH))
    w = to_b(Vector(REST) * SB).lerp(w, u)
    bend = (a * 0.62 - 0.0) * 0.35 if f > OUT_ else 0.0
    fall = E.smooth((f - SLIP) / 44.0)                                            # the arm goes down after the gun does
    if fall > 0.0:
        w = w.lerp(E.joint(E.final(dict(LIE0)), "hand.R"), fall) + Vector((0.05, 0.0, 0.06)) * math.sin(math.pi * fall)
    slide = E.smooth((f - SHOT - 8) / 60.0)                                       # and the arm he leant on slides out from under him
    prop = PROP.lerp(E.joint(E.final(dict(LIE0)), "hand.L"), slide)
    p = boss(k, w, bend * (1.0 - fall), 60.0 + 45.0 * E.smooth((f - REACH) / 12.0) - 65.0 * E.smooth((f - SHOT - 4) / 26.0), prop, wrw=1.0)
    if f >= SUNK - 14:
        p = WF_mix(p, E.final(dict(LIE0)), E.smooth((f - SUNK + 14) / 22.0))
    return p


def WF_mix(a, b, w):
    return E.mix(a, b, w)


# ================================================================ THE HERO
KNEE = K(hx=0.0, hz=0.405, hips=180, spine=173, spine_mid=167, chest=161, neck=160, head=168, fL=(0.27, 0.06, 0.0), fR=(-0.21, 0.07, 160.0),
         wL=(0.31, 0.13, 0.42), wR=(0.13, -0.17, 0.36), poL=(-0.4, 0.8, -0.3), poR=(-0.8, -0.5, -0.1), beL=24.0, beR=6.0, fiL=60.0, fiR=120.0)
AIR = dict(poL=(-0.3, 0.7, -0.7), poR=(-0.3, -0.7, -0.7))
FIGHT = K(KNEE, hx=0.115, hz=0.425, spine=163, spine_mid=156, chest=149, neck=152, head=163, tw_chest=10.0, **AIR)
BACK = K(WF.LOW, fL=(-0.17, 0.07, 158.0), fR=(-0.17, 0.07, 158.0))
SEE = K(BACK, spine=168, spine_mid=162, chest=156, neck=144, head=136, wL=(0.25, 0.10, 0.50), wR=(0.25, -0.12, 0.50), beL=14.0, beR=14.0,
        fiL=22.0, fiR=22.0, twL=-88.0, twR=88.0, poL=(-0.3, 0.6, -0.9), poR=(-0.3, -0.6, -0.9))
HKEYS = [
    (0, KNEE, "smooth"),
    (SEES, K(KNEE, chest=160, head=166), "smooth"),                                                  # he has not seen it
    (SEES + 9, K(KNEE, hx=-0.055, hz=0.41, spine=182, spine_mid=183, chest=184, neck=189, head=196, wL=(0.25, 0.20, 0.62), wR=(0.23, -0.22, 0.60),
                 beL=40.0, beR=40.0, fiL=20.0, fiR=20.0, **AIR), "out"),                              # his head goes back, his hands come open
    (COCK, K(KNEE, hx=-0.045, hz=0.41, spine=180, spine_mid=179, chest=178, neck=181, head=187, wL=(0.24, 0.20, 0.64), wR=(0.22, -0.22, 0.62),
             beL=40.0, beR=40.0, fiL=20.0, fiR=20.0, **AIR), "smooth"),
    (GRAB - 9, K(KNEE, hx=-0.04, hz=0.41, spine=179, spine_mid=177, chest=175, neck=178, head=184, wL=(0.25, 0.19, 0.64), wR=(0.23, -0.21, 0.62),
                 beL=40.0, beR=40.0, fiL=22.0, fiR=22.0, **AIR), "smooth"),
    (GRAB + 3, K(FIGHT, hx=0.09, chest=152, head=170), "smooth"),
    (GRAB + 10, K(FIGHT, chest=151, head=166), "out"),
    (222, K(FIGHT, hx=0.085, hz=0.418, spine=167, spine_mid=161, chest=156, neck=163, head=176), "smooth"),   # driven back
    (256, K(FIGHT, hx=0.125, chest=147, neck=149, head=160), "smooth"),
    (270, K(FIGHT, hx=0.10, chest=153, neck=155, head=166), "smooth"),
    (304, K(FIGHT, hx=0.13, hz=0.43, spine=160, spine_mid=152, chest=145, neck=147, head=158), "smooth"),
    (TURNED, K(FIGHT, hx=0.15, hz=0.43, spine=158, spine_mid=149, chest=141, neck=143, head=155), "smooth"),  # his weight on it
    (SHOT, K(FIGHT, hx=0.155, hz=0.43, spine=157, spine_mid=148, chest=140, neck=143, head=156), "smooth"),
    (SHOT + 4, K(FIGHT, hx=0.09, hz=0.425, spine=167, spine_mid=161, chest=157, neck=164, head=176), "out"),
    (SLIP, K(FIGHT, hx=0.06, hz=0.415, spine=169, spine_mid=163, chest=157, neck=156, head=158), "smooth"),
    (SLIP + 34, K(BACK, spine=170, spine_mid=165, chest=160, neck=152, head=148, wL=(0.27, 0.15, 0.44), wR=(0.27, -0.17, 0.43),
                  beL=10.0, beR=10.0, fiL=24.0, fiR=24.0, twL=-40.0, twR=40.0, **AIR), "smooth"),     # he sits back
    (HANDS, SEE, "smooth"),
    (NO_END, K(SEE, chest=152, neck=140, head=131, wL=(0.24, 0.09, 0.51), wR=(0.24, -0.11, 0.51)), "smooth"),
    (UP0, K(SEE, chest=153, neck=142, head=134), "smooth"),
    (630, K(WF.KNEEL, hx=0.0, hz=0.40, chest=158, neck=156, head=158, fL=(0.15, 0.06, 0.0), fR=(-0.19, 0.11, 105.0),
            wL=(0.17, 0.19, 0.42), wR=(0.14, -0.21, 0.36), fiL=40.0, fiR=40.0, **WF.SIDE), "smooth"),
    (656, K(hx=0.0, hz=0.625, spine=174, spine_mid=171, chest=168, neck=166, head=162, fL=(0.08, 0.06, 0.0), fR=(-0.12, 0.09, 26.0),
            wL=(0.11, 0.22, 0.50), wR=(0.09, -0.23, 0.49), **WF.SIDE), "smooth"),
    (N, K(hx=0.0, hz=0.674, spine=178, spine_mid=177, chest=175, neck=172, head=164, fL=(0.06, 0.06, 0.0), fR=(-0.07, 0.06, 0.0),
          wL=(0.05, 0.21, 0.53), wR=(0.04, -0.21, 0.53), **WF.SIDE), "smooth"),
]


def grips(f):
    """His wrists on it, in his frame: the near hand (his left) on the Foreman's wrist, the far one over the slide."""
    g, a = gun(f)
    l_ = to_h(boss_wrist(f) + Vector((0.055, -0.045, 0.005)))
    r_ = to_h(g + along(a) * 0.02 + Vector((0.085, 0.05, 0.03)))
    return l_, r_


def hero_x(k, f):
    on = E.smooth((f - GRAB + 8) / 11.0) * (1.0 - E.smooth((f - SLIP + 2) / 12.0))
    if on > 0.0:
        gl, gr = grips(min(f, SLIP))
        k["wL"] = tuple(Vector(k["wL"]).lerp(gl, on))
        k["wR"] = tuple(Vector(k["wR"]).lerp(gr, on))
        for c, v in (("beL", 8.0), ("beR", 26.0), ("fiL", 105.0), ("fiR", 95.0), ("twL", -60.0), ("twR", 40.0)):
            k[c] = k[c] + (v - k[c]) * on
    s = shake(f)
    for c, ph in (("chest", 0.4), ("head", 1.7), ("neck", 1.0)):
        k[c] += 1.0 * s * math.sin(f * 2.1 + ph)
    held = E.smooth((f - COCK) / 20.0) * (1.0 - E.smooth((f - GRAB + 12) / 8.0))            # held at gunpoint: hardly breathing
    calm = 1.0 - E.smooth((f - SEES) / 6.0)
    after = E.smooth((f - SLIP) / 30.0) * (1.0 - E.smooth((f - UP0) / 20.0))
    b = math.sin(2 * math.pi * f / 60.0) * (calm + 0.25 * held) + math.sin(2 * math.pi * f / 40.0) * after
    k["chest"] += 2.4 * b
    k["head"] += 1.0 * b
    tr = after * (0.6 + 0.8 * E.smooth((f - HANDS + 20) / 30.0)) + 0.5 * held
    k["wL"] = tuple(Vector(k["wL"]) + WF.tremble(f, 1.5 * tr))
    k["wR"] = tuple(Vector(k["wR"]) + WF.tremble(f + 33, 1.5 * tr))
    no = E.smooth((f - HANDS - 14) / 16.0) * (1.0 - E.smooth((f - NO_END + 18) / 18.0))      # no... no... no...
    k["tw_head"] = 24.0 * no * math.sin((f - HANDS) * 0.105)


def _clips():
    out = {}
    T = 120
    out["gun_talk_h"] = WF.baked_clip([body(_talk(f)) for f in range(T + 1)], "on one knee before the Foreman, his arm on the other", loop=True)
    out["gun_talk_b"] = WF.baked_clip([_talk_b(f) for f in range(T + 1)], "the Foreman sat up on one arm, breathing hard", loop=True)
    out["gun_fight_h"] = WF.baked_clip(WF.track(HKEYS, N, hero_x), "the gun in his face; he has it; the fight for it; the shot; his hands; he gets up")
    out["gun_fight_b"] = WF.baked_clip(springs([boss_frame(f) for f in range(N + 1)]), "the draw, the gun up, the fight for it, shot; he sinks back")
    return out


def _talk(f):
    k = dict(KNEE)
    k["chest"] += 2.4 * math.sin(2 * math.pi * f / 60.0)
    k["head"] += 1.0 * math.sin(2 * math.pi * f / 60.0)
    return k


def _talk_b(f):
    k = dict(SAT)
    breath(k, f, 60, 1.0)
    return boss(k, REST)


CLIPS = _clips()


def report():
    fh, fb = CLIPS["gun_fight_h"]["baked"], CLIPS["gun_fight_b"]["baked"]
    gap = min(((to_h_world(vp.fk(a)["head"]) - vp.fk(b)["head"] * SB).length - 0.21 - 0.21 * SB, f) for f, (a, b) in enumerate(zip(fh, fb)))
    print(f"  the heads: nearest {gap[0] * 100:.0f} cm apart at f{gap[1]}")
    for f in (0, OUT_, FACE_, COCK, GRAB + 8, 222, 256, 304, TURNED, SHOT, SLIP):
        a, b = fh[f], fb[f]
        g, an = gun(f)
        wb = E.joint(b, "hand.R") * SB
        l_, r_ = grips(f)
        print(f"  f{f:3d} gun {tuple(round(v, 2) for v in g)} {an:4.0f}  his wrist off {(wb - boss_wrist(f)).length * 100:4.1f} cm   hero L {(E.joint(a, 'hand.L') - l_).length * 100:5.1f}  R {(E.joint(a, 'hand.R') - r_).length * 100:5.1f} cm"
              f"   heads x {to_h_world(vp.fk(a)['head']).x:.2f} / {vp.fk(b)['head'].x * SB:.2f}")
    for n, fr in (("hero", fh), ("boss", fb)):
        jump = max(((E.joint(p, "hand." + s) - E.joint(q, "hand." + s)).length, f) for f, (p, q) in enumerate(zip(fr, fr[1:])) for s in ("L", "R"))
        low = min(min(v[0] for v in E.lows(p).values()) for p in fr)
        print(f"  {n}: fastest hand {jump[0] * 100:.1f} cm/f at f{jump[1]}  lowest {low:+.3f}")
    lie = E.final(dict(LIE0))
    print("  he ends on lie:", max((E.joint(fb[-1], j) - E.joint(lie, j)).length for j in ("head", "hand.L", "hand.R", "chest")))
    print("  C#:", ", ".join("%d, %.3ff, %.3ff, %.3ff, %.0ff" % r for r in GUN))


def to_h_world(p):
    return Vector((H.x - p.x, H.y - p.y, p.z))


def preview(d, only=None, count=16):
    """The fight in profile, as the game shows it, with the pistol in it."""
    import os
    import bpy
    import build_stickman as bs
    import strike_lab as sl
    import v4_lab as lab
    from PIL import Image, ImageDraw
    bs.reset_scene()
    cam = sl.setup()
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = 440, 260
    sc.cycles.samples = 4
    he, him = lab.man("He", 0.02, 0.09), lab.man("Him", 0.25, 0.35)
    he.location, he.rotation_euler = H, (0, 0, math.pi)
    him.scale = (SB,) * 3
    for o in bpy.data.objects:
        if o.name.endswith("Blade"):
            o.hide_render = True
    parts = []
    for c, s in (((0.09, 0.055), (0.25, 0.035, 0.045)), ((-0.012, -0.03), (0.05, 0.035, 0.13))):
        bpy.ops.mesh.primitive_cube_add(size=1)
        b = bpy.context.active_object
        b.scale = s
        m = bpy.data.materials.new("g")
        m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.8, 0.1, 0.05, 1)
        b.data.materials.append(m)
        parts.append((b, c))
    cam.data.type = "PERSP"
    cam.data.lens = 60
    cam.location = (0.18, -3.2, 0.55)
    cam.rotation_euler = (Vector((0.18, 0, 0.55)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    fh, fb = CLIPS["gun_fight_h"]["baked"], CLIPS["gun_fight_b"]["baked"]
    show = [0, OUT_, LEVEL, FACE_, COCK + 20, GRAB + 3, GRAB + 10, 222, 256, 292, 312, TURNED, SHOT, SHOT + 4, SLIP, 440, SUNK, 520, 560, 630]
    os.makedirs(d, exist_ok=True)
    sheet = Image.new("RGB", (4 * 440, 5 * 260))
    for i, f in enumerate(show):
        vp.apply(he, fh[f])
        vp.apply(him, fb[f])
        g, a = gun(f)
        u = along(a)
        n = Vector((-u.z, 0, u.x))
        if math.cos(math.radians(a)) < 0:
            n = -n
        for b, c in parts:
            b.location = g + u * c[0] + n * c[1]
            b.rotation_euler = (0, -math.radians(a), 0)
            b.hide_render = f > SLIP or f < REACH
        bpy.context.view_layer.update()
        sc.render.filepath = os.path.join(d, "_t.png")
        bpy.ops.render.render(write_still=True)
        im = Image.open(sc.render.filepath).convert("RGB")
        ImageDraw.Draw(im).text((6, 4), f"{f}", fill=(255, 60, 0))
        sheet.paste(im, (i % 4 * 440, i // 4 * 260))
    sheet.save(os.path.join(d, "gun.png"))
    print("  preview gun")
