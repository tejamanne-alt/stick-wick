"""CHAPTER 5 · THE ROAD without Unity: every shot of the chapter rebuilt in Blender and rendered at a
phone's 19.5:9, letterboxed as the game letterboxes it, to docs/previews/road/.

What is in each frame is what the game puts there:
  the set          Assets/Art/Road/RoadSet.fbx with its baked textures shown unlit (the game's
                   Unlit/Texture), back faces culled; the lightning bake for the shots on a strike;
                   RoadBuilder's additive extras (the headlight beams, glows and pool, the floodlight
                   cones, the mist strips) and the windscreen's faint glass
  the car          RoadCar's pivots as RoadBuilder makes them, driven as StoryRoad drives them
                   (RoadDrive's path, heading, pitch, body roll, steering, the wheels)
  him              Assets/Art/StickmanV4 (the body, the story clips: sit_drive / sit_drive_talk / walk),
                   ink black with his white eyes and the ribbon on his left wrist, at the code's seat
  the walkie       Assets/Resources/Story/Props/Walkie.fbx and its bake, on the seat or in his hand
  the camera       the code's position, look-at and vertical field of view (Assets/Scripts/Level/
                   RoadShots.cs is read for the numbers), near clip 0.1 m as the game's camera

    /home/user/.venv-blender/bin/python tools/blender/road_shots.py             # every shot
    /home/user/.venv-blender/bin/python tools/blender/road_shots.py --only 5.2a,5.3   # some
    /home/user/.venv-blender/bin/python tools/blender/road_shots.py --before    # the chapter as it was
    /home/user/.venv-blender/bin/python tools/blender/road_shots.py --filmstrip # the car along the path

Unity (x, y, z) is Blender (x, z, y) here, as in all the set builders."""
import math
import os
import re
import sys

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ART = os.environ.get("ROAD_ART", os.path.join(ROOT, "Assets", "Art", "Road"))
HERO = os.path.join(ROOT, "Assets", "Art", "StickmanV4")
PROPS = os.path.join(ROOT, "Assets", "Resources", "Story", "Props")
LEVEL = os.path.join(ROOT, "Assets", "Scripts", "Level")
OUT = os.path.join(ROOT, "docs", "previews", "road")
TMP = os.environ.get("ROAD_SHOTS_TMP", "/tmp/road_shots")
REACH = True                        # the talking hand reached to the mouth (StoryIntro.WalkieUp); --clip-hand: the clip alone
W, H = 780, 360                     # 19.5:9
BAR = 92.0 / 720.0                  # the story's letterbox, a fraction of the height (top and bottom)

# ---------------------------------------------------------------- Unity <-> Blender

T3 = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0)))


def B(v):
    return Vector((v[0], v[2], v[1]))


def rot_b(Ru):
    """A Unity rotation (3x3, Unity axes) as the Blender rotation of a mesh built in Blender's axes."""
    return T3 @ Ru @ T3


def mat_b(pos_u, Ru, scale=1.0):
    M = rot_b(Ru).to_4x4()
    M.translation = B(pos_u)
    return M @ Matrix.Diagonal((scale, scale, scale, 1.0))


def rx(d):
    return Matrix.Rotation(math.radians(d), 3, "X")


def ry(d):
    return Matrix.Rotation(math.radians(d), 3, "Y")


def rz(d):
    return Matrix.Rotation(math.radians(d), 3, "Z")


def euler_u(x, y, z):
    """Quaternion.Euler(x, y, z): z first, then x, then y."""
    return ry(y) @ rx(x) @ rz(z)


def look_u(fwd, up=Vector((0, 1, 0))):
    """Quaternion.LookRotation(fwd, up) as a matrix (columns: right, up, forward)."""
    z = Vector(fwd).normalized()
    x = Vector(up).cross(z)
    if x.length < 1e-6:
        x = Vector((1, 0, 0)).cross(z)
    x.normalize()
    y = z.cross(x)
    return Matrix((x, y, z)).transposed()


def from_to_u(a, b):
    """Quaternion.FromToRotation(a, b) as a matrix."""
    a, b = Vector(a).normalized(), Vector(b).normalized()
    return a.rotation_difference(b).to_matrix()


def angle_axis_u(deg, axis):
    return Matrix.Rotation(math.radians(deg), 3, Vector(axis).normalized())


# ---------------------------------------------------------------- the C# numbers

def parse_cs(path):
    src = open(path).read()
    out = {}
    num = r"(-?\d+(?:\.\d+)?)f?"
    for m in re.finditer(r"(?:public|internal)\s+static\s+readonly\s+Vector3\s+(\w+)\s*=\s*new\s+Vector3\(\s*" + num + r"\s*,\s*" + num + r"\s*,\s*" + num + r"\s*\)", src):
        out[m.group(1)] = Vector((float(m.group(2)), float(m.group(3)), float(m.group(4))))
    for m in re.finditer(r"(?:public|internal)\s+const\s+float\s+((?:\w+\s*=\s*-?\d+(?:\.\d+)?f?\s*,?\s*)+);", src):
        for part in m.group(1).split(","):
            k, v = part.split("=")
            out[k.strip()] = float(v.strip().rstrip("f"))
    for m in re.finditer(r"static\s+readonly\s+Vector3\[\]\s+(\w+)\s*=\s*\{(.*?)\};", src, re.S):
        out[m.group(1)] = [Vector((float(a), float(b), float(c))) for a, b, c in
                           re.findall(r"new Vector3\(\s*" + num + r"\s*,\s*" + num + r"\s*,\s*" + num + r"\s*\)", m.group(2))]
    for m in re.finditer(r"static\s+readonly\s+float\[\]\s+(\w+)\s*=\s*\{(.*?)\};", src, re.S):
        out[m.group(1)] = [float(x.strip().rstrip("f")) for x in m.group(2).split(",") if x.strip()]
    return out


PLAN = parse_cs(os.path.join(LEVEL, "RoadPlan.cs"))
SH = parse_cs(os.path.join(LEVEL, "RoadShots.cs")) if os.path.exists(os.path.join(LEVEL, "RoadShots.cs")) else {}


# ---------------------------------------------------------------- the drive (RoadDrive's port)

class Path:
    """RoadDrive.Sample: a Catmull-Rom curve through RoadPlan.Path, by distance; the heading, the
    signed curvature (+ = turning left), as the C# does."""

    def __init__(self, pts):
        self.p = pts
        self.cum = [0.0]
        for a, b in zip(pts, pts[1:]):
            self.cum.append(self.cum[-1] + (b - a).length)
        self.length = self.cum[-1]

    def _seg(self, s):
        s = max(0.0, min(self.length, s))
        i = 0
        lo, hi = 0, len(self.cum) - 2
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if self.cum[mid] <= s:
                lo = mid
            else:
                hi = mid - 1
        i = lo
        seg = self.cum[i + 1] - self.cum[i]
        t = (s - self.cum[i]) / seg if seg > 1e-6 else 0.0
        return i, t

    def _pts(self, i):
        n = len(self.p)
        p1, p2 = self.p[i], self.p[min(i + 1, n - 1)]
        p0 = self.p[i - 1] if i > 0 else p1 * 2 - p2
        p3 = self.p[i + 2] if i + 2 < n else p2 * 2 - p1
        return p0, p1, p2, p3

    def sample(self, s):
        i, t = self._seg(s)
        p0, p1, p2, p3 = self._pts(i)
        t2, t3 = t * t, t * t * t
        pos = 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)
        d1 = 0.5 * ((-p0 + p2) + 2 * (2 * p0 - 5 * p1 + 4 * p2 - p3) * t + 3 * (-p0 + 3 * p1 - 3 * p2 + p3) * t2)
        d2 = 0.5 * (2 * (2 * p0 - 5 * p1 + 4 * p2 - p3) + 6 * (-p0 + 3 * p1 - 3 * p2 + p3) * t)
        sp = d1.length
        h = d1 / sp if sp > 1e-6 else Vector((1, 0, 0))
        dh = (d2 - h * h.dot(d2)) / max(1e-6, sp * sp)
        hf = Vector((h.x, 0, h.z)).normalized()
        left = Vector((-hf.z, 0, hf.x))
        return pos, h, dh.dot(left)


class Car:
    """The car's pivots for a moment of the drive: RoadCar (path, heading, pitch), RoadCarBody (roll,
    pitch, bounce over the wheels), the wheels' steer and spin. Mirrors StoryRoad.Drive."""

    WHEEL_X, WHEEL_Z, WHEEL_R = 1.38, 0.775, 0.32

    def __init__(self, path, s, speed=6.0, accel=0.0, stopped=False):
        pos, h, k = path.sample(s)
        self.pos = pos
        self.R = look_u(h) @ ry(-90)                     # +x along the heading
        self.speed = 0.0 if stopped else speed
        a_left = self.speed * self.speed * k
        roll = max(-4.0, min(4.0, -a_left * SH["RollPerG"]))
        pitch = max(-2.5, min(2.5, accel * SH["PitchPerAccel"]))
        self.body_R = rx(roll) @ rz(pitch)
        self.body_pos = Vector((0, 0, 0))
        wb = 2 * self.WHEEL_X
        self.steer = -math.degrees(math.atan(wb * k)) if not stopped else 0.0
        self.spin = (s / self.WHEEL_R) * 57.2958

    def world(self, local):
        return self.pos + self.R @ Vector(local)

    def body_world(self, local):
        return self.pos + self.R @ (self.body_pos + self.body_R @ Vector(local))

    def body_rot(self):
        return self.R @ self.body_R


# ---------------------------------------------------------------- materials
# Unity: a linear-space project (Unity 6's default); colours typed in the code are sRGB, textures sRGB.

def lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def tint_gain(tint, alpha=0.5):
    """Particles/Additive adds 2 x tint x tex.rgb, weighted by 2 x tint.a x tex.a (linear space)."""
    return 2.0 * lin(tint) * 2.0 * alpha


def tex(path):
    return bpy.data.images.load(path, check_existing=True) if os.path.exists(path) else None


