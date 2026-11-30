"""The bosses' finishers, for the V4 body: one paired cinematic each (the hero's clip and the boss's), played when
the boss's health runs out ("END IT"); the game hands the boss on to his own ending at the launching blow.

    python3 tools/blender/v4_finishers.py --check   [--only=fin_foreman]    contacts, gaps and the floor, frame by frame
    python3 tools/blender/v4_finishers.py --preview [--only=fin_foreman]    docs/previews/v4/<name>.png (both men, side on)

Each pair is FINISHERS[name] = Pair(victim clip, his scale, the root distance at frame 0). The boss's clip is made
in his own frame (he faces +x, the hero in front of him) at the unit size; the game plays it on his scaled body, so
every contact is designed and checked with him placed as the game places him: his root `dist` in front of the
hero's, facing him, scaled (Place). Both clips go in StickmanV4_story.fbx (build_stickman_v4.clip_files).

  fin_foreman   the Foreman (a Brute, 1.45): he gathers himself for one last haymaker; the hero slips inside it and
                traps the wrist; a stomp to the side of the lead knee drops the giant onto the other knee; the
                plum on the back of his head and two rising knees to the face; let go, a step back, and a spinning
                back kick into his chest as he rises: off his feet, into the knockdown (the game flies him from
                there). The hero comes round and settles, still, watching.
  fin_driver    the Driver (1.12): his last overhand right misses over the ducking hero and spins him round, his back
                to the hero; the rear waist lock; the release German suplex, back over the hero's head onto his neck
                on the asphalt; the hero rolls on through and comes up spinning, down onto one knee on the Driver's
                thigh as the Driver props himself on his elbows, a fist in his collar, the other cocked.
                Both men end turned round from their clips' roots: the hand-over (to lie_up and fin_driver_hold, the
                loop of the hero's last pose) moves each root by its endShift and turns it to face the way the body
                does (turn180), and then it is exact."""
import math

try:
    from mathutils import Vector
except ImportError:                     # run as a script: the bpy module brings mathutils with it
    import bpy  # noqa: F401
    from mathutils import Vector

import build_stickman as bs
import v4_pose as vp
from v4_pose import P

if __name__ == "__main__":
    import sys
    import v4_clips  # noqa: F401  (every clip module, the way the build loads them)
    import v4_finishers as F
    only = None
    for a in sys.argv:
        if a.startswith("--only="):
            only = set(a.split("=", 1)[1].split(","))
    for name in F.FINISHERS:
        if only and name not in only:
            continue
        if "--preview" in sys.argv:
            F.preview(name)
        else:
            F.check(name)
    sys.exit(0)

import v4_escape as E                   # the body's shapes, the floor helpers, the limb IK
import v4_clips as c4                   # GUARD, idle, hit_front, lie_up (loaded before this module)
import v4_rig as r4

CLEAR = E.CLEAR
FPS = 30


# ================================================================ shared: a man placed as the game places him
class Place:
    """A body's root `at` along the hero's x, facing `face` (+1 the hero's way, -1 towards him), scaled `scale`."""

    def __init__(self, at=0.0, face=1, scale=1.0):
        self.at, self.face, self.scale = at, face, scale

    def world(self, v):
        v = Vector(v)
        return Vector((self.at + self.face * self.scale * v.x, self.face * self.scale * v.y, self.scale * v.z))

    def local(self, w):
        w = Vector(w)
        return Vector(((w.x - self.at) / (self.face * self.scale), w.y / (self.face * self.scale), w.z / self.scale))


HERO = Place()


def joints(p, pl=HERO):
    """Every bone's head in the world, as the engine will bake the (final) pose p, placed."""
    q, heads = E.bones_world(p)
    return {n: pl.world(h) for n, h in heads.items()}


def head_centre(p, pl=HERO):
    return pl.world(E.head_centre(p))


def balls(p, pl=HERO, step=0.015):
    """bone -> [(centre, radius)]: the body's shapes as spheres (ellipsoids by their least radius, capsules sampled),
    placed and scaled: for the gaps between two men."""
    q, heads = E.bones_world(p)
    out = {}
    for n, prims in E.PRIMS.items():
        L = []
        rh = E.REST_HEAD[n]
        for pr in prims:
            if pr[0] == "e":
                L.append((pl.world(heads[n] + q[n] @ (pr[1] - rh)), min(pr[2]) * pl.scale))
            else:
                _k, h, t, r, _ch, _ct = pr
                H, T = heads[n] + q[n] @ (h - rh), heads[n] + q[n] @ (t - rh)
                k = max(1, int((T - H).length * pl.scale / step))
                for i in range(k + 1):
                    L.append((pl.world(H + (T - H) * (i / k)), r * pl.scale))
        out[n] = L
    return out


def gap(ba, bones_a, bb, bones_b):
    """The least distance between two sets of a body's shapes (m; < 0: one goes into the other by that much), and the
    pair of bones where."""
    best = (9.0, None, None)
    for na in bones_a:
        for ca, ra in ba[na]:
            for nb in bones_b:
                for cb, rb in bb[nb]:
                    d = (ca - cb).length - ra - rb
                    if d < best[0]:
                        best = (d, na, nb)
    return best


def floor_low(p, pl=HERO):
    """The lowest point of the body over the floor, scaled; and of the trunk, arms and knees alone (not the feet)."""
    lb = E.lows(p)
    feet = min(z for b, (z, _x) in lb.items() if b.startswith(("foot", "toes", "shin")))
    body = min(z for b, (z, _x) in lb.items() if not b.startswith(("foot", "toes", "shin")))
    return body * pl.scale, feet * pl.scale


class Pair:
    """A finisher: the hero's clip `name`, the boss's `victim`, the boss's scale and his root's distance at frame 0;
    `contacts`: [(label, frames, hero bones, his bones)] to measure; `hits`: {frame: what}. `view`: the preview's
    framing (centre x, centre z, width; default: between them); `after`: what he plays once his clip is over (a
    shorter clip than the hero's); `hold`: (the hero's loop, his loop, contacts) played on after the pair, from both
    clips' last frames, checked frame by frame too."""

    def __init__(self, name, victim, scale, dist, contacts, hits, view=None, after="", hold=None):
        self.name, self.victim, self.scale, self.dist = name, victim, scale, dist
        self.contacts, self.hits = contacts, hits
        self.view, self.after, self.hold = view, after, hold

    def place(self):
        return Place(self.dist, -1, self.scale)


FINISHERS = {}
CLIPS = {}


def clip(frames, keys, hit=None, note="", shift=False, loop=False):
    """A finisher's clip: keyed poses, the engine's lag layers off (the contacts are designed frame by frame).
    shift: the JSON's endShift is where the hips end (his root moves there for what follows)."""
    return dict(frames=frames, keys=keys, hit=hit, load=None, loop=loop, aim=None, reach=None, react=None, note=note,
                striker=None, shift=shift, breath=False, breaths=2, lag=False)


TORSO = ("hips", "spine", "spine_mid", "chest", "neck", "head")


def turn180(p, deg=180.0):
    """The pose turned half round about the vertical through its root, exactly: every bone's world turn is the pose's
    turned by 180 degrees, every point mirrored through the root (x and y). Made facing +x, it is the same body facing
    -x: for a man whose clip's root faces one way while his body ends up facing the other (taken round behind, thrown
    over). The trunk's side-plane angles mirror (a -> 360 - a), every twist and yaw gains `deg` (180 or -180: the
    same pose, which way round the keys before it turn him), the hips' x changes sign; feet and fists are solved
    first, then kept as angles."""
    k = E.out_key(E.final(p), 0, False)
    for s in ("L", "R"):
        k.pop("f" + s, None)
    for b in TORSO:
        k[b] = 360.0 - k.get(b, 180.0)
        k["tw_" + b] = k.get("tw_" + b, 0.0) + deg
    for s in ("L", "R"):
        for c in ("yw_ua", "yw_fa", "yw_th", "yw_sh", "yw_ft"):
            k[c + s] = k.get(c + s, 0.0) + deg
    k["hx"] = -k.get("hx", 0.0)
    return k


