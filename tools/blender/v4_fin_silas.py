"""SLEEPER: Silas's finisher (chapter 3, the upstairs bedroom), a pair for the V4 body, and the kit the boss finishers
share (v4_fin_handler uses it too).

    python3 tools/blender/v4_fin_silas.py        the contact and floor report (loads every clip module first)

THE PAIR (same length, same frame numbers; the hero at the origin facing +x, Silas's root D0 in front facing -x, his
body scaled SCALE: every contact below is designed and measured on the scaled body)
  fin_silas     the hero
  fin_silas_v   Silas
  1. Desperate, he twists round and dives for his knife on the floor behind him: down on his hands and knees, the right
     hand clawing ahead. The hero comes after him in three quick steps.
  2. As he rises off his knee the hero takes him from behind: the right forearm under his chin, the left hand on the
     back of his head, chest tight to his back (LOCK). They sink together, the hero sitting down behind him with his
     legs either side of him; Silas pulled down onto the floor between them.
  3. The squeeze (SQUEEZE). Silas thrashes: the left hand claws at the forearm across his throat, the right stretches
     out to the floor ahead of him (where the knife is: not in the clip), the heels scrape.
  4. Weaker; the reaching hand goes limp onto the floor (LIMP), the head drops onto the arm.
  5. The hero holds it a beat, lets go, comes up onto his knees and lays him down on his side; he slumps over onto his
     face (prone's first frame, at the end shift). The hero comes up onto one knee over him, breathing.

THE KIT
  Body            a body in the world: root x, facing, scale (clip <-> world)
  shapes / gap    the bodies' real shapes (v4_escape.PRIMS, as v4_rig.build_mesh makes them) in the world, and the
                  surface-to-surface gap between any two groups of bones (< 0: one goes into the other)
  plant / air     feet for a body turned any way (planted on the ball with the heel up, or in the air)
  report          per frame: the named contacts, the deepest the two bodies go into each other, the floor"""
import math

try:
    from mathutils import Matrix, Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Matrix, Vector

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (loads every clip module the way the build does, this one with them)
    import v4_fin_silas as _me
    _me.report_pair("fin_silas", every="--every" in sys.argv)
    sys.exit(0)

import build_stickman as bs
import v4_clips as c4                   # (v4_clips imports this module at its end: GUARD, idle, hit_front are there)
import v4_escape as E
import v4_floor as F                    # (settles a frame onto the floor, lifting only what is under it)
import v4_pose as vp
from v4_pose import P

FPS = 30
TAU = 2 * math.pi
CLEAR = E.CLEAR                         # what rests on the floor sits this far above it
UP, FO = E.UP, E.FO
THIGH, SHIN = bs.THIGH, bs.SHIN
FOOT_LEN, BALL_Z, ANKLE_Z = vp.FOOT_LEN, vp.BALL_Z, vp.ANKLE_Z
TORSO = ("hips", "spine", "spine_mid", "chest")
TRUNK_B = TORSO + ("neck", "head")
smooth = E.smooth


# ================================================================ the two bodies in the world
class Body:
    """A body in the world: its root at x, facing +1 / -1 (turned about the vertical), scaled."""

    def __init__(self, x=0.0, facing=1, scale=1.0):
        self.x, self.f, self.s = x, facing, scale

    def w(self, v):
        """A point in the body's own (clip) space -> the world."""
        return Vector((self.x + self.f * self.s * v[0], self.f * self.s * v[1], self.s * v[2]))

    def c(self, v):
        """A point in the world -> the body's own space."""
        return Vector(((v[0] - self.x) / (self.f * self.s), v[1] / (self.f * self.s), v[2] / self.s))

    def wd(self, d):
        return Vector((self.f * d[0], self.f * d[1], d[2]))

    cd = wd

    def ang(self, a):
        """A side-plane angle in the world (90 = towards +x) -> in the body's own space."""
        return a if self.f > 0 else 360.0 - a


def rad(d):
    return math.radians(d)


def fwd(yaw):
    """A body's forward along the floor, its trunk turned yaw degrees (in its own space)."""
    return Vector((math.cos(rad(yaw)), math.sin(rad(yaw)), 0.0))


def side_of(yaw, s):
    """The body's own left (s = L) or right (R) along the floor, turned yaw."""
    v = Vector((-math.sin(rad(yaw)), math.cos(rad(yaw)), 0.0))
    return v if s == "L" else -v


# ================================================================ the shapes, in the world
def shapes(p, body, bones=None):
    """Every shape of the body (posed, in the world): (bone, "e", centre, axes, radii) or (bone, "c", a, b, r)."""
    q, heads = E.bones_world(p)
    out = []
    for n, prims in E.PRIMS.items():
        if bones is not None and n not in bones:
            continue
        rh = E.REST_HEAD[n]
        for pr in prims:
            if pr[0] == "e":
                c = heads[n] + q[n] @ (pr[1] - rh)
                R = q[n].to_matrix()
                axes = [body.wd(R.col[j]) for j in range(3)]
                out.append((n, "e", body.w(c), axes, tuple(body.s * x for x in pr[2])))
            else:
                _k, h, t, r, _ch, _ct = pr
                out.append((n, "c", body.w(heads[n] + q[n] @ (h - rh)), body.w(heads[n] + q[n] @ (t - rh)), body.s * r))
    return out


def _seg_pt(a, b, p):
    ab = b - a
    t = 0.0 if ab.length_squared < 1e-12 else max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return a + ab * t


def _seg_seg(p1, q1, p2, q2):
    """The closest points of two segments."""
    d1, d2, r = q1 - p1, q2 - p2, p1 - p2
    a, e, f = d1.dot(d1), d2.dot(d2), d2.dot(r)
    if a < 1e-12 and e < 1e-12:
        return p1, p2
    if a < 1e-12:
        return p1, _seg_pt(p2, q2, p1)
    c = d1.dot(r)
    if e < 1e-12:
        return _seg_pt(p1, q1, p2), p2
    b = d1.dot(d2)
    den = a * e - b * b
    s = max(0.0, min(1.0, (b * f - c * e) / den)) if den > 1e-12 else 0.0
    t = (b * s + f) / e
    if t < 0.0:
        t, s = 0.0, max(0.0, min(1.0, -c / a))
    elif t > 1.0:
        t, s = 1.0, max(0.0, min(1.0, (b - c) / a))
    return p1 + d1 * s, p2 + d2 * t


def _erad(axes, radii, d):
    """An ellipsoid's radius along the unit direction d."""
    return 1.0 / math.sqrt(sum((d.dot(axes[j]) / radii[j]) ** 2 for j in range(3)))


def _gap(A, B):
    if A[1] == "c" and B[1] == "c":
        x, y = _seg_seg(A[2], A[3], B[2], B[3])
        return (x - y).length - A[4] - B[4]
    if A[1] == "e" and B[1] == "e":
        d = B[2] - A[2]
        L = d.length
        if L < 1e-9:
            return -min(A[4]) - min(B[4])
        u = d / L
        return L - _erad(A[3], A[4], u) - _erad(B[3], B[4], -u)
    if A[1] == "c":
        A, B = B, A
    # A an ellipsoid, B a capsule: from the ellipsoid's centre to the capsule's line
    y = _seg_pt(B[2], B[3], A[2])
    d = y - A[2]
    L = d.length
    if L < 1e-9:
        return -min(A[4]) - B[4]
    return L - _erad(A[3], A[4], d / L) - B[4]


def gap(sa, sb):
    """The smallest surface gap between two lists of shapes, and the bones it is between."""
    best = (1e9, None, None)
    for A in sa:
        for B in sb:
            g = _gap(A, B)
            if g < best[0]:
                best = (g, A[0], B[0])
    return best


def pick(sh, bones):
    return [x for x in sh if x[0] in bones]


def floor_low(p, body, bones=None):
    """The lowest point of these bones (all: None) in the world, and the bone."""
    lb = E.lows(p)
    return min((lb[n][0] * body.s, n) for n in lb if bones is None or n in bones)


# ================================================================ placing limbs (a body turned any way)
def set_foot(p, s, pitch, yaw, toes=0.0):
    """The foot's pitch (+ toes down) and its turn; the toes' pitch (relative to the floor)."""
    p["fp" + s] = p["_fp" + s] = pitch
    p["tp" + s] = p["_tp" + s] = toes
    p["yw_ft" + s] = yaw
    return p


def plant(p, s, bx, by, pitch, yaw, knee=0.3):
    """A foot planted with the ball at (bx, by) on the floor, the heel up by pitch, the foot turned yaw (the body's
    own space); the knee bent towards where the foot points (and up by `knee`)."""
    sl = vp.BASE + rad(pitch)
    f = fwd(yaw)
    ankle = Vector((bx, by, BALL_Z)) - f * (FOOT_LEN * math.cos(sl)) + Vector((0, 0, FOOT_LEN * math.sin(sl)))
    p = E.leg_ik(p, s, ankle, f + Vector((0, 0, knee)))
    return set_foot(p, s, pitch, yaw, 0.0)


