"""The floor, for the V4 body: chapter 1's escape and every clip that lies on the floor or gets up off it.

    python3 tools/blender/v4_escape.py [--only=a,b] [--every=N]     the floor table (no Blender scene needed)

Why: these clips were made for the first body (build_stickman.py ESCAPE_CLIPS, STORY_CLIPS) with
hand-tuned hip drops for ITS proportions and carried onto the V4 body frame by frame. The V4 body is
thicker (the belly ball is 0.165 deep, the head 0.21 round on a longer neck, the arms 25% longer), so
lying down it sank into the floor: the face 14 cm under the water in the escape, the shoulders and the
forearms 25 cm, the hands of a man propped on his elbows 32 cm. Here they're written for the V4 body,
every frame worked out against the floor (z = 0): what rests on the floor rests ON it (its lowest point
0..1 cm above), nothing goes through it, and nothing floats.

THE ESCAPE (the hero faces +x here; in the scene he runs to -x and the game turns him)
  trip          the chain takes his reaching foot mid-run: he pitches over it, the arms go out, the
                hands hit, the arms give, chest and face into the water full length, the legs slap down
  prone         face down, the cheek on the floor, breathing (also every man knocked down on his face)
  crawl         on his forearms through the water: two pulls a cycle, each forearm planted while the
                game drags the root through its surge, so nothing slides
  reach_grab    the right arm out along the floor, the fingers close on the katana's hilt (frame GRIP_F)
  prone_katana  face down, the hilt in his right fist by his head, the blade flat along the floor ahead
  rise_katana   up off the floor with the blade coming up with him, into katana_guard exactly
  disarm_kick   (a man) the spinning hook kick whose heel sweeps through the hands of a man in katana_guard
  disarmed      (the hero) the kick takes his hands: the grip breaks, a stagger back, shaking the hand,
                into the bare-handed guard
  prone_knife / rise_knife   the knife version of the last two (no longer in the escape)
EVERYWHERE
  lie lie_up lie_gun getup allfours rise    on the back, propped on the elbows, the gun coming up,
                getting up, on hands and knees, getting up off them (same lengths and timing as before)

How: each clip is generated frame by frame. The pose is designed with a few keys, then on every frame
the contacts are SOLVED against the floor from the body's real shapes (the same spheres and capsules
v4_rig.build_mesh makes it of): the torso is lowered onto the floor, a forearm or a hand placed flat on
it, a knee set down on it, the head rested on it. The engine's loop drift is cancelled on the contact
parts (so a resting cheek doesn't nod through the floor); the clips carry their own breathing."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

import build_stickman as bs
import v4_pose as vp
import v4_rig as r4
from v4_pose import P

if __name__ == "__main__":
    # the report: load every clip module the way the build does (v4_clips imports this one last), then ask it
    import sys
    import v4_clips  # noqa: F401
    import v4_escape
    only, every = None, 0
    for a in sys.argv:
        if a.startswith("--only="):
            only = set(a.split("=", 1)[1].split(","))
        if a.startswith("--every="):
            every = int(a.split("=", 1)[1])
    v4_escape.report(only, every)
    sys.exit(0)

import v4_katana  # noqa: E402  (v4_clips loads this module last, so the guard, the run and the katana are there)

FPS = 30
TAU = 2 * math.pi
CLEAR = 0.003                       # what rests on the floor sits this far above it (its lowest point)
UP, FO = r4.UP, r4.FO


# ================================================================ the body's shapes (as build_mesh makes them)
def _prims():
    out = {}
    for n, (_par, h, t, r) in r4.BONES.items():
        h, t = Vector(h), Vector(t)
        d = r4.REST_DIR[n]
        L = out.setdefault(n, [])
        if n == "head":
            L.append(("e", Vector((0, 0, bs.HEAD_CENTER)), (bs.HEAD_RADIUS,) * 3))
        elif n == "spine":
            L.append(("e", Vector((0, 0, 0.81)), (0.165, 0.165 * 1.05, 0.165 * 1.1)))
        elif n == "spine_mid":
            L.append(("e", Vector((0, 0, 0.875)), (0.152, 0.152 * 1.04, 0.152)))
        elif n == "chest":
            L.append(("e", Vector((0, 0, 0.94)), (0.155, 0.155 * 1.05, 0.155 * 0.97)))
        elif n == "neck":
            L.append(("c", h, t, r, None, r))
        elif n.startswith("clavicle"):
            L.append(("e", t, (0.06,) * 3))
        elif n.startswith("hand"):
            ys = -1 if n.endswith("R") else 1
            L.append(("e", h + d * 0.026, (0.047 * 0.82, 0.047 * 1.25, 0.047 * 1.05)))
            L.append(("e", h + Vector((0.026, 0.03 * ys, -0.02)), (0.02,) * 3))
            L.append(("e", h + Vector((0.042, 0.032 * ys, -0.042)), (0.018,) * 3))
        elif n.startswith("fingers"):
            for k in range(3):
                L.append(("e", h + d * (0.008 + 0.017 * k), (0.031 * 0.82, 0.031 * 1.45, 0.031)))
        elif n.startswith("foot"):
            L.append(("e", h + Vector((-0.022, 0, -0.016)), (0.043 * 1.1, 0.043, 0.043 * 0.9)))
            L.append(("c", h + Vector((0, 0, -0.012)), t, 0.038, None, 0.038))
        elif n.startswith("toes"):
            L.append(("c", h, t, 0.035, None, 0.035))
        elif r > 0:
            L.append(("c", h, t, r, r * (1.0 if n.startswith(("upperarm", "thigh")) else 0.97), r))
    return out


PRIMS = _prims()
REST_HEAD = {n: Vector(b[1]) for n, b in r4.BONES.items()}
PARTS = (("head", ("head",)), ("neck", ("neck",)), ("chest", ("chest", "spine_mid")), ("belly", ("spine",)),
         ("hips", ("hips",)), ("shoulders", ("clavicle.L", "clavicle.R", "upperarm.L", "upperarm.R")),
         ("forearms", ("forearm.L", "forearm.R")), ("hands", ("hand.L", "hand.R", "fingers.L", "fingers.R")),
         ("knees", ("thigh.L", "thigh.R", "shin.L", "shin.R")), ("feet", ("foot.L", "foot.R", "toes.L", "toes.R")))


def bones_world(p):
    """Every bone's head and world rotation (from its rest) for a solved pose: exactly what the rig gets."""
    q, pos = vp.world(p)
    heads = dict(pos)
    for n in r4.ORDER:
        if n not in heads:
            par = r4.BONES[n][0]
            heads[n] = heads[par] + q[par] @ (REST_HEAD[n] - REST_HEAD[par])
    return q, heads


def _low(prim, q, head, rest_head):
    """The lowest z of one shape, and its x there."""
    R = q.to_matrix()
    if prim[0] == "e":
        c = head + q @ (prim[1] - rest_head)
        s = prim[2]
        return c.z - math.sqrt(sum((R[2][j] * s[j]) ** 2 for j in range(3))), c.x
    _k, h, t, r, ch, ct = prim
    H, T = head + q @ (h - rest_head), head + q @ (t - rest_head)
    a = T - H
    a = a / a.length if a.length > 1e-9 else Vector((0, 0, 1))
    rim = r * math.sqrt(max(0.0, 1 - a.z * a.z))
    best = (1e9, 0.0)
    for P_, cap in ((H, ch), (T, ct)):
        z = P_.z - rim if cap is None else min(P_.z - rim, P_.z - cap)
        if z < best[0]:
            best = (z, P_.x)
    return best


def lows(p, world=None):
    """bone -> lowest z of its shapes (and x there)."""
    q, heads = world or bones_world(p)
    return {n: min((_low(pr, q[n], heads[n], REST_HEAD[n]) for pr in PRIMS[n]), default=(1e9, 0.0)) for n in r4.ORDER}


def parts(p, world=None):
    lb = lows(p, world)
    return {g: min(lb[b][0] for b in bones) for g, bones in PARTS}


def lowest(p, bones, world=None):
    lb = lows(p, world)
    return min(lb[b][0] for b in bones)


def head_centre(p, world=None):
    q, heads = world or bones_world(p)
    return heads["head"] + q["head"] @ Vector((0, 0, bs.HEAD_CENTER - 1.05))


def joint(p, name, world=None):
    q, heads = world or bones_world(p)
    return heads[name]


# ---------------------------------------------------------------- the katana, as the game mounts it (FighterFactory)
# On the right hand bone: from the wrist along the hand (wrist -> knuckles), the blade's width along the
# rig's depth axis (Blender +y) and its thickness along x, as in the rest pose; the mount is scaled 0.8.
SWORD = (("hilt", -0.04, (0.035, 0.2, 0.035)), ("guard", 0.07, (0.05, 0.025, 0.13)), ("blade", 0.55, (0.022, 0.95, 0.05)))
KNIFE = (("hilt", -0.02, (0.03, 0.11, 0.03)), ("blade", 0.13, (0.015, 0.22, 0.04)))
MOUNT = 0.8


def weapon_axes(p, world=None):
    """(wrist, along, width, thick): the weapon's frame in the world."""
    q, heads = world or bones_world(p)
    qh = q["hand.R"]
    return heads["hand.R"], qh @ Vector((0, 0, -1)), qh @ Vector((0, 1, 0)), qh @ Vector((1, 0, 0))


def weapon_low(p, kind=SWORD, world=None):
    """The lowest z of each part of the weapon (boxes), and the tip."""
    w, a, wd, th = weapon_axes(p, world)
    out = {}
    for name, c, (sx, sl, sw) in kind:
        ctr = w + a * (c * MOUNT)
        ext = abs(th.z) * sx * MOUNT / 2 + abs(a.z) * sl * MOUNT / 2 + abs(wd.z) * sw * MOUNT / 2
        out[name] = ctr.z - ext
    tip = w + a * ((kind[-1][1] + kind[-1][2][1] / 2) * MOUNT)
    return out, tip


def blade_points(p, kind=SWORD, n=12, world=None):
    """Points along the blade's spine (for the check against his own body)."""
    w, a, _wd, _th = weapon_axes(p, world)
    c, sl = kind[-1][1], kind[-1][2][1]
    s0, s1 = (c - sl / 2) * MOUNT, (c + sl / 2) * MOUNT
    return [w + a * (s0 + (s1 - s0) * i / (n - 1)) for i in range(n)]


def inside_body(pt, world, skip=("hand.R", "fingers.R", "hand.L", "fingers.L", "forearm.R", "forearm.L")):
    """How deep a point is inside his own body's shapes (m, > 0 inside), skipping the gripping hands."""
    q, heads = world
    worst = -1.0
    for n, prims in PRIMS.items():
        if n in skip:
            continue
        for pr in prims:
            rh = REST_HEAD[n]
            if pr[0] == "e":
                c = heads[n] + q[n] @ (pr[1] - rh)
                loc = q[n].inverted() @ (pt - c)
                s = pr[2]
                k = math.sqrt(sum((loc[i] / s[i]) ** 2 for i in range(3)))
                depth = (1 - k) * min(s)
            else:
                _k, h, t, r, ch, ct = pr
                H, T = heads[n] + q[n] @ (h - rh), heads[n] + q[n] @ (t - rh)
                ab = T - H
                u = max(0.0, min(1.0, (pt - H).dot(ab) / max(1e-9, ab.length_squared)))
                depth = r - (pt - (H + ab * u)).length
            worst = max(worst, depth)
    return worst


# ================================================================ the engine's own layers, accounted for
def shrug(ua):
    return min(22.0, max(0.0, (ua - 100.0) * 0.28))


def drift(f):
    tt = f / 30.0
    return (0.7 * math.sin(tt * 1.3) + 0.4 * math.sin(tt * 3.1 + 1.0), 0.9 * math.sin(tt * 0.9 + 2.0),
            0.8 * math.sin(tt * 1.7), 0.8 * math.sin(tt * 1.7 + 1.7))


def final(p):
    """The pose as the engine will bake it (lag off): solved, and the raised-arm shrug added."""
    p = vp.solve(p)
    vp.floor_guard(p)
    for s in ("L", "R"):
        ua = p.get("ua" + s, 0.0)
        if ua > 100.0:
            pro, ele = p.get("cl" + s, (0.0, 0.0))
            p["cl" + s] = (pro, ele + shrug(ua))
    return p


def out_key(p, f, loop):
    """A solved pose -> the key that bakes back to exactly it: the shrug and (loops) the drift taken off."""
    k = dict(p)
    for s in ("L", "R"):
        ua = k.get("ua" + s, 0.0)
        if ua > 100.0:
            pro, ele = k.get("cl" + s, (0.0, 0.0))
            k["cl" + s] = (pro, ele - shrug(ua))
        k.pop("h" + s, None)
        k.pop("_reach" + s, None)
        k.setdefault("ha" + s, k.get("fa" + s, 0.0))
    if loop:
        dh, dt, dl, dr = drift(f)
        k["head"] = k.get("head", 180.0) - dh
        k["tw_head"] = k.get("tw_head", 0.0) - dt
        k["faL"] = k.get("faL", 0.0) - dl
        k["faR"] = k.get("faR", 0.0) - dr
    return k


def clip(frames, keys, loop=False, hit=None, note="", shift=False, reach=None, react=None, aim=None, striker=None):
    return dict(frames=frames, keys=keys, hit=hit, load=None, loop=loop, aim=aim, reach=reach, react=react, note=note,
                striker=striker, shift=shift, breath=False, breaths=2, lag=False)


def baked(frames_list, loop):
    """Per-frame solved poses -> the clip's keys (every frame, linear)."""
    return [(f, out_key(p, f, loop), "lin") for f, p in enumerate(frames_list)]


