"""BROKEN GRIP: the Handler's finisher (chapter 4, the car park), a pair for the V4 body, with the interrogation's hold.

    python3 tools/blender/v4_fin_handler.py [--every]     the contact and floor report (loads every clip module first)

THE CLIPS (the hero at the origin facing +x; the Handler's root D0 in front facing -x, his body scaled SCALE: every
contact is designed and measured on the scaled body; the kit is v4_fin_silas's)
  fin_handler          the hero
  fin_handler_v        the Handler
  fin_handler_hold     the hero, the interrogation's loop: frame 0 is fin_handler's last frame
  fin_handler_hold_v   the Handler, its loop (the same length; start both together): frame 0 is fin_handler_v's last
  1. He lunges and wraps the hero in his bear hug round the waist, lifts him off the floor, crushing him, his face in
     the hero's chest; the hero arched back, his feet kicking.
  2. The headbutt down into his face (HEADBUTT); the double palm strike to both ears (PALMS). The grip breaks.
  3. The hero turns in under him, his hip under the big man's belt, and throws him over it (o-goshi), flat onto his
     back on the concrete (SLAM).
  4. He rolls over and struggles up onto his knees, facing the hero; the hero pulls his head down onto the rising
     knee (KNEE). He sags back onto one knee, dazed.
  5. The hero drops to a knee in front of him and takes him by the collar (GRAB), the other fist cocked.

THE ENDING. The hip throw puts the Handler on the far side of the hero (a thrown man lands on the other side of the man
who throws him, and both bodies move in one plane), so for them to end face to face both have turned round: at the
end the Handler faces +x, the hero faces -x, the Handler on the -x side (the asked-for relationship, turned half round).
A real grab can't be made on kneel_hurt's first frame (his 0.52 m head hangs over his collar: from in front, any arm
goes through it, and kneeling the hero's head meets his), so he ends held up by his collar in a kneel of his own
(kneel_hurt's legs, the trunk pulled up, the head lolling), and the hold loops carry on from there."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (loads every clip module the way the build does, this one with them)
    import v4_fin_silas as _k
    _k.report_pair("fin_handler", every="--every" in sys.argv)
    _k.report_pair("fin_handler_hold", every="--every" in sys.argv)
    sys.exit(0)

import build_stickman as bs
import v4_clips as c4
import v4_escape as E
import v4_floor as F
import v4_pose as vp
import v4_fin_silas as K
from v4_fin_silas import Body, P, smooth, tab, arm, plant, set_foot, guard_feet, fix_floor_feet, joint, pick, shapes, gap

TAU = K.TAU
CLEAR = K.CLEAR
THIGH, SHIN = bs.THIGH, bs.SHIN
SCALE = 1.25                            # the Handler's body
D0 = 1.3                                # frame 0: his root this far in front of the hero's
HB, VB = Body(), Body(D0, -1, SCALE)
TORSO6 = ("hips", "spine", "spine_mid", "chest", "neck", "head")


# ================================================================ a pose turned half round about its own root
YAWS = ("yw_uaL", "yw_faL", "yw_uaR", "yw_faR", "yw_thL", "yw_shL", "yw_thR", "yw_shR", "yw_ftL", "yw_ftR")


def turn180(p):
    """The same body turned half round about the vertical through its root (exact: the side-plane angles mirror, every
    twist and yaw goes round half a turn, the hips' place goes to the other side of the root)."""
    q = {k: v for k, v in vp.solve(dict(p)).items() if k not in ("fL", "fR", "hL", "hR", "liftL", "liftR", "dip", "_reachL", "_reachR")}
    for b in TORSO6:
        q[b] = 360.0 - q.get(b, 180.0)
        q["tw_" + b] = q.get("tw_" + b, 0.0) + 180.0
    for k in YAWS:
        q[k] = q.get(k, 0.0) + 180.0
    for s in ("L", "R"):
        q.setdefault("ha" + s, q.get("fa" + s, 0.0))
        q.setdefault("_fp" + s, 0.0)
        q.setdefault("_tp" + s, 0.0)
    q["hx"] = -q.get("hx", 0.0)
    return q


def place(p, dx):
    q = dict(p)
    q["hx"] = q.get("hx", 0.0) + dx
    return q


# ================================================================ the beats
N = 128
HUG, HEADBUTT, PALMS, SLAM, KNEE, GRAB = 10, 24, 30, 54, 90, 114
END_D = 0.85                            # at the end, root to root (each body standing on its own root as on its loop)
LAND_X = -0.9                           # where the Handler's hips come down (world)
V_HIT = vp.frames(c4.CLIPS["hit_front"])[4]
IDLE0 = vp.frames(c4.CLIPS["idle"])[0]
PRONE0 = vp.frames(E.CLIPS["prone"])[0]
LIE0 = vp.frames(E.CLIPS["lie"])[0]
ALLF0 = vp.frames(E.CLIPS["allfours"])[0]
_pulse = K._pulse


def _clean(p):
    return {k: v for k, v in vp.solve(dict(p)).items() if k not in ("fL", "fR", "hL", "hR", "liftL", "liftR", "dip", "_reachL", "_reachR")}


# ================================================================ the end, designed facing the usual way (then turned)
def held_v(t=0.0, sway=0.0):
    """The Handler held up by his collar: kneel_hurt's legs (the right knee down, the left foot planted), the trunk pulled
    up, the head lolling back and aside, the left forearm on his knee, the right arm hanging (t: breathing 0..1)."""
    tr = dict(hips=166 + 1.5 * sway, spine=162 + 1.5 * sway, spine_mid=162 + t, chest=164 + 2.0 * t, neck=172 + 2 * sway,
              head=204 + 4.0 * sway, tw_head=-16.0 + 6.0 * sway, tw_neck=-6.0)
    p = E.kneel_pose(hx=-0.04, lead=0.38, trunk=tr)
    p["clL"], p["clR"] = (6.0, 10.0 + 2 * t), (6.0, 14.0 + 2 * t)
    kneeL = joint(p, "shin.L")
    p = E.arm_ik(p, "L", kneeL + Vector((0.03, 0.02, 0.05)), Vector((0.3, 1.0, -0.4)))
    p["haL"], p["fiL"] = p["faL"] - 30, 60.0
    sh = joint(p, "upperarm.R")
    p = E.arm_ik(p, "R", sh + Vector((0.06 + 0.01 * sway, -0.06, -0.44)), Vector((-0.2, -1.0, 0.2)))
    p["haR"], p["fiR"] = p["faR"] + 10, 40.0
    return E.final(p)


def collar_of(V, vb):
    q, h = E.bones_world(V)
    return vb.w(h["neck"] + (q["chest"] @ Vector((1, 0, 0))) * 0.05)


def held_h(V, vb, t=0.0, cock=1.0):
    """The hero on his right knee, the left foot planted, his left fist in the Handler's collar, the right cocked by his ear."""
    lean = 8.0
    tr = dict(hips=180 - lean * 0.3, spine=178 - lean * 0.6, spine_mid=176 - lean, chest=174 - lean + 1.5 * t, neck=170, head=172)
    p = E.kneel_pose(hx=0.0, lead=0.26, back=-0.24, heel=75.0, trunk=tr)
    p["clL"], p["clR"] = (30.0, 6.0), (-10.0 * cock, 6.0 + 12.0 * cock)
    p = vp.solve(p)
    sh = joint(p, "upperarm.R")
    p = arm(p, "R", sh + Vector((-0.1, -0.07, 0.17)) * cock + Vector((0.12, -0.04, -0.3)) * (1 - cock), Vector((-1.0, -0.6, -0.4)),
            fi=170.0, tw=70.0 * cock)
    w = collar_of(V, vb) + Vector((-0.04, 0.0, 0.05))
    p = arm(p, "L", w, Vector((-0.2, 1.0, -0.5)), fi=130.0, tw=-80.0)
    p["haL"] = p["faL"] - 10
    return E.final(p)


DESIGN_VB = Body(END_D, -1, SCALE)
END_V = held_v()
END_H = held_h(END_V, DESIGN_VB)




# ================================================================ helpers for the two of them
def solve_x(p, body, other, mine, theirs, target=0.0, lo=-0.6, hi=0.6, sign=1.0):
    """This body's hips moved along its own x until its bones `mine` meet the other's `theirs` (gap = target); sign +1:
    + clip x brings it closer."""
    sv = pick(shapes(other[0], other[1]), theirs)

    def g(dx):
        q = dict(p)
        q["hx"] += dx
        return gap(pick(shapes(E.final(q), body), mine), sv)[0]
    a, b = lo, hi                         # g(a) > target (apart) .. g(b) < target (into)
    if (g(a) - target) * (g(b) - target) > 0:
        return p
    for _ in range(24):
        m = (a + b) / 2
        if (g(m) - target) * (g(a) - target) > 0:
            a = m
        else:
            b = m
    q = dict(p)
    q["hx"] += (a + b) / 2
    return q


def fit_hand(p, body, s, anchor, dirs, poles, other, want=0.0, keep_out=None, fi=None, tw=None, ha=None):
    """A hand put on the other man (world): for each direction from `anchor` (a point inside him) the wrist is moved out
    until the hand just rests on him (gap `want`); the arm (upper and fore) kept out of `keep_out` of his bones. The
    best of the directions and poles. `p` is in this body's own space; anchor, dirs and poles are world."""
    sv = pick(shapes(other[0], other[1]), keep_out or [n for n in E.PRIMS])
    hand_on = pick(shapes(other[0], other[1]), [n for n in E.PRIMS])
    best = None
    for d in dirs:
        d = Vector(d).normalized()
        for pole in poles:
            def place_at(r):
                q = arm(dict(p), s, body.c(anchor + d * r), body.cd(Vector(pole)), fi=fi, tw=tw)
                if ha is not None:
                    q["ha" + s] = q["fa" + s] + ha
                return q

            def g(r):
                return gap(pick(shapes(E.final(place_at(r)), body), ("hand." + s, "fingers." + s)), hand_on)[0]
            a, b = 0.0, 0.6
            for _ in range(16):
                m = (a + b) / 2
                if g(m) < want:
                    a = m
                else:
                    b = m
            q = place_at(b)
            ga = gap(pick(shapes(E.final(q), body), ("upperarm." + s, "forearm." + s)), sv)[0]
            sc = max(0.0, -ga - 0.004) * 10 + abs(g(b) - want)
            if best is None or sc < best[0]:
                best = (sc, q, anchor + d * b, Vector(pole))
    FIT[0] = best
    return best[1]


FIT = [None]                            # (score, pose, wrist (world), pole) of the last fit_hand


def v_trunk(xw, zc, a_clip, tw=0.0, twists=None, cl=(10.0, 10.0)):
    """The Handler's trunk: hips at world x xw, height zc (his own space), side-plane angles in his own space."""
    return K.trunk(P(clL=cl, clR=cl), VB.c((xw, 0, 0)).x, zc, a_clip, tw=tw, twists=twists)


def lean_c(lean, back=0.0, neck=0.0, head=0.0):
    """Side-plane angles (hips .. head) for a man facing his own +x leaning `lean` towards it."""
    return K.lean_angles(lean, back, neck, head)


# ================================================================ the Handler
def _v_lunge():
    """0..HUG: the roar and the lunge, arms flung wide, into the hug (engine stepping; he faces his own +x)."""
    v0 = V_HIT
    k3 = P(v0, hx=-0.04, hz=0.58, spine=172, spine_mid=168, chest=164, neck=160, head=170, tw_chest=0,
           uaL=70, faL=110, yw_uaL=70, uaR=70, faR=110, yw_uaR=-70, fiL=60, fiR=60, clL=(-10, 16), clR=(-10, 16),
           fL=(0.2, 0), fR=(-0.13, 30))
    k7 = P(k3, hx=0.36, hz=0.6, spine=166, spine_mid=160, chest=154, neck=150, head=162,
           uaL=88, faL=100, yw_uaL=48, uaR=88, faR=100, yw_uaR=-48, clL=(14, 14), clR=(14, 14),
           fL=(0.66, 0), fR=(-0.13, 60), liftL=0.05)
    keys = [(0, vp.solve(v0), "lin"), (3, vp.solve(k3), "out"), (7, vp.solve(k7), "in")]
    return [E.final(fix_floor_feet(vp.sample(keys, f))) for f in range(HUG)]


def _v_hug(f, Hf, prev):
    """HUG..PALMS+2: his arms round the hero's waist, his face in the hero's chest; the lift (a dip, then up, leaning
    back); the headbutt snaps his head back, the palms jolt it."""
    lift = smooth((f - 11) / 7.0)
    lean = 12.0 - 22.0 * lift                                   # (towards the hero: + ) then leaning back to lift him
    snap = _pulse(f, HEADBUTT + 1, 2, 1.0) + 0.6 * _pulse(f, PALMS + 1, 2, 1.0)
    a = lean_c(lean, back=4.0, neck=-6.0 + 30.0 * snap, head=-10.0 + 30.0 * snap)
    zc = tab([(HUG, 0.56), (12, 0.5), (18, 0.6), (PALMS + 2, 0.6)], f)
    feet = ((0.52, 0.0), (0.0, 20.0))
    p = P(hx=0.6, hz=zc, clL=(26.0, 12.0), clR=(26.0, 12.0), fL=(feet[0][0], feet[0][1]), fR=(feet[1][0], feet[1][1]))
    for i, b in enumerate(TORSO6):
        p[b] = a[i]
    p["tw_head"] = 12.0 * _pulse(f, PALMS + 1, 2, 1.0)
    # his chest and face against the hero (his own +x is towards the hero): solved by the shapes
    p = solve_x(p, VB, (Hf, HB), K.TRUNK_B, K.TRUNK_B + ("thigh.L", "thigh.R"), target=0.002, lo=-0.6, hi=0.8)
    p = vp.solve(p)
    # the arms round the hero's waist: the hands locked at the small of his back (his left arm at the hero's -y side)
    qh, hh = E.bones_world(Hf)
    anchor = HB.w(hh["hips"] + qh["hips"] @ Vector((0.0, 0.0, 0.03)))
    for s, side in (("L", -1), ("R", 1)):
        dirs = [qh["hips"] @ Vector((-1.0, side * k, z)) for k in (0.3, 0.6, 1.0, 1.4) for z in (-0.2, 0.0, 0.3)]
        poles = [Vector((a_, side * 1.0, c_)) for a_ in (-0.3, 0.0, 0.3, 0.6) for c_ in (-0.3, 0.0, 0.3)]
        p = fit_hand(p, VB, s, anchor, dirs, poles, (Hf, HB),
                     want=0.0, keep_out=K.TORSO + ("thigh.L", "thigh.R", "upperarm.L", "upperarm.R", "forearm.L", "forearm.R"),
                     fi=120.0, tw=side * 40.0)
    return E.final(fix_floor_feet(p))


def _v_stagger(f, prev, base):
    """PALMS+3..40: the grip gone, hands to his ears, a stagger back; bent, swaying."""
    u = smooth((f - (PALMS + 2)) / 8.0)
    p = E.mix(base, P(base, hx=base["hx"] - 0.24, hz=0.58, spine=168, spine_mid=160, chest=154, neck=150, head=150,
                     fL=(base["fL"][0] - 0.16, 0), fR=(base["fR"][0] - 0.3, 30)), u)
    p["fL"], p["fR"] = ((base["fL"][0] - 0.16 * u, 0.0), (base["fR"][0] - 0.3 * smooth((f - 34) / 4.0), 30.0))
    hc = E.head_centre(vp.solve(p))
    for s, side in (("L", 1), ("R", -1)):
        p = arm(vp.solve(p), s, hc + Vector((-0.06, side * 0.26, -0.02)), Vector((-0.3, side * 1.0, -0.5)), fi=60.0, tw=side * 40.0)
    return E.final(fix_floor_feet(p))


# ================================================================ the hero, in the hug and the throw
H_X = [(HUG, 0.02), (18, 0.08), (PALMS + 2, 0.08), (36, 0.14)]
H_Z = [(HUG, 0.62), (12, 0.6), (18, 0.98), (PALMS + 2, 1.0), (35, 0.6), (37, 0.6)]
H_LEAN = [(HUG, -4.0), (16, -20.0), (21, -30.0), (HEADBUTT, -14.0), (27, -8.0), (PALMS, -4.0), (36, 8.0)]


def _h_hug_body(f):
    """The hero caught, lifted, arched back, feet off the floor (legs dangling, kicking), the headbutt's rear and snap."""
    lean = tab(H_LEAN, f)
    rear = _pulse(f, 21, 2, 1.0)
    a = lean_c(lean, back=6.0 * (lean < 0), neck=-12.0 * rear, head=-16.0 * rear)
    p = K.trunk(P(clL=(16.0, 10.0), clR=(16.0, 10.0)), tab(H_X, f), tab(H_Z, f), a)
    off = smooth((f - 11) / 5.0) * (1 - smooth((f - 33) / 3.0))      # the feet off the floor
    for s, ph in (("L", 0.0), ("R", 2.1)):
        kick = 6.0 * math.sin(TAU * (f - 12) / 9.0 + ph) * off
        p["th" + s] = 10.0 - 16.0 * off + kick
        p["sh" + s] = -34.0 * off + kick * 0.6
        p["fp" + s] = p["_fp" + s] = 20.0 + 30.0 * off
        p["tp" + s] = p["_tp" + s] = 10.0 + 20.0 * off
    if off <= 0.02:
        for s, bx, pitch in (("L", 0.3 if f > PALMS else 0.24, 0.0), ("R", -0.02 if f > PALMS else -0.13, 30.0)):
            p = plant(p, s, bx + (tab(H_X, f) if f > PALMS else 0.0), 0.088 if s == "L" else -0.088, pitch, 0.0)
        return fix_floor_feet(guard_feet(p))
    return guard_feet(p)


def headbutt_to(p, Vf, amount):
    """The hero's neck and head brought forward (by up to `amount` of the snap) only until his forehead meets the
    Handler's face (gap -4 mm: the blow)."""
    hv = pick(shapes(Vf, VB), ("head",))

    def g(t):
        q = dict(p)
        q["neck"] -= 14.0 * t
        q["head"] -= 30.0 * t
        return gap(pick(shapes(E.final(q), HB), ("head",)), hv)[0]
    if g(amount) >= -0.004:
        t = amount
    else:
        a, b = 0.0, amount
        if g(0.0) < -0.004:
            b = 0.0
        for _ in range(20):
            m = (a + b) / 2
            if g(m) >= -0.004:
                a = m
            else:
                b = m
        t = a
    q = dict(p)
    q["neck"] -= 14.0 * t
    q["head"] -= 30.0 * t
    return q


def _h_hug_arms(p, f, Vf):
    """The hands: pushing at his shoulders, gripping them, flung wide, the palms clapped onto his ears; then off him."""
    qv, hv = E.bones_world(Vf)
    hc = VB.w(E.head_centre(Vf))
    for s, side in (("L", 1), ("R", -1)):
        his = "clavicle.R" if s == "L" else "clavicle.L"            # (he faces the hero: his right is the hero's left)
        sh_pt = VB.w(hv["upperarm." + his[-1]])
        fit_hand(p, HB, s, sh_pt, [Vector((0.0, side * 0.8, 0.6)), Vector((-0.3, side * 0.6, 0.7)), Vector((0.0, side * 0.4, 0.9))],
                        [Vector((0.0, side * 1.0, -0.5)), Vector((-0.4, side * 1.0, 0.0))], (Vf, VB), want=0.0,
                        keep_out=("head", "neck"), fi=100.0, tw=side * -90.0)
        on_sh, pole_on = FIT[0][2], FIT[0][3]
        wide = joint(p, "upperarm." + s) + Vector((0.05, side * 0.45, 0.05))
        ear = hc + Vector((0.0, side * (0.2625 + 0.07), 0.0))
        T = [(HUG, joint(p, "upperarm." + s) + Vector((0.2, side * 0.1, -0.1))), (14, on_sh), (21, on_sh), (HEADBUTT, on_sh),
             (27, wide), (PALMS, ear), (PALMS + 2, ear), (36, joint(p, "upperarm." + s) + Vector((0.25, side * 0.12, 0.02)))]
        if PALMS - 1 <= f <= PALMS + 2:
            hcv, Rv = K.head_frame(Vf, VB)
            q = fit_hand(p, HB, s, hcv, [Rv @ Vector((0.0, -side * 1.0, 0.0)), Rv @ Vector((0.15, -side * 1.0, 0.1)),
                                        Rv @ Vector((-0.15, -side * 1.0, 0.1))],
                         [Vector((0.0, side * 1.0, -0.5)), Vector((-0.3, side * 1.0, 0.0))], (Vf, VB), want=0.0 if f >= PALMS else 0.04,
                         keep_out=("head", "neck"), fi=20.0, tw=side * -90.0)
            for k in ("ua", "yw_ua", "fa", "yw_fa", "ha", "fi", "tw"):
                p[k + s] = q[k + s]
            continue
        w = tab(T, f)
        pole = pole_on if 14 <= f <= HEADBUTT else Vector((0.0, side * 1.0, -0.5))
        p = arm(p, s, w, pole, fi=(20.0 if PALMS - 2 <= f <= PALMS + 2 else 100.0), tw=side * -90.0)
    return p


def _h_throw(f, Vf):
    """The turn in (his back into the man's belly, the hip under his belt), the lift and bow that throw him."""
    turn = smooth((f - 38) / 7.0)
    xh = tab([(36, 0.14), (41, 0.36), (45, 0.46), (54, 0.46), (60, 0.42)], f)
    zh = tab([(36, 0.6), (45, 0.5), (49, 0.6), (53, 0.6), (58, 0.63)], f)
    bow = tab([(36, 8.0), (45, 18.0), (48, 52.0), (50, 74.0), (52, 70.0), (54, 50.0), (60, 12.0)], f)
    a0 = lean_c(bow, back=4.0, neck=-bow * 0.5, head=-8.0)          # leaning his own way; as he turns, the angles mirror
    a = tuple(x + (360.0 - 2.0 * x) * turn for x in a0)
    p = K.trunk(P(clL=(20.0, 8.0), clR=(20.0, 8.0)), xh, zh, a, tw=180.0 * turn)
    # the feet: the right steps across in front of him and the hips pivot; the left comes round behind
    fr = K.stepped_w([(36, -0.02, -0.088, 30.0, 0.0), (41, 0.5, -0.04, 10.0, 120.0), (45, 0.5, 0.11, 0.0, 180.0), (60, 0.5, 0.11, 0.0, 180.0)], f)
    fl = K.stepped_w([(37, 0.3, 0.088, 0.0, 0.0), (43, 0.3, 0.088, 30.0, 140.0), (46, 0.36, -0.12, 0.0, 180.0), (60, 0.36, -0.12, 0.0, 180.0)], f)
    p = K._apply_step(p, "R", fr, HB)
    p = K._apply_step(p, "L", fl, HB)
    p = guard_feet(p)
    # the arms: one round his waist, the other on his arm, pulling him over; let go as he goes
    qv, hv = E.bones_world(Vf)
    u = smooth((f - 40) / 5.0) * (1 - smooth((f - 52) / 4.0))
    for s, bone, side in (("R", "spine", 1), ("L", "forearm.L", -1)):
        w0 = joint(p, "upperarm." + s) + Vector((0.1, side * 0.4, -0.1))
        if u > 0.01:
            anchor = VB.w(hv[bone])
            dirs = [Vector((0.0, side * 1.0, 0.0)), Vector((0.3, side * 1.0, 0.0)), Vector((0.0, side * 1.0, 0.4))]
            q = fit_hand(p, HB, s, anchor, dirs, [Vector((0.0, side * 1.0, -0.3)), Vector((0.4, side * 1.0, 0.0))], (Vf, VB),
                         want=0.0, keep_out=K.TORSO + ("head", "neck"), fi=110.0, tw=0.0)
            free = arm(dict(p), s, w0, Vector((0.0, side * 1.0, -0.3)), fi=110.0, tw=0.0)
            for k in ("ua", "yw_ua", "fa", "yw_fa", "ha"):
                p[k + s] = free[k + s] + (q[k + s] - free[k + s]) * u
            p["fi" + s], p["tw" + s] = 110.0, 0.0
        else:
            p = arm(p, s, w0, Vector((0.0, side * 1.0, -0.3)), fi=110.0, tw=0.0)
    return E.final(p)


# ================================================================ the Handler, thrown
def _v_loaded(f, Hf, base):
    """Bent over the hero's back as he turns in: the belly on his hips (solved by the shapes)."""
    p = dict(base)
    for k in ("fL", "fR"):
        p.pop(k, None)
    lean = tab([(37, 10.0), (40, 12.0), (46, 22.0)], f)
    a = lean_c(lean, back=6.0, neck=-16.0, head=-10.0)
    for i, b in enumerate(TORSO6):
        p[b] = a[i]
    p["fL"], p["fR"] = base["fL"], base["fR"]
    p = solve_x(p, VB, (Hf, HB), K.TRUNK_B + ("thigh.L", "thigh.R"), K.TRUNK_B + ("thigh.L", "thigh.R"), target=0.002, lo=-0.4, hi=0.5)
    return E.final(fix_floor_feet(p))


# over the hip lying flat across the hero's back (face down, 90), then turned over in front of him as he falls (head down
# beyond the hero's head, 0), onto his back (-90)
FLY_X = [(46, None), (48, 0.4), (50, 0.18), (51, 0.0), (52, -0.34), (53, -0.66), (SLAM, None)]
FLY_Z = [(46, None), (48, 1.1), (50, 1.26), (51, 1.3), (52, 1.22), (53, 0.8), (SLAM, None)]
FLY_A = [(46, None), (48, 118.0), (50, 90.0), (51, 58.0), (52, 10.0), (53, -50.0), (SLAM, -90.0)]


def _v_fly(f, p46, land, Hf=None):
    """Over the hip: his hips up over the hero's back and down in front of him; the body pitching over ~270 degrees,
    the legs flung after it; onto his back (lie's first frame at LAND_X) at SLAM."""
    x46 = VB.w((p46["hx"], 0, 0)).x
    xl = LAND_X
    X = [(46, x46)] + FLY_X[1:-1] + [(SLAM, xl)]
    Z = [(46, p46["hz"] * SCALE)] + FLY_Z[1:-1] + [(SLAM, land["hz"] * SCALE)]
    A = [(46, p46["spine"])] + FLY_A[1:]
    if f >= SLAM:
        return land
    ang = tab(A, f, "lin")
    p = v_trunk(tab(X, f, "lin"), tab(Z, f, "lin") / SCALE, (ang + 4, ang, ang - 4, ang - 8, ang - 14, ang - 18), cl=(-10.0, 20.0))
    for s, k in (("L", 0.0), ("R", 12.0)):
        th = ang - 180.0 + 20.0 + k                                # the legs trailing, then flung over
        p["th" + s], p["sh" + s] = th, th - 30.0
        p["fp" + s] = p["_fp" + s] = 40.0
        p["tp" + s] = p["_tp" + s] = 20.0
        p["ua" + s], p["fa" + s] = ang - 60.0, ang - 30.0
        p["yw_ua" + s] = (1 if s == "L" else -1) * 50.0
        p["fi" + s] = 30.0
    if Hf is not None:
        hs = [x for x in shapes(Hf, HB) if not x[0].startswith(("hand", "fingers", "forearm", "upperarm", "clavicle"))]
        for _ in range(12):
            g = gap(shapes(E.final(p), VB), hs)[0]
            if g >= -0.004:
                break
            p["hz"] += (-g + 0.006) / SCALE
    return E.final(F.settle(E.final(p), CLEAR / SCALE))


# ================================================================ after the throw: designed facing the usual way, then turned
# Both are turned half round from here on (he lies beyond the hero). Each frame is designed with the hero facing +x at
# his root and the Handler END_D in front facing -x (the standard pose tools: planted feet, the engine's own steps), and
# carried into the real frame by turning the pair half round about a vertical: real x = C - design x.
X_END = -0.86                                   # the Handler's hips at the end (world)
C = X_END + END_D - SCALE * END_V["hx"]
DES_VB = Body(END_D, -1, SCALE)


def real_h(Hd):
    return place(turn180(Hd), C)


def real_v(Vd):
    return place(turn180(Vd), (D0 - C + END_D) / SCALE)


def design_h(Hr):
    """A real (turned) frame of the hero back in the design frame."""
    return turn180(place(Hr, -C))


def design_v(Vr):
    return turn180(place(Vr, -(D0 - C + END_D) / SCALE))


def v_hx_at(xw):
    """The design hx that puts the Handler's hips at world (real) x xw."""
    return (END_D - (C - xw)) / SCALE


def kneel_up_v(hx, lean=0.0, head=172.0, neck=168.0):
    """The Handler up on both knees (the shins flat back), the trunk up, the arms hanging (design: facing his own +x)."""
    tr = dict(hips=178 - lean * 0.4, spine=176 - lean * 0.7, spine_mid=174 - lean, chest=172 - lean, neck=neck - lean * 0.6, head=head - lean * 0.4)
    p = P(hx=hx, hz=0.45, clL=(4.0, 2.0), clR=(4.0, 2.0), fiL=40.0, fiR=40.0, **tr)
    for _ in range(3):
        for s_ in ("L", "R"):
            hip = joint(p, "thigh." + s_)
            p = E.kneel_knee(p, s_, hip.x + 0.03, hip.x - 0.28, 0.075, out=0.02)
            p = set_foot(p, s_, 150.0, 0.0, 180.0)
        m = E.lowest(E.final(p), ("thigh.L", "thigh.R", "shin.L", "shin.R"))
        p["hz"] += CLEAR / SCALE - m
    for s_, side in (("L", 1), ("R", -1)):
        sh = joint(p, "upperarm." + s_)
        p = arm(p, s_, sh + Vector((0.1, side * 0.08, -0.42)), Vector((0.0, side * 1.0, -0.2)), fi=40.0, tw=0.0)
    return E.final(p)


def post_v(Vd):
    """A design frame of the Handler carried into the real frame and settled (every frame from the throw on)."""
    return E.final(fix_floor_feet(F.settle(E.final(_clean(real_v(Vd))), CLEAR / SCALE)))


def post_h(Hd):
    """A design frame of the hero, his feet on the floor, carried into the real frame."""
    return real_h(E.final(fix_floor_feet(Hd)))


def _v_after(f, land):
    """SLAM..N: on his back; rolls over onto his face; up onto hands and knees; up onto his knees facing the hero; his head
    pulled down onto the knee, snapped back; he sags onto one knee (through kneel_hurt's own first frame), then is
    pulled up by the collar (END_V)."""
    if f <= 58:                                                   # the bounce, on his back
        b = _pulse(f, 56, 1.5, 1.0)
        p = dict(land)
        p["chest"] += 6.0 * b
        p["head"] += 10.0 * b
        return E.final(F.settle(E.final(p), CLEAR / SCALE))
    prone_t = real_v(place(PRONE0, v_hx_at(LAND_X + 0.02) - PRONE0["hx"]))
    if f <= 68:                                                   # over onto his face (the turn is the roll)
        p = E.mix(land, prone_t, smooth((f - 58) / 10.0))
        return E.final(fix_floor_feet(F.settle(E.final(_clean(p)), CLEAR / SCALE), CLEAR / SCALE))
    keys = _V_DESIGN
    d = E.mix(*_two(keys, f))
    if 76 < f <= 80:
        return E.final(fix_floor_feet(post_v(d), CLEAR / SCALE))
    if f > 76:
        return post_v(d)
    r = real_v(d)
    if f <= 76:
        r = E.mix(prone_t, r, smooth((f - 68) / 8.0)) if f < 76 else r
    return E.final(fix_floor_feet(F.settle(E.final(_clean(r)), CLEAR / SCALE), CLEAR / SCALE))      # (lying, crawling: on it)


def _two(keys, f):
    """The two design keys around frame f and the blend between them (eased)."""
    for i in range(1, len(keys)):
        f0, a = keys[i - 1]
        f1, b = keys[i]
        if f <= f1:
            return a, b, smooth((f - f0) / float(f1 - f0))
    return keys[-1][1], keys[-1][1], 1.0


_V_DESIGN = None


KH0 = vp.frames(E.CLIPS["kneel_hurt"])[0]


def _v_design_keys():
    hx = v_hx_at(-0.9)
    allf = place(ALLF0, hx - ALLF0["hx"])
    kup = kneel_up_v(hx)
    pull = kneel_up_v(hx, lean=40.0, head=128.0, neck=140.0)
    knock = kneel_up_v(hx, lean=-8.0, head=222.0, neck=198.0)
    look = held_v()
    look = E.mix(_clean(KH0), _clean(look), 0.55)
    return [(68, allf), (76, allf), (84, kup), (86, kup), (KNEE, pull), (93, knock), (101, _clean(KH0)), (104, _clean(KH0)),
            (110, look), (GRAB + 2, END_V), (N, END_V)]


def face_point(Vd):
    """The front of his face (design frame): where the knee lands."""
    hc, R = K.head_frame(Vd, DES_VB)
    return hc + (R @ Vector((1.0, 0.0, -0.25))).normalized() * (0.21 * SCALE)


def _h_design(f, Vd):
    """The hero after the throw (design frame): back on guard, watching him get up; in, the hands on the back of his head,
    the knee up into his face (KNEE); off him, set; down onto his right knee; the fist in his collar, the other cocked."""
    G = c4.G
    if f >= GRAB + 2:
        return held_h(Vd, DES_VB)                                # (the hold's own first frame)
    if f <= 84 or f >= 95:
        keys = [(56, _H56), (62, G(hx=-0.42, fL=(-0.2, 0), fR=(-0.56, 38))), (80, G(hx=-0.38, fL=(-0.2, 0), fR=(-0.56, 38), head=166)),
                (85, G(hx=-0.12, hz=0.62, fL=(0.1, 0), fR=(-0.3, 50), liftL=0.05, uaL=80, faL=110, uaR=80, faR=110, fiL=60, fiR=60)),
                (95, G(hx=-0.12, fL=(0.1, 0), fR=(-0.3, 40), uaL=40, faL=120, uaR=30, faR=110, fiL=90, fiR=120)),
                (100, G(hx=-0.46, fL=(-0.22, 0), fR=(-0.6, 38), uaL=14, faL=40, uaR=12, faR=50, fiL=90, fiR=150, head=160)),
                (104, G(hx=-0.46, fL=(-0.22, 0), fR=(-0.6, 38), uaL=14, faL=40, uaR=12, faR=50, fiL=90, fiR=150, head=158)),
                (111, P(END_H, fL=(0.26, 0), fR=(-0.24, 75), uaL=30, faL=70, haL=70, yw_uaL=0, yw_faL=0, twL=0, fiL=90,
                        uaR=-10, faR=40, haR=40, yw_uaR=0, yw_faR=0, twR=0, fiR=150)), (N, END_H)]
        solved = [(k, vp.solve(q), "smooth") for k, q in keys]
        p = vp.sample(solved, f)
        if f >= 111:
            # the fist to his collar and the other cocked: from the kneel's arms into END_H's, once his head is up
            p = E.mix(vp.solve(p), END_H, smooth((f - 111) / float(GRAB + 2 - 111)))
            if f >= GRAB:
                w = collar_of(Vd, DES_VB) + Vector((-0.04, 0.0, 0.05))
                p = arm(_clean(p), "L", w, Vector((-0.2, 1.0, -0.5)), fi=130.0, tw=-80.0)
                p["haL"] = p["faL"] - 10
        return E.final(fix_floor_feet(p))
    # 85..93: hands on the back of his head, pulled down onto the rising right knee
    u = smooth((f - 85) / 3.0)
    p = vp.solve(G(hx=-0.1 + 0.03 * u, hz=0.63 + 0.03 * _pulse(f, KNEE, 1.5, 1.0), spine=170, spine_mid=166, chest=160, neck=154, head=160,
                   fL=(0.1, 20.0 * _pulse(f, KNEE, 2, 1.0)), fR=(-0.3, 50)))
    if f >= 87:
        k = smooth((f - 86) / (KNEE - 86)) * (1 - smooth((f - KNEE - 1) / 3.0))
        fp = face_point(Vd)
        hip = joint(p, "thigh.R")
        knee = hip.lerp(fp - Vector((0.072, 0, 0.02)), 1.0)
        knee = hip + (knee - hip).normalized() * THIGH
        ank = knee + Vector((-0.12, 0.0, -0.28)).normalized() * SHIN
        pk = E.leg_to(dict(p), "R", knee, ank)
        set_foot(pk, "R", 40.0, 0.0, 30.0)
        for kk in ("thR", "yw_thR", "shR", "yw_shR"):
            p[kk] = p.get(kk, 0.0) + (pk[kk] - p.get(kk, 0.0)) * k
        p.pop("fR", None)
        p = set_foot(p, "R", 40.0 * k, 0.0, 30.0 * k)
    hv = pick(shapes(Vd, DES_VB), ("head",))
    for _ in range(12):
        if gap(pick(shapes(E.final(p), HB), ("head", "neck")), hv)[0] >= 0.0:
            break
        p["head"] += 4.0
        p["neck"] += 2.0
    hc, R = K.head_frame(Vd, DES_VB)
    for s_, side in (("L", 1), ("R", -1)):
        dirs = [R @ Vector((-0.5, side * 0.6, 0.6)), R @ Vector((-0.2, side * 0.8, 0.5)), R @ Vector((-0.7, side * 0.4, 0.5))]
        q = fit_hand(p, HB, s_, hc, dirs, [Vector((-0.2, side * 1.0, -0.6)), Vector((0.2, side * 1.0, -0.2))], (Vd, DES_VB),
                     want=0.0, keep_out=("head",), fi=110.0, tw=side * -90.0)
        w0 = joint(p, "upperarm." + s_) + Vector((0.25, side * 0.1, 0.0))
        held = joint(q, "hand." + s_)
        off = smooth((f - KNEE - 1) / 3.0)                            # let go: out and up, off his head
        w = w0.lerp(held, u) + (Vector((-0.1, side * 0.35, 0.2)) * off if f > KNEE else Vector())
        p = arm(p, s_, w, Vector((-0.2, side * 1.0, -0.6)), fi=110.0 * u * (1 - off), tw=side * -90.0)
    return E.final(guard_feet(p))


_H56 = None


def _broken_grip():
    global _V_DESIGN, _H56
    _V_DESIGN = _v_design_keys()
    V = _v_lunge()
    H = [None] * (N + 1)
    G = c4.G
    hk = [(0, IDLE0, "lin"), (6, vp.solve(G(hx=0.02, head=176, uaL=70, faL=120, uaR=50, faR=120, fiL=90, fiR=90)), "smooth"),
          (9, vp.solve(G(hx=0.02, head=180, chest=172, uaL=80, faL=110, uaR=70, faR=110, fiL=60, fiR=60)), "smooth")]
    for f in range(HUG):
        H[f] = E.final(fix_floor_feet(vp.sample(hk, f)))
    # the hug, the lift, the headbutt and the palms
    for f in range(HUG, 37):
        hb = E.final(_h_hug_body(f))
        if f <= PALMS + 2:
            vf = _v_hug(f, hb, V[-1])
        else:
            vf = _v_stagger(f, V[-1], V[PALMS + 2])
        V.append(vf)
        snap = _pulse(f, HEADBUTT, 1.5, 1.0)
        if snap > 0.02:
            hb = E.final(headbutt_to(hb, vf, 2.5 * snap))
        H[f] = E.final(_h_hug_arms(hb, f, vf))
    # the turn in and the throw
    for f in range(37, 61):
        H[f] = _h_throw(f, V[f - 1] if f - 1 < len(V) else V[-1])
        if f < len(V):
            continue
        if f <= 46:
            V.append(_v_loaded(f, H[f], V[36]))
        else:
            land = place(LIE0, VB.c((LAND_X, 0, 0)).x - LIE0["hx"])
            V.append(_v_fly(f, V[46], land, H[f]) if f < SLAM else _v_after(f, land))
    land = place(LIE0, VB.c((LAND_X, 0, 0)).x - LIE0["hx"])
    for f in range(len(V), N + 1):
        V.append(_v_after(f, land))
    # the hero after the throw, designed against the Handler's design frames
    _H56 = design_h(H[56])
    for f in range(56, N + 1):
        Vd = E.mix(*_two(_V_DESIGN, f)) if f >= 68 else design_v(V[f])
        hd = post_h(_h_design(f, Vd))
        H[f] = hd if f > 60 else E.final(E.mix(H[f], hd, smooth((f - 55) / 5.0)))
    return H, V


# ================================================================ the hold (the interrogation): both breathing, the grip on
HOLD_N = 72


def _hold():
    Hh, Vh = [], []
    for f in range(HOLD_N + 1):
        u = f / float(HOLD_N)
        t = 0.5 - 0.5 * math.cos(TAU * u * 3)                     # three breaths a loop
        sway = math.sin(TAU * u) * 0.8 + 0.2 * math.sin(TAU * u * 2)
        vd = held_v(t=t, sway=sway)
        hd = held_h(vd, DES_VB, t=0.5 - 0.5 * math.cos(TAU * u * 4))
        Hh.append(post_h(hd))
        Vh.append(post_v(vd))
    return Hh, Vh


# ================================================================ the clips
CLIPS = {}
GRIP_CONTACTS = [
    ("hugL", "handL", "trunk", "vh"),          # his hands at the small of the hero's back
    ("faceIn", "head", "trunk", "vh"),         # his face in the hero's chest
    ("butt", "head", "head", "hv"),            # the headbutt (heads)
    ("palmL", "handL", "head", "hv"),          # the palms on his ears
    ("palmR", "handR", "head", "hv"),
    ("hip", "trunk", "trunk", "hv"),           # the hero's back and hip under his belly
    ("knee", "legR", "head", "hv"),            # the knee in his face
    ("collar", "handL", "chest", "hv"),        # the fist in his collar
]


def _build():
    H, V = _broken_grip()
    note = ("BROKEN GRIP: the bear hug, lifted; the headbutt and the palms on both ears; turned in, the hip throw flat "
            "onto the concrete; up on his knees, the knee in his face; down on a knee, the fist in his collar")
    CLIPS["fin_handler"] = K.pair_clip(H, HUG, note, view=(-0.15, 0.95, 3.9), partner=("fin_handler_v", D0, -1, 0, None, SCALE))
    CLIPS["fin_handler_v"] = K.pair_clip(V, HUG, "BROKEN GRIP: the Handler (scaled 1.25): the hug, thrown, kneed, held by the collar")
    K.REPORTS["fin_handler"] = (H, V, HB, VB, GRIP_CONTACTS, (HUG, HEADBUTT, PALMS, SLAM, KNEE, GRAB))
    Hh, Vh = _hold()
    CLIPS["fin_handler_hold"] = K.pair_clip(Hh, None, "BROKEN GRIP held: on a knee, the fist in his collar, the other cocked (loop)",
                                            view=(-0.4, 0.75, 2.2), partner=("fin_handler_hold_v", D0, -1, 0, None, SCALE))
    CLIPS["fin_handler_hold_v"] = K.pair_clip(Vh, None, "BROKEN GRIP held: the Handler held up by his collar, dazed (loop)")
    for n in ("fin_handler_hold", "fin_handler_hold_v"):
        CLIPS[n]["loop"] = True
    K.REPORTS["fin_handler_hold"] = (Hh, Vh, HB, VB, GRIP_CONTACTS[-1:], ())


_build()