def check(name):
    """Frame by frame: each designed contact's gap, the worst overlap between the two men elsewhere, the floor."""
    pr = FINISHERS[name]
    pl = pr.place()
    H, V = vp.frames(CLIPS[name]), vp.frames(CLIPS[pr.victim])
    allb = list(E.PRIMS)
    print(f"{name}: {len(H) - 1} frames (his clip {len(V) - 1}), his root {pr.dist} m in front at frame 0, his scale {pr.scale}")
    lo = (min((floor_low(p)[0], f) for f, p in enumerate(H)), min((floor_low(p)[1], f) for f, p in enumerate(H)),
          min((floor_low(p, pl)[0], f) for f, p in enumerate(V)), min((floor_low(p, pl)[1], f) for f, p in enumerate(V)))
    print(f"  floor: hero body {lo[0][0]:+.4f}@{lo[0][1]} feet {lo[1][0]:+.4f}@{lo[1][1]};  him body {lo[2][0]:+.4f}@{lo[2][1]} "
          f"feet {lo[3][0]:+.4f}@{lo[3][1]}")
    for f in range(len(H)):
        v = V[min(f, len(V) - 1)]
        bh, bv = balls(H[f]), balls(v, pl)
        w = gap(bh, allb, bv, allb)
        line = f"  f{f:<2d} closest {w[0]:+.3f} {w[1]}->{w[2]}"
        for label, frames, hb, vb in pr.contacts:
            if f in frames:
                g = gap(bh, hb, bv, vb)
                line += f"   {label} {g[0]:+.3f} ({g[1]}->{g[2]})"
        if f in pr.hits:
            line += f"   <- {pr.hits[f]}  (floor: hero {floor_low(H[f])[0]:+.3f}, him {floor_low(v, pl)[0]:+.3f})"
        print(line)
    if pr.hold:
        hold_check(pr, H[-1], V[-1])


def hold_check(pr, h_last, v_last):
    """The loops played on after the pair: each from the last frames (the roots moved to where the hips ended and
    turned as `places` say), every frame: the contacts, the worst overlap, the floor; and how far frame 0 of each is
    from the pair's last frame (it should be nothing)."""
    hname, vname, contacts, hpl, vpl = pr.hold
    H, V = vp.frames(CLIPS[hname]), vp.frames(CLIPS.get(vname) or c4.CLIPS[vname])
    pl = pr.place()
    hand_over = (max((a - b).length for a, b in zip(joints(H[0], hpl).values(), joints(h_last).values())),
                 max((a - b).length for a, b in zip(joints(V[0], vpl).values(), joints(v_last, pl).values())))
    print(f"  {hname} ({len(H) - 1} frames, a loop) with {vname} under it: hand-over from the last frames: hero "
          f"{hand_over[0] * 1000:.2f} mm, him {hand_over[1] * 1000:.2f} mm (the most any joint moves)")
    allb = list(E.PRIMS)
    worst, seen, lo = (9.0, 0, None, None), {}, (9.0, 9.0, 9.0)
    for f in range(len(H)):
        bh, bv = balls(H[f], hpl), balls(V[f % (len(V) - 1)], vpl)
        w = gap(bh, allb, bv, allb)
        if w[0] < worst[0]:
            worst = (w[0], f, w[1], w[2])
        for label, hb, vb in contacts:
            g = gap(bh, hb, bv, vb)[0]
            a, b = seen.get(label, (9.0, -9.0))
            seen[label] = (min(a, g), max(b, g))
        fb, ff = floor_low(H[f], hpl)
        lo = (min(lo[0], fb), min(lo[1], ff), min(lo[2], floor_low(V[f % (len(V) - 1)], vpl)[0]))
    print(f"    closest {worst[0]:+.3f} at f{worst[1]} ({worst[2]}->{worst[3]});  floor: hero body {lo[0]:+.4f} feet {lo[1]:+.4f}, "
          f"him body {lo[2]:+.4f}")
    for label, (a, b) in seen.items():
        print(f"    {label}: {a:+.3f} .. {b:+.3f}")