# ================================================================ design keys, interpolated
def interp(keys, f):
    """Numeric design keys (frame, dict, ease) -> the values at frame f (tuples blended per element)."""
    if f <= keys[0][0]:
        return dict(keys[0][1])
    for i in range(1, len(keys)):
        f1, b, e = keys[i]
        f0, a, _ = keys[i - 1]
        if f <= f1:
            w = vp.ease(e, (f - f0) / float(max(1e-6, f1 - f0)))
            out = {}
            for k in set(a) | set(b):
                x, y = a.get(k, b.get(k)), b.get(k, a.get(k))
                if isinstance(x, tuple):
                    out[k] = tuple(u + (v - u) * w for u, v in zip(x, y))
                elif isinstance(x, (int, float)) and isinstance(y, (int, float)):
                    out[k] = x + (y - x) * w
                else:
                    out[k] = y if w >= 0.5 else x
            return out
    return dict(keys[-1][1])


# ================================================================ contact solvers
def side_angles(d):
    """A world direction -> (side-plane angle, yaw) for q_limb: d = Rz(yaw) (sin a, 0, -cos a)."""
    d = d.normalized()
    a = math.degrees(math.acos(max(-1.0, min(1.0, -d.z))))
    if d.x >= 0:
        return a, math.degrees(math.atan2(d.y, d.x)) if a > 1e-4 else 0.0
    return -a, math.degrees(math.atan2(-d.y, -d.x))


def shoulder(p, s, world=None):
    return joint(p, "upperarm." + s, world)


def place_arm(p, s, elbow, wrist, ha=None, tw=None):
    """Upper arm to the elbow point, forearm to the wrist point (world, 3D: the arm leaves the side plane
    as it must). The elbow is moved along the shoulder->elbow line onto the upper arm's length; the wrist
    along elbow->wrist onto the forearm's."""
    p = dict(p)
    sh = shoulder(final(p), s)
    e = Vector(elbow)
    d = e - sh
    a, yw = side_angles(d)
    p["ua" + s], p["yw_ua" + s] = a, yw
    e = sh + d.normalized() * UP
    w = Vector(wrist)
    a2, yw2 = side_angles(w - e)
    p["fa" + s], p["yw_fa" + s] = a2, yw2
    if ha is not None:
        p["ha" + s] = ha
    else:
        p["ha" + s] = a2
    if tw is not None:
        p["tw" + s] = tw
    p.pop("h" + s, None)
    return p


def elbow_on_floor(p, s, ex, z=None, inward=False):
    """The elbow at forward position ex and height z (default: the elbow ball resting on the floor), out to
    the side by as much as the upper arm's length then puts it (inward: under the body instead)."""
    sh = shoulder(final(p), s)
    z = 0.058 + CLEAR if z is None else z
    dx, dz = ex - sh.x, z - sh.z
    dy2 = UP * UP - dx * dx - dz * dz
    side = (1 if s == "L" else -1) * (-1 if inward else 1)
    if dy2 < 0:                                    # out of reach: straight at it, short of it
        v = Vector((dx, 0, dz)).normalized() * UP
        return Vector((sh.x + v.x, sh.y, sh.z + v.z))
    return Vector((ex, sh.y + side * math.sqrt(dy2), z))


def leg_to(p, s, knee, ankle):
    """Thigh to the knee point, shin to the ankle point (world, 3D), each moved along its line onto the
    bone's length."""
    p = dict(p)
    hip = joint(final(p), "thigh." + s)
    k = Vector(knee)
    a, yw = side_angles(k - hip)
    p["th" + s], p["yw_th" + s] = a, yw
    k = hip + (k - hip).normalized() * bs.THIGH
    a2, yw2 = side_angles(Vector(ankle) - k)
    p["sh" + s], p["yw_sh" + s] = a2, yw2
    p.pop("f" + s, None)
    return p


def leg_lying(p, s, knee_x=None, knee_z=None, ankle_z=None, out=0.0, back=-1, ankle_dx=None):
    """A leg lying along the floor away from the hips (back=-1: behind, towards -x; +1: in front): the knee
    resting on it (or at knee_z), the shin down to the ankle resting on it (or at ankle_z). The knee is
    `out` further out to the side than the hip, as far behind it as the thigh then reaches; or at knee_x,
    with as much more out to the side as the thigh's length then needs."""
    hip = joint(final(p), "thigh." + s)
    side = 1 if s == "L" else -1
    kz = 0.072 + CLEAR if knee_z is None else knee_z
    if knee_x is None:
        ky = hip.y + side * out
        dx2 = bs.THIGH ** 2 - (hip.z - kz) ** 2 - (ky - hip.y) ** 2
        knee_x = hip.x + back * math.sqrt(max(0.0, dx2))
    else:
        dy2 = bs.THIGH ** 2 - (hip.z - kz) ** 2 - (knee_x - hip.x) ** 2
        ky = hip.y + side * math.sqrt(max(0.0, dy2))
    knee = Vector((knee_x, ky, kz))
    az = 0.066 + CLEAR if ankle_z is None else ankle_z
    k = hip + (knee - hip).normalized() * bs.THIGH
    if ankle_dx is None:
        dx2 = bs.SHIN ** 2 - (k.z - az) ** 2
        ankle = Vector((k.x + back * math.sqrt(max(0.0, dx2)), ky + side * 0.01, az))
    else:
        dy2 = bs.SHIN ** 2 - (k.z - az) ** 2 - ankle_dx ** 2
        ankle = Vector((k.x + ankle_dx, ky + side * math.sqrt(max(0.0, dy2)) * 0.3, az))
        ankle = k + (ankle - k).normalized() * bs.SHIN
    return leg_to(p, s, knee, ankle)


def foot_rest(p, s, start, stop, target=CLEAR, toes=0.0):
    """The foot's pitch (an angle-posed leg) that lays it on the floor: turned from `start` towards `stop`
    until its lowest point comes down to the target (the first angle that touches). toes: the toes'
    pitch relative to the foot."""
    def h(fp):
        q = dict(p)
        q["fp" + s] = fp
        q["tp" + s] = fp + toes
        return lowest(final(q), ("foot." + s, "toes." + s))
    n = 60
    prev = start
    hp = h(start)
    best = (hp, start)
    if hp > target:
        for i in range(1, n + 1):
            fp = start + (stop - start) * i / n
            hv = h(fp)
            best = min(best, (hv, fp))
            if hv <= target:
                a, b = prev, fp
                for _ in range(30):
                    m = (a + b) / 2
                    if h(m) > target:
                        a = m
                    else:
                        b = m
                best = (target, (a + b) / 2)
                break
            prev = fp
    p = dict(p)
    p["fp" + s] = best[1]
    p["tp" + s] = best[1] + toes
    return p


def hand_rest(p, s, most=75.0, target=CLEAR, start=None):
    """The hand laid on the floor by the wrist alone: from `start` (default: the forearm's line; the
    hand's own side-plane angle) bent down until the hand (palm, knuckles or fingers) first touches, up to
    `most` degrees; or, if it's already through the floor there, bent up until it's on it."""
    a0 = p["fa" + s] if start is None else start
    sg = -1.0 if a0 > 0 else 1.0                    # towards 0 (straight down)

    def h(d):
        q = dict(p)
        q["ha" + s] = a0 + sg * d
        return lowest(final(q), ("hand." + s, "fingers." + s))
    p = dict(p)
    lo, hi = (0.0, most) if h(0.0) > target else (-most, 0.0)
    if h(hi) > target and h(lo) > target:
        p["ha" + s] = a0 + sg * most
        return p
    if h(lo) <= target and h(hi) <= target:
        p["ha" + s] = a0 - sg * most
        return p
    a, b = lo, hi
    for _ in range(30):
        m = (a + b) / 2
        if (h(m) > target) == (h(a) > target):
            a = m
        else:
            b = m
    p["ha" + s] = a0 + sg * (a + b) / 2
    return p


def lower_onto_floor(p, bones, target=CLEAR):
    """hz moved so the lowest of these bones' shapes is at the target height (limbs posed by angles move
    with the body; IK targets stay where they are)."""
    p = dict(p)
    for _ in range(3):
        m = lowest(final(p), bones)
        p["hz"] = p["hz"] + (target - m)
    return p


def rest_head(p, target=CLEAR, lo=60.0, hi=200.0, key="head"):
    """The head's (or neck's) angle that rests the head on the floor (its lowest point at the target)."""
    def h(a):
        q = dict(p)
        q[key] = a
        wq = bones_world(final(q))
        c = head_centre(q, wq)
        return c.z - bs.HEAD_RADIUS
    # the head lifts monotonically as the angle opens from pointing down towards pointing up (prone: 90 -> 180)
    a0, a1 = lo, hi
    if (h(a0) - target) * (h(a1) - target) > 0:
        return p
    for _ in range(40):
        m = (a0 + a1) / 2
        if (h(a0) - target) * (h(m) - target) <= 0:
            a1 = m
        else:
            a0 = m
    p = dict(p)
    p[key] = (a0 + a1) / 2
    return p


def arm_ik(p, s, wrist, pole):
    """Upper arm and forearm putting the wrist at the point, the elbow bent towards `pole` (a direction)."""
    sh = shoulder(final(p), s)
    w = Vector(wrist)
    d = w - sh
    L = max(1e-6, d.length)
    u = d / L
    if L >= UP + FO - 1e-4:
        e = sh + u * UP
        w = sh + u * (UP + FO - 1e-4)
    else:
        a = (UP * UP - FO * FO + L * L) / (2 * L)
        h = math.sqrt(max(0.0, UP * UP - a * a))
        v = Vector(pole) - u * Vector(pole).dot(u)
        v.normalize()
        e = sh + u * a + v * h
    return place_arm(p, s, e, w)


def arm_elbow_z(p, s, wrist, ez, out=1.0):
    """Upper arm and forearm putting the wrist at the point with the elbow at height ez (as near it as the
    arm allows), on the outer side (out=+1) or under the body (out=-1)."""
    sh = shoulder(final(p), s)
    w = Vector(wrist)
    d = w - sh
    L = max(1e-6, d.length)
    u = d / L
    if L >= UP + FO - 1e-4:
        return place_arm(p, s, sh + u * UP, sh + u * (UP + FO - 1e-4))
    a = (UP * UP - FO * FO + L * L) / (2 * L)
    h = math.sqrt(max(0.0, UP * UP - a * a))
    c = sh + u * a
    v1 = Vector((0, 0, 1)) - u * u.z
    if v1.length < 1e-6:
        v1 = Vector((1, 0, 0)) - u * u.x
    v1.normalize()
    v2 = u.cross(v1)
    # E(t) = c + h (cos t v1 + sin t v2); E.z = c.z + h cos t v1.z (v2.z = 0)
    k = (ez - c.z) / (h * v1.z) if h * v1.z > 1e-9 else 1.0
    t = math.acos(max(-1.0, min(1.0, k)))
    side = (1 if s == "L" else -1) * out
    best = None
    for tt in (t, -t):
        e = c + h * (math.cos(tt) * v1 + math.sin(tt) * v2)
        score = (e.y - sh.y) * side
        if best is None or score > best[0]:
            best = (score, e)
    return place_arm(p, s, best[1], w)


TORSO = ("hips", "spine", "spine_mid", "chest")
TRUNK = TORSO + ("head", "neck")


def mix(a, b, w):
    """Blend two pose dicts (numbers and tuples)."""
    out = dict(a)
    for k in set(a) | set(b):
        x, y = a.get(k, b.get(k)), b.get(k, a.get(k))
        if isinstance(x, tuple):
            out[k] = tuple(u + (v - u) * w for u, v in zip(x, y))
        elif isinstance(x, (int, float)) and isinstance(y, (int, float)):
            out[k] = x + (y - x) * w
        else:
            out[k] = y if w >= 0.5 else x
    return out


def smooth(u):
    u = max(0.0, min(1.0, u))
    return u * u * (3 - 2 * u)


# ================================================================ PRONE: face down on the floor
# The trunk lies flat (the belly ball and the chest on the floor), the head turned to his left with the
# right cheek on the floor (in the escape he faces -x, so that's his face towards the camera), the left
# forearm reaching ahead past his head, the right hand by his face, the legs straight back with the knees
# and the tops of the feet on the floor.
PRONE_TRUNK = dict(hips=90.0, spine=90.0, spine_mid=90.5, chest=91.0, neck=100.0, tw_head=68.0, tw_neck=10.0)
PRONE_TW_HEAD = PRONE_TRUNK["tw_head"]
PRONE_ELBOW = {"L": 0.1345, "R": 0.05}                      # forward of the shoulder (the left one where the crawl
PRONE_WRIST = {"L": (0.652, 0.2216), "R": (0.555, -0.22)}   # plants it first); where the wrists rest (x, y)
PRONE_TW = {"L": -180.0, "R": 180.0}                        # palms down


def prone_pose(hx=0.0, breath=0.0, head_lift=0.0, tw_head=None, fi=(30.0, 34.0), wrists=None, elbows=None):
    """Lying face down with the hips' head at hx. breath 0..1: the back filling (the chest and the
    shoulders rise off the floor a little, the hands and the knees stay where they are)."""
    t = dict(PRONE_TRUNK)
    if tw_head is not None:
        t["tw_head"] = tw_head
    p = P(hx=hx, hz=0.17, head=105.0, clL=(0.0, 3.0 * breath), clR=(0.0, 3.0 * breath),
          uaL=60, faL=90, uaR=60, faR=90, twL=PRONE_TW["L"], twR=PRONE_TW["R"], fiL=fi[0], fiR=fi[1],
          thL=-75, shL=-90, thR=-75, shR=-90, fpL=150, fpR=150, **t)
    p["chest"] += 1.6 * breath
    p["spine_mid"] += 0.8 * breath
    p = lower_onto_floor(p, TORSO)
    p = rest_head(p, CLEAR + head_lift)
    wr = wrists or PRONE_WRIST
    el = elbows or PRONE_ELBOW
    for s in ("L", "R"):
        e = elbow_on_floor(p, s, hx + 0.295 + el[s])
        p = place_arm(p, s, e, (hx + wr[s][0], wr[s][1], 0.058 + CLEAR))
        p = hand_rest(p, s)
    for s, out in (("L", 0.02), ("R", 0.035)):
        p = leg_lying(p, s, out=out)
        p = foot_rest(p, s, 185, 90)
    return p


