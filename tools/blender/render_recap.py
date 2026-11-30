"""THE WHOLE STORY's own pictures (Assets/Scripts/Level/StoryRecap.cs): what the recap shows that no scene
of the game already had a still for. Everyone on the game's current body (V4, through render_flashbacks.figure),
in the stills' figure language: flat inks, white eyes, Elena and Maya as the memories draw them.

  cast_<who>   WHO'S WHO: one portrait each on a soft grey backdrop, in the look the game dresses them in
               (StoryControls.Dress: the Foreman's hard hat and vest, the Driver's flat cap, Silas's apron and
               scalpel, the Handler's tracksuit and knuckles, the Warden's chain, Voss's long coat, silver hair
               and cane, Harrow's raincoat and hat); him, Elena and Maya as the stills draw them
  street       chapter 2: THE LAST FARE's end, the Driver on the asphalt, a fist in his collar, the black
               car wrecked behind them
  roof         chapter 6: the last roof in the rain, Voss at the broken end holding Maya, him facing them
  edge         chapter 6: Voss hanging from the broken front edge by both hands, his back to us, him on his
               knee above, leaning out over the lip with her ribbon on his wrist, reaching down to his hand
  walkout      chapter 6: dawn, the two of them walking out hand in hand, a walkie in each free hand
  grave        chapter 7: Elena's stone, her walkie on it, him on his knee with a hand on it, Maya beside him
  road, hill   chapter 5 as the game frames it (tools/blender/road_shots.py, at 16:9 with no bars):
               5.3a the two-shot of nobody, 5.9e him walking up to Kessel Hill in the headlights

    /home/user/.venv-blender/bin/python tools/blender/render_recap.py [--quick] [names...]

Writes Assets/Resources/Story/Recap/<name>.png (the portraits 400x480, the rest 960x540; STILLS_OUT elsewhere)."""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import render_flashbacks as F  # noqa: E402
import render_memories as RM  # noqa: E402
import render_maya as MY  # noqa: E402
import build_stickman as B  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

OUT = os.environ.get("STILLS_OUT") or os.path.join(F.ROOT, "Assets", "Resources", "Story", "Recap")
rnd = random.Random(417)
RED = (0.62, 0.03, 0.04)
WALKIE_SCALE = 1.2                          # Maya's walkie (Walkie.fbx), a size up so it reads at 960x540


# ------------------------------------------------------------------ materials and parts

