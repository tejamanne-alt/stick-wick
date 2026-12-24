"""The two keys of box 417 (chapter 2: the bank's and his, turned together) and the front of its door, for BankKeys.cs
(Assets/Resources/Story/Props/Keys.fbx + Keys.png, shaded by Pistol.shader); and his key on its tag as a picture, full screen in
chapters 1 and 2 and in the recap (KeyTag.png).

  HisKey    a lever-lock key: a brass clover bow stamped 417, a collar, a round shank, a stepped bit
  HisTag    its ring and a black leather tag, stitched, the bank's mark on it
  BankKey   the guard key: nickel, a plain oval bow, two collars, a longer bit
  BankTag   its ring and a round steel disc
  Lock      a lock's nose on the door (one mesh, used twice); Plug: its barrel, which turns with the key
  Plate     the number plate

A key's frame: the origin on the face of the lock, +y into it, z up, its flat in the y-z plane. Blender X = Unity x,
Blender Y = Unity z, Blender Z = Unity y. Metres, real size.

    /home/user/.venv-blender/bin/python tools/blender/build_key.py [--model | --picture] [--quick]      # a few minutes each; quick: small, to look at, in /tmp
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_pistol as P  # noqa: E402
import build_walkie as W  # noqa: E402
from build_walkie import box, cyl, join, text, torus  # noqa: E402

QUICK = "--quick" in sys.argv
OUT = os.environ.get("KEY_OUT", "/tmp") if QUICK else W.OUT
ROT_SIDE = Matrix.Rotation(math.pi / 2, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X")       # lettering that reads from +x


def metal(name, c, rough, wear=0.6, worn=(0.8, 0.79, 0.76)):
    m = P.steel(name, 0.5, rough, wear)
    for n in m.node_tree.nodes:
        if n.type == "MIX":
            n.inputs[6].default_value = (*c, 1)
            n.inputs[7].default_value = (*worn, 1)
    return m


def leather(name):
    m = W.mat(name, 0.011, 0.55)
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    v = nt.nodes.new("ShaderNodeTexVoronoi")
    v.inputs["Scale"].default_value = 1500
    tc = nt.nodes.new("ShaderNodeTexCoord")
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.35
    bump.inputs["Distance"].default_value = 0.0004
    nt.links.new(tc.outputs["Object"], v.inputs["Vector"])
    nt.links.new(v.outputs["Distance"], bump.inputs["Height"])
    nt.links.new(bump.outputs[0], b.inputs["Normal"])
    return m


def mats():
    return {"brass": metal("KeyBrass", (0.42, 0.37, 0.27), 0.30), "nickel": metal("KeyNickel", (0.52, 0.52, 0.52), 0.24),
            "steel": metal("KeySteel", (0.40, 0.40, 0.41), 0.34), "ink": W.mat("KeyInk", 0.012, 0.7), "leather": leather("KeyLeather"),
            "thread": W.mat("KeyThread", 0.42, 0.8), "foil": metal("KeyFoil", (0.62, 0.61, 0.58), 0.35, 0.3)}


def disc(name, y, z, r, half, m, n=40, bevel=0.0):
    pts = [(y + r * math.cos(i / n * math.tau), z + r * math.sin(i / n * math.tau)) for i in range(n)]
    return P.prism(name, pts, -half, half, m, bevel)


def his_key(M):
    b = M["brass"]
    # the clover: three lobes and a middle, one plate, a hole for the ring in the end one
    bow = disc("HisKey", -0.0205, 0, 0.0090, 0.0015, b)
    for y, z, r in ((-0.0215, 0.0092, 0.0078), (-0.0215, -0.0092, 0.0078), (-0.0325, 0, 0.0082)):
        W.boolean(bow, [disc("lobe", y, z, r, 0.0015, b)], "UNION")
    P.boolean(bow, [disc("hole", -0.0345, 0, 0.0038, 0.01, b)])
    bpy.context.view_layer.objects.active = bow
    mod = bow.modifiers.new("b", "BEVEL")
    mod.width, mod.segments, mod.limit_method, mod.angle_limit = 0.0005, 2, "ANGLE", math.radians(50)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    parts = [bow, cyl("shank", (0, 0.0085, 0), 0.0027, 0.043, b, "Y", 28, bevel=0.0004),
             cyl("neck", (0, -0.0105, 0), 0.0040, 0.0040, b, "Y", 28, bevel=0.0008),
             torus("collar", (0, -0.0035, 0), 0.0036, 0.0013, b, "Y", 32, 10), torus("collar2", (0, -0.0072, 0), 0.0031, 0.0009, b, "Y", 32, 10)]
    # the bit: its steps cut for the levers
    bit = [(0.012, -0.001), (0.028, -0.001), (0.028, -0.0098), (0.0262, -0.0098), (0.0262, -0.0070), (0.0240, -0.0070), (0.0240, -0.0112),
           (0.0216, -0.0112), (0.0216, -0.0058), (0.0190, -0.0058), (0.0190, -0.0092), (0.0166, -0.0092), (0.0166, -0.0074), (0.0142, -0.0074),
           (0.0142, -0.0104), (0.012, -0.0104)]
    parts.append(P.prism("bit", bit, -0.0011, 0.0011, b, 0.0002, 1))
    for s in (1, -1):
        rot = ROT_SIDE if s > 0 else Matrix.Rotation(math.pi, 4, "Z") @ ROT_SIDE
        parts.append(text("n", "417", (s * 0.00152, -0.0208, 0), 0.0074, M["ink"], 0.00006, rot))
        parts.append(torus("line", (s * 0.0015, -0.0345, 0), 0.0052, 0.00022, M["ink"], "X", 40, 6))
    return join(parts)


def bank_key(M):
    b = M["nickel"]
    # the oval bow, a round bar bent to it, flattened a little
    bow = torus("BankKey", (0, 0, 0), 0.0110, 0.0021, b, "X", 56, 14)
    for v in bow.data.vertices:
        v.co = Vector((v.co.x * 0.85, v.co.y * 1.05 - 0.0252, v.co.z * 1.32))
    parts = [bow, cyl("shank", (0, 0.0085, 0), 0.0029, 0.046, b, "Y", 28, bevel=0.0004), cyl("neck", (0, -0.0118, 0), 0.0046, 0.0036, b, "Y", 28, bevel=0.0010),
             torus("c1", (0, -0.0035, 0), 0.0037, 0.0014, b, "Y", 32, 10), torus("c2", (0, -0.0078, 0), 0.0034, 0.0010, b, "Y", 32, 10)]
    bit = [(0.010, -0.001), (0.030, -0.001), (0.030, -0.0116), (0.0274, -0.0116), (0.0274, -0.0082), (0.0246, -0.0082), (0.0246, -0.0124),
           (0.0222, -0.0124), (0.0222, -0.0064), (0.0180, -0.0064), (0.0180, -0.0108), (0.0154, -0.0108), (0.0154, -0.0086), (0.0128, -0.0086),
           (0.0128, -0.0120), (0.010, -0.0120)]
    parts.append(P.prism("bit", bit, -0.0012, 0.0012, b, 0.0002, 1))
    return join(parts)


def mark(M, c, s, m, hole):
    """The bank's mark: a shield, a keyhole in it (StoryKey.BankMark), facing -y."""
    sh = [(-0.82, 0.88), (0.82, 0.88), (0.82, 0.1)]
    n = 12
    sh += [(0.82 * math.sqrt(max(0, (v + 0.95) / 1.05)), v) for v in [0.1 - 1.05 * i / n for i in range(1, n + 1)]]
    sh += [(-x, v) for x, v in reversed(sh[3:-1])] + [(-0.82, 0.1)]
    out = [P.bar("sh", [(x * s, v * s) for x, v in sh], -0.00018, 0.0, m)]
    for k, mm, d in ((0.86, hole, -0.00026), (0.76, m, -0.00034)):
        out.append(P.bar("in", [(x * s * k, v * s * k) for x, v in sh], d, 0.0, mm))
    out.append(P.bar("kh", [(0.2 * s * math.cos(i / 24 * math.tau), 0.22 * s + 0.2 * s * math.sin(i / 24 * math.tau)) for i in range(24)], -0.00042, 0.0, hole))
    out.append(P.bar("ks", [(-0.07 * s, 0.12 * s), (0.07 * s, 0.12 * s), (0.15 * s, -0.52 * s), (-0.15 * s, -0.52 * s)], -0.00042, 0.0, hole))
    o = join(out)
    o.data.transform(Matrix.Translation(Vector(c)))
    return o


