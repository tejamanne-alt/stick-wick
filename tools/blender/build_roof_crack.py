#!/usr/bin/env python3
"""The cracked ceiling over the hero in the first shot (chapter 1): sculpted, lit and rendered, laid over the baked roof.

  Assets/Art/Story/RoofCrack_Damage.png   what the damage does to the ceiling's light: the fracture and its hairlines, broken-out
                                          concrete with its stones and rusted bars, damp, tide marks, lime crust. (Darker = black
                                          let in by its alpha, lighter = white by its alpha: it sits on the roof in any light,
                                          the storm's flash too.)
  Assets/Art/Story/RoofCrack_Light.png    where it is open right through: the storm outside
  Assets/Scripts/Level/RoofCrackPath.cs   the fracture's own line, so the water beads and drops from it

The fracture isn't drawn: it finds the cheapest way through a field of weak and strong concrete (a shortest path over noise), and
each branch the cheapest way from the side of it. Run: python tools/blender/build_roof_crack.py [--quick] [--out DIR]"""
import sys, os, math
import numpy as np
from scipy import ndimage as nd
from skimage.graph import route_through_array
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
QUICK = "--quick" in sys.argv
OUT = sys.argv[sys.argv.index("--out") + 1] if "--out" in sys.argv else None
W, H = 2.4, 4.0                    # metres: across the bay (x), along it (z)
X0, Z0 = -1.2, -1.25               # its corner, from the crack's own middle line (x) and the lane (z)
PM = 256 if QUICK else 512         # pixels a metre
NX, NY = int(W * PM), int(H * PM)
rng = np.random.default_rng(41)

def noise(ny, nx, cell, octaves=5, gain=.5, seed=0):
    """Fractal noise, 0 mean, about unit spread; `cell` = metres of its largest lumps."""
    g = np.random.default_rng(seed); o = np.zeros((ny, nx)); a = 1.0
    for _ in range(octaves):
        cx, cy = max(2, int(round(W / cell)) + 3), max(2, int(round(H / cell)) + 3)
        z = nd.zoom(g.standard_normal((cy, cx)), (ny / (cy - 3), nx / (cx - 3)), order=3)[:ny, :nx]
        o += a * z; a *= gain; cell /= 2
        if cell * PM < 1.5: break
    return (o - o.mean()) / o.std()

# ---------------------------------------------------------------- the fracture
CM = 200                                                                     # the field it runs through: pixels a metre
cny, cnx = int(H * CM), int(W * CM)
_pm = PM; PM = CM
field = np.exp(1.05 * noise(cny, cnx, .42, 6, .72, 3))
PM = _pm
yy, xx = np.mgrid[0:cny, 0:cnx]; xm = xx / CM + X0; zm = yy / CM + Z0
def go(cost, a, b):
    p = np.array(route_through_array(cost, a, b, fully_connected=True, geometric=True)[0], float)
    k = np.arange(len(p)); s = max(1.0, len(p) / 900)
    for i in (0, 1): p[:, i] = nd.gaussian_filter1d(p[:, i], 1.3, mode="nearest")
    return np.c_[p[:, 1] / CM + X0, p[:, 0] / CM + Z0]                       # metres: x, z
def cell(x, z): return (int(np.clip((z - Z0) * CM, 0, cny - 1)), int(np.clip((x - X0) * CM, 0, cnx - 1)))
keep = field * np.exp((np.abs(xm) / .42) ** 3)                               # the main one keeps to the middle of the bay
up, down = go(keep, cell(0, .06), cell(.16, Z0 + H)), go(keep, cell(0, .06), cell(-.2, Z0))
main = np.r_[down[::-1], up[1:]]
main[:, 0] -= np.interp(.06, main[:, 1], main[:, 0]) * np.exp(-((main[:, 1] - .06) / .5) ** 2)     # it passes over his face
cracks = [("main", main)]
used = field.copy()
def spend(p, r=2):
    for x, z in p: j, i = cell(x, z); used[max(0, j - r):j + r + 1, max(0, i - r):i + r + 1] *= .55
