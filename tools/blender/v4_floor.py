"""The floor, for the V4 body: the men thrown to it, the men who go down with them, and the first body's mocap.

    python3 tools/blender/v4_floor.py [--only=a,b] [--every=N]     the floor table of every native clip

Why: the clips that end with a man on the floor (thrown, slammed, cut down, kicked away) were keyed on
v4_clinch's LIE / PRONE / KNEEL, poses made with the first body's hip heights (hz 0.074 / 0.08, set
again on most landing keys). The V4 body lies 9.4 cm higher (the belly ball is 0.165 deep, the head 0.21
round) and its arms are 25% longer, so those men ended 15-43 cm under the floor (the arms 24 cm), and a
thrown man rose 9 cm while blending into the new lie / prone (v4_escape, which rest on it). Editing the
base poses alone would not do it: the landing keys set their own heights, the longer arms need placing
on the floor, and the hand-over needs his last frame to be exactly lie's / prone's first. The men who
throw them went through it too where they land with them (the suplex, the DDT), kneel (the spear, the arm
bar, the katana's pick-up) or post a hand; and the mocap carried over from the first body (knockdown,
fall_face, getup_face, getup_back) sank 8-16 cm.

How: this runs after every clip module (v4_clips imports it last). It takes each listed clip's frames
from the engine (every layer on), changes them on the frames where something is under, and the clip
then carries those frames (v4_pose.frames: spec["baked"]); names, lengths, loop flags, hit frames,
reach and endShift are the clip's own.
  LANDINGS   a man who ends on his back or his face (LIE_ENDS, PRONE_ENDS): nothing is moved while he is
             held or flying but what would go through the floor; from the slam, over the bounce
             (SETTLE_F frames), the pose he ends in is moved onto lie's (prone's) first frame at his end
             shift, the motion on top of it kept; his last frame IS that first frame moved by his
             endShift, so the game's hand-over (LandThrown: the root moved by endShift, then lie /
             prone) can be a cut.
  SETTLE     on every frame, lift only: the body (the trunk, the head, a knee knelt on) is raised onto
             the floor (feet and hands keyed to a place stay there), then each arm and each leg lying
             under it is laid on it (the elbow, the wrist, the knee, the ankle raised on their bones'
             spheres, the hand or the foot bent up onto it). What rests on the floor sits CLEAR (3 mm)
             above it; a foot standing on the floor is the engine's (the rig's usual few mm).
  GUARDED    the carried-over mocap, settled the same way frame by frame in build_stickman_v4.transfer
             (guard_frame: the same rules on the bones' world turns, which the pose language can't hold)."""
import math

try:
    from mathutils import Quaternion, Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Quaternion, Vector

import build_stickman as bs
import v4_pose as vp
import v4_rig as r4

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (loads every clip module the way the build does; this one last)
    import v4_floor
    only, every = None, 0
    for a in sys.argv:
        if a.startswith("--only="):
            only = set(a.split("=", 1)[1].split(","))
        if a.startswith("--every="):
            every = int(a.split("=", 1)[1])
    v4_floor.report(v4_clips.CLIPS, only, every)
    sys.exit(0)

import v4_escape as E                   # the body's shapes (E.PRIMS, E.lows), CLEAR, lie and prone

CLEAR = E.CLEAR
UP, FO = r4.UP, r4.FO
TRUNK = ("hips", "spine", "spine_mid", "chest", "neck", "head", "clavicle.L", "clavicle.R")
TARGETS = ("fL", "fR", "hL", "hR", "_reachL", "_reachR", "liftL", "liftR", "dip", "fpL", "fpR", "tpL", "tpR")
LIE0 = vp.frames(E.CLIPS["lie"])[0]
PRONE0 = vp.frames(E.CLIPS["prone"])[0]


# ================================================================ a frame, as it is (no solving)
def lows(p):
    return E.lows(p)