def tag_leather(M, name, w=0.026, h=0.044, words=True, hole=0.0019):
    """A stitched tag facing -y, hung by its hole at the origin."""
    r, seg, pts = 0.005, 8, []
    top, bot = 0.006, 0.006 - h
    for cx, cz, a0 in ((w / 2 - r, top - r, 0), (-w / 2 + r, top - r, 90), (-w / 2 + r, bot + r, 180), (w / 2 - r, bot + r, 270)):
        for i in range(seg + 1):
            a = math.radians(a0 + 90 * i / seg)
            pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    t = P.bar(name, pts, -0.0012, 0.0012, M["leather"], 0.0005, 2)
    P.boolean(t, [cyl("h", (0, 0, 0), hole, 0.02, M["leather"], "Y", 32)])
    f, parts = -0.00125, [t, torus("eyelet", (0, -0.0012, 0), hole + 0.0005, 0.0006, M["steel"], "Y", 40, 8), torus("eyelet2", (0, 0.0012, 0), hole + 0.0005, 0.0006, M["steel"], "Y", 40, 8)]
    # stitches, just inside the edge
    ins, run = 0.0017, []
    for (x0, z0), (x1, z1) in zip(pts, pts[1:] + pts[:1]):
        run.append((x0, z0))
    cx, cz = 0, (top + bot) / 2
    line = [Vector((x - math.copysign(ins, x - cx), 0, z - math.copysign(ins, z - cz))) for x, z in run]
    length, step = 0.0, 0.0024
    for a, b in zip(line, line[1:] + line[:1]):
        d = (b - a).length
        s = 0.0
        while d > 1e-6 and s < d:
            k = int((length + s) / step + 1e-6)
            end = min(d, (k + 1) * step - 0.0008 - length)                       # a stitch, then a gap
            if end - s > 0.0005:
                p, q = a + (b - a) * (s / d), a + (b - a) * (end / d)
                parts.append(box("st", ((p.x + q.x) / 2, f, (p.z + q.z) / 2), ((q - p).length, 0.0004, 0.00042), M["thread"], rot=Matrix.Rotation(-math.atan2(q.z - p.z, q.x - p.x), 4, "Y")))
            s = (k + 1) * step - length + 1e-7
        length += d
    if words:
        parts.append(mark(M, (0, f, -h * 0.285), h * 0.118, M["foil"], M["ink"]))
        parts.append(text("t1", "MERIDIAN TRUST", (0, f - 0.0001, -h * 0.485), w * 0.092, M["foil"], 0.00005, W.FACE_FRONT))
        parts.append(text("t2", "SAFE DEPOSIT", (0, f - 0.0001, -h * 0.560), w * 0.070, M["foil"], 0.00005, W.FACE_FRONT))
        parts.append(text("t3", "417", (0, f - 0.0001, -h * 0.705), w * 0.32, M["foil"], 0.00008, W.FACE_FRONT))
    return join(parts)