def air(p, s, ankle, pitch, yaw, pole, toes=None):
    """A foot in the air: the ankle at a point, the foot pitched and turned, the knee towards pole."""
    p = E.leg_ik(p, s, Vector(ankle), Vector(pole))
    return set_foot(p, s, pitch, yaw, pitch * 0.6 if toes is None else toes)


def guard_feet(p):
    """A leg posed by angles whose foot would go under the floor is lifted onto it here, in 3D (the knee keeps its side),
    so the engine's own floor guard (a side-plane IK that would mirror a turned leg) never has to act."""
    for s in ("L", "R"):
        if p.get("f" + s) is not None:
            continue
        for _ in range(3):
            f = vp.fk(vp.solve(dict(p)))
            deficit = max(ANKLE_Z - f["ankle" + s].z, BALL_Z - f["ball" + s].z)
            if deficit <= 0.0003:
                break
            q, h = E.bones_world(vp.solve(dict(p)))           # (as placed: not through the engine's guard)
            knee, ank, hip = h["shin." + s], h["foot." + s], h["thigh." + s]
            pole = knee - (hip + ank) * 0.5
            p = E.leg_ik(p, s, ank + Vector((0, 0, deficit + 0.0005)), pole)
    return p


def fix_floor_feet(p, limit=-0.006):
    """A standing foot's ankle or sole more than a few millimetres under the floor (the engine's heel strike) lifted
    onto it, in 3D (the knee keeps its side)."""
    p = vp.solve(dict(p))
    for s in ("L", "R"):
        for _ in range(3):
            lb = E.lows(p)
            low = min(lb["shin." + s][0], lb["foot." + s][0], lb["toes." + s][0])
            if low >= limit:
                break
            q, h = E.bones_world(p)
            knee, ank, hip = h["shin." + s], h["foot." + s], h["thigh." + s]
            fp, tp, yw = p.get("_fp" + s, 0.0), p.get("_tp" + s, 0.0), p.get("yw_ft" + s, 0.0)
            p.pop("f" + s, None)
            p = E.leg_ik(p, s, ank + Vector((0, 0, limit - low + 0.0005)), knee - (hip + ank) * 0.5)
            p = set_foot(p, s, fp, yw, tp)
            p = vp.solve(p)
    return p


def ball_of(p, s):
    """Where the ball of a foot is (the body's own space)."""
    q, h = E.bones_world(E.final(p))
    return h["toes." + s]


def joint(p, n):
    return E.joint(E.final(p), n)


def arm(p, s, wrist, pole, ha=None, tw=None, fi=None):
    p = E.arm_ik(p, s, Vector(wrist), Vector(pole))
    if ha is not None:
        p["ha" + s] = ha
    if tw is not None:
        p["tw" + s] = tw
    if fi is not None:
        p["fi" + s] = fi
    return p


def lerp(a, b, u):
    if isinstance(a, tuple):
        return tuple(x + (y - x) * u for x, y in zip(a, b))
    if isinstance(a, Vector):
        return a.lerp(b, u)
    return a + (b - a) * u


def tab(T, f, ease="smooth"):
    """A value from a table [(frame, value), ...] (numbers, tuples or Vectors), eased between entries."""
    if f <= T[0][0]:
        return T[0][1]
    for i in range(1, len(T)):
        f0, a = T[i - 1]
        f1, b = T[i]
        if f <= f1:
            e = ease[i] if isinstance(ease, (list, tuple)) else ease
            return lerp(a, b, vp.ease(e, (f - f0) / float(f1 - f0)))
    return T[-1][1]


def trunk(base, hx, hz, a, tw=0.0, body=None, twists=None):
    """A pose's trunk: the hips' head at (hx, hz), the six trunk angles `a` (hips .. head, in the WORLD's side plane if
    a body is given, so a turned man's lean reads the same way), all turned tw (plus each bone's own extra)."""
    p = dict(base)
    p["hx"], p["hz"] = hx, hz
    for i, b in enumerate(("hips", "spine", "spine_mid", "chest", "neck", "head")):
        p[b] = body.ang(a[i]) if body is not None else a[i]
        p["tw_" + b] = tw + ((twists or {}).get(b, 0.0))
    return p


def onto_floor(p, bones, target=CLEAR, body=None):
    """hz moved so the lowest of these bones is at the target height in the world (the body's scale counted)."""
    t = target / (body.s if body is not None else 1.0)
    return E.lower_onto_floor(p, bones, t)


# ================================================================ the clip
def strip(p):
    """A finished frame as a key: angles only (targets gone, so the engine bakes exactly this)."""
    k = E.out_key(p, 0, False)
    for s in ("L", "R"):
        for t in ("f", "h", "lift"):
            k.pop(t + s, None)
        k.pop("_reach" + s, None)
        k.setdefault("_fp" + s, k.get("fp" + s, 0.0))
        k.setdefault("_tp" + s, k.get("tp" + s, 0.0))
    k.pop("dip", None)
    return k


def finished(fr):
    """The frames as the engine bakes them (every one solved, the raised-arm shrug added: v4_escape.final)."""
    return [E.final(strip(p)) for p in fr]


def pair_clip(fr, hit, note, shift=True, view=None, partner=None):
    """A clip made of finished frames: it carries them (spec["baked"]: the engine adds nothing, not even the hit's
    recoil, which the frames have their own of); its keys are the same frames (the end shift, the timing)."""
    keys = [(f, strip(p), "lin") for f, p in enumerate(fr)]
    spec = dict(frames=len(fr) - 1, keys=keys, hit=hit, load=None, loop=False, aim=None, reach=None, react=None, note=note,
                striker=None, shift=shift, breath=False, breaths=2, lag=False)
    spec["baked"] = finished(fr)
    if view:
        spec["view"] = view
    if partner:
        spec["partner"] = partner
    return spec


# ================================================================ the report
GROUPS = {"head": ("head",), "neck": ("neck",), "trunk": TORSO, "chest": ("chest", "spine_mid"),
          "armL": ("upperarm.L", "forearm.L"), "armR": ("upperarm.R", "forearm.R"),
          "upperarmL": ("upperarm.L",), "upperarmR": ("upperarm.R",), "forearmL": ("forearm.L",), "forearmR": ("forearm.R",),
          "handL": ("hand.L", "fingers.L"), "handR": ("hand.R", "fingers.R"),
          "legL": ("thigh.L", "shin.L"), "legR": ("thigh.R", "shin.R"), "legs": ("thigh.L", "shin.L", "thigh.R", "shin.R"),
          "feet": ("foot.L", "toes.L", "foot.R", "toes.R"), "shoulders": ("clavicle.L", "clavicle.R")}


def contact_table(hero_fr, vic_fr, hb, vb, contacts, frames=None):
    """Per frame: each named contact's gap (hero bones vs his), the deepest the bodies go into each other (and where),
    the lowest point of each body in the world."""
    rows = []
    for f in (frames if frames is not None else range(len(hero_fr))):
        sh, sv = shapes(hero_fr[f], hb), shapes(vic_fr[f], vb)
        row = {"f": f}
        for name, a, b, who in contacts:
            if who == "hv":
                row[name] = gap(pick(sh, GROUPS.get(a, (a,))), pick(sv, GROUPS.get(b, (b,))))[0]
            elif who == "hh":
                row[name] = gap(pick(sh, GROUPS.get(a, (a,))), pick(sh, GROUPS.get(b, (b,))))[0]
            else:
                row[name] = gap(pick(sv, GROUPS.get(a, (a,))), pick(sh, GROUPS.get(b, (b,))))[0]
        row["deep"] = gap(sh, sv)
        row["floorH"] = floor_low(hero_fr[f], hb)
        row["floorV"] = floor_low(vic_fr[f], vb)
        rows.append(row)
    return rows


def print_table(rows, contacts):
    names = [c[0] for c in contacts]
    print("   f  " + " ".join(f"{n[:9]:>9s}" for n in names) + "   deepest (hero bone / his)        floor hero      floor him")
    for r in rows:
        d = r["deep"]
        print(f"  {r['f']:3d} " + " ".join(f"{r[n]:+9.3f}" for n in names)
              + f"   {d[0]:+.3f} {str(d[1]):>11s}/{str(d[2]):11s}  {r['floorH'][0]:+.3f} {r['floorH'][1]:10s} {r['floorV'][0]:+.3f} {r['floorV'][1]}")


REPORTS = {}