spend(main)
def branch(src, u, dx, dz, kind):
    a = src[int(u * (len(src) - 1))]; b = (np.clip(a[0] + dx, X0 + .02, X0 + W - .02), np.clip(a[1] + dz, Z0 + .02, Z0 + H - .02))
    far = 1 + 3 * np.exp(-(((xm - a[0]) ** 2 + (zm - a[1]) ** 2) / .0025))     # it leaves at once, it doesn't run along its parent
    guard = used * (1 + 6 * np.exp(-((xm - np.interp(zm, main[:, 1][np.argsort(main[:, 1])], main[:, 0][np.argsort(main[:, 1])])) / .05) ** 2))
    p = go(guard * far, cell(*a), cell(*b)); spend(p, 1); cracks.append((kind, p)); return p
at = lambda z: float(np.argmin(np.abs(main[:, 1] - z))) / (len(main) - 1)
b1 = branch(main, at(.34), .95, .62, "branch"); b2 = branch(main, at(-.16), -.9, -.42, "branch"); b3 = branch(main, at(.86), -.8, .55, "branch")
b4 = branch(main, at(1.5), .85, .3, "branch"); b5 = branch(main, at(-.62), .7, -.38, "branch"); b6 = branch(main, at(2.1), -.7, .25, "branch")
for p, u, dx, dz in ((b1, .3, .28, -.3), (b1, .55, .1, .5), (b2, .35, -.15, .42), (b2, .6, -.3, -.25), (b3, .4, -.1, -.4), (b3, .65, .1, .4), (b4, .4, .2, .4), (b4, .5, .3, -.35), (b5, .45, .3, .2), (b6, .5, -.1, -.35)):
    branch(p, u, dx, dz, "hair")
for z, dx, dz in ((-.02, .42, .2), (-.3, .4, .06), (-.22, -.42, .16), (-.36, -.3, -.2), (-.5, .36, -.18), (.08, -.4, .02), (.12, -.34, .12), (.22, -.28, .3), (-.05, .26, -.22), (.5, .33, .05), (.62, -.3, -.14), (1.12, .3, .2), (1.3, -.26, .15), (-.4, -.3, .1), (-.85, -.2, -.2), (1.85, .3, -.15)):
    branch(main, at(z), dx, dz, "hair")

# ---------------------------------------------------------------- the ceiling, in pixels
yy, xx = np.mgrid[0:NY, 0:NX]; xm = (xx + .5) / PM + X0; zm = (yy + .5) / PM + Z0
wx, wz = noise(NY, NX, .06, 4, .6, 11) * .0035, noise(NY, NX, .06, 4, .6, 12) * .0035          # fine wander, for every edge
def dist(p):
    """How far each pixel is from a line, and how far along the line that is (0..1)."""
    n = np.linspace(0, len(p) - 1, int(np.hypot(*np.diff(p, axis=0).T).sum() * PM * 1.6)); q = np.c_[np.interp(n, np.arange(len(p)), p[:, 0]), np.interp(n, np.arange(len(p)), p[:, 1])]
    m = np.full((NY, NX), -1.0); i = np.clip(((q[:, 0] - X0) * PM).astype(int), 0, NX - 1); j = np.clip(((q[:, 1] - Z0) * PM).astype(int), 0, NY - 1)
    m[j, i] = np.linspace(0, 1, len(q))
    d, (jj, ii) = nd.distance_transform_edt(m < 0, return_indices=True); u = m[jj, ii]
    k0 = np.rint(u * (len(q) - 1)).astype(int); d = np.hypot(xm - q[k0, 0], zm - q[k0, 1])
    return nd.map_coordinates(d, [yy + wz * PM, xx + wx * PM], order=1, mode="nearest"), u           # (its edges wander a little: a break, not a line)
