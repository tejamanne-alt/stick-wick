#!/usr/bin/env python3
"""His wedding ring, as he finds it in box 417 (chapter 2): a gold band lying on the velvet of its pouch, "E. - always" engraved
inside it. Rendered as a jeweller would photograph it, once for each place of a soft light moving slowly over it:
Assets/Resources/Story/Props/Ring_1..N.png (StoryBank.RingGUI fades from each to the next, so the light glides round the gold).

    python tools/blender/build_ring.py [--quick] [--out DIR] [--only i]      # the lettering: Great Vibes (OFL), RING_FONT=its .ttf"""
import sys, os, math
import numpy as np
import bpy
from mathutils import Vector, Matrix
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
QUICK = "--quick" in sys.argv
arg = lambda n, d=None: sys.argv[sys.argv.index(n) + 1] if n in sys.argv else d
OUT = arg("--out", R + "/Assets/Resources/Story/Props"); os.makedirs(OUT, exist_ok=True)
N, W, H = 8, (720 if QUICK else 1440), (480 if QUICK else 960)
FONT = os.environ.get("RING_FONT", "GreatVibes-Regular.ttf")
mm = .001
RI, WIDE, THICK = 9.9 * mm, 5.6 * mm, 1.9 * mm                     # a man's band: inside radius, width, thickness
g = np.random.default_rng(6)

# ------------------------------------------------------------ what six years and a finger did to it: a map round the band
# u goes round (62 mm), v round its section: 0..0.42 the inside, 0.5..1 the outside
MU, MV = 6144, 1024
hm = Image.new("L", (MU, MV), 128); d = ImageDraw.Draw(hm)
for _ in range(2600):                                               # fine scratches, mostly along it
    x, y = g.random() * MU, (.47 + .53 * g.random()) * MV; a = g.normal(0, .28) if g.random() < .8 else g.random() * 3.1; l = g.exponential(70) + 12
    d.line([(x, y), (x + math.cos(a) * l, y + math.sin(a) * l * .8)], fill=int(128 - g.exponential(16) - 5), width=1)
for _ in range(150):                                                # and a few deeper ones, and knocks
    x, y = g.random() * MU, (.5 + .47 * g.random()) * MV; a = g.normal(0, .7); l = g.exponential(60) + 20
    d.line([(x, y), (x + math.cos(a) * l, y + math.sin(a) * l)], fill=int(g.integers(50, 90)), width=int(g.integers(1, 3)))
scr = np.asarray(hm.filter(ImageFilter.GaussianBlur(.7)), float) / 255 - .5
yy, xx = np.mgrid[0:MV, 0:MU]; dent = np.zeros((MV, MU))
for _ in range(26):
    x, y, r = g.random() * MU, (.52 + .44 * g.random()) * MV, g.uniform(7, 26); s = np.s_[max(0, int(y - 3 * r)):int(y + 3 * r), max(0, int(x - 3 * r)):int(x + 3 * r)]
    dent[s] -= np.exp(-((xx[s] - x) ** 2 / r ** 2 + (yy[s] - y) ** 2 / (r * .7) ** 2)) * g.uniform(.15, .5)
en = Image.new("L", (MU, MV), 0); d = ImageDraw.Draw(en); f = ImageFont.truetype(FONT, 262)
d.text((MU / 2, MV * .772), "E. — always", font=f, fill=255, anchor="mm")
f2 = ImageFont.truetype("/usr/share/fonts/truetype/liberation/LiberationSerif-Italic.ttf", 84)
for x, s in ((MU * .74, "750"), (MU * .768, "M")):                     # the hallmark, a little way round
    d.rounded_rectangle([x - 74, MV * .772 - 50, x + 74, MV * .772 + 50], 18, outline=200, width=5); d.text((x, MV * .772), s, font=f2, fill=220, anchor="mm")
eng = np.asarray(en.transpose(Image.ROTATE_180).filter(ImageFilter.GaussianBlur(2.2)), float) / 255
def image(n, a):
    im = bpy.data.images.new(n, MU, MV, float_buffer=True, is_data=True); im.pixels.foreach_set(np.dstack([a, a, a, np.ones_like(a)]).astype(np.float32).ravel()); im.update(); return im