def report_pair(name, every=False):
    """The contact and floor report of a pair (as the module recorded it)."""
    hero_fr, vic_fr, hb, vb, contacts, beats = REPORTS[name]
    hf = vp.frames(c4.CLIPS[name])
    vf = vp.frames(c4.CLIPS[name + "_v"])
    frames = range(len(hf)) if every else sorted(set(range(0, len(hf), 4)) | set(beats) | {len(hf) - 1})
    print(f"{name}: {len(hf) - 1} frames, him scaled {vb.s}, his root {vb.x} m in front; beats {beats}")
    print_table(contact_table(hf, vf, hb, vb, contacts, frames), contacts)


def knee_down(p, body, s, knee_w, ankle_w, foot_pitch=150.0, yaw=0.0, target=CLEAR):
    """A knee on the floor (its ball resting at `target` in the world), the shin back to the ankle (world points); the
    knee's height is set by the ball, the given point's z is ignored."""
    k = Vector(knee_w)
    k.z = (0.072 * body.s + target)
    p = E.leg_to(p, s, body.c(k), body.c(ankle_w))
    return set_foot(p, s, foot_pitch, yaw, 180.0 if foot_pitch >= 140.0 else foot_pitch)


def head_frame(p, body):
    """His head's centre and its axes in the world (x his face's forward, y his left, z the crown)."""
    q, _h = E.bones_world(p)
    Rf = Matrix(((body.f, 0, 0), (0, body.f, 0), (0, 0, 1)))
    return body.w(E.head_centre(p)), Rf @ q["head"].to_matrix()


def chest_frame(p, body):
    q, h = E.bones_world(p)
    Rf = Matrix(((body.f, 0, 0), (0, body.f, 0), (0, 0, 1)))
    return body.w(h["chest"]), Rf @ q["chest"].to_matrix()


# ================================================================ SLEEPER (Silas)
SCALE = 1.05                            # Silas's body
D0 = 1.3                                # frame 0: his root this far in front of the hero's
HB, SB = Body(), Body(D0, -1, SCALE)
N = 156
LOCK, SQUEEZE, LIMP = 30, 48, 100       # the choke's beats (the hit-stops)
XS = 1.58                               # his hips (world x) sitting on the floor in the choke
SEAT_S = (214, 218, 216, 210, 168, 150)     # his trunk sitting, pulled back (world side-plane angles, hips .. head)
SEAT_H = (172, 168, 162, 156, 176, 194)     # the hero sitting back on his heels behind him, his head back beside his
SEAT_X = None                           # the hero's hips (world x) sitting: solved by the real shapes (chest to his back)
SEAT_HZ = 0.30
# the hold, in his head's own frame (x his face's forward, y his left, z up the head), the hero's elbow and wrist:
WRAP_R = (Vector((-0.0405, -0.2462, -0.1929)), Vector((0.1795, -0.1767, -0.1266)))    # the right arm round his jaw
WRAP_L = (Vector((-0.2694, 0.3528, -0.1419)), Vector((-0.2203, 0.1734, 0.0097)))      # the left palm on the back of his head


def _s(w):
    """A world point -> Silas's own space."""
    return SB.c(w)


def s_trunk(xw, zc, a, phi, twists=None, cl=(4.0, 4.0)):
    return trunk(P(clL=cl, clR=cl), SB.c((xw, 0, 0)).x, zc, a, tw=phi, body=SB, twists=twists)


def s_plant(p, s, xw, yw, pitch, yaw_c, knee=0.3):
    b = _s((xw, yw, 0))
    return plant(p, s, b.x, b.y, pitch, yaw_c, knee)


def lean_angles(lean, back=0.0, neck=0.0, head=0.0):
    """A man's trunk leaning `lean` degrees towards world +x (forward for a man facing +x), the upper back rounding
    `back` more, the neck and the head their own on top (world side-plane angles, hips .. head)."""
    a = 180.0 - lean
    return (a + 4, a, a - back * 0.5, a - back, a - back - neck, a - back - neck - head)


S_HIT = vp.frames(c4.CLIPS["hit_front"])[4]      # where the game's hand-off leaves him: the jab's snap, upright


def _silas_stand():
    """Frames 0..8: the stagger (hit_front's own frame 4 first), the weight caught, the head turning back to the knife."""
    a0 = S_HIT
    k4 = P(a0, hx=-0.03, head=180, neck=170, chest=168, spine_mid=171, spine=176, uaL=44, faL=112, uaR=18, faR=118, fiL=80, fiR=80,
           clL=(6, 4), clR=(2, 4), tw_chest=-2)
    k8 = P(a0, hx=-0.01, hz=0.61, spine=174, spine_mid=170, chest=166, neck=162, head=170, tw_hips=10, tw_spine=18, tw_spine_mid=28,
           tw_chest=40, tw_neck=62, tw_head=92, uaL=30, faL=70, uaR=26, faR=80, fiL=60, fiR=60, clL=(4, 2), clR=(4, 2),
           fL=(0.18, 18), fR=(-0.13, 30))
    keys = [(0, vp.solve(a0), "lin"), (4, vp.solve(k4), "out"), (8, vp.solve(k8), "smooth")]
    return [E.final(vp.solve(vp.sample(keys, f))) for f in range(9)]


# the dive and the scramble (world): his hips, their height (his own space), his lean and turn
DV_X = [(10, 0.03), (12, 1.40), (14, 1.56), (16, 1.75), (18, 1.90), (20, 1.95), (23, 1.96), (26, 1.88), (30, 1.74)]
DV_Z = [(10, 0.57), (12, 0.53), (14, 0.50), (16, 0.46), (18, 0.43)]
DV_LEAN = [(8, 0.0), (10, 6.0), (12, 24.0), (14, 50.0), (16, 64.0), (18, 70.0), (22, 68.0), (25, 64.0), (28, 48.0), (30, 36.0)]
DV_PHI = [(8, 0.0), (10, 50.0), (12, 125.0), (14, 172.0), (16, 180.0)]
HAND_L, HAND_R = Vector((2.34, 0.15, 0)), Vector((2.5, -0.16, 0))      # where the hands land (world): the right one reaching
KNEE_X = 1.99                                                          # where the knees come down
TUCK_X = 1.66                                                          # the balls of his feet once the toes are tucked under
R_STEP = (1.47, -0.11)                                                 # the right foot's step round (world)


def _legs_kneel(p, f):
    """On his knees, the tops of the feet on the floor behind; from frame 23 the toes tuck under (the ankles rise, the
    knees stay down): the hips' height is what keeps the knees on the floor."""
    u = smooth((f - 23) / 2.0)

    def legs(q):
        for s, side in (("L", 1), ("R", -1)):
            if u <= 0.0:
                kw = Vector((KNEE_X - (0.0 if s == "L" else 0.03), side * 0.13, 0.0))
                q = knee_down(q, SB, s, kw, Vector((kw.x - 0.31, side * 0.12, 0.07)), foot_pitch=150.0, yaw=180.0)
            else:
                b = _s((TUCK_X - (0.0 if s == "L" else 0.03), side * 0.13, 0))
                flat = _s((KNEE_X - 0.31 - (0.0 if s == "L" else 0.03), side * 0.12, 0))
                bx = flat.x + (b.x - flat.x) * u
                q = plant(q, s, bx, b.y, 150.0 + (75.0 - 150.0) * u, 180.0, knee=-0.3)
        return guard_feet(q)

    def low(z):
        q = dict(p)
        q["hz"] = z
        q = legs(q)
        return E.lowest(E.final(q), ("thigh.L", "thigh.R", "shin.L", "shin.R")), q
    lo, hi = 0.2, 0.62
    for _ in range(30):
        m = (lo + hi) / 2
        if low(m)[0] > CLEAR / SCALE:
            hi = m
        else:
            lo = m
    return low(hi)[1]