def unlit(name, img=None, color=None, cull=True, alpha=1.0):
    """Unlit/Texture or Unlit/Color: the colour as emission, the back faces see-through."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    if img is not None:
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = img
        t.interpolation = "Linear"
        nt.links.new(t.outputs[0], em.inputs[0])
    else:
        em.inputs[0].default_value = (lin(color[0]), lin(color[1]), lin(color[2]), 1)
    shader = em.outputs[0]
    if alpha < 1.0:
        tr = nt.nodes.new("ShaderNodeBsdfTransparent")
        mix = nt.nodes.new("ShaderNodeMixShader")
        mix.inputs[0].default_value = alpha
        nt.links.new(tr.outputs[0], mix.inputs[1])
        nt.links.new(shader, mix.inputs[2])
        shader = mix.outputs[0]
    if cull:
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        tr = nt.nodes.new("ShaderNodeBsdfTransparent")
        mix = nt.nodes.new("ShaderNodeMixShader")
        nt.links.new(geo.outputs["Backfacing"], mix.inputs[0])
        nt.links.new(shader, mix.inputs[1])
        nt.links.new(tr.outputs[0], mix.inputs[2])
        shader = mix.outputs[0]
    nt.links.new(shader, out.inputs[0])
    return m


def additive(name, img, gain, vcol=False):
    """Legacy Shaders/Particles/Additive: the texture's colour times its alpha times the gain, added."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    t.extension = "EXTEND"
    mul = nt.nodes.new("ShaderNodeMath")
    mul.operation = "MULTIPLY"
    mul.inputs[1].default_value = gain
    nt.links.new(t.outputs["Alpha"], mul.inputs[0])
    nt.links.new(mul.outputs[0], em.inputs["Strength"])
    em.inputs[0].default_value = (1, 1, 1, 1)
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    add = nt.nodes.new("ShaderNodeAddShader")
    nt.links.new(em.outputs[0], add.inputs[0])
    nt.links.new(tr.outputs[0], add.inputs[1])
    nt.links.new(add.outputs[0], out.inputs[0])
    return m


def haze_mat():
    """Sprites/Default with vertex colour: pale, 10 % at the foot, gone at the top."""
    m = bpy.data.materials.new("Haze")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    attr = nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "Col"
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs[0].default_value = (lin(0.85), lin(0.85), lin(0.85), 1)
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    mix = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(attr.outputs["Alpha"], mix.inputs[0])
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs[0])
    return m


def make_img(name, w, h, fn):
    img = bpy.data.images.new(name, w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"         # (before the pixels: changing it reloads the buffer)
    px = []
    for y in range(h):
        for x in range(w):
            px.extend(fn(x, y, w, h))
    img.pixels[:] = px
    img.update()
    img.pack()
    return img


def cone_px(x, y, w, h):          # EnvironmentBuilder.ConeTexture
    v = 1.0 - y / h
    half = 0.08 + (0.5 - 0.08) * v
    u = abs(x / w - 0.5)
    edge = max(0.0, min(1.0, (half - u) / (half * 0.6)))
    a = edge * (1.0 + (0.15 - 1.0) * v) * max(0.0, min(1.0, v * 8.0))
    return (1, 1, 1, a)


def glow_px(x, y, w, h):          # EnvironmentBuilder.GlowTexture
    c = (w - 1) * 0.5
    d = math.sqrt((x - c) ** 2 + (y - c) ** 2) / c
    return (1, 1, 1, max(0.0, 1.0 - d) ** 2.2)


# ---------------------------------------------------------------- meshes

def quad(name, corners, uvs, m, cols=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(c) for c in corners], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(name="UVMap")
    for i, l in enumerate(me.loops):
        uv.data[i].uv = uvs[l.vertex_index]
    if cols is not None:
        ca = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        for i, c in enumerate(cols):
            ca.data[i].color = c
    me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def unity_quad(name, pos_u, size, Ru, m):
    """PrimitiveType.Quad: 1 x 1 in its XY plane, scaled, placed (Unity)."""
    sx, sy = size
    pts = [Vector((-0.5 * sx, -0.5 * sy, 0)), Vector((0.5 * sx, -0.5 * sy, 0)), Vector((0.5 * sx, 0.5 * sy, 0)), Vector((-0.5 * sx, 0.5 * sy, 0))]
    corners = [B(Vector(pos_u) + Ru @ p) for p in pts]
    return quad(name, corners, [(0, 0), (1, 0), (1, 1), (0, 1)], m)


def beam_mesh(name, length, w0, w1, m, planes=2):
    """RoadBuilder.BeamMesh: `planes` quads crossed round local +x, narrow at the lamp, `length` along it."""
    obs = []
    for k in range(planes):
        a = math.pi * k / planes
        axis = Vector((0, math.cos(a), math.sin(a)))
        c = [-axis * w0 * 0.5, axis * w0 * 0.5, axis * w1 * 0.5 + Vector((length, 0, 0)), -axis * w1 * 0.5 + Vector((length, 0, 0))]
        obs.append(quad(name, [B(p) for p in c], [(0, 1), (1, 1), (1, 0), (0, 0)], m))
    return obs


# ---------------------------------------------------------------- the walkie (other stills import these)

def load_walkie(name, before=False):
    """Maya's walkie as the game shows it (StoryControls.MakeWalkie): Walkie.fbx with its bake, unlit (one emission
    material: a Principled one renders near black in these emission-only stills), the Mark_* empties dropped.
    Returns a root empty in the walkie's frame: its base at the origin, +Z up (to the antenna), its front (speaker,
    screen) -Y, the antenna to +X, real size (60 x 130 x 35 mm). Placed with mat_b (Unity coordinates), or parented.
    `before`, or no model: the old four-primitive stand-in."""
    fbx = os.path.join(PROPS, "Walkie.fbx")
    if before or not os.path.exists(fbx):
        return old_walkie(name)
    was = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=fbx)
    new = [o for o in bpy.context.scene.objects if o not in was]
    mesh = next(o for o in new if o.type == "MESH")
    for o in new:
        if o is not mesh:
            bpy.data.objects.remove(o)
    m = bpy.data.materials.get("WalkieTex") or unlit("WalkieTex", img=tex(os.path.join(PROPS, "Walkie.png")), color=(0.8, 0.8, 0.8))
    mesh.data.materials.clear()
    mesh.data.materials.append(m)
    mesh.name = name
    root = bpy.data.objects.new(name + "Root", None)
    bpy.context.scene.collection.objects.link(root)
    mesh.parent = root
    mesh.matrix_parent_inverse = Matrix.Identity(4)
    mesh.location = (0, 0, 0)
    return root


def old_walkie(name):
    """StoryControls.MakeWalkie as it was: a cube body, a cylinder antenna, two dark cubes."""
    root = bpy.data.objects.new(name + "Root", None)
    bpy.context.scene.collection.objects.link(root)
    body = unlit("OldBody", color=(0.82, 0.82, 0.8))
    dark = unlit("OldDark", color=(0.08, 0.08, 0.09))
    for prim, at, s, m in (("cube", (0, 0.07, 0), (0.06, 0.13, 0.035), body), ("cyl", (0.018, 0.17, 0), (0.008, 0.05, 0.008), dark),
                           ("cube", (0, 0.09, -0.019), (0.042, 0.04, 0.004), dark), ("cube", (0, 0.035, -0.019), (0.02, 0.02, 0.004), dark)):
        if prim == "cube":
            bpy.ops.mesh.primitive_cube_add(size=1.0)
            o = bpy.context.active_object
            o.scale = B(s)
        else:
            bpy.ops.mesh.primitive_cylinder_add(radius=0.5, depth=2.0, vertices=16)
            o = bpy.context.active_object
            o.scale = (s[0], s[2], s[1])
        o.location = B(at)
        o.data.materials.append(m)
        o.parent = root
    return root


# HandProp (Assets/Scripts/Core/HandProp.cs), in Unity coordinates: the walkie's grip in the palm and its three holds

WALKIE_GRIP = Vector((0.0, 0.05, 0.0))          # HandProp.WalkieGrip: the lower half of its body in the fist
WALKIE_LED = Vector((-0.017, 0.1225, -0.0172))  # StoryControls.WalkieLedPos
UP_U = Vector((0, 1, 0))


def _smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


def _inv_lerp(a, b, v):
    return 0.0 if a == b else max(0.0, min(1.0, (v - a) / (b - a)))


def _slerp(a, b, t):
    return a.to_quaternion().slerp(b.to_quaternion(), max(0.0, min(1.0, t))).to_matrix()


def walkie_at_side(f, out):
    return look_u(-(out + UP_U * 0.25), f * 0.75 + UP_U * 0.65)


def walkie_at_chest(f):
    return look_u(f * 0.5 - UP_U * 0.85, f)


def walkie_at_mouth(f):
    return look_u(f - UP_U * 0.25, UP_U + f * 0.2)


def walkie_aim(palm, f, mouth, hips, chest, scale=1.0, show_front=False):
    """HandProp.WalkieAim: at the side, before the chest, or up at the mouth, by where the palm is."""
    f = Vector((f.x, 0, f.z))
    f = f.normalized() if f.length > 1e-3 else Vector((1, 0, 0))
    talk = 1.0 - _smooth01(_inv_lerp(0.1 * scale, 0.28 * scale, (palm - mouth).length))
    up = _smooth01(_inv_lerp(hips.y, chest.y, palm.y))
    out = palm - chest
    out.y = 0
    out -= out.dot(f) * f
    out = out.normalized() if out.length > 1e-3 else UP_U.cross(f)
    held = look_u(-(f + UP_U * 0.45), UP_U) if show_front else walkie_at_chest(f)
    return _slerp(_slerp(walkie_at_side(f, out), held, up), walkie_at_mouth(f), talk)


def walkie_talk_hand(mouth, f):
    """StoryControls.WalkieTalkHand: the wrist's target to talk into the walkie (its speaker at the lips)."""
    return mouth + f * 0.02 + Vector((0, -0.06, 0))


# ---------------------------------------------------------------- the scene