def flat_rgb(c, name="FlatRGB"):
    """Unlit flat colour (the one colour in these stills is the ribbon's red)."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    e = nt.nodes.new("ShaderNodeEmission")
    e.inputs["Color"].default_value = (*(max(0.0, v) ** 2.2 for v in c), 1)
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(e.outputs[0], o.inputs[0])
    return m


def sph(c, r, g, scale=(1, 1, 1), mat=None):
    return RM.sph(c, r, g, scale=scale, mat=mat)


def rod(a, b, r, g, r2=None, mat=None, verts=16):
    return RM.rod(a, b, r, g, r2=r2, mat=mat, verts=verts)


def torus(c, R, r, g, scale=(1, 1, 1), rot=(0, 0, 0), mat=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=32, minor_segments=8, location=c, rotation=rot)
    o = bpy.context.object
    o.scale = scale
    o.data.materials.append(mat or F.flat(g))
    return o


def dress(arm, bone, parts):
    """Parts made in the body's rest space (at the origin, facing +x, V4's proportions: the head's ball at
    z 1.24, r 0.21; the chest 0.94; the shoulders at z 1.0, 0.11 out; the wrists at z 0.5) put on a posed
    body and carried by one of its bones."""
    bpy.context.view_layer.update()
    pb = arm.pose.bones[bone]
    M = arm.matrix_world @ pb.matrix @ pb.bone.matrix_local.inverted()
    for o in parts:
        o.matrix_world = M @ o.matrix_world
    RM.to_bone(parts, arm, bone)
    return parts


def wrist_ribbon(arm):
    """Her ribbon round his left wrist (chapter 4 on): a red band and a little bow."""
    red = flat_rgb(RED, "Ribbon")
    dress(arm, "forearm.L", [torus((0, 0.11, 0.56), 0.064, 0.012, 0, mat=red),
                             sph((0.06, 0.11, 0.56), 0.026, 0, scale=(0.6, 1.2, 1.0), mat=red)])


def bow(arm, bone, at, size=0.07):
    """A red bow (Maya's ribbon) on a bone, at a rest-space point."""
    red = flat_rgb(RED, "Ribbon")
    at = Vector(at)
    parts = [sph(at, size * 0.35, 0, mat=red)]
    for s in (1, -1):
        parts.append(sph(at + Vector((0, s * size * 0.75, 0.0)), size * 0.55, 0, scale=(0.5, 1.2, 0.8), mat=red))
        parts.append(rod(at, at + Vector((0, s * size * 0.5, -size * 1.2)), size * 0.18, 0, mat=red, verts=8))
    return dress(arm, bone, parts)


# ------------------------------------------------------------------ the people, in their looks

def hero(pose, at, facing=1, ribbon=False, name="Him"):
    arm = F.figure(pose, at=at, facing=facing, hero=True, name=name)
    if ribbon:
        wrist_ribbon(arm)
    return arm


def voss(pose, at, facing=1, cane=True, name="Voss"):
    """VOSS (Look.Voss): silver hair, a long dark coat to the knees, gloves, the cane."""
    arm = F.figure(pose, at=at, facing=facing, ink=0.09, name=name, fist=False)
    dress(arm, "head", [sph((-0.04, 0, 1.3), 0.216, 0.8, scale=(1.0, 1.03, 0.8))])                  # the silver hair
    dress(arm, "chest", [rod((0, 0, 1.03), (0, 0, 0.86), 0.2, 0.035, r2=0.2, verts=24)])               # the coat's shoulders
    dress(arm, "hips", [rod((0, 0, 0.86), (0, 0, 0.34), 0.19, 0.035, r2=0.25, verts=32)])              # and its skirt, to the knees
    if cane:
        dress(arm, "hand.L", [rod((0.0, 0.11, 0.47), (0.0, 0.11, -0.02), 0.012, 0.04),
                              sph((0.0, 0.11, 0.49), 0.03, 0.78)])
    return arm


def foreman(pose, at, facing=1, name="Foreman"):
    """THE FOREMAN (Look.Foreman): big, a white hard hat, a hi-vis vest's two pale bands."""
    arm = F.figure(pose, at=at, facing=facing, ink=0.1, name=name)
    arm.scale = (1.16, 1.16, 1.16)
    dress(arm, "head", [sph((0.005, 0, 1.31), 0.215, 0.92, scale=(1.02, 1.02, 0.72)),
                        rod((0.0, 0, 1.31), (0.0, 0, 1.325), 0.27, 0.92, verts=32)])
    dress(arm, "chest", [torus((0, 0, 0.96), 0.158, 0.02, 0.86, scale=(1.0, 1.05, 1.0))])
    dress(arm, "spine", [torus((0, 0, 0.82), 0.168, 0.02, 0.86, scale=(1.0, 1.05, 1.0))])
    return arm


def driver(pose, at, facing=1, tilt=0.0, name="Driver"):
    """THE DRIVER (Look.Driver): a flat cap with its peak, a leather jacket's collar."""
    arm = F.figure(pose, at=at, facing=facing, tilt=tilt, ink=0.12, name=name)
    dress(arm, "head", [sph((-0.02, 0, 1.39), 0.2, 0.3, scale=(1.08, 1.05, 0.42)),
                        F.box((0.17, 0, 1.37), (0.13, 0.2, 0.022), F.flat(0.3), rot=(0, math.radians(8), 0))])
    dress(arm, "chest", [torus((0, 0, 1.02), 0.11, 0.04, 0.3)])
    return arm


def silas(pose, at, facing=1, name="Silas"):
    """SILAS, THE CLEANER (Look.Cleaner): slicked hair, a long white apron, gloves, a scalpel."""
    arm = F.figure(pose, at=at, facing=facing, ink=0.07, name=name, fist=True)
    dress(arm, "head", [sph((-0.03, 0, 1.3), 0.205, 0.2, scale=(1.0, 1.03, 0.75))])
    dress(arm, "chest", [F.box((0.155, 0, 0.93), (0.025, 0.24, 0.2), F.flat(0.9))])
    dress(arm, "hips", [F.box((0.17, 0, 0.6), (0.025, 0.27, 0.46), F.flat(0.9))])
    dress(arm, "hand.R", [F.box((0.0, -0.11, 0.39), (0.01, 0.012, 0.11), F.flat(0.96))])
    return arm


def handler(pose, at, facing=1, name="Handler"):
    """THE HANDLER (Look.Handler): a boxer in a tracksuit, its stripes down the arms and legs, brass knuckles."""
    arm = F.figure(pose, at=at, facing=facing, ink=0.11, name=name)
    for s in (1, -1):
        dress(arm, "upperarm." + ("L" if s > 0 else "R"), [F.box((0, s * 0.172, 0.87), (0.014, 0.012, 0.25), F.flat(0.9))])
        dress(arm, "forearm." + ("L" if s > 0 else "R"), [F.box((0, s * 0.167, 0.62), (0.014, 0.012, 0.23), F.flat(0.9))])
        dress(arm, "thigh." + ("L" if s > 0 else "R"), [F.box((0, s * 0.162, 0.53), (0.014, 0.012, 0.32), F.flat(0.9))])
        dress(arm, "shin." + ("L" if s > 0 else "R"), [F.box((0, s * 0.156, 0.22), (0.014, 0.012, 0.28), F.flat(0.9))])
        dress(arm, "hand." + ("L" if s > 0 else "R"), [F.box((0.045, s * 0.11, 0.47), (0.03, 0.1, 0.035), F.flat(0.8))])
    return arm


def warden(pose, at, facing=1, name="Warden"):
    """THE WARDEN (Look.Warden): huge, bald, a chain round his shoulder."""
    arm = F.figure(pose, at=at, facing=facing, ink=0.08, name=name)
    arm.scale = (1.22, 1.22, 1.22)
    links = []
    for i in range(14):
        a = i / 14 * math.tau
        p = Vector((math.cos(a) * 0.2, math.sin(a) * 0.21, 0.0))
        p = Vector((p.x, p.y * math.cos(0.7), p.y * math.sin(0.7))) + Vector((0, 0, 0.9))      # over one shoulder, under the other arm
        links.append(torus(tuple(p), 0.042, 0.015, 0.62, rot=(math.radians(90 * (i % 2)), 0, a)))
    dress(arm, "chest", links)
    return arm


def harrow(pose, at, facing=1, name="Harrow"):
    """DETECTIVE HARROW (Look.Harrow): a grey raincoat, a hat brim."""
    arm = F.figure(pose, at=at, facing=facing, ink=0.1, name=name, fist=False)
    dress(arm, "chest", [rod((0, 0, 1.03), (0, 0, 0.86), 0.19, 0.42, r2=0.19, verts=24)])
    dress(arm, "hips", [rod((0, 0, 0.86), (0, 0, 0.36), 0.18, 0.42, r2=0.23, verts=32)])
    dress(arm, "head", [rod((0.0, 0, 1.4), (0.0, 0, 1.415), 0.3, 0.38, verts=32),
                        rod((0.0, 0, 1.41), (0.0, 0, 1.53), 0.17, 0.38, r2=0.15, verts=24)])
    return arm


def maya(pose, at, facing=1, size=0.6, smile="smile", name="Maya", ribbon=True, bow=True):
    """Maya as the memories draw her (render_maya.maya), her ribbon red; bow=False leaves the bow off her
    hair (chapter 6 before he ties it back: the ribbon is on his wrist then, the one red in the picture)."""
    arm = MY.maya(pose, at, facing=facing, size=size, smile=smile, name=name)
    if not bow:                                    # her satin bow is the only flat 0.97 on her (the bobbles are 0.95)
        for o in list(arm.children):
            if o.type == "MESH" and o.data.materials and o.data.materials[0].name.startswith("Flat0.97"):
                bpy.data.objects.remove(o)
    elif ribbon:                                     # her satin bow (render_maya.ribbon_bow, flat 0.97) in the game's red
        red = flat_rgb(RED, "Ribbon")
        for o in arm.children:
            if o.type == "MESH" and o.data.materials and o.data.materials[0].name.startswith("Flat0.97"):
                o.data.materials[0] = red
    return arm


# ------------------------------------------------------------------ poses

STAND = B.pose(B.STRAIGHT, upperarm_L=8, forearm_L=14, upperarm_R=6, forearm_R=12)
STAND_EASY = B.pose(B.STRAIGHT, upperarm_L=14, forearm_L=30, upperarm_R=10, forearm_R=24, head=176)
GUARD = B.STANCE
CANE = B.pose(B.STRAIGHT, upperarm_L=14, forearm_L=14, upperarm_R=4, forearm_R=10, head=178, chest=178)
BIG = B.pose(B.STRAIGHT, upperarm_L=22, forearm_L=40, upperarm_R=22, forearm_R=40, chest=176, head=176)


# ------------------------------------------------------------------ WHO'S WHO

def backdrop(g=0.6):
    F.plane((0, 1.6, 1.5), (8, 5, 1), F.flat(g))
    F.disc((0.0, 1.58, 1.15), 1.3, F.halo(1.0, 0.35, "Spot"))
    F.plane((0, 0, 0), (8, 6, 1), F.flat(g - 0.12), rot=(0, 0, 0))


def portrait(build, frame=1.0, yaw=-62):
    backdrop()
    ob = build()
    ob.rotation_euler = (0, 0, math.radians(yaw if ob.rotation_euler.z == 0 else yaw + 180))
    bpy.context.view_layer.update()
    h = 0.86 * frame
    F.camera((0.35 * frame, -4.9 * frame, h + 0.05 * frame), (0.0, 0.0, h), 80)


def cast_maya():
    """Maya, her toy walkie up in her right hand, its screen to us."""
    portrait(lambda: maya(B.pose(B.STRAIGHT, upperarm_L=20, forearm_L=50, upperarm_R=20, forearm_R=96, head=184),
                          (0, 0, 0), size=0.6, smile="laugh"), frame=0.72)
    her = bpy.data.objects["Maya"]
    cam = bpy.context.scene.camera.matrix_world.translation
    at = MY.hand_ball(her, "R")
    MY.walkie("MayaWalkie", at, front=cam - at, scale=WALKIE_SCALE, grip=(-0.03, 0.0, 0.045), arm=her, bone="forearm.R")


CAST = {
    "cast_him": lambda: portrait(lambda: hero(STAND_EASY, (0, 0, 0))),
    "cast_elena": lambda: portrait(lambda: RM.elena(B.pose(B.STRAIGHT, upperarm_L=14, forearm_L=40, upperarm_R=10, forearm_R=30, head=182),
                                                    (0, 0, 0), outfit="dress", hair="down")),
    "cast_maya": lambda: cast_maya(),
    "cast_voss": lambda: portrait(lambda: voss(CANE, (0, 0, 0))),
    "cast_silas": lambda: portrait(lambda: silas(B.pose(B.STRAIGHT, upperarm_L=10, forearm_L=24, upperarm_R=30, forearm_R=70, hand_R=110, head=174), (0, 0, 0))),
    "cast_foreman": lambda: portrait(lambda: foreman(BIG, (0, 0, 0)), frame=1.12),
    "cast_driver": lambda: portrait(lambda: driver(STAND_EASY, (0, 0, 0))),
    "cast_handler": lambda: portrait(lambda: handler(GUARD, (0, 0, 0))),
    "cast_warden": lambda: portrait(lambda: warden(BIG, (0, 0, 0)), frame=1.18),
    "cast_harrow": lambda: portrait(lambda: harrow(STAND, (0, 0, 0))),
}


# ------------------------------------------------------------------ the story's pictures

def sky(g, y=9.0, w=40, h=20, z=4):
    F.plane((0, y, z), (w, h, 1), F.flat(g))


def bolt(x0, z0, x1, z1, y, n=7, g=1.0, width=0.06):
    """A forked white bolt, jagged, in the sky plane."""
    pts = [Vector((x0, y, z0))]
    for i in range(1, n):
        k = i / n
        pts.append(Vector((x0 + (x1 - x0) * k + rnd.uniform(-0.6, 0.6), y, z0 + (z1 - z0) * k)))
    pts.append(Vector((x1, y, z1)))
    for a, b in zip(pts, pts[1:]):
        rod(a, b, width, g, verts=6)
    for a, b in zip(pts[1:3], pts[2:4]):
        F.disc(tuple(a), 1.8, F.halo(1.0, 0.25, "BoltGlow"))


def street():
    """THE LAST FARE's end: the Driver on his back on the asphalt, the hero on a knee over him with a fist in his
    collar; the black car wrecked behind them, its bonnet up and steaming; a grey morning street."""
    F.floor(0.42, -4, 8, -10, 10, trim=False)
    F.box((0, 0.95, 0.07), (20, 0.25, 0.14), F.flat(0.62))                         # the kerb
    F.plane((0, 3.1, 0.005), (20, 4.2, 1), F.flat(0.55), rot=(0, 0, 0))          # the pavement
    F.wall(5.2, -10, 10, 7, g=0.6)
    for x in (-3.6, -1.2, 1.2, 3.6):                                             # shop fronts
        F.box((x, 5.15, 1.4), (1.6, 0.05, 1.6), F.flat(0.24))
        F.box((x, 5.12, 2.3), (1.7, 0.08, 0.14), F.flat(0.8))
    F.box((-5.0, 4.6, 2.2), (0.12, 0.12, 4.4), F.flat(0.15))                      # a lamp post
    # the black car, nose into a bent post, the bonnet buckled up
    car = F.flat(0.06)
    rz = math.radians(-12)
    F.box((3.4, 2.4, 0.48), (2.5, 1.05, 0.46), car, rot=(0, 0, rz))
    F.box((3.15, 2.45, 0.9), (1.25, 0.9, 0.4), car, rot=(0, 0, rz))
    F.box((3.15, 1.98, 0.9), (1.05, 0.02, 0.28), F.flat(0.4), rot=(0, 0, rz))       # its side windows
    F.box((4.45, 2.15, 0.85), (0.75, 1.0, 0.06), F.flat(0.12), rot=(0, math.radians(-30), rz))   # the bonnet, buckled up
    F.ball((4.55, 1.85, 0.55), 0.07, F.flat(0.95))                                # one headlight still on
    for wx, wy in ((2.5, 2.15), (4.2, 1.8)):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.3, depth=0.22, location=(wx, wy, 0.3), rotation=(math.pi / 2, 0, rz))
        bpy.context.object.data.materials.append(F.flat(0.03))
    F.box((5.0, 2.0, 1.1), (0.14, 0.14, 2.2), F.flat(0.2), rot=(0, math.radians(14), 0))      # the post it hit
    for k in range(9):                                                            # steam off the bonnet
        F.ball((4.4 + rnd.uniform(-0.3, 0.4), 2.1 + rnd.uniform(-0.2, 0.2), 1.1 + k * 0.17), 0.12 + k * 0.035, F.flat(0.82 - k * 0.02))
    # the two of them: the Driver on his back, his head towards the hero; a knee on him, a fist in his collar
    lie = B.pose(B.STRAIGHT, upperarm_L=30, forearm_L=80, upperarm_R=50, forearm_R=120, head=176, dz=0.0)
    driver(lie, (1.75, 0.3, 0.17), facing=1, tilt=90)
    grip = B.pose(B.STRAIGHT, thigh_L=96, shin_L=0, thigh_R=-4, shin_R=-92, spine=158, chest=140, head=150,
                  upperarm_R=55, forearm_R=28, hand_R=20, upperarm_L=-50, forearm_L=110, dz=-0.32)
    hero(grip, (0.05, 0.25, 0), facing=1)
    F.camera((0.7, -3.4, 0.8), (0.9, 0.6, 0.5), 30, roll=-3)