def build():
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    def mat(n): m = bpy.data.materials.new(n); m.use_nodes = True; return m, m.node_tree, next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    # ---- the velvet: soft folds, pressed a little under the ring
    S, K = (.17, .13), (700, 540); X, Y = np.meshgrid(np.linspace(-S[0] / 2, S[0] / 2, K[0]), np.linspace(-S[1] * .42, S[1] * .58, K[1]))
    q = lambda fx, fy, p, a, b: np.sin(X * fx + Y * fy + p + a * np.sin(X * 41 + Y * 23 + b) + .5 * a * np.sin(Y * 77 - X * 31 + b * 2))
    fold = 4.6 * mm * (.5 + .5 * q(62, 95, 1.9, .9, .4)) ** 2.2 + 3.2 * mm * (.5 + .5 * q(-88, 58, .3, 1.1, 2.1)) ** 2.6 + 1.0 * mm * q(170, -120, 1.0, .8, 1.2)
    away = np.clip((np.hypot(X / 1.12, Y) - 9 * mm) / (24 * mm), 0, 1); away = away * away * (3 - 2 * away)
    Z = fold * (.10 + .90 * away) + 7 * mm * np.clip((Y - 20 * mm) / (45 * mm), 0, 1) ** 1.6
    Z += 3.3 * mm * np.exp(-((Y + 11 * mm) / (5.5 * mm)) ** 2) * np.exp(-(X / (30 * mm)) ** 2)
    Z -= .5 * mm * np.exp(-((np.hypot(X, Y) - (RI + THICK / 2)) / (1.5 * mm)) ** 2)
    hz = lambda x, y: float(Z[int(np.clip((y + S[1] * .42) / S[1] * (K[1] - 1), 0, K[1] - 1)), int(np.clip((x + S[0] / 2) / S[0] * (K[0] - 1), 0, K[0] - 1))])
    v = np.c_[X.ravel(), Y.ravel(), Z.ravel()]; i = (np.arange(K[1] - 1)[:, None] * K[0] + np.arange(K[0] - 1)[None]).ravel(); fc = np.c_[i, i + 1, i + K[0] + 1, i + K[0]]
    me = bpy.data.meshes.new("velvet"); me.from_pydata(v.tolist(), [], fc.tolist()); me.polygons.foreach_set("use_smooth", np.ones(len(fc), bool)); ob = bpy.data.objects.new("velvet", me); sc.collection.objects.link(ob)
    m, t, b = mat("velvet"); b.inputs["Base Color"].default_value = (.006, .006, .0075, 1); b.inputs["Roughness"].default_value = .95; b.inputs["Sheen Weight"].default_value = .5; b.inputs["Sheen Roughness"].default_value = .4; b.inputs["Specular IOR Level"].default_value = .1; me.materials.append(m)
    # its pile: short fibres, brushed one way and another
    n = 90000 if QUICK else 330000; x = (g.random(n) - .5) * 116 * mm; y = g.random(n) * 88 * mm - 40 * mm
    jx, jy = (x + S[0] / 2) / S[0] * (K[0] - 1), (y + S[1] * .42) / S[1] * (K[1] - 1); a, c = jy.astype(int), jx.astype(int); z = Z[a, c]
    gy, gx = np.gradient(Z, S[1] / (K[1] - 1), S[0] / (K[0] - 1)); nrm = np.c_[-gx[a, c], -gy[a, c], np.ones(n)]; nrm /= np.linalg.norm(nrm, axis=1)[:, None]
    lay = np.c_[.55 * np.sin(x * 130 + 2 * np.sin(y * 90)) + .25, .45 * np.cos(y * 110 + 1.7 * np.sin(x * 70)), np.zeros(n)] + g.normal(0, .28, (n, 3)); L = (.55 + .3 * g.random(n)) * mm
    p0 = np.c_[x, y, z - .05 * mm]; p1 = p0 + nrm * (L * .55)[:, None] + lay * (L * .25)[:, None]; p2 = p1 + nrm * (L * .4)[:, None] + lay * (L * .55)[:, None]
    hc = bpy.data.hair_curves.new("pile"); hc.add_curves([3] * n); hc.attributes["position"].data.foreach_set("vector", np.stack([p0, p1, p2], 1).astype(np.float32).ravel())
    ra = hc.attributes.get("radius") or hc.attributes.new("radius", "FLOAT", "POINT"); ra.data.foreach_set("value", np.tile([.02 * mm, .018 * mm, .008 * mm], n).astype(np.float32) * (1.5 if QUICK else 1)); ho = bpy.data.objects.new("pile", hc); sc.collection.objects.link(ho)
    m, t, b = mat("pile"); b.inputs["Base Color"].default_value = (.040, .040, .046, 1); b.inputs["Roughness"].default_value = .55; b.inputs["Sheen Weight"].default_value = .3; hc.materials.append(m)
    # ---- the drawstring, let go behind it: two strands, twisted
    t0 = np.linspace(0, 1, 900); cx = (-62 + 124 * t0) * mm; cy = (25 + 9 * np.sin(t0 * 5.2 + .6) + 4 * np.sin(t0 * 11)) * mm; cz = np.array([hz(q0, q1) for q0, q1 in zip(cx, cy)]) + 1.25 * mm
    cz = np.convolve(np.pad(cz, 30, mode="edge"), np.ones(61) / 61, "valid"); m, t, b = mat("cord"); b.inputs["Base Color"].default_value = (.05, .048, .046, 1); b.inputs["Roughness"].default_value = .5; b.inputs["Sheen Weight"].default_value = .6
    for ph in (0, 2 * math.pi / 3, 4 * math.pi / 3):
        cu = bpy.data.curves.new("cord", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = .62 * mm; cu.bevel_resolution = 5; sp = cu.splines.new("POLY"); sp.points.add(len(t0) - 1); w = t0 * 124 * mm * 2 * math.pi / (6.2 * mm) + ph
        sp.points.foreach_set("co", np.c_[cx, cy + .62 * mm * np.cos(w), cz + .62 * mm * np.sin(w), np.ones(len(t0))].astype(np.float32).ravel()); cu.materials.append(m); sc.collection.objects.link(bpy.data.objects.new("cord", cu))
    # ---- the ring: its section, turned
    P = []; hw, ch = WIDE / 2, .62 * mm
    for s in np.linspace(-1, 1, 46): P.append((RI + .16 * mm * abs(s) ** 3.2, s * (hw - ch * .55)))                                       # inside: a comfort fit, eased at its edges
    for a in np.linspace(-90, 0, 12)[1:]: P.append((RI + .16 * mm + ch * .55 * math.sin(math.radians(a + 90)) * 1.0, hw - ch * .55 + ch * .55 * math.sin(math.radians(a + 90)) ** .8))
    out = [(RI + THICK * (1 - .42 * abs(s) ** 2.4) - .06 * mm, -s * (hw - ch * .35)) for s in np.linspace(-1, 1, 54)]
    P += out; P += [(RI + .16 * mm + ch * .2, -hw + ch * .1)]
    P = np.array(P); ln = np.r_[0, np.cumsum(np.hypot(*np.diff(np.r_[P, P[:1]], axis=0).T))]; VV = np.interp(np.arange(len(P) + 1), [0, 45, 45 + 11, 45 + 11 + 54, len(P)], [.02, .39, .47, .985, 1.0])
    nu = 720; A = np.linspace(0, 2 * math.pi, nu, endpoint=False); V = np.stack([np.outer(P[:, 0], np.cos(A)), np.outer(P[:, 0], np.sin(A)), np.repeat(P[:, 1][:, None], nu, 1)], -1).reshape(-1, 3)
    np_ = len(P); F, UV = [], []
    for j in range(np_):
        j2 = (j + 1) % np_
        for k in range(nu): k2 = (k + 1) % nu; F.append((j * nu + k, j * nu + k2, j2 * nu + k2, j2 * nu + k)); UV += [(k / nu, VV[j]), ((k + 1) / nu, VV[j]), ((k + 1) / nu, VV[j + 1]), (k / nu, VV[j + 1])]
    me = bpy.data.meshes.new("ring"); me.from_pydata(V.tolist(), [], F); me.uv_layers.new(name="uv").data.foreach_set("uv", np.array(UV, np.float32).ravel()); me.polygons.foreach_set("use_smooth", np.ones(len(F), bool)); me.update()
    import bmesh; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    ro = bpy.data.objects.new("ring", me); sc.collection.objects.link(ro)
    m, t, b = mat("gold"); nw = t.nodes.new; b.inputs["Metallic"].default_value = 1
    def tex(a, n): k = nw("ShaderNodeTexImage"); k.image = image(n, a); k.interpolation = "Cubic"; return k
    tw, te = tex(np.clip(.5 + scr * 1.0 + dent * .55, 0, 1), "wear"), tex(1 - eng, "eng")
    b1 = nw("ShaderNodeBump"); b1.inputs["Distance"].default_value = .035 * mm; b1.inputs["Strength"].default_value = .55; t.links.new(tw.outputs["Color"], b1.inputs["Height"])
    b2 = nw("ShaderNodeBump"); b2.inputs["Distance"].default_value = .20 * mm; b2.inputs["Strength"].default_value = 1; t.links.new(te.outputs["Color"], b2.inputs["Height"]); t.links.new(b1.outputs["Normal"], b2.inputs["Normal"]); t.links.new(b2.outputs["Normal"], b.inputs["Normal"])
    mx = nw("ShaderNodeMix"); mx.data_type = "RGBA"; mx.inputs[6].default_value = (.12, .058, .022, 1); mx.inputs[7].default_value = (.93, .64, .30, 1); t.links.new(te.outputs["Color"], mx.inputs[0]); t.links.new(mx.outputs[2], b.inputs["Base Color"])
    no = nw("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 420; no.inputs["Detail"].default_value = 6; rr = nw("ShaderNodeMapRange"); rr.inputs[1].default_value = .3; rr.inputs[2].default_value = .75; rr.inputs[3].default_value = .13; rr.inputs[4].default_value = .27
    ge = nw("ShaderNodeTexCoord"); t.links.new(ge.outputs["Object"], no.inputs["Vector"]); t.links.new(no.outputs["Fac"], rr.inputs[0]); uv = nw("ShaderNodeUVMap"); sx = nw("ShaderNodeSeparateXYZ"); t.links.new(uv.outputs[0], sx.inputs[0]); inn = nw("ShaderNodeMath"); inn.operation = "LESS_THAN"; inn.inputs[1].default_value = .43; t.links.new(sx.outputs[1], inn.inputs[0])
    ad = nw("ShaderNodeMath"); ad.operation = "MULTIPLY_ADD"; ad.inputs[1].default_value = .20; t.links.new(inn.outputs[0], ad.inputs[0]); t.links.new(rr.outputs[0], ad.inputs[2]); t.links.new(ad.outputs[0], b.inputs["Roughness"])      # (the inside is brushed: it was never polished by wear)
    me.materials.append(m)
    tilt = math.radians(-11); ro.matrix_world = Matrix.Translation((0, .4 * mm, hw * math.cos(tilt) + (RI + THICK) * abs(math.sin(tilt)) - 1.1 * mm)) @ Matrix.Rotation(tilt, 4, "X") @ Matrix.Rotation(math.radians(-90 + 4), 4, "Z")
    return sc

def light(sc, name, loc, to, e, sx, sy, col=(1, 1, 1)):
    l = bpy.data.lights.new(name, "AREA"); l.shape = "RECTANGLE"; l.size, l.size_y, l.energy, l.color = sx, sy, e, col; o = bpy.data.objects.new(name, l); o.location = loc
    o.rotation_euler = (Vector(to) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o); return o
sc = build(); look = Vector((0, 1.6 * mm, 2.6 * mm))
light(sc, "back", (.03, .26, .15), look, .30, .30, .07, (.86, .92, 1)); light(sc, "side", (-.24, .03, .05), look, .07, .04, .22, (.9, .95, 1))
low = light(sc, "inside", (.035, -.19, .105), look, .14, .10, .05, (1, .96, .9))               # low, under the camera: into the far wall of the band, where the words are
key = light(sc, "key", (0, 0, .2), look, .75, .055, .13, (1, .95, .88))
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.010, .0105, .012, 1)
c = bpy.data.cameras.new("c"); c.lens = 100; c.sensor_width = 36; c.dof.use_dof = True; c.dof.aperture_fstop = 19.0; cam = bpy.data.objects.new("c", c); el = math.radians(41); cam.location = look + Vector((0, -math.cos(el), math.sin(el))) * .114
cam.rotation_euler = (look - cam.location).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(cam); sc.camera = cam
fo = bpy.data.objects.new("focus", None); fo.location = (0, RI * .80, 3.4 * mm); sc.collection.objects.link(fo); c.dof.focus_object = fo
sc.render.engine = "CYCLES"; sc.cycles.samples = 40 if QUICK else 72; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 6; sc.cycles.sample_clamp_indirect = 4
sc.render.resolution_x, sc.render.resolution_y = W, H; sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = float(arg("--ev", "0"))
yy, xx = np.mgrid[0:H, 0:W]; r = np.hypot((xx / W - .5) / .5, (yy / H - .5) / .5 * .96); al = np.clip((1.04 - r) / .34, 0, 1); al = al * al * (3 - 2 * al)      # its edges go off into the dark
for i in range(N):
    if "--only" in sys.argv and i + 1 not in [int(q) for q in arg("--only").split(",")]: continue
    u = i / (N - 1); a = math.radians(142 - 104 * u); key.location = look + Vector((math.cos(a) * .20, .075 + .03 * math.sin(u * math.pi), math.sin(a) * .17 + .03)); key.rotation_euler = (look - key.location).to_track_quat("-Z", "Y").to_euler()
    low.location = (-.045 + .115 * u, -.19, .105); low.rotation_euler = (look - low.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = f"{OUT}/Ring_{i + 1}.png"; bpy.ops.render.render(write_still=True)
    p = np.asarray(Image.open(sc.render.filepath).convert("RGB"), float) / 255; l = (p @ np.array((.3, .59, .11)))[..., None]; p = l + (p - l) * .72        # (quiet, as the game is; but it is gold)
    Image.fromarray((np.clip(np.dstack([p, al]), 0, 1) * 255 + .5).astype(np.uint8), "RGBA").save(sc.render.filepath, optimize=True)
print("ok")