def low(p, bones, lb=None):
    lb = lb or lows(p)
    return min(lb[b][0] for b in bones)


def _default(k):
    """What the engine takes for a channel a pose doesn't have (v4_pose.world)."""
    if k in ("hips", "spine", "spine_mid", "chest", "neck", "head"):
        return 180.0
    if k.startswith("cl"):
        return (0.0, 0.0)
    if k.startswith("fi"):
        return 165.0
    return 0.0


def _get(p, k):
    if k in p:
        return p[k]
    if k.startswith("ha") and len(k) == 3:
        return p.get("fa" + k[2], 0.0)
    return _default(k)


def _wrap(d):
    return (d + 180.0) % 360.0 - 180.0


def clean(p):
    """A frame with only what it is made of: angles, hx, hz (no targets left to re-solve it by)."""
    return {k: v for k, v in p.items() if k not in TARGETS and not isinstance(v, bool)}


def shifted(p, dx):
    q = dict(p)
    q["hx"] = q.get("hx", 0.0) + dx
    return q


# ================================================================ landing on lie / prone
def morph(frames, end, f_from, f_to):
    """The frames with the pose they end in moved onto `end` (a pose): not at all before f_from, all of it
    from f_to on (smoothly between), the motion relative to it kept (angles the short way round)."""
    old_end = frames[-1]
    keys = set()
    for p in (old_end, end):
        keys |= {k for k, v in p.items() if k not in TARGETS and isinstance(v, (int, float, tuple)) and not isinstance(v, bool)}
    delta = {}
    for k in keys:
        a, b = _get(old_end, k), _get(end, k)
        if isinstance(a, tuple) or isinstance(b, tuple):
            a = a if isinstance(a, tuple) else (a, a)
            b = b if isinstance(b, tuple) else (b, b)
            delta[k] = tuple(_wrap(y - x) for x, y in zip(a, b))
        elif k in ("hx", "hz"):
            delta[k] = b - a
        else:
            delta[k] = _wrap(b - a)
    out = []
    for f, p in enumerate(frames):
        w = 0.0 if f <= f_from else 1.0 if f >= f_to else E.smooth((f - f_from) / float(f_to - f_from))
        q = clean(p)
        for k, d in delta.items():
            v = _get(p, k)
            if isinstance(d, tuple):
                v = v if isinstance(v, tuple) else (v, v)
                q[k] = tuple(x + y * w for x, y in zip(v, d))
            else:
                q[k] = v + d * w
        out.append(q)
    return out


SETTLE_F = 6                            # frames after the slam over which he settles into lie / prone


def touchdown(frames, rest_low):
    """The frame his trunk comes down onto the floor (within 2 cm of where it ends), and the frame by which he has
    settled into the pose he ends in. Until he hits the floor nothing is moved but what goes through it (he is
    still in the other man's hands, or flying); he settles during the bounce."""
    lo = [low(p, TRUNK) for p in frames]
    f_td = next(f for f, z in enumerate(lo) if z <= rest_low + 0.02)
    return f_td, min(len(frames) - 1, f_td + SETTLE_F)


# ================================================================ settling a frame onto the floor (lift only)
def side_angles(d):
    return E.side_angles(d)


def arm_to(p, s, elbow, wrist):
    """Upper arm to the elbow point, forearm to the wrist point (the elbow moved along shoulder-elbow onto the
    upper arm's length, the wrist along elbow-wrist onto the forearm's); the hand keeps its bend on the
    forearm, the shoulder its shrug for the new arm (as the engine adds it)."""
    q, heads = E.bones_world(p)
    sh = heads["upperarm." + s]
    p = dict(p)
    ua0, fa0 = p.get("ua" + s, 0.0), p.get("fa" + s, 0.0)
    bend = _get(p, "ha" + s) - fa0
    d = Vector(elbow) - sh
    a, yw = side_angles(d)
    e = sh + d.normalized() * UP
    a2, yw2 = side_angles(Vector(wrist) - e)
    p["ua" + s], p["yw_ua" + s], p["fa" + s], p["yw_fa" + s] = a, yw, a2, yw2
    p["ha" + s] = a2 + bend
    pro, ele = p.get("cl" + s, (0.0, 0.0))
    p["cl" + s] = (pro, ele + E.shrug(a) - E.shrug(ua0))
    return p