def _prone():
    n = 48
    frames = []
    for f in range(n + 1):
        u = f / n
        b = 0.5 - 0.5 * math.cos(TAU * u)                       # one breath a loop: in, and out
        fi = (30 + 4 * math.sin(TAU * u * 2 + 0.6), 34 + 3 * math.sin(TAU * u * 2 + 2.1))
        frames.append(final(prone_pose(breath=b, fi=fi, tw_head=PRONE_TRUNK["tw_head"] + 2.0 * math.sin(TAU * u))))
    return frames


CLIPS = {}
CLIPS["prone"] = clip(48, baked(_prone(), True), loop=True,
                      note="face down: the cheek on the floor, the back rising with the breath, the hands flat")
PRONE0 = vp.frames(CLIPS["prone"])[0]


# ================================================================ TRIP
# The scene (StoryEscape.Trip / UpdateEscape): played at TRIP_SPEED while the root slides TRIP_SLIDE
# forward over TRIP_FALL seconds, eased out (k = t / TRIP_FALL, slide = 1 - (1 - k)^2); Impact() (the
# splash at his head) at TRIP_FALL, which is clip frame IMPACT_F. So the body is designed in the world
# (x from where the trip starts) and the root's slide taken off:
#   the hips keep the run's speed (3.85 m/s in the clip's time) until the hands are down, then brake to
#   a stop as the chest lands, exactly where the root stops (so prone takes over with no slide);
#   the reaching right foot's toe hooks the chain (0.44 m ahead of the root) and is dragged on with it 22 cm;
#   the hands land on the wet floor and skid on to where they rest, the arms give, the chest and the face
#   hit the water at IMPACT_F, the legs slap down behind, the head bounces and turns onto its cheek.
TRIP_SPEED, TRIP_FALL, TRIP_SLIDE = 0.45, 0.89, 1.25
IMPACT_F = TRIP_FALL * TRIP_SPEED * FPS                     # 12.0
RUN_V = 3.85 / FPS                                          # m per clip frame


def trip_root(f):
    k = min(1.0, f / IMPACT_F)
    return TRIP_SLIDE * (1 - (1 - k) ** 2)


def trip_hips(f):
    """The hips' world x: the run's speed until the hands are down, braking to a stop at the impact."""
    fc = 2 * TRIP_SLIDE / RUN_V - IMPACT_F                  # constant speed up to here, then a linear brake
    if f <= fc:
        return RUN_V * f
    if f >= IMPACT_F:
        return TRIP_SLIDE
    t = f - fc
    return RUN_V * fc + RUN_V * t - RUN_V * t * t / (2 * (IMPACT_F - fc))


def chain_drag(f):
    """The chain jumps forward with his foot (StoryEscape.ShakeChain: 0.22 m over 0.35 s)."""
    return 0.22 * smooth(f / (0.35 * TRIP_SPEED * FPS))


def foot_on_floor(p, s, ax, pitch, target=CLEAR):
    """An air foot at ankle x, pitched, its ankle height set so the foot's lowest point is at the target."""
    p = dict(p)
    z = 0.12
    for _ in range(4):
        p["f" + s] = (ax, z, pitch)
        for k in ("th" + s, "sh" + s, "fp" + s, "tp" + s, "_fp" + s, "_tp" + s):
            p.pop(k, None)
        z += target - lowest(final(p), ("foot." + s, "toes." + s))
    p["f" + s] = (ax, z, pitch)
    return p


def foot_air_clear(p, s, ax, az, pitch, target=CLEAR):
    """An air foot (ankle at ax, az, pitched), lifted just enough for the foot and the shin to clear the floor."""
    p = dict(p)
    for kk in ("th" + s, "sh" + s, "fp" + s, "tp" + s, "_fp" + s, "_tp" + s):
        p.pop(kk, None)
    for _ in range(4):
        p["f" + s] = (ax, az, pitch)
        m = lowest(final(p), ("foot." + s, "toes." + s, "shin." + s, "thigh." + s))
        if m >= target - 1e-4:
            break
        az += (target - m) * 1.5
    return p


def stepped(schedule, f):
    """A foot's place at frame f from its schedule [(frame, ball_x, heel_pitch), ...]: planted between
    entries that keep the ball where it is, an arc through the air between those that move it."""
    if f <= schedule[0][0]:
        return ("planted", schedule[0][1], schedule[0][2])
    for i in range(1, len(schedule)):
        f0, x0, p0 = schedule[i - 1]
        f1, x1, p1 = schedule[i]
        if f <= f1:
            u = (f - f0) / float(f1 - f0)
            if abs(x1 - x0) < 1e-6:
                return ("planted", x0, p0 + (p1 - p0) * smooth(u))
            a0, a1 = vp.ankle_of(x0, p0), vp.ankle_of(x1, p1)
            g = smooth(u)
            return ("air", a0[0] + (a1[0] - a0[0]) * g, a0[1] + (a1[1] - a0[1]) * g + 0.05 * math.sin(math.pi * u),
                    p0 + (p1 - p0) * g + 12.0 * math.sin(math.pi * u))
    return ("planted", schedule[-1][1], schedule[-1][2])


def _trip():
    import v4_moves
    run = vp.frames(v4_moves.CLIPS["run"])
    R7 = run[7]                                              # the right foot reaching for the floor
    n = 22
    hook = 0.39                                              # the ankle's x where the toe (0.44) hooks the chain
    # design keys: the trunk, the height while he is in the air, the free limbs (angles)
    D = [
        (0, {k: R7.get(k, 0.0) for k in ("hips", "spine", "spine_mid", "chest", "neck", "head", "tw_hips", "tw_spine", "tw_spine_mid",
                                         "tw_chest", "tw_head", "hz", "uaL", "faL", "uaR", "faR", "fiL", "fiR", "thL", "shL")}
         | {"fpL": R7["_fpL"], "tpL": R7["_tpL"], "twL": 0.0, "twR": 0.0}, "lin"),
        (2, dict(hips=171, spine=160, spine_mid=154, chest=148, neck=150, head=164, tw_hips=0, tw_spine=0, tw_spine_mid=0, tw_chest=0, tw_head=0,
                 hz=0.61, uaL=26, faL=96, uaR=34, faR=104, fiL=60, fiR=60, twL=-60, twR=60, thL=-26, shL=-78, fpL=40, tpL=24), "out"),
        (4, dict(hips=160, spine=140, spine_mid=130, chest=122, neck=126, head=146,
                 hz=0.56, uaL=70, faL=88, uaR=74, faR=92, fiL=25, fiR=25, twL=-140, twR=140, thL=-40, shL=-96, fpL=50, tpL=30,
                 thR=-14, shR=-82, fpR=60, tpR=36), "smooth"),
        (6, dict(hips=140, spine=118, spine_mid=106, chest=97, neck=100, head=124,
                 hz=0.47, uaL=64, faL=72, uaR=68, faR=76, fiL=15, fiR=15, twL=-180, twR=180, thL=-62, shL=-114, fpL=60, tpL=36,
                 thR=-50, shR=-116, fpR=70, tpR=40), "smooth"),
        (8, dict(hips=118, spine=102, spine_mid=93, chest=87, neck=92, head=120,
                 hz=0.37, fiL=15, fiR=15, thL=-74, shL=-122, fpL=70, tpL=40, thR=-68, shR=-126, fpR=74, tpR=40), "smooth"),
        (10, dict(hips=104, spine=95, spine_mid=90, chest=86, neck=98, head=130,
                  hz=0.27, fiL=20, fiR=20), "smooth"),
        (12, dict(hips=97, spine=92, spine_mid=90, chest=90, neck=102, head=104, fiL=30, fiR=30), "in"),
    ]
    p22 = PRONE0
    wr22 = {s: joint(p22, "hand." + s) for s in ("L", "R")}
    land = 8
    # the legs from the hands' landing on: the knees and the ankles let down onto the floor (heights)
    KZ = [(8, None), (10, 0.2), (12, 0.15), (13.5, 0.072 + CLEAR)]
    AZ = [(8, None), (10, 0.36), (12, 0.33), (13, 0.2), (14.5, 0.066 + CLEAR)]

    def height(tab, f):
        for i in range(1, len(tab)):
            f0, z0 = tab[i - 1]
            f1, z1 = tab[i]
            if f <= f1:
                if z0 is None:
                    return None
                return z0 + (z1 - z0) * vp.ease("in", (f - f0) / (f1 - f0))
        return tab[-1][1]
    out = []
    for f in range(n + 1):
        if f == n:
            out.append(dict(p22))
            break
        s_root = trip_root(f)
        hx = trip_hips(f) - s_root
        d = interp(D, min(f, 12))
        p = P(**d)
        p["hx"] = hx
        k_set = smooth((f - 12) / 3.0)                       # the trunk settling flat after the impact
        if f > 12:
            for k in TORSO + ("neck",):
                p[k] = D[-1][1][k] + (PRONE_TRUNK[k] - D[-1][1][k]) * k_set
        w_cl = 1 - smooth((f - 12) / 6.0)
        p["clL"], p["clR"] = (6.0 * w_cl, 4.0 * w_cl), (6.0 * w_cl, 4.0 * w_cl)
        if f <= 3:                                           # the toe hooked under the chain, dragged with it
            k = smooth(f / 1.5)
            ax = R7["fR"][0] + (hook + chain_drag(f) - s_root - 0.09 - R7["fR"][0]) * k
            p = foot_on_floor(p, "R", ax, 22 + 26 * smooth(f / 3.0))
            if f == 0:
                p["fR"] = R7["fR"]
        elif f <= 9:                                         # let go: the foot stays about where it was and
            u = (f - 3) / 7.0                                # rises behind him as the body goes on over it
            wx = 0.453 + (0.635 - 0.453) * u
            wz = 0.151 + 0.25 * math.sin(math.pi * min(1.0, u * 0.78)) * (1 - 0.25 * u) + 0.05 * u
            p = foot_air_clear(p, "R", wx - s_root, wz, 50.0 + 20.0 * u)
        # the trunk onto the floor from the impact on; before it, the chest comes down over the hands
        if f >= 10:
            m = lowest(final(p), TORSO + ("head",))
            tgt = {10: 0.07, 11: 0.025}.get(f, CLEAR)
            if f >= 11 or m < tgt:
                p["hz"] += tgt - m
        if f >= 12:
            p = lower_onto_floor(p, TORSO)
        # the head: up as he goes, the face into the water at the impact, a bounce, onto the cheek
        if f >= 12:
            bounce = {13: 0.012, 14: 0.016, 15: 0.01, 16: 0.004}.get(f, 0.0)
            p["tw_head"] = 0.0 if f == 12 else 68.0 * smooth((f - 13) / 7.0)
            p["tw_neck"] = PRONE_TRUNK["tw_neck"] * smooth((f - 13) / 7.0)
            p = rest_head(p, CLEAR + bounce)
        # the legs: angles in the air; from the landing, the knees and the ankles let down onto the floor
        kz, az = height(KZ, f), height(AZ, f)
        if kz is not None:
            for s, o in (("L", 0.02), ("R", 0.035)):
                p = leg_lying(p, s, knee_z=kz + (0.01 if s == "R" else 0.0), ankle_z=az + (0.03 if s == "R" else 0.0), out=o)
                if f >= 14:
                    p = foot_rest(p, s, 185, 90)
                else:
                    p["fp" + s] = 74 + (150 - 74) * smooth((f - 8) / 6.0)
                    p["tp" + s] = p["fp" + s]
        # the hands: out and down; from the landing, on the floor, skidding on to where they rest
        if f >= land:
            u = min(1.0, (f - land) / 4.5)
            sk = 1 - (1 - u) ** 2
            ez = 0.3 + (0.058 + CLEAR - 0.3) * smooth((f - land) / 4.0)
            for s in ("L", "R"):
                w_end = Vector((wr22[s].x + TRIP_SLIDE, wr22[s].y, wr22[s].z))
                w_land = w_end - Vector((0.2 if s == "L" else 0.16, -0.03 if s == "L" else 0.03, 0.0))
                w = w_land + (w_end - w_land) * sk
                w.x -= s_root
                p["tw" + s] = PRONE_TW[s]
                p = arm_elbow_z(p, s, w, ez)
                p = hand_rest(p, s, start=max(90.0, p["fa" + s]) if f < 12 else None)
        p["fiL"] = d["fiL"] if f <= 12 else 30 + (p22["fiL"] - 30) * smooth((f - 12) / 10.0)
        p["fiR"] = d["fiR"] if f <= 12 else 30 + (p22["fiR"] - 30) * smooth((f - 12) / 10.0)
        out.append(final(p))
    return out


CLIPS["trip"] = clip(22, baked(_trip(), False),
                     note="the chain takes his foot: pitched over it, hands out, they skid, chest and face into the water")