def ring(M, name, R=0.0095, r=0.00085):
    """A split ring, hung from the origin (its top wire there), across the key: two turns, as they're wound."""
    a = torus(name, (0, -r * 0.55, -R), R, r, M["steel"], "Y", 56, 10)
    return join([a, torus("turn", (0, r * 0.55, -R), R, r, M["steel"], "Y", 56, 10)])


def hung(M, at_y, tag, R=0.0095):
    """A ring through a bow's hole, a tag on the ring."""
    r = ring(M, tag.name + "Ring", R)
    tag.data.transform(Matrix.Translation((0, -0.0016, -2 * R + 0.0010)))
    o = join([tag, r])
    o.data.transform(Matrix.Translation((0, at_y, -0.0012)))
    return o


def bank_tag(M):
    d = cyl("BankTag", (0, 0, -0.0125), 0.0150, 0.0018, M["steel"], "Y", 56, bevel=0.0005)
    P.boolean(d, [cyl("h", (0, 0, 0), 0.0017, 0.02, M["steel"], "Y", 20)])
    return join([d, torus("rim", (0, -0.0009, -0.0125), 0.0132, 0.0003, M["ink"], "Y", 56, 6),
                 mark(M, (0, -0.00092, -0.0098), 0.0036, M["ink"], M["steel"]),
                 text("b1", "GUARD", (0, -0.0010, -0.0165), 0.0040, M["ink"], 0.00005, W.FACE_FRONT),
                 text("b2", "KEY", (0, -0.0010, -0.0206), 0.0032, M["ink"], 0.00005, W.FACE_FRONT)])


