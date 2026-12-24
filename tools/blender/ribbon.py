"""Maya's ribbon for the drawn pictures (memories, flashes, the recap): the game's own (Assets/Scripts/Level/Ribbon.cs), sheet for
sheet and with its shader's light, so it is one ribbon from the first memory to the last card. Red satin: two pleated loops, a
band drawn tight round the middle, two tails that part as they hang, like a V upside down. In her hair it sits at the back.

    bow(M, size, scale)      M: a frame (x along the loops, y up, z the way it faces), in the world
    in_hair(arm)             at the back of a posed Maya's head
    wristband(arm)           round a posed hero's left wrist
    lying(at, size)          dropped in the grass
    shade()                  call it when the camera is set, before the render
    keep_red(path, post)     run a black and white finish over a picture, the ribbon staying red"""
import math

import bpy
from mathutils import Matrix, Vector

RED = (0.74, 0.05, 0.07)
ACROSS = 11
DOWN = Vector((0, 0, -1))


def _smooth(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


def _mix(a, b, t):
    return a + (b - a) * max(0.0, min(1.0, t))


def _material():
    m = bpy.data.materials.get("RibbonCloth")
    if m:
        return m
    m = bpy.data.materials.new("RibbonCloth")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    a, e, o = nt.nodes.new("ShaderNodeVertexColor"), nt.nodes.new("ShaderNodeEmission"), nt.nodes.new("ShaderNodeOutputMaterial")
    a.layer_name = "Lit"
    nt.links.new(a.outputs["Color"], e.inputs["Color"])
    nt.links.new(e.outputs[0], o.inputs[0])
    return m


def _sheet(rows, notch=False):
    """Ribbon.Fill. rows: (p, side, n, width, pleat, light), in the world."""
    S = len(rows)
    vs, lights, alongs, faces = [], [], [], []
    for i, (p, side, n, w, pleat, light) in enumerate(rows):
        along = (rows[min(S - 1, i + 1)][0] - rows[max(0, i - 1)][0]).normalized()
        cut = max(0.0, min(1.0, (i - (S - 4)) / 3)) * w * 0.55 if notch else 0.0
        for k in range(ACROSS):
            x = k / (ACROSS - 1) * 2 - 1
            c = math.cos(x * math.pi * 2.5 + 0.4)
            vs.append(p + side * (x * w * 0.5) + n * (c * pleat + (1 - x * x) * w * 0.07) - along * (cut * (1 - abs(x))))
            lights.append(light * (0.86 + 0.14 * c if pleat > 1e-6 else 1.0))
            alongs.append(along)
    for i in range(S - 1):
        for k in range(ACROSS - 1):
            a = i * ACROSS + k
            faces.append((a, a + ACROSS, a + ACROSS + 1, a + 1))
    me = bpy.data.meshes.new("RibbonSheet")
    me.from_pydata([tuple(v) for v in vs], [], faces)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.materials.append(_material())
    me.color_attributes.new("Lit", "FLOAT_COLOR", "POINT")
    for name, data in (("Dim", lights),):
        at = me.attributes.new(name, "FLOAT", "POINT")
        at.data.foreach_set("value", data)
    at = me.attributes.new("Along", "FLOAT_VECTOR", "POINT")
    at.data.foreach_set("vector", [c for v in alongs for c in v])
    ob = bpy.data.objects.new("RibbonSheet", me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def _facing(rows, mid):
    out = []
    for i, r in enumerate(rows):
        along = rows[min(len(rows) - 1, i + 1)][0] - rows[max(0, i - 1)][0]
        n = r[1].cross(along).normalized()
        out.append(-n if n.dot(r[0] - mid) < 0 else n)
    h = len(rows) // 2
    for i in range(h, 0, -1):
        if out[i - 1].dot(out[i]) < 0:
            out[i - 1] = -out[i - 1]
    for i in range(h, len(rows) - 1):
        if out[i + 1].dot(out[i]) < 0:
            out[i + 1] = -out[i + 1]
    return [(r[0], r[1], n, *r[3:]) for r, n in zip(rows, out)]


def _world(M, rows):
    R, s = M.to_3x3().normalized(), M.to_scale().x
    return [(M @ p, (R @ side).normalized(), (R @ n).normalized(), w * s, pl * s, li) for p, side, n, w, pl, li in rows]


def _loop(M, s, L, W, droop):
    rows = []
    for i in range(27):
        u = i / 26
        a = u * 2 * math.pi
        o = (0.5 - 0.5 * math.cos(a)) ** 0.8
        opened, back = _smooth(o / 0.7), _smooth((u - 0.42) / 0.3)
        p = Vector((s * L * o, L * (back * 0.13 * opened - droop * o * o), L * 0.27 * math.sin(a) * (0.45 + 0.55 * o) + L * 0.3 * o * o))
        t = math.radians(s * (-9 + 14 * back))
        rows.append((p, Vector((-math.sin(t), math.cos(t), 0)), Vector((0, 0, 1)), _mix(W * 0.36, W, opened) * (1 + 0.04 * math.sin(u * 17 + s)),
                     L * 0.05 * (1 - o) ** 1.3 + L * 0.008 * math.sin(u * 11), _mix(0.62, 1, opened) * _mix(1, 0.8, back)))
    return _sheet(_world(M, _facing(rows, Vector((s * L * 0.55, 0, L * 0.12)))))


def _knot(M, L, W):
    rows, t = [], math.radians(7)
    turn = Matrix.Rotation(t, 3, "Z")
    for i in range(21):
        a = i / 20 * 2 * math.pi
        rows.append((turn @ Vector((0, math.cos(a) * W * 0.27, math.sin(a) * L * 0.17)), turn @ Vector((1, 0, 0)),
                     (turn @ Vector((0, math.cos(a), math.sin(a) * 1.3))).normalized(), L * 0.3 * (1 + 0.1 * math.sin(a * 2 + 0.7)), L * 0.016, 0.94))
    return _sheet(_world(M, rows))


def _tail(M, size, W, which, down):
    """Hanging, at rest: it leaves the knot outwards, then falls, the two of them apart (RibbonFlutter)."""
    s = -1 if which == 0 else 1
    R, k = M.to_3x3().normalized(), M.to_scale().x
    p = M @ Vector((-size * 0.07 if which == 0 else size * 0.09, -size * 0.1, -size * 0.02))
    length, w = size * (1.7 if which == 0 else 1.4) * k, W * 0.62 * k
    apart = R @ Vector((s, 0, 0))
    apart = (apart - down * apart.dot(down))
    out = (R @ Vector((0, 0, 1)))
    N = 15
    pts, dirs = [p], []
    for i in range(N - 1):
        u = i / (N - 1)
        d = (down + apart * (0.5 + 0.06 * math.sin(u * 5 + which * 2)) + out * (0.5 * (1 - u) ** 3 + 0.05 * math.sin(u * 6 + which))).normalized()
        p = p + d * (length / (N - 1))
        pts.append(p)
        dirs.append(d)
    dirs.append(dirs[-1])
    rows, side = [], R @ Vector((1, 0, 0))
    for i, (p, d) in enumerate(zip(pts, dirs)):
        u = i / (N - 1)
        side = (side - d * side.dot(d)).normalized()
        sd = Matrix.Rotation(math.radians(14) * math.sin(u * 4 + which * 2.3), 3, d) @ side
        rows.append((p, sd, d.cross(sd).normalized(), w * _mix(0.5, 1, u * 3), w * 0.07 * (1 - u), _mix(0.7, 1, u * 4)))
    return _sheet(rows, notch=True)


def bow(M, size, tails=True, down=DOWN):
    W = size * 0.62
    obs = [_loop(M, 1, size, W, 0.10), _loop(M, -1, size * 0.95, W, 0.16), _knot(M, size, W)]
    if tails:
        obs += [_tail(M, size, W, i, Vector(down).normalized()) for i in (0, 1)]
    return obs


def frame(at, face, up):
    z = Vector(face).normalized()
    x = Vector(up).cross(z).normalized()
    y = z.cross(x)
    M = Matrix((x, y, z)).transposed().to_4x4()
    M.translation = Vector(at)
    return M


def _posed(arm, bone):
    bpy.context.view_layer.update()
    pb = arm.pose.bones[bone]
    return arm.matrix_world @ pb.matrix @ pb.bone.matrix_local.inverted()


def _carry(obs, arm):
    bpy.context.view_layer.update()
    for o in obs:
        M = o.matrix_world.copy()
        o.parent = arm
        o.matrix_world = M
    return obs


def in_hair(arm, head, radius=0.25, back=0.31):
    """At the back of her head. `head`: its middle in the rig's rest space (she looks along +x); `back`: how far behind it her hair ends."""
    M = _posed(arm, "head") @ frame(Vector(head) + Vector((-back, 0, 0.04)), (-0.99, 0, 0.16), (0, 0, 1))
    return _carry(bow(M, radius * 0.85), arm)


def wristband(arm, at=(0, 0.11, 0.56), r=0.064, bone="forearm.L"):
    """Wound twice round his wrist, a small bow on it (Ribbon.WristBand). `at`: the place in the rig's rest space, the forearm upright."""
    return _carry(wound(_posed(arm, bone) @ Matrix.Translation(Vector(at)), r), arm)


def wound(M, r):
    """Twice round something along M's z, its bow towards M's x."""
    rows = []
    for i in range(57):
        u = i / 56
        a = u * 4 * math.pi
        d = Vector((math.cos(a), math.sin(a), 0))
        tilt = Matrix.Rotation(math.radians(7) * math.sin(a * 0.5), 3, d)
        rows.append((d * (r + 0.002 * u) + Vector((0, 0, _mix(-0.013, 0.013, u) + 0.002 * math.sin(a * 1.5))), tilt @ Vector((0, 0, 1)), d, 0.026, 0.0012, 0.94))
    B = M @ frame((r + 0.008, 0, 0), (1, 0, 0), (0, 0, 1))
    return [_sheet(_world(M, rows))] + bow(B, 0.05)


def _trail(at, heading, length, curl, width):
    p, rows, S = Vector(at), [], 27
    for i in range(S):
        u = i / (S - 1)
        a = math.radians(heading + curl * 38 * math.sin(u * 5.2))
        d = Vector((math.cos(a), math.sin(a), 0))
        if i:
            p = p + d * (length / (S - 1))
        lift = width * 0.32 * math.sin(u * math.pi * 2.4) ** 2 * (1 - 0.5 * u)
        side = Matrix.Rotation(math.radians(24) * math.sin(u * 7 + curl), 3, d) @ Vector((0, 0, 1)).cross(d)
        rows.append((Vector((p.x, p.y, at[2] * (1 - u) + width * 0.12 + lift)), side, d.cross(side), width * _mix(0.5, 1, u * 5), width * 0.09 * (1 - u), 0.95))
    return _sheet(rows, notch=True)


def lying(at, size, turn=0.0):
    """Dropped: the bow on its back, a little crushed, one end short, the other trailing off (Ribbon.Lying)."""
    at = Vector(at)
    a = math.radians(turn)
    M = frame(at + Vector((0, 0, size * 0.19)), (0, 0, 1), (-math.sin(a), math.cos(a), 0)) @ Matrix.Diagonal((1, 1, 0.6, 1))
    W = size * 0.62
    obs = [_loop(M, 1, size, W, 0.10), _loop(M, -1, size * 0.95, W, 0.16), _knot(M, size, W)]
    obs.append(_trail(at + Vector((size * 0.1, -size * 0.2, size * 0.09)), turn - 38, size * 3.2, 1, size * 0.4))
    obs.append(_trail(at + Vector((-size * 0.1, -size * 0.2, size * 0.08)), turn - 122, size * 1.4, -1, size * 0.4))
    return obs


def shade():
    """The light it carries (Shaders/Ribbon.shader): from up and to the left of whoever is looking."""
    sc = bpy.context.scene
    bpy.context.view_layer.update()
    cam = sc.camera.matrix_world
    P, R, U = cam.translation, cam.to_3x3().col[0].normalized(), cam.to_3x3().col[1].normalized()
    for o in sc.objects:
        if o.type != "MESH" or not o.data.name.startswith("RibbonSheet"):
            continue
        me, M = o.data, o.matrix_world
        N = M.to_3x3()
        dim, along = me.attributes["Dim"].data, me.attributes["Along"].data
        out = []
        for i, v in enumerate(me.vertices):
            view = (P - M @ v.co).normalized()
            n = (N @ v.normal).normalized()
            if n.dot(view) < 0:
                n = -n
            light = (U * 0.75 - R * 0.45 + view * 0.6).normalized()
            h = (light + view).normalized()
            t = (N @ Vector(along[i].vector)).normalized()
            wrap = max(0.0, min(1.0, n.dot(light) * 0.6 + 0.4))
            sheen = math.sqrt(max(0.0, 1 - t.dot(h) ** 2)) ** 22 * max(0.0, n.dot(h)) ** 5
            rim = (1 - max(0.0, n.dot(view))) ** 3
            k = _mix(0.30, 1.12, wrap * wrap)
            c = (RED[0] * k + 0.434 * sheen + 0.16 * rim, RED[1] * k + 0.182 * sheen + 0.03 * rim, RED[2] * k + 0.175 * sheen + 0.04 * rim)
            out += [max(0.0, min(1.0, x * dim[i].value)) ** 2.2 for x in c] + [1.0]
        me.color_attributes["Lit"].data.foreach_set("color", out)
        me.update()


def _redness(im):
    import numpy as np
    a = np.asarray(im.convert("RGB"), float)
    top = np.maximum(a[..., 1], a[..., 2])
    return a, np.clip((a[..., 0] - top) / np.maximum(a[..., 0] * 0.5, 14), 0, 1)


def keep_red(path, post):
    """`post` turns the picture black and white, with its grain and its vignette; the ribbon keeps its red under them."""
    import numpy as np
    from PIL import Image
    a, m = _redness(Image.open(path))
    post(path)
    b = np.asarray(Image.open(path).convert("RGB"), float)
    lum = a @ np.array((0.3, 0.59, 0.11))
    k = np.clip(b.mean(-1) / np.maximum(lum, 8), 0.62, 1.05)[..., None]
    out = b * (1 - m[..., None]) + a * k * m[..., None]
    Image.fromarray(np.clip(out, 0, 255).astype("uint8")).save(path)
