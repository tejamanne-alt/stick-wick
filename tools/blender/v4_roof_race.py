"""CHAPTER 6 · THE STORM ROOF: the race for the gun, the shot, the edge, the blade lock (StoryFinale's last fight with Voss).

    /home/user/.venv-blender/bin/python tools/blender/v4_roof_race.py [--only=a,b]     the report (contacts, the floor)

THE RACE (the hero; Voss plays the same clips on his body scaled 1.04, his own where his name is on them)
  race_kneel       on the right knee, the left foot planted ahead, the right hand's fingertips on the stone, the chest
                   heaving, eyes forward: the standoff (loop)
  race_rise        out of race_kneel into the first strides, ending on the run's own first frame (shift)
  race_dive_grab   from the run: the dive; the right hand flat on the stone on the gun (GRAB); over the left shoulder and
                   up on the right knee aiming: race_kneel_aim's first frame (shift)
  race_dive_miss   Voss's dive: the same launch, his hand slaps the stone short, he skids, on his knees and a hand, his
                   head up the barrel (shift)
  race_kneel_aim   on the right knee, both hands on the gun at his chest's height, breathing, the rain's small sway (loop)
  race_fire        the shot from race_kneel_aim: the recoil up and back through the wrists, elbows and shoulders, settled
  race_dodge       from the run: dropped onto the left shoulder, a forward roll, up into a crouch (shift)
THE SHOT, THE EDGE (Voss's)
  vs_shoulder_hit  shot in the right shoulder from in front: it snaps back, a quarter turn, three stumbling steps back,
                   the right arm hanging, the left hand on the wound; the last heel finds nothing: tipping back (shift)
  vs_hang_one      hanging from the lip by the left hand, the right arm dead; it comes up to the hero's hand (loop)
  hero_edge_reach  the hero flat on his front at the lip, the left arm down over it reaching for him (loop)
  vs_let_go        the fingers slide off the lip: he falls back and away, arms open, looking up at the hero
THE BLADES
  katana_bind / katana_bind_v   the blade lock, the hero's and Voss's (x1.04): crossed near the guards, both pushing (loops)
  katana_discard_big            he looks at the katana, turns it over, and throws it spinning away into the rain

Every clip is made frame by frame (design keys through a smooth spline, then the contacts solved on the frame's own body:
the escape's floor and limb IK, the finishers' measuring kit), and baked: what's printed in the report is the clip."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (every clip module, the way the build loads them; this one with them)
    import v4_roof_race
    only = None
    for a in sys.argv:
        if a.startswith("--only="):
            only = set(a.split("=", 1)[1].split(","))
    v4_roof_race.report(only)
    sys.exit(0)

import build_stickman as bs
import v4_clips as c4
import v4_escape as E
import v4_fin_warden as W
import v4_moves
import v4_pose as vp
import v4_rig as r4
from v4_pose import P

TAU = 2 * math.pi
CLEAR = E.CLEAR
S_V = 1.04                                 # Voss's scale (his clips are played on the body scaled by it)
RUN = vp.frames(v4_moves.CLIPS["run"])     # the run as the game plays it (its own springs settled: a loop's 2nd pass)
RUN_V = v4_moves.JOG_SPEED / 30.0          # metres per frame the game moves him at while it plays
CLIPS = {}
BODY_BONES = tuple(n for n in r4.ORDER if not n.startswith(("hand.", "fingers.")))
CORE = tuple(n for n in r4.ORDER if not n.startswith(("hand.", "fingers.", "upperarm.", "forearm.")))   # the trunk, head and legs


# ================================================================ the tools
def hermite(keys, f):
    """A smooth path through keys [(frame, value | tuple, stop?), ...]: Catmull-Rom tangents, zero where a key says stop
    (a held pose) and at the ends, so nothing stops at a key it should flow through."""
    if f <= keys[0][0]:
        return keys[0][1]
    if f >= keys[-1][0]:
        return keys[-1][1]
    n = len(keys)
    tup = isinstance(keys[0][1], tuple)

    def vec(v):
        return v if tup else (v,)

    def tan(i):
        if (len(keys[i]) > 2 and keys[i][2]) or i == 0 or i == n - 1:
            return tuple(0.0 for _ in vec(keys[i][1]))
        a, b = vec(keys[i - 1][1]), vec(keys[i + 1][1])
        dt = keys[i + 1][0] - keys[i - 1][0]
        return tuple((y - x) / dt for x, y in zip(a, b))
    for i in range(1, n):
        if f <= keys[i][0]:
            t0, t1 = keys[i - 1][0], keys[i][0]
            h = float(t1 - t0)
            u = (f - t0) / h
            a, b = vec(keys[i - 1][1]), vec(keys[i][1])
            ma, mb = tan(i - 1), tan(i)
            h00, h10, h01, h11 = 2 * u ** 3 - 3 * u ** 2 + 1, u ** 3 - 2 * u ** 2 + u, -2 * u ** 3 + 3 * u ** 2, u ** 3 - u ** 2
            out = tuple(h00 * x + h10 * h * p + h01 * y + h11 * h * q for x, y, p, q in zip(a, b, ma, mb))
            return out if tup else out[0]
    return keys[-1][1]


SKIP = ("fL", "fR", "hL", "hR", "liftL", "liftR", "dip")


def body(keys, f):
    """Design keys [(frame, dict, stop?)] -> the dict at frame f, every channel through the spline (a key missing a channel
    takes it from the nearest key that has it)."""
    chans = set()
    for k in keys:
        chans |= {c for c, v in k[1].items() if isinstance(v, (int, float, tuple)) and c not in SKIP and not c.startswith("_")}
    out = {}
    for c in chans:
        ks = [(k[0], k[1][c], k[2] if len(k) > 2 else False) for k in keys if c in k[1]]
        out[c] = hermite(ks, f)
    return out


def planted(ball_x, pitch):
    return ("p", ball_x, pitch)


def air(ax, az, pitch):
    return ("a", ax, az, pitch)


def _ankle(spec):
    if spec[0] == "p":
        ax, az = vp.ankle_of(spec[1], spec[2])
        return ax, az, spec[2]
    return spec[1], spec[2], spec[3]


def foot(track, f):
    """A foot's place at frame f from its track [(frame, planted(..) | air(..), lift), ...]: planted between two planted
    keys on the same spot (the heel's pitch eased); a real step (vp's heel peel, swing, heel strike, roll) between two
    planted keys on different spots; through the air on a smooth arc (`lift` high) otherwise. -> a v4_pose foot."""
    if f <= track[0][0]:
        s = track[0][1]
        return (s[1], s[2]) if s[0] == "p" else s[1:]
    for i in range(1, len(track)):
        f0, a = track[i - 1][0], track[i - 1][1]
        f1, b = track[i][0], track[i][1]
        lift = track[i][2] if len(track[i]) > 2 else 0.04
        if f <= f1:
            u = (f - f0) / float(f1 - f0)
            if a[0] == "p" and b[0] == "p" and abs(a[1] - b[1]) < 1e-6:
                return (a[1], a[2] + (b[2] - a[2]) * E.smooth(u))
            if a[0] == "p" and b[0] == "p":
                x, z, fp, _tp = vp._foot_step((a[1], a[2]), (b[1], b[2]), u, lift)
                return (x, z, fp)
            A, B = _ankle(a), _ankle(b)
            g = E.smooth(u)
            return (A[0] + (B[0] - A[0]) * g, A[1] + (B[1] - A[1]) * g + lift * math.sin(math.pi * u),
                    A[2] + (B[2] - A[2]) * g)
    s = track[-1][1]
    return (s[1], s[2]) if s[0] == "p" else s[1:]


def shifted(p, dx):
    """A pose moved dx along x (the hips and the feet with them)."""
    q = dict(p)
    q["hx"] = q.get("hx", 0.0) + dx
    for s in ("L", "R"):
        f = q.get("f" + s)
        if f is not None:
            q["f" + s] = (f[0] + dx,) + tuple(f[1:])
    return q


def put_feet(p, fL=None, fR=None):
    q = dict(p)
    for s, v in (("L", fL), ("R", fR)):
        if v is None:
            continue
        for k in ("th", "sh", "fp", "tp", "_fp", "_tp", "yw_th", "yw_sh"):
            q.pop(k + s, None)
        q["f" + s] = v
    return vp.solve(q)


def finish(frames, loop=False, chans=(("neck", 9.0, 0.55), ("head", 7.0, 0.5))):
    """The head and neck riding a beat late (a loop's springs run twice round, so it closes), the feet and toes kept out
    of the floor, every frame solved as the engine bakes it."""
    if loop:
        twice = W.springs(frames[:-1] + frames, chans)
        out = twice[len(frames) - 1:]
    else:
        out = W.springs(frames, chans)
    return [wrap(no_sink(W.toe_guard(W.step_guard(E.final(p))), CORE, target=-0.003)) for p in out]


def wrap(p):
    """The trunk's angles taken round into [-90, 270) (a roll's turn written past it bakes the same rotations)."""
    for k in ("hips", "spine", "spine_mid", "chest", "neck", "head"):
        if k in p:
            p[k] = (p[k] + 90.0) % 360.0 - 90.0
    return p


def make(n, frames, note, shift=False, loop=False, hit=None, view=None, prop=None, partner=None):
    spec = c4.clip(n, [(0, dict(frames[0]), "lin"), (n, dict(frames[-1]), "lin")], note=note, shift=shift, loop=loop, hit=hit)
    spec["baked"] = frames
    if view:
        spec["view"] = view
    if prop:
        spec["prop"] = prop
    if partner:
        spec["partner"] = partner
    return spec


def free_of_plants(p, bones):
    out = tuple(bones)
    for s in ("L", "R"):
        f = p.get("f" + s)
        if f is not None and len(f) == 2:
            out = tuple(b for b in out if b not in ("shin." + s, "foot." + s, "toes." + s))
    return out


def no_sink(p, bones=("thigh.L", "shin.L", "thigh.R", "shin.R"), target=CLEAR):
    """The hips raised (never lowered) until these parts are out of the floor (a planted foot's own leg, which lifting
    the hips can't move off it, aside)."""
    bones = free_of_plants(p, bones)
    for _ in range(3):
        m = E.lowest(E.final(p), bones)
        if m >= target - 1e-4:
            break
        p = dict(p)
        p["hz"] += target - m
        p = vp.solve(p)
    return p


def wrist(p, s="R"):
    return E.joint(E.final(p), "hand." + s)


def tip_of(p, s="R"):
    """The fingertips (the end of the fingers bone)."""
    q, heads = E.bones_world(E.final(p))
    return heads["fingers." + s] + q["fingers." + s] @ (Vector(r4.BONES["fingers." + s][2]) - Vector(r4.BONES["fingers." + s][1]))


def arm_planar(p, s, wrist, want=80.0):
    """The arm onto the wrist point with the forearm upright in the wrist's own x-z plane (no yaw: the hand, and a blade
    along it, then stays in that plane); the upper arm takes whatever turn in or out it needs. want: the forearm's
    side-plane angle preferred among the solutions."""
    sh = E.shoulder(E.final(p), s)
    w = Vector(wrist)

    def el(a):
        r = math.radians(a)
        return w - Vector((math.sin(r), 0.0, -math.cos(r))) * E.FO

    def g(a):
        return (el(a) - sh).length - E.UP
    roots = []
    prev = g(-40.0)
    for i in range(1, 121):
        a = -40.0 + i * 2.0
        cur = g(a)
        if (prev > 0) != (cur > 0):
            lo, hi = a - 2.0, a
            for _ in range(30):
                m = (lo + hi) / 2
                if (g(lo) > 0) == (g(m) > 0):
                    lo = m
                else:
                    hi = m
            roots.append((lo + hi) / 2)
        prev = cur
    if not roots:
        return E.arm_ik(p, s, w, Vector((-0.2, -1.0 if s == "R" else 1.0, -0.8)))
    a = min(roots, key=lambda r: abs(r - want))
    return E.place_arm(p, s, el(a), w)


def hand_dir(p, s="R"):
    q, _h = E.bones_world(E.final(p))
    return q["hand." + s] @ Vector((0, 0, -1))


# ================================================================ RACE_KNEEL: the standoff (loop)
# On the right knee (the toes tucked under), the left foot planted ahead, leaning over it like a sprinter in his blocks;
# the right hand's fingertips on the stone beside the left foot, the left forearm across the left knee; the head up,
# eyes forward down the roof; the chest heaving (two hard breaths a loop), a small sway.
KN = dict(hx=-0.03, lead=0.40, back=-0.27, heel=76.0)
KN_TRUNK = dict(hips=154.0, spine=142.0, spine_mid=135.0, chest=130.0, neck=146.0, head=178.0, tw_head=0.0)
KN_FINGERS = Vector((0.36, -0.17, 0.0))     # where the right hand's fingertips rest (his frame)


def kneel_body(breath=0.0, sway=0.0, trunk=None):
    t = dict(trunk or KN_TRUNK)
    t["chest"] += 3.5 * breath
    t["spine_mid"] += 1.8 * breath
    t["head"] -= 3.0 * breath                   # the eyes stay forward as the chest lifts
    t["tw_chest"] = 1.5 * sway
    p = E.kneel_pose(trunk=t, **KN)
    p["clL"], p["clR"] = (8.0, 2.0 + 5.0 * breath), (10.0, 2.0 + 5.0 * breath)
    return p


def kneel_arms(p):
    """The left forearm over the left knee, the right fingertips on the stone (solved onto it)."""
    kneeL = E.joint(E.final(p), "shin.L")
    p = E.arm_ik(p, "L", kneeL + Vector((0.06, 0.03, 0.06)), Vector((0.3, 1.0, -0.3)))
    p["haL"] = p["faL"] - 25.0
    p["fiL"], p["twL"] = 60.0, -20.0
    p["fiR"], p["twR"] = 18.0, 160.0
    w = Vector((KN_FINGERS.x - 0.025, KN_FINGERS.y, 0.098))
    for _ in range(3):                           # the wrist placed so the fingertips land on their spot
        p = E.arm_ik(p, "R", w, Vector((-0.4, -1.0, 0.1)))
        p = E.hand_rest(p, "R", most=85.0, start=p["faR"] - 10.0)
        t = tip_of(p)
        w = w + Vector((KN_FINGERS.x - t.x, 0.0, 0.0))
    return p


def kneel_pose(f, n=60):
    b = 0.5 - 0.5 * math.cos(TAU * f / n * 2)
    return kneel_arms(kneel_body(breath=b, sway=math.sin(TAU * f / n)))


def _race_kneel():
    return finish([kneel_pose(f) for f in range(61)], loop=True)


CLIPS["race_kneel"] = make(60, _race_kneel(), "the standoff: on the right knee, fingertips on the stone, the chest heaving, eyes forward",
                           loop=True, view=(0.15, 0.6, 2.0))


# ================================================================ RACE_RISE: out of the kneel into the run (shift)
#   0-2    the load: the hips sink back a touch, the fingertips press
#   2-3    the right toes drive, the knee leaves the stone; the right hand comes off, the arms start to pump
#   3-6    the right leg swings through low and fast; the left drives the body out, low, leaning hard
#   6      the right foot strikes under him; the left peels off its ball (7.5) and swings through with the knee high
#   10-14  rising into the run's own lean and rhythm: the last frame is the run's first (the left foot's strike) moved
#          on by endShift, so the game's crossfade into the run is the same pose
RISE_N = 14
R_TOE_OFF, R_LAND, L_TOE_OFF = 2.5, 6.0, 7.5
R_RUN_OFF = 11.76                          # the right toe-off as the run has it (its frame 13.76 is this clip's 11.76)


def _rise_vel(f):
    if f < 1.0:
        return -0.012 * math.sin(math.pi * f)          # the load: back a touch
    u = min(1.0, (f - 1.0) / 9.5)
    return RUN_V * (1 - (1 - u) ** 2.2)


def rise_hx(f, x0=KN["hx"], dt=0.05):
    x, t = x0, 0.0
    while t < f - 1e-9:
        h = min(dt, f - t)
        x += _rise_vel(t + h / 2) * h
        t += h
    return x


def _race_rise():
    K0 = kneel_pose(0)
    X1 = rise_hx(RISE_N)
    run0 = shifted(RUN[0], X1)
    runf = lambda f: shifted(RUN[int(round(f + 2)) % 16], rise_hx(f) - 0.0)  # noqa: E731  (the run's frame, moved with him)
    rb = (K0["fR"][0], K0["fR"][1])
    xr = rise_hx(R_RUN_OFF) - 0.384                       # the right foot's stance spot (the run's toe-off behind the hips)
    lb = K0["fL"][0]
    trR = [(0, planted(rb[0], rb[1])), (R_TOE_OFF, planted(rb[0] + 0.004, 84.0)),
           (R_LAND, planted(xr, 4.0), 0.07), (8.0, planted(xr, 0.0)), (10.0, planted(xr, 12.0)), (R_RUN_OFF, planted(xr, 50.0))]
    la = run0["fL"]
    trL = [(0, planted(lb, 0.0)), (3.0, planted(lb, 6.0)), (L_TOE_OFF, planted(lb, 58.0)),
           (RISE_N, air(*la), 0.2)]
    keys = [
        (0, dict(K0), True),
        (1.5, dict(hz=K0["hz"] + 0.004, hips=152, spine=139, spine_mid=132, chest=127, neck=144, head=177)),
        (3.5, dict(hz=0.47, hips=128, spine=116, spine_mid=110, chest=104, neck=124, head=156, tw_hips=10, tw_chest=-8,
                   uaL=50, faL=100, uaR=-48, faR=-6, fiL=120, fiR=120, twL=0, twR=0, clL=(16, 4), clR=(-8, 2))),
        (6.0, dict(hz=0.54, hips=136, spine=126, spine_mid=119, chest=113, neck=130, head=160, tw_hips=12, tw_chest=-10,
                   uaL=44, faL=96, uaR=-52, faR=4)),
        (8.5, dict(hz=0.59, hips=150, spine=142, spine_mid=137, chest=133, neck=146, head=166, tw_hips=0, tw_chest=0,
                   uaL=-36, faL=30, uaR=46, faR=104, clL=(4, 2), clR=(10, 2))),
        (11.0, dict(hz=0.62, hips=172, spine=162, spine_mid=158, chest=156, neck=158, head=171, tw_hips=-6, tw_chest=4,
                    uaL=-30, faL=46, uaR=26, faR=104)),
        (RISE_N, {k: v for k, v in run0.items() if isinstance(v, (int, float, tuple)) and not k.startswith(("f", "_", "th", "sh"))}),
    ]
    out = []
    for f in range(RISE_N + 1):
        b = body(keys, f)
        b["hx"] = rise_hx(f)
        p = put_feet(P(b), foot(trL, f), foot(trR, f))
        p = no_sink(p)
        if f <= 2:                                          # the fingertips press till f2, then leave the stone
            k = kneel_arms(p)
            p = W.blend_arm(W.blend_arm(p, k, "R", (1.0, 1.0, 0.5)[f]), k, "L", (1.0, 0.6, 0.2)[f])
        # into the run: the frames from 11 on are the run's own, blended in
        if f >= 10:
            w = E.smooth((f - 10) / 4.0)
            rp = vp.solve(runf(f))
            p = vp.solve(E.mix(p, rp, w))
            if f > R_RUN_OFF:
                p = put_feet(p, None, rp["fR"])
        out.append(p)
    out[-1] = vp.solve(dict(run0))
    return finish(out), X1


_fr, RISE_SHIFT = _race_rise()
CLIPS["race_rise"] = make(RISE_N, _fr, "out of the kneel: the right toes drive, the right leg swings through, the left drives out, into the run",
                          shift=True, view=(0.75, 0.6, 2.6))


# ================================================================ the aim on one knee (race_kneel_aim, race_fire, the dive's end)
# On the right knee, the left foot planted ahead, upright, the chest square to the target; the right arm out straight at
# the shoulder's height (on this body the chest is 0.6-0.7 m up kneeling), the gun's barrel along the hand (twR 90: the
# palm in, the thumb up, the grip down); the left hand cupped under the right fist, its elbow down.
AIM_TRUNK = dict(hips=176.0, spine=173.0, spine_mid=171.0, chest=170.0, neck=168.0, head=171.0, tw_hips=-14.0,
                 tw_spine=-10.0, tw_spine_mid=-6.0, tw_chest=-2.0, tw_neck=0.0, tw_head=2.0)
AIM_REACH = 0.47                           # the right wrist this far in front of the right shoulder (the elbow soft)
AIM_RISE = 0.05                            # and this far over it (the arm a little up: at a standing man's chest)
AIM_LEAD, AIM_BACK = 0.40, -0.25           # the feet from the hips
AIM_UP = 5.0                               # the barrel this many degrees above level (a standing man's chest, a few metres off)


def aim_pose(x=0.0, breath=0.0, sway=(0.0, 0.0), kick=0.0, lift=0.0):
    """The aim at hips x. breath 0..1; sway (x, z) metres of the hands' drift; kick 0..1 the recoil (up and back);
    lift: the right wrist's angle up (degrees, the recoil's flip)."""
    t = dict(AIM_TRUNK)
    t["chest"] += 2.0 * breath - 3.0 * kick
    t["spine_mid"] += 1.0 * breath - 1.5 * kick
    t["neck"] += 1.0 * kick
    t["head"] += -2.0 * breath + 2.5 * kick
    p = E.kneel_pose(hx=x, lead=x + AIM_LEAD, back=x + AIM_BACK, heel=74.0, trunk=t)
    p["clL"] = (14.0 - 8.0 * kick, 2.0 + 3.0 * breath + 4.0 * kick)
    p["clR"] = (12.0 - 10.0 * kick, 2.0 + 3.0 * breath + 5.0 * kick)
    sh = E.shoulder(E.final(p), "R")
    w = Vector((sh.x + AIM_REACH - 0.07 * kick + sway[0], -0.03, sh.z + AIM_RISE + 0.03 * kick + sway[1]))
    p = arm_planar(p, "R", w, want=88.0)          # the forearm in the barrel's own upright plane: the gun points along +x
    p["haR"] = 90.0 + AIM_UP + lift
    p["twR"], p["fiR"] = 90.0, 150.0
    wl = w + Vector((-0.045, 0.045, -0.055))
    p = E.arm_ik(p, "L", wl, Vector((-0.3, 0.5, -1.0)))
    p["haL"] = p["faL"] + 18.0 + lift * 0.6
    p["twL"], p["fiL"] = -60.0, 110.0
    return p


def muzzle(p):
    """The gun's muzzle (FighterFactory: 0.2 along the hand from the wrist, at the mount's scale 0.8) and its aim."""
    return wrist(p) + hand_dir(p) * 0.16, hand_dir(p)


# ================================================================ the dive (race_dive_grab, race_dive_miss, race_dodge)
def run_pose(f):
    """The run at clip frame f (< 0: before the clip), moved on with the root as the game moves it."""
    return shifted(RUN[int(f) % 16], RUN_V * f)


def trunk_of(phi, curl):
    """The trunk curled round a roll at pitch phi (the spine's mid line), curl 0..1."""
    return dict(hips=phi + 16 * curl, spine=phi + 6 * curl, spine_mid=phi, chest=phi - 8 * curl,
                neck=phi - 62 * curl, head=phi - 100 * curl)




def onto_floor(p, bones=CORE):
    """The hips' height that sets the lowest of these parts exactly on the floor."""
    bones = free_of_plants(p, bones)
    p = dict(p)
    for _ in range(4):
        m = E.lowest(E.final(p), bones)
        p["hz"] += CLEAR - m
        p = vp.solve(p)
    return p


def arm_guard(p, skip=()):
    """An arm that would go into the floor drawn in to the chest (in steps) until it's out of it."""
    for s in ("L", "R"):
        if s in skip:
            continue
        bones = ("upperarm." + s, "forearm." + s, "hand." + s, "fingers." + s)
        if E.lowest(E.final(p), bones) >= CLEAR - 1e-4:
            continue
        q = W.arm_chest(dict(p), s, *TUCK[s])
        for w in (0.25, 0.5, 0.75, 1.0):
            t = W.blend_arm(p, q, s, w)
            if E.lowest(E.final(t), bones) >= CLEAR - 1e-4 or w == 1.0:
                p = t
                break
        if E.lowest(E.final(p), bones) < CLEAR - 1e-4:
            p = no_sink(p, BODY_BONES)
    return p


def rise_limit(out, a, b, vmax):
    """The hips never shoot up faster than vmax a frame: where the floor would throw them up, they start rising earlier
    (backwards over a..b), every frame re-solved on its feet."""
    for f in range(b - 1, a - 1, -1):
        want = out[f + 1]["hz"] - vmax
        if out[f]["hz"] < want:
            out[f] = vp.solve(dict(out[f], hz=want))


def palm_down(p, s, w, pole, tw=None):
    p = E.arm_ik(p, s, w, pole)
    p["tw" + s] = (180.0 if s == "R" else -180.0) if tw is None else tw
    p["fi" + s] = 25.0
    return E.hand_rest(p, s, most=80.0)


LEGS = ("th", "sh", "fp", "tp", "_fp", "_tp", "yw_th", "yw_sh", "yw_ft")


def legs_of(p, s):
    return {k + s: p[k + s] for k in LEGS if k + s in p}


def set_legs(p, s, legs):
    q = dict(p)
    for k in LEGS:
        q.pop(k + s, None)
    q.pop("f" + s, None)
    q.update(legs)
    return q


def mix_legs(a, b, s, w):
    """Leg s of a towards leg s of b by w (both by their angles: a solved foot target leaves them)."""
    la, lb = legs_of(vp.solve(a), s), legs_of(vp.solve(b), s)
    out = {}
    for k in set(la) | set(lb):
        x, y = la.get(k, lb.get(k, 0.0)), lb.get(k, la.get(k, 0.0))
        out[k] = x + (y - x) * w
    return set_legs(a, s, out)


def rel_legs(p, dthL, dshL, dthR, dshR, fp=40.0):
    """Both legs by angles relative to the hips (a tuck, a trailing dive): thigh = hips + dth, shin = thigh + dsh."""
    h = p.get("hips", 180.0)
    q = dict(p)
    for s, dth, dsh in (("L", dthL, dshL), ("R", dthR, dshR)):
        q = set_legs(q, s, {"th" + s: h + dth, "sh" + s: h + dth + dsh, "fp" + s: fp, "tp" + s: fp * 0.5,
                            "_fp" + s: fp, "_tp" + s: fp * 0.5})
    return q


def run_legs(p, f, s):
    """Leg s as the run has it at frame f (its foot target on this frame's own hips)."""
    return set_legs(p, s, legs_of(put_feet(dict(p), **{"f" + s: run_pose(f)["f" + s]}), s))


DV_N, DV_TO, GRAB, DV_SKIM, DV_FEET, DV_AIM = 36, 5, 14, 16, 26, 32
TUCK = {"R": ((0.13, -0.05, 0.0), (-0.3, -1.0, -0.4)), "L": ((0.12, 0.09, 0.05), (-0.3, 1.0, -0.4))}
TK = ("hips", "spine", "spine_mid", "chest", "neck", "head")
TW = ("tw_hips", "tw_spine", "tw_chest", "tw_head")
ARMS = ("uaL", "faL", "haL", "uaR", "faR", "haR", "fiL", "fiR")


def _contact(p):
    """The lowest part of a frame (trunk, head, legs) and the x of its lowest point."""
    lb = E.lows(E.final(p))
    z, x, n = min((lb[b][0], lb[b][1], b) for b in CORE)
    return n, x


def roll_on(p, prev, phi_prev, phi):
    """hx set so the body rolls on the floor without slipping: the contact point moves on by the rolling radius
    (the head ball's, or the curled back's) times the turn since the last frame."""
    n, x = _contact(p)
    r = bs.HEAD_RADIUS if n == "head" else 0.15
    want = prev + r * math.radians(phi_prev - phi)
    p = dict(p)
    p["hx"] += want - x
    return vp.solve(p), want


def _launch_keys():
    """The dive's launch off the run, shared by the hero's grab and Voss's miss: the last stride's left foot plants and
    drives, the body drops and pitches forward, the arms reach, and he flies low with the legs trailing up."""
    r0, rm = run_pose(0), run_pose(-1)
    ballL = r0["fL"][0] + vp.FOOT_LEN * math.cos(vp.BASE + math.radians(r0["fL"][2])) - 0.006
    hx = [(-1, rm["hx"]), (0, 0.0), (DV_TO, 0.57), (9, 0.97), (12, 1.2), (GRAB, 1.32)]
    hz = [(-1, rm["hz"]), (0, r0["hz"]), (2, 0.56), (DV_TO, 0.5), (7, 0.5), (9, 0.46), (12, 0.41), (GRAB, 0.44)]
    trunk = [(-1, {k: rm[k] for k in TK}), (0, {k: r0[k] for k in TK}),
             (3, dict(hips=152, spine=142, spine_mid=136, chest=132, neck=140, head=160)),
             (DV_TO, dict(hips=130, spine=120, spine_mid=114, chest=110, neck=120, head=150)),
             (9, dict(hips=112, spine=104, spine_mid=100, chest=97, neck=112, head=140)),
             (12, dict(hips=100, spine=95, spine_mid=92, chest=89, neck=104, head=128)),
             (GRAB, dict(hips=94, spine=90, spine_mid=87, chest=84, neck=96, head=118))]
    twist = [(-1, {k: rm.get(k, 0.0) for k in TW}), (0, {k: r0.get(k, 0.0) for k in TW}),
             (GRAB, dict(tw_hips=0.0, tw_spine=0.0, tw_chest=-6.0, tw_head=0.0))]
    arms = [(-1, {k: rm[k] for k in ARMS}), (0, {k: r0[k] for k in ARMS}),
            (3, dict(uaL=80, faL=110, haL=110, uaR=70, faR=100, haR=100, fiL=60, fiR=60)),
            (7, dict(uaL=118, faL=124, haL=124, uaR=112, faR=118, haR=118, fiL=25, fiR=25)),
            (11, dict(uaL=112, faL=116, haL=110, uaR=108, faR=112, haR=104, fiL=25, fiR=25))]
    legrel = [(DV_TO, (-150.0, -40.0, -140.0, -70.0)), (9, (-182.0, -20.0, -172.0, -50.0)), (GRAB, (-196.0, -16.0, -188.0, -40.0))]
    trL = [(0, air(*r0["fL"])), (1.5, planted(ballL, 0.0), 0.0), (3.5, planted(ballL, 10.0)), (DV_TO, planted(ballL, 55.0))]
    return dict(hx=hx, hz=hz, trunk=trunk, twist=twist, arms=arms, legrel=legrel, trL=trL)


def dive_frame(K, f, contact=None, to=DV_TO, low=12):
    """One frame of a dive from its keys K. contact: how the floor is met from here (None: only kept out of it;
    "on": the lowest part set on it)."""
    b = body(K["trunk"], f)
    b.update(body(K["twist"], f))
    b["hx"] = hermite(K["hx"], f)
    b["hz"] = hermite(K["hz"], f) if f <= K["hz"][-1][0] else K["hz"][-1][1]
    if f <= K["arms"][-1][0]:
        b.update(body(K["arms"], f))
    p = P(b, clL=(10.0, 4.0), clR=(10.0, 4.0))
    pa = rel_legs(p, *hermite(K["legrel"], max(f, to)))
    if f <= to:                                   # the left foot plants and drives; the right comes off the run
        p = put_feet(p, foot(K["trL"], f), None)
        p = run_legs(p, min(f, 2), "R")
        if f > 2:
            p = mix_legs(p, pa, "R", E.smooth((f - 2) / 4.0))
    elif f <= to + 3:                                # off the ground: into the trailing dive
        q = put_feet(p, foot(K["trL"], to), None)
        p = mix_legs(q, pa, "L", E.smooth((f - to) / 3.0))
        p = mix_legs(p, pa, "R", 1.0)
    else:
        p = pa
    p = vp.solve(p)
    if contact == "on":
        return onto_floor(p)
    return no_sink(p, CORE if f >= low else ("thigh.L", "shin.L", "thigh.R", "shin.R"))


def smooth_hx(out, a, b, passes=4):
    """The hips' x over frames a..b smoothed (its ends held) and kept moving forward."""
    xs = [out[f]["hx"] for f in range(a, b + 1)]
    for _ in range(passes):
        xs = [xs[0]] + [(xs[i - 1] + 2 * xs[i] + xs[i + 1]) / 4.0 for i in range(1, len(xs) - 1)] + [xs[-1]]
    for i in range(1, len(xs)):
        xs[i] = max(xs[i], xs[i - 1] + 0.004)
    for f, x in zip(range(a, b + 1), xs):
        out[f] = vp.solve(dict(out[f], hx=x))


ROLL0, ROLL1 = 15, 25                      # the roll: the tucked head on the stone first, then over the back


def _dive_grab():
    K = _launch_keys()
    A0 = aim_pose(0.0)                              # (the aim's angles: they don't depend on where)
    endt = {k: A0[k] - 360.0 for k in TK}
    K["trunk"] += [(15, dict(hips=84, spine=76, spine_mid=72, chest=68, neck=52, head=28)),        # the head tucking onto the stone
                   (17, trunk_of(48, 1.0)), (19, trunk_of(5, 1.0)), (21, trunk_of(-42, 1.0)), (23, trunk_of(-88, 0.95)),
                   (25, trunk_of(-128, 0.8)), (27, trunk_of(-160, 0.5)),
                   (29, dict(trunk_of(-176, 0.2))), (31, endt), (DV_AIM, endt, True), (DV_N, endt, True)]
    K["twist"] += [(16, dict(tw_hips=-8.0, tw_spine=-18.0, tw_chest=-32.0, tw_head=-24.0)),        # the left shoulder goes down
                   (19, dict(tw_hips=-20.0, tw_spine=-38.0, tw_chest=-56.0, tw_head=-40.0)),
                   (23, dict(tw_hips=-10.0, tw_spine=-14.0, tw_chest=-18.0, tw_head=-10.0)),
                   (29, {k: A0.get(k, 0.0) for k in TW}), (DV_N, {k: A0.get(k, 0.0) for k in TW}, True)]
    K["legrel"] += [(15, (-176.0, -50.0, -170.0, -70.0)), (17, (-135.0, -90.0, -128.0, -100.0)), (19, (-104.0, -118.0, -100.0, -120.0)),
                    (23, (-92.0, -126.0, -94.0, -124.0)), (26, (-86.0, -116.0, -96.0, -122.0))]
    K["hx"] += [(16, 1.47), (20, 1.8), (24, 2.05), (27, 2.12)]
    K["hz"] += [(15, 0.45)]
    out, cx = [], None
    for f in range(ROLL1 + 1):
        p = dive_frame(K, f, "on" if f >= ROLL0 else None)
        if f == ROLL0:
            cx = _contact(p)[1]
        elif f > ROLL0:                          # rolling, not sliding: the contact point moves on by the turn
            p, cx = roll_on(p, cx, out[-1]["spine_mid"], p["spine_mid"])
        out.append(p)
    smooth_hx(out, GRAB - 1, ROLL1)
    for f in range(ROLL0, ROLL1 + 1):
        out[f] = onto_floor(out[f])
    XE = out[ROLL1]["hx"] + 0.09                   # where he kneels (the hips): the clip's endShift
    END = aim_pose(XE)
    hx2 = [(f, out[f]["hx"]) for f in range(ROLL1 - 3, ROLL1 + 1)] + [(28, XE - 0.04), (30, XE - 0.01), (DV_AIM, XE, True), (DV_N, XE, True)]
    # the grab: the right hand flat on the stone at G (set by the body at GRAB: the arm a little short of straight)
    sh = E.shoulder(E.final(out[GRAB]), "R")
    dz = sh.z - (0.058 + CLEAR)
    G = Vector((sh.x + math.sqrt(max(0.0, 0.47 ** 2 - dz * dz - 0.02 ** 2)), sh.y - 0.02, 0.058 + CLEAR))
    GL = G + Vector((-0.1, 0.3, 0.0))
    for f in range(10, ROLL1 + 1):
        p = out[f]
        if f <= DV_SKIM:
            wR = {11: G + Vector((-0.12, 0.0, 0.2)), 12: G + Vector((-0.06, 0.0, 0.11)), 13: G + Vector((-0.015, 0.0, 0.035))}.get(f, G)
            q = palm_down(dict(p), "R", wR, Vector((-0.3, -0.5, 1.0)))
            if f >= 13:
                q["fiR"] = 25.0 + 120.0 * E.smooth((f - 13) / 3.0)       # the fingers close on the gun
            p = W.blend_arm(p, q, "R", {10: 0.15, 11: 0.5, 12: 0.85}.get(f, 1.0))
        else:
            q = W.arm_chest(dict(p), "R", *TUCK["R"])
            q["fiR"], q["twR"] = 150.0, 90.0
            p = W.blend_arm(p, q, "R", min(1.0, (f - DV_SKIM) / 3.0))
        if f <= DV_SKIM + 1:
            wL = {11: GL + Vector((-0.1, 0.0, 0.2)), 12: GL + Vector((-0.03, 0.0, 0.06))}.get(f, GL)
            q = palm_down(dict(p), "L", wL, Vector((-0.3, 0.6, 1.0)))
            p = W.blend_arm(p, q, "L", {10: 0.15, 11: 0.5}.get(f, 1.0))
        else:
            q = W.arm_chest(dict(p), "L", *TUCK["L"])
            q["fiL"] = 90.0
            p = W.blend_arm(p, q, "L", min(1.0, (f - DV_SKIM - 1) / 3.0))
        out[f] = arm_guard(p, skip=("L",) if f <= DV_SKIM + 1 else ())
    # up: the left foot comes down ahead and takes him, the right knee folds under onto the stone, the arms out to the aim
    fk1 = vp.fk(E.final(out[ROLL1]))
    trL2 = [(ROLL1, air(fk1["ankleL"].x, fk1["ankleL"].z, 30.0)), (ROLL1 + 2.5, planted(XE + AIM_LEAD, 0.0), 0.03)]
    K1, A1 = fk1["kneeR"], fk1["ankleR"]
    KN2, AN2 = Vector((XE + 0.02, 0.0, 0.075)), Vector(vp.ankle_of(END["fR"][0], END["fR"][1])).to_3d().xzy
    last = out[ROLL1]
    h27 = None
    for f in range(ROLL1 + 1, DV_N + 1):
        b = body(K["trunk"], f)
        b.update(body(K["twist"], f))
        x = hermite(hx2, f)
        p = vp.solve(dict(last, **b, hx=x))
        tgt = aim_pose(x)
        tgt.update({c: p[c] for c in TK + TW})
        tgt = vp.solve(tgt)
        q = put_feet(p, foot(trL2, f), None)
        u = E.smooth((f - ROLL1) / 4.0)                  # the right knee: folded down under him by ROLL1 + 4
        kn, an = K1.lerp(KN2, u), A1.lerp(AN2, u)
        if f < ROLL1 + 4:
            q = E.knee_at(q, "R", kn.x, max(kn.z, 0.075), an)
            q["_fpR"], q["_tpR"] = 40.0 + 34.0 * u, 20.0 * (1 - u)
        else:                                            # the knee down, the toes tucked under: the aim's own right foot
            q = put_feet(q, None, END["fR"])
        if f <= ROLL1 + 2:                               # still on the stone (the seat, then the foot)
            q = onto_floor(vp.solve(q))
            h27 = q["hz"]
        else:
            q["hz"] = h27 + (END["hz"] - h27) * E.smooth((f - ROLL1 - 2) / 3.0)
            q = no_sink(vp.solve(q), CORE)
        ka = E.smooth((f - ROLL1 - 1) / float(DV_AIM - ROLL1 - 1))
        q = W.blend_arm(W.blend_arm(q, tgt, "R", ka), tgt, "L", ka)
        out.append(arm_guard(q))
    rise_limit(out, ROLL1, DV_AIM, 0.1)
    endm = dict(END, **endt)
    for f in range(DV_AIM - 2, DV_N + 1):
        w = E.smooth((f - DV_AIM + 3) / float(DV_N - DV_AIM + 3))
        body_ = {k: v for k, v in endm.items() if k[:2] not in ("ua", "fa", "ha", "yw", "tw", "fi", "cl") or k.startswith(("tw_", "yw_th", "yw_sh"))}
        q = E.mix(out[f], body_, w)
        q = W.blend_arm(W.blend_arm(vp.solve(q), endm, "R", w), endm, "L", w)
        out[f] = q
    out[-1] = endm
    return finish(out, chans=()), G, XE


_fr, DIVE_G, DIVE_X = _dive_grab()
CLIPS["race_dive_grab"] = make(DV_N, _fr, "the dive: the right hand flat on the gun (f14), low over the stone, over the left shoulder, up on the knee aiming",
                               shift=True, hit=GRAB, view=(1.4, 0.62, 3.7), prop=("gun", GRAB, DV_N))


# ================================================================ RACE_KNEEL_AIM (loop), RACE_FIRE
# The aim held: breathing (three breaths, still hard after the dive), the hands drifting a few millimetres on the breath,
# and a fine tremor through them (the rain, the cold); the head steady over the sights.
def kneel_aim_frame(f, n=60):
    ph = TAU * f / n
    b = 0.5 - 0.5 * math.cos(ph * 3)
    sway = (0.004 * math.sin(ph) + 0.0012 * math.sin(ph * 11),
            0.006 * math.sin(ph * 3) + 0.0015 * math.sin(ph * 13) + 0.003 * math.sin(ph * 2))
    return aim_pose(0.0, breath=b, sway=sway)


CLIPS["race_kneel_aim"] = make(60, finish([kneel_aim_frame(f) for f in range(61)], loop=True, chans=()),
                               "the aim on one knee: both hands on the gun at the chest's height, breathing, the rain's small tremor",
                               loop=True, shift=False, view=(0.15, 0.6, 2.0), prop=("gun", 0, 60))

# the shot: the wrist flips the muzzle up, the elbows give, the shoulders ride back and up, the head stays; then the
# arms bring it back down onto the line, a small overshoot, settled
FIRE_N, FIRE_HIT = 10, 1
FIRE = [(0, 0.0, 0.0), (1, 0.85, 15.0), (2, 1.0, 20.0), (3, 0.72, 13.0), (4, 0.42, 6.0), (5, 0.2, 1.0), (6, 0.06, -1.5),
        (7, -0.02, -1.2), (8, -0.02, -0.4), (9, 0.0, 0.0), (10, 0.0, 0.0)]


def _race_fire():
    out = []
    for f, kick, lift in FIRE:
        out.append(aim_pose(0.0, kick=kick, lift=lift))
    return finish(out, chans=())


CLIPS["race_fire"] = make(FIRE_N, _race_fire(), "the shot: the muzzle flips up, the elbows give, the shoulders ride back; back onto the line",
                          hit=FIRE_HIT, view=(0.15, 0.6, 2.0), prop=("gun", 0, FIRE_N))


# ================================================================ RACE_DIVE_MISS: Voss's dive (his body, x1.04)
# The same launch as the hero's; his right hand slaps the stone at SLAP a hand's breadth short of where the hero's took
# the gun, the left beside it; no roll: he lands on his chest, skids on with the hands dragging, stops; draws his knees
# under him and comes up onto them, the right hand still flat on the stone, the left half raised and open, his head up:
# looking up the barrel.
MISS_N, SLAP, SKID_END = 30, 15, 20
KNEES_TRUNK = dict(hips=118.0, spine=112.0, spine_mid=108.0, chest=106.0, neck=146.0, head=206.0, tw_head=0.0)


def knees_pose(x, trunk, kdx=-0.03):
    """On both knees (under the hips, kdx ahead of them), the shins back along the stone, the tops of the feet on it."""
    p = P(hx=x, hz=0.43, clL=(12.0, 2.0), clR=(12.0, 2.0), fiL=30.0, fiR=30.0, **trunk)
    for _ in range(4):
        for s in ("L", "R"):
            p = E.kneel_knee(p, s, x + kdx, x - 0.3, 0.075)
            p = E.foot_rest(p, s, 185, 90)
        m = E.lowest(E.final(p), ("thigh.L", "thigh.R", "shin.L", "shin.R"))
        p["hz"] += CLEAR - m
    return p


def _miss_end(x, hand):
    p = knees_pose(x, KNEES_TRUNK)
    p = palm_down(p, "R", hand, Vector((-0.2, -0.6, 1.0)))
    p = W.arm_chest(p, "L", (0.2, 0.12, 0.1), (-0.3, 1.0, -0.6))           # the left hand half raised, open: wait
    p["haL"] = p["faL"] - 30.0
    p["fiL"], p["twL"] = 18.0, -40.0
    return vp.solve(p)


def _dive_miss():
    K = _launch_keys()
    for k in ("hx", "hz", "trunk", "twist", "legrel"):
        K[k] = [e for e in K[k] if e[0] <= 12]
    H = Vector((DIVE_G.x - 0.12, DIVE_G.y, DIVE_G.z))         # the slap: a hand's breadth short of the gun
    H2 = H + Vector((0.17, 0.0, 0.0))                          # where the skid leaves it
    HL, HL2 = H + Vector((-0.12, 0.3, 0.0)), H + Vector((0.02, 0.3, 0.0))
    E0 = _miss_end(0.0, Vector((0.5, -0.13, 0.058 + CLEAR)))
    sh = E.shoulder(E.final(E0), "R")
    XV = H2.x - sh.x - math.sqrt(max(0.0, 0.44 ** 2 - (sh.z - 0.06) ** 2 - 0.01))
    END = _miss_end(XV, H2)
    end_t = {k: END[k] for k in TK}
    K["trunk"] += [(14, dict(hips=98, spine=94, spine_mid=92, chest=90, neck=112, head=142)),
                   (SLAP, dict(hips=95, spine=92, spine_mid=90, chest=88, neck=114, head=148)),
                   (17, dict(hips=92, spine=91, spine_mid=91, chest=92, neck=122, head=152)),           # on his chest, head up
                   (SKID_END, dict(hips=91, spine=91, spine_mid=92, chest=94, neck=126, head=156)),
                   (23, dict(hips=104, spine=100, spine_mid=98, chest=98, neck=134, head=176)),
                   (27, end_t), (MISS_N, end_t, True)]
    K["twist"] += [(16, dict(tw_hips=4.0, tw_spine=2.0, tw_chest=0.0, tw_head=0.0)), (MISS_N, {k: END.get(k, 0.0) for k in TW}, True)]
    K["hx"] += [(14, 1.3), (SLAP, 1.39), (17, 1.5), (SKID_END, 1.585), (22, 1.62), (25, XV - 0.01), (27, XV, True), (MISS_N, XV, True)]
    K["hz"] += [(14, 0.4), (SLAP, 0.34)]
    K["legrel"] += [(14, (-192.0, -16.0, -186.0, -40.0)), (17, (-182.0, -6.0, -180.0, -10.0)), (SKID_END, (-180.0, -4.0, -180.0, -6.0))]
    out = []
    for f in range(MISS_N + 1):
        p = dive_frame(K, f, "on" if SLAP < f <= SKID_END + 1 else None)
        if f == SKID_END + 1:
            fk1, fk2 = vp.fk(E.final(p)), vp.fk(E.final(END))
            h1 = p["hz"]
        if f > SKID_END + 1:                             # the knees drawn up under him, just off the stone
            u = E.smooth((f - SKID_END - 1) / 6.0)
            p["hz"] = h1 + (END["hz"] - h1) * u
            for s_ in ("L", "R"):
                kn = fk1["knee" + s_].lerp(fk2["knee" + s_], u)
                an = fk1["ankle" + s_].lerp(fk2["ankle" + s_], u)
                arc = 0.05 * math.sin(math.pi * u)
                p = E.knee_at(vp.solve(p), s_, kn.x, max(kn.z, 0.075) + arc, an + Vector((0, 0, 1.8 * arc)))
                p["_fp" + s_] = p.get("_fp" + s_, 40.0) + (END.get("_fp" + s_, 40.0) - p.get("_fp" + s_, 40.0)) * u
            p = no_sink(vp.solve(p), CORE)
        out.append(p)
    rise_limit(out, SKID_END, MISS_N, 0.07)
    for f in range(10, MISS_N + 1):
        p = out[f]
        u = E.smooth((f - SLAP) / float(SKID_END - SLAP - 1))
        wR = {12: H + Vector((-0.12, 0.0, 0.2)), 13: H + Vector((-0.06, 0.0, 0.12)), 14: H + Vector((-0.02, 0.0, 0.05))}.get(
            f, H.lerp(H2, u) if f <= SKID_END else H2)
        q = palm_down(dict(p), "R", wR, Vector((-0.3, -0.5, 1.0)))
        if f >= SKID_END + 2:
            q = W.blend_arm(q, END, "R", E.smooth((f - SKID_END - 2) / 6.0))
            q = palm_down(q, "R", H2, Vector((-0.2, -0.6, 1.0)))
        p = W.blend_arm(p, q, "R", {10: 0.15, 11: 0.4, 12: 0.75}.get(f, 1.0))
        ul = E.smooth((f - SLAP - 1) / float(SKID_END - SLAP - 1))
        wL = {12: HL + Vector((-0.1, 0.0, 0.22)), 13: HL + Vector((-0.06, 0.0, 0.14)), 14: HL + Vector((-0.03, 0.0, 0.07)),
              15: HL + Vector((-0.01, 0.0, 0.02))}.get(f, HL.lerp(HL2, ul))
        q = palm_down(dict(p), "L", wL, Vector((-0.3, 0.6, 1.0)))
        p = W.blend_arm(p, q, "L", {10: 0.15, 11: 0.4, 12: 0.75}.get(f, 1.0))
        if f > SKID_END + 1:                             # the left hand comes up off the stone, open
            p = W.blend_arm(p, END, "L", E.smooth((f - SKID_END - 1) / 6.0))
        out[f] = arm_guard(p, skip=("L", "R") if f <= SKID_END + 1 else ("R",))
    out[-1] = END
    return finish(out, chans=()), H, XV


_fr, MISS_H, MISS_X = _dive_miss()
CLIPS["race_dive_miss"] = make(MISS_N, _fr, "Voss's dive: the right hand slaps the stone short (f15), he skids on his chest, up on his knees and a hand, "
                                            "looking up the barrel", shift=True, hit=SLAP, view=(1.3, 0.62, 3.6))


# ================================================================ RACE_DODGE: from the run, down and over, up in a crouch
# The roll goes forward along his line (+x), not sideways: a clip carries its travel along his facing only (endShift),
# and the body's hips can't leave the side plane, so a roll towards the camera would turn over on the spot; and from a
# 4 m/s run a roll backwards would read as a stop against a wall. So: the last stride's left foot plants, he drops his
# right shoulder and dives low and short, both palms meet the stone, the head tucks, over the back, the feet come down
# under him and he comes up in the crouch (v4_moves CROUCH), low, looking for the shooter.
DODGE_N, DG_TO, DG_HANDS, DG_R0, DG_R1 = 18, 3, 5, 6, 11


def _dodge():
    r0, rm = run_pose(0), run_pose(-1)
    ballL = r0["fL"][0] + vp.FOOT_LEN * math.cos(vp.BASE + math.radians(r0["fL"][2])) - 0.006
    C0 = vp.solve(dict(v4_moves.CROUCH))
    endt = {k: C0[k] - 360.0 for k in TK}
    K = dict(
        hx=[(-1, rm["hx"]), (0, 0.0), (DG_TO, 0.37), (DG_HANDS, 0.6), (8, 0.86), (10, 1.05), (12, 1.18)],
        hz=[(-1, rm["hz"]), (0, r0["hz"]), (2, 0.53), (DG_TO, 0.48), (DG_HANDS, 0.42)],
        trunk=[(-1, {k: rm[k] for k in TK}), (0, {k: r0[k] for k in TK}),
               (2, dict(hips=150, spine=140, spine_mid=134, chest=130, neck=140, head=160)),
               (DG_TO, dict(hips=128, spine=118, spine_mid=112, chest=106, neck=112, head=140)),
               (DG_HANDS, dict(hips=100, spine=92, spine_mid=86, chest=80, neck=60, head=40)),
               (7, trunk_of(52, 1.0)), (9, trunk_of(-6, 1.0)), (DG_R1, trunk_of(-90, 0.9)), (12, trunk_of(-128, 0.75)),
               (13, trunk_of(-156, 0.45)), (15, endt), (DODGE_N, endt, True)],
        twist=[(-1, {k: rm.get(k, 0.0) for k in TW}), (0, {k: r0.get(k, 0.0) for k in TW}),
               (DG_TO, dict(tw_hips=6.0, tw_spine=12.0, tw_chest=22.0, tw_head=10.0)),            # the right shoulder drops
               (7, dict(tw_hips=16.0, tw_spine=32.0, tw_chest=50.0, tw_head=34.0)),
               (11, dict(tw_hips=8.0, tw_spine=12.0, tw_chest=16.0, tw_head=8.0)),
               (15, {k: C0.get(k, 0.0) for k in TW}), (DODGE_N, {k: C0.get(k, 0.0) for k in TW}, True)],
        arms=[(-1, {k: rm[k] for k in ARMS}), (0, {k: r0[k] for k in ARMS}),
              (2, dict(uaL=70, faL=100, haL=100, uaR=60, faR=90, haR=90, fiL=50, fiR=50))],
        legrel=[(DG_TO, (-150.0, -40.0, -140.0, -70.0)), (DG_HANDS, (-176.0, -30.0, -168.0, -50.0)),
                (7, (-130.0, -95.0, -124.0, -100.0)), (9, (-102.0, -120.0, -100.0, -122.0)), (DG_R1, (-90.0, -124.0, -92.0, -124.0))],
        trL=[(0, air(*r0["fL"])), (1.5, planted(ballL, 0.0), 0.0), (2.4, planted(ballL, 20.0)), (DG_TO, planted(ballL, 55.0))])
    out, cx = [], None
    for f in range(DG_R1 + 1):
        p = dive_frame(K, f, "on" if f >= DG_R0 else None, to=DG_TO, low=DG_HANDS - 1)
        if f == DG_R0:
            cx = _contact(p)[1]
        elif f > DG_R0:
            p, cx = roll_on(p, cx, out[-1]["spine_mid"], p["spine_mid"])
        out.append(p)
    smooth_hx(out, DG_HANDS - 1, DG_R1)
    for f in range(DG_R0, DG_R1 + 1):
        out[f] = onto_floor(out[f])
    XE = out[DG_R1]["hx"] + 0.1
    END = shifted(C0, XE)
    # the hands: both palms meet the stone ahead as he goes down, and take him over; then tucked in
    sh = E.shoulder(E.final(out[DG_HANDS]), "R")
    PR = Vector((sh.x + 0.26, sh.y + 0.02, 0.058 + CLEAR))
    PL = PR + Vector((-0.04, 0.24, 0.0))
    for f in range(2, DG_R1 + 1):
        p = out[f]
        for s_, PP, pole in (("R", PR, (-0.3, -0.6, 1.0)), ("L", PL, (-0.3, 0.6, 1.0))):
            if f <= DG_R0 + 1:
                w = PP + Vector((-0.1, 0.0, 0.18)) * max(0.0, (DG_HANDS - f) / 3.0)
                q = palm_down(dict(p), s_, w, Vector(pole))
                p = W.blend_arm(p, q, s_, {2: 0.3, 3: 0.7}.get(f, 1.0))
            else:
                q = W.arm_chest(dict(p), s_, *TUCK[s_])
                q["fi" + s_] = 90.0
                p = W.blend_arm(p, q, s_, min(1.0, (f - DG_R0 - 1) / 2.0))
        out[f] = arm_guard(p, skip=("L", "R") if f <= DG_R0 + 1 else ())
    # up: both feet come down under him (the squat), the hips rise into the crouch, the arms out for balance
    fk1 = vp.fk(E.final(out[DG_R1]))
    tr = {s_: [(DG_R1, air(fk1["ankle" + s_].x, fk1["ankle" + s_].z, 30.0)), (DG_R1 + 1.6, planted(END["f" + s_][0], END["f" + s_][1]), 0.02)]
          for s_ in ("L", "R")}
    hx2 = [(f, out[f]["hx"]) for f in range(DG_R1 - 3, DG_R1 + 1)] + [(15, XE - 0.02), (DODGE_N, XE, True)]
    last = out[DG_R1]
    for f in range(DG_R1 + 1, DODGE_N + 1):
        b = body(K["trunk"], f)
        b.update(body(K["twist"], f))
        q = vp.solve(dict(last, **b, hx=hermite(hx2, f)))
        q = put_feet(q, foot(tr["L"], f), foot(tr["R"], f))
        if f <= DG_R1 + 1:
            q = onto_floor(q)
            h1 = q["hz"]
        else:
            q["hz"] = h1 + (END["hz"] - h1) * E.smooth((f - DG_R1 - 1) / 4.0)
            q = no_sink(vp.solve(q), CORE)
        ka = E.smooth((f - DG_R1) / float(DODGE_N - DG_R1 - 1))
        q = W.blend_arm(W.blend_arm(q, END, "R", ka), END, "L", ka)
        out.append(arm_guard(q))
    rise_limit(out, DG_R1 + 1, DODGE_N, 0.1)
    for f in range(DG_R1 + 2, DODGE_N + 1):               # and once up, never sinking back on the way
        if out[f]["hz"] < out[f - 1]["hz"] and out[f - 1]["hz"] <= END["hz"]:
            out[f] = vp.solve(dict(out[f], hz=min(END["hz"], out[f - 1]["hz"])))
    endm = dict(END, **endt)
    out[-1] = endm
    return finish(out, chans=()), XE


_fr, DODGE_X = _dodge()
CLIPS["race_dodge"] = make(DODGE_N, _fr, "the dodge: the right shoulder drops, palms down, over (a forward roll along his line), up in a crouch",
                           shift=True, view=(0.85, 0.6, 3.0))


# ================================================================ VS_SHOULDER_HIT: Voss shot in the right shoulder (his body, x1.04)
# The bullet from in front: the right shoulder snaps back, the trunk whips round after it a quarter turn, the head last;
# the right arm flung and then hanging dead (the engine's lag springs carry it: it swings with the body, a beat late);
# the left hand comes across onto the wound and stays there. Three stumbling steps back, turning back to face the hero
# as he goes; the third foot reaches back for the roof and finds nothing past the lip (EDGE): the weight goes over the
# heel of the left foot and he tips backwards, the left hand leaving the wound to reach for the lip. (vs_hang_one next.)
VH_N, VH_HIT = 44, 1
EDGE = -1.45                               # the lip behind him (his frame): the last step lands past it
V_STAND = P(hx=0.0, hz=0.65, hips=180, spine=178, spine_mid=176, chest=174, neck=170, head=176, clL=(4, 2), clR=(4, 2),
            uaL=30, faL=96, haL=96, uaR=24, faR=86, haR=86, fiL=70, fiR=70, fL=(0.14, 0), fR=(-0.1, 10))


def V(**kw):
    return P(V_STAND, **kw)


def _vh_keys():
    return [
        (0, V_STAND, "lin"),
        (VH_HIT, V(hx=-0.03, tw_hips=-8, tw_spine=-20, tw_spine_mid=-30, tw_chest=-42, spine=180, spine_mid=182, chest=188, neck=178,
                   head=188, tw_head=-8, clR=(-30, 14), uaR=-36, faR=-14, haR=-10, yw_uaR=-30, fiR=30, fR=(-0.1, 22)), "in3"),
        (3, V(hx=-0.08, hz=0.635, tw_hips=-32, tw_spine=-50, tw_spine_mid=-62, tw_chest=-72, spine=182, spine_mid=186, chest=192, neck=182,
              head=194, tw_neck=-40, tw_head=-36, clR=(-24, 6), uaR=-16, faR=8, haR=12, fiR=30, uaL=40, faL=110, fiL=60,
              fR=(-0.1, 34), yw_ftR=-14), "out"),
        (6, V(hx=-0.15, hz=0.62, tw_hips=-62, tw_spine=-72, tw_spine_mid=-80, tw_chest=-88, spine=184, spine_mid=187, chest=190, neck=182,
              head=184, tw_neck=-62, tw_head=-50, clR=(-10, -6), uaR=4, faR=10, fiR=40, fL=(0.14, 22), yw_ftL=-20,
              fR=(-0.1, 40), yw_ftR=-30), "out"),
        (12, V(hx=-0.4, hz=0.6, tw_hips=-52, tw_spine=-62, tw_spine_mid=-68, tw_chest=-74, spine=183, spine_mid=185, chest=188, neck=180,
               head=180, tw_neck=-50, tw_head=-40, clR=(-6, -8), uaR=2, faR=6, fiR=40, fL=(0.14, 34), yw_ftL=-24,
               fR=(-0.44, 0), liftR=0.06, yw_ftR=-34), "smooth"),                                           # step 1: the right foot back
        (20, V(hx=-0.78, hz=0.59, tw_hips=-38, tw_spine=-46, tw_spine_mid=-50, tw_chest=-54, spine=184, spine_mid=187, chest=190, neck=180,
               head=178, tw_neck=-36, tw_head=-28, clR=(-4, -10), uaR=0, faR=4, fiR=40, fL=(-0.92, 0), liftL=0.07, yw_ftL=-20,
               fR=(-0.44, 30), yw_ftR=-30), "smooth"),                                                      # step 2: the left
        (27, V(hx=-1.14, hz=0.6, tw_hips=-24, tw_spine=-30, tw_spine_mid=-32, tw_chest=-34, spine=186, spine_mid=190, chest=194, neck=182,
               head=180, tw_neck=-22, tw_head=-16, fL=(-0.92, 20), yw_ftL=-14,
               fR=(-1.46, 0.16, -18), yw_ftR=-16), "smooth"),                                               # step 3: reaching back for the roof
        (31, V(hx=-1.3, hz=0.555, tw_hips=-14, tw_spine=-18, tw_spine_mid=-20, tw_chest=-22, hips=190, spine=196, spine_mid=200, chest=204,
               neck=196, head=190, tw_neck=-12, tw_head=-8, fL=ankle_air(-0.92, 4.0), yw_ftL=-10,
               fR=(-1.6, -0.08, -8), yw_ftR=-10, uaL=60, faL=110), "in"),                                   # nothing there: the heel drops past the lip
        (36, V(hx=-1.44, hz=0.47, tw_hips=-8, tw_spine=-10, tw_spine_mid=-10, tw_chest=-12, hips=206, spine=213, spine_mid=218, chest=222,
               neck=212, head=204, tw_neck=-6, tw_head=-4, fL=ankle_air(-0.93, -18.0), yw_ftL=-6,
               fR=(-1.66, -0.24, 4), uaL=110, faL=140, fiL=40, uaR=40, faR=60), "in"),                      # going over the left heel
        (VH_N, V(hx=-1.6, hz=0.34, tw_hips=-4, tw_spine=-4, tw_spine_mid=-4, tw_chest=-4, hips=222, spine=230, spine_mid=236, chest=240,
                 neck=228, head=214, tw_neck=-2, tw_head=0, fL=(-0.97, 0.13, -38), yw_ftL=0,
                 fR=(-1.7, -0.42, 14), uaL=150, faL=160, fiL=30, uaR=70, faR=90), "in"),                    # over: the left hand up for the lip
    ]


def ankle_air(ball_x, pitch):
    """A foot standing on its heel (pitch < 0, the toes up) or its ball, given in the air form (where the ankle is)."""
    if pitch >= 0:
        ax, az = vp.ankle_of(ball_x, pitch)
        return (ax, az, pitch)
    ax, az = vp.ankle_of(ball_x, 0.0)
    heel = Vector((ax - 0.035, 0.0, vp.ANKLE_Z - 0.06))           # the heel's bottom under the ankle, a little behind it
    r = math.radians(-pitch)
    a = Vector((ax, 0.0, az)) - heel
    a = Vector((a.x * math.cos(r) - a.z * math.sin(r), 0.0, a.x * math.sin(r) + a.z * math.cos(r)))
    return (heel.x + a.x, heel.z + a.z, pitch)


WOUND = Vector((0.1, -0.1, 0.07))         # the front of the right shoulder, in the chest's frame


def clutch(p):
    """The left hand pressed flat over the wound: the wrist placed in the chest's frame and moved in until the hand meets
    the shoulder (the measuring kit's gap: touching, not in)."""
    def put(d):
        q = W.arm_chest(dict(p), "L", (WOUND.x + d, WOUND.y + 0.075, WOUND.z), (0.2, 0.5, -1.0))
        q["haL"] = q["faL"] + 40.0
        q["fiL"], q["twL"] = 70.0, -70.0
        return q

    def g(d):
        return W.gap(W.shapes(E.final(put(d)), bones=("hand.L", "fingers.L")),
                     W.shapes(E.final(put(d)), bones=("chest", "clavicle.R", "upperarm.R", "spine_mid")))[0]
    lo, hi = -0.06, 0.2
    for _ in range(16):
        m = (lo + hi) / 2
        if g(m) > 0.002:
            hi = m
        else:
            lo = m
    return put(hi)


def _shoulder_hit():
    spec = c4.clip(VH_N, _vh_keys(), shift=True, striker="L", hit=VH_HIT)
    spec["hit"] = None                              # (the engine's recoil is for a striker: the keys carry the blow)
    fr = vp.frames(spec)
    out = []
    for f, p in enumerate(fr):
        w = E.smooth((f - 3) / 4.0) * (1.0 - E.smooth((f - 30) / 5.0))
        if w > 0:
            p = W.blend_arm(p, clutch(p), "L", w)
        out.append(p)
    res = []
    for f, p in enumerate(out):
        p = E.final(p)
        if f < 26:                                  # on the roof: the feet and toes kept out of it (past the lip, nothing)
            p = W.toe_guard(W.step_guard(p))
        res.append(wrap(p))
    return res


CLIPS["vs_shoulder_hit"] = make(VH_N, _shoulder_hit(), "Voss shot in the right shoulder: it snaps back, a quarter turn, three steps back, "
                                                         "the last past the lip: tipping over backwards", shift=True, hit=VH_HIT,
                                view=(-0.75, 0.55, 3.2))
CLIPS["vs_shoulder_hit"]["lip"] = (EDGE, 1)


# ================================================================ VS_HANG_ONE / HERO_EDGE_REACH: the lip (a pair, both loops)
# THE FRAME is the hero's: the roof's lip along y at x = 0, its top at z = 0 (the roof is x < 0; the wall drops at x = 0).
# The hero lies on his front with his chest on the lip and reaches down over it with his RIGHT hand (the gun set down: the
# game takes it out of his hand for this), the left forearm braced on the stone. Voss hangs on the outside by his LEFT hand, facing the wall (his clip faces +x as always; the game
# turns him to face the hero: his root at x = LIP_D, LIP_Z below the lip, facing -x, his body scaled S_V). His right arm
# is dead: it hangs, then comes up with everything he has left, and his right hand meets the hero's left at HANG_C
# (beside his head, out from the wall), they hold till HANG_SLIP, the grip slides apart, and his arm drops back. The hands
# are measured together on the two bodies as the game shows them (the finishers' kit): touching, not through.
HANG_N, HANG_C, HANG_SLIP = 90, 30, 60
LIP_EX, LIP_HT = 0.22, 1.6                 # the lip in Voss's own frame: in front of him, above his root
LIP_D, LIP_Z = S_V * LIP_EX, -S_V * LIP_HT  # his root in the hero's frame (facing -x)
LIP_Y = -0.32                              # and to the hero's right (the hero's -y: towards the camera), so the hero's head
                                           # is clear of the hand on the lip and Voss's raised right hand comes up under
                                           # the hero's right shoulder
MEET = Vector((0.12, -0.03, -0.18))        # where the two hands meet (the hero's frame)
V_GRIP = Vector((LIP_EX - 0.05, 0.05, LIP_HT + 0.005))   # his left wrist over the lip (his frame)


def to_v(w):
    """A point in the hero's frame -> Voss's own frame."""
    return Vector(((LIP_D - w.x) / S_V, -(w.y - LIP_Y) / S_V, (w.z - LIP_Z) / S_V))


def shapes_v(p, bones=None):
    """Voss's shapes in the hero's frame (W.shapes, then lowered LIP_Z)."""
    out = []
    for sh in W.shapes(p, LIP_D, -1, S_V, bones):
        if sh[1] == "e":
            out.append((sh[0], "e", sh[2] + (0.0, LIP_Y, LIP_Z), sh[3], sh[4]))
        else:
            out.append((sh[0], "c", sh[2] + (0.0, LIP_Y, LIP_Z), sh[3] + (0.0, LIP_Y, LIP_Z), sh[4]))
    return out


def into_stone(shs):
    """How far shapes reach into the roof's block (x < 0, z < 0) (m, > 0 inside), from points over their surfaces."""
    import numpy as np
    worst = -1.0
    for sh in shs:
        pts = W._samples(sh)
        x, z = pts[:, 0], pts[:, 2]
        d = np.where((x < 0) & (z < 0), np.minimum(-x, -z), -np.hypot(np.maximum(x, 0), np.maximum(z, 0)))
        worst = max(worst, float(d.max()))
    return worst


def v_hang_body(f):
    """Voss hanging by the left hand (his frame): swaying a little round under it, breathing, the legs loose."""
    ph = TAU * f / HANG_N
    sw = math.sin(ph)
    b = 0.5 - 0.5 * math.cos(ph * 3)
    p = P(hx=-0.03 + 0.012 * sw, hz=0.8, hips=182.0 + 1.5 * sw, spine=184.0, spine_mid=185.0 + 1.0 * b, chest=186.0 + 2.0 * b,
          neck=184.0, head=196.0, tw_hips=8.0 + 5.0 * math.sin(ph + 0.6), tw_spine=6.0, tw_chest=4.0, tw_head=-6.0,
          clL=(0.0, 30.0), clR=(-4.0, -4.0),
          thL=8.0 + 5.0 * math.sin(ph + 1.2), shL=-4.0, thR=-2.0 + 5.0 * math.sin(ph + 2.0), shR=-14.0,
          fpL=34.0, fpR=40.0, tpL=16.0, tpR=20.0, uaR=-3.0 + 2.0 * sw, faR=-6.0 + 3.0 * sw, haR=-4.0, fiR=50.0)
    lo, hi = 0.5, 1.1                            # the hips' height that hangs him on a nearly straight left arm
    for _ in range(24):
        m = (lo + hi) / 2
        d = (E.shoulder(E.final(dict(p, hz=m)), "L") - V_GRIP).length
        if d > 0.493:
            lo = m
        else:
            hi = m
    p["hz"] = (lo + hi) / 2
    p = E.arm_ik(p, "L", V_GRIP, Vector((-0.6, 0.6, 0.2)))
    p["haL"] = p["faL"] + 38.0                   # the fingers hooked over the lip
    p["fiL"], p["twL"] = 125.0, -10.0
    return vp.solve(p)


def h_edge_body(f):
    """The hero on his front at the lip (the hero's frame): the chest on it, the head out over it looking down at Voss,
    the right forearm braced on the stone with the gun in the fist, the legs back along the roof."""
    ph = TAU * f / HANG_N
    b = 0.5 - 0.5 * math.cos(ph * 3)
    hx = -0.27
    p = E.prone_pose(hx=hx, breath=b, wrists={"L": (0.24, 0.26), "R": (0.25, -0.24)})
    p["neck"], p["head"], p["tw_head"], p["tw_neck"] = 96.0, 57.0 + 2.0 * b, 8.0, 0.0
    p["tw_chest"], p["tw_spine_mid"] = 10.0, 5.0                  # the right shoulder pressed out over the lip
    p["clR"] = (22.0, -12.0)
    p["fiL"] = 40.0
    return E.lower_onto_floor(vp.solve(p), ("hips", "spine", "spine_mid", "chest", "clavicle.L", "clavicle.R", "upperarm.L"))
    return vp.solve(p)


def _meet_hands():
    """At HANG_C: the hero's left wrist over MEET and Voss's right wrist under it, moved together until the hands touch."""
    H, V0 = h_edge_body(HANG_C), v_hang_body(HANG_C)

    def hero_at(d):
        q = E.arm_ik(dict(H), "R", MEET + Vector((-0.02, 0.0, d)), Vector((0.4, -1.0, 0.3)))
        q["haR"], q["fiR"], q["twR"] = q["faR"], 100.0, 90.0
        return vp.solve(q)

    def v_at(d):
        q = E.arm_ik(dict(V0), "R", to_v(MEET + Vector((0.02, 0.0, -d))), Vector((-0.4, -1.0, -0.6)))
        q["haR"], q["fiR"], q["twR"] = q["faR"], 100.0, 90.0
        return vp.solve(q)

    def g(d):
        return W.gap(W.shapes(E.final(hero_at(d)), bones=("hand.R", "fingers.R")),
                     shapes_v(E.final(v_at(d)), bones=("hand.R", "fingers.R")))[0]
    lo, hi = 0.0, 0.2
    for _ in range(20):
        m = (lo + hi) / 2
        if g(m) > -0.002:
            hi = m
        else:
            lo = m
    d = hi
    return MEET + Vector((-0.02, 0.0, d)), to_v(MEET + Vector((0.02, 0.0, -d))), d


def _hang_pair():
    WH, WV, _d = _meet_hands()
    hero, man = [], []
    hover = WH + Vector((0.01, 0.03, 0.15))
    for f in range(HANG_N + 1):
        # the hero: reaching, stretched down to the hand at HANG_C, holding, the grip sliding off, reaching again
        p = h_edge_body(f)
        if f <= HANG_C:
            u = E.smooth(f / float(HANG_C))
            w, fi = hover.lerp(WH, u), 15.0 + 25.0 * u
        elif f <= HANG_SLIP:
            w, fi = WH, 100.0 + 12.0 * E.smooth((f - HANG_C) / 6.0)
        elif f <= HANG_SLIP + 8:
            u = E.smooth((f - HANG_SLIP) / 8.0)
            w, fi = WH + Vector((0.0, 0.0, -0.025 * u)), 112.0 + 50.0 * u              # the hand closing on nothing
        else:
            u = E.smooth((f - HANG_SLIP - 8) / float(HANG_N - HANG_SLIP - 8))
            w, fi = (WH + Vector((0.0, 0.0, -0.025))).lerp(hover, u), 162.0 - 147.0 * u
        q = E.arm_ik(dict(p), "R", w, Vector((0.4, -1.0, 0.3)))
        q["haR"] = q["faR"] + 8.0 * (1.0 - min(1.0, fi / 100.0))
        q["fiR"], q["twR"] = fi, 90.0
        hero.append(vp.solve(q))
        # Voss: the dead arm comes up from hanging, shaking, to the hand; held; it slides out and drops
        v = v_hang_body(f)
        if 8 <= f <= HANG_N - 6:
            if f <= HANG_C:
                u = E.smooth((f - 8) / float(HANG_C - 8))
                tremble = Vector((0.0, 0.004 * math.sin(f * 2.3), 0.006 * math.sin(f * 3.1))) * (1.0 - u)
                lim = E.joint(E.final(v), "hand.R")
                tgt, wt = lim.lerp(WV, u) + tremble + Vector((0.03, 0.0, 0.06)) * math.sin(math.pi * u), 1.0
                fiv = 50.0 + 50.0 * u
            elif f <= HANG_SLIP:
                tgt, wt, fiv = WV, 1.0, 100.0 + 10.0 * E.smooth((f - HANG_C) / 6.0)
            else:
                u = E.smooth((f - HANG_SLIP) / 10.0)
                tgt = WV + Vector((0.0, 0.0, -0.07 * u))
                wt = 1.0 - E.smooth((f - HANG_SLIP - 6) / float(HANG_N - 6 - HANG_SLIP - 6))
                fiv = 110.0 - 60.0 * u
            q = E.arm_ik(dict(v), "R", tgt, Vector((-0.4, -1.0, -0.6)))
            q["haR"], q["fiR"], q["twR"] = q["faR"], fiv, 90.0
            v = W.blend_arm(v, vp.solve(q), "R", wt) if wt < 1.0 else vp.solve(q)
        man.append(v)
    return finish_air(hero, loop=True), finish_air(man, loop=True)      # (the hero lies on the roof by prone_pose; his head is out over the lip)


def finish_air(frames, loop=False):
    """For a man off the ground (hanging, falling): solved as the engine bakes it, no floor under him."""
    return [wrap(E.final(p)) for p in frames]


_h, _v = _hang_pair()
CLIPS["hero_edge_reach"] = make(HANG_N, _h, "on his front at the lip, the right hand down over it; it meets Voss's at f30, held to f60, slides off",
                                loop=True, view=(0.1, -0.1, 2.8), hit=HANG_C,
                                partner=("vs_hang_one", LIP_D, -1, 0, None, S_V, LIP_Z, LIP_Y))
CLIPS["hero_edge_reach"]["lip"] = (0.0, -1)
CLIPS["vs_hang_one"] = make(HANG_N, _v, "Voss hanging by the left hand, the right arm dead; it comes up to the hero's hand (f30-60) and drops",
                            loop=True, hit=HANG_C, view=(0.0, 0.9, 2.6))
CLIPS["vs_hang_one"]["lip"] = (50.0, 1)


# ================================================================ VS_LET_GO: the fingers slide off the lip (his body, x1.04)
# From vs_hang_one's first frame: the hooked fingers open as the weight drags them back over the lip (the wrist slides
# off its edge), and he drops: falling free (g, from RELEASE), drifting back away from the wall, turning slowly onto his
# back, the arms opening wide and the legs lifting a little, the head back: his eyes on the hero up at the lip all the way
# down. He leaves the camera (looking down from the lip) by about f30 (3 m down).
LG_N, RELEASE = 40, 6
G_F = 9.81 / 900.0                         # gravity, m per frame per frame


def _let_go():
    V0 = CLIPS["vs_hang_one"]["baked"][0]
    t0 = {k: V0[k] for k in TK + TW if k in V0}
    keys = [(0, dict(t0)),
            (RELEASE, dict(t0, hips=184.0, spine=186.0, chest=190.0, neck=188.0, head=204.0)),
            (18, dict(hips=196.0, spine=200.0, spine_mid=203.0, chest=206.0, neck=204.0, head=222.0, tw_hips=4.0, tw_spine=2.0,
                      tw_chest=0.0, tw_head=-4.0)),
            (LG_N, dict(hips=224.0, spine=228.0, spine_mid=231.0, chest=234.0, neck=230.0, head=244.0, tw_hips=0.0, tw_spine=0.0,
                        tw_chest=0.0, tw_head=0.0))]
    limbs = [(RELEASE, dict(uaL=V0["uaL"], faL=V0["faL"], haL=V0["haL"], yw_uaL=V0.get("yw_uaL", 0.0), yw_faL=V0.get("yw_faL", 0.0),
                            uaR=V0["uaR"], faR=V0["faR"], haR=V0["haR"], yw_uaR=V0.get("yw_uaR", 0.0), yw_faR=V0.get("yw_faR", 0.0),
                            thL=V0["thL"], shL=V0["shL"], thR=V0["thR"], shR=V0["shR"], fiL=60.0, fiR=V0["fiR"])),
             (16, dict(uaL=150.0, faL=166.0, haL=170.0, yw_uaL=40.0, yw_faL=30.0, uaR=40.0, faR=70.0, haR=80.0, yw_uaR=-50.0, yw_faR=-40.0,
                       thL=30.0, shL=-10.0, thR=20.0, shR=-30.0, fiL=30.0, fiR=40.0)),
             (LG_N, dict(uaL=120.0, faL=140.0, haL=146.0, yw_uaL=62.0, yw_faL=50.0, uaR=90.0, faR=120.0, haR=126.0, yw_uaR=-60.0,
                         yw_faR=-50.0, thL=60.0, shL=10.0, thR=48.0, shR=-16.0, fiL=20.0, fiR=30.0))]
    out = []
    for f in range(LG_N + 1):
        p = dict(V0)
        p.update(body(keys, f))
        t = max(0.0, f - RELEASE)
        slide = E.smooth(f / float(RELEASE))
        p["hz"] = V0["hz"] - 0.03 * slide - 0.5 * G_F * t * t
        p["hx"] = V0["hx"] - 0.01 * slide - 0.011 * t - 0.0004 * t * t
        if f <= RELEASE:                          # the fingers dragged back over the lip, opening
            q = E.arm_ik(dict(p), "L", V_GRIP + Vector((-0.045 * slide, 0.0, -0.03 * slide)), Vector((-0.6, 0.6, 0.2)))
            q["haL"] = q["faL"] + 38.0 * (1.0 - slide)
            q["fiL"] = 125.0 - 80.0 * slide
            p = vp.solve(q)
        else:
            k = E.smooth((f - RELEASE) / 6.0)
            prev = out[RELEASE]
            q = vp.solve(dict(p, **body(limbs, f)))
            for s_ in ("L", "R"):
                for c in ("fp", "tp", "_fp", "_tp"):
                    q.pop(c + s_, None)
                q["fp" + s_], q["tp" + s_] = 36.0, 18.0
            if k < 1.0:
                a = dict(q)
                a.update({c: prev[c] for c in prev if c[:2] in ("ua", "fa", "ha", "yw", "tw", "fi", "cl") and c[-1] in "LR"
                          and not c.startswith(("tw_", "yw_th", "yw_sh", "yw_ft"))})
                q = W.blend_arm(W.blend_arm(a, q, "L", k), q, "R", k)
            p = q
        out.append(vp.solve(p))
    return finish_air(out)


CLIPS["vs_let_go"] = make(LG_N, _let_go(), "the fingers slide off the lip (f6): falling back and away, arms open, looking up at the hero",
                          view=(-0.2, -0.6, 4.6))
CLIPS["vs_let_go"]["lip"] = (50.0, 1)                     # (no floor drawn: he hangs off the roof)


# ================================================================ KATANA_BIND / KATANA_BIND_V: the blade lock (a pair, both loops)
# The hero's root at 0 facing +x, Voss's at BIND_D facing -x on his body scaled S_V (the finishers' frame). Both two-handed
# on the hilt, the right hand at the guard, the left below it on the hilt; the blades crossed a hand above the guards at
# chest height, flat on flat; both pushing in: the front knee bent, the rear leg driven out straight behind on the ball of
# the foot, leaning into it, the forearms shaking with it. The lock sways SWAY m either way through the loop (the game
# seeks / speeds it to show who's winning): both bodies and the crossed blades move together, so the blades never part.
BIND_N = 40
BIND_A = 128.0                             # the blades' angle (side plane: 90 forward, 180 up)
BIND_W = Vector((0.36, 0.0, 0.84))         # the hero's right wrist (his frame) at the middle of the sway
BIND_T = 0.2                               # where the blades cross: this far along each from its wrist
SWAY = 0.03
SWORD_MOUNT = 0.8
BLADE = (0.55 * SWORD_MOUNT, 0.95 * SWORD_MOUNT / 2, 0.05 * SWORD_MOUNT / 2, 0.022 * SWORD_MOUNT / 2)   # centre, half length/width/thickness


def blade_box(p, x0=0.0, face=1, s=1.0, baked=False):
    """The katana's blade (FighterFactory's mount on hand.R) as a box in the hero's frame: centre, axes (along, width,
    thickness) and half extents. baked: p is a clip's finished frame (already as the engine bakes it)."""
    w, a, wd, th = E.weapon_axes(p if baked else E.final(p))
    pl = lambda v: Vector((x0 + face * s * v.x, face * s * v.y, s * v.z))  # noqa: E731
    fl = lambda v: Vector((face * v.x, face * v.y, v.z))  # noqa: E731
    c = pl(w + a * BLADE[0])
    return c, (fl(a), fl(wd), fl(th)), (BLADE[1] * s, BLADE[2] * s, BLADE[3] * s)


def box_gap(A, B, step=0.004):
    """The clearance between two boxes (< 0: how far one goes into the other), from points over each one's surface
    (every `step` metres, at least 3 across a face)."""
    def sdf(pt, bx):
        c, ax, h = bx
        d = pt - c
        q = [abs(d.dot(ax[i])) - h[i] for i in range(3)]
        out = math.sqrt(sum(max(v, 0.0) ** 2 for v in q))
        return out + min(max(q[0], q[1], q[2]), 0.0)

    def pts(bx):
        c, ax, h = bx
        res = []
        for i in range(3):
            for sg in (-1, 1):
                j, k = [m for m in range(3) if m != i]
                nj, nk = max(3, int(2 * h[j] / step) + 1), max(3, int(2 * h[k] / step) + 1)
                for u in range(nj):
                    for v in range(nk):
                        uu, vv = -1 + 2 * u / (nj - 1), -1 + 2 * v / (nk - 1)
                        res.append(c + ax[i] * (sg * h[i]) + ax[j] * (uu * h[j]) + ax[k] * (vv * h[k]))
        return res
    return min(min(sdf(p_, B) for p_ in pts(A)), min(sdf(p_, A) for p_ in pts(B)))


B_STANCE = P(hx=0.0, hz=0.58, hips=176, spine=170, spine_mid=166, chest=163, neck=160, head=172, tw_hips=-10, tw_spine=-6,
             tw_chest=-2, clL=(14, 6), clR=(16, 6), fL=(0.36, 0), fR=(-0.36, 44))


def bind_body(f, y, mirror_s=1.0):
    """One of the two locked men in his own frame at loop frame f: his blade wrist pushed `y` to his left (the lateral
    place that lays the flats together). mirror_s: +1 the hero, -1 Voss (the sway goes the other way in his frame)."""
    ph = TAU * f / BIND_N
    sway = SWAY * math.sin(ph) * mirror_s
    shake = 0.0025 * math.sin(ph * 7) + 0.0015 * math.sin(ph * 11 + 1.0)
    b = 0.5 - 0.5 * math.cos(ph * 2)
    p = P(B_STANCE, hx=0.8 * sway, hz=0.58 - 0.006 * abs(math.sin(ph)), chest=163 + 1.5 * b, spine=170 - 30 * sway)
    w = BIND_W + Vector((sway, y, shake))
    p = arm_planar(p, "R", w)
    p["haR"], p["twR"], p["fiR"] = BIND_A, 0.0, 165.0       # the blade rises at BIND_A, in the wrist's own upright plane
    d = E.weapon_axes(E.final(p))[1]
    p = arm_planar(p, "L", E.joint(E.final(p), "hand.R") - d * 0.09)
    p["haL"], p["twL"], p["fiL"] = BIND_A, 0.0, 165.0
    return vp.solve(p)


def _bind_pair():
    # where Voss stands: his blade crossing the hero's BIND_T along each from the wrists (the sway's middle, f0)
    H0 = bind_body(0, 0.0)
    wh, dh = E.weapon_axes(E.final(H0))[0], E.weapon_axes(E.final(H0))[1]
    X = wh + dh * BIND_T
    V0 = bind_body(0, 0.0, -1.0)
    wv, dv = E.weapon_axes(E.final(V0))[0], E.weapon_axes(E.final(V0))[1]
    # his wrist + BIND_T S_V along his blade (mirrored) lands on X in x: D - S (wv.x + T dv.x) = X.x
    D = X.x + S_V * (wv.x + BIND_T * dv.x)
    # the lateral place: the hero's blade wrist y = -e, Voss's (his frame) y = -e too (in the world +S e). The blades stand
    # upright in their wrists' planes, their widths across (y): the edges meet when the centres are the two half widths
    # apart (less a millimetre's press)
    e = 0.0
    for _ in range(4):
        ch = blade_box(bind_body(0, -e))[0].y
        cv = blade_box(bind_body(0, -e, -1.0), D, -1, S_V)[0].y
        e += (BLADE[2] * (1.0 + S_V) - 0.001 - (cv - ch)) / (1.0 + S_V)
    hero = [bind_body(f, -e) for f in range(BIND_N + 1)]
    man = [bind_body(f, -e, -1.0) for f in range(BIND_N + 1)]
    return finish(hero, loop=True, chans=()), finish(man, loop=True, chans=()), D, e, X


_h, _v, BIND_D, BIND_E, BIND_X = _bind_pair()
CLIPS["katana_bind"] = make(BIND_N, _h, "the blade lock: crossed a hand above the guards at chest height, both pushing, the lock swaying",
                            loop=True, view=(0.55, 0.75, 2.6), prop=("sword", 0, BIND_N),
                            partner=("katana_bind_v", BIND_D, -1, 0, ("sword", 0, BIND_N), S_V))
CLIPS["katana_bind_v"] = make(BIND_N, _v, "Voss's side of the lock (x1.04)", loop=True, prop=("sword", 0, BIND_N), view=(0.3, 0.75, 2.6))


# ================================================================ KATANA_DISCARD_BIG: looked at, turned over, thrown away
# From katana_guard: the left hand comes off the hilt; he brings the blade up before his face and looks at it; turns it
# over in his hand (the wrist rolls, the flat to him, then the edge); a beat; the hand carries it across to his left
# shoulder (the wind-up, the chest turning with it) and flings it backhand out to his right and up, into the rain:
# RELEASE_K, the fingers opening as the arm whips out (the game lets the blade go there, spinning); the arm follows
# through out and down, and he settles into the bare-handed guard (c4.GUARD, as katana_discard).
DIS_N, RELEASE_K = 30, 18


def _discard_big():
    import v4_katana as K
    KG = K.KG
    G0 = c4.GUARD
    arm_up = dict(uaR=72.0, faR=152.0, haR=176.0, yw_uaR=18.0, yw_faR=26.0, twR=0.0, fiR=165.0)
    keys = [
        (0, KG, "lin"),
        (5, P(KG, hL=None, hR=None, uaL=24, faL=70, haL=60, fiL=50, tw_chest=0, head=176, neck=168, tw_head=-6, **arm_up), "smooth"),
        (9, P(KG, hL=None, hR=None, uaL=22, faL=66, haL=58, fiL=50, tw_chest=2, head=170, neck=166, tw_head=-10,
              **dict(arm_up, twR=-70.0, haR=168.0)), "smooth"),                                              # turned: the flat to him
        (13, P(KG, hL=None, hR=None, uaL=22, faL=64, haL=56, fiL=50, tw_chest=4, head=171, neck=166, tw_head=-8,
               **dict(arm_up, twR=30.0, haR=186.0)), "smooth"),                                              # and back: the edge
        (15, P(KG, hx=-0.03, hR=None, hL=None, tw_hips=10, tw_spine=18, tw_spine_mid=24, tw_chest=32, head=174, neck=168, tw_head=-30,
               uaL=30, faL=80, haL=70, fiL=60, uaR=66.0, faR=150.0, haR=138.0, yw_uaR=70.0, yw_faR=112.0, twR=40.0, fiR=170.0,
               fR=(FRK[0], 20)), "smooth"),                                                                      # carried across: wound up
        (RELEASE_K, P(KG, hx=0.02, hR=None, hL=None, tw_hips=-14, tw_spine=-22, tw_spine_mid=-28, tw_chest=-34, head=174, neck=168,
                      tw_head=-40, uaL=34, faL=90, haL=86, fiL=60, uaR=128.0, faR=132.0, haR=118.0, yw_uaR=-74.0, yw_faR=-82.0,
                      twR=-20.0, fiR=60.0, fR=(FRK[0], 40)), "in"),                                          # RELEASE: flung out to his right
        (21, P(KG, hx=0.03, hR=None, hL=None, tw_hips=-20, tw_spine=-28, tw_spine_mid=-34, tw_chest=-40, head=175, neck=168,
               tw_head=-36, uaL=36, faL=96, fiL=80, uaR=70.0, faR=74.0, haR=60.0, yw_uaR=-96.0, yw_faR=-96.0, twR=-30.0,
               fiR=40.0, fR=(FRK[0], 40)), "out"),                                                           # the follow-through
        (25, P(G0, tw_chest=-14, tw_head=-12, uaR=30, faR=120, haR=126, yw_uaR=-20.0, yw_faR=-20.0, fiR=120), "smooth"),
        (DIS_N, G0, "smooth"),                                                                               # the fists up
    ]
    spec = c4.clip(DIS_N, keys, striker="R")
    return [wrap(W.toe_guard(W.step_guard(E.final(p)))) for p in vp.frames(spec)]


FRK = (-0.14, 34)                          # (katana_guard's rear foot)
CLIPS["katana_discard_big"] = make(DIS_N, _discard_big(), "looked at, turned over, and flung backhand away into the rain (released f18); "
                                                          "the fists come up", hit=RELEASE_K, prop=("sword", 0, RELEASE_K),
                                   view=(0.2, 0.8, 2.4))


# ================================================================ the report
def _v(v):
    return "(" + ", ".join(f"{x:+.3f}" for x in v) + ")"


def baked_joint(p, name):
    return E.bones_world(p)[1][name]


def baked_dir(p, s="R"):
    return E.bones_world(p)[0]["hand." + s] @ Vector((0, 0, -1))


def report(only=None):
    """Per clip: its length, endShift and the floor under it (the lowest point of the body; the clips off the roof say
    so); then the numbers the game places things by (every one measured on the finished frames)."""
    air = {"vs_hang_one", "vs_let_go", "hero_edge_reach"}
    for name, spec in CLIPS.items():
        if only and name not in only:
            continue
        fr = spec["baked"]
        lows = [W.floor_low(p) for p in fr]
        lo = min((min(r.values()), f, min(r, key=r.get)) for f, r in enumerate(lows))
        print(f"{name:18s} {spec['frames']:3d}f  endShift {fr[-1]['hx'] if spec.get('shift') else 0.0:+.3f}  "
              + ("(off the roof: no floor)" if name in air else f"floor: lowest {lo[0] * 1000:+.1f} mm @f{lo[1]} ({lo[2]})"))
    C = CLIPS
    g = C["race_dive_grab"]["baked"]
    print(f"\nrace_rise: ends on the run's frame 0 moved by endShift {C['race_rise']['baked'][-1]['hx']:+.3f}")
    print(f"race_dive_grab: GRAB f{GRAB}: hand.R (wrist) {_v(baked_joint(g[GRAB], 'hand.R'))}, fingertips' base "
          f"{_v(baked_joint(g[GRAB], 'fingers.R'))}; endShift {g[-1]['hx']:+.3f}; at f{DV_N} hand.R "
          f"{_v(baked_joint(g[DV_N], 'hand.R'))} (from the end hips: {_v(baked_joint(g[DV_N], 'hand.R') - Vector((g[DV_N]['hx'], 0, 0)))})")
    a = C["race_kneel_aim"]["baked"][0]
    mz = baked_joint(a, "hand.R") + baked_dir(a) * 0.16
    print(f"race_kneel_aim f0: hand.R {_v(baked_joint(a, 'hand.R'))}, muzzle {_v(mz)}, barrel {_v(baked_dir(a))}")
    fr = C["race_fire"]["baked"]
    print(f"race_fire: the shot f{FIRE_HIT}: muzzle {_v(baked_joint(fr[FIRE_HIT], 'hand.R') + baked_dir(fr[FIRE_HIT]) * 0.16)}, "
          f"barrel {_v(baked_dir(fr[FIRE_HIT]))}; the most kick f2: barrel {_v(baked_dir(fr[2]))}")
    m = C["race_dive_miss"]["baked"]
    print(f"race_dive_miss (his frame): the slap f{SLAP}: hand.R {_v(baked_joint(m[SLAP], 'hand.R'))}; ends hand.R "
          f"{_v(baked_joint(m[-1], 'hand.R'))}; endShift {m[-1]['hx']:+.3f}")
    print(f"race_dodge: endShift {C['race_dodge']['baked'][-1]['hx']:+.3f} (a forward roll along +x)")
    h = C["vs_shoulder_hit"]["baked"]
    print(f"vs_shoulder_hit (his frame): the lip {EDGE:+.2f} behind his start; endShift {h[-1]['hx']:+.3f}; left wrist at the end "
          f"{_v(baked_joint(h[-1], 'hand.L'))}")
    H, V = C["hero_edge_reach"]["baked"], C["vs_hang_one"]["baked"]
    print(f"the lip pair (the hero's frame: the lip along y at x 0, its top z 0): the hero's root x 0; Voss's root at "
          f"({LIP_D:+.3f}, {LIP_Y:+.3f}, {LIP_Z:+.3f}) facing -x, scale {S_V}")
    for f in (0, HANG_C, (HANG_C + HANG_SLIP) // 2, HANG_SLIP, HANG_N):
        gh = W.gap(W.shapes(H[f], bones=("hand.R", "fingers.R")), shapes_v(V[f], bones=("hand.R", "fingers.R")))[0]
        gb = W.gap(W.shapes(H[f]), shapes_v(V[f]))
        print(f"   f{f:2d}: the hands {gh * 1000:+6.1f} mm apart; the hero's right wrist {_v(baked_joint(H[f], 'hand.R'))}; "
              f"bodies' nearest {gb[0] * 1000:+.1f} mm ({gb[1]}/{gb[2]}); into the stone: hero {into_stone(W.shapes(H[f])) * 1000:+.1f} mm, "
              f"Voss {into_stone(shapes_v(V[f])) * 1000:+.1f} mm")
    lg = C["vs_let_go"]["baked"]
    print(f"vs_let_go (his frame, root as vs_hang_one): released f{RELEASE}; hips z f20 {lg[20]['hz']:+.2f}, f30 {lg[30]['hz']:+.2f}, "
          f"f40 {lg[40]['hz']:+.2f} (x {lg[40]['hx']:+.2f})")
    B, BV = C["katana_bind"]["baked"], C["katana_bind_v"]["baked"]
    gaps = [box_gap(blade_box(B[f], baked=True), blade_box(BV[f], BIND_D, -1, S_V, baked=True)) for f in range(0, BIND_N + 1, 5)]
    bh, bv = blade_box(B[0], baked=True), blade_box(BV[0], BIND_D, -1, S_V, baked=True)
    ah, av = bh[1][0], bv[1][0]                    # the crossing: where the blades' centre lines meet (side view)
    den = ah.x * av.z - ah.z * av.x
    t = ((bv[0].x - bh[0].x) * av.z - (bv[0].z - bh[0].z) * av.x) / den
    X = bh[0] + ah * t
    print(f"katana_bind / _v: Voss's root {BIND_D:+.3f} from the hero's (facing -x, x{S_V}); the blades cross at {_v(X)} "
          f"({(X - baked_joint(B[0], 'hand.R')).length:.2f} m up the hero's blade from his wrist); blade to blade "
          f"{min(gaps) * 1000:+.1f}..{max(gaps) * 1000:+.1f} mm through the loop; the bodies' nearest "
          f"{min(W.pair_gap(B[f], BV[f], BIND_D, S_V)[0] for f in range(0, BIND_N + 1, 10)) * 1000:+.0f} mm")
    k = C["katana_discard_big"]["baked"]
    vel = (baked_joint(k[RELEASE_K], "hand.R") - baked_joint(k[RELEASE_K - 1], "hand.R")) * 30.0
    print(f"katana_discard_big: release f{RELEASE_K}: hand.R {_v(baked_joint(k[RELEASE_K], 'hand.R'))}, velocity {_v(vel)} m/s "
          f"(direction {_v(vel.normalized())}, {vel.length:.1f} m/s); the blade along {_v(baked_dir(k[RELEASE_K]))}")