class Scene:
    def __init__(self, before=False, lightning=False):
        self.before = before
        bpy.ops.wm.read_factory_settings(use_empty=True)
        sc = bpy.context.scene
        sc.render.engine = "CYCLES"
        sc.cycles.device = "CPU"
        sc.cycles.samples = 12
        sc.cycles.use_denoising = False
        sc.cycles.max_bounces = 0
        sc.cycles.transparent_max_bounces = 24
        sc.render.resolution_x, sc.render.resolution_y = W, H
        sc.view_settings.view_transform = "Standard"
        sc.render.film_transparent = False
        w = bpy.data.worlds.new("W")
        sc.world = w
        w.use_nodes = True
        bg = w.node_tree.nodes["Background"]
        bg.inputs[0].default_value = (lin(0.012), lin(0.014), lin(0.024), 1)   # the camera's clear colour
        bg.inputs[1].default_value = 1.0
        self.load_set()
        self.extras()
        self.load_hero()
        self.load_walkies()
        self.path = Path(PLAN["Path"])
        cd = bpy.data.cameras.new("Cam")
        cd.sensor_fit = "VERTICAL"
        cd.clip_start = 0.1
        cd.clip_end = 600.0
        self.cam = bpy.data.objects.new("Cam", cd)
        sc.collection.objects.link(self.cam)
        sc.camera = self.cam

    # ---- the set as the game shows it
    def load_set(self):
        bpy.ops.import_scene.fbx(filepath=os.path.join(ART, "RoadSet.fbx"))
        self.obj = {o.name: o for o in bpy.context.scene.objects}
        self.mats = {}
        for o in list(self.obj.values()):
            if o.type != "MESH":
                continue
            n = o.name
            if n == "Windscreen":
                ms = [unlit("Glass", color=(0.8, 0.8, 0.8), cull=False, alpha=0.07)] * 2
            elif n == "RoadCityLights":
                ms = [unlit("City", color=(0.92, 0.92, 0.9))] * 2
            elif n == "RoadCarGlass":                 # RoadBuilder: Unlit/Transparent, dark, half see-through, back faces culled
                ms = [unlit("CarGlass", color=(0.02, 0.024, 0.03), cull=True, alpha=0.5)] * 2
            else:
                ms = []
                for suf in ("", "_Lightning"):
                    img = tex(os.path.join(ART, "Story_%s%s.png" % (self.base_name(n), suf)))
                    ms.append(unlit("Set_" + n + suf, img=img, color=(0.5, 0.5, 0.5)))
            self.mats[n] = ms
            o.data.materials.clear()
            o.data.materials.append(ms[0])
            for p in o.data.polygons:
                p.material_index = 0
        for n in ("Mark_X", "Mark_Y", "Mark_Z"):
            if n in self.obj:
                bpy.data.objects.remove(self.obj.pop(n))
        self.car_mesh = self.obj.get("RoadCar")
        self.car_glass = self.obj.get("RoadCarGlass")
        self.cab = self.obj.get("CarInterior")
        self.wheels = {k: self.obj.get("RoadCarWheel" + k) for k in ("FL", "FR", "RL", "RR")}
        self.wipers = {k: self.obj.get("Wiper" + k) for k in ("L", "R")}
        for o in (self.cab, *self.wipers.values()):
            pass
        # the wipers and the windscreen are children of the cabin: keep their offsets from it
        self.child_local = {}
        for n in ("WiperL", "WiperR", "Windscreen"):
            o = self.obj.get(n)
            if o is not None and o.parent is not None:
                self.child_local[n] = o.matrix_parent_inverse.copy(), o.location.copy()

    @staticmethod
    def base_name(n):
        return n

    def lightning(self, on):
        for n, ms in self.mats.items():
            o = self.obj.get(n)
            if o is not None:
                o.data.materials[0] = ms[1 if on and ms[1] is not None else 0]

    # ---- RoadBuilder's additive extras (in the car's frame for the headlights; world for the rest)
    def extras(self):
        cone = make_img("Cone", 64, 128, cone_px)
        glow = make_img("Glow", 64, 64, glow_px)
        self.head = []                        # (object, local position, local rotation) in the car body's frame (Unity)
        lamp = PLAN.get("HeadlampLocal", Vector((2.37, 0.645, 0.6)))
        if self.before:
            beam_m, lamp_m, pool_m = additive("Beam", cone, tint_gain(0.3)), additive("LampGlow", glow, tint_gain(0.6)), additive("Pool", glow, tint_gain(0.22))
            planes, pool_size, pool_at = 2, (16.0, 6.0), Vector((11.0, 0.05, 0))
        else:
            beam_m, lamp_m, pool_m = additive("Beam", cone, tint_gain(0.26)), additive("LampGlow", glow, tint_gain(0.6)), additive("Pool", glow, tint_gain(0.46))
            planes, pool_size, pool_at = 3, (26.0, 8.0), Vector((14.0, 0.06, 0))
        for side in (1, -1):
            lp = Vector((lamp.x, lamp.y, lamp.z * side))
            for o in beam_mesh("HeadBeam", 22.0, 0.25, 6.5, beam_m, planes):
                self.head.append((o, lp, euler_u(0, 0, -3)))
            g = unity_quad("HeadGlow", (0, 0, 0), (0.9, 0.6), Matrix.Identity(3), lamp_m)
            self.head.append((g, lp + Vector((0.05, 0, 0)), euler_u(0, -90, 0)))
        p = unity_quad("HeadPool", (0, 0, 0), pool_size, Matrix.Identity(3), pool_m)
        self.head.append((p, pool_at, euler_u(90, 0, 0)))
        fglow_m = additive("FloodGlow", glow, tint_gain(0.6))
        floods = ((PLAN["StopFloodlight"], Vector((PLAN["CarStop"].x, 0.0, PLAN["CarStop"].z - 0.6))), (Vector((38.0, 5.9, 1.4)), Vector((34.0, 0.0, -1.5))))
        if self.before:
            cone_m = additive("FloodCone", cone, tint_gain(0.36))
            for pos, _ in floods:
                unity_quad("FloodCone", (pos.x - 1.2, pos.y * 0.5, pos.z - 2.2), (pos.y * 0.95, pos.y), Matrix.Identity(3), cone_m)
        else:
            cone_m = additive("FloodCone", cone, tint_gain(0.16))
            for pos, aim in floods:
                head = pos + Vector((0, -0.15, -0.75))
                d = aim - head
                for o in beam_mesh("FloodCone", d.length * 1.05, 0.6, pos.y * 1.1, cone_m, 3):
                    o.matrix_world = mat_b(head, from_to_u(Vector((1, 0, 0)), d.normalized()))
        for pos, _ in floods:
            unity_quad("FloodGlowQ", (pos.x, pos.y - 0.1, pos.z - 0.9), (2.0, 2.0), Matrix.Identity(3), fglow_m)
        self.search = []
        if not self.before and "WallFloods" in PLAN:
            fort_m = additive("WallBeam", cone, tint_gain(0.12))
            search_m = additive("SearchBeam", cone, tint_gain(0.14))
            fglow2 = additive("WallGlow", glow, tint_gain(0.5))
            storm_m = additive("StormGlow", glow, tint_gain(0.3))
            aim = PLAN["WallFloodAim"].normalized()
            for f in PLAN["WallFloods"]:
                for o in beam_mesh("WallBeam", 24.0, 0.5, 9.0, fort_m, 3):
                    o.matrix_world = mat_b(f, from_to_u(Vector((1, 0, 0)), aim))
                unity_quad("WallGlow", f + Vector((0, 0, -0.3)), (2.6, 2.6), Matrix.Identity(3), fglow2)
            for i, sp in enumerate(PLAN["Searchlights"]):
                obs = beam_mesh("Search", 140.0, 0.8, 16.0, search_m, 3)
                self.search.append((obs, sp, i))
            unity_quad("StormGlow", (186.0, 34.0, 6.0), (210.0, 120.0), euler_u(0, 90, 0), storm_m)
        self.sweep(0.0)
        hm = haze_mat()
        strips = [("TopMist", (0.0, 0.0, 3.2), 100.0, 1.6), ("StopMist", (-12.0, 0.0, -3.6), 30.0, 0.9)]
        for k in range(5):
            strips.append(("HillMist%d" % k, (-80.0, -12.0 - k * 12.0, -6.0 - k * 18.0), 170.0, 4.0 + k * 1.5))
        for n, at, w_, h_ in strips:
            at = Vector(at)
            c = [at + Vector((-w_ / 2, 0, 0)), at + Vector((w_ / 2, 0, 0)), at + Vector((w_ / 2, h_, 0)), at + Vector((-w_ / 2, h_, 0))]
            quad(n, [B(p) for p in c], [(0, 0), (1, 0), (1, 1), (0, 1)], hm, cols=[(1, 1, 1, 0.10), (1, 1, 1, 0.10), (1, 1, 1, 0.0), (1, 1, 1, 0.0)])

    def sweep(self, t):
        """StoryRoad.UpdateRoad's searchlights at time t (s)."""
        for obs, sp, i in self.search:
            R = euler_u(0, 90 + 38 * math.sin(t * (0.17 + 0.06 * i) + i * 2.1), 0) @ euler_u(0, 0, 60 + 10 * math.sin(t * 0.23 + i))
            for o in obs:
                o.matrix_world = mat_b(sp, R)

    # ---- him
    def load_hero(self):
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(HERO, "StickmanV4.fbx"))          # the body, the rig, the core clips (walk)
        new = [o for o in bpy.context.scene.objects if o not in before]
        self.arm = next(o for o in new if o.type == "ARMATURE")
        ink = unlit("Ink", color=(0.02, 0.02, 0.02))
        for o in new:
            if o.type == "MESH":
                o.data.materials.clear()
                o.data.materials.append(ink)
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(HERO, "StickmanV4_story.fbx"))    # the rig again, the story clips
        for o in [o for o in bpy.context.scene.objects if o not in before]:
            bpy.data.objects.remove(o)
        self.actions = {a.name.split("|")[-1]: a for a in bpy.data.actions}
        self.arm.animation_data_create()
        # the clips key the rig object's own transform too: he is placed through a parent, as in the game
        self.hero_root = bpy.data.objects.new("HeroRoot", None)
        bpy.context.scene.collection.objects.link(self.hero_root)
        self.arm.parent = self.hero_root
        self.arm.matrix_parent_inverse = Matrix.Identity(4)
        # the calibration: his feet (rest) along +x, as ClipPlayer.CalibrateFacing
        db = self.arm.data.bones
        f = Vector((0, 0, 0))
        for s in ("L", "R"):
            f += db["toes." + s].head_local - db["foot." + s].head_local
        f.z = 0
        self.cal = Matrix.Rotation(math.atan2(-f.y, f.x), 4, "Z")
        # his eyes (FighterFactory.BuildEyes): two white ellipsoids on the head's front, parented to the head, on the
        # head ball as FighterFactory.HeadBall measures it on the mesh in the rest pose; and the "Mouth" marker below
        # them on the ball's front (where a walkie is talked into: StoryControls.MouthOf)
        self.hero_root.matrix_world = self.cal
        self.arm.animation_data.action = None
        for pb in self.arm.pose.bones:
            pb.location, pb.rotation_quaternion, pb.rotation_euler, pb.scale = (0, 0, 0), (1, 0, 0, 0), (0, 0, 0), (1, 1, 1)
        bpy.context.view_layer.update()
        eye_m = unlit("Eyes", color=(0.97, 0.96, 0.92))
        centre, radius = self.head_ball()
        self.head_centre_rest, self.head_radius = centre, radius
        fwd, up = Vector((1, 0, 0)), Vector((0, 0, 1))
        side = Vector((0, 1, 0))
        self.mouth = bpy.data.objects.new("Mouth", None)
        bpy.context.scene.collection.objects.link(self.mouth)
        self.mouth.location = centre + (fwd * 0.9 - up * 0.42).normalized() * radius
        self.parent_to_bone(self.mouth, "head")
        self.eyes = []
        for sgn in (1, -1):
            p = centre + (fwd * 0.84 + up * 0.17 + side * 0.52 * sgn).normalized() * radius
            bpy.ops.mesh.primitive_uv_sphere_add(radius=0.5, segments=16, ring_count=8, location=p)
            e = bpy.context.active_object
            e.scale = (0.04, 0.04, 0.07)
            e.data.materials.append(eye_m)
            self.parent_to_bone(e, "head")
            self.eyes.append(e)
        # the ribbon round his left wrist (Ribbon.WristBand: 16 cm down the forearm, r 5.8 cm), red
        red = unlit("Ribbon", color=(0.62, 0.03, 0.04))
        fb = self.arm.pose.bones["forearm.L"]
        Mw = self.arm.matrix_world @ fb.matrix
        bpy.ops.mesh.primitive_torus_add(major_radius=0.058, minor_radius=0.009, major_segments=24, minor_segments=6)
        rb = bpy.context.active_object
        rb.matrix_world = Mw @ Matrix.Translation((0, 0.16, 0)) @ Matrix.Rotation(math.pi / 2, 4, "X")
        rb.scale = (1, 1, 1.25)
        rb.data.materials.append(red)
        bpy.ops.mesh.primitive_cube_add(size=1.0)
        bow = bpy.context.active_object
        bow.matrix_world = Mw @ Matrix.Translation((0.064, 0.16, 0)) @ Matrix.Diagonal((0.012, 0.03, 0.06, 1))
        bow.data.materials.append(red)
        for o in (rb, bow):
            self.parent_to_bone(o, "forearm.L")
        self.hero_on = True

    def parent_to_bone(self, o, bone):
        """Ride on a bone (kept by hand: the offset from the bone's world matrix, re-applied on each pose)."""
        if not hasattr(self, "attach"):
            self.attach = []
        bpy.context.view_layer.update()
        Mb = self.arm.matrix_world @ self.arm.pose.bones[bone].matrix
        self.attach.append((o, bone, Mb.inverted() @ o.matrix_world))

    def follow_bones(self):
        bpy.context.view_layer.update()
        for o, bone, local in getattr(self, "attach", []):
            o.matrix_world = self.arm.matrix_world @ self.arm.pose.bones[bone].matrix @ local

    def pose_hero(self, clip, frame, pos_u, Ru):
        if clip is None:
            self.show_hero(False)
            return
        self.show_hero(True)
        act = self.actions.get(clip)
        self.arm.animation_data.action = act
        try:
            self.arm.animation_data.action_slot = act.slots[0]
        except Exception:
            pass
        self.hero_root.matrix_world = mat_b(pos_u, Ru) @ self.cal
        bpy.context.scene.frame_set(frame)
        self.follow_bones()

    def show_hero(self, on):
        for o in bpy.context.scene.objects:
            if o is self.arm or o.parent is self.arm or any(o is a[0] for a in getattr(self, "attach", [])):
                o.hide_render = not on

    def bone_world_u(self, name):
        """A bone's Unity world position and rotation (Unity bone axes: Blender's with x flipped)."""
        pb = self.arm.pose.bones[name]
        Mw = self.arm.matrix_world @ pb.matrix
        Rb = Mw.to_3x3().normalized()
        S = Matrix(((-1, 0, 0), (0, 1, 0), (0, 0, 1)))
        Ru = T3 @ Rb @ S
        return Vector((Mw.translation.x, Mw.translation.z, Mw.translation.y)), Ru

    def head_ball(self):
        """FighterFactory.HeadBall: the head ball's centre and radius (Blender world) on the skinned mesh as it
        stands: the vertices within 0.34 m of the old guess (0.19 m over the head bone) and above the bone's base;
        the radius from its width and depth, the centre that far under its top."""
        hb = self.arm.pose.bones["head"]
        hp = self.arm.matrix_world @ hb.head
        guess = hp + Vector((0, 0, 0.19))
        dg = bpy.context.evaluated_depsgraph_get()
        lo, hi, n = Vector((1e9, 1e9, 1e9)), Vector((-1e9, -1e9, -1e9)), 0
        for o in bpy.context.scene.objects:
            if o.type != "MESH" or o.parent is not self.arm:
                continue
            ev = o.evaluated_get(dg)
            me = ev.to_mesh()
            for v in me.vertices:
                w = ev.matrix_world @ v.co
                if (w - guess).length > 0.34 or w.z < hp.z - 0.02:
                    continue
                lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
                hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
                n += 1
            ev.to_mesh_clear()
        if n < 24:
            return guess, 0.2
        r = ((hi.x - lo.x) + (hi.y - lo.y)) * 0.25
        if r < 0.1 or r > 0.35:
            return guess, 0.2
        return Vector(((lo.x + hi.x) * 0.5, (lo.y + hi.y) * 0.5, hi.z - r)), r

    def obj_u(self, o):
        t = o.matrix_world.translation
        return Vector((t.x, t.z, t.y))

    def forward_u(self):
        """PuppetRig.Forward: the way he faces, on the ground (his calibrated +x)."""
        f = self.hero_root.matrix_world.to_3x3() @ self.cal.to_3x3().inverted() @ Vector((1, 0, 0))
        f = Vector((f.x, f.z, f.y))
        f.y = 0
        return f.normalized()

    def mouth_u(self):
        return self.obj_u(self.mouth)

    def hold_walkie(self, root, hand="R", show_front=False, scale=1.0):
        """HandProp.Place for a walkie in his hand (StoryControls.WalkieInHand): its grip in the palm (a little over
        halfway from the wrist to the knuckles), turned by HandProp.WalkieAim, real size. Returns (base, rotation)."""
        h, _ = self.bone_world_u("hand." + hand)
        fg, _ = self.bone_world_u("fingers." + hand) if ("fingers." + hand) in self.arm.pose.bones else (h, None)
        palm = h.lerp(fg, 0.55)
        hips, _ = self.bone_world_u("hips")
        chest, _ = self.bone_world_u("chest")
        Ru = walkie_aim(palm, self.forward_u(), self.mouth_u(), hips, chest, scale, show_front)
        base = palm - Ru @ WALKIE_GRIP
        self.place_walkie(root, base, Ru)
        return base, Ru

    def _turn_bone(self, name, Ru, pivot_u):
        """Turn a pose bone (and so its children) by a Unity world rotation about a Unity world point."""
        pb = self.arm.pose.bones[name]
        Mw = self.arm.matrix_world @ pb.matrix
        p = B(pivot_u)
        Rb = rot_b(Ru).to_4x4()
        Mw = Matrix.Translation(p) @ Rb @ Matrix.Translation(-p) @ Mw
        pb.matrix = self.arm.matrix_world.inverted() @ Mw
        bpy.context.view_layer.update()

    def reach(self, side, target_u, pole_u, w=1.0):
        """PuppetRig.Solve: the arm pulled to a target with a two-bone reach, the elbow bent towards the pole.
        (The clip is let go of first, so the pose holds for the render.)"""
        self.arm.animation_data.action = None
        bpy.context.view_layer.update()
        S, _ = self.bone_world_u("upperarm." + side)
        E, _ = self.bone_world_u("forearm." + side)
        H, _ = self.bone_world_u("hand." + side)
        T = Vector(target_u)
        l1, l2 = (E - S).length, (H - E).length
        toT = T - S
        d = max(abs(l1 - l2) + 1e-3, min(toT.length, (l1 + l2) * 0.999))
        dr = toT.normalized() if toT.length > 1e-4 else Vector((0, -1, 0))
        pole = Vector(pole_u)
        perp = pole - pole.dot(dr) * dr
        if perp.length < 1e-3:
            perp = dr.cross(Vector((1, 0, 0)))
        perp.normalize()
        cosA = max(-1.0, min(1.0, (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)))
        sinA = math.sqrt(1 - cosA * cosA)
        E2 = S + dr * (cosA * l1) + perp * (sinA * l1)
        q1 = _slerp(Matrix.Identity(3), from_to_u(E - S, E2 - S), w)
        self._turn_bone("upperarm." + side, q1, S)
        E, _ = self.bone_world_u("forearm." + side)
        H, _ = self.bone_world_u("hand." + side)
        T2 = S + dr * d
        q2 = _slerp(Matrix.Identity(3), from_to_u(H - E, T2 - E), w)
        self._turn_bone("forearm." + side, q2, E)
        self.follow_bones()

    def walkie_up(self, side="R"):
        """StoryIntro.WalkieUp: his walkie hand reached so its speaker is at his lips, the elbow down and out."""
        f = self.forward_u()
        sh, _ = self.bone_world_u("upperarm." + side)
        ch, _ = self.bone_world_u("chest")
        out = sh - ch
        out.y = 0
        out = out.normalized() if out.length > 1e-4 else Vector((0, 0, 0))
        self.reach(side, walkie_talk_hand(self.mouth_u(), f), Vector((0, -1, 0)) + out * 0.5)

    # ---- the walkies: the model (or the old primitives)
    def load_walkies(self):
        self.walkie = self.load_walkie_model("SeatWalkie")
        self.held = self.load_walkie_model("HeldWalkie")
        self.pip_m = unlit("Pip", color=(0.85, 0.05, 0.06))
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.5, segments=12, ring_count=6)
        self.pip = bpy.context.active_object
        self.pip.data.materials.append(self.pip_m)
        self.pip.hide_render = True
        self.lcd = None

    def load_walkie_model(self, name):
        return load_walkie(name, self.before)

    def old_walkie(self, name):
        return old_walkie(name)

    def backlight(self, base_u, Ru, on):
        """StoryControls.WalkieBacklight: a pale wash over the LCD while her voice comes through."""
        if not hasattr(self, "lcd_q"):
            m = unlit("Backlight", color=(0.86, 0.9, 0.9), cull=False, alpha=0.42)
            self.lcd_q = unity_quad("Backlight", (0, 0, 0), (0.036, 0.019), Matrix.Identity(3), m)
        self.lcd_q.hide_render = not on
        if on:
            self.lcd_q.matrix_world = mat_b(base_u + Ru @ Vector((0.0, 0.0925, -0.0186)), Ru)

    def place_walkie(self, root, pos_u, Ru, scale=1.0):
        if root is None:
            return
        on = pos_u is not None
        for o in [root] + list(root.children):
            o.hide_render = not on
        if on:
            root.matrix_world = mat_b(pos_u, Ru, scale)

    # ---- the car
    def place_car(self, car, interior=True):
        """RoadCar at the car's pose; its body (and the cabin in it) rolled on the wheels."""
        bodyR = car.body_rot()
        for o in (self.car_mesh, self.car_glass):
            if o is not None:
                o.matrix_world = mat_b(car.body_world((0, 0, 0)), bodyR)
                o.hide_render = False
        for k, w in self.wheels.items():
            if w is None:
                continue
            x = Car.WHEEL_X if k[0] == "F" else -Car.WHEEL_X
            z = Car.WHEEL_Z if k[1] == "L" else -Car.WHEEL_Z
            steer = car.steer if k[0] == "F" else 0.0
            R = car.R @ ry(steer) @ rz(-car.spin)
            w.matrix_world = mat_b(car.world((x, Car.WHEEL_R, z)), R)
        if self.cab is not None:
            self.cab.hide_render = not interior
            for n in ("WiperL", "WiperR", "Windscreen"):
                o = self.obj.get(n)
                if o is not None:
                    o.hide_render = not interior
            self.cab.matrix_world = mat_b(car.body_world((0, 0, 0)), bodyR)
        for o, lp, lr in self.head:
            o.matrix_world = mat_b(car.body_world(lp), bodyR @ lr)
        self.car = car

    def car_before(self, pos_u, dir_u):
        """The old code's car: rotation = RoadPlan.CarRotation(dir) set on the imported mesh, whose own
        frame is Blender's with x mirrored (the import's axis conversion lives in its rotation, which
        that line threw away): the car lies on its side, nose back. The headlights rode along."""
        d = Vector(dir_u)
        d.y *= 0.6
        Q = look_u(d) @ ry(-90)
        A = Matrix(((-1, 0, 0), (0, 1, 0), (0, 0, 1)))
        M = (T3 @ Q @ A).to_4x4()
        M.translation = B(pos_u)
        self.car_mesh.matrix_world = M
        for k, w in self.wheels.items():
            if w is not None:
                w.hide_render = True
        W0 = Matrix(((-1, 0, 0), (0, 0, 1), (0, 1, 0)))           # the rest rotation the headlights were set up under
        for o, lp, lr in self.head:
            R = Q @ W0.transposed()
            o.matrix_world = mat_b(Vector(pos_u) + R @ (W0 @ lp), R @ W0 @ lr)

    def cab_static(self):
        """The old cabin: parked at InteriorOrigin facing +x; the wipers as StoryRoad left them."""
        io = PLAN["InteriorOrigin"]
        self.cab.matrix_world = mat_b(io, Matrix.Identity(3))
        self.cab.hide_render = False
        for o, lp, lr in self.head:
            o.hide_render = True

    def frame(self, pos_u, look_u_, fov, up_u=None, roll=0.0):
        d = B(look_u_) - B(pos_u)
        up = B(up_u) if up_u is not None else Vector((0, 0, 1))
        z = -d.normalized()
        x = up.cross(z).normalized()
        y = z.cross(x)
        R = Matrix((x, y, z)).transposed()
        if roll:
            R = R @ Matrix.Rotation(math.radians(-roll), 3, "Z")
        M = R.to_4x4()
        M.translation = B(pos_u)
        self.cam.matrix_world = M
        self.cam.data.angle = math.radians(fov)

    def render(self, path, subtitle=None, flash=0.0, prompt=None):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        os.makedirs(TMP, exist_ok=True)
        sc = bpy.context.scene
        tmp = os.path.join(TMP, "_frame.png")
        sc.render.filepath = tmp
        bpy.ops.render.render(write_still=True)
        letterbox(tmp, path, subtitle, flash, prompt)