# ================================================================ CRAWL
# On his forearms through the water (StoryEscape: played at CRAWL_SPEED from D_Crawl while the game pulls
# the root forward in surges, one every PULL_T seconds: p = u - sin(2 pi u pulls) / (2 pi pulls), zero speed
# between pulls). Two pulls a cycle, left then right. While an arm pulls, its forearm (elbow and wrist) is
# planted: in the clip it moves back by exactly the root's surge, so in the world it stays put. The
# shoulder over it is held at the upper arm's length from the planted elbow by the chest heaving up and
# rolling towards it (the body is hauled up and over the elbow), the belly dragging on the floor; the
# other arm lifts and reaches forward to plant for the next pull. The head is up, on the katana. The legs
# drag behind, the knees on the floor, one drawn up a little with each pull.
CRAWL_SPEED, PULL_T = 0.95, 0.56
PULL = 0.25                                  # metres the root advances per pull (the scene's crawl distance / pulls)
CRAWL_N = 32
CRAWL_TRUNK = dict(hips=90.0, spine=90.0, spine_mid=92.0, chest=94.0, neck=112.0, head=131.0)
CRAWL_FOREARM_IN = 22.0                      # the planted forearms point in this far towards the centre line


def surge(u):
    """The root's advance through one pull (0..1 of a pull -> 0..1 of PULL)."""
    return u - math.sin(TAU * u) / TAU


def crawl_trunk(hx=0.0, heave=0.0, roll=0.0):
    t = dict(CRAWL_TRUNK)
    p = P(hx=hx, hz=0.17, **t)
    p["chest"] += heave
    p["spine_mid"] += heave * 0.75
    p["spine"] += heave * 0.25
    p["neck"] -= heave * 0.5
    p["tw_spine_mid"] = roll * 0.6
    p["tw_chest"] = roll
    p["tw_spine"] = roll * 0.25
    p["clL"], p["clR"] = (8.0, 6.0), (8.0, 6.0)
    return lower_onto_floor(p, ("hips", "spine"))


def _crawl_plant():
    """Where a forearm plants at the start of its pull (the shoulder at its rest height, the elbow half a
    pull ahead of it and out to the side as far as the upper arm then puts it on the floor)."""
    p = crawl_trunk()
    out = {}
    for s in ("L", "R"):
        sh = shoulder(final(p), s)
        side = 1 if s == "L" else -1
        dz = sh.z - (0.058 + CLEAR)
        dy = math.sqrt(UP * UP - (PULL / 2) ** 2 - dz * dz)
        e = Vector((sh.x + PULL / 2, sh.y + side * dy, 0.058 + CLEAR))
        a = math.radians(CRAWL_FOREARM_IN)
        w = e + Vector((FO * math.cos(a), -side * FO * math.sin(a), 0.0))
        out[s] = (e, w)
    return out


def _crawl():
    plant = _crawl_plant()
    frames = []
    for f in range(CRAWL_N + 1):
        k = f % CRAWL_N
        pull = "L" if k < 16 else "R"
        free = "R" if pull == "L" else "L"
        u = (k % 16) / 16.0
        back = PULL * surge(u)
        e_p, w_p = plant[pull]
        E = e_p - Vector((back, 0, 0))
        W = w_p - Vector((back, 0, 0))
        roll = (7.0 if pull == "L" else -7.0) * math.sin(math.pi * u)

        def dist(h):
            q = crawl_trunk(heave=h, roll=roll)
            return (shoulder(final(q), pull) - E).length
        a, b = -8.0, 30.0
        for _ in range(40):
            m = (a + b) / 2
            if dist(m) > UP:
                b = m
            else:
                a = m
        heave = (a + b) / 2
        p = crawl_trunk(heave=heave, roll=roll)
        p["fi" + pull] = 40.0 + 25.0 * smooth(u * 3)                # the fingers dig in as it pulls
        p = place_arm(p, pull, E, W, tw=PRONE_TW[pull])
        p = hand_rest(p, pull)
        # the free arm: up off the floor and forward to its next plant
        e_f, w_f = plant[free]
        g = smooth(u)
        lift = math.sin(math.pi * u)
        Wf = w_f - Vector((PULL * (1 - g), 0, 0)) + Vector((0, 0, 0.07 * lift))
        p["tw" + free] = PRONE_TW[free]
        p["fi" + free] = 40.0 - 15.0 * lift
        p = arm_elbow_z(p, free, Wf, 0.058 + CLEAR + 0.1 * lift)
        p = hand_rest(p, free) if lift < 0.05 else dict(p, **{"ha" + free: p["fa" + free] - 10 * lift})
        # the head up on the katana, bobbing with the heave
        p["head"] = CRAWL_TRUNK["head"] + 0.4 * heave - 3.0 * math.sin(TAU * u)
        p["tw_head"] = 6.0 * math.sin(TAU * f / CRAWL_N)
        # the legs drag, the knees on the floor; the leg on the pulling side draws up a little
        for s, o in (("L", 0.03), ("R", 0.045)):
            draw = math.sin(math.pi * u) if s == pull else 0.0
            rest = leg_lying(p, s, out=o)
            kx = joint(final(rest), "shin." + s).x + 0.08 * draw
            p = leg_lying(p, s, knee_x=kx, ankle_dx=-0.24 - 0.04 * draw) if draw > 0.01 else rest
            p = foot_rest(p, s, 185, 90)
        frames.append(final(p))
    return frames


CLIPS["crawl"] = clip(CRAWL_N, baked(_crawl(), True), loop=True,
                      note="on the forearms: each one planted through the root's surge, the chest heaved over it")


def blade_rest(p, kind=None, target=CLEAR, lo=40.0, hi=90.0):
    """The right hand's angle that lays the held blade on the floor: its lowest point (the tip, or the
    guard) at the target height; the fist rides on it. (Only between pointing down and level: past level
    the hilt, which runs back through the fist, takes the pommel down instead.)"""
    kind = kind or SWORD

    def h(a):
        q = dict(p)
        q["haR"] = a
        lw, _tip = weapon_low(final(q), kind)
        return min(lw.values())
    p = dict(p)
    a, b = lo, hi                                 # pointing further down lowers it: h rises with the angle (to 90+)
    if h(b) <= target:
        p["haR"] = b
        return p
    for _ in range(40):
        m = (a + b) / 2
        if h(m) > target:
            b = m
        else:
            a = m
    p["haR"] = (a + b) / 2
    return p


def hold_on_floor(p, wrist, ez=None, kind=None, elbow_x=None):
    """The right arm laid along the floor holding the weapon: the wrist at (x, y), its height raised just
    enough for the closed fist to clear the floor while the blade's tip rests on it."""
    z = 0.058 + CLEAR
    for _ in range(4):
        if elbow_x is not None:
            q = place_arm(p, "R", elbow_on_floor(p, "R", elbow_x), (wrist[0], wrist[1], z), tw=p.get("twR"))
        else:
            q = arm_elbow_z(p, "R", (wrist[0], wrist[1], z), ez if ez is not None else 0.058 + CLEAR)
        q = blade_rest(q, kind)
        m = lowest(final(q), ("hand.R", "fingers.R", "forearm.R"))
        if m >= CLEAR - 1e-4:
            break
        z += CLEAR - m
    return q


# ================================================================ REACH_GRAB and PRONE_KATANA
# The crawl stops a forearm's length short of the katana (StoryEscape: the root stops at D_Reach; the hand
# closes on the hilt at D_Grip, 0.47 s in: frame GRIP_F at 1x). The left forearm stays planted; the right
# arm comes up off the floor and reaches out along it, the shoulder shrugging forward, the fingers spread
# over the hilt; the hand settles on it and closes; then it draws the katana in, the blade sliding along
# the floor (its tip on it, never through), the head comes down onto the cheek: prone_katana.
GRIP_F = 14
GRIP_WRIST = (0.795, -0.2, 0.058 + CLEAR)          # the right wrist (the game's sword mount) at the grip
PK_WRIST = (0.575, -0.235)                         # where the right wrist lies by his head, holding it
PK_ELBOW = 0.06                                    # its elbow forward of the shoulder


def prone_katana_pose(breath=0.0, tremble=0.0, squeeze=0.0, fi_l=34.0, tw_head=None, kind=None):
    p = prone_pose(breath=breath, fi=(fi_l, 165.0 + 10.0 * squeeze), tw_head=tw_head,
                   wrists={"L": PRONE_WRIST["L"], "R": PK_WRIST}, elbows={"L": PRONE_ELBOW["L"], "R": PK_ELBOW})
    p["twR"] = PRONE_TW["R"] + tremble
    sh = shoulder(final(p), "R")
    return hold_on_floor(p, PK_WRIST, elbow_x=sh.x + PK_ELBOW, kind=kind)


def _reach_grab():
    crawl0 = vp.frames(CLIPS["crawl"])[0]
    pk0 = vp.frames(CLIPS["prone_katana"])[0]
    n = 26
    wr0 = joint(crawl0, "hand.R")
    wr_end = joint(pk0, "hand.R")
    gw = Vector(GRIP_WRIST)
    # the right wrist's path and the elbow's height (design keys)
    W = [(0, (wr0.x, wr0.y, wr0.z), 0.058 + CLEAR), (3, (wr0.x + 0.08, wr0.y - 0.03, 0.13), 0.16),
         (7, (gw.x - 0.08, gw.y - 0.02, 0.13), 0.13), (10, (gw.x, gw.y, gw.z + 0.045), 0.1),
         (12, (gw.x, gw.y, gw.z), 0.09), (GRIP_F, (gw.x, gw.y, gw.z), 0.09),
         (20, (gw.x - 0.14, gw.y - 0.02, gw.z), 0.07), (n, (wr_end.x, wr_end.y, wr_end.z), 0.058 + CLEAR)]

    def wpath(f):
        for i in range(1, len(W)):
            f0, a, za = W[i - 1]
            f1, b, zb = W[i]
            if f <= f1:
                u = smooth((f - f0) / (f1 - f0))
                return Vector(tuple(x + (y - x) * u for x, y in zip(a, b))), za + (zb - za) * u
        return Vector(W[-1][1]), W[-1][2]
    out = []
    for f in range(n + 1):
        if f == 0:
            out.append(dict(crawl0))
            continue
        if f == n:
            out.append(dict(pk0))
            break
        u_in = smooth(f / 9.0)                        # the stretch out to it
        u_back = smooth((f - GRIP_F) / (n - GRIP_F))   # and back down, holding it
        heave = 4.0 * u_in * (1 - u_back)
        roll = 6.0 * u_in * (1 - u_back)
        p = crawl_trunk(heave=heave, roll=roll)
        # towards the prone trunk as he comes back down
        for k in TORSO + ("neck",):
            p[k] = p[k] + (PRONE_TRUNK[k] - p[k]) * u_back
        p["clR"] = (6.0 * (1 - u_back), 6.0 + 20.0 * u_in * (1 - u_back))
        p["clL"] = (8.0 * (1 - u_back), 6.0 * (1 - u_back))
        p = lower_onto_floor(p, ("hips", "spine"))
        # the left forearm stays where the crawl planted it, then eases in to where prone_katana has it
        eL = joint(crawl0, "forearm.L").lerp(joint(pk0, "forearm.L"), u_back)
        wL = joint(crawl0, "hand.L").lerp(joint(pk0, "hand.L"), u_back)
        p["fiL"] = 60.0 + (pk0["fiL"] - 60.0) * u_back
        p["twL"] = PRONE_TW["L"]
        p = place_arm(p, "L", elbow_on_floor(p, "L", eL.x), wL, tw=PRONE_TW["L"])
        p = hand_rest(p, "L")
        # the right arm
        w, ez = wpath(f)
        p["twR"] = PRONE_TW["R"]
        fi = 15.0 if f <= 11 else (15.0 + 150.0 * smooth((f - 11) / (GRIP_F - 11)) if f <= GRIP_F else 165.0)
        p["fiR"] = fi
        if f >= 11:
            p = hold_on_floor(p, (w.x, w.y), ez=ez)   # the hand on the hilt: the blade lies on the floor
        else:
            p = arm_elbow_z(p, "R", w, ez)
            p["haR"] = p["faR"] - 8.0 * smooth(f / 10.0)   # the open hand reaching, flat over it
            if f >= 9:
                p = hand_rest(p, "R", start=p["haR"])
        # the head: up on it, then down onto the cheek, turned to his left
        hu = CRAWL_TRUNK["head"] + 4.0 * u_in
        p["tw_head"] = -10.0 * u_in * (1 - u_back) + PRONE_TRUNK["tw_head"] * u_back
        p["tw_neck"] = PRONE_TRUNK["tw_neck"] * u_back
        p["head"] = hu
        if u_back > 0:
            rest = rest_head(dict(p), CLEAR)
            p["head"] = hu + (rest["head"] - hu) * u_back
            if lowest(final(p), ("head",)) < CLEAR:
                p = rest_head(p, CLEAR)
        # the legs as the crawl left them, then lying
        for s, o in (("L", 0.03), ("R", 0.045)):
            p = leg_lying(p, s, out=o)
            p = foot_rest(p, s, 185, 90)
        out.append(final(p))
    return out


def _prone_katana(kind=None):
    n = 40
    frames = []
    for f in range(n + 1):
        u = f / n
        b = 0.5 - 0.5 * math.cos(TAU * u * 2)                     # two quick breaths a loop: his heart racing
        tr = 2.2 * math.sin(TAU * u * 10) + 1.2 * math.sin(TAU * u * 6 + 1.1)   # the hand shaking on the hilt
        sq = 0.5 + 0.5 * math.sin(TAU * u * 2 + 0.7)
        frames.append(final(prone_katana_pose(breath=b, tremble=tr, squeeze=sq, fi_l=34 + 6 * math.sin(TAU * u * 2 + 2.0),
                                              tw_head=PRONE_TRUNK["tw_head"] + 1.5 * math.sin(TAU * u), kind=kind)))
    return frames


CLIPS["prone_katana"] = clip(40, baked(_prone_katana(), True), loop=True,
                             note="face down, the katana's hilt in his fist by his head, the blade along the floor: shaking")
CLIPS["prone_knife"] = clip(40, baked(_prone_katana(KNIFE), True), loop=True,
                            note="face down, the knife in his fist by his head, its point on the floor: shaking")