def _silas_dive(f, prev):
    """Frames 9..30: round and down for the knife, onto his hands and knees, the right hand clawing for it, then up
    off his knees into a crouch (the hero takes him at LOCK)."""
    x8 = SB.w((_S8["hx"], 0, 0)).x
    hx = tab([(8, x8), (10, x8 + DV_X[0][1])] + DV_X[1:], f)
    phi = tab(DV_PHI, f)
    lean = tab(DV_LEAN, f)
    a = lean_angles(lean, back=8.0, neck=-(lean * 0.55), head=-12.0)
    k = math.sin(math.pi * min(1.0, (f - 8) / 8.0))
    tw = {"chest": 10.0 * k, "spine_mid": 5.0 * k, "head": tab([(8, 92.0), (10, 70.0), (13, 12.0), (15, 0.0)], f)}
    tw["neck"] = tw["head"] * 0.5
    zc = tab([(8, _S8["hz"])] + DV_Z, f) if f <= 18 else 0.45
    if f > 25:
        zc = tab([(25, _S25["hz"]), (30, 0.56 / SCALE)], f)
    p = s_trunk(hx, zc, a, phi, twists=tw)
    # ---- legs
    if f <= 12:
        # the right foot steps round to the other side (it stays ahead), the left pivots on its ball and pushes off
        u = smooth((f - 8) / 4.0)
        p = s_plant(p, "L", _LBALL.x, _LBALL.y, 18 + 52 * u, 150 * u, knee=0.2)
        p = _apply_step(p, "R", stepped_w([(8, _RBALL.x, _RBALL.y, 30.0, 0.0), (11, R_STEP[0], R_STEP[1], 20.0, 175.0),
                                           (12, R_STEP[0], R_STEP[1], 34.0, 178.0)], f))
    elif f < 18:
        for s, side, off in (("L", 1, 12), ("R", -1, 14)):
            if s == "R" and f <= 14:
                p = s_plant(p, "R", R_STEP[0], R_STEP[1], 34 + 30 * smooth((f - 12) / 2.0), 180.0)
                continue
            u = smooth((f - off) / float(18 - off))
            kw = Vector((KNEE_X - (0.0 if s == "L" else 0.03), side * 0.13, 0.072 * SCALE + CLEAR))
            hip = SB.w(joint(p, "thigh." + s))
            knee = hip.lerp(kw, 0.35 + 0.65 * u) + Vector((-0.3 * (1 - u), 0, 0.22 * (1 - u)))
            knee = hip + (knee - hip).normalized() * (THIGH * SCALE)
            ank = knee + Vector((-0.9, side * 0.02, 0.35 * (1 - u) + 0.05)).normalized() * (SHIN * SCALE)
            p = E.leg_to(p, s, _s(knee), _s(ank))
            p = set_foot(p, s, 100 + 50 * u, 180.0, 100 + 80 * u)
        p = guard_feet(p)
    elif f <= 25:
        p = _legs_kneel(p, f)
    else:
        u = smooth((f - 25) / 5.0)
        for s, side in (("L", 1), ("R", -1)):
            p = s_plant(p, s, TUCK_X - (0.0 if s == "L" else 0.03), side * 0.13, 75 - 30 * u, 180.0, knee=0.4)
        p = guard_feet(p)
    # ---- arms: thrown out ahead, onto the floor, the right one clawing on along it, then off it as he comes up
    for s, side in (("L", 1), ("R", -1)):
        hand = HAND_L if s == "L" else HAND_R
        sh = SB.w(joint(p, "upperarm." + s))
        if f <= 16:
            u = smooth((f - 8) / 8.0)
            w = sh + (hand + Vector((0, 0, 0.3 * (1 - u) + 0.08)) - sh).normalized() * (0.5 * SCALE) * (0.45 + 0.55 * u)
            p = arm(p, s, _s(w), SB.cd(Vector((0.0, side * 0.6, -1.0))), fi=40.0 - 20 * u, tw=180.0 * u)
        elif f <= 25:
            claw = smooth((f - 19) / 5.0) if s == "R" else 0.0
            w = hand + Vector((0.08 * claw, 0, 0.058 * SCALE + CLEAR))
            p = E.arm_elbow_z(p, s, _s(w), 0.22 / SCALE, out=1.0)
            p["tw" + s] = 180.0
            p["fi" + s] = 25.0 + (90.0 * math.sin(math.pi * (f - 19) / 3.0) ** 2 if s == "R" and 19 <= f <= 25 else 0.0)
            p = E.hand_rest(p, s, start=90.0, target=CLEAR / SCALE)
        else:
            u = smooth((f - 25) / 5.0)
            h0 = hand + Vector((0.08 if s == "R" else 0.0, 0, 0.058 * SCALE + CLEAR))
            h1 = (Vector((sh.x + 0.42, side * 0.16, 0.22)) if s == "R" else Vector((sh.x + 0.2, side * 0.22, sh.z - 0.12)))
            w = h0.lerp(h1, u) + Vector((0, 0, 0.06 * math.sin(math.pi * u)))
            p = arm(p, s, _s(w), SB.cd(Vector((0.0, side * 0.6, -1.0))), fi=(25.0 if s == "R" else 25 + 60 * u), tw=180.0 * (1 - u) + 90 * u)
    return E.final(p)


def stepped_w(schedule, f):
    """A foot's (ball x, y, heel pitch, yaw) at frame f: planted between entries that keep the ball where it is,
    an arc through the air between those that move it."""
    if f <= schedule[0][0]:
        return ("planted",) + schedule[0][1:]
    for i in range(1, len(schedule)):
        f0, x0, y0, p0, w0 = schedule[i - 1]
        f1, x1, y1, p1, w1 = schedule[i]
        if f <= f1:
            u = (f - f0) / float(f1 - f0)
            g = smooth(u)
            if abs(x1 - x0) < 1e-6 and abs(y1 - y0) < 1e-6:
                return ("planted", x0, y0, p0 + (p1 - p0) * g, w0 + (w1 - w0) * g)
            return ("air", x0 + (x1 - x0) * g, y0 + (y1 - y0) * g, 0.06 * math.sin(math.pi * u), p0 + (p1 - p0) * g, w0 + (w1 - w0) * g)
    return ("planted",) + schedule[-1][1:]


def _apply_step(p, s, st, body=SB):
    if st[0] == "planted":
        b = body.c((st[1], st[2], 0))
        return plant(p, s, b.x, b.y, st[3], st[4])
    _k, x, y, lift, pitch, yaw = st
    sl = vp.BASE + rad(pitch)
    f_ = fwd(yaw)
    b = body.c((x, y, 0))
    ankle = Vector((b.x, b.y, BALL_Z)) - f_ * (FOOT_LEN * math.cos(sl)) + Vector((0, 0, FOOT_LEN * math.sin(sl) + lift / body.s))
    p = E.leg_ik(p, s, ankle, f_ + Vector((0, 0, 0.3)))
    return set_foot(p, s, pitch, yaw, pitch * 0.5)


_S8 = _S25 = None
_LBALL = _RBALL = None


def silas_solo():
    """His frames 0..30 (alone: the hero's hands come onto him from LOCK on)."""
    global _S8, _S25, _LBALL, _RBALL
    out = _silas_stand()
    _S8 = out[-1]
    _LBALL, _RBALL = SB.w(ball_of(_S8, "L")), SB.w(ball_of(_S8, "R"))
    for f in range(9, LOCK + 1):
        out.append(_silas_dive(f, out[-1]))
        if f == 25:
            _S25 = out[-1]
    return out


# ---------------------------------------------------------------- the choke's core: sitting, the hold on
def silas_seat(a=SEAT_S, xh=None, feet=None, twists=None):
    """Silas sitting on the floor, turned (facing world +x), the trunk at world angles `a`; the feet planted
    [(ball x, y, heel pitch), (..)] (world, L then R); the hips' height is what sits him on the floor."""
    xh = XS if xh is None else xh
    feet = feet or ((xh + 0.55, 0.11, 0.0), (xh + 0.55, -0.11, 0.0))
    p = s_trunk(xh, 0.2, a, 180.0, twists=twists)

    def legs(q):
        for s_, (bx, by, pitch) in zip(("L", "R"), feet):
            q = s_plant(q, s_, bx, by, pitch, 180.0, knee=0.6)
        return guard_feet(q)
    p = legs(p)
    p = onto_floor(p, ("hips", "spine", "thigh.L", "thigh.R"), body=SB)
    return legs(p)


def hero_seiza(p, knee_y=0.27, ank_y=0.13):
    """The hero sitting back on his heels: the knees spread on the floor (either side of the man in front of him), the
    shins flat back under him, the tops of the feet on the floor; the hips' height is what puts the knees down."""
    for _ in range(3):
        for s_, side in (("L", 1), ("R", -1)):
            hip = joint(p, "thigh." + s_)
            kz = 0.072 + CLEAR
            ky = side * knee_y
            kx = hip.x + math.sqrt(max(0.0, THIGH ** 2 - (hip.z - kz) ** 2 - (ky - hip.y) ** 2))
            knee = Vector((kx, ky, kz))
            ank = Vector((kx - SHIN * 0.98, side * ank_y, 0.066 + CLEAR + 0.004))
            ank = knee + (ank - knee).normalized() * SHIN
            p = E.leg_to(p, s_, knee, ank)
            p = set_foot(p, s_, 150.0, 0.0, 180.0)
        p["hz"] += CLEAR - E.lowest(E.final(p), ("thigh.L", "thigh.R", "shin.L", "shin.R"))
    return p


