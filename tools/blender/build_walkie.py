"""Maya's walkie-talkie (chapters 4 to 7 and the walk-out): a small handheld radio, modelled part by
part and baked, for StoryControls.MakeWalkie (Assets/Resources/Story/Props/Walkie.fbx + Walkie.png).

It keeps the old primitive walkie's frame exactly, so every hold and placement still lines up:
  the root origin at the middle of the base; +y up (the antenna end); the front (speaker, screen,
  status light) towards -z; the antenna at +x; the body 60 x 130 x 35 mm (x -0.03..0.03,
  y 0.005..0.135, z -0.0175..0.0175), the antenna's tip at y 0.22.

The parts:
  the shell      a moulded front housing with chamfered edges, the battery pack behind it on its own
                 seam (a dark groove all round), a latch at its foot
  the front      the speaker: a round recess with a raised lip and a grille plate with 37 real holes
                 over dark cloth; the LCD in its bezel (the channel, signal bars, a battery icon), three
                 keys under it, the status LED's bezel and lens (StoryControls.WalkieLed), the mic's
                 slots, two screws, the model plate
  the sides      ribbed rubber grips; the push-to-talk bar (ribbed, raised) with two small keys under
                 it on the left; the accessory jack's rubber flap on the right
  the top        the channel and volume knobs (fluted, an index mark each), the antenna: a rubber boot
                 with its rings, three tapering segments with collars, a ball tip
  the back       the belt clip on its hinge pin, its sprung lip, ribs; four screws; the battery label
  the base       charging contacts, the lanyard eyelet

Blender X = Unity x, Blender Y = Unity z (depth), Blender Z = Unity y (up). Metres.

    /home/user/.venv-blender/bin/python tools/blender/build_walkie.py             # build, bake, export, preview
    /home/user/.venv-blender/bin/python tools/blender/build_walkie.py --preview   # the preview sheet only (no bake)
"""
import math
import os
import sys

import bpy  # noqa: E402  (bpy first: it brings bmesh)
import bmesh  # noqa: E402
from mathutils import Matrix, Vector

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "Story", "Props")
PREVIEW = os.path.join(ROOT, "docs", "previews", "road")

# the frame (Blender coordinates)
HW, HD = 0.030, 0.0175            # half width (x), half depth (y)
Z0, Z1 = 0.005, 0.135             # base, top
FRONT, BACK = -HD, HD
SEAM_Y = 0.0045                   # the battery seam (front housing | battery pack)
ANT_X = 0.018                     # the antenna's axis
LED = Vector((-0.017, FRONT - 0.0004, 0.1225))   # the status LED's lens centre (Unity: -0.017, 0.1225, -0.0179)
LCD_C, LCD_W, LCD_H = Vector((0.0, FRONT, 0.0925)), 0.036, 0.019
SPK_C, SPK_R = Vector((0.0, FRONT, 0.046)), 0.0195

MATS = {}


def mat(name, g, rough=0.5, metal=0.0, spec=0.5, emit=0.0):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (g, g, g, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    try:
        b.inputs["Specular IOR Level"].default_value = spec
    except KeyError:
        pass
    if emit > 0:
        b.inputs["Emission Color"].default_value = (1, 1, 1, 1)
        b.inputs["Emission Strength"].default_value = emit
    MATS[name] = m
    return m


def materials():
    return {
        "shell": mat("WkShell", 0.50, 0.42),            # moulded plastic, light grey
        "pack": mat("WkPack", 0.46, 0.5),               # the battery pack, a shade darker
        "rubber": mat("WkRubber", 0.035, 0.85, spec=0.2),
        "dark": mat("WkDarkPlastic", 0.05, 0.45),
        "knob": mat("WkKnob", 0.07, 0.38),
        "metal": mat("WkMetal", 0.62, 0.3, metal=1.0),
        "contact": mat("WkContact", 0.75, 0.25, metal=1.0),
        "glass": mat("WkLcdGlass", 0.035, 0.08, spec=0.9),
        "lcd": mat("WkLcd", 0.20, 0.25, spec=0.8),                 # the unlit LCD's grey
        "seg": mat("WkLcdSegment", 0.02, 0.6),
        "cloth": mat("WkCloth", 0.008, 1.0, spec=0.05),
        "label": mat("WkLabel", 0.80, 0.7),
        "print": mat("WkPrint", 0.04, 0.7),
        "lens": mat("WkLedLens", 0.10, 0.1, spec=0.9),
        "white": mat("WkMark", 0.92, 0.6),
    }


# ---------------------------------------------------------------- mesh helpers

def _obj(name, bm, m):
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def _bevel_all(bm, off, segs):
    if off <= 0:
        return
    bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=off, segments=segs, profile=0.5,
                    affect="EDGES", clamp_overlap=True)


