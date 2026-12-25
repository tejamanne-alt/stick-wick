#!/usr/bin/env python3
"""Box 417 on the viewing table, as he sees it (chapter 2), and what he takes out of it, each rendered as a photograph:

  Lid_00..30    the lid swinging up (the last: open, everything in it)        Taken_1..3   the pouch taken; the book too; the letter too
  Page_00..46   his black book open, a leaf turning from flat on the right to flat on the left: forty-one names in his hand
  Letter        the sheet he wrote to his lawyer      Deed   the deed to 14 Alder Lane      Ring   the box with the ring out of its pouch (the recap)
(Assets/Resources/Story/Box/*.jpg, 20:9, what matters kept clear of the bars and the lines of dialogue; shown by StoryBank's BoxGUI, and the recap.)

    BOX_FONTS=<dir of .ttf> python tools/blender/build_box.py box|ledger|letter|deed|ring [--only a,b] [--quick] [--out DIR]
Handwriting and type (all free faces, only used to make the pictures): Nothing You Could Do (his), Dawning of a New Day (Elena's), IM Fell English (print)."""
import sys, os, math
import numpy as np
import bpy, bmesh
from mathutils import Vector, Matrix
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
QUICK = "--quick" in sys.argv
arg = lambda n, d=None: sys.argv[sys.argv.index(n) + 1] if n in sys.argv else d
OUT = arg("--out", R + "/Assets/Resources/Story/Box"); os.makedirs(OUT, exist_ok=True)
ONLY = arg("--only"); ONLY = set(ONLY.split(",")) if ONLY else None
F = os.environ.get("BOX_FONTS", ".")
HIS, HERS, PRINT, PRINTSC = "NothingYouCouldDo.ttf", "DawningofaNewDay.ttf", "IMFeENrm28P.ttf", "IMFeENsc28P.ttf"
font = lambda f, s: ImageFont.truetype(f"{F}/{f}", int(s))
rng = np.random.default_rng(17)

# ================================================================ paper and ink
def fractal(h, w, cell, octv=5, gain=.55, seed=0):
    g = np.random.default_rng(seed); o = np.zeros((h, w)); a = 1.
    for _ in range(octv):
        n = (max(2, int(h / cell) + 2), max(2, int(w / cell) + 2)); im = Image.fromarray(g.random(n).astype(np.float32)).resize((w, h), Image.BICUBIC); o += a * np.asarray(im); a *= gain; cell = max(2, cell / 2)
    return (o - o.mean()) / o.std()
def paper(w, h, tone=(.80, .775, .70), age=1., seed=1):
    """A sheet's own colour (linear 0..1, h x w x 3): fibres, foxing, browned towards its edges."""
    y, x = np.mgrid[0:h, 0:w]; e = np.minimum.reduce([x, y, w - 1 - x, h - 1 - y]) / min(w, h)
    p = 1 + .025 * fractal(h, w, 260, 6, .6, seed) + .012 * fractal(h, w, 5, 2, .5, seed + 1) - age * .11 * np.exp(-e / .03) * (1 + .4 * fractal(h, w, 120, 4, .5, seed + 2)) - age * .05 * np.exp(-e / .16)
    c = p[..., None] * np.array(tone); g = np.random.default_rng(seed + 3)
    spots = np.zeros((h, w))
    for _ in range(int(34 * age)):
        cx, cy, r = g.random() * w, g.random() * h, g.exponential(.0035) * w + 2; s = np.s_[max(0, int(cy - 4 * r)):int(cy + 4 * r), max(0, int(cx - 4 * r)):int(cx + 4 * r)]; spots[s] += np.exp(-((x[s] - cx) ** 2 + (y[s] - cy) ** 2) / r ** 2) * g.uniform(.05, .28)
    return np.clip(c * (1 - np.clip(spots, 0, .5)[..., None] * np.array((.35, .6, .9))), .02, .95)
class Ink:
    """What is written on a sheet: a coverage map, laid into the paper."""
    def __init__(s, w, h): s.w, s.h = w, h; s.layers = []
    def layer(s): im = Image.new("L", (s.w, s.h), 0); return im, ImageDraw.Draw(im)
    def hand(s, x, y, words, f, size, ink=(.012, .013, .035), slant=0, seed=0, wide=None, anchor="ls", loose=1.):
        """By hand: each word a little off the line and off the last one's size, the ink running heavier and lighter."""
        g = np.random.default_rng(seed + len(words) * 7); im, _ = s.layer(); fo = font(f, size); sp = fo.getlength(" ") * .95; ws = words.split(" "); L = sum(fo.getlength(q) for q in ws) + sp * (len(ws) - 1); k = min(1., wide / L) if wide else 1.
        if anchor[0] == "m": x -= L * k / 2
        if anchor[0] == "r": x -= L * k
        for q in ws:
            f1 = font(f, size * k * (1 + g.normal(0, .022) * loose)); t = Image.new("L", (int(f1.getlength(q)) + int(size * 1.4), int(size * 3)), 0); ImageDraw.Draw(t).text((size * .6, size * 2), q, font=f1, fill=255, anchor="ls")
            t = t.rotate(g.normal(0, .55) * loose + slant, resample=Image.BICUBIC, center=(size * .6, size * 2)); im.paste(255, (int(x - size * .6), int(y - size * 2 + g.normal(0, size * .022) * loose)), t); x += f1.getlength(q) + sp * k * (1 + g.normal(0, .12) * loose)
        s.put(im.filter(ImageFilter.MaxFilter(3)), ink, .90, seed); return x
    def type(s, x, y, words, f, size, ink=(.03, .03, .032), anchor="ms", track=0., op=.86):
        im, d = s.layer(); fo = font(f, size)
        if track:
            L = sum(fo.getlength(c) + track * size for c in words) - track * size; x0 = x - L / 2 if anchor[0] == "m" else x
            for c in words: d.text((x0, y), c, font=fo, fill=255, anchor="ls"); x0 += fo.getlength(c) + track * size
        else: d.text((x, y), words, font=fo, fill=255, anchor=anchor)
        s.put(im, ink, op, 3)
    def put(s, im, ink, op=.85, seed=0, blur=.6): a = np.asarray(im.filter(ImageFilter.GaussianBlur(blur)), float) / 255; n = fractal(s.h, s.w, 60, 4, .6, seed + 50); s.layers.append((np.clip(a * op * (1 + .16 * n), 0, .97), np.array(ink)))
    def on(s, base):
        for a, c in s.layers: base = base * (1 - a[..., None]) + c * a[..., None]
        return base