H_SEAT_TW = {"spine_mid": 11.0, "chest": 22.0, "neck": 11.0, "head": 0.0}
H_CL = ((10.0, 6.0), (40.0, 6.0))


def hero_seat(a=SEAT_H, hx=None, twists=None, cl=H_CL):
    p = trunk(P(clL=cl[0], clR=cl[1]), SEAT_X if hx is None else hx, SEAT_HZ, a, twists=twists or H_SEAT_TW)
    return hero_seiza(p)


HIS_NECK = ("head", "neck", "chest", "spine_mid", "clavicle.L", "clavicle.R", "upperarm.L", "upperarm.R")
_DIRS = [Vector(d).normalized() for d in ((0, -1, 0), (0, -0.7, 0.7), (0.7, -0.7, 0), (0, 0, 1), (0, -0.7, -0.7), (-0.7, -0.7, 0),
                                          (1, 0, 0), (0.7, 0, 0.7))]


def fit_arm(p, s, S, e_loc, w_loc, want=-0.003, tol=0.005, setup=None):
    """An arm round him, its elbow and wrist given in his head's frame: the targets nudged (outward first) until the arm
    holds on him (its closest gap to his head, neck, chest and shoulders near `want`), never through him."""
    hc, R = head_frame(S, SB)
    his = pick(shapes(S, SB), HIS_NECK)
    out = 1.0 if s == "L" else -1.0
    best = None
    for r in (0.0, 0.015, 0.03, 0.045, 0.06, 0.08, 0.1, 0.12):
        for d in (_DIRS if r > 0 else _DIRS[:1]):
            dd = Vector((d.x, d.y * -out, d.z)) if s == "L" else d
            for into in ((1.0, -1.0) if r > 0 else (1.0,)):
                off = dd * r * into
                ee, ww = hc + R @ (e_loc + off), hc + R @ (w_loc + off)
                q = arm(dict(p), s, ww, ee - (joint(p, "upperarm." + s) + ww) * 0.5)
                if setup:
                    q = setup(q)
                g = gap(pick(shapes(E.final(q), HB), ("upperarm." + s, "forearm." + s, "hand." + s, "fingers." + s)), his)[0]
                sc = abs(g - want) + r * 0.05
                if best is None or sc < best[0]:
                    best = (sc, q, g)
            if best[0] <= tol:
                return best[1]
        if best[0] <= tol:
            return best[1]
    return best[1]


def hero_arms_on(p, S, tighten=0.0, fiR=165.0):
    t = Vector((0.012, 0.016, 0.004)) * tighten
    p = fit_arm(p, "R", S, WRAP_R[0] + t, WRAP_R[1] + t * 0.5, setup=lambda q: dict(q, fiR=fiR))
    p = fit_arm(p, "L", S, WRAP_L[0], WRAP_L[1], want=0.0, setup=lambda q: dict(q, twL=180.0, fiL=40.0, haL=q["faL"] + 25.0))
    p["fiR"], p["twL"], p["fiL"] = fiR, 180.0, 40.0
    p["haL"] = p["faL"] + 25.0
    return p


def _core():
    """The seated hold (SEAT_*): the hero's hips solved so his chest meets Silas's back by their real shapes."""
    global SEAT_X
    S = E.final(silas_seat())
    back = pick(shapes(S, SB), TRUNK_B)

    def g(x):
        q = E.final(hero_seat(hx=x))
        return gap(pick(shapes(q, HB), ("spine", "spine_mid", "chest", "head", "neck")), back)[0], q
    lo, hi = XS - 0.9, XS
    for _ in range(26):
        m = (lo + hi) / 2
        if g(m)[0] > 0.0:
            lo = m
        else:
            hi = m
    H = g(lo)[1]
    SEAT_X = lo
    return S, E.final(hero_arms_on(H, S))


CORE_S, CORE_H = _core()


# ---------------------------------------------------------------- after LOCK: Silas's body (the hands come after the hero)
REL, LET_GO, DOWN, FLOP = 106, 112, 140, 150     # the hero lets go; he lays him down (on his side by DOWN); face down
LOCK_A = lean_angles(36.0, back=8.0, neck=-19.8, head=-12.0)


def _pulse(f, at, width, amp):
    """A bump of `amp` centred on frame `at`."""
    u = (f - at) / float(width)
    return amp * math.exp(-u * u * 2.5)


def _seat_offsets(f):
    """The struggle, frame by frame: (his lean back (+) in degrees, head forward, head turn, the feet's slide (L, R),
    heel pitch, how hard he is still fighting 0..1)."""
    fight = 1.0 - smooth((f - 84) / (LIMP - 84))
    lean = _pulse(f, 49, 3, 6.0) - fight * (_pulse(f, 57, 4, 9.0) + _pulse(f, 69, 4, 11.0) + _pulse(f, 81, 4, 7.0))
    lean += 3.0 * smooth((f - LIMP + 4) / 8.0)                       # limp: he sags back onto the hero
    headf = 6.0 * math.sin(TAU * (f - 46) / 11.0) * fight + 16.0 * smooth((f - LIMP + 2) / 6.0)
    headt = 14.0 * math.sin(TAU * (f - 46) / 15.0) * fight - 22.0 * smooth((f - LIMP + 2) / 8.0)
    ph = TAU * (f - 50) / 13.0
    kick = _pulse(f, 50, 3, 0.14)
    sl = kick + 0.1 * math.sin(ph) * fight + 0.2 * smooth((f - LIMP) / 8.0)
    sr = kick + 0.1 * math.sin(ph + math.pi) * fight + 0.18 * smooth((f - LIMP) / 9.0)
    pitch = 18.0 * max(0.0, math.sin(ph * 2)) * fight
    return lean, headf, headt, sl, sr, pitch, fight


def _silas_after(f, S):
    """His body (no hands) from LOCK on: pulled back off his feet and down onto the floor, the struggle, limp; let go,
    laid down on his side, face down (prone's frame 36 at the end shift, so the clip ends on prone's frame 0)."""
    if f <= 46:
        u = smooth((f - LOCK) / 14.0)
        a = tuple(x + (y - x) * u for x, y in zip(LOCK_A, SEAT_S))
        xh = tab([(30, 1.74), (36, 1.66), (42, 1.60), (46, XS)], f)
        p = s_trunk(xh, tab([(30, 0.56 / SCALE), (36, 0.38 / SCALE), (41, 0.14 / SCALE)], f), a, 180.0)
        v = smooth((f - 34) / 10.0)
        feet = []
        for s_, side in (("L", 1), ("R", -1)):
            x0 = TUCK_X - (0.0 if s_ == "L" else 0.03)
            feet.append((x0 + (XS + 0.55 - x0) * v, side * (0.13 + (0.11 - 0.13) * v), tab([(30, 45.0), (34, 25.0), (40, 0.0)], f)))
        if f >= 41:
            return E.final(silas_seat(a, xh, feet))
        for s_, (bx, by, pitch) in zip(("L", "R"), feet):
            p = s_plant(p, s_, bx, by, pitch, 180.0, knee=0.6)
        return E.final(guard_feet(p))
    if f <= REL + 8:
        lean, headf, headt, sl, sr, pitch, fight = _seat_offsets(f)
        a = list(SEAT_S)
        for i in range(4):
            a[i] += lean * (0.6 + 0.4 * i / 3)
        a[4] += lean - headf * 0.4
        a[5] += lean - headf
        if f > REL:                                                   # let go: he slumps back against the hero
            k = smooth((f - REL) / 8.0)
            for i in range(6):
                a[i] += 3.0 * k
        feet = ((XS + 0.55 + sl, 0.11, pitch), (XS + 0.55 + sr, -0.11, pitch * 0.7))
        return E.final(silas_seat(tuple(a), XS, feet, twists={"head": headt, "neck": headt * 0.4}))
    return None


# ---------------------------------------------------------------- the hero
PRONE_F = vp.frames(E.CLIPS["prone"])   # he ends on prone's frames 36..48 (48 is its frame 0)
S_END_X = XS - 0.03                     # his hips (world) lying on the floor


def _shift(p, dx):
    q = dict(p)
    q["hx"] = q.get("hx", 0.0) + dx
    return q


def _silas_lying_side(tw=100.0):
    """Laid down: on his back going onto his side (tw 180 face up .. 90 his face to the camera), head towards the hero
    (world -x), the legs out along the floor, the arms limp; everything resting on the floor."""
    a = (270.0, 270.0, 271.0, 271.5, 276.0, 282.0)
    p = s_trunk(S_END_X, 0.2, a, tw, cl=(2.0, 2.0))
    p = onto_floor(p, TORSO, body=SB)
    p = E.rest_head(p, CLEAR / SCALE, lo=40.0, hi=150.0)
    for s_, out in (("L", 0.04), ("R", 0.03)):
        p = E.leg_lying(p, s_, out=out, back=-1)
        p = set_foot(p, s_, 20.0, 180.0, 20.0)
    for s_ in ("L", "R"):
        sh = joint(p, "upperarm." + s_)
        side = -1 if s_ == "L" else 1                                     # (turned: his left is towards -y here)
        p = arm(p, s_, Vector((sh.x - 0.36, sh.y + side * 0.14, 0.12)), Vector((0, side, -1.0)), fi=40.0, tw=0.0)
    return E.final(F.settle(E.final(p)))