def leg_to(p, s, knee, ankle):
    q, heads = E.bones_world(p)
    hip = heads["thigh." + s]
    p = dict(p)
    k = Vector(knee)
    a, yw = side_angles(k - hip)
    k = hip + (k - hip).normalized() * bs.THIGH
    a2, yw2 = side_angles(Vector(ankle) - k)
    p["th" + s], p["yw_th" + s], p["sh" + s], p["yw_sh" + s] = a, yw, a2, yw2
    return p


def _planted(p, s):
    """A leg whose foot is keyed on the floor (a planted target, or an ankle target down at the floor)."""
    f = p.get("f" + s)
    return f is not None and (len(f) == 2 or f[1] < 0.14)


def _resolve_leg(p, s):
    """Re-solve a target-keyed leg for where the hips are now (as v4_pose.solve does): the foot stays put."""
    f = p.get("f" + s)
    if len(f) == 2:
        ax, az = vp.ankle_of(f[0], f[1])
    else:
        ax, az = f[0], f[1]
    q, pos = vp.world(p)
    j = pos["thigh." + s]
    p["th" + s], p["sh" + s], _ = vp.two_bone((j.x, j.z), (ax, az), bs.THIGH, bs.SHIN, +1)


def _resolve_arm(p, s):
    """Re-solve a target-keyed arm for where the shoulder is now (as v4_pose.solve does): the hand stays put
    (a grip, a palm posted on the floor), its bend on the forearm and the shoulder's shrug kept."""
    q, pos = vp.world(p)
    j = pos["upperarm." + s]
    ua0, fa0 = p.get("ua" + s, 0.0), p.get("fa" + s, 0.0)
    bend = _get(p, "ha" + s) - fa0
    a1, a2, _ = vp.two_bone((j.x, j.z), p["h" + s], UP, vp.FIST, -1)
    p["ua" + s], p["fa" + s], p["ha" + s] = a1, a2, a2 + bend
    pro, ele = p.get("cl" + s, (0.0, 0.0))
    p["cl" + s] = (pro, ele + E.shrug(a1) - E.shrug(ua0))


def lift_body(p, target=CLEAR, knees=()):
    """hz raised until the trunk, the head and the knees it kneels on are on the floor (no lower); feet and
    hands keyed to a place stay there, and so does a foot standing on the floor."""
    p = dict(p)
    keep = []
    q, heads = E.bones_world(p)
    lb = lows(p)
    for s in ("L", "R"):
        if _planted(p, s):
            keep.append(s)
        elif s not in knees and _steep(p, s) and min(lb["foot." + s][0], lb["toes." + s][0]) < 0.006:
            a = heads["foot." + s]                                 # standing on it: held there as a target
            p["f" + s] = (a.x, a.z, p.get("_fp" + s, 0.0))
            keep.append(s)
    held = [s for s in ("L", "R") if p.get("h" + s) is not None]
    bones = TRUNK + tuple("thigh." + s for s in set(keep) | set(knees))
    for _ in range(8):
        m = low(p, bones)
        if m >= target - 1e-5:
            break
        p["hz"] += target - m
        for s in keep:
            _resolve_leg(p, s)
        for s in held:
            _resolve_arm(p, s)
    return p


def at_height(c, length, point, z):
    """The point `length` from c at height z (as near it as the length allows), in the direction across the floor
    that `point` lies from c: a joint raised on its bone's sphere, not pushed back down along the bone."""
    dz = max(-length, min(length, z - c.z))
    d = Vector((point.x - c.x, point.y - c.y, 0.0))
    h = math.sqrt(max(0.0, length * length - dz * dz))
    d = d.normalized() * h if d.length > 1e-9 else Vector((h, 0.0, 0.0))
    return Vector((c.x + d.x, c.y + d.y, c.z + dz))