# ================================================================ the studio
def start():
    bpy.ops.wm.read_factory_settings(use_empty=True); return bpy.context.scene
def img(name, a):
    h, w = a.shape[:2]; a = np.dstack([a] * 3) if a.ndim == 2 else a; im = bpy.data.images.new(name, w, h, float_buffer=True, is_data=True); im.pixels.foreach_set(np.dstack([a, np.ones((h, w))]).astype(np.float32)[::-1].ravel()); im.update(); im.pack(); return im
class Mat:
    def __init__(s, n, base=(.5, .5, .5), rough=.6, metal=0., sheen=0., spec=.5, coat=0.):
        s.m = bpy.data.materials.new(n); s.m.use_nodes = True; s.t = s.m.node_tree; s.b = next(x for x in s.t.nodes if x.type == "BSDF_PRINCIPLED"); b = s.b.inputs
        b["Base Color"].default_value = (*base, 1); b["Roughness"].default_value = rough; b["Metallic"].default_value = metal; b["Sheen Weight"].default_value = sheen; b["Specular IOR Level"].default_value = spec; b["Coat Weight"].default_value = coat; s.co = s.n("ShaderNodeTexCoord"); s.nrm = None
    def n(s, k, **q):
        x = s.t.nodes.new(k)
        for a, v in q.items(): setattr(x, a, v)
        return x
    def link(s, a, b): s.t.links.new(a, b)
    def picture(s, im, to="Base Color"): x = s.n("ShaderNodeTexImage", interpolation="Cubic", extension="EXTEND"); x.image = im; s.link(x.outputs["Color"], s.b.inputs[to]); return x
    def noise(s, scale, detail=6, rough=.6, stretch=(1, 1, 1), space="Object"):
        mp = s.n("ShaderNodeMapping"); mp.inputs["Scale"].default_value = stretch; s.link(s.co.outputs[space], mp.inputs[0]); x = s.n("ShaderNodeTexNoise"); x.inputs["Scale"].default_value = scale; x.inputs["Detail"].default_value = detail; x.inputs["Roughness"].default_value = rough; s.link(mp.outputs[0], x.inputs["Vector"]); return x.outputs["Fac"]
    def ramp(s, fac, stops):
        r = s.n("ShaderNodeValToRGB"); e = r.color_ramp.elements; e[0].position, e[0].color = stops[0][0], (*stops[0][1], 1); e[1].position, e[1].color = stops[-1][0], (*stops[-1][1], 1)
        for p, c in stops[1:-1]: k = e.new(p); k.color = (*c, 1)
        s.link(fac, r.inputs[0]); return r.outputs[0]
    def bump(s, h, dist, strength=1.):
        x = s.n("ShaderNodeBump"); x.inputs["Distance"].default_value = dist; x.inputs["Strength"].default_value = strength; s.link(h, x.inputs["Height"])
        if s.nrm: s.link(s.nrm, x.inputs["Normal"])
        s.nrm = x.outputs[0]; s.link(s.nrm, s.b.inputs["Normal"]); return s
    def mix(s, fac, a, b):
        x = s.n("ShaderNodeMix", data_type="RGBA")
        for i, v in ((6, a), (7, b)):
            if isinstance(v, tuple): x.inputs[i].default_value = (*v, 1)
            else: s.link(v, x.inputs[i])
        s.link(fac, x.inputs[0]); return x.outputs[2]
def add(name, me, m, at=None):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); me.materials.append(m.m if isinstance(m, Mat) else m)
    if at is not None: o.matrix_world = at
    return o
def grid(name, X, Y, Z, m, uv=True, smooth=True, at=None):
    """A sheet from its points' own arrays (rows x columns); its picture's foot is the first row."""
    r, c = X.shape; me = bpy.data.meshes.new(name); i = (np.arange(r - 1)[:, None] * c + np.arange(c - 1)[None]).ravel(); f = np.c_[i, i + 1, i + c + 1, i + c]
    me.from_pydata(np.c_[X.ravel(), Y.ravel(), Z.ravel()].tolist(), [], f.tolist()); me.polygons.foreach_set("use_smooth", np.full(len(f), smooth))
    if uv: U, V = np.meshgrid(np.linspace(0, 1, c), np.linspace(0, 1, r)); q = np.stack([U.ravel(), V.ravel()], 1); me.uv_layers.new(name="uv").data.foreach_set("uv", q[f.ravel()].astype(np.float32).ravel())
    return add(name, me, m, at)