def roof():
    """The last roof in the rain: Voss at the broken end, Maya held up before him; the hero facing them."""
    sky(0.07, y=12)
    F.skyline(10.5, 40, -14, 14, 0.4, 2.2, g=0.04, lit=0.08)
    bolt(4.2, 7.5, 2.6, 1.6, 10.0)
    F.plane((0, 1.2, 0), (9.0, 5.0, 1), F.flat(0.26), rot=(0, 0, 0))             # the terrace's wet stone
    F.plane((-0.4, 0.0, 0.002), (6.0, 0.7, 1), F.flat(0.34), rot=(0, 0, 0))      # the sheen of the wet
    for x in range(-5, 3):                                                       # the parapet behind, merlons on it
        F.box((x + 0.5, 3.5, 0.45), (1.0, 0.3, 0.9), F.flat(0.14))
        if x % 2 == 0:
            F.box((x + 0.5, 3.5, 1.15), (0.55, 0.3, 0.5), F.flat(0.14))
    for k in range(6):                                                           # the broken end: stones gone, jagged
        F.box((3.0 + k * 0.18, 1.0 + rnd.uniform(-0.6, 0.8), 0.12 - k * 0.05), (0.3, 0.35, 0.24), F.flat(0.2),
              rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.4, 0.4), rnd.uniform(-0.5, 0.5)))
    F.disc((-3.4, 6.0, 1.6), 1.9, F.flat(0.1))                                  # the observatory's dome
    F.box((-3.4, 5.95, 2.4), (0.35, 0.05, 1.6), F.flat(0.2))
    F.disc((1.6, 9.0, 2.2), 5.5, F.halo(0.75, 0.55, "StormGlow"))               # the storm lit behind them
    hold = B.pose(B.STRAIGHT, upperarm_L=75, forearm_L=90, upperarm_R=72, forearm_R=95, head=176)
    voss(hold, (2.3, 0.6, 0), facing=-1, cane=False)
    up = B.pose(B.STRAIGHT, upperarm_L=150, forearm_L=160, upperarm_R=40, forearm_R=60, thigh_L=30, shin_L=-30, thigh_R=-10, shin_R=-40, head=170)
    maya(up, (1.85, 0.55, 0.42), facing=-1, size=0.6, smile="oh", bow=False)   # her ribbon is on his wrist now
    hero(B.pose(B.STRAIGHT, upperarm_L=18, forearm_L=30, upperarm_R=24, forearm_R=40, head=178, chest=176), (-1.0, 0.6, 0), facing=1, ribbon=True)
    F.rain(260, -3.5, 4.0, -0.8, 3.0, 0.1, 3.2, 0.6, slant=8)
    F.camera((0.65, -4.0, 0.95), (0.65, 0.8, 1.05), 30)