def lift_arm(p, s, target=CLEAR):
    """An arm under the floor laid on it: the elbow and the wrist raised (only as far as they must be), then
    the hand bent up onto it."""
    for _ in range(8):
        lb = lows(p)
        arm = min(lb["upperarm." + s][0], lb["forearm." + s][0])
        hand = min(lb["hand." + s][0], lb["fingers." + s][0])
        if arm >= target - 1e-4:
            break
        q, heads = E.bones_world(p)
        sh, el, wr = heads["upperarm." + s], heads["forearm." + s], heads["hand." + s]
        e2 = at_height(sh, UP, el, max(el.z, target + 0.058 + 1e-4))      # the elbow ball (the upper arm's end: r 0.058)
        w2 = at_height(e2, FO, wr, max(wr.z, target + 0.055 + 1e-4))      # the wrist ball (the forearm's end: r 0.055)
        p = arm_to(p, s, e2, w2)
    lb = lows(p)
    if min(lb["hand." + s][0], lb["fingers." + s][0]) < target - 1e-4:
        p = rest_hand(p, s, target)
    return p


def rest_hand(p, s, target=CLEAR):
    """The hand bent at the wrist (the short way, up) until it is on the floor, not through it."""
    def h(a):
        q = dict(p)
        q["ha" + s] = a
        return low(q, ("hand." + s, "fingers." + s))
    a0 = _get(p, "ha" + s)
    best = None
    for sg in (1.0, -1.0):
        if h(a0 + sg * 120.0) < target:
            continue
        lo_, hi_ = 0.0, 120.0
        for _ in range(30):
            m = (lo_ + hi_) / 2
            if h(a0 + sg * m) < target:
                lo_ = m
            else:
                hi_ = m
        if best is None or hi_ < best[0]:
            best = (hi_, a0 + sg * hi_)
    p = dict(p)
    if best is not None:
        p["ha" + s] = best[1]
    return p


def lift_leg(p, s, target=CLEAR):
    """A leg (posed by angles) under the floor laid on it: the knee and the ankle raised, then the foot."""
    for _ in range(8):
        lb = lows(p)
        leg = min(lb["thigh." + s][0], lb["shin." + s][0])
        if leg >= target - 1e-4:
            break
        q, heads = E.bones_world(p)
        hip, kn, an = heads["thigh." + s], heads["shin." + s], heads["foot." + s]
        k2 = at_height(hip, bs.THIGH, kn, max(kn.z, target + 0.072 + 1e-4))  # the knee ball (the thigh's end: r 0.072)
        a2 = at_height(k2, bs.SHIN, an, max(an.z, target + 0.066 + 1e-4))    # the ankle ball (the shin's end: r 0.066)
        p = leg_to(p, s, k2, a2)
    lb = lows(p)
    if min(lb["foot." + s][0], lb["toes." + s][0]) < target - 1e-4:
        p = rest_foot(p, s, target)
    return p


def rest_foot(p, s, target=CLEAR):
    """The foot (and its toes) pitched the short way until it is on the floor, not through it."""
    def h(a):
        q = dict(p)
        q["_fp" + s] = a
        q["_tp" + s] = a + (p.get("_tp" + s, 0.0) - p.get("_fp" + s, 0.0))
        return low(q, ("foot." + s, "toes." + s))
    a0 = p.get("_fp" + s, 0.0)
    best = None
    for sg in (1.0, -1.0):
        if h(a0 + sg * 150.0) < target:
            continue
        lo_, hi_ = 0.0, 150.0
        for _ in range(30):
            m = (lo_ + hi_) / 2
            if h(a0 + sg * m) < target:
                lo_ = m
            else:
                hi_ = m
        if best is None or hi_ < best[0]:
            best = (hi_, a0 + sg * hi_)
    p = dict(p)
    if best is not None:
        tp = p.get("_tp" + s, 0.0) - p.get("_fp" + s, 0.0)
        p["_fp" + s], p["_tp" + s] = best[1], best[1] + tp
    return p