def block(name, c, s, m, bevel=.0008, seg=3, at=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(s) * .49), segments=seg, affect="EDGES", profile=.5)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool)); o = add(name, me, m, at); return o
def tube(name, pts, r, m, res=5, closed=False):
    cu = bpy.data.curves.new(name, "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = res; sp = cu.splines.new("POLY"); sp.points.add(len(pts) - 1); sp.points.foreach_set("co", np.c_[np.asarray(pts, float), np.ones(len(pts))].astype(np.float32).ravel()); sp.use_cyclic_u = closed; cu.materials.append(m.m); o = bpy.data.objects.new(name, cu); bpy.context.scene.collection.objects.link(o); return o
def light(loc, to, e, sx, sy, col=(1, 1, 1)):
    l = bpy.data.lights.new("l", "AREA"); l.shape = "RECTANGLE"; l.size, l.size_y, l.energy, l.color = sx, sy, e, col; o = bpy.data.objects.new("l", l); o.location = loc; o.rotation_euler = (Vector(to) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); bpy.context.scene.collection.objects.link(o); return o
def desk():
    """The viewing table: a dark leather top, worn, its grain catching the lamp."""
    m = Mat("desk", (.03, .028, .027), .5, spec=.4); v = m.n("ShaderNodeTexVoronoi"); v.inputs["Scale"].default_value = 620; m.link(m.co.outputs["Object"], v.inputs["Vector"]); m.link(m.ramp(m.noise(6, 8, .65), [(.3, (.018, .017, .0165)), (.55, (.036, .033, .031)), (.8, (.062, .056, .051))]), m.b.inputs["Base Color"])
    rr = m.n("ShaderNodeMapRange"); rr.inputs[3].default_value = .36; rr.inputs[4].default_value = .66; m.link(m.noise(14, 7, .6), rr.inputs[0]); m.link(rr.outputs[0], m.b.inputs["Roughness"]); m.bump(v.outputs["Distance"], .00035, .5).bump(m.noise(40, 6), .0004, .4)
    me = bpy.data.meshes.new("desk"); me.from_pydata([(-2, -2, 0), (2, -2, 0), (2, 2, 0), (-2, 2, 0)], [], [(0, 1, 2, 3)]); return add("desk", me, m)
def shoot(name, w, h, cam, look, lens, spp, fstop=None, focus=None, ev=0., blur=False):
    sc = bpy.context.scene; c = bpy.data.cameras.new("c"); c.lens = lens; c.sensor_width = 36; o = bpy.data.objects.new("c", c); o.location = cam; o.rotation_euler = (Vector(look) - Vector(cam)).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o); sc.camera = o
    if fstop: c.dof.use_dof = True; c.dof.aperture_fstop = fstop; c.dof.focus_distance = (Vector(focus or look) - Vector(cam)).length
    if not sc.world: wd = bpy.data.worlds.new("w"); sc.world = wd; wd.use_nodes = True; wd.node_tree.nodes["Background"].inputs[0].default_value = (.016, .017, .02, 1)
    sc.render.engine = "CYCLES"; sc.cycles.samples = 24 if QUICK else spp; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 6; sc.cycles.sample_clamp_indirect = 4; k = .5 if QUICK else 1; sc.render.resolution_x, sc.render.resolution_y = int(w * k), int(h * k)
    sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = ev; p = f"/tmp/box_{name}.png"; sc.render.filepath = p; bpy.ops.render.render(write_still=True); bpy.data.objects.remove(o)
    a = np.asarray(Image.open(p).convert("RGB"), float) / 255; l = (a @ np.array((.3, .59, .11)))[..., None]; a = l + (a - l) * .78                    # (quiet, as the game is)
    Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f"{OUT}/{name}.jpg", quality=93, subsampling=0); os.remove(p); print("made", name, flush=True)
want = lambda n: ONLY is None or n in ONLY

# ================================================================ the sheets
def leaf_grid(w, h, n=(60, 80), folds=(), lift=.0, seed=0, curl=.002):
    """A sheet lying on the table: its creases (across, at parts of its height), the corners not quite down."""
    X, Y = np.meshgrid(np.linspace(-w / 2, w / 2, n[1]), np.linspace(-h / 2, h / 2, n[0])); Z = np.full_like(X, .0006 + lift); v = (Y + h / 2) / h; u = X / w
    for i, f in enumerate(folds): Z += .0032 * np.exp(-np.abs(v - f) / .055) * (1 if i % 2 == 0 else .55)
    Z += curl * (np.abs(u) * 2) ** 3 * (np.abs(v - .5) * 2) ** 2 + .0006 * np.sin(u * 7 + seed) * np.sin(v * 5 + seed * 2) + .0005; return X, Y, Z
def paper_mat(name, a, rough=.78, folds=(), seed=0):
    m = Mat(name, rough=rough, spec=.25); m.picture(img(name, a)); m.bump(m.noise(900, 4, .7), .00005, .5).bump(m.noise(45, 5, .6), .0005, .35); return m
def crease(a, folds, w=.0022):
    h = a.shape[0]; y = np.arange(h)[:, None] / h
    for f in folds: d = y - (1 - f); a = a * (1 - .20 * np.exp(-(d / w) ** 2) - .05 * np.exp(-np.abs(d) / .02))[..., None] + .07 * np.exp(-((d - w * 2) / w) ** 2)[..., None]
    return a

LETTER = [("To my lawyer.", .150, .072), ("If you're reading this, I'm dead.", .340, .088), ("Give the book to the police.", .500, .088), ("They'll come for E.", .660, .088), ("Get them out.", .855, .118)]
def letter_art():
    w, h = 2400, 1640; a = crease(paper(w, h, (.86, .80, .665), .8, 5), (1 / 3, 2 / 3)); k = Ink(w, h)
    for i, (s, y, z) in enumerate(LETTER): k.hand(w * .5, h * y + h * z * .32, s, HIS, h * z * 1.28, seed=20 + i, anchor="ms", wide=w * .86)
    im, d = k.layer(); y = h * .925; d.line([(w * .33, y + 6), (w * .5, y), (w * .665, y - 9)], fill=230, width=7); k.put(im, (.012, .013, .035), .8, 4)      # that line, underlined
    return k.on(a)
