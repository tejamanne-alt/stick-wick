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
                there). The hero comes round and settles, still, watching."""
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
import v4_clips as c4                   # GUARD, idle, hit_front (loaded before this module)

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
    `contacts`: [(label, frames, hero bones, his bones)] to measure; `hits`: {frame: what}."""

    def __init__(self, name, victim, scale, dist, contacts, hits):
        self.name, self.victim, self.scale, self.dist = name, victim, scale, dist
        self.contacts, self.hits = contacts, hits

    def place(self):
        return Place(self.dist, -1, self.scale)


FINISHERS = {}
CLIPS = {}


def clip(frames, keys, hit=None, note=""):
    """A finisher's clip: keyed poses, the engine's lag layers off (the contacts are designed frame by frame)."""
    return dict(frames=frames, keys=keys, hit=hit, load=None, loop=False, aim=None, reach=None, react=None, note=note,
                striker=None, shift=False, breath=False, breaths=2, lag=False)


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
            line += f"   <- {pr.hits[f]}"
        print(line)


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
    cd.ortho_scale = 3.0
    cam.location = (pr.dist * 0.5, -8, 1.05)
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
        d.text((5, 3), f"f{f}" + (f"  {hit}" if hit else "") + ("  (his clip over: knockdown)" if f >= len(V) else ""),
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


def _keys(d, n):
    fs = sorted(d)
    assert fs[0] == 0 and fs[-1] == n, (fs[0], fs[-1], n)
    out = []
    for i, f in enumerate(fs):
        out.append((f, d[f], "lin" if i == 0 else "smooth"))
    return out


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
                                hits=FORE_HITS)