def letterbox(src, dst, subtitle=None, flash=0.0, prompt=None):
    """The story's bars (92 px of 720, top and bottom), its line of dialogue in the bottom bar."""
    from PIL import Image, ImageDraw, ImageFont
    im = Image.open(src).convert("RGB")
    if flash > 0:
        im = Image.blend(im, Image.new("RGB", im.size, (140, 168, 255)), 0.35 * flash)
    d = ImageDraw.Draw(im)
    bh = int(round(BAR * H))
    font_dir = os.path.join(ROOT, "Assets", "Resources", "Fonts")
    sb = bh
    if subtitle:
        who, line = subtitle
        fs = ImageFont.truetype(os.path.join(font_dir, "BarlowCondensed-SemiBold.ttf"), 15)
        fn = ImageFont.truetype(os.path.join(font_dir, "BarlowCondensed-SemiBold.ttf"), 11)
        sb = max(bh, 58)
    d.rectangle((0, 0, W, bh), fill=(0, 0, 0))
    d.rectangle((0, H - sb, W, H), fill=(0, 0, 0))
    if subtitle:
        col = (150, 190, 255) if who == "WALKIE" else (255, 255, 255)
        d.text((W / 2, H - sb + 12), "MAYA (WALKIE)" if who == "WALKIE" else who, fill=(170, 170, 170), font=fn, anchor="mm")
        d.text((W / 2, H - sb + 32), line, fill=col, font=fs, anchor="mm")
    if prompt:
        fp = ImageFont.truetype(os.path.join(font_dir, "BarlowCondensed-SemiBold.ttf"), 14)
        d.text((W / 2, H * 0.70), prompt, fill=(255, 255, 255), font=fp, anchor="mm")
    save_light(im, dst)