def deed_art():
    w, h = 2400, 1820; a = crease(paper(w, h, (.82, .74, .575), 1.25, 9), (1 / 3, 2 / 3)); k = Ink(w, h); im, d = k.layer(); g = w * .03
    d.rectangle([g, g, w - g, h - g], outline=235, width=9); d.rectangle([g + 20, g + 20, w - g - 20, h - g - 20], outline=200, width=3)
    for cx, cy in ((g + 10, g + 10), (w - g - 10, g + 10), (g + 10, h - g - 10), (w - g - 10, h - g - 10)):
        for q in range(8): t = q * math.pi / 4; d.ellipse([cx + math.cos(t) * 26 - 15, cy + math.sin(t) * 26 - 15, cx + math.cos(t) * 26 + 15, cy + math.sin(t) * 26 + 15], outline=210, width=3)
    k.put(im, (.035, .034, .034), .85, 1)
    k.type(w / 2, h * .165, "Deed of Property", PRINTSC, h * .098, track=.05); im, d = k.layer(); d.line([(w * .36, h * .192), (w * .64, h * .192)], fill=220, width=4); d.polygon([(w * .5, h * .183), (w * .512, h * .192), (w * .5, h * .201), (w * .488, h * .192)], fill=230); k.put(im, (.035, .034, .034), .85, 1)
    small = ["THIS INDENTURE witnesseth that for good and valuable consideration, the receipt whereof is hereby acknowledged,", "the Vendor doth grant, bargain, sell and convey unto the Purchasers, their heirs and assigns for ever, all that", "messuage and dwelling, with the garden, walls, ways and appurtenances thereto belonging, being"]
    for i, q in enumerate(small): k.type(w / 2, h * (.247 + i * .033), q, PRINT, h * .0232, op=.8)
    k.type(w / 2, h * .372, "the house known as", PRINTSC, h * .038, track=.06); k.type(w / 2, h * .487, "14 Alder Lane", PRINTSC, h * .125, track=.03)
    small = ["To have and to hold the same unto the said Purchasers as joint tenants, free from all incumbrances,", "in witness whereof the parties have hereunto set their hands the day first above written."]
    for i, q in enumerate(small): k.type(w / 2, h * (.562 + i * .033), q, PRINT, h * .0232, op=.8)
    im, d = k.layer()
    for x0 in (.105, .625): d.line([(w * x0, h * .835), (w * (x0 + .27), h * .835)], fill=190, width=3)
    k.put(im, (.035, .034, .034), .8, 1); k.type(w * .24, h * .872, "Purchaser", PRINTSC, h * .026, op=.7); k.type(w * .76, h * .872, "Purchaser", PRINTSC, h * .026, op=.7)
    k.hand(w * .76, h * .822, "Elena", HERS, h * .125, (.012, .013, .04), 3, 31, anchor="ms")
    im, d = k.layer(); s = [(0, .2), (.1, .95), (.16, .15), (.27, .6), (.33, .2), (.44, .5), (.5, .22), (.62, .42), (.7, .25), (1, .55)]; pt = np.array(s, float); q = np.linspace(0, len(pt) - 1, 260); from_ = lambda c: np.interp(q, range(len(pt)), pt[:, c]); sm = lambda v: np.convolve(np.pad(v, 9, mode="edge"), np.hanning(19) / np.hanning(19).sum(), "valid")
    xs, ys = w * .13 + sm(from_(0)) * w * .215, h * .826 - sm(from_(1)) * h * .085                                        # his: a scrawl nobody could read
    for i in range(len(xs) - 1): d.line([(xs[i], ys[i]), (xs[i + 1], ys[i + 1])], fill=245, width=int(7 + 4 * math.sin(i * .11)))
    k.put(im, (.012, .013, .035), .85, 8, .9)
    st = Image.new("L", (760, 760), 0); d = ImageDraw.Draw(st)                                                             # the registry's stamp, not quite square to the page, not evenly inked
    for r, t in ((360, 12), (336, 4), (218, 5)): d.ellipse([380 - r, 380 - r, 380 + r, 380 + r], outline=235, width=t)
    fo = font(PRINTSC, 82)
    for word, a0, sg in (("LAND REGISTRY", -90, 1), ("COUNTY OFFICE", 90, -1)):
        for i, ch in enumerate(word):
            t = math.radians(a0 + sg * (i - (len(word) - 1) / 2) * 13.2); g2 = Image.new("L", (130, 130), 0); ImageDraw.Draw(g2).text((65, 65), ch, font=fo, fill=235, anchor="mm"); g2 = g2.rotate(-math.degrees(t) - 90 * sg, resample=Image.BICUBIC); st.paste(235, (int(380 + 278 * math.cos(t) - 65), int(380 + 278 * math.sin(t) - 65)), g2)
    d.rectangle([92, 326, 668, 434], fill=0); d.rectangle([92, 326, 668, 434], outline=235, width=7); d.text((380, 382), "REGISTERED", font=font(PRINTSC, 104), fill=240, anchor="mm")
    st = np.asarray(st, float) / 255 * np.clip(.72 + .30 * fractal(760, 760, 90, 5, .65, 4), .12, 1); im = Image.new("L", (w, h), 0); t = Image.fromarray((st * 255).astype(np.uint8)).resize((int(h * .27),) * 2, Image.LANCZOS).rotate(11, resample=Image.BICUBIC, expand=True); im.paste(t, (int(w * .5 - t.width / 2), int(h * .775 - t.height / 2))); k.put(im, (.10, .045, .06), .78, 6)
    return k.on(a)