def along(u, seed, n=60): return np.interp(u, np.linspace(0, 1, n), nd.gaussian_filter1d(np.random.default_rng(seed).random(n), 1.1))
h = np.zeros((NY, NX))                                                        # out of the ceiling (+), into it (-), metres
h += noise(NY, NX, .5, 6, .5, 21) * .0009 + noise(NY, NX, .012, 3, .6, 22) * .00022
pores = (noise(NY, NX, .016, 2, .5, 23) > 2.55); h -= nd.gaussian_filter(pores.astype(float), .8) * .003
dm, um = dist(main); zmain = np.interp(um, np.linspace(0, 1, len(main)), main[:, 1])
near = np.exp(-((zmain + .12) / .6) ** 2)
def voro(cellsize, seed):
    g = np.random.default_rng(seed); n = int(W * H / cellsize ** 2); p = np.c_[g.random(n) * NX, g.random(n) * NY]
    m = np.zeros((NY, NX), int); m[p[:, 1].astype(int), p[:, 0].astype(int)] = np.arange(1, n + 1)
    d, (jj, ii) = nd.distance_transform_edt(m == 0, return_indices=True); return m[jj, ii] - 1, p / PM + [X0, Z0], d / PM
def warp(a, s=1.0): return nd.map_coordinates(a, [yy + wz * PM * 1.6 * s, xx + wx * PM * 1.6 * s], order=0, mode="nearest")
def chunks(size, seed, spots):
    """Pieces that have come away: whole cells of a broken-up slab, those near the spots."""
    c, p, _ = voro(size, seed); g = np.random.default_rng(seed + 1); on = np.zeros(len(p), bool)
    mx = np.interp(p[:, 1], main[:, 1][np.argsort(main[:, 1])], main[:, 0][np.argsort(main[:, 1])])
    for z, r, side in spots: on |= np.hypot(p[:, 0] - mx - side * r * .45, (p[:, 1] - z) * .72) < r * (.8 + .4 * g.random(len(p)))
    return warp(on[c].astype(float)) > .5
spall = chunks(.034, 31, ((-.1, .16, 1), (.02, .1, -1), (-.24, .09, -1), (-.58, .06, 1), (.62, .05, -1), (1.05, .075, 1), (1.95, .06, -1), (-.8, .05, 1)))
skin = chunks(.05, 33, ((-.1, .25, .6), (-.05, .19, -.7), (-.56, .15, .8), (1.05, .17, .8), (1.9, .14, -.8), (-.8, .12, .8), (.62, .1, -1))) | spall
di = nd.distance_transform_edt(spall) / PM; ds = nd.distance_transform_edt(skin) / PM
h -= .0016 * np.clip(ds / .003, 0, 1)                                         # the skim coat gone
stone, _, sd = voro(.013, 35); big = np.random.default_rng(36).random(stone.max() + 1)[stone]
lump = np.clip(1 - sd / .0085, 0, 1) ** .6 * (.4 + .6 * big)
h -= spall * (np.clip(di / .007, 0, 1) ** .7 * (.011 + .007 * nd.gaussian_filter(big, 14)) + .006 * np.clip(di / .05, 0, 1) - lump * .0055 * np.clip(di / .006, 0, 1) + noise(NY, NX, .02, 4, .6, 37) * .0009)
open_ = np.zeros((NY, NX)); dark = np.zeros((NY, NX))
for n, (kind, p) in enumerate(cracks):
    d, u = (dm, um) if kind == "main" else dist(p)
    if kind == "main": w = (.0055 + .0125 * along(u, 50, 150) ** 1.4) * (.75 + 1.0 * near)
    elif kind == "branch": w = (.0028 + .0055 * along(u, 60 + n)) * (1 - u) ** .6 + .0012
    else: w = (.0016 + .0026 * along(u, 60 + n)) * (1 - u) ** .5 + .0008
    e = np.clip((w / 2 - d) * PM + .5, 0, 1) if kind == "main" else np.clip(w / 2 / np.maximum(d, .35 / PM) - .35, 0, 1) * (d < 1.6 / PM + w)
    dark = np.maximum(dark, e * np.clip(w / .0026, .55, 1)); h -= e * np.minimum(w * 5, .05)
    if kind != "hair": h += np.sign(np.random.default_rng(n).random() - .5) * .0011 * np.exp(-d / .05) * np.exp(-((u - .3) / .4) ** 2) * (nd.gaussian_filter((xm > np.interp(zm, main[:, 1][np.argsort(main[:, 1])], main[:, 0][np.argsort(main[:, 1])])).astype(float), 1) - .5) * 2       # one side hangs lower
    if kind == "main":
        gap = np.clip(noise(NY, NX, .075, 5, .62, 71) * .55 + .35, 0, 1) * np.clip(noise(NY, NX, .011, 3, .6, 73) * .35 + .75, 0, 1.1)      # (it is choked with rubble: slivers, not a stripe)
        open_ = nd.gaussian_filter(np.clip((w * .3 * gap - d) * PM + .5, 0, 1) * np.clip(gap * 1.5, .15, 1), .6)
        # the lips of it: crushed, crumbled
        lip = np.exp(-np.maximum(d - w / 2, 0) / .004) * (1 - e); h -= lip * .0022 * np.clip(noise(NY, NX, .012, 3, .6, 72) + .3, 0, 2)