def _steep(p, s):
    """A shin within 60 degrees of upright: the leg stands on its foot (the engine's own contact, the rig's
    usual few millimetres) rather than lying along the floor."""
    q, _h = E.bones_world(p)
    return abs((q["shin." + s] @ Vector((0, 0, -1))).z) > 0.5


def settle(p, target=CLEAR):
    """One frame onto the floor, lifting only what is under it: the trunk, the head, the arms and the knees
    rest on it (target); a leg lying along it too; a leg standing on its foot is the engine's (v4_pose)."""
    p = dict(p)
    for s in ("L", "R"):
        if p.get("f" + s) is None:
            vp.floor_guard(p)                                     # a leg posed by angles: its foot, as the engine does it
            break
    tol = target - 0.001
    lb = lows(p)
    planted = [s for s in ("L", "R") if _planted(p, s)]
    q, _h = E.bones_world(p)
    # a knee he kneels on (the thigh within 60 degrees of upright): it carries him, so the body comes up off it
    knees = tuple(s for s in ("L", "R") if s not in planted and lb["thigh." + s][0] < tol
                  and abs((q["thigh." + s] @ Vector((0, 0, -1))).z) > 0.5)
    if low(p, TRUNK + tuple("thigh." + s for s in planted + list(knees)), lb) < tol:
        p = lift_body(p, target, knees)
    for s in ("L", "R"):
        lb = lows(p)
        if min(lb[b + s][0] for b in ("upperarm.", "forearm.", "hand.", "fingers.")) < tol:
            p = lift_arm(p, s, target)
        if s not in planted:
            lb = lows(p)
            lying = not _steep(p, s)
            if lb["thigh." + s][0] < tol or (lying and min(lb[b + s][0] for b in ("shin.", "foot.", "toes.")) < tol):
                p = lift_leg(p, s, target)
    return p


# ================================================================ the clips
def land(spec, end):
    """A man who ends on the floor (end: LIE0 or PRONE0): his landing moved onto it, settled, his last frame
    that pose at his end shift."""
    old = vp.frames(spec)
    E_ = clean(shifted(end, old[-1]["hx"] - end.get("hx", 0.0)))
    rest_low = low(old[-1], TRUNK)
    f_fs, f_td = touchdown(old, rest_low)
    new = morph(old, E_, f_fs, f_td)        # (f_fs: the slam, f_td: settled)
    # the frames that keep their targets (a foot still planted while he goes down) settle with them
    out = []
    for f, (o, q) in enumerate(zip(old, new)):
        for s in ("L", "R"):
            if f <= f_fs and o.get("f" + s) is not None:
                q["f" + s] = o["f" + s]
        out.append(clean(settle(q)))
    out[-1] = dict(E_)
    return out, (f_fs, f_td)


def settled(spec):
    """A clip whose frames go through the floor somewhere (a kneel, a fall of his own, a hand posted): every
    frame settled, the rest untouched."""
    return [clean(settle(p)) for p in vp.frames(spec)]


# the men who end on the floor: on the back (lie) or on the face (prone)
LIE_ENDS = ("plum_knee_v", "sweep_v", "reap_v", "hip_throw_v", "shoulder_throw_v", "suplex_v", "body_slam_v", "lock_slam_v",
            "lock_suplex_v", "spear_v", "head_scissors_v", "german_suplex_v", "takedown_choke_v", "crossfire_a_v", "crossfire_b_v",
            "cf_knees_a_v", "cf_knees_b_v", "cf_split_a_v", "cf_stepup_b_v", "cut_down_back",
            "rod_cf_ends_a_v", "rod_cf_scythe_a_v", "rod_cf_scythe_b_v", "rod_cf_windup_b_v", "rod_cf_shoulder_b_v",
            "katana_cf_rise_a_v")