OLD = ["03.02|K. Adler|the docks|40", "17.04|R. Moss|Hotel Lark|25", "09.06|T. Vance|his car|30", "22.08|S. Orlov|the bridge|50", "11.11|P. Kane|the opera|35", "30.12|M. Holt|at home|20", "14.01|D. Gray|the station|45", "02.03|L. Finch|the casino|60", "19.05|A. Strom|the yard|30", "28.07|J. Lowe|his office|40", "06.09|E. Nash|the river|25"]
MORE = ["21.01|B. Crane|the garage|30", "08.02|H. Voigt|the baths|35", "27.03|C. Marsh|pier nine|20", "12.05|G. Pell|the market|25", "30.06|N. Ferro|the quarry|40", "04.08|W. Dunn|a payphone|20", "19.09|I. Sable|the club|55", "25.10|O. Reyn|the lift|30", "07.12|F. Hale|the chapel|45", "16.01|T. Brandt|the ferry|35", "05.03|V. Koss|the kitchen|30", "24.04|J. Merrow|the depot|25", "13.06|A. Quill|the archive|40", "29.07|R. Tarn|the tunnel|30", "10.09|S. Boyle|the track|35", "01.11|L. Weir|the stairs|20", "18.12|D. Rusk|the hotel|50", "09.02|P. Lang|the clinic|45", "26.03|K. Stone|the ferry|30", "15.05|M. Vane|the roof|60", "03.07|C. Dray|the arcade|25", "21.08|H. Flint|the barge|35", "08.10|E. Crowe|the gallery|55", "27.11|B. Locke|the lodge|40", "12.01|G. Thorne|the airfield|65", "06.02|N. Ash|the cellar|30", "23.04|W. Pike|the bridge|35", "17.06|J. Harker|the station|40", "31.07|R. Coyle|his boat|45", "20.09|T. Isley|the vault|70"]
ROWS = OLD[:6] + MORE[:14] + OLD[6:] + MORE[14:]                                  # forty-one
PG = (.158, .225)                                                              # a leaf
def ledger_page(i):
    """Page i (0..3) of the ledger: ruled, ten jobs in his hand, a sum and V. to each; the last has the forty-first and what he wrote under it."""
    w, h = 1580, 2250; a = paper(w, h, (.84, .775, .635), .75, 60 + i); k = Ink(w, h); im, d = k.layer(); top, step = .118, .0735; n = 11
    for r in range(n + 1): y = h * (top + r * step); d.line([(w * .035, y), (w * .965, y)], fill=120, width=3)
    k.put(im, (.12, .16, .24), .55, 1); im, d = k.layer(); cols = (.115, .27, .55, .80, .895)
    for x in cols: d.line([(w * x, h * .055), (w * x, h * .955)], fill=130, width=3)
    k.put(im, (.30, .10, .10), .5, 1)
    for x, s in zip((.075, .192, .41, .675, .848, .93), ("No.", "Date", "Name", "Where", "Sum", "By")): k.type(w * x, h * .098, s, PRINT, h * .021, op=.6)
    st = [0, 10, 20, 30][i]
    for r, q in enumerate(ROWS[st:st + (11 if i == 3 else 10)]):
        date, name, where, much = q.split("|"); y = h * (top + (r + 1) * step - .017); z = h * .0365; sd = 100 * i + r * 9; ink = ((.012, .013, .035), (.02, .018, .02), (.012, .02, .05))[(st + r) // 7 % 3]
        k.hand(w * .075, y, str(st + r + 1), HIS, z * .92, ink, seed=sd, anchor="ms", wide=w * .062); k.hand(w * .192, y, date, HIS, z * .92, ink, seed=sd + 1, anchor="ms", wide=w * .135); k.hand(w * .285, y, name, HIS, z * 1.12, ink, seed=sd + 2, wide=w * .255); k.hand(w * .563, y, where, HIS, z, ink, seed=sd + 3, wide=w * .228); k.hand(w * .848, y, much, HIS, z, ink, seed=sd + 4, anchor="ms"); k.hand(w * .93, y, "V.", HIS, z * 1.18, ink, seed=sd + 5, anchor="ms")
    if i == 3: k.hand(w * .5, h * .968, "41. I'm out.", HIS, h * .054, (.26, .012, .016), 2, 77, anchor="ms")
    return k.on(a)

# ================================================================ the things
def pouch(at):
    m = Mat("velvet", (.020, .020, .026), .9, sheen=1., spec=.1); m.b.inputs["Sheen Roughness"].default_value = .35; m.b.inputs["Sheen Tint"].default_value = (.75, .77, .85, 1); m.bump(m.noise(2600, 3, .7), .0003, .8).bump(m.noise(60, 5, .55), .003, .35)
    # a soft bag lying on its side: full at its foot, drawn in to the neck, its mouth frilled open past the cord
    n, k = 260, 70; A = np.linspace(0, 2 * math.pi, n); S = np.linspace(0, 1, k); rad = np.interp(S, [0, .03, .10, .28, .46, .60, .70, .76, .82, .90, 1], [.0005, .016, .032, .0425, .0385, .0245, .0125, .0098, .0135, .0205, .0265]); ln = np.interp(S, [0, .03, .10, .28, .46, .60, .70, .76, .82, .90, 1], [0, .0015, .008, .032, .060, .079, .089, .094, .1005, .110, .121])
    a, s = np.meshgrid(A, S); g = np.clip((s - .30) / .42, 0, 1); f = 1 + g * .20 * np.sin(a * 12 + 1.6 * np.sin(a * 3)) + g * .08 * np.sin(a * 23 + 2) + .06 * np.sin(a * 2 + s * 5) + .035 * np.sin(a * 5 + s * 9 + 1); rr = rad[:, None] * f; L = ln[:, None] + .004 * g * np.sin(a * 7 + 1)
    X = L - .055; Y = rr * np.cos(a) * 1.10 + .010 * np.sin(s * 3.2); Z = rr * np.sin(a); flat = .55 + .45 * np.clip((s - .5) / .3, 0, 1); Z = Z * flat; mid = np.interp(S, [0, .28, .62, .76, 1], [.021, .023, .018, .014, .017])[:, None]; Z = np.maximum(Z + mid, .0012 + .0012 * np.sin(a * 5) ** 2)
    o = grid("pouch", X, Y, Z, m, at=at); c = Mat("cord", (.10, .097, .09), .6, sheen=.6); t = np.linspace(0, 1, 400); parts = [o]
    for ph in (0, math.pi):                                                     # the drawstring: twice round the neck, its two ends let fall
        q = t * 2 * math.pi * 2; ring = np.c_[.0395 + .0016 * np.sin(q / 2) + .0006 * np.cos(q * 40 + ph), .0118 * np.cos(q) + .004, .0118 * np.sin(q) * .96 + .0145]; parts.append(tube("cord", ring, .0009, c, 3)); parts[-1].matrix_world = at
    for sg, bend in ((1, .7), (-1, 1.2)):
        p = np.c_[.040 + .030 * t * np.cos(t * bend) + .012 * t * t, .016 * sg + sg * .055 * t + .010 * np.sin(t * 6) * t, np.maximum(.0135 * (1 - t * 3), .0016)]; parts.append(tube("end", p, .0011, c, 3)); parts[-1].matrix_world = at
    return parts
def ledger_shut(at):
    lea = Mat("leather", (.014, .0135, .014), .42, spec=.5); v = lea.n("ShaderNodeTexVoronoi"); v.inputs["Scale"].default_value = 900; lea.link(lea.co.outputs["Object"], v.inputs["Vector"]); lea.bump(v.outputs["Distance"], .0004, .55).bump(lea.noise(70, 6), .0006, .4); lea.link(lea.ramp(lea.noise(38, 8, .7), [(.35, (.011, .011, .0115)), (.62, (.022, .021, .021)), (.78, (.070, .062, .055))]), lea.b.inputs["Base Color"])
    pg = Mat("edges", (.55, .52, .44), .85); w = pg.n("ShaderNodeTexWave", bands_direction="Z"); w.inputs["Scale"].default_value = 260; w.inputs["Distortion"].default_value = 1.2; pg.link(pg.co.outputs["Object"], w.inputs["Vector"]); pg.link(pg.ramp(w.outputs["Fac"], [(0, (.30, .28, .23)), (1, (.60, .57, .49))]), pg.b.inputs["Base Color"])
    W, H, T = .172, .236, .034; o = [block("pages", (.003, 0, T / 2 + .0035), (W - .012, H - .010, T - .002), pg, .001, at=at), block("under", (0, 0, .0018), (W, H, .0034), lea, .0016, at=at), block("cover", (0, 0, T + .0052), (W, H, .0036), lea, .0017, 4, at=at), block("spine", (-W / 2 - .0005, 0, (T + .007) / 2), (.008, H, T + .0068), lea, .0036, 5, at=at)]
    for y in (-.082, -.03, .03, .082): o.append(block("band", (-W / 2 - .0036, y, (T + .007) / 2), (.0045, .008, T - .002), lea, .002, 4, at=at))
    el = Mat("elastic", (.03, .03, .032), .8, sheen=.4); el.bump(el.noise(1500, 2), .0002, .6); o.append(block("elastic", (.058, 0, T + .0078), (.0075, H + .003, .0011), el, .0005, at=at)); o.append(block("elastic", (.058, H / 2 + .0009, T / 2 + .004), (.0075, .0011, T + .0075), el, .0005, at=at)); o.append(block("elastic", (.058, -H / 2 - .0009, T / 2 + .004), (.0075, .0011, T + .0075), el, .0005, at=at))
    rb = Mat("marker", (.10, .095, .09), .5, sheen=.7); t = np.linspace(0, 1, 40); X, Y = np.meshgrid(np.linspace(-.003, .003, 5), t); o.append(grid("marker", X - .02 + .006 * np.sin(Y * 4), -H / 2 - Y * .045, np.maximum(.020 * (1 - Y * 1.6), .0010 + .0006 * np.sin(Y * 9)), rb, at=at)); return o
def envelope(at):
    w, h = 1500, 760; k = Ink(w, h); a = paper(w, h, (.84, .775, .635), 1., 14); k.hand(w * .5, h * .56, "to my lawyer", HIS, h * .17, seed=5, anchor="ms"); a = k.on(a); im = Image.new("L", (w, h), 0); d = ImageDraw.Draw(im); d.line([(0, 0), (w * .5, h * .50), (w, 0)], fill=70, width=5); a = a * (1 - np.asarray(im.filter(ImageFilter.GaussianBlur(3)), float)[..., None] / 255 * .35)      # its flap, felt through it
    m = paper_mat("envelope", a, .72); X, Y, Z = leaf_grid(.222, .112, seed=3, curl=.0022); o = grid("envelope", X, Y, Z + .0022 * np.exp(-((X / .07) ** 2 + (Y / .035) ** 2)) + .0012, m, at=at); return [o, block("body", (0, 0, .0009), (.2215, .1115, .0014), m, .0004, at=at)]
def deed_folded(at):
    w, h = 1500, 780; k = Ink(w, h); a = paper(w, h, (.72, .64, .49), 1.4, 23); im, d = k.layer(); d.rectangle([40, 40, w - 40, h - 40], outline=215, width=7); d.rectangle([56, 56, w - 56, h - 56], outline=180, width=2); k.put(im, (.035, .034, .034), .8); k.type(w / 2, h * .47, "Deed of Property", PRINTSC, h * .17, track=.05); k.type(w / 2, h * .66, "14 Alder Lane", PRINT, h * .085, op=.7); m = paper_mat("deedface", k.on(a), .8)
    o = []
    for i in range(3): X, Y, Z = leaf_grid(.252 - .0008 * i, .130 - .0012 * i, seed=i + 5, curl=.0035); o.append(grid("deed", X, Y, Z + .0012 * (2 - i) + .0010 * (np.abs(Y) / .065) ** 4, m, at=at @ Matrix.Translation((0, .0012 * i, 0))))
    return o
STEEL_IN, BX, BY, BZ = None, .60, .43, .165
def steel(name, dark=1.):
    """A deposit box's steel: grey paint, rubbed through to bright metal at its edges and along its scratches."""
    m = Mat(name, (.12, .125, .13), .5, spec=.5); geo = m.n("ShaderNodeNewGeometry"); wear = m.n("ShaderNodeMath", operation="ADD"); cr = m.n("ShaderNodeMapRange"); cr.inputs[1].default_value = .515; cr.inputs[2].default_value = .58; m.link(geo.outputs["Pointiness"], cr.inputs[0]); m.link(cr.outputs[0], wear.inputs[0])
    sc = m.n("ShaderNodeMapRange"); sc.inputs[1].default_value = .70; sc.inputs[2].default_value = .76; m.link(m.noise(26, 9, .75, (1, 14, 1)), sc.inputs[0]); s2 = m.n("ShaderNodeMath", operation="MULTIPLY"); s2.inputs[1].default_value = .75; m.link(sc.outputs[0], s2.inputs[0]); m.link(s2.outputs[0], wear.inputs[1]); wear.use_clamp = True
    paint = m.ramp(m.noise(7, 8, .65), [(.3, tuple(q * dark for q in (.070, .073, .077))), (.55, tuple(q * dark for q in (.115, .119, .124))), (.8, tuple(q * dark for q in (.155, .158, .162)))]); m.link(m.mix(wear.outputs[0], paint, (.50, .49, .47)), m.b.inputs["Base Color"]); m.link(wear.outputs[0], m.b.inputs["Metallic"])
    rr = m.n("ShaderNodeMapRange"); rr.inputs[3].default_value = .34; rr.inputs[4].default_value = .60; m.link(m.noise(18, 6), rr.inputs[0]); m.link(rr.outputs[0], m.b.inputs["Roughness"]); m.bump(m.noise(520, 3, .5), .00025, .5).bump(m.noise(9, 4), .0012, .25); return m
def box(angle, state):
    st, ins = steel("steel"), steel("inside", .62); t = .0022; o = []
    felt = Mat("felt", (.028, .029, .031), .95, sheen=.5); felt.bump(felt.noise(1800, 3, .7), .0004, .8); o.append(block("floor", (0, 0, .004), (BX - .004, BY - .004, .0018), felt, .0004)); o.append(block("base", (0, 0, .002), (BX, BY, .003), st, .0008))
    for sy in (-1, 1): o.append(block("side", (0, sy * (BY / 2 - t / 2), BZ / 2), (BX, t, BZ), ins, .0007)); o.append(block("rim", (0, sy * (BY / 2 - .0035), BZ + .0002), (BX, .0075, .0034), st, .0016, 4))
    for sx in (-1, 1): o.append(block("end", (sx * (BX / 2 - t / 2), 0, BZ / 2), (t, BY, BZ), ins, .0007)); o.append(block("rim", (sx * (BX / 2 - .0035), 0, BZ + .0002), (.0075, BY, .0034), st, .0016, 4))
    for sx in (-1, 1):
        for sy in (-1, 1): o.append(tube("weld", [(sx * (BX / 2 - .0035), sy * (BY / 2 - .0035), z) for z in np.linspace(.005, BZ - .004, 12)], .0017, ins, 3))
    # the lid, on a long hinge at its far end (his left): a shallow tray, a rib pressed across it, a pull
    piv = Matrix.Translation((-BX / 2 + .001, 0, BZ + .004)); M = piv @ Matrix.Rotation(-angle, 4, "Y"); lid = lambda n, c, s, m, b=.0008, g=3: o.append(block(n, c, s, m, b, g, at=M)); L = BX + .006
    lid("top", (L / 2, 0, .0022), (L, BY + .010, .0020), st, .0009, 4)
    for sy in (-1, 1): lid("skirt", (L / 2, sy * (BY / 2 + .0042), -.0070), (L, .0018, .0175), st)
    lid("skirt", (L - .0009, 0, -.0070), (.0018, BY + .010, .0175), st)
    for x in (.13, .30, .47): lid("rib", (x, 0, .0040), (.016, BY - .05, .0030), st, .0014, 4); lid("ribin", (x, 0, .0006), (.020, BY - .04, .0012), ins, .0005)
    cu = np.linspace(0, math.pi, 24); h = tube("pull", [(L - .055 + 0 * a, .038 * math.cos(a), .0032 + .013 * min(1, 1.6 * math.sin(a))) for a in cu], .0026, st, 6); h.matrix_world = M; o.append(h)
    o.append(tube("hinge", [(-BX / 2 - .0005, y, BZ + .0034) for y in np.linspace(-BY / 2 + .01, BY / 2 - .01, 40)], .0032, st, 5))
    for y in np.arange(-BY / 2 + .03, BY / 2 - .02, .032): o.append(tube("knuckle", [(-BX / 2 - .0005, y, BZ + .0034), (-BX / 2 - .0005, y + .0008, BZ + .0034)], .0037, ins, 4))
    card = Ink(700, 300); ca = paper(700, 300, (.74, .72, .64), 1., 40); im, d = card.layer(); d.rectangle([14, 14, 686, 286], outline=200, width=5); card.put(im, (.04, .04, .04)); card.type(350, 118, "Meridian Trust", PRINTSC, 62, track=.05); card.type(350, 238, "417", PRINT, 124, track=.1)      # the bank's card, inside the lid
    if angle > .3: X, Y, Z = leaf_grid(.105, .045, (12, 12), curl=.0004); grid("card", X, Y, Z, paper_mat("card", card.on(ca)), at=M @ Matrix.Translation((.215, 0, -.0008)) @ Matrix.Rotation(math.pi, 4, "Y") @ Matrix.Rotation(-math.pi / 2, 4, "Z"))
    z = .0052; at = lambda x, y, r: Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(r), 4, "Z")
    if angle > .02:
        deed_folded(at(.140, -.055, -5))
        if state < 3: e = envelope(at(.150, -.040, 4) @ Matrix.Translation((0, 0, .0062)))
        if state < 2: ledger_shut(at(-.150, -.012, 7))
        if state < 1: pouch(at(.105, .118, 158))
