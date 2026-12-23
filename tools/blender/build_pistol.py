"""Voss's pistol (chapter 6, the roof: he draws it, they race for it): an officer's automatic, modelled part by part,
for VossPistol.cs (Assets/Resources/Story/Props/Pistol.fbx + Pistol.png; the shading: Pistol.shader).

The frame is the old two-box pistol's, so every hold, aim and placement still lines up: the origin in the fist, +z the
barrel, +y up, +x the shooter's right. The slide z -0.055..0.160, the barrel's end z 0.170, the bore y 0.036, the grip
down to y -0.115.

Objects (they move): Frame, Slide, Hammer (pin at y 0.016, z -0.050), Trigger, Beads and BeadsSlide (the rain on it).
Pistol.png: rgb the colour with its occlusion and edge wear, alpha the gloss.

Blender X = Unity x, Blender Y = Unity z (the barrel), Blender Z = Unity y (up). Metres.

    /home/user/.venv-blender/bin/python tools/blender/build_pistol.py              # build, bake, export, preview
    /home/user/.venv-blender/bin/python tools/blender/build_pistol.py --quick       # small bake, no export
"""
import math
import os
import random
import sys

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_walkie as W  # noqa: E402  (its modelling helpers)
from build_walkie import box, cyl, join, text, torus  # noqa: E402

ROOT, OUT = W.ROOT, W.OUT
PREVIEW = os.path.join(ROOT, "docs", "previews", "fortress")
BORE = 0.036
QUICK = "--quick" in sys.argv


def boolean(target, cutters):
    """One cut at a time (cutters that overlap each other, joined, ate the whole slide)."""
    for c in cutters:
        W.boolean(target, [c])
    return target