def save_light(im, dst):
    """A palette PNG (the frames are nearly grey): a fraction of the size, no visible loss at this size."""
    from PIL import Image
    im.convert("RGB").quantize(colors=200, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).save(dst, optimize=True)


# ---------------------------------------------------------------- the drive, simulated (StoryRoad.Drive)

class DriveSim:
    """StoryRoad.Drive's speed model, stepped through the chapter's timeline at 30 fps."""

    def __init__(self, path):
        self.path = path
        self.d = 0.0
        self.v = 0.0
        self.to = 0.0
        self.acc = 0.0
        self.last_v = 0.0

    def cruise(self, s):
        k = 0.0
        for j in range(5):
            k = max(k, abs(self.path.sample(s + j * 3.5)[2]))
        return SH["CruiseStraight"] + (SH["CruiseBend"] - SH["CruiseStraight"]) * min(1.0, k / 0.09)

    def drive_to(self, frm, to):
        self.d = frm
        self.v = self.last_v = self.cruise(frm)
        self.acc = 0.0
        self.to = max(to, self.d)

    def step(self, dt):
        left = self.to - self.d
        want = self.cruise(self.d)
        last = self.to >= self.path.length - 0.05
        want = min(want, math.sqrt(2 * 1.3 * max(0.0, left)) if last else max(0.8, 0.8 + left * 0.16))
        if left <= 0.01:
            want = 0.0
        rate = 1.4 if want > self.v else 2.4
        self.v = self.v + max(-rate * dt, min(rate * dt, want - self.v))
        self.d = min(self.to, self.d + self.v * dt)
        self.acc += ((self.v - self.last_v) / dt - self.acc) * (1 - math.exp(-4 * dt))
        self.last_v = self.v

    def run(self, secs):
        n = max(1, int(round(secs * 30)))
        for _ in range(n):
            self.step(1 / 30)

    def car(self):
        return Car(self.path, self.d, speed=self.v, accel=self.acc, stopped=self.v < 0.05)


# ---------------------------------------------------------------- the chapter, shot by shot (StoryRoad.Road)

def V(name):
    return Vector(SH[name])


def ease(u):
    u = max(0.0, min(1.0, u))
    return u * u * (3 - 2 * u)


def face_rig(u):
    """StoryRoad.Face: the bonnet camera dollied from far to near."""
    return V("FacePosFar").lerp(V("FacePosNear"), ease(u)), V("FaceLook"), SH["FaceFov"]