def box(name, c, s, m, bevel=0.0, segs=2, rot=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(s), verts=bm.verts)
    _bevel_all(bm, bevel, segs)
    M = Matrix.Translation(Vector(c))
    if rot is not None:
        M = M @ rot
    bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
    return _obj(name, bm, m)


def cyl(name, c, r, h, m, axis="Z", n=24, r2=None, bevel=0.0, segs=2):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=h)
    _bevel_all(bm, bevel, segs)
    R = {"Z": Matrix.Identity(4), "X": Matrix.Rotation(math.pi / 2, 4, "Y"), "Y": Matrix.Rotation(math.pi / 2, 4, "X")}[axis]
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ R, verts=bm.verts)
    return _obj(name, bm, m)


def torus(name, c, R, r, m, axis="Z", n1=32, n2=8):
    bm = bmesh.new()
    rings = []
    for i in range(n1):
        a = i / n1 * math.tau
        ring = []
        for j in range(n2):
            b = j / n2 * math.tau
            ring.append(bm.verts.new(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b))))
        rings.append(ring)
    for i in range(n1):
        a, b2 = rings[i], rings[(i + 1) % n1]
        for j in range(n2):
            bm.faces.new((a[j], b2[j], b2[(j + 1) % n2], a[(j + 1) % n2]))
    Rm = {"Z": Matrix.Identity(4), "X": Matrix.Rotation(math.pi / 2, 4, "Y"), "Y": Matrix.Rotation(math.pi / 2, 4, "X")}[axis]
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ Rm, verts=bm.verts)
    return _obj(name, bm, m)


def sphere(name, c, r, m, squash=(1, 1, 1), sub=3):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    for v in bm.verts:
        v.co = Vector((v.co.x * squash[0], v.co.y * squash[1], v.co.z * squash[2])) + Vector(c)
    return _obj(name, bm, m)


