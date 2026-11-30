"""VOSS's finisher, THE STUDENT (chapter 6's finale, the roof in the storm): the hero's clip and Voss's, a pair.

    /home/user/.venv-blender/bin/python tools/blender/v4_fin_voss.py [--every=N]     the pair's report

  fin_voss     the hero: mirrors the teacher's three, hand against hand; traps the third, steps in and lands one open
               palm on the centre of his chest; holds the finished strike, then settles
  fin_voss_v   Voss (scale 1.04, a man, not a monster): the kata of three, chop, palm and spear-hand, each met; the
               arm trapped and pulled; the palm; driven back reeling, on his feet, his eyes on his student

THE PAIR is set out as THE BELL's (v4_fin_warden: the hero's root at 0 facing +x, Voss's at D facing -x, his body
and his clip's motion scaled by S), and measured with its kit. The mirror: Voss strikes with his right, his left, his
right; the hero meets each with the hand that is its mirror (left, right, left), so every pair of hands meets on one
side of the two men (the right ones and the left ones on the far side and the near side of the picture)."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (every clip module, the way the build loads them; this one with them)
    import v4_fin_voss
    every = 0
    for a in sys.argv:
        if a.startswith("--every="):
            every = int(a.split("=", 1)[1])
    v4_fin_voss.report(every)
    sys.exit(0)

import v4_clips as c4
import v4_escape as E
import v4_fin_warden as W                 # the measuring kit, the arm blends, the guards
import v4_pose as vp
import v4_rig as r4
from v4_pose import P

G = c4.G

# ================================================================ THE STUDENT
#   0-12    Voss, rocked (the game hands over from hit_front), straightens into the kata's stance, open hands; the
#           hero opens his hands into the same stance: a beat, eyes on each other
#   P1      the chop (Voss's right knife-hand, from his ear): met by the hero's left, edge to edge
#   P2      the palm (Voss's left, from his chest): met palm to palm by the hero's right
#   P3      the spear-hand (Voss's right, at the throat): the hero's left runs along it, turns over his wrist and
#           grips it: THE TRAP; the arm pulled down and across, Voss drawn onto the front foot
#   HIT     the hero steps in: his right palm, open, on the centre of Voss's chest (the long hold)
#   52-N    Voss driven back, reeling, step after step, his eyes on his student; the hero holds the finished strike,
#           then lets it go and stands
S, D = 1.04, 1.15                         # Voss's scale; the roots' distance at frame 0 (m, the hero's frame)
N, P1, P2, P3, HIT = 84, 19, 27, 35, 46
HOLD = {P1: 2, P2: 2, P3: 2, HIT: 6}
TOUCH, PRESS = 0.002, 0.004               # how far a parry's hands press together; how far the palm sinks into his chest
STAGGER = G(head=206, neck=184, chest=178, spine_mid=176, spine=178, hx=-0.05, uaL=46, faL=126, uaR=12, faR=140,
            fL=(0.18, 0))                 # hit_front's rocked frame (the game's hand-over), the step set down
KATA = G(hx=0.0, hz=0.63, spine=178, spine_mid=176, chest=172, neck=166, head=174, tw_hips=-14, tw_spine=-12, tw_chest=-10,
         uaL=52, faL=128, haL=132, twL=0, fiL=12, uaR=26, faR=150, haR=154, twR=0, fiR=12, fL=(0.26, 0), fR=(-0.14, 18))
OPEN = dict(fiL=12, fiR=12)


def K(**kw):
    return P(KATA, **kw)


def _voss_keys():
    """Voss in his own frame (facing +x, the hero D / S in front of him)."""
    return [
        (0, STAGGER, "lin"),
        (6, K(hx=-0.03, hz=0.635, head=180, chest=176, uaL=40, faL=110, uaR=20, faR=120, fiL=60, fiR=60), "out"),   # straightening
        (12, KATA, "smooth"),                                                                                 # the stance: a beat
        # P1: the chop, from his right ear, edge on
        (15, K(hx=-0.01, tw_hips=-26, tw_spine=-28, tw_chest=-32, chest=174, hR=(0.0, 1.2), haR=196, twR=0, fiR=6,
               fR=(-0.14, 14)), "smooth"),
        (P1, K(hx=0.04, tw_hips=14, tw_spine=18, tw_chest=24, chest=168, head=172, hR=(0.56, 1.05), twR=0, fiR=6,
               uaL=40, faL=140, haL=150, fR=(-0.14, 40)), "in3"),
        (P1 + HOLD[P1], K(hx=0.042, tw_hips=15, tw_spine=19, tw_chest=25, chest=168, head=172, hR=(0.56, 1.045), twR=0, fiR=6,
                          uaL=40, faL=140, haL=150, fR=(-0.14, 40)), "lin"),
        # P2: the palm, from his chest
        (23, K(hx=0.0, tw_hips=10, tw_spine=14, tw_chest=22, chest=172, hL=(0.14, 0.86), haL=200, twL=-90, fiL=8,
               uaR=34, faR=140, haR=150, fR=(-0.14, 24)), "smooth"),
        (P2, K(hx=0.05, tw_hips=-20, tw_spine=-24, tw_chest=-30, chest=166, head=172, hL=(0.55, 1.0), haL=212, twL=-90, fiL=8,
               uaR=30, faR=146, haR=150, fR=(-0.14, 44)), "in3"),
        (P2 + HOLD[P2], K(hx=0.052, tw_hips=-21, tw_spine=-25, tw_chest=-31, chest=166, head=172, hL=(0.55, 0.995), haL=212, twL=-90, fiL=8,
                          uaR=30, faR=146, haR=150, fR=(-0.14, 44)), "lin"),
        # P3: the spear-hand at the throat, flat
        (31, K(hx=0.0, tw_hips=-12, tw_spine=-16, tw_chest=-22, chest=172, hR=(0.1, 0.9), twR=90, fiR=2,
               hL=(0.3, 0.98), haL=150, fR=(-0.14, 24)), "smooth"),
        (P3, K(hx=0.06, tw_hips=18, tw_spine=22, tw_chest=28, chest=166, head=170, hR=(0.6, 1.0), twR=90, fiR=2,
               hL=(0.22, 0.96), haL=150, fR=(-0.14, 46)), "in3"),
        (P3 + HOLD[P3], K(hx=0.062, tw_hips=18, tw_spine=22, tw_chest=28, chest=166, head=170, hR=(0.6, 0.995), twR=90, fiR=2,
                          hL=(0.22, 0.96), haL=150, fR=(-0.14, 46)), "lin"),
        # the trap: the arm pulled down and across, drawn onto the front foot, the chest open
        (41, K(hx=0.1, hz=0.62, tw_hips=16, tw_spine=18, tw_chest=20, spine=174, spine_mid=170, chest=162, neck=164, head=170,
               hR=(0.62, 0.9), twR=90, fiR=20, hL=(0.18, 0.9), haL=150, fiL=40, fR=(-0.14, 56)), "smooth"),
        (HIT, K(hx=0.12, hz=0.615, tw_hips=14, tw_spine=14, tw_chest=12, spine=174, spine_mid=170, chest=164, neck=166, head=172,
                hR=(0.64, 0.84), twR=90, fiR=30, hL=(0.16, 0.88), haL=150, fiL=40, fR=(-0.14, 60)), "in"),      # HIT: the palm
        (HIT + HOLD[HIT], K(hx=0.115, hz=0.615, tw_hips=13, tw_spine=13, tw_chest=11, spine=175, spine_mid=172, chest=167, neck=166, head=172,
                            hR=(0.64, 0.84), twR=90, fiR=30, hL=(0.16, 0.88), haL=150, fiL=40, fR=(-0.14, 60)), "lin"),
        # driven back, reeling: the chest first, the head after it (his eyes stay on him), the arms out wide, the feet
        # scrambling to get back under him
        (55, K(hx=-0.08, hz=0.64, tw_hips=4, tw_spine=4, tw_chest=2, spine=186, spine_mid=192, chest=198, neck=182, head=176,
               uaL=56, faL=70, haL=76, yw_uaL=56, yw_faL=40, uaR=50, faR=64, haR=70, yw_uaR=-56, yw_faR=-40, twL=0, twR=0, fiL=30, fiR=30,
               fR=(-0.14, 30)), "out3"),
        (59, K(hx=-0.24, hz=0.61, tw_hips=0, tw_chest=-4, spine=188, spine_mid=194, chest=200, neck=178, head=176,
               uaL=62, faL=74, yw_uaL=60, yw_faL=44, uaR=58, faR=70, yw_uaR=-60, yw_faR=-44, fiL=30, fiR=30,
               fL=(0.26, 0), fR=(-0.42, 24), liftR=0.05), "out"),
        (64, K(hx=-0.38, hz=0.6, tw_hips=-6, tw_chest=-12, spine=188, spine_mid=192, chest=198, neck=176, head=176,
               uaL=58, faL=70, yw_uaL=54, yw_faL=40, uaR=50, faR=64, yw_uaR=-54, yw_faR=-40, fiL=36, fiR=36,
               fL=(-0.18, 0), liftL=0.05, fR=(-0.42, 30)), "smooth"),
        (69, K(hx=-0.5, hz=0.605, tw_hips=4, tw_chest=8, spine=187, spine_mid=190, chest=195, neck=176, head=176,
               uaL=50, faL=64, yw_uaL=46, yw_faL=34, uaR=46, faR=60, yw_uaR=-46, yw_faR=-34, fiL=40, fiR=40,
               fL=(-0.18, 0), fR=(-0.66, 26), liftR=0.04), "smooth"),
        (75, K(hx=-0.6, hz=0.61, tw_hips=-4, tw_chest=-8, spine=186, spine_mid=189, chest=194, neck=176, head=177,
               uaL=46, faL=60, yw_uaL=40, yw_faL=30, uaR=42, faR=56, yw_uaR=-40, yw_faR=-30, fiL=40, fiR=40,
               fL=(-0.4, 0), liftL=0.04, fR=(-0.66, 30)), "smooth"),
        (N, K(hx=-0.72, hz=0.61, tw_hips=2, tw_chest=4, spine=187, spine_mid=190, chest=195, neck=176, head=177,
              uaL=44, faL=58, yw_uaL=40, yw_faL=30, uaR=40, faR=54, yw_uaR=-40, yw_faR=-30, fiL=40, fiR=40,
              fL=(-0.4, 12), fR=(-0.66, 34)), "smooth"),                                                     # reeling on: his weight past his back foot
    ]


def _voss():
    spec = c4.clip(N, _voss_keys(), note="Voss (x1.04): the kata of three, each met; trapped; the palm; driven back reeling, on his feet",
                   shift=True)
    spec["baked"] = [W.step_guard(p) for p in vp.frames(spec)]
    return spec


# ---------------------------------------------------------------- the hero
KH = P(KATA, hx=0.0)                       # the hero's stance: the same as the teacher's


def H(**kw):
    return P(KH, **kw)


def _hero_keys(A):
    hx3 = A["hx_hit"]
    return [
        (0, W.IDLE0, "lin"),
        (6, H(hz=0.63, uaL=56, faL=134, uaR=30, faR=152, fiL=60, fiR=60), "smooth"),                           # the fists open
        (12, KH, "smooth"),
        # P1: his left, the mirror of the chop (from his left ear), edge on edge
        (15, H(hx=-0.01, tw_hips=-2, tw_spine=0, tw_chest=4, chest=174, hL=(0.0, 1.2), haL=196, twL=0, fiL=6, fR=(-0.14, 14)), "smooth"),
        (P1, H(hx=0.03, tw_hips=-26, tw_spine=-30, tw_chest=-36, chest=168, head=172, hL=(0.42, 1.06), twL=0, fiL=6,
               uaR=34, faR=146, haR=150, fR=(-0.14, 36)), "in3"),
        (P1 + HOLD[P1], H(hx=0.03, tw_hips=-26, tw_spine=-30, tw_chest=-36, chest=168, head=172, hL=(0.42, 1.06), twL=0, fiL=6,
                          uaR=34, faR=146, haR=150, fR=(-0.14, 36)), "lin"),
        # P2: his right, palm to palm
        (23, H(hx=0.0, tw_hips=-18, tw_spine=-20, tw_chest=-24, chest=172, hR=(0.14, 0.86), haR=200, twR=90, fiR=8,
               uaL=50, faL=132, haL=140, fR=(-0.14, 24)), "smooth"),
        (P2, H(hx=0.04, tw_hips=14, tw_spine=18, tw_chest=24, chest=166, head=172, hR=(0.42, 1.0), haR=212, twR=90, fiR=8,
               uaL=46, faL=136, haL=140, fR=(-0.14, 44)), "in3"),
        (P2 + HOLD[P2], H(hx=0.04, tw_hips=14, tw_spine=18, tw_chest=24, chest=166, head=172, hR=(0.42, 1.0), haR=212, twR=90, fiR=8,
                          uaL=46, faL=136, haL=140, fR=(-0.14, 44)), "lin"),
        # P3: his left along the spear-hand, then over the wrist: the trap
        (31, H(hx=0.0, tw_hips=4, tw_spine=6, tw_chest=10, chest=172, hL=(0.12, 0.92), twL=-90, fiL=2,
               hR=(0.22, 0.9), haR=180, fiR=10, fR=(-0.14, 24)), "smooth"),
        (P3, H(hx=0.04, tw_hips=-22, tw_spine=-26, tw_chest=-32, chest=166, head=170, hL=(0.44, 1.0), twL=-90, fiL=2,
               hR=(0.2, 0.88), haR=180, fiR=10, fR=(-0.14, 44)), "in3"),
        (P3 + HOLD[P3], H(hx=0.04, tw_hips=-22, tw_spine=-26, tw_chest=-32, chest=166, head=170, hL=(0.44, 1.0), twL=-90, fiL=2,
                          hR=(0.2, 0.88), haR=180, fiR=10, fR=(-0.14, 44)), "lin"),
        (41, H(hx=hx3 - 0.08, hz=0.615, tw_hips=-26, tw_spine=-30, tw_chest=-34, chest=168, head=170, hL=(0.36, 0.92), twL=-90, fiL=120,
               hR=(0.12, 0.86), haR=200, twR=90, fiR=8, fL=(hx3 + 0.22, 0), liftL=0.03, fR=(-0.14, 50)), "smooth"),   # the pull, stepping in, the right chambered
        (HIT, H(hx=hx3, hz=0.62, tw_hips=26, tw_spine=32, tw_chest=40, spine=176, spine_mid=170, chest=160, neck=158, head=168,
                hL=(0.34, 0.86), twL=-90, fiL=120, hR=(0.66, 0.98), haR=212, twR=90, fiR=8,
                fL=(hx3 + 0.24, 0), fR=(-0.14, 72)), "in3"),                                                          # HIT: the palm
        (HIT + HOLD[HIT], H(hx=hx3 + 0.006, hz=0.62, tw_hips=26, tw_spine=32, tw_chest=40, spine=176, spine_mid=170, chest=160, neck=158, head=168,
                            hL=(0.34, 0.86), twL=-90, fiL=120, hR=(0.66, 0.98), haR=212, twR=90, fiR=8,
                            fL=(hx3 + 0.24, 0), fR=(-0.14, 72)), "lin"),
        # the finished strike, held while he goes; the left hand lets go and comes home
        (56, H(hx=hx3, hz=0.625, tw_hips=26, tw_spine=32, tw_chest=40, spine=177, spine_mid=172, chest=162, neck=160, head=170,
               hL=(0.2, 0.92), haL=150, twL=0, fiL=40, hR=(0.66, 0.98), haR=212, twR=90, fiR=8, fL=(hx3 + 0.24, 0), fR=(-0.14, 70)), "out"),
        (64, H(hx=hx3 - 0.01, hz=0.63, tw_hips=24, tw_spine=30, tw_chest=36, spine=178, spine_mid=174, chest=166, neck=164, head=172,
               hL=(0.2, 0.92), haL=150, twL=0, fiL=40, hR=(0.64, 0.97), haR=208, twR=90, fiR=10, fL=(hx3 + 0.24, 0), fR=(-0.14, 64)), "smooth"),
        # it lets go: the arm comes down, a breath out, standing, watching his teacher go
        (76, H(hx=hx3 - 0.02, hz=0.655, tw_hips=4, tw_spine=4, tw_chest=2, spine=180, spine_mid=178, chest=176, neck=172, head=176,
               uaL=14, faL=40, haL=40, twL=0, fiL=40, uaR=18, faR=46, haR=46, twR=0, fiR=40, fL=(hx3 + 0.24, 0), fR=(hx3 - 0.12, 16), liftR=0.03), "smooth"),
        (N, H(hx=hx3 - 0.02, hz=0.66, tw_hips=2, tw_spine=2, tw_chest=0, spine=180, spine_mid=179, chest=177, neck=173, head=177,
              uaL=10, faL=30, haL=30, twL=0, fiL=36, uaR=12, faR=34, haR=34, twR=0, fiR=36, fL=(hx3 + 0.24, 0), fR=(hx3 - 0.12, 8)), "smooth"),
    ]


def hand_of(man, f, s):
    """Voss's wrist (the hand bone's head) at frame f, in the hero's frame."""
    return W.place(E.joint(man[f], "hand." + s), D, -1, S)