PRONE_ENDS = ("ddt_v", "cf_stepup_a_v", "guillotine_drop_v", "armbar_drop_v", "cf_split_b_v", "cut_down", "rod_cf_ends_b_v", "rod_cf_windup_a_v",
              "rod_cf_shoulder_a_v", "katana_cf_line_a_v", "katana_cf_line_b_v", "katana_cf_kneel_a_v", "katana_cf_kneel_b_v",
              "katana_cf_thrust_a_v", "katana_cf_thrust_b_v", "katana_cf_rise_b_v")
# the ones who go down onto the floor themselves (or a hand, a knee, a head) on the way
SETTLE = ("suplex", "ddt", "lock_suplex", "lock_drop_v", "land_heavy", "spear", "head_scissors", "armbar_drop", "german_suplex",
          "slide_tackle", "takedown_choke", "wall_slump", "crossfire", "katana_pick_up", "katana_cf_kneel", "rise_katana", "rise_knife")

DONE = {}


def apply(clips):
    for names, end in ((LIE_ENDS, LIE0), (PRONE_ENDS, PRONE0)):
        for n in names:
            spec = clips[n]
            spec["baked"], DONE[n] = land(spec, end)
    for n in SETTLE:
        spec = clips[n]
        spec["baked"] = settled(spec)
        DONE[n] = None


# ================================================================ the carried-over clips (the first body's mocap)
# build_stickman_v4.transfer carries them onto the V4 body frame by frame as world turns of every bone (their
# trunks turn in ways the pose language doesn't have), so they are settled in that form: the same rules, the
# limbs moved by turning their bones.
GUARDED = ("knockdown", "fall_face", "getup_face", "getup_back")
REST = E.REST_HEAD


def fk(qw, hips):
    heads = {"hips": Vector(hips)}
    for n in r4.ORDER[1:]:
        par = r4.BONES[n][0]
        heads[n] = heads[par] + qw[par] @ (REST[n] - REST[par])
    return heads


def _dir(qw, n):
    return qw[n] @ r4.REST_DIR[n]


def _turn(qw, bones, d):
    for b in bones:
        qw[b] = d @ qw[b]


def _ik(root, target, l1, l2, pole):
    """Two-bone IK in 3D: the middle joint for a chain from root reaching target, bent towards pole."""
    d = target - root
    L = max(1e-6, d.length)
    u = d / L
    if L >= l1 + l2 - 1e-4:
        return root + u * l1, root + u * (l1 + l2 - 1e-4)
    x = (l1 * l1 - l2 * l2 + L * L) / (2 * L)
    h = math.sqrt(max(0.0, l1 * l1 - x * x))
    v = pole - u * pole.dot(u)
    v = v.normalized() if v.length > 1e-6 else Vector((0, 0, 1)) - u * u.z
    return root + u * x + v.normalized() * h, target


def _len(a, b):
    return (REST[b + "L"] - REST[a + "L"]).length


LIMBS = {"arm": (("upperarm.", "forearm.", "hand."), ("fingers.",), _len("upperarm.", "forearm."), _len("forearm.", "hand."),
                 0.058, 0.055, ("hand.", "fingers.")),
         "leg": (("thigh.", "shin.", "foot."), ("toes.",), _len("thigh.", "shin."), _len("shin.", "foot."),
                 0.072, 0.066, ("foot.", "toes."))}