def fluted(name, c, r, h, m, flutes=18, depth=0.12):
    """A knob: a fluted (knurled) cylinder, its top edge rounded."""
    bm = bmesh.new()
    n = flutes * 2
    rings = []
    for k, (z, rr) in enumerate(((0.0, 1.0), (h * 0.8, 1.0), (h * 0.93, 0.93), (h, 0.78))):
        ring = []
        for i in range(n):
            a = i / n * math.tau
            f = 1.0 - (depth if i % 2 else 0.0) * (1.0 if k < 2 else 0.5)
            ring.append(bm.verts.new((math.cos(a) * r * rr * f, math.sin(a) * r * rr * f, z)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.translate(bm, vec=Vector(c), verts=bm.verts)
    return _obj(name, bm, m)


def boolean(target, cutters, op="DIFFERENCE"):
    """Cut (or join) `cutters` into target, applied; the cutters are removed."""
    if not cutters:
        return target
    for c in cutters[1:]:
        join([cutters[0], c])
    cutter = cutters[0]
    mod = target.modifiers.new("bool", "BOOLEAN")
    mod.operation = op
    mod.solver = "EXACT"
    mod.object = cutter
    cutter.hide_render = True
    cutter.hide_set(True)
    bpy.context.view_layer.objects.active = target
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.data.objects.remove(cutter)
    return target


def join(obs):
    obs = [o for o in obs if o is not None]
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in obs:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    return obs[0]


def text(name, s, c, size, m, depth=0.00025, rot=None, align="CENTER"):
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = s
    cu.size = size
    cu.extrude = depth
    cu.align_x = align
    cu.align_y = "CENTER"
    ob = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(ob)
    ob.matrix_world = Matrix.Translation(Vector(c)) @ (rot if rot is not None else Matrix.Identity(4))
    for o in bpy.context.scene.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target="MESH")
    ob = bpy.context.view_layer.objects.active
    ob.data.materials.clear()
    ob.data.materials.append(m)
    return ob


# facing the front (-Y): text reads on the XZ plane, its face towards -Y
FACE_FRONT = Matrix.Rotation(math.pi / 2, 4, "X")
FACE_BACK = Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Rotation(math.pi, 4, "Y")


# ---------------------------------------------------------------- the parts

def build(M):
    parts = []
    P = parts.append
    # ---- the shell: the front housing (chamfered), the battery pack behind it on its own seam
    front = box("Front", (0, (FRONT + SEAM_Y) / 2, (Z0 + Z1) / 2), (2 * HW, SEAM_Y - FRONT, Z1 - Z0), M["shell"], bevel=0.0042, segs=3)
    # a moulded shoulder: the front face's border stands proud of a shallow field
    recess = box("FieldCut", (0, FRONT - 0.0004, (Z0 + Z1) / 2 + 0.002), (2 * HW - 0.0075, 0.0016, Z1 - Z0 - 0.020), M["shell"], bevel=0.0028, segs=2)
    # the speaker's round recess, the LCD's window, the LED's socket
    spk = cyl("SpkCut", SPK_C + Vector((0, 0.0002, 0)), SPK_R + 0.0012, 0.0036, M["shell"], axis="Y", n=48)
    lcd = box("LcdCut", LCD_C + Vector((0, 0.0002, 0)), (LCD_W + 0.004, 0.0032, LCD_H + 0.004), M["shell"], bevel=0.0012, segs=2)
    led = cyl("LedCut", LED + Vector((0, 0.0004, 0)), 0.0026, 0.003, M["shell"], axis="Y", n=20)
    mic = [box("MicCut%d" % k, (0.006 + k * 0.0026, FRONT, 0.1205), (0.0011, 0.003, 0.0045), M["shell"], bevel=0.0004, segs=1) for k in range(4)]
    boolean(front, [recess, spk, lcd, led] + mic)
    P(front)
    pack = box("Pack", (0, (SEAM_Y + 0.0009 + BACK) / 2, (Z0 + Z1) / 2), (2 * HW - 0.0012, BACK - SEAM_Y - 0.0009, Z1 - Z0 - 0.0012), M["pack"], bevel=0.0040, segs=3)
    P(pack)
    P(box("SeamCore", (0, SEAM_Y + 0.0003, (Z0 + Z1) / 2), (2 * HW - 0.0045, 0.0016, Z1 - Z0 - 0.0045), M["dark"]))   # the dark groove all round
    # the latch at the pack's foot: a slider in a slot, ridged
    P(box("LatchSlot", (0, BACK - 0.0002, 0.0135), (0.020, 0.0016, 0.0075), M["dark"], bevel=0.0007, segs=1))
    P(box("Latch", (0, BACK + 0.0004, 0.0135), (0.012, 0.0016, 0.0055), M["pack"], bevel=0.0006, segs=1))
    for k in range(5):
        P(box("LatchRib%d" % k, (-0.004 + k * 0.002, BACK + 0.0012, 0.0135), (0.0007, 0.0006, 0.0045), M["pack"]))

    # ---- the speaker: the lip, the dark cloth, the grille plate with its holes
    P(torus("SpkLip", SPK_C + Vector((0, -0.0004, 0)), SPK_R + 0.0016, 0.0009, M["shell"], axis="Y", n1=48, n2=8))
    P(cyl("SpkCloth", SPK_C + Vector((0, 0.0018, 0)), SPK_R + 0.0012, 0.0008, M["cloth"], axis="Y", n=48))
    plate = cyl("SpkPlate", SPK_C + Vector((0, 0.0006, 0)), SPK_R, 0.0009, M["dark"], axis="Y", n=48, bevel=0.0003, segs=1)
    holes = []
    for ring, (rr, cnt) in enumerate(((0.0, 1), (0.0047, 6), (0.0092, 12), (0.0137, 18))):
        for i in range(cnt):
            a = i / cnt * math.tau + ring * 0.26
            p = SPK_C + Vector((math.cos(a) * rr, 0.0006, math.sin(a) * rr))
            holes.append(cyl("Hole", p, 0.00115, 0.004, M["dark"], axis="Y", n=12))
    boolean(plate, holes)
    P(plate)

    # ---- the LCD: a bezel, the glass, the grey field with its segments (channel 07, signal, battery)
    P(box("LcdBezel", LCD_C + Vector((0, 0.0009, 0)), (LCD_W + 0.0034, 0.0012, LCD_H + 0.0034), M["dark"], bevel=0.0008, segs=2))
    P(box("LcdField", LCD_C + Vector((0, 0.0006, 0)), (LCD_W, 0.0008, LCD_H), M["lcd"]))     # its face at FRONT + 0.0002
    seg = M["seg"]
    sz = 0.0007

    def digit(x0, z0, on, w=0.0042, h=0.0090):
        # seven segments: a top, b top-right, c bottom-right, d bottom, e bottom-left, f top-left, g middle
        y = FRONT - 0.00005
        bars = {"a": ((x0, z0 + h / 2), (w, sz)), "d": ((x0, z0 - h / 2), (w, sz)), "g": ((x0, z0), (w, sz)),
                "b": ((x0 + w / 2, z0 + h / 4), (sz, h / 2)), "c": ((x0 + w / 2, z0 - h / 4), (sz, h / 2)),
                "e": ((x0 - w / 2, z0 - h / 4), (sz, h / 2)), "f": ((x0 - w / 2, z0 + h / 4), (sz, h / 2))}
        for k in on:
            (cx, cz), (sw, sh) = bars[k]
            P(box("Seg", (cx, y, cz), (sw, 0.0003, sh), seg))
    digit(LCD_C.x + 0.0015, LCD_C.z - 0.0005, "abcdef")      # 0
    digit(LCD_C.x + 0.0085, LCD_C.z - 0.0005, "abc")         # 7
    for k in range(4):                                       # signal bars, rising
        h = 0.0016 + k * 0.0011
        P(box("Sig", (LCD_C.x - 0.0150 + k * 0.0017, FRONT - 0.00005, LCD_C.z + 0.0038 - 0.0040 + h / 2), (0.0011, 0.0003, h), seg))
    bx, bz = LCD_C.x - 0.0118, LCD_C.z - 0.0052               # the battery icon: outline, nub, one bar left
    for (cx, cz, sw, sh) in ((bx, bz + 0.0016, 0.0074, 0.0005), (bx, bz - 0.0016, 0.0074, 0.0005), (bx - 0.0035, bz, 0.0005, 0.0037),
                             (bx + 0.0035, bz, 0.0005, 0.0037), (bx + 0.0042, bz, 0.0007, 0.0016), (bx - 0.0024, bz, 0.0014, 0.0022)):
        P(box("Bat", (cx, FRONT - 0.00005, cz), (sw, 0.0003, sh), seg))
    P(box("ChLabel", (LCD_C.x - 0.0060, FRONT - 0.00005, LCD_C.z + 0.0058), (0.0042, 0.0003, 0.0011), seg))   # "CH"

    # ---- the keys under the screen (menu, up, down), the status LED, the mic, the front screws, the plate
    for k, x in enumerate((-0.0125, 0.0, 0.0125)):
        c = Vector((x, FRONT - 0.0002, 0.0745))
        P(torus("KeyRing%d" % k, c, 0.0031, 0.00045, M["dark"], axis="Y", n1=24, n2=6))
        P(cyl("Key%d" % k, c + Vector((0, -0.0005, 0)), 0.0026, 0.0016, M["rubber"], axis="Y", n=20, bevel=0.0005, segs=2))
    P(box("KeyMarkUp", (0.0, FRONT - 0.0014, 0.0752), (0.0016, 0.0002, 0.0005), M["white"], rot=Matrix.Rotation(math.radians(30), 4, "Y")))
    P(box("KeyMarkUp2", (0.0, FRONT - 0.0014, 0.0752), (0.0016, 0.0002, 0.0005), M["white"], rot=Matrix.Rotation(math.radians(-30), 4, "Y")))
    P(box("KeyMarkMenu", (-0.0125, FRONT - 0.0014, 0.0745), (0.0024, 0.0002, 0.0004), M["white"]))
    P(box("KeyMarkDn", (0.0125, FRONT - 0.0014, 0.0745), (0.0024, 0.0002, 0.0004), M["white"]))
    P(torus("LedBezel", LED + Vector((0, 0.0002, 0)), 0.0024, 0.0006, M["metal"], axis="Y", n1=24, n2=6))
    P(sphere("LedLens", LED + Vector((0, 0.0012, 0)), 0.0019, M["lens"], squash=(1, 0.7, 1), sub=3))
    for (x, z) in ((-0.0225, 0.0128), (0.0225, 0.0128)):
        screw(P, M, Vector((x, FRONT - 0.0001, z)), Vector((0, -1, 0)))
    P(box("Plate", (0, FRONT - 0.0003, 0.0128), (0.026, 0.0008, 0.0062), M["dark"], bevel=0.0006, segs=1))
    P(text("PlateText", "KT-22", (0, FRONT - 0.0008, 0.0127), 0.0048, M["white"], rot=FACE_FRONT))

    # ---- the sides: ribbed rubber grips; the push-to-talk bar and its two keys (left, -x); the jack's flap (right)
    for s in (-1, 1):
        x = s * HW
        P(box("Grip%d" % s, (x + s * 0.0004, -0.0015, 0.064), (0.0018, 0.0215, 0.078), M["rubber"], bevel=0.0007, segs=2))
        for k in range(14):
            P(box("GripRib", (x + s * 0.0014, -0.0015, 0.029 + k * 0.0052), (0.0008, 0.019, 0.0016), M["rubber"], bevel=0.0003, segs=1))
    ptt = box("Ptt", (-HW - 0.0022, -0.0025, 0.083), (0.0040, 0.0150, 0.034), M["rubber"], bevel=0.0018, segs=3)
    P(ptt)
    for k in range(7):
        P(box("PttRib", (-HW - 0.0044, -0.0025, 0.0725 + k * 0.0035), (0.0008, 0.0125, 0.0013), M["rubber"], bevel=0.0003, segs=1))
    P(text("PttText", "PTT", (-HW - 0.0047, -0.0025, 0.0995), 0.0036, M["white"],
           rot=Matrix.Rotation(-math.pi / 2, 4, "Z") @ FACE_FRONT))
    for k, z in enumerate((0.0545, 0.0435)):
        P(cyl("SideKey%d" % k, (-HW - 0.0016, -0.0025, z), 0.0030, 0.0028, M["rubber"], axis="X", n=20, bevel=0.0007, segs=2))
    flap = box("JackFlap", (HW + 0.0014, -0.0005, 0.1125), (0.0016, 0.0115, 0.0135), M["rubber"], bevel=0.0010, segs=2)
    P(flap)
    P(box("JackTab", (HW + 0.0026, -0.0005, 0.1205), (0.0018, 0.0050, 0.0035), M["rubber"], bevel=0.0007, segs=1))

    # ---- the top: the volume and channel knobs, the antenna (boot, rings, three segments, the tip)
    for name, x, r, h in (("Volume", -0.0135, 0.0068, 0.0105), ("Channel", 0.0020, 0.0052, 0.0085)):
        P(cyl(name + "Collar", (x, 0.0, Z1 + 0.0009), r + 0.0012, 0.0018, M["dark"], n=28, bevel=0.0004, segs=1))
        P(fluted(name + "Knob", (x, 0.0, Z1 + 0.0016), r, h, M["knob"], flutes=18))
        P(box(name + "Mark", (x, -r * 0.55, Z1 + 0.0016 + h + 0.00008), (0.0009, r * 0.75, 0.0003), M["white"]))
        P(cyl(name + "Cap", (x, 0.0, Z1 + 0.0016 + h - 0.0003), r * 0.55, 0.0008, M["dark"], n=20))
    a = Vector((ANT_X, 0.0, Z1))
    P(cyl("AntSeat", a + Vector((0, 0, 0.0012)), 0.0068, 0.0024, M["dark"], n=28, bevel=0.0005, segs=1))
    P(cyl("AntBoot", a + Vector((0, 0, 0.0095)), 0.0056, 0.0150, M["rubber"], r2=0.0047, n=24, bevel=0.0006, segs=2))
    for k in range(4):
        P(torus("AntRing", a + Vector((0, 0, 0.0045 + k * 0.0030)), 0.0057 - k * 0.0002, 0.00055, M["rubber"], n1=24, n2=6))
    z = Z1 + 0.017
    for k, (ln, r0, r1) in enumerate(((0.024, 0.0040, 0.0035), (0.020, 0.0031, 0.0027), (0.0165, 0.0024, 0.0020))):
        P(cyl("AntSeg%d" % k, (ANT_X, 0.0, z + ln / 2), r0, ln, M["rubber"], r2=r1, n=18))
        P(cyl("AntCollar%d" % k, (ANT_X, 0.0, z + 0.0012), r0 + 0.0007, 0.0022, M["dark"], n=18, bevel=0.0004, segs=1))
        z += ln
    P(sphere("AntTip", (ANT_X, 0.0, 0.2175), 0.0032, M["rubber"], squash=(1, 1, 0.9)))

    # ---- the back: the belt clip on its hinge, four screws, the battery label
    cx, cz0, cz1 = 0.0, 0.050, 0.118
    clip = clip_plate(M["dark"], cx, cz0, cz1)
    P(clip)
    P(cyl("ClipPin", (cx, BACK + 0.0034, cz1 - 0.0010), 0.0019, 0.0236, M["metal"], axis="X", n=16))
    for s in (-1, 1):
        P(box("ClipLug%d" % s, (s * 0.0128, BACK + 0.0018, cz1 - 0.0010), (0.0032, 0.0044, 0.0080), M["dark"], bevel=0.0008, segs=1))
    P(box("ClipBase", (cx, BACK + 0.0006, cz1 - 0.0045), (0.030, 0.0014, 0.012), M["dark"], bevel=0.0006, segs=1))
    for (x, z) in ((-0.0215, 0.022), (0.0215, 0.022), (-0.0215, 0.126), (0.0215, 0.126)):
        screw(P, M, Vector((x, BACK + 0.0001, z)), Vector((0, 1, 0)))
    P(box("Label", (0, BACK + 0.00015, 0.0335), (0.034, 0.0003, 0.0145), M["label"], bevel=0.0001, segs=1))
    for k in range(3):
        P(box("LabelLine", (0.004 - (k % 2) * 0.003, BACK + 0.0004, 0.0375 - k * 0.0032), (0.024 - k * 0.004, 0.0002, 0.0009), M["print"]))
    P(box("LabelMark", (-0.0125, BACK + 0.0004, 0.0305), (0.005, 0.0002, 0.005), M["print"]))

    # ---- the base: the charging contacts, the lanyard eyelet
    for s in (-1, 1):
        P(box("Contact%d" % s, (s * 0.008, 0.008, Z0 - 0.0001), (0.0045, 0.0030, 0.0006), M["contact"], bevel=0.0002, segs=1))
    P(box("EyeletBase", (-HW - 0.0006, BACK - 0.0045, Z0 + 0.0075), (0.0030, 0.0070, 0.0080), M["dark"], bevel=0.0008, segs=1))
    P(torus("Eyelet", (-HW - 0.0024, BACK - 0.0045, Z0 + 0.0060), 0.0026, 0.0008, M["dark"], axis="X", n1=20, n2=6))
    return parts


def screw(P, M, c, n):
    """A pan-head screw sunk in a counterbore: the head, the cross recess cut into it."""
    axis = "Y"
    P(cyl("ScrewBore", c + n * 0.0001, 0.0019, 0.0006, M["dark"], axis=axis, n=20))
    head = cyl("ScrewHead", c + n * 0.0004, 0.00135, 0.0007, M["metal"], axis=axis, n=20, bevel=0.0003, segs=2)
    cuts = [box("X1", c + n * 0.0009, (0.0016, 0.0008, 0.00035), M["metal"]),
            box("X2", c + n * 0.0009, (0.00035, 0.0008, 0.0016), M["metal"])]
    boolean(head, cuts)
    P(head)


def clip_plate(m, cx, z0, z1):
    """The belt clip: a plate standing off the back, curved, the lower lip sprung outwards; ribs on it."""
    bm = bmesh.new()
    nz, nx = 14, 6
    w, t = 0.026, 0.0022
    grid = []
    for i in range(nz + 1):
        z = z1 - (z1 - z0) * i / nz
        u = i / nz
        y = BACK + 0.0040 + 0.0012 * math.sin(u * math.pi) + (0.0035 * ((u - 0.82) / 0.18) ** 2 if u > 0.82 else 0.0)
        row = []
        for j in range(nx + 1):
            x = cx - w / 2 + w * j / nx
            bow = 0.0008 * (1 - (2 * j / nx - 1) ** 2)
            row.append((Vector((x, y + bow, z)), Vector((x, y + bow + t, z))))
        grid.append(row)
    vin = [[bm.verts.new(p[0]) for p in row] for row in grid]
    vout = [[bm.verts.new(p[1]) for p in row] for row in grid]
    for i in range(nz):
        for j in range(nx):
            bm.faces.new((vin[i][j], vin[i + 1][j], vin[i + 1][j + 1], vin[i][j + 1]))
            bm.faces.new((vout[i][j], vout[i][j + 1], vout[i + 1][j + 1], vout[i + 1][j]))
    for i in range(nz):
        for j in (0, nx):
            bm.faces.new((vin[i][j], vout[i][j], vout[i + 1][j], vin[i + 1][j]))
    for i in (0, nz):
        for j in range(nx):
            bm.faces.new((vin[i][j], vin[i][j + 1], vout[i][j + 1], vout[i][j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = _obj("Clip", bm, m)
    ribs = []
    for k in range(6):
        z = z0 + 0.012 + k * 0.0075
        u = (z1 - z) / (z1 - z0)
        y = BACK + 0.0040 + 0.0012 * math.sin(u * math.pi) + t + 0.0004
        ribs.append(box("ClipRib", (cx, y, z), (w - 0.006, 0.0010, 0.0014), m, bevel=0.0003, segs=1))
    return join([ob] + ribs)


# ---------------------------------------------------------------- the old one (for the comparison)

def old_walkie(M, at):
    """StoryControls.MakeWalkie before this model: four primitives (two cubes for the speaker and button)."""
    body = mat("OldBody", 0.82, 0.6)
    dark = mat("OldDark", 0.08, 0.6)
    obs = [box("OldA", at + Vector((0, 0, 0.07)), (0.06, 0.035, 0.13), body),
           cyl("OldB", at + Vector((0.018, 0, 0.17)), 0.004, 0.10, dark, n=20),
           box("OldC", at + Vector((0, -0.019, 0.09)), (0.042, 0.004, 0.04), dark),
           box("OldD", at + Vector((0, -0.019, 0.035)), (0.02, 0.004, 0.02), dark)]
    return join(obs)


# ---------------------------------------------------------------- bake, export, preview

def studio(strength=1.0):
    sc = bpy.context.scene
    w = sc.world or bpy.data.worlds.new("W")
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.32, 0.32, 0.33, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.55 * strength

    def area(name, loc, energy, size, target=(0, 0, 0.07)):
        ld = bpy.data.lights.new(name, "AREA")
        ld.energy = energy * strength
        ld.size = size
        ob = bpy.data.objects.new(name, ld)
        sc.collection.objects.link(ob)
        ob.location = loc
        d = Vector(target) - Vector(loc)
        ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        return ob
    area("Key", (-0.25, -0.35, 0.42), 26.0, 0.35)        # top, front, left
    area("Fill", (0.40, -0.20, 0.12), 8.0, 0.5)          # the right
    area("Rim", (0.10, 0.40, 0.35), 12.0, 0.3)           # behind, high
    area("Under", (0.0, -0.3, -0.25), 2.5, 0.6)          # a floor's bounce


def main():
    preview_only = "--preview" in sys.argv
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()
    M = materials()
    parts = build(M)
    wk = join(parts)
    wk.name = "Walkie"
    wk.data.name = "Walkie"
    # merge materials into the one baked material slot order (all kept for the bake; one texture comes out)
    bpy.context.view_layer.objects.active = wk
    print("Walkie faces:", len(wk.data.polygons), " tris:", sum(len(p.vertices) - 2 for p in wk.data.polygons))
    bb = [wk.matrix_world @ Vector(c) for c in wk.bound_box]
    print("bounds x %.4f..%.4f  y(depth) %.4f..%.4f  z(up) %.4f..%.4f" % (min(v.x for v in bb), max(v.x for v in bb), min(v.y for v in bb),
                                                                          max(v.y for v in bb), min(v.z for v in bb), max(v.z for v in bb)))
    studio(0.62)
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(PREVIEW, exist_ok=True)
    tex_path = os.path.join(OUT, "Walkie.png")
    if not preview_only:
        unwrap(wk)
        bake(wk, tex_path, 1024, 160)
        export(wk)
    preview(wk, M, tex_path if os.path.exists(tex_path) else None)


def unwrap(ob):
    for o in bpy.context.scene.objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.004, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(margin=0.004)
    bpy.ops.object.mode_set(mode="OBJECT")


def bake(ob, path, size, samples):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    img = bpy.data.images.new("WalkieBake", size, size, alpha=False)
    for m in ob.data.materials:
        nt = m.node_tree
        node = nt.nodes.get("BakeTarget") or nt.nodes.new("ShaderNodeTexImage")
        node.name = "BakeTarget"
        node.image = img
        for n in nt.nodes:
            n.select = False
        node.select = True
        nt.nodes.active = node
    rb = sc.render.bake
    rb.margin = 6
    rb.use_pass_direct = rb.use_pass_indirect = rb.use_pass_diffuse = True
    rb.use_pass_glossy = False                # view-independent: no highlights baked where they'd be wrong
    rb.use_pass_transmission = rb.use_pass_emit = True
    for o in sc.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.bake(type="COMBINED")
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    from PIL import Image, ImageFilter
    Image.open(path).convert("RGB").filter(ImageFilter.GaussianBlur(0.6)).save(path)
    print("baked", path)


def export(ob):
    marks = []
    for n, p in (("Mark_X", (10, 0, 0)), ("Mark_Y", (0, 10, 0)), ("Mark_Z", (0, 0, 10))):
        e = bpy.data.objects.new(n, None)
        e.location = p
        bpy.context.scene.collection.objects.link(e)
        marks.append(e)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in [ob] + marks:
        o.select_set(True)
    path = os.path.join(OUT, "Walkie.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", use_mesh_modifiers=True, path_mode="STRIP",
                             embed_textures=False)
    for e in marks:
        bpy.data.objects.remove(e)
    print("exported", path)


def preview(wk, M, tex_path):
    """A sheet: the new walkie (as the game shows it: the bake, unlit) from the front, three-quarter, the
    back, the left side and in close-up; the old primitive one beside it at the same scale."""
    sc = bpy.context.scene
    if tex_path:
        img = bpy.data.images.load(tex_path, check_existing=True)
        unlit = bpy.data.materials.new("WalkieUnlit")
        unlit.use_nodes = True
        nt = unlit.node_tree
        nt.nodes.clear()
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = img
        e = nt.nodes.new("ShaderNodeEmission")
        o = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(t.outputs[0], e.inputs[0])
        nt.links.new(e.outputs[0], o.inputs[0])
        wk.data.materials.clear()
        wk.data.materials.append(unlit)
        for ob in list(sc.objects):
            if ob.type == "LIGHT":
                bpy.data.objects.remove(ob)
        sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.13, 0.13, 0.14, 1)
        sc.world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    old = old_walkie(M, Vector((0.16, 0.0, 0.0)))
    if tex_path:
        for m in old.data.materials:          # the old one was Unlit/Color too
            b = m.node_tree.nodes["Principled BSDF"]
            b.inputs["Emission Color"].default_value = b.inputs["Base Color"].default_value
            b.inputs["Emission Strength"].default_value = 1.0
            b.inputs["Base Color"].default_value = (0, 0, 0, 1)
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 48
    sc.cycles.device = "CPU"
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 520, 520
    cd = bpy.data.cameras.new("PreviewCam")
    cd.lens = 85
    cam = bpy.data.objects.new("PreviewCam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    views = [("front", (0.0, -0.62, 0.11), (0.0, 0.0, 0.11), True),
             ("three-quarter", (-0.36, -0.50, 0.26), (0.0, 0.0, 0.10), True),
             ("back (belt clip, battery)", (0.30, 0.50, 0.20), (0.0, 0.0, 0.09), True),
             ("left side (push-to-talk)", (-0.62, -0.05, 0.12), (0.0, 0.0, 0.11), True),
             ("close: grille, LCD, keys, LED", (-0.10, -0.24, 0.16), (0.0, -0.01, 0.085), True),
             ("old (4 primitives), same scale", (0.16 - 0.36, -0.50, 0.26), (0.16, 0.0, 0.10), False)]
    from PIL import Image, ImageDraw, ImageFont
    tiles = []
    tmp = os.path.join(PREVIEW, "_walkie_tile.png")
    for label, pos, look, new in views:
        cam.location = pos
        cam.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
        wk.hide_render = not new
        old.hide_render = new
        sc.render.filepath = tmp
        bpy.ops.render.render(write_still=True)
        tiles.append((label, Image.open(tmp).convert("RGB").copy()))
    os.remove(tmp)
    font = ImageFont.truetype(os.path.join(ROOT, "Assets", "Resources", "Fonts", "BarlowCondensed-SemiBold.ttf"), 22)
    sheet = Image.new("RGB", (3 * 530, 2 * 560), (20, 20, 20))
    d = ImageDraw.Draw(sheet)
    for i, (label, im) in enumerate(tiles):
        x, y = (i % 3) * 530, (i // 3) * 560
        sheet.paste(im, (x + 5, y + 34))
        d.text((x + 10, y + 6), label, fill=(255, 210, 0), font=font)
    out = os.path.join(PREVIEW, "walkie.png" if tex_path else "walkie_model.png")
    sheet.save(out, optimize=True)
    print("preview", out)


if __name__ == "__main__":
    main()