def edge():
    """Voss hanging from the broken parapet by his hands, facing the stone; the hero on his knee at the edge,
    reaching down to him; the drop and the storm."""
    sky(0.08, y=14)
    bolt(3.8, 8.0, 1.6, 0.6, 12.0, g=1.0)
    for i in range(60):                                                          # the valley's lights far below
        F.box((rnd.uniform(-8, 9), 13.0, rnd.uniform(-6.0, -3.5)), (0.05, 0.02, 0.05), F.flat(rnd.choice((0.75, 0.95))))
    F.disc((0.9, 11.0, 1.6), 6.0, F.halo(0.7, 0.5, "StormGlow"))                # the storm lit behind them, the hero against it
    F.box((-2.4, 1.6, -0.2), (5.6, 3.0, 0.4), F.flat(0.3))                      # the terrace, ending at x 0.4
    F.box((-2.4, 1.6, -2.6), (5.6, 3.0, 4.4), F.flat(0.14))                     # its wall going down
    for k in range(4):                                                           # the broken lip
        F.box((0.38 + rnd.uniform(-0.06, 0.06), 0.25 + k * 0.5, -0.06 + rnd.uniform(-0.04, 0.04)), (0.2, 0.3, 0.2), F.flat(0.3),
              rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), rnd.uniform(-0.4, 0.4)))
    F.box((0.56, 0.35, -0.07), (0.26, 0.34, 0.16), F.flat(0.3), rot=(0.1, -0.12, 0.2))   # the last stone, the one he holds
    # the break, plain to see along the front lip by the end: stones snapped and standing up jagged, a dark crack
    # down the face, chips falling away into the dark (their own dice, so the stills after this one keep theirs)
    brk = random.Random(334)
    for k in range(6):
        F.box((-0.05 + k * 0.1 + brk.uniform(-0.02, 0.02), 0.16 + brk.uniform(-0.03, 0.03), 0.02 + brk.uniform(0.0, 0.06)),
              (0.1, 0.12, 0.08 + brk.uniform(0, 0.08)), F.flat(0.3),
              rot=(brk.uniform(-0.4, 0.4), brk.uniform(-0.5, 0.5), brk.uniform(-0.5, 0.5)))
    for a_, b_ in (((0.14, 0.095, 0.0), (0.08, 0.095, -0.1)), ((0.08, 0.095, -0.1), (0.1, 0.095, -0.22)),
                   ((0.1, 0.095, -0.22), (0.0, 0.095, -0.33)), ((0.08, 0.095, -0.1), (-0.04, 0.095, -0.14))):
        rod(a_, b_, 0.012, 0.05, verts=6)                                       # the crack, down the face from his hands
    for k in range(6):                                                           # chips of the lip, falling
        F.box((0.25 + brk.uniform(-0.25, 0.35), -0.05 + brk.uniform(-0.15, 0.1), -0.35 - k * 0.32 + brk.uniform(-0.1, 0.1)),
              (0.06, 0.05, 0.05), F.flat(0.3), rot=(brk.uniform(0, 3), brk.uniform(0, 3), brk.uniform(0, 3)))
    # the hero on his knee at the front edge, leaning out over it towards us, his left hand (her ribbon on its
    # wrist) reaching down; his right braced on the stone
    reach = B.pose(B.STRAIGHT, thigh_L=92, shin_L=4, thigh_R=-8, shin_R=-96, upperarm_L=34, forearm_L=18, upperarm_R=30, forearm_R=10,
                   chest=98, head=104, spine=140, dz=-0.32)
    h = hero(reach, (-0.16, 0.5, 0.0), facing=1, ribbon=True)
    h.rotation_euler = (0, 0, math.radians(-50))
    bpy.context.view_layer.update()
    hl = h.matrix_world @ h.pose.bones["hand.L"].tail
    # Voss below him on the face, both hands on the lip, facing in at the stone, his back to us
    hang = B.pose(B.STRAIGHT, upperarm_R=168, forearm_R=172, upperarm_L=168, forearm_L=172, head=170, chest=182,
                  thigh_L=14, shin_L=6, thigh_R=-8, shin_R=-14, dz=0.0)
    v = voss(hang, (0.0, 0.0, -1.5), facing=1, cane=False)
    v.rotation_euler = (0, 0, math.radians(90))
    bpy.context.view_layer.update()
    mid = ((v.matrix_world @ v.pose.bones["hand.R"].tail) + (v.matrix_world @ v.pose.bones["hand.L"].tail)) / 2
    v.location += Vector((hl.x + 0.07, 0.07, 0.02)) - mid                    # his left hand under the hero's, the right at the break
    F.rain(240, -2.5, 3.5, -0.6, 2.0, -2.5, 2.5, 0.62, slant=10)
    F.camera((1.0, -4.6, -0.3), (0.3, 0.4, -0.3), 36, roll=3)