INSIDE = {
    "Hands": lambda u: (V("HandsPos"), V("HandsLook"), SH["HandsFov"]),
    "Nobody": lambda u: (V("NobodyPos"), V("NobodyLook"), SH["NobodyFov"]),
    "OnWalkie": lambda u: (V("WalkiePos"), V("WalkieLook"), SH["WalkieFov"]),
    "WalkieClose": lambda u: (V("WalkieClosePos"), V("WalkieCloseLook"), SH["WalkieCloseFov"]),
    "InHand": lambda u: (V("HandWalkiePos"), V("HandWalkieLook"), SH["HandWalkieFov"]),
    "InHandClose": lambda u: (V("HandWalkieClosePos"), V("HandWalkieCloseLook"), SH["HandWalkieCloseFov"]),
    "Pov": lambda u: (V("PovPos"), V("PovLook"), SH["PovFov"]),
    "Ots": lambda u: (V("OtsPos"), V("OtsLook"), SH["OtsFov"]),
}


def shot_list():
    """(id, label, seconds, camera, hero, extras) in the order StoryRoad.Road plays them, with the drive's
    DriveTo calls between. camera: ("in", rig name or a function of u) | ("follow", pos, look, follow, fov) |
    ("world", pos, look, fov). hero: "sit" | "talk" | "walk" | None."""
    S = SH
    seq = [("drive", S["D51From"], S["D51To"]), ("wait", 3.6)]
    add = seq.append

    def shot(sid, label, secs, cam, hero="sit", **kw):
        add(("shot", sid, label, secs, cam, hero, kw))
    shot("5.1", "Establishing: the hairpins up the hill at night, the headlights climbing, the fortress lit on top", 6.0,
         ("follow", V("EstPos"), V("EstLook"), S["EstFollow"], S["EstFov"]))
    add(("drive", S["DBend1From"], S["DBend1To"]))
    shot("5.1b", "Into the first hairpin from its outside: nose first, leaning out of the bend", 3.6, ("follow", V("Bend1Pos"), None, 1.0, S["Bend1Fov"]))
    add(("drive", S["D52From"], S["D52To"]))
    shot("5.2a", "His hands on the wheel, the ribbon on his wrist", 3.0, ("in", "Hands"))
    shot("5.2b", "The walkie on the empty seat crackles", 1.2, ("in", "OnWalkie"))
    shot("5.2c", "MAYA: ...pa? ...Papa?", 2.2, ("in", "OnWalkie"), sub=("WALKIE", "...pa? ...Papa?"))
    shot("5.2c2", "He takes it off the seat", 1.0, ("in", "Nobody"), hero="take")
    shot("5.2d", "HOLD TO TALK, on his face", 1.5, ("in", lambda u: face_rig(0.0)), hero="talk", prompt="HOLD TO TALK")
    shot("5.2e", "YOU: I'm here, sweetheart (the push-in begins)", 2.8, ("in", lambda u: face_rig(0.2)), hero="talk",
         sub=("YOU", "I'm here, sweetheart. I'm driving to you."))
    shot("5.3a", "The two-shot of nobody: him, and the walkie on the seat as if she sat there", 4.0, ("in", "Nobody"), hero="listen",
         sub=("WALKIE", "They put me in a big room with a window. There's a giant telescope."))
    shot("5.3b", "The insert: her voice from the walkie, its screen lit", 3.0, ("in", "InHand"), hero="listen",
         sub=("WALKIE", "The man with the cane gave me hot chocolate."))
    shot("5.3c", "YOU: Don't drink anything he gives you.", 2.4, ("in", lambda u: face_rig(0.35)), hero="talk",
         sub=("YOU", "Don't drink anything he gives you."))
    shot("5.3d", "A beat: the two of them", 1.0, ("in", "Nobody"), hero="listen")
    shot("5.3e", "MAYA: ...I already drank it.", 2.8, ("in", "InHand"), hero="listen", sub=("WALKIE", "...I already drank it. It was nice."))
    shot("5.3f", "He almost smiles", 2.0, ("in", lambda u: face_rig(0.3 + 0.1 * u)), hero="listen")
    add(("drive", S["D54From"], S["D54To"]))
    shot("5.4a", "MAYA: I don't like the thunder.", 2.4, ("in", "InHand"), hero="listen", sub=("WALKIE", "I don't like the thunder."))
    shot("5.4b", "YOU: Count with me.", 3.8, ("in", lambda u: face_rig(0.35)), hero="talk",
         sub=("YOU", "Count with me. When the light comes, count. The thunder comes after."))
    shot("5.4c", "Over his shoulder: the road in the windscreen", 3.0, ("in", "Ots"), hero="talk",
         sub=("YOU", "The bigger the number, the further away it is."))
    for r, n in enumerate((4, 3, 2)):
        shot("5.4%s" % "dgj"[r], "His eyes on the road: the flash (round %d)" % (r + 1), 1.6, ("in", "Pov"),
             flash=0.5 if r < 2 else 0.9, prompt="THE FLASH: TAP" if r == 0 else None)
        shot("5.4%s" % "ehk"[r], "The count on the two-shot (round %d)" % (r + 1), 0.95 * n, ("in", "Nobody"), hero="listen", sub=("WALKIE", "One..."))
        if r < 2:
            shot("5.4%s" % "fi"[r], "MAYA on the walkie (round %d)" % (r + 1), 2.2, ("in", "InHand"), hero="listen",
                 sub=("WALKIE", "It's far away!" if r == 0 else "...It's getting closer, Papa."))
    add(("drive", S["D54Strike"], S["D54To"]))
    shot("5.4l", "The strike right on top of them: the car small on the hill, lit by it", 2.2, ("follow", V("StrikePos"), None, 1.0, S["StrikeFov"]),
         lightning=True, flash=1.0)
    shot("5.4m", "MAYA: Two! It's right on top of us!", 2.6, ("in", "InHand"), hero="listen", sub=("WALKIE", "Two! It's right on top of us!"))
    shot("5.4n", "YOU: That's where I'm going.", 2.8, ("in", lambda u: face_rig(0.5)), hero="talk",
         sub=("YOU", "That's where I'm going. Right under it."))
    add(("drive", S["D55From"], S["D55To"]))
    shot("5.5a", "The slow push-in on his face begins", 1.4, ("in", lambda u: face_rig(0.45 + 0.15 * u)), hero="listen")
    shot("5.5b", "MAYA: The cane man says you used to be like him.", 3.2, ("in", "Nobody"), hero="listen",
         sub=("WALKIE", "Papa? The cane man says you used to be like him."))
    shot("5.5c", "MAYA: Are you a bad man?", 2.4, ("in", "InHand"), hero="listen", sub=("WALKIE", "Are you a bad man?"))
    shot("5.5d", "CHOOSE, on the push-in", 3.0, ("in", lambda u: face_rig(0.55 + 0.1 * u)), hero="talk",
         prompt='"I was."   "Not any more."   "I don\'t know, sweetheart."')
    shot("5.5e", "YOU: Not any more.", 2.0, ("in", lambda u: face_rig(0.85)), hero="talk", sub=("YOU", "Not any more."))
    shot("5.5f", "MAYA: Good. Because I need a good one.", 2.8, ("in", "Nobody"), hero="listen", sub=("WALKIE", "Good. Because I need a good one."))
    shot("5.5g", "A beat on the two of them", 1.6, ("in", "Nobody"), hero="listen")
    add(("drive", S["D56Bend"], S["D55To"]))
    shot("5.6a", "A breath: the car round the third hairpin, from above", 3.0, ("follow", V("Bend3Pos"), None, 1.0, S["Bend3Fov"]))
    shot("5.6b", "MAYA: Can you sing the music box song?", 3.6, ("in", "InHand"), hero="listen",
         sub=("WALKIE", "Can you sing the music box song? Mama sings it when it's dark."))
    shot("5.6c", "HOLD TO HUM, on his face", 4.0, ("in", lambda u: face_rig(0.8)), hero="talk", prompt="HOLD TO HUM")
    shot("5.6d", "MAYA: Hee hee... That's wrong.", 2.4, ("in", "InHand"), hero="listen", sub=("WALKIE", "Hee hee... That's wrong."))
    shot("5.6e", "YOU: I'll practise.", 2.0, ("in", lambda u: face_rig(0.85)), hero="talk", sub=("YOU", "I'll practise."))
    add(("drive", S["D57From"], S["D57To"]))
    shot("5.7a", "The battery light blinking on the walkie (the red pip)", 1.6, ("in", "InHandClose"), hero="listen", pip=True)
    shot("5.7b", "MAYA: Papa, the light is blinking.", 2.4, ("in", "InHandClose"), hero="listen", pip=True, sub=("WALKIE", "Papa, the light is blinking."))
    shot("5.7c", "YOU: That's the battery.", 3.2, ("in", lambda u: face_rig(0.85)), hero="talk",
         sub=("YOU", "That's the battery. Turn it off now, and keep it hidden."))
    shot("5.7d", "YOU: Promise?", 2.8, ("in", lambda u: face_rig(0.9)), hero="talk", sub=("YOU", "Turn it on only when you see me. Promise?"))
    shot("5.7e", "YOU: Two clicks means you're okay (over his shoulder)", 3.4, ("in", "Ots"), hero="talk",
         sub=("YOU", "And if you can't talk, click it twice. Two clicks means you're okay."))
    shot("5.7f", "MAYA: Two clicks. Okay. (click-click)", 3.4, ("in", "InHandClose"), hero="listen", pip=True, sub=("WALKIE", "Two clicks. Okay."))
    shot("5.7g", "MAYA: Promise. Over and out.", 2.4, ("in", "InHandClose"), hero="listen", pip=True, sub=("WALKIE", "Promise. Over and out."))
    shot("5.7g2", "He puts it down on the empty seat", 1.0, ("in", "Nobody"), hero="take")
    shot("5.7h", "Silence on the two of them", 3.0, ("in", "Nobody"))
    add(("drive", S["D58From"], 1e9))
    shot("5.8a", "The last hairpin from the uphill side: the car swings round below", 3.2, ("follow", V("Bend4Pos"), None, 1.0, S["Bend4Fov"]))
    shot("5.8b", "Eyes first: he looks up", 1.8, ("in", lambda u: face_rig(0.6 + 0.2 * u)))
    add(("drive", S["D58Pov"], 1e9))
    shot("5.8c", "His eyes: the fortress fills the windscreen as the storm breaks", 3.2,
         ("in", lambda u: (V("PovPos"), V("PovLook58"), SH["PovFov58From"] + (SH["PovFov58To"] - SH["PovFov58From"]) * ease(u))), lightning=True, flash=0.5, u=0.85)
    add(("drive", S["D58Ots"], 1e9))
    shot("5.8d", "Over his shoulder: floodlights on every wall", 3.2, ("in", lambda u: (V("Ots58Pos"), V("Ots58Look"), SH["Ots58Fov"])), sub=("YOU", "...Floodlights on every wall. Men on every wall."))
    shot("5.8e", "YOU: He doesn't need me alive any more.", 3.6, ("in", lambda u: face_rig(0.85 + 0.1 * u)),
         sub=("YOU", "The book's out of the box. He doesn't need me alive any more."))
    shot("5.8f", "YOU: It was never a trade. (a strike)", 2.6, ("in", lambda u: face_rig(1.0)), sub=("YOU", "It was never a trade."), lightning=True, flash=0.5)
    add(("stop",))
    shot("5.9a", "The walkie on the empty seat (parked, in the floodlight)", 2.2, ("in", "OnWalkie"))
    shot("5.9b", "YOU: Then I'll go through all of them.", 2.4, ("in", "Nobody"), sub=("YOU", "Then I'll go through all of them."))
    shot("5.9c", "He takes the walkie: ...Over and out.", 2.0, ("in", "Nobody"), hero="talk", sub=("YOU", "...Over and out."))
    crane = ("crane", V("LastPos0"), V("LastLook0"), SH["LastFov0"], V("LastPos1"), V("LastLook1"), SH["LastFov1"])
    shot("5.9d", "THE LAST SHOT, its start: the long lens down the road, he walks past the parked car", SH["LastSecs"], crane,
         hero="walk", u=0.0, walk=True)
    shot("5.9e", "THE LAST SHOT, closing: him in the headlights, the fortress over the car and the man", SH["LastSecs"], crane,
         hero="walk", u=0.5, walk=True)
    shot("5.9f", "THE LAST SHOT, the strike: the fortress black against the lit sky, him in the light", SH["LastSecs"], crane,
         hero="walk", u=0.56, walk=True, lightning=True, flash=0.45)
    shot("5.9g", "THE LAST SHOT, its end (the card fades in over it)", SH["LastSecs"], crane, hero="walk", u=1.0, walk=True)
    return seq


