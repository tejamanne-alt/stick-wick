"""THE WARDEN's finisher, THE BELL (chapter 6, the fortress great hall): the hero's clip and the Warden's, a pair.

    /home/user/.venv-blender/bin/python tools/blender/v4_fin_warden.py [--every=N]     the pair's report

  fin_warden     the hero: inside the haymaker, the spinning back elbow across the jaw; the teep into the belly;
                 the leap and the 12-to-6 elbow down on the crown of the bowed head; down, standing over him
  fin_warden_v   the Warden (scale 1.22): the last wild haymaker; the head snapped round, half turned; doubled over
                 the teep; the elbow on the crown; the legs go and he topples back onto his back: lie, alive

THE PAIR (both clips the same length; each in its own frame, facing +x; the game plays them together)
  The hero's root at x = 0 facing +x, the Warden's at x = D facing -x, his body (and his clip's motion) scaled
  by S. Every contact is designed and measured on the two bodies as the game shows them: the Warden's shapes
  scaled by S about his root. A point (x, y, z) of his clip is (D - S x, -S y, S z) in the hero's frame.

The measuring kit (also v4_fin_voss's): the bodies' exact shapes (v4_escape.PRIMS: the spheres and capsules
v4_rig.build_mesh makes them of) placed in the world; `gap` is the clearance between two sets of them (< 0: how
deep one goes into the other), from signed distances at points spread over every shape's surface."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

import numpy as np

import build_stickman as bs
import v4_pose as vp
import v4_rig as r4
from v4_pose import P

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (every clip module, the way the build loads them; this one with them)
    import v4_fin_warden
    every = 0
    for a in sys.argv:
        if a.startswith("--every="):
            every = int(a.split("=", 1)[1])
    v4_fin_warden.report(every)
    sys.exit(0)

import v4_clips as c4                   # (v4_clips loads this module last: the guard, the clips, the floor are there)
import v4_escape as E
import v4_floor as F

CLEAR = E.CLEAR
TAU = 2 * math.pi


# ================================================================ the measuring kit
def _fib(n):
    i = np.arange(n) + 0.5
    ph = np.arccos(1 - 2 * i / n)
    th = math.pi * (1 + 5 ** 0.5) * i
    return np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1)


SPH = _fib(48)
CAP = _fib(20)


def place(v, x0=0.0, face=1, s=1.0):
    """A point of a man's clip (his own frame) -> the hero's frame: his root at x0, facing `face`, scaled s."""
    return Vector((x0 + face * s * v.x, face * s * v.y, s * v.z))


def unplace(v, x0=0.0, face=1, s=1.0):
    return Vector(((v.x - x0) * face / s, (v.y * face) / s, v.z / s))


def shapes(p, x0=0.0, face=1, s=1.0, bones=None):
    """A solved frame's shapes in the hero's frame: [(bone, 'e', centre, R, radii) | (bone, 'c', head, tail, r)]."""
    q, heads = E.bones_world(p)
    M = np.diag([float(face), float(face), 1.0])
    out = []

    def pl(v):
        return np.array((x0 + face * s * v.x, face * s * v.y, s * v.z))
    for n in (bones or r4.ORDER):
        rh = E.REST_HEAD[n]
        Rq = np.array(q[n].to_matrix())
        for pr in E.PRIMS[n]:
            if pr[0] == "e":
                out.append((n, "e", pl(heads[n] + q[n] @ (pr[1] - rh)), M @ Rq, np.array(pr[2]) * s))
            else:
                _k, h, t, r, _ch, _ct = pr
                out.append((n, "c", pl(heads[n] + q[n] @ (h - rh)), pl(heads[n] + q[n] @ (t - rh)), r * s))
    return out


def _sdf(pts, sh):
    if sh[1] == "e":
        _n, _k, c, R, rad = sh
        loc = (pts - c) @ R
        k0 = np.linalg.norm(loc / rad, axis=1)
        k1 = np.linalg.norm(loc / (rad * rad), axis=1)
        return k0 * (k0 - 1.0) / np.maximum(k1, 1e-9)
    _n, _k, H, T, r = sh
    ab = T - H
    t = np.clip((pts - H) @ ab / max(1e-12, ab @ ab), 0.0, 1.0)
    return np.linalg.norm(pts - (H + t[:, None] * ab), axis=1) - r


def _samples(sh):
    if sh[1] == "e":
        _n, _k, c, R, rad = sh
        return c + (SPH * rad) @ R.T
    _n, _k, H, T, r = sh
    ab = T - H
    L = float(np.linalg.norm(ab))
    a = ab / max(L, 1e-9)
    u = np.cross(a, (0.0, 0.0, 1.0) if abs(a[2]) < 0.9 else (1.0, 0.0, 0.0))
    u /= np.linalg.norm(u)
    v = np.cross(a, u)
    k = max(2, int(L / max(0.6 * r, 0.01)) + 2)
    ang = np.linspace(0, TAU, 14, endpoint=False)
    ring = np.cos(ang)[:, None] * u + np.sin(ang)[:, None] * v
    pts = [H + t * ab + r * ring for t in np.linspace(0.0, 1.0, k)]
    pts += [H + r * CAP, T + r * CAP]
    return np.concatenate(pts)


def gap(A, B):
    """The clearance between two sets of shapes (m; < 0: the depth one goes into the other), and where:
    (gap, bone of A, bone of B, the point)."""
    best = (1e9, None, None, None)
    for X, Y, flip in ((A, B, False), (B, A, True)):
        for sx in X:
            pts = _samples(sx)
            for sy in Y:
                d = _sdf(pts, sy)
                i = int(np.argmin(d))
                if d[i] < best[0]:
                    best = (float(d[i]), sy[0] if flip else sx[0], sx[0] if flip else sy[0], pts[i])
    return best


def bones_of(*groups):
    out = []
    for g in groups:
        out += list(GROUPS.get(g, (g,)))
    return tuple(out)


GROUPS = {"armL": ("upperarm.L", "forearm.L", "hand.L", "fingers.L"), "armR": ("upperarm.R", "forearm.R", "hand.R", "fingers.R"),
          "legL": ("thigh.L", "shin.L", "foot.L", "toes.L"), "legR": ("thigh.R", "shin.R", "foot.R", "toes.R"),
          "elbowR": ("upperarm.R", "forearm.R"), "elbowL": ("upperarm.L", "forearm.L"),
          "handR": ("hand.R", "fingers.R"), "handL": ("hand.L", "fingers.L"), "footR": ("foot.R", "toes.R"), "footL": ("foot.L", "toes.L"),
          "trunk": ("hips", "spine", "spine_mid", "chest", "neck", "clavicle.L", "clavicle.R"), "head": ("head",),
          "belly": ("spine", "spine_mid", "hips"), "chest": ("chest", "spine_mid"),
          "body": tuple(r4.ORDER)}


def pair_gap(hp, vp_, D, S, a="body", b="body"):
    """The gap between the hero (frame hp, his `a` parts) and the man (frame vp_, root at D facing -x, scale S; `b`)."""
    return gap(shapes(hp, bones=bones_of(a)), shapes(vp_, D, -1, S, bones_of(b)))


def floor_low(p, s=1.0):
    """The lowest point of a frame (scaled), per part group, against the floor."""
    lb = E.lows(p)
    return {g: s * min(lb[b][0] for b in bones) for g, bones in F.GROUPS}


def springs(frames, chans=(("neck", 9.0, 0.55), ("head", 7.0, 0.5))):
    """The head and the neck riding on the chest a beat late (the engine's overlap, on frames we make ourselves)."""
    sp = {}
    out = []
    for f, p in enumerate(frames):
        p = dict(p)
        for ch, hz, dmp in chans:
            if ch in p:
                s_ = sp.setdefault(ch, vp.Spring(hz, dmp))
                p[ch] = s_.step(p[ch], 1.0 / 30)
        out.append(p)
    return out


def tab(T, f, ease="smooth"):
    """A table [(frame, value), ...] at frame f (numbers or tuples), eased per segment (a 3rd entry names it)."""
    if f <= T[0][0]:
        return T[0][1]
    for i in range(1, len(T)):
        f0, a = T[i - 1][0], T[i - 1][1]
        f1, b = T[i][0], T[i][1]
        e = T[i][2] if len(T[i]) > 2 else ease
        if f <= f1:
            w = vp.ease(e, (f - f0) / float(f1 - f0))
            if isinstance(a, tuple):
                return tuple(x + (y - x) * w for x, y in zip(a, b))
            return a + (b - a) * w
    return T[-1][1]


def pivot_leg(p, s, ball_x, pitch, yaw, knee=None):
    """A leg standing on the ball of its foot, the foot turned `yaw` about the ball (a pivot), the knee bent the way
    the foot points (or towards `knee`, a direction): solved in 3D so it turns with the body."""
    side = 1 if s == "L" else -1
    sl = vp.BASE + math.radians(pitch)
    hl = vp.FOOT_LEN * math.cos(sl)
    y = side * r4.LY
    a = math.radians(yaw)
    ankle = Vector((ball_x - hl * math.cos(a), y - hl * math.sin(a), vp.BALL_Z + vp.FOOT_LEN * math.sin(sl)))
    pole = knee or Vector((math.cos(a), math.sin(a), 0.25))
    p = E.leg_ik(p, s, ankle, pole)
    p["fp" + s], p["tp" + s], p["yw_ft" + s] = pitch, 0.0, yaw
    p.pop("_fp" + s, None)
    p.pop("_tp" + s, None)
    return p


def pair_report(clips, hero, man, D_, S_, hits, every=0):
    """A pair's table: the floor under both (the man scaled), each blow's gap through its hold, and the deepest any
    part of one goes into the other on every other frame (the opening and the blows aside)."""
    H, M = vp.frames(clips[hero]), vp.frames(clips[man])
    n = len(H) - 1
    print(f"{hero} / {man}: {n} frames, the man x{S_} at {D_} m facing the hero")
    held = set()
    for f, hold, a, b, what in hits:
        gs = [pair_gap(H[k], M[k], D_, S_, a, b) for k in range(f, f + hold + 1)]
        held |= set(range(f - 1, f + hold + 2))
        print(f"  HIT f{f} ({what}): {a} on his {b}: gap {gs[0][0] * 1000:+.1f} mm ({gs[0][1]} / {gs[0][2]}); "
              f"held to f{f + hold}: {' '.join(f'{g[0] * 1000:+.1f}' for g in gs[1:])} mm")
    worst = (1.0, 0, None)
    lowh, lowm = (1.0, 0, ""), (1.0, 0, "")
    for f in range(n + 1):
        g = pair_gap(H[f], M[f], D_, S_)
        if f not in held and g[0] < worst[0]:
            worst = (g[0], f, g[1:3])
        fh, fm = floor_low(H[f]), floor_low(M[f], S_)
        a_, b_ = min((v, k) for k, v in fh.items()), min((v, k) for k, v in fm.items())
        lowh = min(lowh, (a_[0], f, a_[1]))
        lowm = min(lowm, (b_[0], f, b_[1]))
        if every and f % every == 0:
            print(f"   f{f:<3d} gap {g[0] * 1000:+7.1f} mm {g[1]}/{g[2]:12s} floor: hero {a_[0] * 1000:+5.1f} mm ({a_[1]}), "
                  f"man {b_[0] * 1000:+5.1f} mm ({b_[1]})")
    print(f"  bodies: the deepest outside the blows {worst[0] * 1000:+.1f} mm at f{worst[1]} {worst[2]}")
    print(f"  floor: the hero's lowest {lowh[0] * 1000:+.1f} mm at f{lowh[1]} ({lowh[2]}); the man's {lowm[0] * 1000:+.1f} mm at f{lowm[1]} ({lowm[2]})")
    for k, f in (("start", 0), ("end", n)):
        h, m = H[f], M[f]
        print(f"  {k}: the hero's hips at x {h['hx']:+.3f}; the man's at x {D_ - S_ * m['hx']:+.3f} (his own frame {m['hx']:+.3f})")


# ================================================================ THE BELL
# Frames at 30 fps. The pair is designed in the hero's frame (the Warden's root at D, facing -x, scaled S).
#   0-8     the Warden, rocked (the game hands over from hit_front), gathers himself: the right arm cocked way back
#   8-15    THE LAST WILD HAYMAKER: a lunging step, the fist looping round at head height; the hero steps in under
#           it, ducking, his back turning (the spin on the ball of his lead foot)
#   H1      the spinning back elbow across the Warden's jaw, the hero's whole turn behind it (hit-stop)
#   21-34   the Warden's head snaps round, he staggers away half turned; the hero comes round, back on guard
#   H2      the teep: the ball of the rear foot driven into his belly (hit-stop); he doubles over, driven back
#   46-H3   the hero gathers and leaps; the right elbow up at twelve o'clock, then down to six, his weight behind it,
#           onto the crown of the bowed head: THE BELL (the long hold)
#   73-100  the Warden's legs go: he sags, his head lolls back, and he topples back onto his back; the hero lands
#           and stands over him, at the soles of his feet
#   100-N   the Warden settles onto lie's first frame (alive: breathing); the hero, still over him, lets the guard down
S, D = 1.22, 1.45                         # the Warden's scale; the roots' distance at frame 0 (m, the hero's frame)
N, H1, H2, H3 = 112, 18, 40, 66
HOLD = {H1: 3, H2: 3, H3: 7}              # frames each hit holds still (the clip's own hit-stop)
G = c4.G
STAGGER = G(head=206, neck=184, chest=178, spine_mid=176, spine=178, hx=-0.05, uaL=46, faL=126, uaR=12, faR=140,
            fL=(0.18, 0))                 # hit_front's rocked frame (the game's hand-over), the step set down


def _warden_keys():
    """The Warden in his own frame (facing +x, the hero D / S in front of him)."""
    return [
        (0, STAGGER, "lin"),
        (4, G(hx=-0.07, hz=0.62, head=192, neck=176, chest=174, spine_mid=176, tw_hips=-14, tw_spine=-18, tw_chest=-24,
              uaL=56, faL=118, uaR=30, faR=150, yw_uaR=-24, fL=(0.18, 0), fR=(-0.16, 24)), "out"),           # a roar: gathering himself
        (8, G(hx=-0.09, hz=0.61, head=170, neck=166, chest=178, spine_mid=180, tw_hips=-30, tw_spine=-38, tw_spine_mid=-44, tw_chest=-50,
              uaL=44, faL=96, yw_faL=-10, fiL=110, twL=-10, uaR=100, faR=176, haR=176, yw_uaR=-140, yw_faR=-80, twR=40, clR=(-26, 24),
              spine=186, fL=(0.18, 0), fR=(-0.18, 16)), "smooth"),                                          # the elbow cocked way back and wide, leaning back
        (11, G(hx=0.02, hz=0.62, head=166, neck=160, chest=164, spine_mid=170, tw_hips=-2, tw_spine=-12, tw_spine_mid=-22, tw_chest=-30,
               uaL=30, faL=70, fiL=120, uaR=100, faR=140, yw_uaR=-100, yw_faR=-30, twR=60, clR=(-8, 24),
               fL=(0.38, 0), liftL=0.05, fR=(-0.18, 52)), "in"),                                            # the lunge: the lead foot steps in
        (13, G(hx=0.15, hz=0.6, head=160, neck=150, chest=150, spine_mid=162, spine=170, tw_hips=36, tw_spine=44, tw_spine_mid=52, tw_chest=60,
               uaL=14, faL=50, uaR=112, faR=118, haR=118, yw_uaR=-16, yw_faR=72, twR=92, clR=(44, 24), fiR=175,
               fL=(0.42, 0), fR=(-0.18, 70)), "in3"),                                                       # the fist loops over the ducking hero
        (16, G(hx=0.22, hz=0.57, head=152, neck=142, chest=140, spine_mid=152, spine=162, tw_hips=52, tw_spine=60, tw_spine_mid=68, tw_chest=78,
               uaL=24, faL=90, uaR=106, faR=116, yw_uaR=22, yw_faR=104, twR=80, clR=(40, 22),
               fL=(0.42, 0), fR=(-0.18, 70)), "out"),                                                       # spent: carried round, falling in
        (H1, G(hx=0.235, hz=0.55, head=142, neck=130, chest=128, spine_mid=142, spine=156, tw_hips=55, tw_spine=63, tw_spine_mid=71, tw_chest=81,
               uaL=22, faL=88, uaR=92, faR=110, yw_uaR=26, yw_faR=106, twR=78, clR=(34, 17),
               fL=(0.42, 0), fR=(-0.18, 70)), "out"),                                                       # H1: into the elbow
        (H1 + 3, G(hx=0.235, hz=0.55, head=143, neck=131, chest=129, spine_mid=142, spine=156, tw_hips=55, tw_spine=63, tw_spine_mid=72, tw_chest=82,
                   tw_head=88, uaL=22, faL=88, uaR=92, faR=110, yw_uaR=26, yw_faR=106, twR=78, clR=(34, 17),
                   fL=(0.42, 0), fR=(-0.18, 70)), "lin"),                                                   # (the hit-stop)
        (H1 + 6, G(hx=0.2, hz=0.6, head=196, neck=176, chest=158, spine_mid=160, spine=168, tw_hips=64, tw_spine=76, tw_spine_mid=90, tw_chest=104,
                   tw_neck=130, tw_head=150, uaL=40, faL=70, uaR=50, faR=80, yw_uaR=40, yw_faR=80, fiL=40, fiR=40, clL=(-6, 20), clR=(0, 20),
                   fL=(0.42, 0), fR=(-0.12, 30)), "out3"),                                                  # the head snapped round, the body after it
        (30, G(hx=0.12, hz=0.6, head=184, neck=170, chest=164, spine_mid=168, spine=172, tw_hips=70, tw_spine=80, tw_spine_mid=92, tw_chest=100,
               tw_neck=120, tw_head=128, uaL=30, faL=50, uaR=24, faR=40, fiL=40, fiR=40,
               fL=(0.26, 0), liftL=0.04, fR=(-0.12, 20)), "out"),                                           # staggering away, half turned
        (35, G(hx=0.08, hz=0.6, head=172, neck=164, chest=162, spine_mid=166, spine=172, tw_hips=36, tw_spine=38, tw_spine_mid=40, tw_chest=42,
               tw_neck=46, tw_head=50, uaL=16, faL=40, yw_uaL=16, uaR=14, faR=34, yw_uaR=-16, fiL=50, fiR=50,
               fL=(0.26, 0), fR=(-0.16, 20), liftR=0.03), "smooth"),                                        # turning back to him, dazed
        (H2, G(hx=0.07, hz=0.58, head=166, neck=160, chest=160, spine_mid=164, spine=170, tw_hips=14, tw_spine=14, tw_spine_mid=16, tw_chest=18,
               tw_neck=20, tw_head=22, uaL=12, faL=36, yw_uaL=24, yw_faL=20, uaR=10, faR=30, yw_uaR=-24, yw_faR=-20, fiL=60, fiR=60,
               fL=(0.26, 0), fR=(-0.16, 20)), "smooth"),                                                    # H2: the teep lands
        (H2 + 3, G(hx=0.068, hz=0.58, head=164, neck=158, chest=158, spine_mid=162, spine=169, tw_hips=13, tw_spine=13, tw_spine_mid=15, tw_chest=17,
                   tw_neck=19, tw_head=21, uaL=14, faL=40, yw_uaL=24, yw_faL=20, uaR=12, faR=34, yw_uaR=-24, yw_faR=-20, fiL=60, fiR=60,
                   fL=(0.26, 0), fR=(-0.16, 20)), "lin"),
        (H2 + 7, P(c4.G(), hx=-0.12, hz=0.54, spine=140, spine_mid=128, chest=116, neck=112, head=118, tw_hips=6, tw_spine=6, tw_spine_mid=6,
                   tw_chest=6, tw_neck=6, tw_head=6, uaL=20, faL=80, uaR=16, faR=76, fiL=140, fiR=140, clL=(28, -10), clR=(28, -10),
                   fL=(0.22, 0), fR=(-0.3, 20), liftR=0.03), "out3"),                                       # folded round it, driven back
        (54, P(c4.G(), hx=-0.24, hz=0.52, spine=136, spine_mid=124, chest=112, neck=108, head=114, tw_hips=4, tw_chest=4, tw_head=4,
               uaL=12, faL=92, uaR=10, faR=88, fiL=150, fiR=150, clL=(28, -10), clR=(28, -10),
               fL=(0.06, 0), liftL=0.03, fR=(-0.34, 24)), "out"),                                           # a stumble back, doubled
        (60, P(c4.G(), hx=-0.22, hz=0.5, spine=134, spine_mid=120, chest=106, neck=102, head=108, tw_hips=2, tw_chest=2, tw_head=2,
               uaL=14, faL=94, uaR=12, faR=90, fiL=150, fiR=150, clL=(28, -10), clR=(28, -10),
               fL=(0.06, 0), fR=(-0.34, 24)), "smooth"),                                                    # gasping, the head bowed
        (H3, P(c4.G(), hx=-0.2, hz=0.49, spine=134, spine_mid=120, chest=106, neck=102, head=108, tw_hips=0, tw_chest=0, tw_head=0,
               uaL=14, faL=94, uaR=12, faR=90, fiL=150, fiR=150, clL=(28, -10), clR=(28, -10),
               fL=(0.06, 0), fR=(-0.34, 24)), "smooth"),                                                    # H3: the elbow on the crown
        (H3 + 7, P(c4.G(), hx=-0.205, hz=0.485, spine=133, spine_mid=119, chest=104, neck=99, head=104, tw_hips=0, tw_chest=0, tw_head=0,
                   uaL=10, faL=60, uaR=8, faR=56, fiL=90, fiR=90, clL=(24, -12), clR=(24, -12),
                   fL=(0.06, 0), fR=(-0.34, 24)), "out"),                                                   # (held) driven down by it
        (78, P(c4.G(), hx=-0.24, hz=0.4, spine=162, spine_mid=160, chest=158, neck=150, head=150, tw_hips=0, tw_chest=4, tw_head=-10,
               uaL=4, faL=20, uaR=2, faR=16, fiL=50, fiR=50, clL=(4, -14), clR=(4, -14),
               fL=(0.06, 0), fR=(-0.34, 30)), "in"),                                                        # the legs go
        (84, P(c4.G(), hx=-0.32, hz=0.3, spine=196, spine_mid=200, chest=204, neck=212, head=226, tw_hips=0, tw_chest=6, tw_head=-14,
               uaL=30, faL=50, uaR=26, faR=46, fiL=40, fiR=40, clL=(-6, 10), clR=(-6, 10),
               fL=(0.06, 0), fR=(-0.34, 40)), "in"),                                                        # sagging back, the head lolling
        (89, P(F.LIE0, hx=-0.5, hz=0.2, hips=232, spine=236, spine_mid=238, chest=240, neck=236, head=232, tw_head=-16,
               thL=88, shL=20, yw_thL=6, thR=92, shR=26, yw_thR=-4, fpL=-20, fpR=-20, tpL=-20, tpR=-20,
               uaL=70, faL=96, yw_uaL=30, uaR=70, faR=96, yw_uaR=-40, fiL=40, fiR=40), "in"),                # onto his backside
        (93, P(F.LIE0, hx=HX_END - 0.02, hz=0.18, hips=266, spine=268, spine_mid=268, chest=268, neck=262, head=246, tw_head=-17,
               thL=82, shL=70, thR=84, shR=74, fpL=-40, fpR=-40, tpL=-40, tpR=-40), "in"),                   # onto his back, the legs coming down
        (96, P(F.LIE0, hx=HX_END, head=266), "out"),                                                       # the head bounces
        (LIE_F, P(F.LIE0, hx=HX_END), "smooth"),
        (N, P(F.LIE0, hx=HX_END), "lin"),
    ]


HX_END, LIE_F = -0.56, 100                # where he lies (his hips, his own frame), and from when (lie's own frames)


def _warden():
    spec = c4.clip(N, _warden_keys(), note="the Warden (x1.22): the last haymaker, the elbow, the teep, the bell, down on his back",
                   shift=True)
    fr = vp.frames(spec)
    # lying: lie's own frames (a breath: he's alive), at his end shift; the last IS lie's first there
    lie = []
    for f in range(LIE_F, N + 1):
        u = (f - LIE_F) / float(N - LIE_F)
        b = 0.85 * math.sin(math.pi * u) ** 2
        q = E.final(E.lie_pose(breath=b, fi=(40 + 3 * math.sin(1.0), 40.0)))
        q["hx"] += HX_END
        lie.append(q)
    fr = fr[:LIE_F] + lie
    # the floor: from the legs going, every frame lifted onto it where something is under (v4_floor.settle)
    out = []
    for f, p in enumerate(fr):
        if 70 <= f < LIE_F:
            p = F.settle(p)
            for s_ in ("L", "R"):                   # the legs he sits and lies back on: the heels rest on the floor
                lb = E.lows(p)
                if f >= 84 and p.get("f" + s_) is None and min(lb[k + s_][0] for k in ("foot.", "toes.", "shin.")) < CLEAR - 0.001:
                    p = F.lift_leg(p, s_)
            p = F.clean(p)
        elif f < 70:
            p = step_guard(p)
        out.append(p)
    spec["baked"] = out
    return spec


# ---------------------------------------------------------------- the hero
from v4_near import _turned  # noqa: E402  (a pose turned about the vertical: every twist and yaw with it)

IDLE0 = vp.frames(c4.CLIPS["idle"])[0]
PRESS = 0.004                             # how far a blow sinks in at its hit frame (and twice that by the end of the hold)


def chest_frame(p):
    q, pos = vp.world(E.final(p))
    return pos["chest"], q["chest"]


def wrists_of(p):
    """The wrists of a pose, in its chest's own frame."""
    c, qc = chest_frame(p)
    _q, h = E.bones_world(E.final(p))
    return {s: qc.inverted() @ (h["hand." + s] - c) for s in ("L", "R")}


def arm_chest(p, s, off, pole):
    """An arm by IK: the wrist at `off` in the chest's frame, the elbow bent towards `pole` (also in its frame)."""
    c, qc = chest_frame(p)
    return E.arm_ik(p, s, c + qc @ Vector(off), qc @ Vector(pole))


def root_for(p, joint, target):
    """hx, hz moved so the joint (a bone's head) is at target in x and z (the body moved as one)."""
    p = dict(p)
    for _ in range(2):
        j = E.joint(E.final(p), joint)
        p["hx"] += target[0] - j.x
        p["hz"] += target[2] - j.z
    return p


def toe_guard(p):
    """A foot in the air (or posed by angles) never puts its toes through the floor: they're turned up onto it."""
    for s in ("L", "R"):
        f = p.get("f" + s)
        if f is not None and len(f) == 2:
            continue
        lb = E.lows(p)
        if lb["toes." + s][0] >= 0.0:
            continue
        a0 = p.get("_tp" + s, 0.0)

        def h(a):
            q = dict(p)
            q["_tp" + s] = a
            return E.lows(q)["toes." + s][0]
        lo, hi = a0, a0 - 90.0
        for _ in range(24):
            m = (lo + hi) / 2
            if h(m) < 0.0:
                lo = m
            else:
                hi = m
        p["_tp" + s] = hi
    return p


def _hero_keys(A):
    """The hero's keys. A: where things are (_anchors: measured on the Warden's frames, and the contacts' solves)."""
    T = _turned
    sx, h2, l2, tr = A["spin_x"], A["hips2"], A["lx2"], A["take_r"]
    h3x, h3z, ll, lr, ex = A["h3x"], A["h3z"], A["land_l"], A["land_r"], A["end_x"]
    th = l2 - 0.03                                # the hips over the feet for the take-off
    return [
        (0, IDLE0, "lin"),
        (4, G(hz=0.625, head=170, chest=164, tw_chest=-8, fR=(-0.13, 42)), "smooth"),                     # reading the wind-up
        (10, G(hx=A["hx1"] - 0.04, hz=0.565, spine=168, spine_mid=160, chest=150, neck=150, head=160, tw_hips=-14, tw_spine=-14,
               tw_spine_mid=-16, tw_chest=-18, fL=(sx, 0), liftL=0.03, fR=(-0.13, 56)), "in"),            # in under it, ducking
        # 10-30: the spin (_spin)
        (30, T(G(hx=sx - 0.24, hz=0.625, fL=(sx, 0), fR=(sx - 0.37, 38)), -360), "out"),
        (32, T(G(hx=sx - 0.23, hz=0.63, fL=(sx, 0), fR=(sx - 0.37, 40)), -360), "smooth"),               # back on guard
        (35, T(G(hx=h2 - 0.07, hz=0.635, fL=(l2, 0), liftL=0.02, fR=(sx - 0.37, 50)), -360), "smooth"),  # a shuffle in
        (37, T(G(hx=h2 - 0.04, hz=0.655, spine=186, spine_mid=188, chest=192, neck=180, head=176, tw_hips=10, tw_chest=-4,
                 uaL=64, faL=140, uaR=10, faR=120, fL=(l2, 10), thR=104, shR=-8, fpR=10, tpR=-10), -360), "in"),   # the knee up to the chest
        (H2, T(G(hx=h2, hz=0.665, spine=194, spine_mid=198, chest=202, neck=188, head=182, tw_hips=22, tw_chest=0,
                 uaL=58, faL=150, uaR=-14, faR=60, fL=(l2, 16), thR=106, shR=100, fpR=-16, tpR=-36), -360), "in3"),   # H2: the teep (_teep)
        (H2 + 3, T(G(hx=h2 + 0.004, hz=0.665, spine=194, spine_mid=198, chest=202, neck=188, head=182, tw_hips=22, tw_chest=0,
                     uaL=58, faL=150, uaR=-14, faR=60, fL=(l2, 16), thR=106, shR=100, fpR=-16, tpR=-36), -360), "lin"),
        (46, T(G(hx=h2 - 0.02, hz=0.65, spine=184, chest=184, head=176, uaL=26, faL=158, uaR=20, faR=150,
                 fL=(l2, 8), thR=96, shR=-10, fpR=20, tpR=0), -360), "out"),                                # the knee back
        (50, T(G(hx=th, hz=0.6, spine=168, chest=158, head=162, uaL=24, faL=156, uaR=30, faR=150,
                 fL=(l2, 20), fR=(tr, 0)), -360), "smooth"),                                                 # the foot down in front of him
        (54, T(G(hx=th - 0.02, hz=0.5, spine=168, spine_mid=162, chest=158, neck=156, head=162, tw_hips=0, tw_chest=0,
                 uaL=-34, faL=-10, uaR=-40, faR=-20, fiL=150, fiR=170, fL=(l2, 24), fR=(tr, 10)), -360), "smooth"),   # gathered, the arms back
        (55, T(G(hx=th, hz=0.54, spine=174, spine_mid=170, chest=166, neck=160, head=164, tw_hips=0, tw_chest=0,
                 uaL=-40, faL=-14, uaR=30, faR=150, haR=150, fiR=170, fL=(l2, 34), fR=(tr, 28)), -360), "in"),     # driving up: the elbow comes up close
        (57, T(G(hx=th + 0.06, hz=0.72, spine=184, spine_mid=186, chest=186, neck=176, head=168, tw_hips=0, tw_chest=0,
                 uaL=-44, faL=-20, uaR=172, faR=222, haR=222, yw_uaR=-20, yw_faR=-20, fiR=170, clR=(6, 30), fL=(l2, 62), fR=(tr, 60)), -360), "in"),   # off the floor: the elbow up (twelve)
        (62, T(G(hx=h3x - 0.05, hz=h3z + 0.07, spine=180, spine_mid=178, chest=174, neck=160, head=148, tw_hips=0, tw_chest=0,
                 uaL=-36, faL=-6, uaR=178, faR=232, haR=232, yw_uaR=-20, yw_faR=-20, fiR=170, clR=(8, 30),
                 thL=-16, shL=-80, fpL=50, tpL=30, thR=-8, shR=-74, fpR=50, tpR=30), -360), "out"),           # the top of the leap, the legs trailing
        (H3, T(P(BELL, hx=h3x, hz=h3z), -360), "in3"),                                                    # H3: down (_bell)
        (H3 + HOLD[H3], T(P(BELL, hx=h3x, hz=h3z, spine=171, chest=157, head=146), -360), "lin"),
        (H3 + HOLD[H3] + 2, T(G(hx=h3x - 0.16, hz=h3z - 0.1, spine=172, spine_mid=168, chest=162, neck=156, head=156, tw_hips=0, tw_chest=0,
                                uaL=-10, faL=30, uaR=50, faR=170, haR=170, fiR=170, thL=0, shL=-40, fpL=40, thR=10, shR=-30, fpR=30), -360), "out"),   # off him: back and down
        (78, T(G(hx=(ll + lr) / 2 - 0.03, hz=0.52, spine=166, spine_mid=162, chest=158, neck=152, head=156, tw_hips=0, tw_chest=0,
                 uaL=40, faL=110, uaR=40, faR=120, fL=(ll, 10), fR=(lr, 0)), -360), "in"),                  # down: the knees take it
        (86, T(G(hx=(ll + lr) / 2 + 0.02, hz=0.6, spine=170, spine_mid=166, chest=160, neck=152, head=154, tw_hips=10, tw_chest=10,
                 uaL=44, faL=140, uaR=30, faR=150, fL=(ll, 20), fR=(lr, 0)), -360), "smooth"),             # up, eyes on him going over
        (96, T(G(hx=ex - 0.02, hz=0.63, spine=174, spine_mid=170, chest=164, neck=148, head=148, tw_hips=12, tw_chest=12,
                 uaL=40, faL=132, uaR=26, faR=144, fiL=160, fiR=160, fL=(ex + 0.2, 0), liftL=0.04, fR=(lr, 0)), -360), "smooth"),   # a step over to him
        (N, T(G(hx=ex, hz=0.64, spine=176, spine_mid=172, chest=166, neck=150, head=148, tw_hips=12, tw_chest=12,
                uaL=30, faL=120, uaR=20, faR=130, fiL=150, fiR=150, clL=(6, 2), clR=(2, 2),
                fL=(ex + 0.2, 0), fR=(lr, 0)), -360), "smooth"),                                            # over him: the guard let down
    ]


BELL = G(hz=0.9, spine=172, spine_mid=166, chest=158, neck=150, head=148, tw_hips=0, tw_chest=0,
         uaL=-50, faL=-14, haL=-20, yw_uaL=20, fiL=60, uaR=90, faR=200, fiR=170,
         thL=-26, shL=-104, fpL=60, tpL=40, thR=-20, shR=-98, fpR=60, tpR=40)        # the bell's body: upright over it, the legs trailing


def _wrap(d):
    return (d + 180.0) % 360.0 - 180.0


def canon(p, s, ref):
    """Arm s's angles in the form nearest ref's. A bone's direction has two: (a, yaw) and (-a, yaw + 180), the forearm
    then turned half round about itself (its twist + 180, the hand's angle negated); and every angle has its turns.
    Blends between two poses (and the frames between them) run the short way only when both are in the same form."""
    p = dict(p)
    for seg in ("ua", "fa"):
        a, y = p.get(seg + s, 0.0), p.get("yw_" + seg + s, 0.0)
        ra, ry = ref.get(seg + s, 0.0), ref.get("yw_" + seg + s, 0.0)
        flip = abs(_wrap(y - ry)) > 90.0
        if flip:
            a, y = -a, y + 180.0
            if seg == "fa":
                p["tw" + s] = p.get("tw" + s, 0.0) + 180.0
                p["ha" + s] = -p.get("ha" + s, -a)
        p[seg + s], p["yw_" + seg + s] = ra + _wrap(a - ra), ry + _wrap(y - ry)
    for k in ("ha", "tw"):
        r = ref.get(k + s, ref.get("fa" + s, 0.0) if k == "ha" else 0.0)
        p[k + s] = r + _wrap(p.get(k + s, p.get("fa" + s, 0.0) if k == "ha" else 0.0) - r)
    return p


def _arm_local(p, s):
    """Arm s's elbow and wrist in the pose's own chest frame."""
    c, qc = chest_frame(p)
    _q, h = E.bones_world(E.final(p))
    return qc.inverted() @ (h["forearm." + s] - c), qc.inverted() @ (h["hand." + s] - c)


def blend_arm(a, b, s, w):
    """Arm s of pose a moved towards pose b's by w: the elbow and the wrist along straight lines in the chest's frame,
    the wrist's bend, the twist, the fingers and the collarbone with them (both in one form: canon)."""
    if w <= 1e-6:
        return a
    b = canon(b, s, a)
    out = dict(a)
    if w >= 1.0 - 1e-6:
        for k in ("ua", "fa", "ha", "yw_ua", "yw_fa", "tw", "fi", "cl"):
            if k + s in b:
                out[k + s] = b[k + s]
        out.pop("h" + s, None)
        return out
    ea, wa = _arm_local(a, s)
    eb, wb = _arm_local(b, s)
    c, qc = chest_frame(a)
    q = canon(E.place_arm(a, s, c + qc @ ea.lerp(eb, w), c + qc @ wa.lerp(wb, w)), s, a)
    for k in ("tw", "fi"):
        x, y = a.get(k + s, 0.0 if k == "tw" else 165.0), b.get(k + s, 0.0 if k == "tw" else 165.0)
        q[k + s] = x + (y - x) * w
    bend = (a.get("ha" + s, a.get("fa" + s, 0.0)) - a.get("fa" + s, 0.0)) * (1 - w) + (b.get("ha" + s, b.get("fa" + s, 0.0)) - b.get("fa" + s, 0.0)) * w
    q["ha" + s] = q["fa" + s] + bend
    x, y = a.get("cl" + s, (0.0, 0.0)), b.get("cl" + s, (0.0, 0.0))
    q["cl" + s] = tuple(u + (v - u) * w for u, v in zip(x, y))
    q.pop("h" + s, None)
    return q


def head_of(man, f):
    """The man's head (centre, radius) at frame f, in the hero's frame."""
    p = man[f]
    return place(E.head_centre(p), D, -1, S), bs.HEAD_RADIUS * S


# the spin (frames 10-30): the trunk turns on the ball of the lead foot, the head leading; the rear foot tucked
# up off the floor and round; the arms ride the chest (their wrists in its frame), the right elbow whipping round.
# (A lean is in the world: < 180 towards +x. Ducking in, he leans at the Warden; back turned, away; at the hit, into it.)
SPIN = (10, 30)
PHI = [(10, 0.0), (12, -30.0, "in"), (14, -105.0, "lin"), (16, -180.0, "lin"), (H1, -232.0, "out"), (H1 + 3, -236.0, "lin"),
       (24, -300.0, "smooth"), (27, -345.0, "out"), (30, -360.0, "out")]
LEAD = [(10, 0.0), (12, -30.0), (14, -70.0), (16, -50.0), (H1, -8.0), (H1 + 3, -6.0), (26, 0.0)]
TRUNK = [(10, (168.0, 160.0, 150.0, 150.0, 160.0)), (13, (160.0, 150.0, 140.0, 146.0, 156.0)), (15, (176.0, 176.0, 176.0, 170.0, 170.0)),
         (16, (184.0, 186.0, 188.0, 180.0, 180.0)), (H1, (186.0, 190.0, 194.0, 190.0, 192.0)), (H1 + 3, (186.0, 190.0, 194.0, 190.0, 192.0)),
         (24, (178.0, 174.0, 170.0, 166.0, 172.0)), (30, (176.0, 171.0, 166.0, 160.0, 172.0))]
HZS = [(10, 0.565), (13, 0.53), (16, 0.6), (H1, 0.655), (H1 + 3, 0.655), (24, 0.64), (30, 0.625)]
PITCH_L = [(10, 0.0), (12, 22.0), (14, 34.0), (H1 + 3, 34.0), (24, 24.0), (28, 6.0), (30, 0.0)]
R_UP, R_LAND = 12, 27                     # the rear foot leaves the floor, and lands behind (the spin all but done)
TUCK = {"L": ((0.26, 0.05, 0.27), (-0.2, 0.6, -1.0)), "R": ((0.14, -0.06, 0.2), (-0.4, -0.8, -0.6))}
ELB = [(14, (0.0, -0.75, -0.66)), (16, (-0.2, -0.6, -0.77)), (H1, (-0.6, -0.75, 0.28)), (H1 + 3, (-0.6, -0.75, 0.28))]
FORE = [(14, (0.6, 0.3, 0.75)), (16, (0.75, 0.35, 0.55)), (H1, (0.7, 0.6, 0.15)), (H1 + 3, (0.7, 0.6, 0.15))]


def _ground(hx, phi, v):
    """A point in the body's own turned frame (about the hips' foot on the floor) -> the world."""
    return Vector((hx, 0.0, 0.0)) + E.rotz(Vector(v), phi)


def _spin(out, man, A):
    WG = wrists_of(vp.solve(c4.GUARD))
    a, b = SPIN
    hx1, sx = A["hx1"], A["spin_x"]
    HX = [(10, hx1 - 0.04), (13, hx1), (16, hx1), (H1, hx1), (H1 + 3, hx1 + 0.004), (24, hx1 - 0.03), (30, sx - 0.24)]
    up_ankle = E.joint(E.final(out[R_UP]), "foot.R")
    land = (sx - 0.37, 38.0)
    la = vp.ankle_of(*land)
    RA = [(R_UP, tuple(E.rotz(up_ankle - Vector((tab(HX, R_UP), 0, 0)), -tab(PHI, R_UP)))),
          (14, (-0.2, -0.12, 0.24)), (16, (-0.1, -0.12, 0.3)), (H1, (-0.12, -0.14, 0.28)), (H1 + 3, (-0.12, -0.14, 0.28)),
          (24, (-0.26, -0.12, 0.2)),
          (R_LAND, tuple(E.rotz(Vector((la[0] - tab(HX, R_LAND), -r4.LY, la[1])), -tab(PHI, R_LAND))))]
    for f in range(a, b + 1):
        p = dict(out[f])
        phi = tab(PHI, f)
        w = math.sin(math.pi * min(1.0, max(0.0, (f - 11) / 16.0)))
        sp, sm, ch, nk, hd = tab(TRUNK, f)
        lead = tab(LEAD, f)
        p.update(hips=180.0 - 0.5 * (180.0 - sp), spine=sp, spine_mid=sm, chest=ch, neck=nk, head=hd,
                 tw_hips=phi - 10 * w, tw_spine=phi - 5 * w, tw_spine_mid=phi, tw_chest=phi + 6 * w,
                 tw_neck=phi + 0.5 * lead, tw_head=phi + lead)
        p["hx"], p["hz"] = tab(HX, f), tab(HZS, f)
        # the lead foot: pivoting on its ball
        p = pivot_leg(p, "L", sx, tab(PITCH_L, f), phi)
        # the rear foot: pushing off, tucked up through the turn, down behind him
        for k in ("thR", "shR", "_fpR", "_tpR", "fpR", "tpR", "fR"):
            p.pop(k, None)
        if f < R_UP:
            p["fR"] = (-0.13, 56.0 + 14.0 * (f - a) / float(R_UP - a))
        elif f < R_LAND:
            p = E.leg_ik(p, "R", _ground(p["hx"], phi, Vector(tab(RA, f))), E.rotz(Vector((0.6, -0.2, -0.8)), phi))
            p["fpR"], p["tpR"], p["yw_ftR"] = 40.0, 20.0, phi
        else:
            p["fR"], p["yw_ftR"] = land, phi
        p = vp.solve(p)
        # the arms: guard -> tucked -> guard, by IK in the chest's frame (they ride the turn)
        g_in = E.smooth((f - a) / 3.0)
        g_out = E.smooth((f - (H1 + 3)) / float(b - H1 - 3))
        for s_ in ("L", "R"):
            off = WG[s_].lerp(Vector(TUCK[s_][0]), g_in).lerp(WG[s_], g_out)
            p = arm_chest(p, s_, off, Vector(TUCK[s_][1]))
            p["fi" + s_], p["tw" + s_] = 165.0, 0.0
        # the right arm cocked and whipped round: the elbow's line and the folded forearm, in the chest's frame
        if 14 < f < b:
            fs = min(f, H1 + 3)
            c, qc = chest_frame(p)
            sh = E.shoulder(E.final(p), "R")
            el = sh + qc @ (Vector(tab(ELB, fs)).normalized() * r4.UP)
            q = E.place_arm(p, "R", el, el + qc @ (Vector(tab(FORE, fs)).normalized() * r4.FO))
            p = blend_arm(p, q, "R", E.smooth((f - 14) / 2.0) * (1.0 - g_out))
            p["fiR"] = 175.0
        # the window's edges: into and out of the keys' own arms
        e = min(E.smooth((f - a) / 3.0), 1.0 - E.smooth((f - (b - 3)) / 3.0))
        for s_ in ("L", "R"):
            p = blend_arm(p, out[f], s_, 1.0 - e)
        out[f] = p
    # the hit: the elbow at arm's length from the shoulder, straight at his head (the hips at hx1 put it on his jaw)
    for f in range(H1 - 2, H1 + 4):
        C, _R = head_of(man, f)
        p = out[f]
        sh = E.shoulder(E.final(p), "R")
        el = sh + (C - sh).normalized() * r4.UP
        c, qc = chest_frame(p)
        q = E.place_arm(p, "R", el, el + qc @ (Vector(tab(FORE, min(f, H1 + 3))).normalized() * r4.FO))
        out[f] = blend_arm(p, q, "R", {H1 - 2: 0.35, H1 - 1: 0.75}.get(f, 1.0))


def _teep(out, man, A):
    """The ball of the rear foot driven into his belly: the ankle at A["ax2"] from H2 (in 4 mm more over the hold), the
    knee up; blended in from the keys' extension and back out to their recoil."""
    z = A["az2"]
    for f in range(37, 47):
        p = out[f]
        w = E.smooth((f - 37) / float(H2 - 37)) if f < H2 else (1.0 if f <= H2 + 3 else 1.0 - E.smooth((f - H2 - 3) / 3.0))
        x = A["ax2"] + 0.004 * min(1.0, max(0.0, (f - H2) / 3.0))
        q = E.leg_ik(dict(p), "R", (x, -r4.LY, z), (0.5, 0.0, 1.0))
        for k in ("thR", "shR", "yw_thR", "yw_shR"):
            p[k] = p.get(k, 0.0) + (q[k] - p.get(k, 0.0)) * w
        p["fpR"], p["tpR"] = -16.0, -36.0
        p.pop("fR", None)
        p.pop("_fpR", None)
        p.pop("_tpR", None)
        out[f] = vp.solve(p)


BELL_N = Vector((-0.55, 0.0, 0.83)).normalized()  # where on his head: the crown of it, bowed towards the hero (and up)
BELL_BETA = 58.0                                   # the upper arm, degrees below level, at the hit


def _bell_root(man, A, p3):
    """The hips at H3 that put the right shoulder at the upper arm's length up and back from the elbow on his crown."""
    C, R = head_of(man, H3)
    el3 = C + BELL_N * (R + 0.058 + A["lift"])
    sh = E.shoulder(E.final(p3), "R")
    beta = math.radians(BELL_BETA)
    dy = sh.y - el3.y
    h = math.sqrt(max(0.0, r4.UP ** 2 - dy * dy))
    return root_for(p3, "upperarm.R", el3 + Vector((-h * math.cos(beta), dy, h * math.sin(beta))))


def _bell(out, man, A):
    """THE BELL: at H3 the right elbow comes down on the crown of his head, the forearm folded up to the shoulder; the
    hips where that puts the shoulder (the keys are made there, so this only trims them); blended in and out."""
    p3 = _bell_root(man, A, dict(out[H3]))
    dhx, dhz = p3["hx"] - out[H3]["hx"], p3["hz"] - out[H3]["hz"]
    _C, R = head_of(man, H3)
    for f in range(58, 79):
        p = dict(out[f])
        w = E.smooth((f - 58) / float(H3 - 58)) if f < H3 else (1.0 if f <= H3 + HOLD[H3] else 1.0 - E.smooth((f - H3 - HOLD[H3]) / 5.0))
        if H3 < f <= H3 + HOLD[H3]:                     # held on him: the hips follow his head down the little it goes
            Cf, _R = head_of(man, f)
            C3, _R = head_of(man, H3)
            p["hx"] += dhx + (Cf.x - C3.x)
            p["hz"] += dhz + (Cf.z - C3.z)
        else:
            p["hx"] += dhx * w
            p["hz"] += dhz * w
        p = vp.solve(p)
        if f >= 62:
            Cf, _R = head_of(man, min(f, H3 + HOLD[H3]))
            sink = 0.0 if f <= H3 else 0.004 * min(1.0, (f - H3) / float(HOLD[H3]))
            el = Cf + BELL_N * (R + 0.058 + A["lift"] - sink)
            shf = E.shoulder(E.final(p), "R")
            el = shf + (el - shf).normalized() * r4.UP
            wr = el + ((shf - el).normalized() + Vector((0.0, 0.0, 0.25))).normalized() * r4.FO
            q = E.place_arm(p, "R", el, wr)
            k = E.smooth((f - 62) / float(H3 - 62)) if f < H3 else w
            p = blend_arm(p, q, "R", k)
        out[f] = p


def _anchors(man):
    """Where the hero's moves are set, from where the Warden is at each blow."""
    C1, _R = head_of(man, H1)
    belly = [s_ for s_ in shapes(man[H2], D, -1, S, ("spine",)) if s_[1] == "e"][0]
    C3, _R = head_of(man, H3)
    lie_soles = min(s_[2][0] - s_[4][0] for s_ in shapes(man[N], D, -1, S, ("foot.L", "foot.R")) if s_[1] == "e")
    A = dict(hx1=C1.x - 0.62, ax2=belly[2][0] - belly[4][0] - 0.1, az2=belly[2][2] - 0.03, lift=-PRESS)
    A["h3x"], A["h3z"] = C3.x - 0.45, 0.9
    A["end_x"] = lie_soles - 0.42
    return A


def _derive(A):
    A["spin_x"] = A["hx1"] + 0.12
    A["hips2"] = A["ax2"] - 0.6
    A["lx2"] = A["hips2"] + 0.13
    A["take_r"] = A["lx2"] + 0.04
    A["land_l"], A["land_r"] = A["h3x"] - 0.44, A["h3x"] - 0.12
    return A


def _hero(man):
    """The hero's frames: the keys through the engine's sampler, then the spin, the teep and the bell solved on the
    Warden's own frames (`man`); each contact brought to PRESS by a few corrections of where it is set."""
    A = _anchors(man)
    for it in range(6):
        _derive(A)
        keys = [(f, vp.solve(p), e) for f, p, e in _hero_keys(A)]
        out = [vp.solve(vp.sample(keys, f)) for f in range(N + 1)]
        _spin(out, man, A)
        _teep(out, man, A)
        p3 = _bell_root(man, A, dict(out[H3]))
        A["h3x"], A["h3z"] = p3["hx"], p3["hz"]                  # the keys go where the bell wants the hips
        _bell(out, man, A)
        g1 = pair_gap(E.final(out[H1]), man[H1], D, S, "elbowR", "head")[0]
        g2 = pair_gap(E.final(out[H2]), man[H2], D, S, "footR", "belly")[0]
        g3 = pair_gap(E.final(out[H3]), man[H3], D, S, "elbowR", "head")[0]
        A["gaps"] = (g1, g2, g3)
        if max(abs(g + PRESS) for g in (g1, g2, g3)) < 0.001 and it > 0:
            break
        A["hx1"] += (g1 + PRESS)
        A["ax2"] += (g2 + PRESS)
        A["lift"] -= (g3 + PRESS)
    out = springs(out, chans=(("neck", 9.0, 0.55), ("head", 7.0, 0.5)))
    HERO_A.update(A)
    return [toe_guard(step_guard(E.final(p))) for p in out]


HERO_A = {}


def step_guard(p):
    """The engine's step lands a foot heel first; on this body the ankle's ball can dip under the floor there: the
    ankle lifted until the foot, the toes and the shin are no lower than a planted foot's (the rig's usual)."""
    for s_ in ("L", "R"):
        f = p.get("f" + s_)
        if f is None or len(f) == 2:
            continue
        lb = E.lows(p)
        if min(lb["foot." + s_][0], lb["toes." + s_][0], lb["shin." + s_][0]) < -0.006:
            fp = p.get("_fp" + s_, f[2])
            p = E.final(E.foot_air_clear(p, s_, f[0], f[1], fp, target=-0.006))
    return p


def _pair():
    man = _warden()
    hero = c4.clip(N, _hero_keys(_derive(dict(hx1=0.0, ax2=1.0, az2=0.8, lift=0.0, h3x=0.7, h3z=0.9, end_x=0.8))),
                   note="THE BELL: inside the haymaker, the spinning back elbow; the teep; the leap and the elbow down on the crown; over him",
                   shift=True, striker="R", hit=H3, reach=D)
    hero["baked"] = _hero(vp.frames(man))
    hero["keys"][-1] = (N, dict(hero["baked"][-1]), "smooth")      # (its endShift: where it ends)
    # how v4_lab --preview shows them: the camera (x, z, ortho scale), and the Warden at D facing him on his scaled body
    hero["view"] = (1.5, 0.95, 3.9)
    hero["partner"] = ("fin_warden_v", D, -1, 0, None, S)
    return {"fin_warden": hero, "fin_warden_v": man}


CLIPS = _pair()



def report(every=0):
    pair_report(CLIPS, "fin_warden", "fin_warden_v", D, S,
                [(H1, HOLD[H1], "elbowR", "head", "the spinning back elbow, the jaw"),
                 (H2, HOLD[H2], "footR", "belly", "the teep, the belly"),
                 (H3, HOLD[H3], "elbowR", "head", "THE BELL: the elbow on the crown")], every)
    print("  the hero's anchors:", {k: round(float(v), 3) for k, v in HERO_A.items() if k != "gaps"})
    M = vp.frames(CLIPS["fin_warden_v"])
    lie = shapes(M[N], D, -1, S)
    far = max(float(np.max(_samples(s_)[:, 0])) for s_ in lie)
    near = min(float(np.min(_samples(s_)[:, 0])) for s_ in lie)
    print(f"  the Warden lying: from x {near:.3f} (his soles) to {far:.3f} (the back of his head); {far - D:+.3f} m past his start, "
          f"{far - (D - S * M[N]['hx']):+.3f} past his end root (the hips)")
