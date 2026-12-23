"""What the game shows of Kessel Hill: the exported set (KesselSet.fbx) with its own baked textures, unlit, through the
follow camera's framing (CameraDirector.Frame's numbers) at a phone's 20:9, a man's height drawn in where the hero stands.

    /home/user/.venv-blender/bin/python tools/blender/kessel_view.py OUT.png [x,y,dist ...]     # hero x, floor y, how far back
    ... --lightning      the strike's bakes
"""
import math
import os
import sys

import bpy
from mathutils import Vector

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ART = os.environ.get("KESSEL_ART") or os.path.join(ROOT, "Assets", "Art", "FortressV3")
SHOTS = [(303, 0, 12), (315, 0, 12), (330, 0, 12), (348, 0, 12), (365, 3.4, 12), (393, 7.4, 12), (430, 15.4, 12), (460, 15.4, 10.5), (500, 22.4, 12),
         (540, 15.4, 12), (570, 15.4, 12), (598, 15.4, 10.5), (635, 15.4, 12), (674, 21.4, 12), (707, 30.4, 12)]


def main():
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    flash = "--lightning" in sys.argv
    shots = [tuple(float(v) for v in s.split(",")) for s in a[1:]] or SHOTS
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, "Assets", "Art", "FortressV3", "KesselSet.fbx"))
    sc = bpy.context.scene
    for o in [o for o in sc.objects if o.type == "MESH"]:
        n = o.name.split(".")[0]
        p = os.path.join(ART, "Story_%s%s.png" % (n, "_Lightning" if flash else ""))
        o.data.materials.clear()
        o.data.materials.append(unlit(n, p))
    sc.world = bpy.data.worlds.new("W")
    sc.world.color = (0, 0, 0)
    man = unlit("Man", None, (0.55, 0.33, 0.03))
    hero = unlit("Hero", None, (0.004, 0.004, 0.004))
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 4
    sc.cycles.max_bounces = 0
    sc.cycles.use_denoising = False
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 848, 392
    cd = bpy.data.cameras.new("C")
    cd.sensor_fit = "VERTICAL"
    fov = 32.0
    cd.angle = math.radians(fov)
    cam = bpy.data.objects.new("C", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    from PIL import Image, ImageDraw
    tiles = []
    dummies = []
    for x, y, d in shots:
        for o in dummies:
            bpy.data.objects.remove(o)
        dummies = [dummy(x, y, hero), dummy(x + 3.0, y, man)]
        t = math.tan(math.radians(fov / 2))
        cy = y + 1.35 / 2 + 0.08 * d * t + float(os.environ.get("KESSEL_UP", 0))
        focus = Vector((x + 1.5, 0, cy))
        cam.location = focus + Vector((0, -d, d * 0.1))
        cam.rotation_euler = (focus - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = "/tmp/_kv.png"
        bpy.ops.render.render(write_still=True)
        im = Image.open("/tmp/_kv.png").convert("RGB").copy()
        ImageDraw.Draw(im).text((8, 6), "x %.0f  y %.1f" % (x, y), fill=(255, 210, 0))
        tiles.append(im)
    cols = 3 if len(tiles) > 2 else len(tiles)
    rows = -(-len(tiles) // cols)
    sheet = Image.new("RGB", (cols * 854, rows * 398), (90, 0, 0))
    for i, im in enumerate(tiles):
        sheet.paste(im, ((i % cols) * 854, (i // cols) * 398))
    sheet.resize((sheet.width * 3 // 4, sheet.height * 3 // 4)).save(a[0])


def dummy(x, y, m):
    bpy.ops.mesh.primitive_cylinder_add(radius=0.12, depth=0.95, location=(x, 0, y + 0.48))
    b = bpy.context.object
    b.data.materials.append(m)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.2, location=(x, 0, y + 1.15))
    h = bpy.context.object
    h.data.materials.append(m)
    h.select_set(True)
    b.select_set(True)
    bpy.context.view_layer.objects.active = b
    bpy.ops.object.join()
    return b


def unlit(name, path, rgb=(1, 0, 1)):
    m = bpy.data.materials.new(name + "Unlit")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    e, o = nt.nodes.new("ShaderNodeEmission"), nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(e.outputs[0], o.inputs[0])
    if path and os.path.exists(path):
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(path)
        nt.links.new(t.outputs[0], e.inputs[0])
    else:
        e.inputs[0].default_value = (*rgb, 1)
    return m


main()