def walkout():
    """Dawn: the two of them walking out over the bridge hand in hand, towards us, a walkie each in the other hand."""
    sky(0.86, y=30, w=80, h=40, z=10)
    F.disc((0.0, 28.0, 2.2), 7.0, F.halo(1.0, 0.6, "Dawn"))
    F.plane((0, 10, 0), (6, 26, 1), F.flat(0.5), rot=(0, 0, 0))                # the bridge's road
    for s in (-1, 1):                                                            # its walls, running away to the gate
        F.box((s * 2.6, 10, 0.5), (0.4, 26, 1.0), F.flat(0.34))
    F.box((0, 22.0, 2.6), (9.0, 1.2, 5.2), F.flat(0.22))                        # the gatehouse
    F.box((0, 21.35, 1.7), (2.2, 0.05, 3.2), F.flat(0.94))                      # its arch, white with the fire through it
    for x in (-3.6, 3.6):
        F.box((x, 22.5, 4.0), (1.8, 1.8, 8.0), F.flat(0.2))                    # its towers
    # the blast: a white fireball, black smoke rolling up, stones thrown
    for i in range(14):
        a = rnd.uniform(0, math.tau)
        r = rnd.uniform(0.0, 3.2)
        F.ball((math.cos(a) * r, 24.0 + rnd.uniform(-1, 1), 5.5 + math.sin(a) * r * 0.7), rnd.uniform(1.0, 2.0), F.flat(0.98))
    F.disc((0.0, 23.0, 5.5), 8.0, F.halo(1.0, 0.9, "Blast"))
    for i in range(30):
        F.ball((rnd.uniform(-6, 6), 26.0 + rnd.uniform(-1, 2), 9.0 + rnd.uniform(0, 7)), rnd.uniform(1.2, 2.6), F.flat(rnd.uniform(0.04, 0.14)))
    for i in range(24):
        F.box((rnd.uniform(-8, 8), rnd.uniform(14, 22), rnd.uniform(3, 11)), (0.3, 0.3, 0.3), F.flat(0.08),
              rot=(rnd.uniform(0, 3), rnd.uniform(0, 3), rnd.uniform(0, 3)))
    # the two of them, hand in hand, towards us (his right hand in her left)
    him = hero(B.pose(B.STRAIGHT, thigh_L=18, shin_L=4, thigh_R=-14, shin_R=-12, upperarm_L=22, forearm_L=30, upperarm_R=40, forearm_R=44, head=178),
               (0.3, 3.0, 0), facing=1)
    him.rotation_euler = (0, 0, math.radians(-118))                              # turned a little to her
    her = maya(B.pose(B.STRAIGHT, thigh_L=-14, shin_L=-10, thigh_R=16, shin_R=6, upperarm_L=72, forearm_L=76, upperarm_R=14, forearm_R=64, head=190),
               (-0.06, 3.0, 0), size=0.6, smile="smile")
    her.rotation_euler = (0, 0, math.radians(-38))                               # turned a little to him, her arm up into his hand
    bpy.context.view_layer.update()
    a = him.matrix_world @ him.pose.bones["hand.R"].tail                         # his hand round hers
    b = her.matrix_world @ her.pose.bones["hand.L"].tail
    her.location.x += a.x - b.x
    her.location.y += a.y - b.y
    bpy.context.view_layer.update()
    F.ball(tuple(a), 0.042, F.flat(0.02))
    # a walkie each in the free hands (StoryWalkout: his in his left at his side, hers in her right before her),
    # their screens out to us
    cam = Vector((0.1, -0.9, 0.62))
    hl = (him.matrix_world @ him.pose.bones["hand.L"].head + him.matrix_world @ him.pose.bones["hand.L"].tail) / 2
    MY.walkie("HisWalkie", hl, up=(0, -0.25, 1), front=cam - hl, scale=WALKIE_SCALE, arm=him, bone="hand.L")
    hr = MY.hand_ball(her, "R")
    MY.walkie("HerWalkie", hr, up=(0, -0.2, 1), front=cam - hr, scale=WALKIE_SCALE, grip=(-0.03, 0.0, 0.045), arm=her, bone="forearm.R")
    F.camera(tuple(cam), (0.05, 6.0, 1.9), 26)