def _place(qw, heads, kind, s, mid, end, keep_end_turn):
    """Turn a limb's two bones so its middle joint is at `mid` and its end joint at `end`; the end bone (hand,
    foot) turns with the bone before it, or keeps its turn in the world (a palm, a foot planted)."""
    (a, b, c), extra, *_r = LIMBS[kind]
    a, b, c = a + s, b + s, c + s
    tail = [c] + [x + s for x in extra]
    d1 = (heads[b] - heads[a]).rotation_difference(mid - heads[a])
    d2 = (heads[c] - heads[b]).rotation_difference(end - mid)
    kept = {t: qw[t].copy() for t in tail}
    qw[a] = d1 @ qw[a]
    qw[b] = d2 @ qw[b]
    for t in tail:
        qw[t] = kept[t] if keep_end_turn else d2 @ qw[t]


def _rest_end(qw, hips, s, kind, target):
    """The hand (or the foot) turned at the wrist (ankle), the short way, until it is no lower than target."""
    (a, b, c), extra, *_r = LIMBS[kind]
    bones = [c + s] + [x + s for x in extra]

    def low_with(ang, axis):
        q2 = dict(qw)
        r = Quaternion(axis, ang)
        for t in bones:
            q2[t] = r @ qw[t]
        lb = E.lows(None, (q2, fk(q2, hips)))
        return min(lb[t][0] for t in bones)
    d = _dir(qw, c + s)
    axis = d.cross(Vector((0, 0, 1)))
    if axis.length < 1e-6:
        axis = Vector((0, 1, 0))
    axis.normalize()
    best = None
    for sg in (1.0, -1.0):
        if low_with(sg * math.radians(150), axis) < target:
            continue
        lo_, hi_ = 0.0, math.radians(150)
        for _ in range(28):
            m = (lo_ + hi_) / 2
            if low_with(sg * m, axis) < target:
                lo_ = m
            else:
                hi_ = m
        if best is None or hi_ < best[0]:
            best = (hi_, sg * hi_)
    if best is not None:
        r = Quaternion(axis, best[1])
        for t in bones:
            qw[t] = r @ qw[t]


def guard_frame(qw, hips, target=CLEAR):
    """One carried-over frame onto the floor, lifting only: the trunk and the head (and a knee knelt on) rest on
    it, a hand or a foot already on the floor stays where it is (raised onto it if under), any other limb under
    it is laid on it; a foot standing on the floor keeps the rig's usual 3 mm. Returns (qw, hips)."""
    qw = dict(qw)
    hips = Vector(hips)
    tol = target - 0.001
    heads = fk(qw, hips)
    lb = E.lows(None, (qw, heads))
    steep = {s: abs(_dir(qw, "shin." + s).z) > 0.5 for s in ("L", "R")}
    feet_ok = all(min(lb["foot." + s][0], lb["toes." + s][0]) >= (-0.0035 if steep[s] else tol) and
                  (steep[s] or lb["shin." + s][0] >= tol) for s in ("L", "R"))
    if feet_ok and all(lb[b][0] >= tol for b in r4.ORDER if not b.startswith(("foot", "toes", "shin"))):
        return qw, hips                                        # nothing under it
    kneel = [s for s in ("L", "R") if lb["thigh." + s][0] < tol and abs(_dir(qw, "thigh." + s).z) > 0.5]
    # what is on the floor now stays there: its end joint (raised onto the floor if it was under)
    planted = {}
    for kind, s in (("arm", "L"), ("arm", "R"), ("leg", "L"), ("leg", "R")):
        (a, b, c), extra, l1, l2, rm, re, ends = LIMBS[kind]
        if kind == "leg" and s in kneel:
            continue
        lo = min(lb[e + s][0] for e in ends)
        if lo < 0.02:
            floor = -0.003 if (kind == "leg" and steep[s]) else target
            planted[(kind, s)] = (heads[c + s] + Vector((0, 0, max(0.0, floor - lo))), heads[b + s] - heads[a + s])
    # the body
    body = TRUNK + tuple("thigh." + s for s in kneel)
    seat = min(heads["thigh." + s].z - 0.072 for s in ("L", "R"))      # the hip joints' balls: sitting on them
    dz = max(0.0, target - min(min(lb[b][0] for b in body), seat))
    if dz > 0:
        hips.z += dz
        heads = fk(qw, hips)
    # the limbs on the floor, back where they were
    for (kind, s), (end, pole) in planted.items():
        (a, b, c), extra, l1, l2, rm, re, ends = LIMBS[kind]
        mid, end2 = _ik(heads[a + s], end, l1, l2, pole)
        _place(qw, heads, kind, s, mid, end2, True)
        heads = fk(qw, hips)
    # any other limb still under the floor, laid on it
    for kind, s in (("arm", "L"), ("arm", "R"), ("leg", "L"), ("leg", "R")):
        (a, b, c), extra, l1, l2, rm, re, ends = LIMBS[kind]
        lb = E.lows(None, (qw, heads))
        standing = kind == "leg" and steep[s] and lb["thigh." + s][0] >= tol
        if not standing and min(lb[a + s][0], lb[b + s][0]) < tol:
            for _ in range(6):
                m2 = at_height(heads[a + s], l1, heads[b + s], max(heads[b + s].z, target + rm + 1e-4))
                e2 = at_height(m2, l2, heads[c + s], max(heads[c + s].z, target + re + 1e-4))
                _place(qw, heads, kind, s, m2, e2, False)
                heads = fk(qw, hips)
                lb = E.lows(None, (qw, heads))
                if min(lb[a + s][0], lb[b + s][0]) >= tol:
                    break
        lb = E.lows(None, (qw, heads))
        floor = -0.003 if standing else target
        if min(lb[e + s][0] for e in ends) < floor - 0.001:
            _rest_end(qw, hips, s, kind, floor)
            heads = fk(qw, hips)
    return qw, hips