def render_chapter(only=None):
    sc = Scene()
    sim = DriveSim(sc.path)
    seq = shot_list()
    os.makedirs(OUT, exist_ok=True)
    walked = 0.0
    for item in seq:
        kind = item[0]
        if kind == "drive":
            frm, to = item[1], min(item[2], sc.path.length)
            sim.drive_to(frm, to)
            continue
        if kind == "wait":
            sim.run(item[1])
            continue
        if kind == "stop":
            for _ in range(30 * 40):
                if sim.v < 0.05:
                    break
                sim.step(1 / 30)
            continue
        _, sid, label, secs, cam, hero, kw = item
        u = kw.get("u", 0.5)
        sim.run(secs * u)
        if kw.get("walk"):
            walked = secs * u
        if only is None or sid in only:
            car = sim.car()
            render_shot(sc, sid, label, cam, hero, kw, car, u, walked)
            print("%-5s d %6.1f m  v %4.1f m/s  steer %5.1f  %s" % (sid, sim.d, sim.v, car.steer, label))
        sim.run(secs * (1 - u))
    if only is None:
        contact_sheet([i[1] for i in seq if i[0] == "shot"])
        with open(os.path.join(OUT, "_shots.txt"), "w") as f:              # the shot list, one line each
            for i in seq:
                if i[0] == "shot":
                    f.write("%-5s %s\n" % (i[1], i[2]))


def render_shot(sc, sid, label, cam, hero, kw, car, u, walked):
    sc.place_car(car, interior=True)
    sc.lightning(kw.get("lightning", False))
    bodyR = car.body_rot()
    talking = hero == "talk"
    if hero in ("sit", "listen", "talk", "take"):
        # (PlaceSeated: leaning over to the seat, about his hips)
        t = angle_axis_u(SH["SeatLean"] if hero == "take" else 0.0, Vector((1, 0, 0)))
        hip = Vector((0, SH["SeatHip"], 0))
        sc.pose_hero("sit_drive", 1, car.body_world(V("DriverRoot") + hip - t @ hip), bodyR @ t)
    elif hero == "walk":
        p = PLAN["GetOutSpot"] + Vector((0.72 * walked, 0, 0))
        sc.pose_hero("walk", 8, p, Matrix.Identity(3))
    else:
        sc.pose_hero(None, 1, None, None)
    # the one walkie (StoryRoad): on the seat before the call and after it; through the call in his left hand, low before
    # him while he listens, up at his lips while he talks; "take": his hand on it at the seat
    sc.place_walkie(sc.held, None, None)
    Rs = bodyR @ euler_u(*V("SeatWalkieEuler"))
    if hero == "sit":
        base, Rw = car.body_world(V("SeatWalkiePos")), Rs
        sc.place_walkie(sc.walkie, base, Rw)
    elif hero == "take":
        grip = car.body_world(V("SeatWalkiePos")) + Rs @ WALKIE_GRIP
        sh, _ = sc.bone_world_u("upperarm.L")
        sc.reach("L", grip - (grip - sh).normalized() * 0.028, Vector((0, -1, 0)) + bodyR @ Vector((0, 0, 0.3)))
        h, _ = sc.bone_world_u("hand.L")
        fg, _ = sc.bone_world_u("fingers.L")
        base, Rw = h.lerp(fg, 0.55) - Rs @ WALKIE_GRIP, Rs
        print("take: the walkie in his hand is %.1f cm off its place on the seat" % ((base - car.body_world(V("SeatWalkiePos"))).length * 100))
        sc.place_walkie(sc.walkie, base, Rw)
    elif hero == "listen":
        sh, _ = sc.bone_world_u("upperarm.L")
        ch, _ = sc.bone_world_u("chest")
        o = sh - ch
        o.y = 0
        sc.reach("L", car.body_world(V("HoldWrist")), Vector((0, -1, 0)) + o.normalized() * 0.5)
        h, _ = sc.bone_world_u("hand.L")
        fg, _ = sc.bone_world_u("fingers.L")
        f = sc.forward_u()                                                     # upright, by its foot, its face half to him,
        left = f.cross(UP_U)                                                   # half to the empty seat (StoryRoad.ListenAim)
        Rw = look_u(f * 0.6 - left * 0.8 - UP_U * 0.2, UP_U + f * 0.1)
        base = h.lerp(fg, 0.55) - Rw @ Vector((0, 0.012, 0))
        sc.place_walkie(sc.walkie, base, Rw)
    elif hero in ("talk", "walk"):
        if talking and REACH:
            sc.walkie_up("L")
        base, Rw = sc.hold_walkie(sc.walkie, "L")
    else:
        base, Rw = None, None
        sc.place_walkie(sc.walkie, None, None)
    # the battery pip (in its LED, wherever the walkie is); the screen lit while her voice comes through
    sc.pip.hide_render = not (kw.get("pip") and base is not None)
    if base is not None:
        M = mat_b(base + Rw @ WALKIE_LED, Rw)
        sc.pip.matrix_world = M @ Matrix.Diagonal((0.0055, 0.0055 * 0.7, 0.0055, 1))
        sc.backlight(base, Rw, on=bool(kw.get("sub")) and kw["sub"][0] == "WALKIE")
    else:
        sc.backlight(None, None, on=False)
    kind = cam[0]
    if kind == "in":
        rig = INSIDE[cam[1]](u) if isinstance(cam[1], str) else cam[1](u)
        pos, look, fov = rig
        sc.frame(car.body_world(pos), car.body_world(look), fov, up_u=bodyR @ Vector((0, 1, 0)))
    elif kind == "follow":
        _, pos, look, follow, fov = cam
        if sid == "5.1":
            pos = pos.lerp(look, SH["EstPush"] * ease(u))
        target = car.pos + Vector((0, 0.8, 0))
        lk = target if look is None else look.lerp(target, follow)
        sc.frame(pos, lk, fov)
    elif kind == "crane":
        _, p0, l0, f0, p1, l1, f1 = cam
        e = ease(u)
        sc.frame(p0.lerp(p1, e), l0.lerp(l1, e), f0 + (f1 - f0) * e)
    else:
        _, pos, look, fov = cam
        sc.frame(pos, look, fov)
    sub = kw.get("sub")
    sc.render(os.path.join(OUT, sid + ".png"), subtitle=sub, flash=kw.get("flash", 0.0), prompt=kw.get("prompt"))