def studio_box():
    desk(); light((-.62, .52, .66), (0, .02, .06), 6.6, .34, .12, (1, .90, .76)); light((.35, .75, .95), (.05, 0, .05), 2.2, .7, .35, (.80, .88, 1)); light((.75, -.75, .55), (.1, 0, .08), 1.5, .5, .25, (.88, .93, 1)); light((0, -.22, 1.45), (0, 0, 0), 3.2, .5, .35)
def do_box():
    N = 31
    for i in range(N + 3):
        n = f"Lid_{i:02d}" if i < N else f"Taken_{i - N + 1}"
        if not want(n): continue
        start(); u = min(1, i / (N - 1)); u = u * u * (3 - 2 * u); studio_box(); box(math.radians(112) * u, max(0, i - N + 1)); still = i in (0,) or i >= N - 1; shoot(n, 2560 if still else 1600, 1152 if still else 720, (.03, -.55, 1.42), (.012, .012, .050), 34, 36 if still else 20, 11, (.02, 0, .05), .75)

# ================================================================ the ledger, open
def studio_flat(warm=(1, .92, .80)): desk(); light((-.50, .42, .55), (0, 0, 0), 3.4, .30, .16, warm); light((.55, .35, .9), (0, 0, 0), 1.5, .7, .5, (.84, .90, 1)); light((.1, -.6, .8), (0, 0, 0), .55, .6, .4, (.9, .94, 1))
def profile(s, W, T):
    """The open book's page, from the gutter out: it rises off the spine, over, and lies down to the fore-edge (x, z at arc s 0..1)."""
    x = s * W * .985; return x, T * (1 - np.exp(-s / .055)) * (1 - .22 * s ** 2) + .006 * np.exp(-((s - .16) / .13) ** 2)