def lock(M):
    """The nose of a lock standing out of the door, and its barrel (their fronts at y 0)."""
    n = cyl("Lock", (0, 0.004, 0), 0.0155, 0.008, M["nickel"], "Y", 56, bevel=0.0012)
    P.boolean(n, [cyl("bore", (0, 0, 0), 0.0098, 0.006, M["nickel"], "Y", 48)])
    n = join([n, torus("lip", (0, 0.0006, 0), 0.0126, 0.0006, M["steel"], "Y", 56, 8), torus("seat", (0, 0.0078, 0), 0.0160, 0.0012, M["brass"], "Y", 56, 8)])
    p = cyl("Plug", (0, 0.0042, 0), 0.0095, 0.0080, M["brass"], "Y", 48, bevel=0.0006)
    # the keyhole: a round for the shank over a slot for the bit
    P.boolean(p, [cyl("k1", (0, 0, 0), 0.0031, 0.03, M["ink"], "Y", 28), box("k2", (0, 0, -0.0045), (0.0030, 0.03, 0.0078), M["ink"])])
    return [n, join([p, cyl("dark", (0, 0.0075, 0), 0.0092, 0.0008, M["ink"], "Y", 32)])]


def plate(M):
    """The number plate: brass, a line round it, the number cut and inked, two screws."""
    w, h = 0.150, 0.065
    p = box("Plate", (0, 0.002, 0), (w, 0.004, h), M["brass"], 0.0009)
    parts = [p]
    i = 0.005
    for c, s in (((0, h / 2 - i), (w - 2 * i, 0.0009)), ((0, -h / 2 + i), (w - 2 * i, 0.0009)), ((w / 2 - i, 0), (0.0009, h - 2 * i)), ((-w / 2 + i, 0), (0.0009, h - 2 * i))):
        parts.append(box("l", (c[0], -0.00002, c[1]), (s[0], 0.0002, s[1]), M["ink"]))
    parts.append(text("no", "417", (0, -0.00006, -0.0005), 0.052, M["ink"], 0.00008, W.FACE_FRONT))
    for s in (1, -1):
        parts.append(cyl("sc", (s * 0.064, -0.0002, 0), 0.0036, 0.0016, M["nickel"], "Y", 28, bevel=0.0005))
        parts.append(box("sl", (s * 0.064, -0.00098, 0), (0.0055, 0.0002, 0.0008), M["ink"], rot=Matrix.Rotation(0.5 * s, 4, "Y")))
    return join(parts)


def shaded(obs):
    for o in obs:
        bpy.context.view_layer.objects.active = o
        for s in bpy.context.scene.objects:
            s.select_set(s == o)
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(38))
    return obs


def export(obs):
    sc, marks = bpy.context.scene, []
    for n, p in (("Mark_X", (10, 0, 0)), ("Mark_Y", (0, 10, 0)), ("Mark_Z", (0, 0, 10))):
        e = bpy.data.objects.new(n, None)
        e.location = p
        sc.collection.objects.link(e)
        marks.append(e)
    for o in sc.objects:
        o.select_set(o in obs or o in marks)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Keys.fbx"), use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF", use_mesh_modifiers=True, path_mode="STRIP", embed_textures=False)
    print("exported Keys.fbx")