def grave():
    """Six weeks later: Elena's stone on the hillside in the morning, her walkie on it, white flowers; him on a
    knee with a hand on the stone; Maya beside him, her ribbon in her hair."""
    sky(0.86, y=14)
    F.disc((-3.5, 13.5, 3.2), 3.0, F.halo(1.0, 0.5, "Sun"))
    F.plane((0, 4, 0), (24, 16, 1), F.flat(0.58), rot=(0, 0, 0))
    for i in range(16):                                                         # the other stones, further up the hill
        x, y = rnd.uniform(-6, 7), rnd.uniform(3.0, 9.0)
        h = rnd.uniform(0.4, 0.8)
        F.box((x, y, h / 2), (0.45, 0.12, h), F.flat(0.62 - y * 0.02))
    for x in (-5.5, 5.8):                                                      # two dark cypresses
        F.ball((x, 8.5, 1.8), 0.9, F.flat(0.28), )
        bpy.context.object.scale = (0.55, 0.55, 1.9)
    # her stone, rounded at the top, ELENA cut into it
    st = F.flat(0.64)
    F.box((0.7, 0.9, 0.36), (0.66, 0.16, 0.72), st)
    bpy.ops.mesh.primitive_cylinder_add(radius=0.33, depth=0.16, location=(0.7, 0.9, 0.72), rotation=(math.pi / 2, 0, 0), vertices=48)
    bpy.context.object.data.materials.append(st)
    bpy.ops.object.text_add(location=(0.7, 0.81, 0.62), rotation=(math.pi / 2, 0, 0))
    t = bpy.context.object
    t.data.body = "ELENA"
    t.data.align_x = "CENTER"
    t.data.size = 0.12
    t.data.materials.append(F.flat(0.25))
    for k in range(9):                                                         # white flowers at its foot
        F.ball((0.45 + k * 0.06 + rnd.uniform(-0.02, 0.02), 0.72, 0.08 + rnd.uniform(0, 0.12)), 0.04, F.flat(1.0))
    # her walkie standing on top of it (StoryEpilogue's), its screen to us, its antenna up
    MY.walkie("GraveWalkie", (0.62, 0.9, 1.04), scale=WALKIE_SCALE, grip=False)
    # him on a knee, his hand on the stone; Maya beside him
    kneel = B.pose(B.STRAIGHT, thigh_L=92, shin_L=2, thigh_R=-6, shin_R=-94, upperarm_L=96, forearm_L=110, upperarm_R=20, forearm_R=40,
                   chest=170, head=168, dz=-0.31)
    hero(kneel, (-0.05, 0.85, 0), facing=1)
    maya(B.pose(B.STRAIGHT, upperarm_L=30, forearm_L=70, upperarm_R=10, forearm_R=20, head=176), (-0.75, 0.55, 0), facing=1, size=0.6, smile="smile")
    F.camera((0.1, -3.4, 0.75), (0.05, 0.8, 0.62), 34)