def silas_body():
    """His body (the hands placed later, on the hero or the floor) up to the moment he is let go."""
    S = silas_solo()
    for f in range(LOCK + 1, REL + 9):
        S.append(_silas_after(f, S))
    return S


def silas_lowered(k_sl, k_lie, w):
    p = E.mix(k_sl, k_lie, w)
    for k in ("fL", "fR", "hL", "hR"):
        p.pop(k, None)
    return E.final(F.settle(E.final(p), CLEAR / SCALE))


def silas_flop(k_lie, f):
    """Down on his side, then over onto his face: prone's frames from FLOP on (its last is its first)."""
    dx = SB.c((S_END_X, 0, 0)).x - PRONE_F[0]["hx"]
    j0 = 48 - (N - FLOP)
    if f >= FLOP:
        return _shift(PRONE_F[j0 + f - FLOP], dx)
    p = E.mix(k_lie, _shift(PRONE_F[j0], dx), smooth((f - DOWN) / float(FLOP - DOWN)))
    for k in ("fL", "fR", "hL", "hR"):
        p.pop(k, None)
    return E.final(F.settle(E.final(p), CLEAR / SCALE))


# ---------------------------------------------------------------- the hero, given him
IDLE0 = vp.frames(c4.CLIPS["idle"])[0]


def solve_behind(p, S, bones=TRUNK_B, his=TRUNK_B, target=0.004, lo=-1.0, hi=0.6):
    """The hero's hips moved along x (forward as far as it goes) until his trunk and head just meet Silas's."""
    sv = pick(shapes(S, SB), his)

    def g(x):
        q = dict(p)
        q["hx"] = x
        return gap(pick(shapes(E.final(q), HB), bones), sv)[0]
    x0 = p["hx"]
    a, b = x0 + lo, x0 + hi
    if g(b) > target:
        return dict(p, hx=b)
    for _ in range(26):
        m = (a + b) / 2
        if g(m) > target:
            a = m
        else:
            b = m
    return dict(p, hx=a)


LOCK_H = lean_angles(34.0, back=10.0, neck=-10.0, head=-6.0)     # bent over his back as he takes him


def _hero_frames(S):
    H = [None] * (N + 1)
    seat = E.final(hero_seat())
    # ---- the lock: bent over his back, the hips solved so the chest meets his back by the real shapes
    pl = trunk(P(clL=H_CL[0], clR=H_CL[1]), 1.3, 0.6, LOCK_H, twists=H_SEAT_TW)
    pl = solve_behind(pl, S[LOCK])
    lx, lz = pl["hx"], pl["hz"]
    FL_, FR_ = (lx + 0.24, 0.15), (lx - 0.16, -0.15)
    # ---- the approach (0..25): quick steps in, on the engine's own stepping
    G = c4.G
    keys = [
        (0, IDLE0, "lin"),
        (6, G(hx=0.04, hz=0.63, chest=162, head=168, fR=(-0.13, 46)), "smooth"),
        (12, G(hx=0.46, hz=0.62, spine=172, chest=156, neck=156, head=166, fL=(0.84, 0), fR=(-0.13, 62), liftL=0.05), "smooth"),
        (17, G(hx=0.82, hz=0.61, spine=170, chest=154, neck=154, head=164, fL=(0.84, 30), fR=(0.58, 0), liftR=0.06,
               uaL=70, faL=120, uaR=40, faR=130), "smooth"),
        (22, G(hx=1.1, hz=0.61, spine=166, spine_mid=160, chest=152, neck=152, head=162, fL=(1.36, 0), fR=(0.58, 40), liftL=0.05,
               uaL=84, faL=112, uaR=70, faR=110, fiL=60, fiR=60), "smooth"),
        (26, G(hx=lx - 0.06, hz=0.6, spine=162, spine_mid=156, chest=148, neck=150, head=160, fL=(1.36, 10), fR=(FR_[0], 30),
               liftR=0.05, uaL=96, faL=106, uaR=88, faR=100, fiL=50, fiR=50), "smooth"),
    ]
    solved = [(f, vp.solve(p), e) for f, p, e in keys]
    for f in range(0, 27):
        H[f] = E.final(fix_floor_feet(vp.sample(solved, f)))
    # ---- into the hold (27..30) and down with him (30..46): his trunk from bent over him to upright behind him,
    # the hips down to his heels; each frame the hips' x solved by the shapes (chest to back, head to head)
    for f in range(27, 47):
        u = smooth((f - LOCK) / 16.0)
        a = tuple(x + (y - x) * u for x, y in zip(LOCK_H, [seat[b] for b in ("hips", "spine", "spine_mid", "chest", "neck", "head")]))
        z = tab([(26, H[26]["hz"]), (LOCK, lz), (34, 0.55), (38, 0.44), (42, 0.34), (46, seat["hz"])], f)
        p = trunk(P(clL=H_CL[0], clR=H_CL[1]), H[26]["hx"] if f < LOCK else lx, z, a, twists=H_SEAT_TW)
        if f < LOCK:
            w = smooth((f - 26) / 4.0)
            p = E.mix(H[26], p, w)
            p["hx"] = H[26]["hx"] + (lx - H[26]["hx"]) * w
            for k in ("hL", "hR", "fL", "fR"):
                p.pop(k, None)
        else:
            p = solve_behind(p, S[f], lo=-0.6, hi=0.3)
            if f >= 42:
                p["hx"] = p["hx"] + (seat["hx"] - p["hx"]) * smooth((f - 42) / 4.0)
        # legs: standing behind him, down onto the knees (38), back onto the heels (46)
        if f <= 34:
            fl = stepped_w([(22, 1.36, 0.088, 0.0, 0.0), (26, 1.36, 0.088, 10.0, 0.0), (29, FL_[0], FL_[1], 0.0, 8.0), (34, FL_[0], FL_[1], 10.0, 8.0)], f)
            fr = stepped_w([(26, FR_[0], -0.088, 30.0, 0.0), (29, FR_[0], FR_[1], 34.0, -10.0), (34, FR_[0], FR_[1], 44.0, -10.0)], f)
            p = _apply_step(p, "L", fl, HB)
            p = _apply_step(p, "R", fr, HB)
        else:
            v = smooth((f - 34) / 6.0)
            q0 = E.bones_world(H[34])[1]
            qs = E.bones_world(seat)[1]
            for s_ in ("L", "R"):
                k = q0["shin." + s_].lerp(qs["shin." + s_], v) + Vector((0, 0, 0.04 * math.sin(math.pi * v)))
                a_ = q0["foot." + s_].lerp(qs["foot." + s_], v)
                k = Vector((k.x, k.y, max(k.z, 0.072 + CLEAR)))
                p = E.leg_to(p, s_, k, a_)
                p = set_foot(p, s_, 40.0 + 110.0 * v, 0.0, 180.0 * smooth((f - 40) / 6.0))
                if E.lowest(E.final(p), ("toes." + s_,)) < CLEAR:
                    p = F.rest_foot(E.final(p), s_, CLEAR)
        p = guard_feet(p)
        if f <= 34:
            p = fix_floor_feet(p)
        if f >= LOCK - 3:
            w = smooth((f - (LOCK - 4)) / 4.0)
            q = hero_arms_on(dict(p), S[f], tighten=_pulse(f, LOCK, 2, 1.0))
            if w < 1.0:
                # the arms come round him from out wide (his head's frame), not through him
                hc, R = head_frame(S[f], SB)
                for s_, (e0, w0) in (("R", (Vector((-0.3, -0.55, 0.0)), Vector((0.0, -0.6, 0.12)))),
                                     ("L", (Vector((-0.4, 0.5, 0.1)), Vector((-0.25, 0.55, 0.25))))):
                    e1, w1 = (WRAP_R if s_ == "R" else WRAP_L)
                    ee, ww = hc + R @ e0.lerp(e1, w), hc + R @ w0.lerp(w1, w)
                    q = arm(q, s_, ww, ee - (joint(q, "upperarm." + s_) + ww) * 0.5)
            p = q
        H[f] = E.final(p)
    # ---- sitting on his heels, the hold on him (46..REL): his hips stay put, his trunk goes with him
    for f in range(47, REL + 1):
        lean, headf, headt, sl, sr, pitch, fight = _seat_offsets(f)
        sq = _pulse(f, SQUEEZE, 3, 1.0) + 0.5 * _pulse(f, LIMP, 4, 1.0)
        a = [CORE_H[b] - lean * 0.7 + 4.0 * sq for b in ("hips", "spine", "spine_mid", "chest")]
        a += [CORE_H["neck"] - lean * 0.5 + 6.0 * sq, CORE_H["head"] - lean * 0.3 + 8.0 * sq]
        p = trunk(P(clL=H_CL[0], clR=H_CL[1]), seat["hx"], seat["hz"], a, twists=H_SEAT_TW)
        p = hero_seiza(p)
        p["hz"] = seat["hz"]
        p["chest"] += 1.5 * math.sin(TAU * (f - 46) / 22.0)           # breathing hard through it
        p = head_clear(p, S[f])
        p = hero_arms_on(p, S[f], tighten=sq)
        H[f] = E.final(p)
    return H