def _bisect(fn, lo, hi, want, n=24):
    """x in [lo, hi] where fn(x) (falling as x rises) is `want`."""
    a, b = lo, hi
    for _ in range(n):
        m = (a + b) / 2
        if fn(m) > want:
            a = m
        else:
            b = m
    return (a + b) / 2


def _meet(p, man, f, s, vs, bend, pole, part, vpart, want, lift=0.0):
    """The hero's hand s brought onto Voss's (vs) at frame f: the wrist on the line between them at Voss's wrist's
    height (`lift` above), moved along x until the gap between them is `want`; the hand bent `bend` on the forearm."""
    vw = hand_of(man, f, vs)

    def put(x):
        q = E.arm_ik(dict(p), s, (x, vw.y, vw.z + lift), pole)
        q["ha" + s] = q["fa" + s] + bend
        return q

    def g(x):
        return W.pair_gap(E.final(put(x)), man[f], D, S, part, vpart)[0]
    return put(_bisect(g, vw.x - 0.45, vw.x + 0.05, want))


def _grip(p, man, f):
    """The hero's left hand closed over Voss's right wrist from above: the palm over it, let down onto it."""
    vw = hand_of(man, f, "R")

    def put(z):
        q = E.arm_ik(dict(p), "L", (vw.x - 0.05, vw.y, z), (-0.2, 1.0, -1.0))
        q["haL"] = q["faL"] - 30.0
        return q

    def g(t):
        return W.pair_gap(E.final(put(-t)), man[f], D, S, "foreL", "foreR")[0]
    return put(-_bisect(g, -(vw.z + 0.25), -(vw.z - 0.05), -0.003))