CLIPS["reach_grab"] = clip(26, baked(_reach_grab(), False),
                           note="the arm out along the floor, the fingers close on the hilt (frame 14), the katana drawn in")


# ================================================================ RISE_KATANA
# Up off the floor with the katana (StoryEscape: from prone_katana, played at RISE_SPEED; the game hands
# straight over to katana_guard, so the last frame IS katana_guard's first). The left palm comes back under
# the shoulder and pushes; the head comes up onto the men; the right fist lifts the blade off the floor and
# keeps its point out in front (never down into the floor, never across himself); the right knee comes
# under him, then the left foot forward: a kneel; the left hand joins the hilt; he stands into chudan.
RISE_SPEED = 0.85
RISE_N = 48
KG0 = vp.frames(v4_katana.CLIPS["katana_guard"])[0]


def kneel_knee(p, s, kx, ankle_x, ankle_z, out=0.0):
    """A knee on the floor at kx (its lateral place by the thigh's length), the shin back to the ankle."""
    hip = joint(final(p), "thigh." + s)
    side = 1 if s == "L" else -1
    kz = 0.072 + CLEAR
    dy2 = bs.THIGH ** 2 - (hip.z - kz) ** 2 - (kx - hip.x) ** 2
    ky = hip.y + side * (math.sqrt(dy2) if dy2 > 0 else 0.0)
    knee = Vector((kx, ky, kz))
    k = hip + (knee - hip).normalized() * bs.THIGH
    a = Vector((ankle_x, ky + side * 0.01, ankle_z))
    a = k + (a - k).normalized() * bs.SHIN
    return leg_to(p, s, knee, a)


def knee_at(p, s, kx, kz, ankle):
    """The knee at (kx, kz), as far out to the side as the thigh's length puts it (or in the side plane, lower,
    if it can't reach), the shin to the ankle point."""
    hip = joint(final(p), "thigh." + s)
    side = 1 if s == "L" else -1
    dy2 = bs.THIGH ** 2 - (hip.z - kz) ** 2 - (kx - hip.x) ** 2
    if dy2 >= 0:
        knee = Vector((kx, hip.y + side * math.sqrt(dy2), kz))
    else:
        v = Vector((kx - hip.x, 0.0, kz - hip.z)).normalized() * bs.THIGH
        knee = hip + v
    k = knee
    a = k + (Vector(ankle) - k).normalized() * bs.SHIN
    return leg_to(p, s, knee, a)


def solve_knee_height(p, s, target=CLEAR, lo=0.2, hi=0.7):
    """The hips' height that brings this leg's knee (its leg set by a foot target) down onto the floor."""
    def h(z):
        q = dict(p)
        q["hz"] = z
        return lowest(final(q), ("thigh." + s, "shin." + s))
    a, b = lo, hi
    for _ in range(40):
        m = (a + b) / 2
        if h(m) > target:
            b = m
        else:
            a = m
    p = dict(p)
    p["hz"] = (a + b) / 2
    return p


def kneel_pose(hx=-0.03, lead=0.42, back=-0.27, heel=75.0, trunk=None, **kw):
    """On the right knee, the left foot planted ahead (ball at `lead`), the right foot's toes tucked under
    behind the knee (a planted ball with the heel up); the hips' height is what sets the knee on the floor."""
    t = trunk or dict(hips=174, spine=170, spine_mid=167, chest=165, neck=163, head=170)
    p = P(hx=hx, hz=0.42, clL=(6.0, 4.0), clR=(6.0, 4.0), fL=(lead, 0), fR=(back, heel), **t)
    p.update(kw)
    return solve_knee_height(p, "R")


KNIFE_STANCE = None                      # the knife's stance (made from the fists' guard, below)


def _rise_katana(kind=None, start="prone_katana", end=None, n=None, grips=None):
    kind = kind or SWORD
    end = end if end is not None else KG0
    n = n or RISE_N
    pk0 = vp.frames(CLIPS[start])[0]
    out = []
    PUSH_F, KNEEL_F = 14, 22
    k30, k38 = KNEEL_F + round((n - KNEEL_F) * 8 / 26), KNEEL_F + round((n - KNEEL_F) * 16 / 26)
    gr = grips or (v4_katana.grip(0.34, 0.6, 118), v4_katana.grip(0.33, 0.72, 126), v4_katana.grip(0.31, 0.8, 131))
    wl0 = joint(pk0, "hand.L")
    push = Vector((0.4, 0.2, 0.058 + CLEAR))                          # where the left palm pushes from
    K22 = kneel_pose(**gr[0])
    K22 = vp.solve(K22)
    k22w = bones_world(final(K22))
    # ---- down on the floor (0..PUSH_F): solved frame by frame
    D = [
        (0, dict(hips=90, spine=90, spine_mid=90.5, chest=91, neck=100, head=pk0["head"], hx=0.0), "lin"),
        (6, dict(hips=90, spine=92, spine_mid=96, chest=103, neck=122, head=146, hx=0.0), "smooth"),
        (PUSH_F, dict(hips=118, spine=126, spine_mid=133, chest=140, neck=150, head=162, hx=-0.07), "smooth"),
        (KNEEL_F, {k: K22[k] for k in ("hips", "spine", "spine_mid", "chest", "neck", "head", "hx")}, "smooth"),
    ]
    R = [(0, None, None), (5, (0.52, -0.25, 0.1), 98.0), (10, (0.48, -0.24, 0.24), 104.0), (PUSH_F, (0.44, -0.22, 0.36), 110.0)]

    def rpath(f):
        r0 = (joint(pk0, "hand.R").x, joint(pk0, "hand.R").y, joint(pk0, "hand.R").z)
        for i in range(1, len(R)):
            f0, a, a0 = R[i - 1]
            f1, b, ang = R[i]
            a = a or r0
            a0 = a0 if a0 is not None else pk0["haR"]
            if f <= f1:
                u = smooth((f - f0) / (f1 - f0))
                return Vector(tuple(x + (y - x) * u for x, y in zip(a, b))), a0 + (ang - a0) * u
        return Vector(R[-1][1]), R[-1][2]
    kR_back = -0.27
    aL22 = vp.ankle_of(0.42, 0)
    for f in range(KNEEL_F + 1):
        if f == 0:
            out.append(dict(pk0))
            continue
        if f == KNEEL_F:
            out.append(dict(K22))
            break
        d = interp(D, f)
        p = P(hips=d["hips"], spine=d["spine"], spine_mid=d["spine_mid"], chest=d["chest"], neck=d["neck"], head=d["head"],
              hx=d["hx"], hz=0.17, clL=(6.0, 4.0), clR=(6.0, 4.0), tw_head=PRONE_TW_HEAD * (1 - smooth(f / 8.0)),
              tw_neck=PRONE_TRUNK["tw_neck"] * (1 - smooth(f / 8.0)))
        k = smooth((f - 5) / (PUSH_F - 5))
        # the legs (they carry him once the push starts): lying, then the knees drawn up under him; from the
        # push on, the right knee planted under him (toes tucked behind) and the left foot swinging through
        if f <= PUSH_F:
            for s, o, kx in (("L", 0.02, -0.12), ("R", 0.035, 0.0)):
                rest = leg_lying(p, s, out=o)
                kx0 = joint(final(rest), "shin." + s).x
                if f <= 5:
                    p = foot_rest(rest, s, 185, 90)
                else:
                    kk = kx0 + (kx - kx0) * k
                    p = kneel_knee(p, s, kk, kk - 0.29 + 0.02 * k, 0.07 + 0.065 * k)
                    p = foot_rest(p, s, 170, 60)
            p = lower_onto_floor(p, TORSO + ("thigh.L", "thigh.R", "shin.L", "shin.R"))
        else:
            u = (f - PUSH_F) / (KNEEL_F - PUSH_F)
            p["fR"] = (kR_back, 75.0)
            for kk in ("thR", "shR", "fpR", "tpR"):
                p.pop(kk, None)
            # the left ankle's arc: up off its knee and forward to its plant
            a0 = (-0.41, 0.135)
            g = smooth(u)
            ax = a0[0] + (aL22[0] - a0[0]) * g
            az = a0[1] + (aL22[1] - a0[1]) * g + 0.2 * math.sin(math.pi * min(1.0, u * 1.15))
            p = solve_knee_height(foot_air_clear(p, "L", ax, az, 30.0 * (1 - g)), "R")
            p = foot_air_clear(p, "L", ax, az, 30.0 * (1 - g))
        # the left arm: back under the shoulder (0..6), pushing (6..PUSH_F+1), then up to the hilt
        p["fiL"] = 34.0
        if f <= PUSH_F + 1:
            p["twL"] = PRONE_TW["L"]
            w = wl0.lerp(push, smooth(f / 6.0))
            p = arm_elbow_z(p, "L", w, 0.058 + CLEAR + 0.3 * smooth(f / 6.0))
            p = hand_rest(p, "L", start=90.0)
        else:
            u = smooth((f - PUSH_F - 1) / (KNEEL_F - PUSH_F - 1))
            tgt = k22w[1]["hand.L"]
            w = push.lerp(tgt, u) + Vector((0, 0, 0.08 * math.sin(math.pi * u)))
            p = arm_elbow_z(p, "L", w, 0.2 + (k22w[1]["forearm.L"].z - 0.2) * u, out=1.0)
            p["haL"] = p["faL"] + (K22["haL"] - p["faL"]) * u
            p["twL"] = PRONE_TW["L"] + (K22.get("twL", 0.0) - PRONE_TW["L"]) * u
            p["fiL"] = 34.0 + (165.0 - 34.0) * u
        # the katana's arm: the fist lifts the blade off the floor, its point out in front
        if f <= PUSH_F:
            w, ang = rpath(f)
            ez = max(0.058 + CLEAR, w.z - 0.14 + 0.12 * smooth(f / 10.0))
        else:
            u = smooth((f - PUSH_F) / (KNEEL_F - PUSH_F))
            w0, ang0 = rpath(PUSH_F)
            w = w0.lerp(k22w[1]["hand.R"], u)
            ang = ang0 + (K22["haR"] - ang0) * u
            ez = (w0.z - 0.02) + (k22w[1]["forearm.R"].z - (w0.z - 0.02)) * u
        p["twR"] = PRONE_TW["R"] + (K22.get("twR", 0.0) - PRONE_TW["R"]) * smooth(f / KNEEL_F)
        p["fiR"] = 165.0
        p = arm_elbow_z(p, "R", w, ez)
        p["haR"] = ang
        if f <= 2:
            p = blade_rest(p, kind=kind, lo=40.0, hi=min(90.0, ang + 1.0))
        out.append(final(p))
    # ---- standing up (KNEEL_F..n): the engine's own sampling (hands by IK) into the end pose, the feet stepped
    fR_end, fL_end = end["fR"], end["fL"]
    keys = [
        (KNEEL_F, K22, "lin"),
        (k30, P(end, hx=-0.01, hz=0.52, hips=177, spine=170, spine_mid=168, chest=166, neck=162, head=169,
                fL=(0.42, 0), fR=(kR_back, 58), **gr[1]), "smooth"),
        (k38, P(end, hz=0.6, fL=(0.42, 0), fR=(fR_end[0], fR_end[1] + 2), **gr[2]), "smooth"),
        (n, end, "smooth"),
    ]
    solved = [(f, vp.solve(p), e) for f, p, e in keys]
    feet = {"R": [(KNEEL_F, kR_back, 75.0), (k30, kR_back, 58.0), (k30 + 1, kR_back, 58.0), (k38 - 1, fR_end[0], fR_end[1] + 2),
                  (n, fR_end[0], fR_end[1])],
            "L": [(KNEEL_F, 0.42, 0.0), (k38 + 1, 0.42, 0.0), (n - 2, fL_end[0], 0.0), (n, fL_end[0], 0.0)]}
    for f in range(KNEEL_F + 1, n + 1):
        if f == n:
            out.append(dict(end))
            break
        p = vp.sample(solved, f)
        for s in ("L", "R"):
            st = stepped(feet[s], f)
            if st[0] == "planted":
                p["f" + s] = (st[1], st[2])
                for kk in ("th" + s, "sh" + s, "_fp" + s, "_tp" + s):
                    p.pop(kk, None)
            else:
                p = foot_air_clear(p, s, st[1], st[2], st[3])
        out.append(final(vp.solve(p)))
    return out


CLIPS["rise_katana"] = clip(RISE_N, baked(_rise_katana(), False),
                            note="up off the floor with the katana, its point out in front all the way, into katana_guard")


def _knife_stance():
    import v4_clips as c4
    return vp.solve(P(c4.GUARD, hR=(0.4, 0.98), haR=104.0, twR=20.0, fiR=165.0))


KNIFE_STANCE = _knife_stance()
CLIPS["rise_knife"] = clip(44, baked(_rise_katana(KNIFE, "prone_knife", KNIFE_STANCE, 44,
                                                  (dict(hR=(0.36, 0.6), haR=96.0, hL=(0.3, 0.5), fiL=90.0),
                                                   dict(hR=(0.38, 0.76), haR=100.0, hL=(0.36, 0.86)),
                                                   dict(hR=(0.4, 0.9), haR=103.0, hL=(0.4, 1.0)))), False),
                           note="up off the floor with the knife, its point out in front, into a knife-forward guard")


# ================================================================ DISARM_KICK (a man) and DISARMED (the hero)
# The man comes in with rush_in (it ends on GUARD, moved 1.1 on: its endShift), then this: a SPINNING HOOK
# KICK off the lead foot. He pivots on the ball of his left foot and turns his back (clockwise, seen from
# above), the head whipping round first to find the hands again, the right knee chambered tight; as his
# back passes the hero the leg shoots out straight from the hip, the heel sweeping through the hands of a
# man in katana_guard at their height (0.79-0.85), the trunk leaning away from it; the spin carries the
# leg on round and down, and he lands it behind him, back on guard. The hero's disarmed is the other side
# of that frame.
DK_N, DK_HIT = 24, 10