SHOTS = {"street": street, "roof": roof, "edge": edge, "walkout": walkout, "grave": grave}
COLOUR = {"roof", "edge", "walkout", "grave"}           # stills with the ribbon's red in them


# ------------------------------------------------------------------ the look

def finish(path, red=False, soft=False):
    """Black and white (the red kept where there is one), a soft vignette, a little grain."""
    from PIL import Image, ImageChops, ImageFilter
    im = Image.open(path).convert("RGB")
    w, h = im.size
    if red:
        px = im.load()
        for y in range(h):
            for x in range(w):
                r, g, b = px[x, y]
                lum = int(0.3 * r + 0.59 * g + 0.11 * b)
                px[x, y] = (min(255, int(28 + lum * 1.25)), int(lum * 0.3), int(lum * 0.3)) if r > 45 and r > g * 1.25 and r > b * 1.25 else (lum, lum, lum)
    else:
        im = im.convert("L").convert("RGB")
    if soft:
        bright = im.convert("L").point(lambda v: max(0, v - 215) * 4).filter(ImageFilter.GaussianBlur(14))
        im = ImageChops.add(im, Image.merge("RGB", (bright, bright, bright)))
    vig = Image.radial_gradient("L").resize((w, h)).point(lambda v: int(255 - v * 0.55))
    im = ImageChops.multiply(im, Image.merge("RGB", (vig, vig, vig)))
    noise = Image.effect_noise((w, h), 9).convert("RGB")
    im = Image.blend(im, noise, 0.03)
    im.save(path)