def do_ledger():
    W, H = PG; N = 47; art = [ledger_page(i) for i in range(4)]; T = (.0150, .0115)
    for f in range(N):
        n = f"Page_{f:02d}"
        if not want(n): continue
        start(); studio_flat(); p = f / (N - 1); im = [img(f"p{i}", a) for i, a in enumerate(art)]
        def pm(i): m = Mat(f"pg{i}", rough=.8, spec=.2); m.picture(im[i]); m.bump(m.noise(850, 4, .7), .00005, .5).bump(m.noise(30, 5, .6), .0007, .35); return m
        lea = Mat("leather", (.014, .0135, .014), .42); lea.bump(lea.noise(500, 4), .0005, .6); block("board", (0, 0, .0020), (W * 2 + .022, H + .014, .0036), lea, .0017, 4)
        S = np.linspace(0, 1, 90); V = np.linspace(-H / 2, H / 2, 24)
        edge = Mat("edges", (.5, .47, .4), .85); wv = edge.n("ShaderNodeTexWave", bands_direction="Z"); wv.inputs["Scale"].default_value = 330; wv.inputs["Distortion"].default_value = 1.5; edge.link(edge.co.outputs["Object"], wv.inputs["Vector"]); edge.link(edge.ramp(wv.outputs["Fac"], [(0, (.26, .24, .20)), (1, (.58, .55, .47))]), edge.b.inputs["Base Color"])
        for sg, pg, t in ((-1, 0, T[0]), (1, 3, T[1])):
            x, z = profile(S, W, t); z = z + .0040; X, Y = np.meshgrid(sg * x, V); Z = np.repeat(z[None], len(V), 0)
            if sg < 0: X, Y, Z = X[:, ::-1], Y[:, ::-1], Z[:, ::-1]
            grid(f"page{pg}", X, Y, Z, pm(pg))
            for sy in (-1, 1): q = np.stack([z * 0 + .0038, z - .0001]); grid("edge", np.repeat((sg * x)[None], 2, 0), np.full((2, 90), sy * H / 2), q, edge, smooth=False)
            grid("fore", np.full((2, 24), sg * x[-1]), np.repeat(V[None], 2, 0), np.stack([np.full(24, .0038), np.full(24, z[-1] - .0001)]), edge, smooth=False)
        # the leaf: its outer edge leads, the rest follows, bending; page 1 on its face, page 2 on its back
        ss = lambda q: np.clip(q, 0, 1) ** 2 * (3 - 2 * np.clip(q, 0, 1)); al = math.pi * ss(p * 1.55 - .55 * (1 - S)); x0, z0 = profile(S, W, T[1]); x1, z1 = profile(S, W, T[0]); ds = np.gradient(S) * W
        slope0 = np.gradient(z0, x0); slope1 = np.gradient(z1, x1); k0, k1 = (1 - ss(p * 3)), ss(p * 3 - 2); ang = al + k0 * np.arctan(slope0) - k1 * np.arctan(slope1)
        x = np.r_[0, np.cumsum(np.cos(ang) * ds)[:-1]]; z = np.r_[0, np.cumsum(np.sin(ang) * ds)[:-1]]; flat = np.minimum(np.where(x >= 0, np.interp(np.abs(x), x0, z0), np.interp(np.abs(x), x1, z1)), 9); z = np.maximum(z, flat) + .0040 + .0006
        droop = .004 * math.sin(p * math.pi) * (V / H + .5);      # (its top lags; never lower than the page it lies on)
        X, Y = np.meshgrid(x, V); Z = z[None] + droop[:, None] * S[None] * 1.5
        if not (p > .999): grid("face", X, Y, Z + .00012 * 0, pm(1))
        if p > .001:
            nx, nz = -np.sin(ang), np.cos(ang); X2 = (x + nx * -.00025)[None].repeat(len(V), 0); Z2 = Z - (nz * .00025)[None]; o = grid("back", X2[:, ::-1], Y[:, ::-1], Z2[:, ::-1] + (0 if p < .999 else .0006), pm(2))
        if p < .001: pass
        read = f in (0, N - 1); shoot(n, 2560 if read else 1600, 1152 if read else 720, (0, -.205, 1.135), (0, -.006, .008), 50, 36 if read else 20, 16, (0, 0, .015), .45)