def rotz(v, deg):
    a = math.radians(deg)
    c, s = math.cos(a), math.sin(a)
    return Vector((v.x * c - v.y * s, v.x * s + v.y * c, v.z))


def leg_ik(p, s, ankle, pole):
    """Thigh and shin putting the ankle at the point, the knee bent towards `pole` (a direction)."""
    hip = joint(final(p), "thigh." + s)
    a = Vector(ankle)
    d = a - hip
    L = max(1e-6, d.length)
    u = d / L
    T, S = bs.THIGH, bs.SHIN
    if L >= T + S - 1e-4:
        k = hip + u * T
        a = hip + u * (T + S - 1e-4)
    else:
        x = (T * T - S * S + L * L) / (2 * L)
        h = math.sqrt(max(0.0, T * T - x * x))
        v = Vector(pole) - u * Vector(pole).dot(u)
        v.normalize()
        k = hip + u * x + v * h
    return leg_to(p, s, k, a)


def _disarm_kick():
    import v4_clips as c4
    G = vp.solve(c4.GUARD)
    qg, pg = vp.world(final(G))
    gw = bones_world(final(G))
    # the guard's fists in the chest's own (rest) frame, so the arms ride the spin and the lean
    off_g = {s: qg["chest"].inverted() @ (gw[1]["hand." + s] - pg["chest"]) for s in ("L", "R")}
    tucked = {"L": Vector((0.2, 0.1, 0.0)), "R": Vector((0.18, -0.08, 0.03))}
    fling = Vector((-0.12, 0.42, -0.06))
    STEP = 0.36                                     # the lead foot steps in this far; he pivots on it
    PHI = [(0, 0.0), (3, -20.0), (6, -125.0), (8, -205.0), (DK_HIT, -270.0), (13, -318.0), (16, -350.0), (DK_N, -360.0)]
    HX = [(0, 0.0), (2, 0.05), (5, 0.25), (DK_HIT, 0.33), (16, 0.37), (DK_N, STEP)]
    HZ = [(0, G["hz"]), (2, G["hz"] - 0.03), (6, 0.655), (DK_HIT, 0.66), (14, 0.63), (17, 0.6), (DK_N, G["hz"])]
    LEAN = [(0, 0.0), (5, 10.0), (DK_HIT, 45.0), (13, 26.0), (17, 4.0), (DK_N, 0.0)]
    feetL = [(0, G["fL"][0], 0.0), (1, G["fL"][0], 12.0), (4, G["fL"][0] + STEP, 24.0), (9, G["fL"][0] + STEP, 34.0),
             (18, G["fL"][0] + STEP, 8.0), (DK_N, G["fL"][0] + STEP, 0.0)]

    def tab(T, f, ease="smooth"):
        for i in range(1, len(T)):
            f0, a = T[i - 1]
            f1, b = T[i]
            if f <= f1:
                return a + (b - a) * vp.ease(ease, (f - f0) / (f1 - f0))
        return T[-1][1]
    out = []
    for f in range(DK_N + 1):
        if f == 0:
            out.append(dict(G))
            continue
        if f == DK_N:
            out.append(_at(G, STEP))
            break
        phi = tab(PHI, f, "lin") if f <= DK_HIT else tab(PHI, f, "out")
        hx, hz, lean = tab(HX, f), tab(HZ, f), tab(LEAN, f)
        # the trunk turns as one with a small wave (the hips lead, the chest a beat behind) and leans away
        # from the kicking leg (in the world that's back, -x, at the hit)
        lag = {"hips": 0.0, "spine": 6.0, "spine_mid": 10.0, "chest": 14.0}
        ramp = min(1.0, f / 3.0) * (1 - smooth((f - 16) / 6.0))
        p = P(hx=hx, hz=hz, clL=(4.0, 6.0), clR=(4.0, 6.0))
        for b, ang in (("hips", 180.0), ("spine", 178.0), ("spine_mid", 176.0), ("chest", 174.0)):
            p[b] = ang + lean * (0.55 if b == "hips" else 1.0)
            p["tw_" + b] = phi + lag[b] * ramp
        # the head whips round ahead of the body to find the hands, then rides the spin home
        lead = -75.0 * math.sin(math.pi * min(1.0, max(0.0, (f - 1) / (DK_HIT - 1)))) if f <= DK_HIT else 0.0
        p["tw_neck"] = phi + lead * 0.4
        p["tw_head"] = phi + lead
        p["neck"] = 172 + lean * 0.5
        p["head"] = 174 + lean * 0.15
        # the lead foot: a quick step in, then the pivot on its ball (the heel up through the spin)
        st = stepped(feetL, f)
        if st[0] == "planted":
            p["fL"] = (st[1], st[2])
        else:
            p = foot_air_clear(p, "L", st[1], st[2], st[3])
        p["yw_ftL"] = phi
        # the kicking leg: off the floor, chambered tight, shot out at the hands, carried round and down
        if f <= 2:
            p["fR"] = (G["fR"][0], G["fR"][1] + 20 * f / 2)
        elif f <= 16:
            if f <= 7:
                u = smooth((f - 2) / 5.0)                     # chamber: the heel tucked up, the knee up in front
                a_body = Vector((-0.12 - 0.05 * u, -0.16, 0.16 + 0.3 * u))
                pole_b = Vector((1.0, -0.2, 0.3))
            elif f <= DK_HIT:
                u = smooth((f - 7) / (DK_HIT - 7))            # the extension: out to his right at the hands' height
                a_body = Vector((-0.17 + 0.28 * u, -0.16 - 0.54 * u, 0.46 + 0.405 * u))
                pole_b = Vector((0.6, -0.2, 0.8))
            else:
                u = smooth((f - DK_HIT) / (16 - DK_HIT))     # on round with the spin, coming down, the knee folding
                a_body = Vector((0.11 - 0.34 * u, -0.7 + 0.49 * u, 0.865 - 0.705 * u))
                pole_b = Vector((0.6, -0.2, 0.4))
            a_w = Vector((hx, 0, a_body.z)) + rotz(Vector((a_body.x, a_body.y, 0)), phi)
            p = leg_ik(p, "R", a_w, rotz(pole_b, phi))
            p["fpR"] = 20.0 if f < 8 else (-10.0 if f <= DK_HIT + 1 else 10.0)
            p["tpR"] = p["fpR"]
            p["yw_ftR"] = phi - 90.0
        else:
            p["fR"] = (hx - 0.13, 38.0)                       # down behind him, back on guard
        # the arms ride the chest: tucked in through the spin; at the hit the left one flies out to balance him
        tuck = smooth(f / 3.0) * (1 - smooth((f - 15) / 7.0))
        fly = math.sin(math.pi * min(1.0, max(0.0, (f - 7) / 8.0)))
        q, pos = vp.world(final(p))
        for s in ("L", "R"):
            off = off_g[s].lerp(tucked[s], tuck)
            if s == "L":
                off = off.lerp(fling, fly * 0.8)
            w = pos["chest"] + q["chest"] @ off
            pole = q["chest"] @ Vector((-0.5, 1.0 if s == "L" else -1.0, -0.8))
            p["fi" + s] = 165.0
            p = arm_ik(p, s, w - (w - shoulder(final(p), s)).normalized() * 0.035, pole)
        out.append(final(p))
    return out


def _at(pose, dx):
    p = dict(pose)
    p["hx"] = p.get("hx", 0.0) + dx
    for k in ("fL", "fR", "hL", "hR"):
        v = p.get(k)
        if v is not None:
            p[k] = (v[0] + dx,) + tuple(v[1:])
    return vp.solve(p)


CLIPS["disarm_kick"] = clip(DK_N, baked(_disarm_kick(), False), hit=DK_HIT, shift=True, striker="R",
                            note="the spinning hook kick: his back turns, the heel sweeps through the hands, round and down onto guard")


def _kick_reach():
    """The distance between the two men's roots at which the heel, at the hit frame, is on the right fist (the sword
    hand) of a man in katana_guard facing him."""
    p = vp.frames(CLIPS["disarm_kick"])[DK_HIT]
    q, h = bones_world(p)
    heel = h["foot.R"] + q["foot.R"] @ Vector((-0.022, 0, -0.016))
    return round(heel.x + vp.fk(KG0)["fistR"].x, 3)


CLIPS["disarm_kick"]["reach"] = DK_REACH = _kick_reach()

# The hero's side of it: in katana_guard when the heel goes through his hands (frame DIS_HIT here = the kick's
# DK_HIT): the hands are flung up and over to his left (the way the heel was going), the fingers burst open, the
# chest turned with them, the head snaps back; he staggers back two steps, brings the stung right hand in
# against his chest and shakes it out, eyes on the man; then the fists come up: the bare-handed guard (the
# first frame of idle), DIS_SHIFT back from where he stood (endShift).
DIS_N, DIS_HIT, DIS_SHIFT = 34, 1, -0.35


def _disarmed():
    import v4_clips as c4
    IDLE0 = vp.frames(c4.CLIPS["idle"])[0]
    end = _at(IDLE0, DIS_SHIFT)
    k0 = KG0
    T = ("hips", "spine", "spine_mid", "chest", "neck", "head", "tw_hips", "tw_spine", "tw_spine_mid", "tw_chest", "tw_head")

    def pick(p):
        return {k: p.get(k, 0.0 if k.startswith("tw") else 180.0) for k in T} | {"hx": p["hx"], "hz": p["hz"]}
    D = [
        (0, pick(k0) | dict(hR=(0.3, 0.84), hL=(0.236, 0.776), yw_uaR=0.0, yw_faR=0.0, yw_uaL=0.0, yw_faL=0.0, fiR=165.0, fiL=165.0,
                           twR=k0.get("twR", 0.0), twL=k0.get("twL", 0.0), clR=k0["clR"], clL=k0["clL"]), "lin"),
        (DIS_HIT, dict(hips=180, spine=178, spine_mid=177, chest=177, neck=174, head=182, tw_hips=-2, tw_spine=6, tw_spine_mid=12,
                       tw_chest=20, tw_head=6, hx=-0.01, hz=0.615, hR=(0.37, 1.02), hL=(0.31, 0.96), yw_uaR=38.0, yw_faR=58.0,
                       yw_uaL=30.0, yw_faL=48.0, fiR=70.0, fiL=80.0, twR=40.0, twL=-20.0, clR=(10.0, 14.0), clL=(6.0, 12.0)), "out3"),
        (4, dict(hips=182, spine=184, spine_mid=186, chest=188, neck=180, head=186, tw_hips=4, tw_spine=12, tw_spine_mid=20,
                 tw_chest=30, tw_head=10, hx=-0.07, hz=0.6, hR=(0.12, 1.32), hL=(0.08, 1.24), yw_uaR=50.0, yw_faR=62.0,
                 yw_uaL=40.0, yw_faL=56.0, fiR=18.0, fiL=25.0, twR=70.0, twL=-30.0, clR=(4.0, 24.0), clL=(2.0, 20.0)), "out"),
        (8, dict(hips=180, spine=176, spine_mid=172, chest=168, neck=164, head=170, tw_hips=0, tw_spine=6, tw_spine_mid=8,
                 tw_chest=10, tw_head=4, hx=-0.18, hz=0.6, hR=(0.24, 1.02), hL=(0.2, 0.98), yw_uaR=10.0, yw_faR=20.0,
                 yw_uaL=10.0, yw_faL=10.0, fiR=20.0, fiL=60.0, twR=40.0, twL=-20.0, clR=(8.0, 10.0), clL=(6.0, 8.0)), "smooth"),
        (12, dict(hips=180, spine=172, spine_mid=168, chest=162, neck=154, head=160, tw_hips=-6, tw_spine=-6, tw_spine_mid=-8,
                  tw_chest=-10, tw_head=-6, hx=-0.27, hz=0.62, hR=(0.2, 0.92), hL=(0.22, 0.88), yw_uaR=-12.0, yw_faR=-50.0,
                  yw_uaL=0.0, yw_faL=-30.0, fiR=20.0, fiL=90.0, twR=20.0, twL=-40.0, clR=(10.0, 6.0), clL=(10.0, 6.0)), "smooth"),
        (20, dict(hips=180, spine=172, spine_mid=168, chest=163, neck=156, head=164, tw_hips=-6, tw_spine=-6, tw_spine_mid=-8,
                  tw_chest=-10, tw_head=-2, hx=-0.32, hz=0.625, hR=(0.21, 0.94), hL=(0.23, 0.9), yw_uaR=-12.0, yw_faR=-50.0,
                  yw_uaL=0.0, yw_faL=-30.0, fiR=40.0, fiL=110.0, twR=20.0, twL=-40.0, clR=(10.0, 6.0), clL=(10.0, 6.0)), "smooth"),
        (27, pick(end) | dict(hR=end["hR"] if "hR" in end else (0.19, 0.97), hL=end["hL"] if "hL" in end else (0.43, 1.06),
                              yw_uaR=end.get("yw_uaR", 0.0), yw_faR=end.get("yw_faR", 0.0), yw_uaL=end.get("yw_uaL", 0.0),
                              yw_faL=end.get("yw_faL", 0.0), fiR=165.0, fiL=165.0, twR=end.get("twR", 0.0), twL=end.get("twL", 0.0),
                              clR=end["clR"], clL=end["clL"]), "smooth"),
    ]
    feet = {"R": [(0, 0.0 + k0["fR"][0], k0["fR"][1]), (2, k0["fR"][0], 40.0), (6, k0["fR"][0] - 0.3, 20.0), (DIS_N, end["fR"][0], end["fR"][1])],
            "L": [(0, k0["fL"][0], 0.0), (7, k0["fL"][0], 0.0), (12, end["fL"][0], 0.0), (DIS_N, end["fL"][0], 0.0)]}
    # the guard's arms as angles (the design keys aim the fists; the last frames blend into idle's own)
    out = []
    for f in range(DIS_N + 1):
        if f == 0:
            out.append(dict(k0))
            continue
        if f == DIS_N:
            out.append(dict(end))
            break
        d = interp(D, f)
        p = P(**{k: v for k, v in d.items() if k not in ("hR", "hL")})
        p["hR"], p["hL"] = d["hR"], d["hL"]
        # shaking the stung right hand out (frames 9-21): the wrist flapping, the forearm turning
        if 9 <= f <= 21:
            k = math.sin(math.pi * (f - 9) / 12.0)
            p.pop("haR", None)
            s = math.sin(TAU * (f - 9) / 4.0)
            p["twR"] = p["twR"] + 35.0 * s * k
            p["_shake"] = 30.0 * s * k
        for s_ in ("L", "R"):
            st = stepped(feet[s_], f)
            if st[0] == "planted":
                p["f" + s_] = (st[1], st[2])
            else:
                shake = p.pop("_shake", None)
                p = foot_air_clear(p, s_, st[1], st[2], st[3])
                if shake is not None:
                    p["_shake"] = shake
        q = vp.solve({k: v for k, v in p.items() if k != "_shake"})
        if "_shake" in p:
            q["haR"] = q["faR"] + p["_shake"]
        if f > 27:
            q = mix(q, end, smooth((f - 27) / (DIS_N - 27)))
            for kk in ("hL", "hR"):
                q.pop(kk, None)
        out.append(final(q))
    return out