def render_to(path, w, h):
    sc = bpy.context.scene
    sc.render.resolution_x = w // (2 if F.QUICK else 1)
    sc.render.resolution_y = h // (2 if F.QUICK else 1)
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def road_shots(names):
    """Chapter 5 as the game frames it: road_shots.py at 16:9, its bars and lines left off."""
    import road_shots as RS
    RS.W, RS.H = 960, 540
    tmp = os.path.join(os.environ.get("TMPDIR", "/tmp"), "recap_road")
    RS.OUT, RS.TMP = tmp, os.path.join(tmp, "frame")

    def plain(src, dst, subtitle=None, flash=0.0, prompt=None):
        from PIL import Image
        Image.open(src).convert("RGB").save(dst)
    RS.letterbox = plain
    which = {"road": "5.3a", "hill": "5.9e"}
    RS.render_chapter(only={which[n] for n in names})
    from PIL import Image
    for n in names:
        Image.open(os.path.join(tmp, which[n] + ".png")).convert("RGB").save(os.path.join(OUT, n + ".png"))
        print("rendered", os.path.join(OUT, n + ".png"))


if __name__ == "__main__":
    names = [a for a in sys.argv[1:] if not a.startswith("--")]
    allnames = list(CAST) + list(SHOTS) + ["road", "hill"]
    names = names or allnames
    os.makedirs(OUT, exist_ok=True)
    for n in names:
        if n in CAST:
            F.reset()
            CAST[n]()
            path = os.path.join(OUT, n + ".png")
            render_to(path, 400, 480)
            finish(path, red=(n == "cast_maya"))
            print("rendered", path)
        elif n in SHOTS:
            F.reset()
            SHOTS[n]()
            path = os.path.join(OUT, n + ".png")
            render_to(path, 960, 540)
            finish(path, red=n in COLOUR, soft=n in ("walkout", "grave"))
            print("rendered", path)
    rs = [n for n in names if n in ("road", "hill")]
    if rs:
        road_shots(rs)