# damp: it spreads from the fracture, further where it runs most; tide marks where it dried
reach = .1 + .19 * near + .07 * np.exp(-((zmain - 1.05) / .3) ** 2)
damp = 1 - dm / reach + noise(NY, NX, .34, 5, .55, 81) * .33; wet = np.clip(damp * 1.6, 0, 1); wet = wet * wet * (3 - 2 * wet)
old = 1 - dm / (reach * 1.9) + noise(NY, NX, .45, 5, .5, 82) * .34
def tide(f, lev, wd): return np.exp(-((f - lev) / wd) ** 2) * np.clip(.55 + .5 * noise(NY, NX, .12, 4, .6, 83), 0, 1)
marks = tide(old, .02, .035) + .6 * tide(old, .2, .03) + .5 * tide(damp, -.02, .03)
lime = np.clip(np.exp(-dm / .016) * (noise(NY, NX, .07, 4, .6, 84) - .05), 0, 1) * (~spall) + .6 * np.clip(tide(damp, .04, .02), 0, 1)
h += np.clip(lime, 0, 1) * .0016 * (1 + .5 * noise(NY, NX, .008, 2, .6, 85))
drip = [(np.interp(z, main[:, 1][np.argsort(main[:, 1])], main[:, 0][np.argsort(main[:, 1])]), z, s) for z, s in ((-.02, .8), (.47, .7), (1.16, .8), (-.42, .6))]
# ---------------------------------------------------------------- its colours (linear)
tone = .30 * (1 + .07 * noise(NY, NX, .3, 6, .55, 91) + .05 * noise(NY, NX, .01, 2, .6, 92))
A = tone[..., None] * np.array([1, .99, .97])
def lay(c, k): global A; k = np.clip(k, 0, 1)[..., None]; A = A * (1 - k) + np.array(c) * k
lay((.36, .355, .34), (skin & ~spall) * .55)
lay((.27, .262, .25), spall * 1.0); lay((.42, .41, .40), spall * lump * big * .8); lay((.15, .148, .145), spall * lump * (big < .3) * .8)
rust = np.clip(noise(NY, NX, .16, 5, .6, 93) * .4 + .25, 0, 1) * np.exp(-np.abs(dm) / .11) * near
A *= (1 - .62 * wet)[..., None]; lay((.17, .10, .055), rust * .5 * wet); A *= (1 - .15 * np.clip(old * 2.2, 0, 1))[..., None]
lay((.13, .095, .065), marks * .75); lay((.68, .68, .65), np.clip(lime * 1.3, 0, .92))
A *= (1 - .93 * np.clip(dark, 0, 1))[..., None]
rough = np.clip(.92 - .72 * wet * (.6 + .4 * np.clip(noise(NY, NX, .05, 4, .6, 95), 0, 1)), .12, 1)