CLIPS["disarmed"] = clip(DIS_N, baked(_disarmed(), False), hit=DIS_HIT, shift=True,
                         note="the kick takes his hands: the grip bursts open, two steps back, the stung hand shaken out, fists up")

# ================================================================ LIE, LIE_UP, LIE_GUN: on his back (every level)
# On his back with his head towards his own back (-x) and the legs towards the front, as he falls when he's
# knocked over backwards (EnemyContact.LandThrown face up, the dead, the beaten bosses). The back of the
# trunk and of the head on the floor, the arms out by his sides palms up, the legs out straight with the
# heels down. lie_up: propped on the elbows, breathing hard; lie_gun: from it, the right hand comes up from
# his side with the gun, up past his head towards a man kneeling there (StoryEnding poses the gun on it).
LIE_TRUNK = dict(hips=270.0, spine=270.0, spine_mid=269.0, chest=268.5, neck=262.0, tw_head=-18.0)


def lie_pose(breath=0.0, fi=(40.0, 40.0)):
    p = P(hx=0.0, hz=0.17, head=255.0, clL=(0.0, 2.0 * breath), clR=(0.0, 2.0 * breath), twL=0.0, twR=0.0, fiL=fi[0], fiR=fi[1],
          thL=90, shL=90, thR=90, shR=90, fpL=-60, fpR=-60, **LIE_TRUNK)
    p["chest"] -= 1.2 * breath
    p["spine_mid"] -= 0.6 * breath
    p = lower_onto_floor(p, TORSO)
    p = rest_head(p, CLEAR, lo=300.0, hi=190.0)
    for s, ex, wx, wy in (("L", 0.2, 0.2, 0.3), ("R", 0.16, 0.17, -0.31)):
        sh = shoulder(final(p), s)
        e = elbow_on_floor(p, s, sh.x + ex)
        p = place_arm(p, s, e, (e.x + wx, wy, 0.058 + CLEAR))
        p = hand_rest(p, s)
    for s, out in (("L", 0.035), ("R", 0.02)):
        p = leg_lying(p, s, out=out, back=1)
        p = foot_rest(p, s, -110, 30)
    return p


def _lie():
    n = 48
    return [final(lie_pose(breath=0.5 - 0.5 * math.cos(TAU * f / n), fi=(40 + 3 * math.sin(TAU * f / n * 2 + 1), 40 + 3 * math.sin(TAU * f / n * 2))))
            for f in range(n + 1)]


CLIPS["lie"] = clip(48, baked(_lie(), True), loop=True, note="on his back, the head and the back on the floor, barely breathing")

UP_TRUNK = dict(hips=268.0, spine=262.0, spine_mid=252.0, chest=242.0, neck=212.0, head=196.0, tw_head=-10.0)


def lie_up_pose(heave=0.0, gun=0.0):
    """Propped on his elbows. heave 0..1: a breath (the chest lifts on the elbows); gun 0..1: the right hand
    up from his side over his head (the weight going onto the left elbow)."""
    t = dict(UP_TRUNK)
    t["chest"] += 3.0 * heave + 4.0 * gun
    t["spine_mid"] += 1.5 * heave + 2.0 * gun
    p = P(hx=0.0, hz=0.17, clL=(0.0, 4.0 * heave), clR=(0.0, 4.0 * heave), fiL=60.0, fiR=60.0,
          tw_spine_mid=-6.0 * gun, tw_chest=-10.0 * gun,
          thL=90, shL=90, thR=90, shR=90, fpL=-60, fpR=-60, **t)
    p = lower_onto_floor(p, ("hips", "spine"))
    for s in ("L", "R"):
        if s == "R" and gun > 0:
            continue
        sh = shoulder(final(p), s)
        e = elbow_on_floor(p, s, sh.x - 0.07)
        p = place_arm(p, s, e, (e.x + FO * 0.94, (0.2 if s == "L" else -0.2), 0.058 + CLEAR), tw=-180.0 if s == "L" else 180.0)
        p = hand_rest(p, s)
    if gun > 0:
        # from where it lay (as above) up past his head towards the man kneeling there, the elbow bent
        sh = shoulder(final(p), "R")
        e0 = elbow_on_floor(p, "R", sh.x - 0.07)
        w0 = Vector((e0.x + FO * 0.94, -0.2, 0.058 + CLEAR))
        w1 = Vector((-0.6, -0.15, 0.63))
        g = smooth(gun)
        w = w0.lerp(w1, g) + Vector((0, -0.12, 0.18)) * math.sin(math.pi * g)
        p["twR"] = 180.0 * (1 - g) + 90.0 * g
        p["fiR"] = 60.0 + 105.0 * smooth(gun * 1.4)
        p = arm_ik(p, "R", w, Vector((0.2, -1.0, -0.6 + 0.6 * g)))
        p["haR"] = p["faR"]
        if g < 0.3:
            p = hand_rest(p, "R")
    for s, out in (("L", 0.035), ("R", 0.02)):
        p = leg_lying(p, s, out=out, back=1)
        p = foot_rest(p, s, -110, 30)
    return p


def _lie_up():
    n = 48
    return [final(lie_up_pose(heave=0.5 - 0.5 * math.cos(TAU * f / n * 3))) for f in range(n + 1)]


def _lie_gun():
    n = 12
    up0 = vp.frames(CLIPS["lie_up"])[0]
    out = [dict(up0)]
    for f in range(1, n + 1):
        g = smooth(min(1.0, f / 7.0))
        out.append(final(lie_up_pose(heave=0.0, gun=g)))
    return out


CLIPS["lie_up"] = clip(48, baked(_lie_up(), True), loop=True, note="propped on his elbows on his back, breathing hard")
CLIPS["lie_gun"] = clip(12, baked(_lie_gun(), False), note="propped on his elbows: the right hand comes up from his side with the gun")


# ================================================================ ALLFOURS: on hands and knees (chapter 1, over the puddle)
# The knees under the hips, the tops of the feet on the floor behind, the palms flat under the shoulders,
# the arms nearly straight, the head hanging over the water (the puddle shot looks down into his face);
# trembling, breathing hard. RISE: from it, back onto the right knee, the left foot forward, a hand on the
# knee; a breath; up to standing loose (v4_moves LOOSE), as the scene's look_hands takes over.
AF_TRUNK = dict(hips=102.0, spine=100.0, spine_mid=99.0, chest=98.0, neck=62.0, head=40.0, tw_head=-8.0)
AF_HANDS = {"L": (0.4, 0.15), "R": (0.37, -0.15)}


def allfours_pose(breath=0.0, shake=0.0, hang=0.0):
    t = dict(AF_TRUNK)
    t["chest"] += 2.0 * breath
    t["spine_mid"] += 1.0 * breath
    t["head"] += hang
    p = P(hx=0.0, hz=0.43, clL=(10.0, 3.0 * breath), clR=(10.0, 3.0 * breath), fiL=30.0, fiR=30.0, **t)
    for s in ("L", "R"):
        p = kneel_knee(p, s, -0.02, -0.3, 0.075)
        p = foot_rest(p, s, 185, 90)
    for _ in range(3):
        m = lowest(final(p), ("thigh.L", "thigh.R", "shin.L", "shin.R"))
        p["hz"] += CLEAR - m
        for s in ("L", "R"):
            p = kneel_knee(p, s, -0.02, -0.3, 0.075)
            p = foot_rest(p, s, 185, 90)
    for s in ("L", "R"):
        wx, wy = AF_HANDS[s]
        p["tw" + s] = PRONE_TW[s] * 0.6 + shake * (1 if s == "L" else -1)
        p = arm_ik(p, s, (wx, wy, 0.058 + CLEAR + 0.004 * abs(shake)), Vector((-1.0, 0.4 if s == "L" else -0.4, 0.0)))
        p = hand_rest(p, s, start=90.0)
    return p


def _allfours():
    n = 36
    out = []
    for f in range(n + 1):
        u = f / n
        b = 0.5 - 0.5 * math.cos(TAU * u * 2)
        tr = 2.5 * math.sin(TAU * u * 9) * (0.6 + 0.4 * math.sin(TAU * u))
        out.append(final(allfours_pose(breath=b, shake=tr, hang=4.0 * math.sin(TAU * u) + 1.5 * math.sin(TAU * u * 7))))
    return out


CLIPS["allfours"] = clip(36, baked(_allfours(), True), loop=True, note="on hands and knees over the puddle, trembling, breathing hard")


# ================================================================ GETUP: off his back onto his feet (every knocked-down man)
# Enemy.cs: 1 s after a knockdown (or from lie), played as it is, then his idle. A technical stand-up, so he
# comes up where he lay: he sits up onto his right hand behind him, the left knee up (that foot planted),
# lifts his hips off the floor on the hand and the left foot, swings the right leg back under him, and
# rises into the guard (idle's first frame).
GETUP_N = 20


def _getup():
    import v4_clips as c4
    lie0 = vp.frames(CLIPS["lie"])[0]
    IDLE0 = vp.frames(c4.CLIPS["idle"])[0]
    out = [dict(lie0)]
    postR = Vector((-0.26, -0.24, 0.058 + CLEAR))                    # the right hand posted behind him
    D = [(0, dict(hips=270, spine=270, spine_mid=269, chest=268.5, neck=262, head=lie0["head"], hx=0.0), "lin"),
         (4, dict(hips=250, spine=238, spine_mid=226, chest=216, neck=200, head=188, hx=0.0), "out"),
         (8, dict(hips=200, spine=198, spine_mid=192, chest=184, neck=176, head=172, hx=-0.02), "smooth"),
         (12, dict(hips=176, spine=164, spine_mid=158, chest=152, neck=154, head=164, hx=0.0), "smooth")]
    for f in range(1, 13):
        d = interp(D, f)
        p = P(hips=d["hips"], spine=d["spine"], spine_mid=d["spine_mid"], chest=d["chest"], neck=d["neck"], head=d["head"],
              hx=d["hx"], hz=0.17, clL=(6.0, 2.0), clR=(2.0, 10.0), fiL=60.0, fiR=40.0, twL=0.0, twR=0.0)
        k = smooth(f / 5.0)
        # the height first: sitting on the floor (0..6), then lifted on the hand and the foot (6..12)
        if f <= 6:
            p = lower_onto_floor(p, TORSO)
        else:
            p["hz"] = 0.2 + (0.42 - 0.2) * smooth((f - 6) / 6.0)
        # the left foot comes in and plants (the knee up); the right leg: out straight, then swung back under him
        aL = vp.ankle_of(0.26, 0)
        if f <= 5:
            lay = leg_lying(p, "L", out=0.035, back=1)
            kxL = joint(final(lay), "foot.L")
            p = foot_air_clear(p, "L", kxL.x + (aL[0] - kxL.x) * k, kxL.z + (aL[1] - kxL.z) * k + 0.06 * math.sin(math.pi * k), -60 * (1 - k))
        else:
            p["fL"] = (0.26, 0.0)
        if f <= 7:
            p = leg_lying(p, "R", out=0.02, back=1)
            p = foot_rest(p, "R", -110, 30)
        else:
            u = smooth((f - 7) / 5.0)
            a0 = Vector((0.55, -0.1, 0.07))
            a1 = Vector(vp.ankle_of(-0.3, 60)[0:1] + (0.0,) + vp.ankle_of(-0.3, 60)[1:])
            a1 = Vector((a1.x, -0.088, a1.z))
            a = a0.lerp(a1, u) + Vector((0, -0.12, 0.12)) * math.sin(math.pi * u)
            p = leg_ik(p, "R", a, Vector((0.0, -0.4, -1.0)))
            p["fpR"] = 30.0 + 30.0 * u
            p["tpR"] = 0.0
        if f > 6:
            m = lowest(final(p), TORSO + ("thigh.R", "shin.R", "foot.R", "toes.R"))
            if m < CLEAR:
                p["hz"] += CLEAR - m
        # the arms: the right hand posted behind him, the left one forward over the knee
        if f <= 10:
            p["twR"] = 0.0
            p = arm_elbow_z(p, "R", postR, 0.12 + 0.1 * k, out=1.0)
            p = hand_rest(p, "R", start=-90.0)
        else:
            u = smooth((f - 10) / 2.0)
            sh = shoulder(final(p), "R")
            p = arm_ik(p, "R", postR.lerp(sh + Vector((0.18, -0.05, -0.2)), u), Vector((0, -1, -0.5)))
        hL0 = joint(lie0, "hand.L")
        kneeL = joint(final(p), "shin.L")
        tgt = kneeL + Vector((0.05, 0.02, 0.1))
        u = smooth((f - 1) / 6.0)
        w = hL0.lerp(tgt, u) + Vector((0, 0, 0.12 * math.sin(math.pi * u)))
        w.z = max(w.z, 0.09)
        p = arm_ik(p, "L", w, Vector((0.2, 1.0, -0.6)))
        p["haL"] = p["faL"]
        if lowest(final(p), ("hand.L", "fingers.L", "forearm.L")) < CLEAR:
            p = hand_rest(p, "L")
        out.append(final(p))
    # up into the guard (frames 12..20): the engine's sampling into idle's first frame, the right foot set back
    A = out[-1]
    for f in range(13, GETUP_N + 1):
        if f == GETUP_N:
            out.append(dict(IDLE0))
            break
        w = smooth((f - 12) / (GETUP_N - 12))
        p = mix(A, IDLE0, w)
        for kk in ("hL", "hR"):
            p.pop(kk, None)
        p["fL"] = (0.26 + (IDLE0["fL"][0] - 0.26) * w, 0.0)
        st = stepped([(12, -0.3, 60.0), (17, -0.3, 50.0), (GETUP_N, IDLE0["fR"][0], IDLE0["fR"][1])], f)
        if st[0] == "planted":
            p["fR"] = (st[1], st[2])
        else:
            p = foot_air_clear(p, "R", st[1], st[2], st[3])
        for kk in ("thL", "shL", "_fpL", "_tpL", "thR", "shR", "_fpR", "_tpR"):
            if ("f" + kk[-1]) in p and len(p["f" + kk[-1]]) == 2:
                p.pop(kk, None)
        out.append(final(vp.solve(p)))
    return out