PARRY = {P1: ("L", "R", 8.0, (-0.2, 1.0, -1.0)), P2: ("R", "L", 84.0, (-0.2, -1.0, -1.0)), P3: ("L", "R", 0.0, (-0.2, 1.0, -1.0))}


def _contacts(out, man):
    """The parries (hand on hand), the trap (the hand round his wrist) and the palm (on his chest), on Voss's frames."""
    for pf, (s, vs, bend, pole) in PARRY.items():
        for f in range(pf - 2, pf + HOLD[pf] + 1):
            p = out[f]
            want = -TOUCH - 0.001 * max(0, f - pf)
            q = _meet(p, man, f, s, vs, bend, pole, "fore" + s, "fore" + vs, want)
            q["fi" + s] = p.get("fi" + s, 6.0)
            out[f] = W.blend_arm(p, q, s, {pf - 2: 0.35, pf - 1: 0.75}.get(f, 1.0))
    # the trap: from the third parry the left hand is round his right wrist (on top of it), pulling
    for f in range(P3 + HOLD[P3] + 1, HIT + HOLD[HIT] + 3):
        p = out[f]
        k = E.smooth((f - P3 - HOLD[P3]) / 3.0) * (1.0 - E.smooth((f - HIT - HOLD[HIT]) / 3.0))
        q = _grip(p, man, f)
        q["fiL"] = 120.0
        q["twL"] = -90.0
        out[f] = W.blend_arm(p, q, "L", k)
    # the palm: the right hand's heel on the centre of his chest
    for f in range(HIT - 2, HIT + HOLD[HIT] + 1):
        p = out[f]
        ch = [s_ for s_ in W.shapes(man[f], D, -1, S, ("chest",)) if s_[1] == "e"][0][2]
        want = -PRESS * (1.0 + min(1.0, max(0.0, f - HIT) / float(HOLD[HIT])))

        def put(x, p=p):
            q = E.arm_ik(dict(p), "R", (x, -0.03, ch[2] - 0.02), (-0.3, -1.0, -1.0))
            q["haR"] = q["faR"] + 84.0
            return q

        def g(x, put=put, f=f):
            return W.pair_gap(E.final(put(x)), man[f], D, S, "handR", "chest")[0]
        q = put(_bisect(g, ch[0] - 0.6, ch[0], want))
        q["fiR"], q["twR"] = 8.0, 90.0
        out[f] = W.blend_arm(p, q, "R", {HIT - 2: 0.35, HIT - 1: 0.75}.get(f, 1.0))
    # held after it: the finished strike stays where it ended (in the chest's frame) as he leaves it
    last = out[HIT + HOLD[HIT]]
    for f in range(HIT + HOLD[HIT] + 1, 72):
        k = 1.0 - E.smooth((f - 62) / 10.0)
        out[f] = W.blend_arm(out[f], last, "R", k)