# ---------------------------------------------------------------- lit and rendered
import bpy
def render(height, alb, rgh, extras):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    ny, nx = height.shape; v = np.empty((ny * nx, 3), np.float32); v[:, 0] = (np.tile(np.arange(nx), ny) + .5) / PM; v[:, 1] = (np.repeat(np.arange(ny), nx) + .5) / PM; v[:, 2] = height.ravel()
    i = (np.arange(ny - 1)[:, None] * nx + np.arange(nx - 1)[None]).ravel(); f = np.c_[i, i + 1, i + nx + 1, i + nx].astype(np.int32)
    me = bpy.data.meshes.new("c"); me.vertices.add(len(v)); me.vertices.foreach_set("co", v.ravel()); me.loops.add(f.size); me.loops.foreach_set("vertex_index", f.ravel())
    me.polygons.add(len(f)); me.polygons.foreach_set("loop_start", np.arange(0, f.size, 4, dtype=np.int32)); me.update(calc_edges=True); me.polygons.foreach_set("use_smooth", np.ones(len(f), bool))
    c = me.attributes.new("alb", "FLOAT_COLOR", "POINT"); c.data.foreach_set("color", np.c_[alb.reshape(-1, 3), rgh.ravel()].astype(np.float32).ravel())
    ob = bpy.data.objects.new("c", me); sc.collection.objects.link(ob)
    def mat(n): m = bpy.data.materials.new(n); m.use_nodes = True; return m, m.node_tree, next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    m, t, b = mat("c"); a = t.nodes.new("ShaderNodeAttribute"); a.attribute_name = "alb"; t.links.new(a.outputs["Color"], b.inputs["Base Color"]); t.links.new(a.outputs["Alpha"], b.inputs["Roughness"]); me.materials.append(m)
    if extras:
        m, t, b = mat("bar"); n = t.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 90; r = t.nodes.new("ShaderNodeValToRGB"); r.color_ramp.elements[0].color = (.035, .018, .010, 1); r.color_ramp.elements[1].color = (.17, .078, .036, 1)
        t.links.new(n.outputs["Fac"], r.inputs["Fac"]); t.links.new(r.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .8
        def bar(p, q, rad):
            n, k = 90, 10; p, q = np.array(p, float), np.array(q, float); d = (q - p) / np.linalg.norm(q - p); s = np.array([-d[1], d[0], 0]); z = np.array([0, 0, 1.]); V, F = [], []
            for i in range(n * 4):
                u = i / (n * 4 - 1); c0 = p + (q - p) * u + s * .004 * math.sin(u * 7) + z * .002 * math.sin(u * 11); rr = rad * (1.16 if i % 7 < 2 else 1)
                V += [tuple(c0 + rr * (s * math.cos(2 * math.pi * j / k) + z * math.sin(2 * math.pi * j / k))) for j in range(k)]
                if i: F += [((i - 1) * k + j, (i - 1) * k + (j + 1) % k, i * k + (j + 1) % k, i * k + j) for j in range(k)]
            e = bpy.data.meshes.new("b"); e.from_pydata(V, [], F); e.materials.append(m); sc.collection.objects.link(bpy.data.objects.new("b", e))
        T = lambda x, z, y: (x - X0, z - Z0, y)
        for z, sl in ((-.19, .02), (-.02, -.015), (1.07, .02), (1.93, .01), (-.58, .015)): bar(T(-.6, z - sl, -.0125), T(.6, z + sl, -.0125), .0062)
        for x, z in ((.09, -.1), (.1, 1.05)): bar(T(x, z - .5, -.0215), T(x + .02, z + .5, -.0215), .005)
        m, t, b = mat("lime"); b.inputs["Base Color"].default_value = (.5, .5, .47, 1); b.inputs["Roughness"].default_value = .35
        for x, z, s in drip:
            bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=.0065 * s, location=T(x, z, .001)); o = bpy.context.object; o.scale = (1, 1.15, 1.5); o.data.materials.append(m)
    def area(loc, to, power, size):
        l = bpy.data.lights.new("l", "AREA"); l.energy = power; l.size = size; o = bpy.data.objects.new("l", l); o.location = loc; import mathutils; o.rotation_euler = (mathutils.Vector(to) - mathutils.Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o)
    area((-3.6, 4.6, 1.75), (1.2, 1.9, 0), 420, 1.0); area((4.5, -2.5, 3.6), (1.2, 1.9, 0), 95, 3.0)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (1, 1, 1, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .32
    cd = bpy.data.cameras.new("k"); cd.type = "ORTHO"; cd.ortho_scale = H; co = bpy.data.objects.new("k", cd); co.location = (W / 2, H / 2, 3); sc.collection.objects.link(co); sc.camera = co
    sc.render.engine = "CYCLES"; sc.cycles.samples = 48 if QUICK else 160; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
    sc.render.resolution_x, sc.render.resolution_y = NX, NY; sc.render.image_settings.file_format = "OPEN_EXR"; sc.view_settings.view_transform = "Raw"; sc.render.filepath = "/tmp/roofcrack.exr"
    bpy.ops.render.render(write_still=True); im = bpy.data.images.load("/tmp/roofcrack.exr"); px = np.empty(NX * NY * 4, np.float32); im.pixels.foreach_get(px); bpy.data.images.remove(im); os.remove("/tmp/roofcrack.exr"); return px.reshape(NY, NX, 4)[..., :3]
lit = render(h, A, rough, True)
# what the same light does to the whole ceiling: the ratio of the two is the damage alone
_q = PM; step = 8; flat = np.full((NY, NX, 3), .30) * np.array([1, .99, .97]); keep_ = (NX, NY)
plain = render(np.zeros((NY // 1, NX // 1)), flat, np.full((NY, NX), .92), False)
ratio = lit / np.maximum(plain, 1e-4)
lum = ratio @ np.array([.3, .59, .11]); shown = np.clip(lum, 0, 4) ** (1.45 / 2.2); hue = np.clip(ratio / np.maximum(lum, 1e-3)[..., None], .5, 1.8) ** (1 / 2.2)
# (the boarded bay ends .99 to the right of the fracture: nothing runs on past its edge)
edge = np.minimum.reduce([(xm - X0) / .16, (.98 - xm) / .1, (zm - Z0) / .1, (Z0 + H - zm) / .1]); edge = np.clip(edge, 0, 1); edge = edge * edge * (3 - 2 * edge)
ROOF = .24                                                                    # the ceiling's own tone on the screen, near enough
a = np.where(shown < 1, 1 - shown, ROOF * (shown - 1) / (1 - ROOF) * 1.25); a = np.clip(a, 0, .97) * edge
c = np.where((shown < 1)[..., None], .055 * hue ** 3, np.clip(.86 * hue, 0, 1))
from PIL import Image
def save(rgb, al, name):
    d = OUT or R + "/Assets/Art/Story"; os.makedirs(d, exist_ok=True); q = np.dstack([rgb, al]); Image.fromarray((np.clip(q, 0, 1) * 255 + .5).astype(np.uint8)[::-1]).save(f"{d}/{name}.png", optimize=True)
save(c, a, "RoofCrack_Damage")
glow = np.clip(open_ + .55 * nd.gaussian_filter(open_, .004 * PM) + .5 * nd.gaussian_filter(open_, .014 * PM) + .35 * nd.gaussian_filter(open_, .05 * PM), 0, 1) * edge
save(np.ones((NY, NX, 3)) * [.93, .96, 1.0], glow, "RoofCrack_Light")
if not OUT:
    o = np.argsort(main[:, 1]); z = np.linspace(Z0, Z0 + H, 161); x = np.interp(z, main[o, 1], main[o, 0])
    open(R + "/Assets/Scripts/Level/RoofCrackPath.cs", "w").write("namespace ProjectInk\n{\n    /// <summary>The line of the fracture in the ceiling over him, for the water on it (written by tools/blender/build_roof_crack.py,\n    /// which renders the ceiling from the same line). Metres; x from the crack's middle, evenly spaced along z.</summary>\n    public static class RoofCrackPath\n    {\n"
        f"        public const float X0 = {X0}f, Z0 = {Z0}f, W = {W}f, H = {H}f;\n        public static readonly float[] X =\n        {{\n" + "".join("            " + " ".join(f"{q:.4f}f," for q in x[i:i + 12]) + "\n" for i in range(0, len(x), 12)) + "        };\n    }\n}\n")
print("ok")