# ================================================================ the floor table
GROUPS = (("head", ("head",)), ("neck", ("neck",)), ("chest", ("chest", "spine_mid")), ("belly", ("spine",)),
          ("hips", ("hips",)), ("shoulders", ("clavicle.L", "clavicle.R", "upperarm.L", "upperarm.R")),
          ("forearms", ("forearm.L", "forearm.R")), ("hands", ("hand.L", "hand.R", "fingers.L", "fingers.R")),
          ("knees", ("thigh.L", "thigh.R")), ("shins", ("shin.L", "shin.R")), ("feet", ("foot.L", "foot.R", "toes.L", "toes.R")))
# planted standing feet sit where the rig was built to: the sole's end 3 mm, the ankle ball 6 mm under (to 10 mm
# as the foot rolls); anything else under the floor is a fault
ALLOW = {"shins": -0.0105, "feet": -0.0105}


def table(spec):
    rows = []
    for p in vp.frames(spec):
        lb = lows(p)
        rows.append({g: min(lb[b][0] for b in bones) for g, bones in GROUPS})
    return rows


def report(clips, only=None, every=0):
    names = [g for g, _ in GROUPS]
    print(f"{'clip':20s} {'n':>3s}  {'lowest':>14s}  " + "  ".join(f"{g[:6]:>11s}" for g in names))
    bad = 0
    for name, spec in clips.items():
        if only and name not in only:
            continue
        rows = table(spec)
        worst = {g: min((r[g], f) for f, r in enumerate(rows)) for g in names}
        lo = min((z, f) for z, f in worst.values())
        under = [g for g in names if worst[g][0] < ALLOW.get(g, -0.0005)]
        bad += bool(under)
        if only or under or name in DONE:
            print(f"{name:20s} {spec['frames']:3d}  {lo[0]:+.3f} @{lo[1]:<3d}   " + "  ".join(f"{worst[g][0]:+.3f} @{worst[g][1]:<3d}" for g in names)
                  + ("   UNDER: " + ", ".join(under) if under else ""))
        if every:
            for f, r in enumerate(rows):
                if f % every == 0 or f == len(rows) - 1:
                    print(f"   f{f:<3d} " + " ".join(f"{r[g]:+.3f}" for g in names))
    print(f"{bad} clip(s) under the floor")