def do_letter():
    if want("Letter"):
        start(); studio_flat(); a = letter_art(); X, Y, Z = leaf_grid(.300, .205, (90, 120), (1 / 3, 2 / 3), seed=2, curl=.006); grid("sheet", X, Y, Z + .0065, paper_mat("sheet", a), at=Matrix.Rotation(math.radians(-.8), 4, "Z"))
        envelope(Matrix.Translation((.185, .062, .0004)) @ Matrix.Rotation(math.radians(-21), 4, "Z")); shoot("Letter", 2560, 1152, (0, -.088, 1.075), (0, -.004, 0), 50, 40, 16, None, .55)
def do_deed():
    if want("Deed"):
        start(); studio_flat((1, .90, .76)); a = deed_art(); X, Y, Z = leaf_grid(.330, .250, (90, 120), (1 / 3, 2 / 3), seed=6, curl=.007); grid("sheet", X, Y, Z, paper_mat("sheet", a), at=Matrix.Rotation(math.radians(.7), 4, "Z"))
        shoot("Deed", 2560, 1152, (0, -.106, 1.31), (0, -.005, 0), 50, 40, 16, None, .55)
def do_ring():
    """The recap's: closer, the pouch loosened, the ring laid on the letter."""
    if want("Ring"):
        start(); studio_box(); box(math.radians(112), 0); g = Mat("gold", (.83, .55, .22), .17, 1.); g.bump(g.noise(300, 4), .00012, .4); bm = bmesh.new(); n, k = 160, 28; vs = []
        for i in range(n):
            a = 2 * math.pi * i / n
            for j in range(k): b = 2 * math.pi * j / k; q = .0150 + .0017 * math.cos(b); vs.append(bm.verts.new((q * math.cos(a), q * math.sin(a), .0042 * math.copysign(abs(math.sin(b)) ** .7, math.sin(b)))))
        for i in range(n):
            for j in range(k): bm.faces.new((vs[i * k + j], vs[(i + 1) % n * k + j], vs[(i + 1) % n * k + (j + 1) % k], vs[i * k + (j + 1) % k]))
        me = bpy.data.meshes.new("ring"); bm.to_mesh(me); bm.free(); me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool)); add("ring", me, g, Matrix.Translation((.198, .000, .0205)) @ Matrix.Rotation(.05, 4, "X"))
        light((.35, .30, .42), (.198, 0, .02), .7, .10, .10, (1, .93, .82)); shoot("Ring", 1920, 1080, (.075, -.33, .74), (.055, .010, .02), 34, 40, 9, (.17, 0, .02), .70)
{"ring": do_ring, "box": do_box, "ledger": do_ledger, "letter": do_letter, "deed": do_deed}[sys.argv[1]]()