def picture(path, w=360 if QUICK else 1024, h=540 if QUICK else 1536):
    """His key and its tag on their ring, hung before a black card, lit as jewellery is: two long soft lights and a rim."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    W.MATS.clear()
    M = mats()
    for n in ("brass", "nickel", "steel", "foil"):
        M[n].node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = 1.0
    sc = bpy.context.scene
    key = his_key(M)
    # hung by its bow, its flat to us
    turn = Matrix.Rotation(-math.pi / 2, 4, "X") @ Matrix.Translation((0, 0.0345, 0))            # bit down
    face = Matrix.Rotation(math.pi / 2, 4, "Z")
    R = 0.0150
    turned = math.radians(52)                                                    # the ring, turned from us: it goes through both holes, not along them
    on = lambda deg: Vector((R * math.cos(math.radians(deg)) * math.cos(turned), R * math.cos(math.radians(deg)) * math.sin(turned), R * math.sin(math.radians(deg))))
    key.data.transform(Matrix.Translation(on(194)) @ Matrix.Rotation(math.radians(17), 4, "Y") @ Matrix.Rotation(math.radians(-14), 4, "Z") @ face @ turn)
    tag = tag_leather(M, "Tag", 0.0400, 0.0680, hole=0.0031)
    tag.data.transform(Matrix.Translation(on(-42)) @ Matrix.Rotation(math.radians(-9), 4, "Y") @ Matrix.Rotation(math.radians(6), 4, "Z"))
    rg = ring(M, "Ring", R, 0.0011)
    rg.data.transform(Matrix.Rotation(turned, 4, "Z") @ Matrix.Translation((0, 0, R)))
    shaded([key, tag, rg])
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 16 if QUICK else 96
    sc.cycles.use_denoising = True
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.view_settings.view_transform = "Standard"
    wd = bpy.data.worlds.new("w")
    sc.world = wd
    wd.use_nodes = True
    wd.node_tree.nodes["Background"].inputs[0].default_value = (0.035, 0.036, 0.04, 1)
    look = Vector((0.004, 0, -0.0305))
    for loc, e, sx, sy, col in (((-0.20, -0.22, 0.16), 0.95, 0.10, 0.34, (1, 0.97, 0.92)), ((0.24, -0.16, 0.02), 0.5, 0.07, 0.36, (0.9, 0.95, 1)), ((0.02, 0.16, 0.20), 1.1, 0.26, 0.10, (1, 1, 1)),
                                ((0.0, -0.34, -0.10), 0.16, 0.3, 0.2, (1, 1, 1))):
        l = bpy.data.lights.new("a", "AREA")
        l.shape, l.size, l.size_y, l.energy, l.color = "RECTANGLE", sx, sy, e, col
        o = bpy.data.objects.new("a", l)
        o.location = loc
        o.rotation_euler = (look - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        sc.collection.objects.link(o)
    c = bpy.data.cameras.new("c")
    c.lens = 85
    c.sensor_fit = "VERTICAL"
    c.sensor_height = 24
    cam = bpy.data.objects.new("c", c)
    cam.location = look + Vector((0.0, -0.405, 0.0))
    cam.rotation_euler = (math.pi / 2, 0, 0)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    # nearly without colour (the game's), and no dark fringe: the clear pixels round it take its own edge's colour
    import numpy as np
    from PIL import Image, ImageFilter
    im = Image.open(path).convert("RGBA")
    p = np.asarray(im, float) / 255
    g = (p[..., :3] @ np.array((0.3, 0.59, 0.11)))[..., None]
    rgb = np.clip((g + (p[..., :3] - g) * 0.45) * 1.08, 0, 1)
    al = p[..., 3:]
    soft = rgb * al
    s2 = np.stack([np.asarray(Image.fromarray((soft[..., i] * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(5)), float) for i in range(3)], -1)
    a2 = np.asarray(Image.fromarray((al[..., 0] * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(5)), float)[..., None]
    fill = np.where(a2 > 1, s2 / np.maximum(a2, 1), 0)
    out = np.concatenate([np.where(al > 0.02, rgb, fill), al], -1)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype("uint8"), "RGBA").save(path, optimize=True)
    print("picture", path)


def main():
    if "--picture" not in sys.argv:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        W.MATS.clear()
        M = mats()
        obs = [his_key(M), hung(M, -0.0345, tag_leather(M, "HisTag")), bank_key(M), hung(M, -0.0355, bank_tag(M))] + lock(M) + [plate(M)]
        for o, n in zip(obs, ("HisKey", "HisTag", "BankKey", "BankTag", "Lock", "Plug", "Plate")):
            o.name = n
            print("%-8s tris %d" % (n, sum(len(p.vertices) - 2 for p in o.data.polygons)))
        shaded(obs)
        # laid apart while the light is baked (they share the origin), back together to be exported
        for i, o in enumerate(obs):
            o.location = (i * 0.4, 0, 0)
        bpy.context.view_layer.update()
        P.unwrap(obs)
        P.bake(obs, os.path.join(OUT, "Keys.png"), 1024 if QUICK else 2048)
        for o in obs:
            o.location = (0, 0, 0)
        export(obs)
    if "--model" not in sys.argv:
        picture(os.path.join(OUT, "KeyTag.png"))


if __name__ == "__main__":
    main()