def contact_sheet(ids):
    from PIL import Image, ImageDraw, ImageFont
    tiles = [(i, os.path.join(OUT, i + ".png")) for i in ids if os.path.exists(os.path.join(OUT, i + ".png"))]
    if not tiles:
        return
    tw, th = W // 2, H // 2
    cols = 4
    rows = (len(tiles) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * (tw + 6), rows * (th + 22)), (18, 18, 18))
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype(os.path.join(ROOT, "Assets", "Resources", "Fonts", "BarlowCondensed-SemiBold.ttf"), 14)
    for k, (sid, path) in enumerate(tiles):
        im = Image.open(path).convert("RGB").resize((tw, th))
        x, y = (k % cols) * (tw + 6), (k // cols) * (th + 22)
        sheet.paste(im, (x, y + 20))
        d.text((x + 4, y + 3), sid, fill=(255, 210, 0), font=font)
    save_light(sheet, os.path.join(OUT, "_sheet.png"))


def filmstrip():
    """The car along the road, every few seconds of the climb and through each hairpin: watched from beside
    and above, so its heading, its lean and its steering read against the road's lines."""
    sc = Scene()
    sc.pose_hero(None, 1, None, None)
    sc.place_walkie(sc.walkie, None, None)
    sc.place_walkie(sc.held, None, None)
    sim = DriveSim(sc.path)
    marks = [150, 214, 221, 228, 235, 242, 300, 372, 380, 388, 520, 528, 664, 672, 680, 690, 760, 824.8]
    out = os.path.join(TMP, "film")
    os.makedirs(out, exist_ok=True)
    files = []
    for k, d in enumerate(marks):
        sim.d, sim.to = d - 12.0, d
        sim.v = sim.last_v = sim.cruise(d - 12.0)
        sim.to = d if d > 824 else d + 30
        while sim.d < d - 1e-3:
            sim.step(1 / 30)
            if sim.v < 1e-3:
                break
        car = sim.car()
        sc.place_car(car, interior=False)
        eye = car.world((-3.0, 7.0, 6.5))
        sc.frame(eye, car.world((0.6, 0.4, 0)), 34)
        f = os.path.join(out, "f%02d.png" % k)
        sc.render(f)
        files.append((f, "d %.0f m  v %.1f  steer %.0f°  roll %.1f°" % (d, car.speed, car.steer, math.degrees(math.asin(max(-1, min(1, car.body_R[2][1])))))))
    strip(files, os.path.join(OUT, "_filmstrip_car.png"))


def strip(files, dst, cols=3):
    from PIL import Image, ImageDraw, ImageFont
    tw, th = W // 2, H // 2
    rows = (len(files) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * (tw + 6), rows * (th + 22)), (18, 18, 18))
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype(os.path.join(ROOT, "Assets", "Resources", "Fonts", "BarlowCondensed-SemiBold.ttf"), 14)
    for k, (path, label) in enumerate(files):
        im = Image.open(path).convert("RGB").resize((tw, th))
        x, y = (k % cols) * (tw + 6), (k // cols) * (th + 22)
        sheet.paste(im, (x, y + 20))
        d.text((x + 4, y + 3), label, fill=(255, 210, 0), font=font)
    save_light(sheet, dst)


def before():
    """The chapter's shots as the code had them before this rebuild: the cabin parked at InteriorOrigin
    facing +x (filmed there whatever the car was doing), the car's rotation set straight on the imported
    mesh, the old walkie, the old rigs. Rendered to docs/previews/road/before/."""
    sc = Scene(before=True)
    P = PLAN
    dh, ps, ws = P["DriverHead"], P["PassengerSeat"], P["Windscreen"]
    out = os.path.join(OUT, "before")
    os.makedirs(out, exist_ok=True)
    ident = Matrix.Identity(3)
    sc.cab_static()
    sc.pose_hero("sit_drive", 1, dh - Vector((0, 0.86, 0)), ident)
    sc.place_walkie(sc.walkie, ps + Vector((0, 0.02, 0)), euler_u(-70, 90, 0))
    sc.place_walkie(sc.held, None, None)
    files = []

    def old_car(d):
        pos, h, k = sc.path.sample(d)
        pts = PLAN["Path"]
        # RoadPlan.Sample's chord direction (the old code's dir)
        acc, i = 0.0, 0
        while i < len(pts) - 2 and acc + (pts[i + 1] - pts[i]).length < d:
            acc += (pts[i + 1] - pts[i]).length
            i += 1
        sc.car_before(pos, (pts[i + 1] - pts[i]).normalized())
        return pos

    def shot(name, pos, look, fov, sub=None):
        sc.frame(pos, look, fov)
        f = os.path.join(out, name + ".png")
        sc.render(f, subtitle=sub)
        files.append((f, name))
    c = old_car(25.0)
    shot("5.1_high", c + Vector((-14, 16, -12)), c, 30)
    shot("5.1_car_close", c + Vector((6, 2.5, -7)), c, 34)
    shot("5.2_hands", dh + Vector((0.55, -0.35, -0.35)), dh + Vector((0.45, -0.55, 0.05)), 34)
    shot("5.2_walkie", ps + Vector((0.45, 0.35, 0.1)), ps + Vector((0, 0.05, 0)), 30, ("WALKIE", "...pa? ...Papa?"))
    d = Vector((-1, 0.02, -0.15)).normalized()
    shot("5.2_face", dh + Vector((0, 0.08, 0)) - d * 1.0, dh + Vector((0, 0.08, 0)), 32, ("YOU", "I'm here, sweetheart. I'm driving to you."))
    shot("5.3_nobody", ws + Vector((-0.15, -0.2, 0)), dh.lerp(ps + Vector((0, 0.6, 0)), 0.5), 54)
    shot("5.4_pov", dh + Vector((0.05, 0.02, 0)), P["OutsideAhead"], 58)
    shot("5.8_fortress", dh + Vector((-0.35, 0.05, 0.1)), P["Fortress"], 36)
    shot("5.8_windscreen", ws + Vector((0.6, 0.1, 0)), P["Fortress"], 38)
    cs = P["CarStop"]
    sc.car_before(cs, Vector((1, 0, 0)))
    sc.pose_hero("walk", 8, P["GetOutSpot"] + Vector((2.5, 0, 0)), ident)
    sc.place_walkie(sc.walkie, None, None)
    shot("5.9_last", cs + Vector((-6, 3, -9)), P["Fortress"], 36)
    strip(files, os.path.join(out, "_sheet.png"))


def walkie_uses():
    """Every place the game holds the walkie: NEW, the model as the game holds it now (HandProp: its grip in the
    palm, real size, turned by where the hand is; the arm reached to put the speaker at the lips when someone talks
    into it: StoryIntro.WalkieUp, StoryWalkout.WoTalk); OLD, the old primitive one as it used to be held (riding
    hand.R, +2 cm up the bone, x1.1, the clip's hand). Rows: chapter 4's and 6's talk (talk_walkie); carried
    walking (the Kessel climb, the end of the road); the walk-out (his, in his left hand, up to talk); in his hand
    in the car (sit_drive_talk); stood on Elena's stone (StoryEpilogue: onStone, upright, its screen to the path)."""
    sc = Scene()
    for o in bpy.context.scene.objects:                        # a plain dark stage
        if o.type == "MESH" and (o.name.startswith("Road") or o.name in ("CarInterior", "Windscreen", "WiperL", "WiperR")
                                 or "Mist" in o.name or o.name.startswith(("Flood", "Wall", "Storm", "Head", "Search"))):
            o.hide_render = True
    old_held = sc.old_walkie("OldHeld")
    stone_m = unlit("Stone", color=(0.45, 0.45, 0.44))
    bpy.ops.mesh.primitive_cube_add(size=1.0)
    stone = bpy.context.active_object
    stone.data.materials.append(stone_m)
    stone.hide_render = True
    files = []
    out = os.path.join(TMP, "walkie")
    os.makedirs(out, exist_ok=True)
    ident = Matrix.Identity(3)
    for k, (label, clip, frame, hold, cam) in enumerate((
            ("4.4 / 6.3b: at his mouth (talk_walkie, the arm reached)", "talk_walkie", 10, "talk", ((0.45, -0.12, -0.55), 26)),
            ("Kessel L10 / the road's end: carried walking (walk)", "walk", 8, "side", ((0.9, -0.3, -1.4), 34)),
            ("Walk-out: his, in his left hand, up to talk (WoTalk)", "walk", 8, "talkL", ((0.45, -0.12, -0.55), 26)),
            ("5.x: in his hand in the car, at his mouth (sit_drive_talk)", "sit_drive_talk", 1, "talk", ((0.55, -0.05, -0.45), 30)),
            ("7.3: stood on Elena's stone (onStone)", None, 1, "stone", ((0.35, 0.12, -0.45), 30)))):
        for which in ("new", "old"):
            root = sc.held if which == "new" else old_held
            other = old_held if which == "new" else sc.held
            sc.place_walkie(other, None, None)
            sc.place_walkie(sc.walkie, None, None)
            sc.pip.hide_render = True
            stone.hide_render = True
            if clip is None:
                sc.pose_hero(None, 1, None, None)
                top = Vector((0, 1.0, 0))
                stone.matrix_world = mat_b(top - Vector((0, 0.5, 0)), ident) @ Matrix.Diagonal((0.6, 0.18, 1.0, 1))
                stone.hide_render = False
                sc.place_walkie(root, top + (Vector((0, 0, 0)) if which == "new" else Vector((0, 0.02, 0))), ident)
                target = top + Vector((0, 0.09, 0))
            else:
                sc.pose_hero(clip, frame, Vector((0, 0, 0)), ident)
                if which == "new":
                    side = "L" if hold == "talkL" else "R"
                    if hold in ("talk", "talkL"):
                        sc.walkie_up(side)
                    base, Ru = sc.hold_walkie(root, side)
                else:
                    p, Ru = sc.bone_world_u("hand.R")
                    base = p + Ru @ Vector((0, 0.02, 0))
                    sc.place_walkie(root, base, Ru, 1.1)
                target = base + Ru @ Vector((0, 0.09, 0))                 # (Unity) the walkie's middle
            off, fov = cam
            sc.frame(target + Vector(off) * 0.9, target, fov)
            f = os.path.join(out, "w%d_%s.png" % (k, which))
            sc.render(f)
            files.append((f, ("NEW  " if which == "new" else "OLD  ") + label))
    strip(files, os.path.join(OUT, "walkie_uses.png"), cols=2)


def main(argv):
    global REACH
    only = None
    for a in argv:
        if a.startswith("--only="):
            only = set(a.split("=", 1)[1].split(","))
    if "--clip-hand" in argv:
        REACH = False
    if "--filmstrip" in argv:
        filmstrip()
    elif "--walkie" in argv:
        walkie_uses()
    elif "--before" in argv:
        before()
    else:
        render_chapter(only)


if __name__ == "__main__":
    main(sys.argv)