CLIPS["getup"] = clip(GETUP_N, baked(_getup(), False), note="off his back: up onto a hand and a foot, the leg swung back under him, into the guard")


def _rise():
    """From allfours (StoryIntro: the chair scene, played at 0.9 / Pace) to standing loose."""
    import v4_moves as mv
    af0 = vp.frames(CLIPS["allfours"])[0]
    LO = vp.solve(mv.LOOSE)
    n = 54
    out = [dict(af0)]
    K14 = kneel_pose(hx=-0.08, lead=0.38, trunk=dict(hips=160, spine=148, spine_mid=140, chest=134, neck=120, head=130))
    K26 = kneel_pose(hx=-0.05, lead=0.38, trunk=dict(hips=176, spine=172, spine_mid=168, chest=166, neck=160, head=166))
    # the hands: K14 the right palm still on the floor, the left hand on the left knee; K26 both on the knee
    def arms(p, palm):
        p = dict(p)
        kneeL = joint(final(p), "shin.L")
        if palm:
            p["twR"] = 180.0
            p = arm_ik(p, "R", (0.3, -0.18, 0.058 + CLEAR), Vector((-1.0, -0.4, 0.0)))
            p = hand_rest(p, "R", start=90.0)
        else:
            p = arm_ik(p, "R", kneeL + Vector((-0.02, -0.12, 0.06)), Vector((-0.2, -1.0, -0.5)))
            p["haR"] = p["faR"] - 20
        p = arm_ik(p, "L", kneeL + Vector((0.02, 0.0, 0.07)), Vector((-0.2, 1.0, -0.5)))
        p["haL"] = p["faL"] - 25
        p["fiL"], p["fiR"] = 70.0, 50.0
        return p
    K14 = vp.solve(arms(K14, True))
    K26 = vp.solve(arms(K26, False))
    for f in range(1, 15):
        w = smooth(f / 14.0)
        p = mix(af0, K14, w)
        for kk in ("hL", "hR", "fL", "fR"):
            p.pop(kk, None)
        # the left leg steps through: its knee lifts off the floor first, then comes forward over the foot
        if 0.0 < w < 1.0:
            p["fR"] = (-0.38 + 0.1 * w, 70.0 * w + 30)
            p = solve_knee_height(p, "R")
            k14 = bones_world(final(K14))[1]
            kn0, kn1 = joint(af0, "shin.L"), k14["shin.L"]
            an0, an1 = joint(af0, "foot.L"), k14["foot.L"]
            lift = math.sin(math.pi * w)
            kn = kn0.lerp(kn1, smooth(w)) + Vector((0, 0, 0.12 * lift))
            an = an0.lerp(an1, smooth(w)) + Vector((0, 0, 0.1 * lift))
            for _ in range(6):
                q = knee_at(p, "L", kn.x, kn.z, an)
                q["fpL"] = 150.0 * (1 - smooth(w)) + K14.get("_fpL", 0.0) * smooth(w)
                q["tpL"] = q["fpL"]
                m = lowest(final(q), ("thigh.L", "shin.L", "foot.L", "toes.L"))
                if m >= CLEAR:
                    break
                kn.z += CLEAR - m
                an.z += CLEAR - m
            p = q
            p["twR"] = 180.0
            p = arm_ik(p, "R", (0.37 + (0.3 - 0.37) * w, -0.16, 0.058 + CLEAR), Vector((-1.0, -0.4, 0.0)))
            p = hand_rest(p, "R", start=90.0)
            hl0 = joint(af0, "hand.L")
            hl1 = bones_world(final(K14))[1]["hand.L"]
            u = smooth(w)
            hw = hl0.lerp(hl1, u) + Vector((0, 0, 0.1 * math.sin(math.pi * u)))
            p = arm_ik(p, "L", hw, Vector((-0.2, 1.0, -0.5)))
            p["haL"] = p["faL"] - 25 * u
            if lowest(final(p), ("hand.L", "fingers.L", "forearm.L")) < CLEAR:
                p = hand_rest(p, "L", start=90.0)
        out.append(final(p) if f < 14 else dict(K14))
    for f in range(15, 41):
        w = smooth((f - 14) / 12.0)
        p = mix(K14, K26, w) if f <= 26 else dict(K26)
        if f > 26:
            p["chest"] += 1.2 * math.sin(TAU * (f - 26) / 14.0)          # a breath on the knee
        for kk in ("hL", "hR"):
            p.pop(kk, None)
        p = solve_knee_height(p, "R")
        out.append(final(p))
    keys = [(40, out[-1], "lin"), (n, LO, "smooth")]
    solved = [(f, vp.solve(p), e) for f, p, e in keys]
    for f in range(41, n + 1):
        if f == n:
            out.append(dict(LO))
            break
        p = vp.sample(solved, f)
        st = stepped([(40, -0.27, 75.0), (44, -0.27, 60.0), (51, LO["fR"][0], 0.0), (n, LO["fR"][0], 0.0)], f)
        if st[0] == "planted":
            p["fR"] = (st[1], st[2])
        else:
            p = foot_air_clear(p, "R", st[1], st[2], st[3])
        stl = stepped([(40, 0.38, 0.0), (46, 0.38, 0.0), (52, LO["fL"][0], 0.0), (n, LO["fL"][0], 0.0)], f)
        if stl[0] == "planted":
            p["fL"] = (stl[1], stl[2])
        else:
            p = foot_air_clear(p, "L", stl[1], stl[2], stl[3])
        for s in ("L", "R"):
            if len(p.get("f" + s, ())) == 2:
                for kk in ("th" + s, "sh" + s, "_fp" + s, "_tp" + s):
                    p.pop(kk, None)
        out.append(final(vp.solve(p)))
    return out


CLIPS["rise"] = clip(54, baked(_rise(), False), note="off hands and knees: back onto a knee, a foot forward, a hand on the knee, a breath, up")


# ================================================================ KNEEL_HURT: down on one knee, a hand on the ground (loop)
# (StoryFinale, StoryBackyard: Maya, the hero, the Handler.) On the right knee, the left foot planted ahead,
# leaning over it, the right palm flat on the floor beside the left foot, the left forearm across the left
# knee, the head hanging; breathing hard, slowly getting his breath back.
def kneel_hurt_pose(breath=0.0, sway=0.0):
    t = dict(hips=150, spine=132, spine_mid=120, chest=112, neck=98, head=104 + 3.0 * sway, tw_head=-6.0)
    t["chest"] += 2.0 * breath
    t["spine_mid"] += 1.0 * breath
    p = kneel_pose(hx=-0.04, lead=0.38, trunk=t)
    p["clL"], p["clR"] = (8.0, 3.0 * breath), (8.0, 3.0 * breath)
    kneeL = joint(final(p), "shin.L")
    p = arm_ik(p, "L", kneeL + Vector((0.03, 0.02, 0.05)), Vector((0.3, 1.0, -0.4)))
    p["haL"] = p["faL"] - 30
    p["fiL"] = 70.0
    p["twR"] = 180.0
    p["fiR"] = 40.0
    p = arm_ik(p, "R", (0.3, -0.2, 0.058 + CLEAR), Vector((-0.6, -1.0, 0.2)))
    return hand_rest(p, "R", start=90.0)


def _kneel_hurt():
    n = 90
    return [final(kneel_hurt_pose(breath=0.5 - 0.5 * math.cos(TAU * f / n * 3), sway=math.sin(TAU * f / n))) for f in range(n + 1)]


CLIPS["kneel_hurt"] = clip(90, baked(_kneel_hurt(), True), loop=True,
                           note="down on one knee, a palm on the floor, the head hanging, breathing hard")


# how v4_lab --preview shows them: (camera x, camera z, ortho scale), the weapon in his hand ("sword" or "knife",
# from, to frame), and the other man of the exchange (his clip, his root's x, facing, frame offset, his weapon)
for _n, _v in {"trip": (0.15, 0.62, 2.5), "prone": (0.05, 0.45, 2.2), "crawl": (0.1, 0.45, 2.2), "reach_grab": (0.45, 0.5, 2.8),
               "prone_katana": (0.45, 0.5, 2.8), "prone_knife": (0.1, 0.45, 2.2), "rise_katana": (0.3, 0.75, 2.6),
               "rise_knife": (0.2, 0.72, 2.4), "lie": (0.0, 0.45, 2.2), "lie_up": (0.0, 0.45, 2.2), "lie_gun": (-0.1, 0.5, 2.2),
               "allfours": (0.05, 0.6, 2.0), "rise": (0.05, 0.7, 2.1), "getup": (0.0, 0.7, 2.2), "kneel_hurt": (0.05, 0.6, 2.0),
               "disarm_kick": (0.65, 0.75, 2.7), "disarmed": (0.5, 0.75, 2.7)}.items():
    CLIPS[_n]["view"] = _v
CLIPS["reach_grab"]["prop"] = ("sword", GRIP_F, 26)
CLIPS["prone_katana"]["prop"] = ("sword", 0, 40)
CLIPS["rise_katana"]["prop"] = ("sword", 0, RISE_N)
CLIPS["prone_knife"]["prop"] = ("knife", 0, 40)
CLIPS["rise_knife"]["prop"] = ("knife", 0, 44)
CLIPS["disarmed"]["prop"] = ("sword", 0, 0)
CLIPS["disarm_kick"]["partner"] = ("disarmed", DK_REACH, -1, DIS_HIT - DK_HIT, ("sword", 0, 0))
CLIPS["disarmed"]["partner"] = ("disarm_kick", DK_REACH, -1, DK_HIT - DIS_HIT, None)


# the clips that hold a weapon in the right hand: (which, from which frame) for the report
HELD = {"reach_grab": (SWORD, GRIP_F), "prone_katana": (SWORD, 0), "rise_katana": (SWORD, 0),
        "prone_knife": (KNIFE, 0), "rise_knife": (KNIFE, 0)}


# ================================================================ the floor table
def report(only=None, every=0):
    """Per clip: the lowest point of each part of the body over the clip (and the frame), against the floor."""
    names = [g for g, _ in PARTS]
    print(f"{'clip':13s} {'n':>3s}  {'lowest':>13s}  " + "  ".join(f"{g[:6]:>12s}" for g in names))
    for name, spec in CLIPS.items():
        if only and name not in only:
            continue
        fr = vp.frames(spec)
        rows = [parts(p) for p in fr]
        worst = {g: min((r[g], f) for f, r in enumerate(rows)) for g in names}
        lo = min((min(r.values()), f) for f, r in enumerate(rows))
        print(f"{name:13s} {spec['frames']:3d}  {lo[0]:+.3f} @{lo[1]:<3d}   " + "  ".join(f"{worst[g][0]:+.3f} @{worst[g][1]:<3d}" for g in names))
        held = HELD.get(name)
        if held:
            kind, f_from = held
            wl = []
            for f, p in enumerate(fr):
                if f < f_from:
                    continue
                world = bones_world(p)
                low, tip = weapon_low(p, kind, world)
                deep = max(inside_body(pt, world) for pt in blade_points(p, kind, 14, world))
                wl.append((min(low.values()), f, tip, deep))
            lo_w = min(wl)
            deep_w = max(wl, key=lambda t: t[3])
            print(f"{'':13s} {'':3s}  the {'katana' if kind is SWORD else 'knife'} (frames {f_from}-{spec['frames']}): lowest point "
                  f"{lo_w[0]:+.3f} @{lo_w[1]}, highest {max(wl)[0]:+.3f}; deepest the blade goes into his own body {deep_w[3]:+.3f} @{deep_w[1]}"
                  + ("  (clear)" if deep_w[3] <= 0 else "  INTO HIS BODY"))
        if every:
            for f, r in enumerate(rows):
                if f % every == 0 or f == len(rows) - 1:
                    m = min(r.values())
                    print(f"   f{f:<3d} " + " ".join(f"{r[g]:+.3f}" for g in names) + ("   BELOW THE FLOOR" if m < -1e-4 else ""))