def steel(name, g, rough, wear=0.5):
    """Blued steel or silver: worn bright along its edges, a little uneven."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    # an edge is where the surface rounded off turns away from the surface itself (Pointiness lives on the vertices, and
    # smeared across the slide's big flats)
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = 0.02, 0.22
    bev = nt.nodes.new("ShaderNodeBevel")
    bev.samples = 6
    bev.inputs["Radius"].default_value = 0.0009
    dot = nt.nodes.new("ShaderNodeVectorMath")
    dot.operation = "DOT_PRODUCT"
    nt.links.new(bev.outputs[0], dot.inputs[0])
    nt.links.new(geo.outputs["True Normal"], dot.inputs[1])
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    nt.links.new(dot.outputs["Value"], inv.inputs[1])
    nt.links.new(inv.outputs[0], ramp.inputs[0])
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 260
    noise.inputs["Detail"].default_value = 6
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nt.links.new(tc.outputs["Object"], noise.inputs["Vector"])
    k = nt.nodes.new("ShaderNodeMath")
    k.operation = "MULTIPLY"
    nt.links.new(ramp.outputs[0], k.inputs[0])
    nt.links.new(noise.outputs[0], k.inputs[1])
    k2 = nt.nodes.new("ShaderNodeMath")
    k2.operation = "MULTIPLY"
    k2.inputs[1].default_value = wear * 1.9
    k2.use_clamp = True
    nt.links.new(k.outputs[0], k2.inputs[0])
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs[6].default_value = (g, g, g * 1.06, 1)
    mix.inputs[7].default_value = (0.42, 0.42, 0.43, 1)
    nt.links.new(k2.outputs[0], mix.inputs[0])
    nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = rough
    return m


def plain(name, g, rough):
    m = W.mat(name, g, rough)
    return m


def wood(name):
    """Dark walnut: long grain down the grip."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (260, 260, 26)
    mp.inputs["Rotation"].default_value = (0.16, 0, 0)
    n = nt.nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = 1.0
    n.inputs["Detail"].default_value = 5
    r = nt.nodes.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].position, r.color_ramp.elements[1].position = 0.35, 0.68
    r.color_ramp.elements[0].color = (0.016, 0.0125, 0.0105, 1)
    r.color_ramp.elements[1].color = (0.075, 0.056, 0.044, 1)
    nt.links.new(tc.outputs["Object"], mp.inputs[0])
    nt.links.new(mp.outputs[0], n.inputs["Vector"])
    nt.links.new(n.outputs[0], r.inputs[0])
    nt.links.new(r.outputs[0], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.5
    return m


def prism(name, pts, x0, x1, m, bevel=0.0, segs=2):
    """A side profile (y, z) carried across x."""
    bm = bmesh.new()
    a = [bm.verts.new((x0, y, z)) for y, z in pts]
    b = [bm.verts.new((x1, y, z)) for y, z in pts]
    n = len(pts)
    bm.faces.new(a)
    bm.faces.new(list(reversed(b)))
    for i in range(n):
        bm.faces.new((a[(i + 1) % n], a[i], b[i], b[(i + 1) % n]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    W._bevel_all(bm, bevel, segs)
    return W._obj(name, bm, m)


def bar(name, pts, y0, y1, m, bevel=0.0, segs=2):
    """A front profile (x, z) carried along the barrel."""
    ob = prism(name, pts, y0, y1, m, bevel, segs)
    ob.data.transform(Matrix(((0, 1, 0, 0), (1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1))))
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def line(name, pts, r, m, closed=False):
    """A fine round line through points (an engraving's inlay)."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r
    cu.bevel_resolution = 1
    s = cu.splines.new("POLY")
    s.points.add(len(pts) - 1)
    for p, q in zip(s.points, pts):
        p.co = (*q, 1)
    s.use_cyclic_u = closed
    ob = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(ob)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target="MESH")
    ob = bpy.context.view_layer.objects.active
    ob.data.materials.clear()
    ob.data.materials.append(m)
    return ob


def scroll(cy, cz, size, turn, x, m, flip=1):
    """One curl of the engraving."""
    pts = []
    for i in range(26):
        u = i / 25
        a = u * 1.6 * math.tau
        r = size * (1 - u) ** 0.8
        pts.append((x, cy + turn * math.cos(a) * r, cz + flip * math.sin(a) * r))
    return line("Scroll", pts, 0.00022, m)


RIGHT = Matrix.Rotation(math.pi / 2, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X")          # reads from +x
LEFT = Matrix.Rotation(-math.pi / 2, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X")          # reads from -x


def build():
    blue = steel("PsBlued", 0.020, 0.24, 0.45)
    frame_m = steel("PsFrame", 0.030, 0.32, 0.4)
    bright = steel("PsBright", 0.30, 0.18, 0.2)
    silver = plain("PsSilver", 0.46, 0.2)
    dark = plain("PsDark", 0.008, 0.8)
    white = plain("PsWhite", 0.9, 0.5)
    walnut = wood("PsWalnut")
    hw = 0.0135

    # ------------------------------------------------------------ the slide
    top = 0.0505
    prof = [(-hw, 0.0185), (hw, 0.0185), (hw, 0.0405), (0.0112, 0.0462), (0.0062, top), (-0.0062, top), (-0.0112, 0.0462), (-hw, 0.0405)]
    sl = bar("Slide", prof, -0.055, 0.160, blue, 0.0009, 3)
    cut = []
    for s in (-1, 1):
        for i in range(11):                                       # the serrations at the back, raked
            cut.append(box("c", (s * (hw + 0.0002), -0.0505 + i * 0.0030, 0.030), (0.0022, 0.00135, 0.030), dark, rot=Matrix.Rotation(-0.16, 4, "X")))
        for i in range(6):                                        # and a few at the front
            cut.append(box("c", (s * (hw + 0.0002), 0.1335 + i * 0.0030, 0.030), (0.0018, 0.00125, 0.018), dark, rot=Matrix.Rotation(-0.16, 4, "X")))
        cut.append(box("c", (s * (hw + 0.0001), 0.052, 0.0205), (0.0011, 0.17, 0.0012), dark))     # a line along its foot
    cut.append(box("c", (0.0075, 0.0500, 0.0445), (0.0160, 0.0400, 0.0150), dark, 0.0008))           # the ejection port
    cut.append(cyl("c", (0, 0.157, BORE), 0.0083, 0.030, dark, "Y", 32))                             # the muzzle end
    cut.append(cyl("c", (0, 0.157, 0.0238), 0.0034, 0.020, dark, "Y", 20))                           # the recoil rod's
    cut.append(box("c", (0, -0.056, 0.030), (0.0100, 0.0100, 0.0190), dark, 0.0006))                 # the hammer's slot
    boolean(sl, cut)
    parts = [sl]
    parts += [cyl("Bush", (0, 0.1585, BORE), 0.0082, 0.0050, bright, "Y", 32, bevel=0.0005)]
    # the sights: a ramp with a white dot, a notch with two
    parts += [prism("Front", [(0.140, top - 0.0004), (0.156, top - 0.0004), (0.1545, top + 0.0046), (0.1515, top + 0.0050)], -0.0016, 0.0016, blue, 0.0003),
              cyl("Dot", (0, 0.1452, top + 0.0024), 0.0009, 0.0040, white, "Y", 14)]
    rs = box("Rear", (0, -0.0455, top + 0.0022), (0.0205, 0.0095, 0.0056), blue, 0.0006)
    boolean(rs, [box("c", (0, -0.0455, top + 0.0047), (0.0034, 0.020, 0.0040), dark)])
    parts += [rs] + [cyl("Dot", (s * 0.0052, -0.0503, top + 0.0026), 0.0009, 0.0006, white, "Y", 14) for s in (-1, 1)]
    parts += [box("Extractor", (hw - 0.0001, 0.0195, 0.0330), (0.0012, 0.0190, 0.0036), bright, 0.0003)]
    # along the top: matting lines between the sights
    parts += [box("Mat", (x, 0.047, top + 0.0001), (0.0005, 0.175, 0.0004), frame_m) for x in (-0.0030, 0.0030)]
    # the engraving: silver inlaid scrolls and a border each side; the arsenal on the left, its number on the right
    for s in (-1, 1):
        x = s * (hw + 0.00005)
        y0, y1, z0, z1 = 0.0800, 0.1290, 0.0245, 0.0390
        parts.append(line("Border", [(x, y0, z0), (x, y1, z0), (x, y1, z1), (x, y0, z1)], 0.0002, silver, True))
        for i in range(4):
            cy = y0 + 0.0065 + i * 0.0120
            parts.append(scroll(cy, 0.0318 + (0.0012 if i % 2 else -0.0012), 0.0052, 1 if i % 2 else -1, x, silver, 1 if i % 2 else -1))
            if i < 3:
                parts.append(line("Leaf", [(x, cy + 0.0045, 0.0265), (x, cy + 0.0062, 0.0318), (x, cy + 0.0079, 0.0372)], 0.0002, silver))
    parts.append(text("Mark", "KESSEL  ARSENAL", (-(hw + 0.00002), 0.0310, 0.0318), 0.0056, silver, 0.00012, LEFT))
    parts.append(text("No", "No. 0001", (hw + 0.00002, -0.0062, 0.0318), 0.0042, silver, 0.00012, RIGHT))
    slide = join(parts)
    slide.name = "Slide"

    # ------------------------------------------------------------ the frame
    fp = [(-0.052, 0.0180), (0.124, 0.0180), (0.127, 0.0150), (0.127, 0.0085), (0.120, 0.0050), (0.062, 0.0030), (0.014, 0.0020), (0.0110, -0.006),
          (-0.0115, -0.105), (-0.0625, -0.099), (-0.0465, -0.030), (-0.0405, -0.006), (-0.0480, 0.0035), (-0.0640, 0.0085), (-0.0655, 0.0120), (-0.0600, 0.0150)]
    fr = prism("Frame", fp, -0.0118, 0.0118, frame_m, 0.0011, 3)
    cuts = [box("c", (0, -0.056, 0.020), (0.0102, 0.022, 0.0200), dark, 0.0004)]
    for i in range(3):                                            # the accessory cuts along the dust cover
        for s in (-1, 1):
            cuts.append(box("c", (s * 0.0118, 0.085 + i * 0.010, 0.0100), (0.0022, 0.0028, 0.0050), dark))
    cuts.append(cyl("c", (0, 0.120, 0.0238), 0.0036, 0.03, dark, "Y", 20))
    boolean(fr, cuts)
    P = [fr]
    # the trigger guard: a hoop, its front hooked and grooved
    outer = [(0.0125, 0.004), (0.0105, -0.0140), (0.0145, -0.0225), (0.0240, -0.0265), (0.0400, -0.0265), (0.0500, -0.0235), (0.0560, -0.0165), (0.0590, -0.004), (0.0620, 0.005)]
    inner = [(0.0555, 0.005), (0.0535, -0.004), (0.0505, -0.0145), (0.0460, -0.0200), (0.0390, -0.0225), (0.0245, -0.0225), (0.0172, -0.0195), (0.0142, -0.0130), (0.0160, 0.004)]
    P.append(prism("Guard", outer + inner, -0.0052, 0.0052, frame_m, 0.0008))
    # the checkered grip straps, front and back
    for i in range(18):
        u = i / 17
        P.append(box("Strap", (0, -0.0488 - 0.0128 * u, -0.040 - 0.055 * u), (0.0150, 0.0014, 0.0016), frame_m, 0.0003))
        P.append(box("Strap", (0, 0.0084 - 0.0187 * u, -0.018 - 0.082 * u), (0.0150, 0.0014, 0.0020), frame_m, 0.0003))
    # the barrel and what shows of it in the port and at the muzzle
    P.append(cyl("Barrel", (0, 0.095, BORE), 0.0068, 0.150, bright, "Y", 32, bevel=0.0006))
    boolean(P[-1], [cyl("c", (0, 0.160, BORE), 0.0045, 0.060, dark, "Y", 28)])
    P.append(cyl("BoreDark", (0, 0.140, BORE), 0.0044, 0.004, dark, "Y", 20))
    P.append(box("Hood", (0, 0.0500, 0.0385), (0.0150, 0.0430, 0.0130), bright, 0.0010))
    P.append(text("Cal", "9 mm", (0.0040, 0.0500, 0.04505), 0.0040, dark, 0.00008, Matrix.Rotation(math.pi / 2, 4, "Z")))
    P.append(cyl("Rod", (0, 0.110, 0.0238), 0.0028, 0.095, bright, "Y", 20, bevel=0.0005))
    # the controls: the slide stop and the safety on the left, the magazine's catch, the pins
    P.append(prism("Stop", [(0.028, 0.0110), (0.058, 0.0105), (0.060, 0.0135), (0.034, 0.0165), (0.028, 0.0160)], -0.0152, -0.0112, blue, 0.0006))
    P += [box("StopGrip", (-0.0154, 0.0310 + i * 0.0016, 0.0137), (0.0008, 0.0007, 0.0044), blue) for i in range(4)]
    P.append(prism("Safety", [(-0.046, 0.0080), (-0.026, 0.0115), (-0.024, 0.0145), (-0.030, 0.0160), (-0.047, 0.0145)], -0.0158, -0.0112, blue, 0.0007))
    P.append(cyl("SafetyDot", (-0.0158, -0.0290, 0.0134), 0.0011, 0.0004, white, "X", 14))
    P.append(cyl("Catch", (-0.0132, 0.0085, -0.0080), 0.0040, 0.0040, blue, "X", 24, bevel=0.0006))
    P += [torus("CatchRing", (-0.0152, 0.0085, -0.0080), r, 0.0002, silver, "X", 20, 5) for r in (0.0014, 0.0026)]
    for y, z, r in ((0.0560, 0.0125, 0.0024), (0.0200, 0.0075, 0.0016), (-0.0500, 0.0135, 0.0018)):
        P.append(cyl("Pin", (0, y, z), r, 0.0248, bright, "X", 18, bevel=0.0003))
    # the grips: walnut, cut in diamonds, a silver medallion with his V, a screw above and below
    def grip_y(z):
        u = (z + 0.006) / -0.101
        return -0.0405 - 0.0215 * u, 0.0090 - 0.0225 * u
    for s in (-1, 1):
        pts = [(grip_y(z)[1] - 0.0020, z) for z in (-0.0065, -0.030, -0.060, -0.0985)] + [(grip_y(z)[0] + 0.0030, z) for z in (-0.0985, -0.060, -0.030, -0.0090)]
        P.append(prism("Grip", pts, s * 0.0114, s * 0.0152, walnut, 0.0012, 3))
        bm = bmesh.new()
        step = 0.0026
        for j in range(33):
            for i in range(-12, 13):
                z = -0.0140 - j * step
                a, b = grip_y(z)
                y = (a + b) * 0.5 + i * step + (step * 0.5 if j % 2 else 0)
                if y < a + 0.0058 or y > b - 0.0048 or z < -0.0935:
                    continue
                if (y - (a + b) * 0.5) ** 2 + (z + 0.047) ** 2 < 0.0088 ** 2:
                    continue
                if min(abs(z + 0.0185), abs(z + 0.0895)) < 0.0045 and abs(y - (a + b) * 0.5) < 0.0045:
                    continue
                q = step * 0.94
                vs = [bm.verts.new((s * 0.0151, y + dy * q, z + dz * q)) for dy, dz in ((-0.5, 0), (0, -0.98), (0.5, 0), (0, 0.98))]
                tip = bm.verts.new((s * 0.0160, y, z))
                for k in range(4):
                    bm.faces.new((vs[k], vs[(k + 1) % 4], tip))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        for f in bm.faces:
            if f.normal.x * s < 0:
                f.normal_flip()
        P.append(W._obj("Diamonds", bm, walnut))
        a, b = grip_y(-0.047)
        my = (a + b) * 0.5
        P.append(cyl("Medal", (s * 0.0154, my, -0.047), 0.0074, 0.0014, silver, "X", 40, bevel=0.0004))
        P.append(torus("MedalRing", (s * 0.0161, my, -0.047), 0.0066, 0.0004, bright, "X", 40, 6))
        P.append(text("V", "V", (s * 0.0160, my, -0.047), 0.0112, dark, 0.0003, RIGHT if s > 0 else LEFT))
        for z in (-0.0185, -0.0895):
            a, b = grip_y(z)
            y = (a + b) * 0.5
            P.append(cyl("Screw", (s * 0.0153, y, z), 0.0032, 0.0014, bright, "X", 24, bevel=0.0003))
            P.append(box("Slot", (s * 0.01605, y, z), (0.0002, 0.0052, 0.0007), dark, rot=Matrix.Rotation(0.6 if z < -0.05 else 1.1, 4, "X")))
    # the magazine's foot, and the ring for a lanyard at the heel
    P.append(prism("Mag", [(-0.0625, -0.1010), (-0.0090, -0.1072), (-0.0080, -0.1122), (-0.0120, -0.1142), (-0.0640, -0.1078)], -0.0128, 0.0128, blue, 0.0012, 3))
    P.append(torus("Ring", (0, -0.0670, -0.0985), 0.0048, 0.0010, bright, "X", 28, 8))
    frame = join(P)
    frame.name = "Frame"

    # ------------------------------------------------------------ the hammer (its pin at y -0.050, z 0.016) and the trigger
    hp = [(-0.0465, 0.0130), (-0.0535, 0.0130), (-0.0600, 0.0265), (-0.0690, 0.0330), (-0.0695, 0.0365), (-0.0640, 0.0372), (-0.0560, 0.0345), (-0.0500, 0.0290)]
    hm = prism("Hammer", hp, -0.0038, 0.0038, bright, 0.0006)
    boolean(hm, [cyl("c", (0, -0.0592, 0.0305), 0.0022, 0.02, dark, "X", 18)])
    H = [hm] + [box("Spur", (0, -0.0660 - i * 0.0010, 0.0370), (0.0070, 0.0004, 0.0006), dark) for i in range(3)]
    hammer = join(H)
    hammer.name = "Hammer"
    tp = [(0.0265, 0.0060), (0.0335, 0.0060), (0.0330, -0.0030), (0.0325, -0.0100), (0.0350, -0.0165), (0.0325, -0.0178), (0.0290, -0.0110), (0.0275, -0.0030)]
    tr = prism("Trigger", tp, -0.0036, 0.0036, bright, 0.0007)
    boolean(tr, [cyl("c", (0, 0.0302, -0.0010), 0.0012, 0.02, dark, "X", 14)])
    tr.name = "Trigger"
    obs = [frame, slide, hammer, tr]
    for o in obs:
        o.data.name = o.name
        o.data.shade_smooth()
        o.data.set_sharp_from_angle(angle=math.radians(38))
    beads = rain(obs, plain("PsBead", 0.10, 0.02))
    return obs + beads


def rain(obs, m):
    """Beads of rain standing on its sides and along its top: found by looking at it from there, so they sit on it."""
    dg = bpy.context.evaluated_depsgraph_get()
    rnd = random.Random(7)
    bms = {"Beads": bmesh.new(), "BeadsSlide": bmesh.new()}               # (the slide's ride on it)
    placed = []

    def cast(o, d):
        best = None
        for ob in obs:
            hit, p, n, _ = ob.ray_cast(o, d)
            if hit and (best is None or (p - o).length < (best[0] - o).length):
                best = (p, n, ob.name)
        return best

    tries = 0
    want = {"R": 105, "L": 105, "T": 40}
    for side, n_want in want.items():
        got = 0
        while got < n_want and tries < 20000:
            tries += 1
            y, z = rnd.uniform(-0.062, 0.160), rnd.uniform(-0.105, 0.050)
            o, d = {"R": (Vector((0.1, y, z)), Vector((-1, 0, 0))), "L": (Vector((-0.1, y, z)), Vector((1, 0, 0))),
                    "T": (Vector((rnd.uniform(-0.012, 0.012), y, 0.1)), Vector((0, 0, -1)))}[side]
            h = cast(o, d)
            if h is None or h[1].dot(-d) < 0.72:
                continue
            p, nn = h[:2]
            bm = bms["BeadsSlide" if h[2] == "Slide" else "Beads"]
            r = 0.00045 + 0.0014 * rnd.random() ** 3.2
            if any((p - q).length < r + s + 0.0002 for q, s in placed):
                continue
            placed.append((p, r))
            got += 1
            rot = nn.to_track_quat("Z", "Y").to_matrix().to_4x4()
            T = Matrix.Translation(p - nn * r * 0.12) @ rot @ Matrix.Diagonal((r * rnd.uniform(0.9, 1.1), r * rnd.uniform(0.95, 1.25), r * 0.62, 1))
            rings = []
            for k, (rr, zz) in enumerate(((1.0, 0.0), (0.86, 0.5), (0.5, 0.86))):
                rings.append([bm.verts.new(T @ Vector((rr * math.cos(a), rr * math.sin(a), zz))) for a in [i / 8 * math.tau for i in range(8)]])
            tip = bm.verts.new(T @ Vector((0, 0, 1)))
            for a, b in zip(rings, rings[1:]):
                for i in range(8):
                    bm.faces.new((a[i], a[(i + 1) % 8], b[(i + 1) % 8], b[i]))
            for i in range(8):
                bm.faces.new((rings[-1][i], rings[-1][(i + 1) % 8], tip))
    print("beads", len(placed))
    out = []
    for name, b in bms.items():
        ob = W._obj(name, b, m)
        ob.data.name = name
        ob.data.shade_smooth()
        out.append(ob)
    return out


# ---------------------------------------------------------------- the texture

def unwrap(obs):
    for o in bpy.context.scene.objects:
        o.select_set(o in obs)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.0015, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=0.0015)
    bpy.ops.object.mode_set(mode="OBJECT")


def bake(obs, path, size):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.render.bake.margin = 5
    sc.render.bake.use_clear = False
    out = {}
    for kind, samples in (("DIFFUSE", 24), ("AO", 24 if QUICK else 96), ("ROUGHNESS", 4)):
        img = bpy.data.images.new("Ps" + kind, size, size, alpha=False, float_buffer=True)
        img.colorspace_settings.name = "Non-Color"
        for o in obs:
            for m in o.data.materials:
                nt = m.node_tree
                node = nt.nodes.get("BakeTarget") or nt.nodes.new("ShaderNodeTexImage")
                node.name = "BakeTarget"
                node.image = img
                nt.nodes.active = node
        sc.cycles.samples = samples
        rb = sc.render.bake
        rb.use_pass_direct = rb.use_pass_indirect = False
        rb.use_pass_color = True
        for ob in obs:
            for o in sc.objects:
                o.select_set(o == ob)
                o.hide_render = o.name.startswith("Beads") and o != ob          # (no shadow of the beads baked into the steel)
            bpy.context.view_layer.objects.active = ob
            bpy.ops.object.bake(type=kind)
        for o in obs:
            o.hide_render = False
        out[kind] = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)[..., :3]
    ao = np.clip(out["AO"][..., :1], 0, 1)
    lin = np.clip(out["DIFFUSE"], 0, 1) * (0.12 + 0.88 * ao ** 1.3)
    srgb = np.where(lin <= 0.0031308, lin * 12.92, 1.055 * np.power(np.maximum(lin, 1e-8), 1 / 2.4) - 0.055)
    gloss = np.clip(1.0 - out["ROUGHNESS"][..., :1], 0, 1) * (0.25 + 0.75 * ao)
    px = np.concatenate([srgb, gloss], axis=2)[::-1]
    from PIL import Image
    Image.fromarray((np.clip(px, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(path, optimize=True)
    print("baked", path)


def export(obs):
    sc = bpy.context.scene
    marks = []
    for n, p in (("Mark_X", (10, 0, 0)), ("Mark_Y", (0, 10, 0)), ("Mark_Z", (0, 0, 10))):
        e = bpy.data.objects.new(n, None)
        e.location = p
        sc.collection.objects.link(e)
        marks.append(e)
    for o in sc.objects:
        o.select_set(o in obs or o in marks)
    path = os.path.join(OUT, "Pistol.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF", use_mesh_modifiers=True, path_mode="STRIP", embed_textures=False)
    for e in marks:
        bpy.data.objects.remove(e)
    print("exported", path)


# ---------------------------------------------------------------- the preview: the game's own shading (Pistol.shader), pixel by pixel

def norm(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-6)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def shade(tex, N, V, flash=0.0):
    """Pistol.shader's frag, in Unity's axes (tex linear rgb + gloss)."""
    c, g = tex[..., :3], tex[..., 3:4]
    dot = lambda a, b: np.sum(a * b, axis=-1, keepdims=True)
    L1, L2 = norm(np.array([-0.45, 0.75, -0.50])), norm(np.array([0.55, 0.50, 0.70]))
    sat = lambda x: np.clip(x, 0, 1)
    p = 10 + 170 * g * g
    diff = 0.55 + 0.75 * sat(dot(N, L1)) + 0.30 * sat(dot(N, L2)) + flash * 1.2 * sat(0.4 + 0.6 * N[..., 1:2])
    s1 = sat(dot(N, norm(L1 + V))) ** p
    s2 = sat(dot(N, norm(L2 + V))) ** p
    R = 2 * dot(N, V) * N - V
    sky = 0.03 + 0.34 * smooth(-0.05, 0.75, R[..., 1:2]) + 0.42 * smooth(0.16, 0.0, np.abs(R[..., 1:2] - 0.18))
    fres = (1 - sat(dot(N, V))) ** 4
    env = sky * (1 + 2.0 * flash) * g * g
    return c * diff + env * (c * 0.9 + 0.19 + 0.55 * fres) + g * g * (0.60 * s1 + 0.38 * s2) * (1 + 0.8 * flash)


def preview(obs, tex_path):
    from PIL import Image, ImageDraw, ImageFont
    tex = np.asarray(Image.open(tex_path).convert("RGBA")).astype(np.float32) / 255
    rgb = tex[..., :3]
    tex = np.concatenate([np.where(rgb <= 0.04045, rgb / 12.92, ((rgb + 0.055) / 1.055) ** 2.4), tex[..., 3:]], axis=2)
    w, h = 620, 420
    hammer = next(o for o in obs if o.name == "Hammer")
    views = [("its right side", (0.74, 0.05, 0.02), (0, 0.050, -0.024), 0, 0), ("its left side", (-0.74, 0.05, 0.02), (0, 0.050, -0.024), 0, 0),
             ("at the muzzle", (0.27, 0.56, 0.16), (0, 0.045, -0.022), 0, 0), ("from behind, over the sights", (-0.22, -0.52, 0.26), (0, 0.03, -0.018), 0, 0),
             ("the medallion, the rain", (-0.20, -0.055, -0.01), (0, -0.018, -0.030), 0, 0), ("the shot: the slide back", (0.50, 0.24, 0.24), (0, 0.03, -0.018), 1, 0.7)]
    tiles = []
    # each pixel's face, by rays from the camera (the shading wants the surface, not a render of it)
    from mathutils.bvhtree import BVHTree
    font = ImageFont.truetype(os.path.join(ROOT, "Assets", "Resources", "Fonts", "BarlowCondensed-SemiBold.ttf"), 24)
    for label, pos, look, back, cock in views:
        for o in obs:
            if o.name in ("Slide", "BeadsSlide"):
                o.location.y = -0.026 * back
        hammer.matrix_world = Matrix.Translation((0, -0.050, 0.016)) @ Matrix.Rotation(cock, 4, "X") @ Matrix.Translation((0, 0.050, -0.016))
        bpy.context.view_layer.update()
        V, T, UV, NN = [], [], [], []
        for o in obs:
            me = o.data
            me.calc_loop_triangles()
            nm = o.matrix_world.to_3x3()
            base = len(V)
            V += [o.matrix_world @ v.co for v in me.vertices]
            uv = me.uv_layers.active.data
            cn = me.corner_normals
            for t in me.loop_triangles:
                T.append([base + i for i in t.vertices])
                UV.append([uv[l].uv[:] for l in t.loops])
                NN.append([(nm @ cn[l].vector)[:] for l in t.loops])
        tree = BVHTree.FromPolygons(V, T)
        Va, Ta, UVa, Na = np.array([v[:] for v in V]), np.array(T), np.array(UV), np.array(NN)
        pos, look = Vector(pos), Vector(look)
        f = (look - pos).normalized()
        r = f.cross(Vector((0, 0, 1))).normalized()
        u = r.cross(f)
        k = 18.0 / 85
        s2 = 2
        W2, H2 = w * s2, h * s2
        idx = np.full((H2, W2), -1)
        P = np.zeros((H2, W2, 3))
        for j in range(H2):
            for i in range(W2):
                d = (f + r * ((i + 0.5) / W2 * 2 - 1) * k + u * (1 - (j + 0.5) / H2 * 2) * k * H2 / W2)
                hit = tree.ray_cast(pos, d)
                if hit[2] is not None:
                    idx[j, i] = hit[2]
                    P[j, i] = hit[0]
        img = np.zeros((H2, W2, 3), np.float32)
        yy = np.linspace(0.30, 0.16, H2)[:, None, None]
        img[:] = yy
        m = idx >= 0
        tri = Ta[idx[m]]
        a, b, c = Va[tri[:, 0]], Va[tri[:, 1]], Va[tri[:, 2]]
        p = P[m]
        v0, v1, v2 = b - a, c - a, p - a
        d00, d01, d11 = (v0 * v0).sum(1), (v0 * v1).sum(1), (v1 * v1).sum(1)
        d20, d21 = (v2 * v0).sum(1), (v2 * v1).sum(1)
        den = np.maximum(d00 * d11 - d01 * d01, 1e-20)
        bb = (d11 * d20 - d01 * d21) / den
        cc = (d00 * d21 - d01 * d20) / den
        bar3 = np.stack([1 - bb - cc, bb, cc], 1)[..., None]
        uv = (UVa[idx[m]] * bar3).sum(1)
        n = norm((Na[idx[m]] * bar3).sum(1))
        th, tw = tex.shape[:2]
        t = tex[np.clip(((1 - uv[:, 1]) * th).astype(int), 0, th - 1), np.clip((uv[:, 0] * tw).astype(int), 0, tw - 1)]
        view = norm(np.array(pos[:]) - p)
        sw = lambda q: q[:, [0, 2, 1]]                                   # Blender's axes to Unity's
        img[m] = shade(t, sw(n), sw(view), 0.0)
        img = np.clip(img, 0, 1)
        img = np.where(img <= 0.0031308, img * 12.92, 1.055 * np.power(np.maximum(img, 1e-8), 1 / 2.4) - 0.055)
        tile = Image.fromarray((img * 255).astype(np.uint8)).resize((w, h), Image.LANCZOS)
        ImageDraw.Draw(tile).text((14, 8), label, fill=(255, 210, 0), font=font)
        tiles.append(tile)
    sheet = Image.new("RGB", (3 * w + 20, 2 * h + 10), (12, 12, 13))
    for i, im in enumerate(tiles):
        sheet.paste(im, ((i % 3) * (w + 10), (i // 3) * (h + 10)))
    os.makedirs(PREVIEW, exist_ok=True)
    out = os.path.join(PREVIEW, "voss_pistol.png")
    sheet.save(out, optimize=True)
    print("preview", out)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    W.MATS.clear()
    obs = build()
    for o in obs:
        me = o.data
        xs = [o.matrix_world @ v.co for v in me.vertices]
        print("%-8s tris %6d  x %.4f..%.4f  along %.4f..%.4f  up %.4f..%.4f" % (o.name, sum(len(p.vertices) - 2 for p in me.polygons),
              min(v.x for v in xs), max(v.x for v in xs), min(v.y for v in xs), max(v.y for v in xs), min(v.z for v in xs), max(v.z for v in xs)))
    unwrap(obs)
    path = os.path.join("/tmp" if QUICK else OUT, "Pistol.png")
    bake(obs, path, 1024 if QUICK else 2048)
    if not QUICK:
        export(obs)
    preview(obs, path)


if __name__ == "__main__":
    main()