def head_clear(p, S, want=0.0):
    """The hero's head tipped back (neck and head) just enough to clear Silas's head."""
    hv = pick(shapes(S, SB), ("head",))

    def g(t):
        q = dict(p)
        q["neck"] += t * 0.4
        q["head"] += t
        return gap(pick(shapes(E.final(q), HB), ("head",)), hv)[0]
    if g(0.0) >= want:
        return p
    a, b = 0.0, 30.0
    for _ in range(20):
        m = (a + b) / 2
        if g(m) < want:
            a = m
        else:
            b = m
    q = dict(p)
    q["neck"] += b * 0.4
    q["head"] += b
    return q


def _claw_point(p, Hf, grip):
    """Where his left wrist goes so the hand closes on the hero's forearm from below and in front (its surface)."""
    hs = pick(shapes(Hf, HB), ("forearm.R", "hand.R", "fingers.R"))
    d = Vector((0.45, 0.0, -1.0)).normalized()

    def g(r):
        q = arm(dict(p), "L", _s(grip + d * r), SB.cd(Vector((0.3, 0.6, -1.0))), fi=120.0, tw=-60.0)
        return gap(pick(shapes(E.final(q), SB), ("hand.L", "fingers.L")), hs)[0]
    a, b = 0.0, 0.2
    for _ in range(18):
        m = (a + b) / 2
        if g(m) < 0.002:
            a = m
        else:
            b = m
    return grip + d * b


def _right_reach(f):
    """Where his right hand goes (world): still going for the knife; at LIMP it drops onto the floor."""
    lean, headf, headt, sl, sr, pitch, fight = _seat_offsets(f) if f > 46 else (0, 0, 0, 0, 0, 0, 1.0)
    surge = fight * (_pulse(f, 57, 4, 1.0) + _pulse(f, 69, 4, 1.0) + _pulse(f, 81, 4, 0.8)) if f > 46 else 0.0
    reach = Vector((XS + 0.6 + 0.12 * surge, -0.27, 0.2 - 0.08 * surge))
    floor_pt = Vector((XS + 0.46, -0.3, 0.058 * SCALE + CLEAR))
    if f <= 46:
        w = _R30.lerp(reach, smooth((f - LOCK) / 16.0))
    elif f < LIMP:
        w = reach.lerp(floor_pt + Vector((0.04, 0, 0.1)), smooth((f - 88) / (LIMP - 88)))
    else:
        w = floor_pt
    fi = 15.0 + 70.0 * (1.0 - surge) * fight * (0.5 + 0.5 * math.sin(TAU * f / 7.0)) if f < LIMP else 30.0
    return w, fi


def _place_right(p, f, ele=4.0):
    w, fi = _right_reach(f)
    p = dict(p)
    p["clR"] = (p.get("clR", (4.0, 4.0))[0], ele)
    p = arm(p, "R", _s(w), SB.cd(Vector((0.0, -1.0, -0.6))), fi=fi, tw=150.0)
    if f >= LIMP:
        p = E.hand_rest(p, "R", start=60.0, target=CLEAR / SCALE)
    return E.final(p)


_R30 = None


def silas_right(S):
    """His right arm from LOCK on, before the hero's hold is fitted round him."""
    global _R30
    _R30 = SB.w(joint(S[LOCK], "hand.R"))
    out = list(S)
    for f in range(LOCK + 1, REL + 9):
        out[f] = _place_right(S[f], f)
    return out


def _silas_hands(S, H):
    """His hands from LOCK on: the right reaching for the knife (three surges; placed before the hold, here only
    dropped at the shoulder if the hold still lies on it), the left clawing at the forearm across his throat (tugging);
    weaker; LIMP: the right drops onto the floor, the left slides off into his lap."""
    out = list(S)
    l30 = SB.w(joint(S[LOCK], "hand.L"))
    for f in range(LOCK + 1, REL + 9):
        p = dict(S[f])
        lean, headf, headt, sl, sr, pitch, fight = _seat_offsets(f) if f > 46 else (0, 0, 0, 0, 0, 0, 1.0)
        hero_arm = pick(shapes(H[f], HB), ("upperarm.R", "forearm.R", "hand.R", "fingers.R"))
        if gap(pick(shapes(p, SB), ("clavicle.R", "upperarm.R")), hero_arm)[0] < -0.004:
            lo_, hi_ = -30.0, 4.0
            for _ in range(12):
                m = (lo_ + hi_) / 2
                if gap(pick(shapes(_place_right(p, f, m), SB), ("clavicle.R", "upperarm.R")), hero_arm)[0] < -0.004:
                    hi_ = m
                else:
                    lo_ = m
            p = _place_right(p, f, lo_)
        # ---- the left hand: up to the forearm across his throat, clawing at it
        qh, hh = E.bones_world(H[f])
        grip = hh["forearm.R"].lerp(hh["hand.R"], 0.8)
        tug = Vector((0, 0, -0.02)) * fight * (_pulse(f, 54, 2, 1.0) + _pulse(f, 63, 2, 1.0) + _pulse(f, 75, 2, 1.0) + _pulse(f, 87, 2, 0.6))
        fa = _claw_point(p, H[f], grip)
        lap = SB.w(joint(p, "spine")) + Vector((0.2, 0.08, 0.05))
        if f <= 38:
            wl = l30.lerp(fa, smooth((f - LOCK) / 8.0))
        elif f < LIMP:
            wl = fa + tug
        else:
            wl = fa.lerp(lap, smooth((f - LIMP) / 6.0))
        p = arm(p, "L", _s(wl), SB.cd(Vector((0.3, 0.6, -1.0))), fi=(120.0 if f < LIMP else 40.0), tw=-60.0)
        out[f] = E.final(p)
    return out


# ---------------------------------------------------------------- the hero lets go and lays him down
# He backs off on his knees (three knee-steps each side) holding Silas's shoulders, lowering him as far as the space
# he leaves allows (solved each frame); Silas's head comes down between his spread knees; then up onto one knee.
KNEE_STEPS = {"R": [(112, 0.0), (116, -0.24), (120, -0.24), (124, -0.48), (128, -0.48), (132, -0.72), (145, -0.72), (150, -0.86)],
              "L": [(114, 0.0), (118, -0.24), (122, -0.24), (126, -0.48), (130, -0.48), (134, -0.72)]}
KNEE_Y = [(REL, 0.27), (114, 0.27), (126, 0.33)]
END_FOOT_L = Vector((0.88, 0.37, 0.0))
ONE_KNEE = (144, 151)
LET_GO_HANDS = 124                      # his hands come off Silas's shoulders (the head is nearly down)


def _knee_x(s_, f, x0):
    T = KNEE_STEPS[s_]
    if f <= T[0][0]:
        return x0, 0.0
    for i in range(1, len(T)):
        f0, a = T[i - 1]
        f1, b = T[i]
        if f <= f1:
            u = (f - f0) / float(f1 - f0)
            moving = abs(b - a) > 1e-6
            return x0 + a + (b - a) * smooth(u), (0.05 * math.sin(math.pi * u) if moving else 0.0)
    return x0 + T[-1][1], 0.0