def preview(name, every=2):
    """docs/previews/v4/<name>.png: both men side on (the boss scaled and placed as the game has him), every Nth frame
    and every hit, the floor drawn."""
    import os
    import bpy
    import v4_rig as r4
    from PIL import Image, ImageDraw, ImageFont
    pr = FINISHERS[name]
    bs.reset_scene()
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "MATERIAL"
    W, Hh = 300, 300
    sc.render.resolution_x, sc.render.resolution_y = W, Hh
    sc.view_settings.view_transform = "Standard"
    wd = bpy.data.worlds.new("w")
    sc.world = wd
    wd.color = (0.92, 0.92, 0.9)
    hero = r4.build_armature("Hero")
    r4.build_mesh(hero, 0.02, 0.2, name="HeroBody")
    man = r4.build_armature("Boss")
    r4.build_mesh(man, 0.42, 0.58, name="BossBody")
    man.location = (pr.dist, 0, 0)
    man.rotation_euler = (0, 0, math.pi)
    man.scale = (pr.scale,) * 3
    cd = bpy.data.cameras.new("c")
    cam = bpy.data.objects.new("c", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    cd.type = "ORTHO"
    cx, cz, width = pr.view or (pr.dist * 0.5, 1.05, 3.0)
    cd.ortho_scale = width
    cam.location = (cx, -8, cz)
    cam.rotation_euler = (math.radians(90), 0, 0)
    H, V = vp.frames(CLIPS[name]), vp.frames(CLIPS[pr.victim])
    font = os.path.join(bs.ROOT, "Assets", "Resources", "Fonts", "BarlowCondensed-SemiBold.ttf")
    f1, f2 = ImageFont.truetype(font, 15), ImageFont.truetype(font, 20)
    out = os.path.join(bs.ROOT, "docs", "previews", "v4")
    os.makedirs(out, exist_ok=True)
    tmp = os.path.join(out, "_t.png")
    tiles = []
    for f in sorted(set(range(0, len(H), every)) | set(pr.hits) | {len(H) - 1}):
        vp.apply(hero, H[f])
        vp.apply(man, V[min(f, len(V) - 1)])
        bpy.context.view_layer.update()
        sc.render.filepath = tmp
        bpy.ops.render.render(write_still=True)
        img = Image.open(tmp).convert("RGB").copy()
        d = ImageDraw.Draw(img, "RGBA")
        y0 = Hh / 2 + cam.location.z * (W / cd.ortho_scale)
        d.rectangle((0, y0, W, Hh), fill=(60, 110, 200, 70))
        d.line((0, y0, W, y0), fill=(20, 60, 160, 255))
        hit = pr.hits.get(f)
        d.text((5, 3), f"f{f}" + (f"  {hit}" if hit else "") + (f"  (his clip over: {pr.after})" if f >= len(V) else ""),
               fill=(200, 20, 20) if hit else (40, 40, 40), font=f1)
        tiles.append(img)
    os.remove(tmp)
    per = 8
    rows = [tiles[i:i + per] for i in range(0, len(tiles), per)]
    sheet = Image.new("RGB", (W * per, 30 + Hh * len(rows)), (24, 24, 24))
    ImageDraw.Draw(sheet).text((8, 4), f"{name} + {pr.victim} (x{pr.scale}, {pr.dist} m)  ·  {CLIPS[name]['note']}", fill=(255, 210, 0), font=f2)
    for r, row in enumerate(rows):
        for i, t in enumerate(row):
            sheet.paste(t, (i * W, 30 + r * Hh))
    path = os.path.join(out, name + ".png")
    sheet.save(path)
    print("preview", path)


# ================================================================ THE FOREMAN (a Brute: 1.45)
# The hero at 0 facing +x; the Foreman's root FORE_D in front, facing him, 1.45 times the size: his clip is in his own
# frame (FP). Each contact is a point on one body that the other's limb is solved to (IK) at the key; the frames
# around each blow repeat its key (the game's hit-stop). His head is 0.6 m across: the plum takes it by the sides.
FORE_S, FORE_D = 1.45, 1.35
FP = Place(FORE_D, -1, FORE_S)
IDLE0 = vp.frames(c4.CLIPS["idle"])[0]
REC = vp.frames(c4.CLIPS["hit_front"])[-1]
GL, GR = c4.GUARD["fL"], c4.GUARD["fR"]
FORE_HITS = {16: "A: the wrist trapped", 24: "B: the stomp", 38: "C1: the knee", 47: "C2: the knee, bigger", 63: "D: the back kick (LAUNCH)"}
FORE_N, FORE_VN = 84, 67


def _fw(p):
    """His (final) pose's joints and head centre in the world."""
    p = E.final(p)
    return joints(p, FP), head_centre(p, FP)


def _turned(p, deg):
    """A pose turned deg about the vertical (every twist and yaw), the numbers kept continuous for the keys."""
    p = dict(p)
    for k in ("tw_hips", "tw_spine", "tw_spine_mid", "tw_chest", "tw_neck", "tw_head", "yw_uaL", "yw_faL", "yw_uaR", "yw_faR",
              "yw_thL", "yw_shL", "yw_thR", "yw_shR", "yw_ftL", "yw_ftR"):
        p[k] = p.get(k, 0.0) + deg
    return p


def _fore():
    """Both clips' keys: (the Foreman's, the hero's)."""
    G = c4.GUARD
    V, Hk = {}, {}
    # ---- the Foreman: up off the blow, gathering himself; the right drawn back high; over the top with it
    V[0] = P(REC)
    V[6] = P(G, hx=-0.03, hz=0.65, spine=182, spine_mid=184, chest=186, neck=176, head=176, tw_hips=-14, tw_chest=-24,
             uaR=150, faR=222, haR=228, yw_uaR=-14, clR=(-10, 20), uaL=60, faL=120, fL=(GL[0], 0), fR=(GR[0], 20))
    V[10] = P(V[6], hx=-0.05, chest=188, uaR=162, faR=232, haR=236)
    V[12] = P(V[10], fL=(GL[0] + 0.06, 0.12, 0))                                                  # the lead foot lifts to step in
    V[14] = P(G, hx=0.08, hz=0.62, spine=168, spine_mid=160, chest=152, neck=154, head=162, tw_hips=24, tw_chest=36,
              uaR=126, faR=150, haR=150, yw_uaR=-10, clR=(30, 14), uaL=16, faL=30, fL=(0.4, 0), fR=(GR[0], 60))
    # the trap: his fist past the hero's head, the wrist where the hero's hands close on it (TRAP, the world)
    TRAP = Vector((0.44, 0.3, 1.24))
    V[16] = E.arm_ik(P(V[14], hx=0.1, chest=148, tw_chest=40), "R", FP.local(TRAP), Vector((0.0, -0.4, 1.0)))
    V[16]["fiR"] = 165
    for f in (17, 19, 21, 22):
        V[f] = dict(V[16])                                                                       # held there (the hit-stop; then the stomp coming)
    V[24] = P(V[22], hz=0.61, head=168)                                                          # B: the stomp lands on his lead knee
    V[25] = dict(V[24])
    V[26] = dict(V[24])
    V[28] = P(G, hx=0.04, hz=0.5, spine=160, spine_mid=150, chest=140, neck=138, head=146, uaL=30, faL=60, uaR=40, faR=80, fiL=60, fiR=60,
              thL=40, shL=-20, fpL=10, tpL=0, fR=(GR[0], 50))                                            # the knee goes, he drops
    def kn(trunk, **kw):
        """On the right knee (its ball planted where it stood, the heel up: toes tucked), the stomped lead leg bent
        in front: the hips' height sets the knee on the floor (3 mm, at his size)."""
        return E.solve_knee_height(E.kneel_pose(hx=0.04, lead=0.4, back=GR[0], heel=75.0, trunk=trunk, **kw), "R", target=CLEAR / FORE_S)
    arms = dict(uaL=16, faL=30, uaR=18, faR=32, fiL=60, fiR=60)
    V[31] = kn(dict(hips=172, spine=150, spine_mid=138, chest=126, neck=120, head=126), uaL=20, faL=40, uaR=24, faR=44, fiL=60, fiR=60)   # on the other knee
    BENT = dict(hips=168, spine=140, spine_mid=126, chest=112, neck=104, head=110)
    V[34] = kn(BENT, **arms)                                                                    # his head dragged down
    V[36] = kn(dict(BENT, chest=108, neck=100, head=106), **arms)
    V[38] = kn(dict(BENT, chest=106, neck=98, head=104), **arms)                                # C1
    V[39] = dict(V[38])
    V[41] = kn(dict(hips=172, spine=150, spine_mid=140, chest=130, neck=136, head=158), uaL=30, faL=60, uaR=26, faR=56, fiL=40, fiR=40)   # snapped back
    V[44] = kn(dict(BENT, chest=110, neck=102, head=108), **arms)
    V[47] = kn(dict(BENT, chest=104, neck=96, head=100), **arms)                                 # C2
    V[49] = dict(V[47])
    V[51] = kn(dict(hips=174, spine=160, spine_mid=154, chest=146, neck=152, head=172), uaL=40, faL=70, uaR=36, faR=66, fiL=30, fiR=30)   # snapped back, harder
    V[55] = P(kn(dict(hips=172, spine=156, spine_mid=148, chest=140, neck=140, head=150), uaL=12, faL=24, uaR=10, faR=22), hz=None)
    V[55] = E.solve_knee_height(P(V[55], hz=0.5), "R", target=CLEAR / FORE_S)
    V[55]["hz"] += 0.03                                                                         # the knee coming up off the floor
    V[59] = P(G, hx=0.06, hz=0.52, spine=156, spine_mid=146, chest=138, neck=140, head=152, uaL=8, faL=18, uaR=6, faR=16,
              fL=(0.4, 0), fR=(GR[0], 50))                                                         # rising
    V[63] = P(G, hx=0.08, hz=0.53, spine=168, spine_mid=164, chest=160, neck=162, head=170, uaL=8, faL=18, uaR=6, faR=16,
              fL=(0.4, 0), fR=(GR[0], 40))                                                         # D: the heel in his chest as he rises
    V[64] = P(V[63], hx=-0.04, chest=170, neck=176, head=190, spine=172)
    V[FORE_VN] = P(G, hx=-0.02, hz=0.67, hips=184, spine=186, spine_mid=187, chest=188, neck=184, head=192, tw_hips=0, tw_chest=0,
                   uaL=0, faL=21, uaR=-9, faR=20, haL=21, haR=20, fiL=40, fiR=40, clL=(0, 0), clR=(0, 0),
                   thL=35, shL=0, thR=22, shR=-4, fpL=-8, fpR=-6, tpL=-12, tpR=-10)                                 # off his feet: knockdown's sixth frame
    # ---- the hero
    Hk[0] = P(IDLE0)
    Hk[6] = P(IDLE0, hz=0.63, head=168)
    Hk[10] = P(IDLE0, hz=0.62, head=166)
    Hk[12] = P(IDLE0, hx=0.08, hz=0.6, fL=(0.36, 0.12, 0), chest=160, head=164)                  # slipping in
    Hk[14] = P(G, hx=0.2, hz=0.57, spine=164, spine_mid=156, chest=150, neck=150, head=160, tw_chest=18,
               fL=(0.5, 0), fR=(GR[0] + 0.08, 0.11, 20), uaL=70, faL=140, uaR=40, faR=150)
    return V, Hk, TRAP


def _fore_hero_contacts(V, Hk, TRAP):
    """The hero's contact keys, solved onto the Foreman's keys at the same frames."""
    G = c4.GUARD
    # A: the trap: the left hand round his wrist, the right on his forearm; inside the haymaker, ducked
    vj, vh = _fw(V[16])
    base = P(G, hx=0.24, hz=0.58, spine=168, spine_mid=162, chest=158, neck=152, head=160, tw_chest=22, tw_head=-10,
             fL=(0.5, 0), fR=(GR[0] + 0.14, 30))
    wr = vj["hand.R"]
    el = vj["forearm.R"]
    h = E.arm_ik(base, "L", wr + Vector((-0.06, -0.09, -0.03)), Vector((0.0, 0.6, -1.0)))
    h = E.arm_ik(h, "R", el.lerp(wr, 0.45) + Vector((-0.06, -0.11, -0.08)), Vector((0.0, -1.0, -1.0)))
    h["fiL"], h["fiR"] = 120, 110
    h["haL"], h["haR"] = h["faL"] + 20, h["faR"] + 20
    for f in (16, 17, 19):
        Hk[f] = dict(h)
    # B: the stomp: the right sole to the inside of his lead knee
    vj, vh = _fw(V[24])
    knee = vj["shin.L"]
    st = P(h, hx=0.22, hz=0.6, spine=178, chest=176, head=166, fL=(0.5, 0))
    for k in ("thR", "shR", "fR"):
        st.pop(k, None)
    Hk[21] = P(st, thR=70, shR=-40, fpR=20)                                                  # the knee up, still holding him
    ank = knee + Vector((-0.255, 0.02, 0.0))
    stomp = E.leg_ik(st, "R", ank, Vector((1.0, 0.0, 0.6)))
    stomp["fpR"], stomp["tpR"] = -30, -30
    for f in (24, 25):
        Hk[f] = dict(stomp)
    # down off him, back to give him room to fall: the hands let go
    Hk[26] = P(G, hx=0.2, hz=0.6, fL=(0.5, 0), fR=(0.3, 0.2, 10), uaL=50, faL=130, uaR=40, faR=140)
    Hk[28] = P(G, hx=0.1, hz=0.62, fL=(0.36, 0.12, 0), fR=(GR[0] + 0.1, 30))
    Hk[31] = P(G, hx=0.06, hz=0.63, fL=(0.3, 0), fR=(GR[0] + 0.1, 30), uaL=26, faL=172, haL=176, uaR=22, faR=172, haR=176)
    # C: the plum (his head by the sides, high), two rising knees to the face
    def plum(vkey, lean=0.0, extra=None):
        vj, vh = _fw(vkey)
        r = 0.21 * FORE_S
        base = P(G, hx=0.08, hz=0.64, spine=176 + lean, spine_mid=178 + lean, chest=180 + lean, neck=170, head=164,
                 fL=(0.3, 0), fR=(GR[0] + 0.1, 30), fiL=150, fiR=150)
        if extra:
            base = P(base, **extra)
        hs = {}
        for s, side in (("L", 1), ("R", -1)):
            pt = vh + Vector((-0.18, side * 0.72, 0.62)).normalized() * (r + 0.05)
            base = E.arm_ik(base, s, pt, Vector((0.0, side * 1.0, -0.6)))
            base["ha" + s] = base["fa" + s] - 25
            hs[s] = pt
        return base, vh
    Hk[34], _vh = plum(V[34])
    up = P(Hk[34])
    for s_ in ("L", "R"):
        vj_, vh_ = _fw(V[31])
        up = E.arm_ik(up, s_, vh_ + Vector((-0.05, (1 if s_ == "L" else -1) * 0.34, 0.42)), Vector((0.0, 1.0 if s_ == "L" else -1.0, -0.6)))
    Hk[32] = up                                                                                # the hands up over his head, then onto it
    Hk[36], _vh = plum(V[36], extra=dict(thR=40, shR=-60, fpR=30))
    for f, vf, big in ((38, 38, False), (47, 47, True)):
        p0, vh = plum(V[vf], lean=-4 if big else -2, extra=dict(fL=(0.3, 40 if big else 24), hz=0.67 if big else 0.655))
        r = 0.21 * FORE_S
        face = vh + Vector((-0.75, 0.0, -0.66)).normalized() * (r + 0.055)
        kn = E.leg_to(p0, "R", face, face + Vector((-0.06, 0.0, -0.35)))
        kn["fpR"], kn["tpR"] = 40, 40
        Hk[f] = kn
    Hk[39] = dict(Hk[38])
    Hk[41], _vh = plum(V[41], extra=dict(thR=30, shR=-50, fpR=30))
    Hk[44], _vh = plum(V[44], extra=dict(thR=50, shR=-70, fpR=30, fL=(0.3, 20)))
    Hk[49] = dict(Hk[47])
    Hk[51], _vh = plum(V[51])                                                                # the head snaps back out of his hands
    # let go, a step back, the spinning back kick (turning away: the back to him at 180), the heel in his chest
    Hk[53] = P(G, hx=0.04, hz=0.63, fL=(0.3, 0), fR=(GR[0] + 0.06, 0.16, 10), uaL=60, faL=140, uaR=40, faR=150)
    Hk[54] = P(G, hx=0.0, hz=0.62, fL=(0.24, 0), fR=(GR[0], 30))                               # a step back
    Hk[56] = P(G, hx=0.1, hz=0.6, fL=(0.36, 0.12, 0), fR=(GR[0], 40))
    Hk[58] = _turned(P(G, hx=0.26, hz=0.6, spine=172, chest=168, head=168, fL=(0.53, 30), fR=(GR[0], 40)), -90)   # the lead foot across, the turn
    vj, vh = _fw(V[63])
    chest = vj["chest"] + Vector((0.0, 0.0, 0.05))
    kb = _turned(P(G, hx=0.47, hz=0.62, hips=206, spine=214, spine_mid=218, chest=222, neck=212, head=200,
                   fL=(0.53, 30), uaL=40, faL=120, uaR=30, faR=110), -180)
    for k in ("thR", "shR", "fR"):
        kb.pop(k, None)
    Hk[60] = P(kb, hx=0.38, thR=-40, shR=-160, yw_thR=-180, yw_shR=-180, fpR=60)                         # the knee chambered, his back to him
    heel_to = chest + Vector((-0.155 * FORE_S - 0.03, 0.0, -0.02))
    kick = E.leg_ik(kb, "R", heel_to + Vector((-0.04, 0.0, 0.03)), Vector((0.0, 0.0, -1.0)))
    kick["fpR"], kick["tpR"] = 70, 70
    kick["yw_ftR"] = -180
    for f in (63, 64, 65):
        Hk[f] = dict(kick)
    Hk[68] = _turned(P(G, hx=0.32, hz=0.62, spine=190, chest=188, head=176, fL=(0.53, 20), fR=(0.38, 0.26, 20),
                       uaL=40, faL=120, uaR=30, faR=110), -270)                                   # coming round
    Hk[71] = _turned(P(G, hx=0.29, hz=0.61, fL=(0.53, 0), fR=(GR[0] + 0.29, 0.12, 20)), -360)
    Hk[73] = _turned(P(G, hx=0.29, hz=0.61, fL=(0.53, 0), fR=(GR[0] + 0.29, 30)), -360)             # down, facing him again
    Hk[76] = _turned(P(G, hx=0.15, hz=0.62, fL=(0.36, 0.1, 0), fR=(GR[0] + 0.29, 30), head=168), -360)   # backing off a step, watching
    Hk[79] = _turned(P(G, hx=0.04, hz=0.63, fL=(GL[0], 0), fR=(GR[0] + 0.02, 0.14, 12), head=170), -360)
    Hk[81] = _turned(P(G, hx=0.01, hz=0.635, fL=(GL[0], 0), fR=(GR[0], 38), head=171), -360)
    Hk[FORE_N] = _turned(P(IDLE0), -360)
    return Hk


ANGLES = (TORSO + tuple("tw_" + b for b in TORSO) + ("twL", "twR")
          + tuple(c + s for c in ("ua", "fa", "ha", "th", "sh", "yw_ua", "yw_fa", "yw_th", "yw_sh", "yw_ft") for s in "LR"))


def unwrapped(keys):
    """Keys whose angles go the short way round from each key to the next (a turn or a roll written as 180 or 520
    where the key before was at -170 or 160: the same pose, which the interpolation would otherwise spin the long way
    round to)."""
    out, prev = [], {}
    for f, p in keys:
        p = dict(p)
        for k in ANGLES:
            if k in p and k in prev:
                while p[k] - prev[k] > 180.0:
                    p[k] -= 360.0
                while p[k] - prev[k] < -180.0:
                    p[k] += 360.0
        prev.update({k: p[k] for k in ANGLES if k in p})
        out.append((f, p))
    return out


def shrug_kept(seq):
    """The engine lifts a collarbone for an upper arm keyed past 100 degrees (raised); an arm unwrapped to 300 (the
    same as -60: back and down) must not get it. Each key's collarbones are set so the lift is the one its arm's
    real angle (-180..180) calls for."""
    out = []
    for f, p in seq:
        p = dict(p)
        for s in ("L", "R"):
            ua = p.get("ua" + s)
            if ua is None:
                continue
            real = (ua + 180.0) % 360.0 - 180.0
            d = E.shrug(real) - E.shrug(ua)
            if abs(d) > 1e-9:
                pro, ele = p.get("cl" + s, (0.0, 0.0))
                p["cl" + s] = (pro, ele + d)
        out.append((f, p))
    return out


def _keys(d, n, unwrap=False):
    fs = sorted(d)
    assert fs[0] == 0 and fs[-1] == n, (fs[0], fs[-1], n)
    seq = [(f, d[f]) for f in fs]
    if unwrap:
        seq = shrug_kept(unwrapped(seq))
    return [(f, p, "lin" if i == 0 else "smooth") for i, (f, p) in enumerate(seq)]


V_, H_, TRAP_ = _fore()
H_ = _fore_hero_contacts(V_, H_, TRAP_)
CLIPS["fin_foreman"] = clip(FORE_N, _keys(H_, FORE_N), hit=63,
                            note="the Foreman's finisher: the haymaker trapped, the stomp, two knees in the plum, the spinning back kick")
CLIPS["fin_foreman_v"] = clip(FORE_VN, _keys(V_, FORE_VN),
                              note="the Foreman's finisher (him, x1.45): trapped, stomped to a knee, kneed twice, kicked off his feet into the knockdown")
FINISHERS["fin_foreman"] = Pair("fin_foreman", "fin_foreman_v", FORE_S, FORE_D,
                                contacts=[("TRAP L hand->wrist", range(15, 21), ("hand.L", "fingers.L"), ("hand.R", "forearm.R")),
                                          ("TRAP R hand->forearm", range(15, 21), ("hand.R", "fingers.R"), ("forearm.R",)),
                                          ("STOMP sole->knee", range(22, 27), ("foot.R", "toes.R"), ("thigh.L", "shin.L")),
                                          ("PLUM L", range(33, 51), ("hand.L", "fingers.L"), ("head",)),
                                          ("PLUM R", range(33, 51), ("hand.R", "fingers.R"), ("head",)),
                                          ("KNEE->face", (37, 38, 39, 40, 46, 47, 48, 49), ("thigh.R", "shin.R"), ("head",)),
                                          ("HEEL->chest", range(61, 67), ("foot.R", "toes.R"), ("chest", "spine_mid", "spine"))],
                                hits=FORE_HITS, after="knockdown")


# ================================================================ THE DRIVER (a man's size, a boxer: 1.12)
# The hero at 0 facing +x; the Driver's root DRV_D in front, facing him (DP), 1.12 times the size. His miss spins him
# round, his back to the hero: from then on his body faces +x while his clip's root still faces the hero, so those
# poses are made facing +x in DN (his root's place, facing the hero's way) and turned (turn180). He's thrown back over
# the hero's head and lands beyond, his head away from where the hero started: he ends on lie_up's first frame as
# it is with his root facing +x. The hero comes round to face him (HN: facing -x) and ends kneeling over his thighs,
# a fist in his collar: fin_driver_hold carries that on, breathing, the fist following his chest as lie_up heaves.
DRV_S, DRV_D = 1.12, 1.2
DP = Place(DRV_D, -1, DRV_S)
DN = Place(DRV_D, 1, DRV_S)
HN = Place(0.0, -1, 1.0)
DRV_N, HOLD_N = 76, 80
DRV_HITS = {12: "A: the duck", 22: "B: the waist lock", 39: "C: the slam", 62: "D: the collar"}
LIE_UP = vp.frames(c4.CLIPS["lie_up"])
FOOT_DX = r4.FOOT_LEN * math.cos(vp.BASE)                    # a flat foot: the ankle this far behind the ball


def _dw(p, pl):
    """A pose's joints and head centre in the world, placed."""
    p = E.final(p)
    return joints(p, pl), head_centre(p, pl)


def _foot_at(p, pl, s, ball, yaw, pitch=0.0, pole=None):
    """A leg of a body placed by `pl` (and turned `yaw` degrees in its own frame) planted with the ball of the foot
    at a world point, flat (or the heel up by pitch), the knee towards `pole` (its own frame; default: where the
    body faces)."""
    b = pl.local(ball)
    th = math.radians(yaw)
    fwd = Vector((math.cos(th), math.sin(th), 0.0))
    sp = vp.BASE + math.radians(pitch)
    ankle = b - fwd * (r4.FOOT_LEN * math.cos(sp))
    ankle.z = r4.BALL_Z + r4.FOOT_LEN * math.sin(sp)
    q = dict(p)
    for k in ("f" + s, "th" + s, "sh" + s, "_fp" + s, "_tp" + s):
        q.pop(k, None)
    q = E.leg_ik(q, s, ankle, pole if pole is not None else fwd + Vector((0, 0, 0.2)))
    q["fp" + s], q["tp" + s], q["yw_ft" + s] = pitch, 0.0, yaw
    return q


def _foot_air(p, pl, s, ankle, yaw, pitch=20.0, pole=None):
    """A leg in the air: the ankle at a world point."""
    a = pl.local(ankle)
    th = math.radians(yaw)
    fwd = Vector((math.cos(th), math.sin(th), 0.0))
    q = dict(p)
    for k in ("f" + s, "th" + s, "sh" + s, "_fp" + s, "_tp" + s):
        q.pop(k, None)
    q = E.leg_ik(q, s, a, pole if pole is not None else fwd + Vector((0, 0, 0.2)))
    q["fp" + s], q["tp" + s], q["yw_ft" + s] = pitch, pitch * 0.6, yaw
    return q


def prim_centre(p, pl, bone, i=0):
    """The centre of a bone's i-th shape (the belly ball, the chest ball, ...) in the world, placed."""
    q, heads = E.bones_world(E.final(p))
    pr = E.PRIMS[bone][i]
    return pl.world(heads[bone] + q[bone] @ (pr[1] - E.REST_HEAD[bone]))


def _driver():
    """Both clips' keys: (the Driver's, the hero's), every pose solved where it touches the other man. His keys
    after the spin are made facing +x in DN (kept in N, for the contacts) and turned for his clip."""
    G = c4.GUARD
    V, Hk, N = {}, {}, {}
    # ---- 1. his last overhand right: gathered, the right drawn back high; stepping in, over the top
    V[0] = P(REC)
    V[5] = P(G, hx=-0.04, hz=0.63, spine=182, spine_mid=184, chest=186, neck=176, head=174, tw_hips=-16, tw_chest=-30,
             uaR=155, faR=228, haR=232, yw_uaR=-12, clR=(-10, 18), uaL=70, faL=130, fL=(GL[0], 0), fR=(GR[0], 20))
    V[8] = P(V[5], hx=0.0, chest=184, uaR=165, faR=238, haR=240, fL=(GL[0] + 0.1, 0.1, 0))       # the lead foot up
    V[10] = P(G, hx=0.12, hz=0.6, spine=172, spine_mid=166, chest=160, neck=160, head=168, tw_hips=10, tw_chest=30,
              uaR=175, faR=165, haR=165, yw_uaR=-20, clR=(20, 20), uaL=14, faL=150, haL=150, fL=(0.42, 0), fR=(GR[0], 40))
    FIST = Vector((0.2, 0.16, 1.4))                                                           # A: over the ducked head
    b12 = P(G, hx=0.18, hz=0.58, spine=168, spine_mid=160, chest=152, neck=154, head=164, tw_hips=24, tw_chest=48,
            uaL=10, faL=150, haL=150, fL=(0.42, 0), fR=(GR[0], 50), clR=(30, 14))
    V[12] = E.arm_ik(b12, "R", DP.local(FIST), Vector((0.0, -0.3, 1.0)))
    V[13] = dict(V[12])
    # the follow-through: down past the hero's far side
    b14 = P(b12, hx=0.2, spine=164, chest=146, tw_hips=40, tw_chest=70, uaL=20, faL=120, haL=120)
    V[14] = E.arm_ik(b14, "R", DP.local(Vector((0.44, 0.48, 0.96))), Vector((0.0, -1.0, 0.3)))
    b15 = P(b14, hx=0.2, tw_hips=50, tw_chest=86)
    V[15] = E.arm_ik(b15, "R", DP.local(Vector((0.62, 0.52, 0.78))), Vector((0.0, -1.0, 0.0)))
    # ---- 2. the miss carries him round: the right foot swinging round, the left stepping through: his back to the
    # hero (DN from here)
    PIV = Vector((DP.world(Vector((0.42, 0, 0))).x + FOOT_DX * DRV_S, 0.09 * DRV_S, 0.0))     # the lead foot's ball

    def spin(f, deg, hxw, trunk, arms, legs):
        base = P(G, hx=DP.local(Vector((hxw, 0, 0))).x, hz=0.6, tw_hips=0, tw_spine=0, tw_spine_mid=0, tw_chest=0,
                 **trunk, **arms)
        base = _turned(base, deg)
        for k in ("fL", "fR"):
            base.pop(k, None)
        for s_, how in legs.items():
            if how[0] == "plant":
                base = _foot_at(base, DP, s_, how[1], deg + (how[2] if len(how) > 2 else 0.0))
            else:
                base = _foot_air(base, DP, s_, how[1], deg + (how[3] if len(how) > 3 else 0.0), how[2])
        V[f] = base
    up = dict(spine=174, spine_mid=170, chest=166, neck=164, head=170)
    spin(16, 50, 1.0, dict(spine=168, spine_mid=162, chest=156, neck=158, head=166),
         dict(uaR=24, faR=20, uaL=40, faL=90),
         {"L": ("plant", PIV, -20), "R": ("air", Vector((1.24, 0.12, 0.14)), 30)})
    spin(18, 110, 1.02, up, dict(uaR=40, faR=30, uaL=50, faL=80),
         {"L": ("plant", PIV, -70), "R": ("plant", Vector((1.06, 0.26, 0.0)), -20)})
    spin(20, 160, 1.08, up, dict(uaR=40, faR=50, uaL=40, faL=60),
         {"L": ("air", Vector((1.12, -0.06, 0.12)), 20), "R": ("plant", Vector((1.06, 0.26, 0.0)), 20)})

    def T(xw, **kw):
        """A pose of his made facing +x in DN, the hips at world x."""
        kw = dict(dict(tw_hips=0, tw_spine=0, tw_spine_mid=0, tw_chest=0), **kw)
        return P(G, hx=DN.local(Vector((xw, 0, 0))).x, **kw)

    def fx(xw):
        return DN.local(Vector((xw, 0, 0))).x
    N[22] = T(1.14, hz=0.6, spine=176, spine_mid=172, chest=168, neck=164, head=170, uaL=30, faL=70, uaR=30, faR=70,
              fiL=90, fiR=90, fL=(fx(1.3), 0), fR=(fx(1.0), 20))
    # ---- the hero: the guard, down under it, up behind him
    Hk[0] = P(IDLE0)
    Hk[6] = P(IDLE0, hz=0.63, head=168)
    Hk[9] = P(G, hx=0.02, hz=0.58, spine=170, spine_mid=166, chest=162, neck=158, head=166, fL=(GL[0], 0), fR=(GR[0], 40))
    Hk[12] = P(G, hx=0.06, hz=0.46, spine=152, spine_mid=142, chest=136, neck=136, head=150, uaL=30, faL=160, haL=165,
               uaR=24, faR=166, haR=170, fL=(0.32, 0), fR=(GR[0], 50))                         # A: under it
    Hk[13] = dict(Hk[12])
    Hk[16] = P(Hk[12], hx=0.1, hz=0.47, spine=156, chest=140, head=152)
    Hk[19] = P(G, hx=0.3, hz=0.48, spine=160, spine_mid=154, chest=148, neck=148, head=156, uaL=40, faL=150, uaR=36, faR=150,
               fL=(0.5, 0), fR=(0.16, 8))                                                        # up and in behind him
    # ---- 3. B: the rear waist lock: low, the chest on his back, the arms round his waist, the hands on his belly
    def lock(h, n_pose, spread=0.225, fwd=-0.04, dz=-0.05):
        belly = prim_centre(n_pose, DN, "spine")
        for s_, side in (("L", 1), ("R", -1)):
            w = belly + Vector((fwd, side * spread, dz))
            h = E.arm_ik(h, s_, w, Vector((-0.5, side * 1.0, -0.4)))
            h["ha" + s_] = h["fa" + s_] + 20
            h["tw" + s_] = side * -80.0
            h["fi" + s_] = 130
        return h
    LK = P(G, hx=0.56, hz=0.46, spine=160, spine_mid=154, chest=150, neck=146, head=156, tw_hips=0, tw_spine=0,
           tw_spine_mid=0, tw_chest=0, tw_head=-24, fL=(0.72, 0), fR=(0.4, 30))
    Hk[21] = lock(P(LK, hx=0.5, hz=0.47, fR=(0.4, 8)), N[22], spread=0.34, fwd=-0.12, dz=0.0)   # the arms going round
    Hk[22] = lock(LK, N[22])
    Hk[24] = dict(Hk[22])
    # he pries at the hands; the hero sinks under him, the hips below his
    def pry(n_pose, h_pose):
        hj = joints(E.final(h_pose))
        for s_, o in (("L", "R"), ("R", "L")):                    # his left hand on the hero's right (the near side)
            n_pose = E.arm_ik(n_pose, s_, DN.local(hj["hand." + o] + Vector((0.08, 0.0, 0.11))), Vector((-0.3, 0.0, -1.0)))
            n_pose["fi" + s_] = 110
        return n_pose
    N[26] = T(1.13, hz=0.59, spine=172, spine_mid=166, chest=160, neck=160, head=166, tw_chest=10, fiL=90, fiR=90,
              fL=(fx(1.3), 0), fR=(fx(1.0), 20))
    LOAD = P(LK, hx=0.58, hz=0.42, spine=168, spine_mid=162, chest=156, neck=150, head=154, fL=(0.72, 0), fR=(0.52, 6))
    Hk[26] = lock(P(LK, hz=0.45), N[26])
    N[26] = pry(N[26], Hk[26])
    N[28] = pry(P(N[26], hz=0.6, chest=164, tw_chest=-8), Hk[26])
    Hk[28] = lock(LOAD, N[28])
    # ---- 4. up: the hips popped under his, the arch; he leaves the floor, over the top; let go at the top
    AIR_LEGS = dict(thL=16, shL=-14, thR=6, shR=-24, fpL=40, fpR=40, tpL=20, tpR=20)
    N[30] = T(1.06, hz=0.76, hips=186, spine=188, spine_mid=190, chest=192, neck=188, head=184, uaL=110, faL=140, uaR=96, faR=120,
              fiL=60, fiR=60, **AIR_LEGS)
    N[32] = T(0.84, hz=1.08, hips=222, spine=226, spine_mid=230, chest=234, neck=228, head=222, uaL=150, faL=190, uaR=140, faR=180,
              fiL=40, fiR=40, thL=70, shL=20, thR=56, shR=0, fpL=40, fpR=40)
    N[34] = T(0.48, hz=1.36, hips=262, spine=266, spine_mid=270, chest=274, neck=268, head=262, uaL=200, faL=220, uaR=190, faR=210,
              fiL=30, fiR=30, thL=120, shL=70, thR=110, shR=60, fpL=40, fpR=40)
    POP = P(G, hx=0.66, hz=0.56, hips=186, spine=190, spine_mid=194, chest=198, neck=196, head=196, tw_hips=0, tw_spine=0,
            tw_spine_mid=0, tw_chest=0, tw_head=-24, fL=(0.72, 30), fR=(0.52, 44))
    ARCH = P(POP, hx=0.62, hz=0.58, hips=214, spine=226, spine_mid=236, chest=246, neck=252, head=258, fL=(0.72, 12), fR=(0.52, 20))
    Hk[30] = lock(POP, N[30])
    Hk[32] = lock(ARCH, N[32])
    REL = P(ARCH, hx=0.58, hz=0.52, hips=232, spine=250, spine_mid=266, chest=282, neck=294, head=304, fL=(0.72, 0), fR=(0.52, 0))
    Hk[34] = lock(REL, N[34], spread=0.26, fwd=-0.06)
    for s_ in ("L", "R"):
        Hk[34]["fi" + s_] = 40                                                                  # let go
    Hk[35] = P(REL, hx=0.57, hz=0.5, uaL=176, faL=170, uaR=172, faR=166, fiL=40, fiR=40, twL=0, twR=0)
    # ---- 5. C: over the hero's head onto his upper back, the legs over him; he rolls down flat beyond the hero
    N[36] = T(-0.02, hz=1.4, hips=300, spine=304, spine_mid=308, chest=312, neck=300, head=290, uaL=230, faL=250, uaR=220, faR=240,
              fiL=30, fiR=30, thL=150, shL=110, thR=140, shR=100, fpL=40, fpR=40)
    N[38] = T(-0.6, hz=0.92, hips=330, spine=334, spine_mid=338, chest=342, neck=320, head=300, uaL=240, faL=250, uaR=236, faR=246,
              fiL=30, fiR=30, thL=170, shL=140, thR=164, shR=130, fpL=40, fpR=40)
    SLAM = T(-0.98, hz=0.5, hips=338, spine=342, spine_mid=346, chest=350, neck=318, head=296, uaL=260, faL=262, uaR=256, faR=258,
             fiL=30, fiR=30, thL=176, shL=150, thR=170, shR=146, fpL=40, fpR=40)
    N[39] = E.lower_onto_floor(SLAM, ("chest", "spine_mid", "neck", "head", "upperarm.L", "upperarm.R"))
    N[41] = dict(N[39])
    N[42] = dict(N[39])
    # the hero: let go at the top, on over into the bridge, the head and the hands on the floor
    Hk[36] = P(REL, hx=0.56, hz=0.47, hips=246, spine=262, spine_mid=278, chest=296, neck=312, head=322, uaL=190, faL=200,
               uaR=186, faR=196, fiL=40, fiR=40, twL=0, twR=0)
    BR = P(REL, hx=0.56, hz=0.44, hips=252, spine=268, spine_mid=282, chest=302, neck=318, head=328, uaL=200, faL=230,
           uaR=196, faR=226, fiL=30, fiR=30, twL=0, twR=0)
    BR = E.rest_head(BR, CLEAR + 0.012, lo=300.0, hi=360.0)            # (the slam's recoil dips it 1 cm)
    _bh = head_centre(E.final(BR))
    for s_, sd in (("L", 1), ("R", -1)):                                # the hands posted by his ears, fingers to his feet
        BR = E.arm_ik(BR, s_, Vector((_bh.x + 0.1, sd * 0.24, 0.07)), Vector((0.3, sd * 1.0, 0.6)))
        BR = E.hand_rest(BR, s_, target=CLEAR + 0.009)
    for f in (39, 41, 42):
        Hk[f] = dict(BR)
    bh = head_centre(E.final(BR))
    XD = bh.x - bs.HEAD_RADIUS - 0.035 - 0.71 * DRV_S                     # where his hips end: his toes clear of the hero's head
    # ---- 6. flat on his back, the legs down beyond the hero's head; dazed; up on his elbows (lie_up's first frame)
    FLAT = P(E.lie_pose(), hx=fx(XD))
    for s_, sd in (("L", 1), ("R", -1)):                         # the arms flung out above his head
        sh = E.shoulder(E.final(FLAT), s_)
        el = E.elbow_on_floor(FLAT, s_, sh.x - 0.1)
        FLAT = E.place_arm(FLAT, s_, el, (el.x - 0.2, sd * 0.46, 0.058 + CLEAR))
        FLAT = E.hand_rest(FLAT, s_)
    FLAT = E.final(FLAT)
    UPF = [P(LIE_UP[f], hx=fx(XD)) for f in range(len(LIE_UP))]
    # unfolding off his neck: the hips come down beyond, the legs over and down
    BACK = ("chest", "spine_mid", "neck", "head", "upperarm.L", "upperarm.R")
    N[43] = E.lower_onto_floor(T(-1.0, hz=0.4, hips=318, spine=320, spine_mid=322, chest=324, neck=300, head=284, uaL=250,
                                 faL=252, uaR=246, faR=250, fiL=30, fiR=30, thL=150, shL=120, thR=144, shR=116, fpL=30, fpR=30), BACK)
    N[44] = E.lower_onto_floor(T(-0.96, hz=0.3, hips=292, spine=292, spine_mid=290, chest=290, neck=276, head=266, uaL=200,
                                 faL=200, uaR=196, faR=198, fiL=30, fiR=30, thL=118, shL=100, thR=112, shR=96, fpL=0, fpR=0), BACK)
    def knees_up(p, kx=0.3, ax=0.44, az=r4.ANKLE_Z * DRV_S):
        """On his back with the knees up, the feet flat by his seat (out of the way of the hero's roll)."""
        for s_, sd in (("L", 1), ("R", -1)):
            hip = DN.world(E.joint(E.final(p), "thigh." + s_))
            knee = Vector((XD + kx, sd * 0.13, 0.0))
            knee.z = hip.z + math.sqrt(max(0.0, (bs.THIGH * DRV_S) ** 2 - (knee - Vector((hip.x, hip.y, knee.z))).length ** 2))
            ank = Vector((XD + ax, sd * 0.15, az))
            p = E.leg_to(p, s_, DN.local(knee), DN.local(ank))
            p["fp" + s_], p["tp" + s_] = 0.0, 0.0
        return p
    N[44] = knees_up(N[44], kx=0.22, ax=0.3, az=0.3)
    N[46] = knees_up(dict(FLAT))
    N[48] = P(N[46], head=FLAT["head"] - 4, tw_head=-6)
    N[51] = P(FLAT, head=FLAT["head"] - 5, tw_head=-7)                                    # the legs slide out flat
    N[53] = P(FLAT, head=FLAT["head"] - 6, tw_head=-8)
    # up onto his elbows: the trunk and legs blended, the elbows and wrists moved over the floor (placed every frame)
    def arm_pts(p, s_):
        _q, h = E.bones_world(E.final(p))
        return h["forearm." + s_], h["hand." + s_]
    a0 = {s_: arm_pts(N[53], s_) for s_ in ("L", "R")}
    a1 = {s_: arm_pts(UPF[0], s_) for s_ in ("L", "R")}
    for f in range(54, 60):
        w = E.smooth((f - 53) / 7.0)
        q = E.mix(N[53], UPF[0], w)
        for s_ in ("L", "R"):
            q.pop("h" + s_, None)
        q = E.lower_onto_floor(q, ("hips", "spine"))
        for s_ in ("L", "R"):
            el = a0[s_][0].lerp(a1[s_][0], w)
            wr = a0[s_][1].lerp(a1[s_][1], w)
            el.z = max(el.z, 0.058 + CLEAR) if w > 0.5 else el.z
            q = E.place_arm(q, s_, el, wr, tw=E.mix({"t": N[53].get("tw" + s_, 0.0)}, {"t": UPF[0]["tw" + s_]}, w)["t"])
            q = E.hand_rest(q, s_)
        N[f] = q
    for f in range(60, DRV_N + 1):
        N[f] = dict(UPF[32 + f - 60])                                                            # heaving: lie_up 32..48 (= 0)
    # ---- 7. the hero rolls on through, back over his shoulder; up on his feet over the Driver's shins, facing away
    ROLL = dict(fiL=60, fiR=60, twL=0, twR=0, tw_head=0)
    # curled up (the knees to the chest, the chin down, the arms in) and turned over backwards by beta, resting on
    # the floor: the roll, frame by frame
    TUCK = dict(hips=150, spine=146, spine_mid=140, chest=134, neck=124, head=112, uaL=40, faL=110, haL=110, uaR=36, faR=106,
                haR=106, thL=124, shL=-28, thR=120, shR=-32, fpL=30, fpR=30, tpL=10, tpR=10)

    def rolled(beta, xw):
        q = P(G, hx=xw, hz=0.4, tw_hips=0, tw_spine=0, tw_spine_mid=0, tw_chest=0, fL=None, fR=None, **ROLL)
        for k, v in TUCK.items():
            q[k] = v - beta if k[:2] in ("fp", "tp") else v + beta
        return E.lower_onto_floor(q, tuple(E.PRIMS))
    for f, beta, xw in ((44, 110, 0.4), (45, 150, 0.33), (46, 195, 0.22), (47, 240, 0.08), (48, 285, -0.06), (49, 325, -0.17)):
        Hk[f] = rolled(beta, xw)
    Hk[43] = E.mix(BR, Hk[44], 0.5)
    for s_ in ("L", "R"):
        Hk[43].pop("f" + s_, None)
    Hk[43] = E.lower_onto_floor(Hk[43], tuple(E.PRIMS))
    CR = P(G, hx=-0.24, hz=0.42, hips=500, spine=506, spine_mid=510, chest=514, neck=516, head=524, uaL=380, faL=500,
           uaR=376, faR=496, tw_hips=0, tw_spine=0, tw_spine_mid=0, tw_chest=0, **ROLL)
    CR = _foot_at(CR, HERO, "L", Vector((-0.2, 0.3, 0.0)), 0.0, 20.0, pole=Vector((1.0, 1.2, 0.4)))
    CR = _foot_at(CR, HERO, "R", Vector((-0.2, -0.3, 0.0)), 0.0, 20.0, pole=Vector((1.0, -1.2, 0.4)))
    Hk[50] = CR
    UPJ = P(CR, hz=0.5, hips=520, spine=526, spine_mid=530, chest=534, neck=536, head=540)
    UPJ = _foot_air(UPJ, HERO, "L", Vector((-0.24, 0.3, 0.24)), 0.0, 20.0, pole=Vector((1.0, 1.2, 0.4)))
    UPJ = _foot_air(UPJ, HERO, "R", Vector((-0.24, -0.3, 0.24)), 0.0, 20.0, pole=Vector((1.0, -1.2, 0.4)))
    Hk[51] = _turned(UPJ, -40.0)                                                              # up off his feet
    # ---- 8. D: round to face him in a hop (past the camera), the right knee down onto his thigh, the left foot
    # planted by his hip; leaning in, the right fist closing in his collar, the left drawn back. Made facing +x in HN
    # (the hero's root, turned), then turned.
    def hx_(xw):
        return HN.local(Vector((xw, 0, 0))).x
    nj = joints(E.final(UPF[0]), DN)
    thigh_pt = nj["thigh.L"].lerp(nj["shin.L"], 0.42) + Vector((0.0, 0.0, 0.072 * DRV_S + 0.075))
    HOP = P(G, hx=hx_(-0.36), hz=0.5, spine=166, spine_mid=160, chest=156, neck=156, head=164, uaL=60, faL=140, uaR=50, faR=130,
            tw_hips=0, tw_spine=0, tw_spine_mid=0, tw_chest=0, **ROLL)
    HOP = _foot_air(HOP, HN, "L", Vector((-0.42, -0.26, 0.2)), 0.0, 20.0, pole=Vector((1.0, 0.6, 0.3)))
    HOP = _foot_air(HOP, HN, "R", Vector((-0.3, 0.26, 0.2)), 0.0, 20.0, pole=Vector((1.0, -0.6, 0.3)))
    H90 = _turned(P(G, hx=-0.36, hz=0.62, spine=176, spine_mid=172, chest=168, neck=166, head=170, uaL=60, faL=140, uaR=50,
                    faR=130, tw_hips=0, tw_spine=0, tw_spine_mid=0, tw_chest=0, fL=None, fR=None, **ROLL), -90.0)
    H90 = _foot_air(H90, HERO, "L", Vector((-0.27, -0.04, 0.36)), -90.0, 20.0, pole=Vector((0.0, -1.0, 0.3)))
    H90 = _foot_air(H90, HERO, "R", Vector((-0.49, 0.04, 0.3)), -90.0, 20.0, pole=Vector((0.0, -1.0, 0.3)))
    Hk[52] = H90                                                                             # half round: facing the camera, off the floor
    LAND = P(HOP, hx=hx_(-0.46), hz=0.46)
    LAND = _foot_at(LAND, HN, "L", Vector((-0.6, -0.3, 0.0)), 0.0, 10.0, pole=Vector((1.0, 0.8, 0.3)))
    LAND = _foot_at(LAND, HN, "R", Vector((-0.3, 0.3, 0.0)), 0.0, 30.0, pole=Vector((1.0, -0.8, 0.3)))
    KN = P(G, hx=hx_(XD + 0.27), hz=0.5, spine=146, spine_mid=136, chest=128, neck=134, head=154, tw_hips=0, tw_spine=0,
           tw_spine_mid=0, tw_chest=0, **ROLL)
    KN = _foot_at(KN, HN, "L", Vector((XD + 0.06, -0.36, 0.0)), 0.0, 0.0, pole=Vector((1.0, 0.7, 0.6)))
    # the hips' height that puts the right knee on his thigh
    def knee_fit(p):
        lo, hi = 0.3, 0.8
        for _ in range(40):
            m = (lo + hi) / 2
            q = P(p, hz=m)
            hip = E.joint(E.final(q), "thigh.R")
            if (HN.local(thigh_pt) - hip).length > bs.THIGH:
                hi = m
            else:
                lo = m
        q = P(p, hz=(lo + hi) / 2)
        kn_l = HN.local(thigh_pt)
        an = kn_l + Vector((-0.2, -0.22, -0.02)).normalized() * bs.SHIN
        q = E.leg_to(q, "R", kn_l, an)
        q["fpR"], q["tpR"] = 60.0, 30.0
        return q
    KN = knee_fit(KN)
    LFOOT = Vector((XD + 0.06, -0.36, 0.0))
    KN = _foot_at(KN, HN, "L", LFOOT, 0.0, 0.0, pole=Vector((1.0, 0.7, 0.6)))           # (planted again at the new height)
    def collar_of(f_up):
        """The front of his shirt under the chin (its frame of lie_up), and which way is out of his chest."""
        _q, h = E.bones_world(E.final(UPF[f_up]))
        nk, ch = DN.world(h["neck"]), DN.world(h["chest"])
        d = (nk - ch).normalized()
        front = Vector((d.z, 0.0, -d.x))
        return nk + front * 0.15 - d * 0.09, front

    def fist_on(p, f_up, lift=0.0, out=0.0):
        """The right fist's knuckles on his shirt (gap ~0), from in front and below his chin; lift/out: short of it."""
        collar, front = collar_of(f_up)
        bv = balls(UPF[f_up], DN)

        def at(k):
            wr = collar + front * k + Vector((0.07 + out, 0.0, -0.02 + lift))
            q = E.arm_ik(p, "R", HN.local(wr), Vector((0.3, -1.0, -0.8)))
            q["haR"], q["fiR"], q["twR"] = q["faR"] - 10, 150, 70
            return q, gap(balls(E.final(turn180(q, -180.0))), ("hand.R", "fingers.R"), bv, ("chest", "neck", "spine_mid", "spine"))[0]
        lo, hi = -0.1, 0.25
        for _ in range(30):
            m = (lo + hi) / 2
            if at(m)[1] > 0.003:
                hi = m
            else:
                lo = m
        return at((lo + hi) / 2)[0]

    def grip(p, f_up):
        """The right fist in his collar (its frame of lie_up), the left drawn back by the ear."""
        p = fist_on(p, f_up)
        sh = E.shoulder(E.final(p), "L")
        p = E.arm_ik(p, "L", sh + Vector((-0.2, 0.14, 0.2)), Vector((-0.6, 0.8, 0.0)))     # cocked high, back by his ear
        p["haL"], p["fiL"], p["twL"] = p["faL"], 170, -60
        return p
    REACH = P(KN, hz=KN["hz"] + 0.02, chest=148, uaR=70, faR=90, uaL=40, faL=120)
    Hk[54] = turn180(LAND, -180.0)
    STEP = _foot_air(P(LAND, hx=hx_(XD + 0.4), hz=0.5), HN, "L", Vector((XD + 0.3, -0.38, 0.16)), 0.0, 10.0, pole=Vector((1.0, 0.8, 0.5)))
    Hk[56] = turn180(STEP, -180.0)                                                             # the left foot out round his
    Hk[57] = turn180(P(KN, hz=KN["hz"] + 0.06, spine=162, chest=150, uaL=60, faL=130, uaR=60, faR=120), -180.0)
    Hk[60] = turn180(REACH, -180.0)
    Hk[61] = turn180(P(fist_on(REACH, 33, lift=0.05, out=0.12), fiR=60), -180.0)                 # in under his chin
    for f in range(62, DRV_N + 1):
        Hk[f] = turn180(grip(KN, 32 + f - 60), -180.0)
    # ---- the hold (fin_driver_hold): the same, breathing; the cocked fist trembling; the gripping fist riding his
    # chest as lie_up heaves (lie_up's frame f % 48: the two loops start together, 80 = 5 heaves of 16)
    hold = []
    for f in range(HOLD_N + 1):
        b = math.sin(math.tau * f / 40.0)
        tr = 0.9 * math.sin(math.tau * f * 7 / HOLD_N) + 0.5 * math.sin(math.tau * f * 11 / HOLD_N)
        q = P(KN, hz=KN["hz"] - 0.004 * b, chest=KN["chest"] + 1.4 * b, spine_mid=KN["spine_mid"] + 0.6 * b,
              head=KN["head"] - 0.6 * b)
        q = _foot_at(q, HN, "L", LFOOT, 0.0, 0.0, pole=Vector((1.0, 0.7, 0.6)))
        q = grip(q, f % 48)
        q["uaL"] += 0.6 * tr
        q["faL"] += 1.2 * tr
        q["haL"] += 1.6 * tr
        hold.append(q)
    return V, Hk, N, XD, hold


V_, H_, N_, DRV_XD, HOLD_ = _driver()
for _f, _p in N_.items():
    V_[_f] = turn180(_p)                                                    # turned round: his back to the hero, then thrown
CLIPS["fin_driver"] = clip(DRV_N, _keys(H_, DRV_N, True), hit=39, shift=True,
                           note="the Driver's finisher: under his overhand, the waist lock, the release German suplex, "
                                "rolled through, a knee on his thigh and a fist in his collar")
CLIPS["fin_driver_v"] = clip(DRV_N, _keys(V_, DRV_N, True), shift=True,
                             note="the Driver's finisher (him, x1.12): the miss spins him round, thrown back over the hero's "
                                  "head onto the asphalt, up on his elbows (lie_up's first frame, turned round)")
DRV_HX = H_[DRV_N]["hx"]                                                  # where the hero's hips end (his endShift)


def _hold_keys():
    out = []
    for f, q in enumerate(HOLD_):
        k = E.out_key(E.final(q), f, True)                                  # (the engine's loop drift taken off)
        for s_ in ("L", "R"):
            k.pop("f" + s_, None)
        k["hx"] = 0.0                                                       # his root moved to his hips, facing -x
        out.append((f, k))
    return [(f, k, "lin") for f, k in shrug_kept(unwrapped(out))]


CLIPS["fin_driver_hold"] = clip(HOLD_N, _hold_keys(), loop=True,
                                note="after the Driver's finisher: on a knee on his thigh, the fist in his collar, the other "
                                     "cocked, breathing (his root where fin_driver's hips ended, facing the Driver)")
_GRIP = [("COLLAR fist->his shirt", ("hand.R", "fingers.R"), ("chest", "neck", "spine_mid", "spine")),
         ("KNEE on his thigh", ("thigh.R", "shin.R"), ("thigh.L",))]
FINISHERS["fin_driver"] = Pair(
    "fin_driver", "fin_driver_v", DRV_S, DRV_D,
    contacts=[("MISS fist->head", range(9, 16), ("head", "neck", "chest", "upperarm.L", "upperarm.R", "forearm.L", "forearm.R", "hand.L",
                                                 "hand.R", "fingers.L", "fingers.R"), ("hand.R", "fingers.R", "forearm.R")),
              ("LOCK L hand->waist", range(21, 35), ("hand.L", "fingers.L"), ("spine", "hips", "spine_mid")),
              ("LOCK R hand->waist", range(21, 35), ("hand.R", "fingers.R"), ("spine", "hips", "spine_mid")),
              ("PRY his hands->the hero's", range(24, 31), ("hand.L", "hand.R", "forearm.L", "forearm.R", "fingers.L", "fingers.R"),
               ("hand.L", "hand.R", "fingers.L", "fingers.R")),
              ("KNEE on his thigh", range(56, DRV_N + 1), ("thigh.R", "shin.R"), ("thigh.L",)),
              ("COLLAR fist->his shirt", range(58, DRV_N + 1), ("hand.R", "fingers.R"), ("chest", "neck", "spine_mid", "spine"))],
    hits=DRV_HITS, view=(-0.2, 0.95, 3.9),
    hold=("fin_driver_hold", "lie_up", _GRIP, Place(DRV_HX, -1, 1.0), Place(DRV_XD, 1, DRV_S)))