W.GROUPS["foreL"] = ("forearm.L", "hand.L", "fingers.L")
W.GROUPS["foreR"] = ("forearm.R", "hand.R", "fingers.R")


def _hero(man):
    A = dict(hx_hit=0.16)
    for it in range(4):
        keys = [(f, vp.solve(p), e) for f, p, e in _hero_keys(A)]
        out = [vp.solve(vp.sample(keys, f)) for f in range(N + 1)]
        # where the palm can land with the arm not quite straight: the hips that far from his chest
        ch = [s_ for s_ in W.shapes(man[HIT], D, -1, S, ("chest",)) if s_[1] == "e"][0]
        sh = E.shoulder(E.final(out[HIT]), "R")
        reach = (Vector((ch[2][0] - ch[4][0], -0.03, ch[2][2] - 0.02)) - sh).length
        if abs(reach - 0.5) < 0.01 or it == 3:
            break
        A["hx_hit"] += reach - 0.5
    _contacts(out, man)
    out = W.springs(out)
    HERO_A.update(A)
    return [W.toe_guard(W.step_guard(E.final(p))) for p in out]


HERO_A = {}


def _pair():
    man = _voss()
    hero = c4.clip(N, _hero_keys(dict(hx_hit=0.16)), note="THE STUDENT: the three met, hand against hand; the trap; one palm on "
                                                          "the centre of his chest; held", shift=True, striker="R", hit=HIT, reach=D)
    hero["baked"] = _hero(vp.frames(man))
    hero["keys"][-1] = (N, dict(hero["baked"][-1]), "smooth")      # (its endShift: where it ends)
    hero["view"] = (0.95, 0.9, 3.3)
    hero["partner"] = ("fin_voss_v", D, -1, 0, None, S)
    return {"fin_voss": hero, "fin_voss_v": man}


CLIPS = _pair()


def report(every=0):
    W.pair_report(CLIPS, "fin_voss", "fin_voss_v", D, S,
                  [(P1, HOLD[P1], "foreL", "foreR", "the chop met"), (P2, HOLD[P2], "foreR", "foreL", "the palm met"),
                   (P3, HOLD[P3], "foreL", "foreR", "the spear-hand met"), (P3 + HOLD[P3] + 3, 3, "foreL", "foreR", "the trap: the grip"),
                   (HIT, HOLD[HIT], "handR", "chest", "THE PALM, the centre of the chest")], every)
    print("  the hero's anchors:", {k: round(float(v), 3) for k, v in HERO_A.items()})