def _hero_body_end(f, k0):
    """The hero's body (no arms) after he lets go."""
    one = smooth((f - ONE_KNEE[0]) / float(ONE_KNEE[1] - ONE_KNEE[0]))
    kn = {}
    for s_, side in (("L", 1), ("R", -1)):
        x, lift = _knee_x(s_, f, k0[s_])
        y = tab(KNEE_Y, f) if not (s_ == "R" and f > 145) else tab([(145, 0.33), (150, 0.22)], f)
        kn[s_] = (Vector((x, side * y, 0.072 + CLEAR + lift)), lift)
    lean = tab([(REL, 0.0), (112, 6.0), (124, 14.0), (136, 16.0), (144, 10.0), (152, 18.0)], f)
    a = lean_angles(lean, back=6.0, neck=-6.0 - lean * 0.3, head=10.0 + lean * 0.6)
    back = tab([(REL, 0.24), (116, 0.22), (128, 0.12), (140, 0.1)], f)
    on_floor = [kn[s_][0].x for s_ in ("L", "R") if kn[s_][1] == 0.0] or [kn["R"][0].x]
    hx = sum(on_floor) / len(on_floor) - back
    if f >= ONE_KNEE[0]:
        hx = hx + (kn["R"][0].x + 0.03 - hx) * one
    p = trunk(P(clL=(8.0, 4.0), clR=(8.0, 4.0)), hx, 0.4, a)
    p["chest"] += 2.2 * math.sin(TAU * (f - REL) / 20.0)                # breathing hard
    planted = [s_ for s_ in ("L", "R") if kn[s_][1] == 0.0 and not (s_ == "L" and one > 0)] or ["R"]
    zs = []
    for s_ in planted:
        hip = joint(p, "thigh." + s_)
        k = kn[s_][0]
        d2 = THIGH ** 2 - (hip.x - k.x) ** 2 - (hip.y - k.y) ** 2
        zs.append(k.z + math.sqrt(max(0.0, d2)) - (hip.z - p["hz"]))
    p["hz"] = min(zs) - 0.003
    for s_, side in (("L", 1), ("R", -1)):
        k, lift = kn[s_]
        if s_ == "L" and one > 0:
            b = END_FOOT_L
            sl = vp.BASE
            ank1 = Vector((b.x - FOOT_LEN * math.cos(sl) * math.cos(rad(15)), b.y - FOOT_LEN * math.cos(sl) * math.sin(rad(15)),
                           BALL_Z + FOOT_LEN * math.sin(sl)))
            hip = joint(p, "thigh.L")
            kk = hip + (k - hip).normalized() * THIGH
            ank0 = kk + Vector((-0.98, 0.02, 0.0)).normalized() * SHIN
            if one < 1.0:
                ank = ank0.lerp(ank1, one) + Vector((0, 0, 0.14 * math.sin(math.pi * one)))
                p = air(p, "L", ank, 150.0 * (1 - one), 15.0 * one, Vector((1, 0.4, 0.5)), toes=180.0 * (1 - one))
            else:
                p = plant(p, "L", b.x, b.y, 0.0, 15.0, knee=0.4)
            continue
        hip = joint(p, "thigh." + s_)
        k = hip + (k - hip).normalized() * THIGH
        ank = k + Vector((-0.98, side * 0.02, 0.0)).normalized() * SHIN       # the shin back along the floor
        ank.z = max(ank.z, 0.066 + CLEAR + 0.004 + lift)
        ank = k + (ank - k).normalized() * SHIN
        p = E.leg_to(p, s_, k, ank)
        p = set_foot(p, s_, 150.0, 0.0, 180.0)
    return guard_feet(p)


def _on_surface(p, s_, at, d, his):
    """The hero's wrist out from a point of Silas along d, just so far that the hand rests on him."""
    def g(r):
        q = arm(dict(p), s_, at + d * r, Vector((-0.2, (1 if s_ == "L" else -1) * 1.0, -0.6)), fi=60.0)
        return gap(pick(shapes(E.final(q), HB), ("hand." + s_, "fingers." + s_)), his)[0]
    a, b = 0.0, 0.35
    for _ in range(16):
        m = (a + b) / 2
        if g(m) < 0.002:
            a = m
        else:
            b = m
    return at + d * b


def _end_pair(S, H):
    """The hero lets go, backs off on his knees lowering Silas as far as the space allows, lets him roll onto his face,
    and comes up onto one knee."""
    S, H = list(S), list(H)
    seat = E.final(hero_seat())
    qs = E.bones_world(seat)[1]
    k0 = {s_: qs["shin." + s_].x for s_ in ("L", "R")}
    k_sl = S[REL + 8]
    k_lie = _silas_lying_side(100.0)
    w_prev = 0.0
    r_hold = H[REL]
    for f in range(REL + 1, N + 1):
        p = _hero_body_end(f, k0)
        if f <= REL + 10:
            p = E.mix(r_hold, p, smooth((f - REL) / 10.0))
            for k in ("hL", "hR", "fL", "fR"):
                p.pop(k, None)
            p = guard_feet(p)
        if f <= REL + 8:
            Sf = S[f]
        elif f <= DOWN:
            # lowered as far as planned, but never into him (his trunk, head and legs)
            plan = smooth((f - (REL + 8)) / float(DOWN - REL - 8))
            mine = pick(shapes(E.final(p), HB), TRUNK_B + ("thigh.L", "thigh.R", "shin.L", "shin.R"))

            def clear(w):
                return gap(mine, shapes(silas_lowered(k_sl, k_lie, w), SB))[0]
            w = plan
            if clear(w) < 0.004:
                a_, b_ = w_prev, plan
                for _ in range(14):
                    m = (a_ + b_) / 2
                    if clear(m) >= 0.004:
                        a_ = m
                    else:
                        b_ = m
                w = a_
            w_prev = w = max(w_prev, w)
            Sf = silas_lowered(k_sl, k_lie, w)
            S.append(Sf)
        else:
            Sf = silas_flop(k_lie, f)
            S.append(Sf)
        # the hands: off the hold onto his shoulders, with him down, then off him onto his own knees
        p = head_clear(p, Sf, want=0.003)
        qv, hv = E.bones_world(Sf)
        sv_all = shapes(Sf, SB)
        _c, Rc = chest_frame(Sf, SB)
        for s_, side in (("L", 1), ("R", -1)):
            sh = SB.w(hv["upperarm." + s_])
            on = _on_surface(p, s_, sh, (Rc @ Vector((-0.35, side * 1.0, 0.15))).normalized(), sv_all)
            if f >= ONE_KNEE[0] and s_ == "L":
                rest = E.joint(E.final(p), "shin.L") + Vector((0.03, 0.0, 0.06))
            else:
                rest = E.joint(E.final(p), "shin." + s_) + Vector((0.06, -side * 0.02, 0.2))
            if f <= LET_GO:
                w0 = E.joint(r_hold, "hand." + s_)
                u = smooth((f - REL) / 6.0)
                out_ = (Rc @ Vector((0.0, side * 1.0, 0.0))).normalized() * 0.3 * math.sin(math.pi * u)
                tgt = w0.lerp(on, u) + out_ + Vector((0, 0, 0.12 * math.sin(math.pi * u)))
            elif f <= LET_GO_HANDS:
                tgt = on
            else:
                u = smooth((f - LET_GO_HANDS) / 7.0)
                tgt = on.lerp(rest, u) + Vector((0, side * 0.12, 0.1)) * math.sin(math.pi * u)
            p = arm(p, s_, tgt, Vector((-0.2, side * 1.0, -0.6)), fi=60.0 if f <= LET_GO_HANDS else 90.0, tw=side * -20.0)
        H[f] = E.final(p)
    return S, H


def _sleeper():
    S = silas_right(silas_body())
    H = _hero_frames(S)
    S = _silas_hands(S, [H[min(f, REL)] for f in range(N + 1)])
    S, H = _end_pair(S[:REL + 9], H)
    return H, S, PRONE_F[0]["hx"] + SB.c((S_END_X, 0, 0)).x - PRONE_F[0]["hx"]


# ================================================================ the clips
CLIPS = {}
SLEEPER_CONTACTS = [
    ("choke", "forearmR", "head", "hv"),        # the choking forearm across his jaw and throat (< 0: pressed in)
    ("palm", "handL", "head", "hv"),            # the left palm on the back of his head
    ("chest", "trunk", "trunk", "hv"),          # the hero's chest to his back
    ("heads", "head", "head", "hv"),
    ("claw", "handL", "forearmR", "vh"),        # his left hand on the choking forearm
]


def _build_sleeper():
    H, S, end_shift = _sleeper()
    note = ("SLEEPER: he dives for the knife, taken from behind as he rises; the rear naked choke, down onto the floor, "
            "the squeeze; he claws and reaches; limp; laid down, face down")
    CLIPS["fin_silas"] = pair_clip(H, LOCK, note, view=(1.22, 0.9, 3.1), partner=("fin_silas_v", D0, -1, 0, None, SCALE))
    CLIPS["fin_silas_v"] = pair_clip(S, LOCK, "SLEEPER: Silas (scaled 1.05): staggered, the dive, choked out, face down (prone)")
    REPORTS["fin_silas"] = (H, S, HB, SB, SLEEPER_CONTACTS, (LOCK, SQUEEZE, LIMP))


_build_sleeper()
