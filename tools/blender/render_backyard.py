"""Chapter 4's stills (docs/story/chapter4_backyard.md).

Y3: her ribbon in the wet grass under the swing, close: the one thing in the game in colour, the
game's red; everything else black and white.
Y4: how she was taken, broken (the same harsh look as Elena's): hiding under the slide, the hand
reaching in, carried off over a shoulder reaching back ("PAPA!"), a small hand on the van's glass.

    /home/user/.venv-blender/bin/python tools/blender/render_backyard.py [1 2 ...]

Writes Assets/Resources/Story/Memories/ribbon.png and Assets/Resources/Story/Flash/taken_<n>.png."""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import render_maya as MY  # noqa: E402
import render_memories as RM  # noqa: E402
import render_flashbacks as F  # noqa: E402
import build_stickman as B  # noqa: E402
import ribbon as RB  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

rnd = random.Random(61)


def ribbon():
    """Her ribbon, in the wet grass under the swing: a satin bow, two tails, drops of rain on it."""
    F.floor(0.07, -3, 3, -4, 4, trim=False)
    for _ in range(420):                                                             # blades of grass
        x, y = rnd.uniform(-1.4, 1.4), rnd.uniform(-0.6, 1.6)
        RM.rod((x, y, 0), (x + rnd.uniform(-0.03, 0.03), y + rnd.uniform(-0.02, 0.02), rnd.uniform(0.03, 0.09)), 0.004, 0.1, verts=4)
    c = Vector((0.0, 0.2, 0.03))
    RB.lying((0.0, 0.2, 0.012), 0.17, turn=8)                                         # the bow on its back, a loose end off across the grass
    for _ in range(6):                                                               # drops
        F.ball((c.x + rnd.uniform(-0.16, 0.16), c.y + rnd.uniform(-0.1, 0.06), c.z + 0.04), rnd.uniform(0.003, 0.005), F.flat(0.9))
    F.box((0.1, 0.5, 0.62), (0.62, 0.24, 0.05), F.flat(0.1))                        # the swing seat above, out of focus
    F.camera((0.0, -0.42, 0.34), (0.0, 0.2, 0.03), 36)


def y1_hide():
    """She hid under the slide, as her mother said."""
    F.floor(0.18, -3, 3, -4, 4, trim=False)
    F.wall(2.0, -5, 5, 4, g=0.2)
    F.box((0.2, 0.6, 0.8), (2.2, 0.6, 0.04), F.flat(0.45), rot=(0, 0.55, 0))       # the slide over her
    crouch = B.pose(B.STRAIGHT, spine=150, chest=140, head=170, thigh_L=110, shin_L=-30, thigh_R=105, shin_R=-35,
                    upperarm_L=40, forearm_L=110, upperarm_R=36, forearm_R=104, dz=-0.35)
    m = MY.maya(crouch, (0.1, 0.62, 0.0), facing=-1, size=0.6, smile="blow")
    cam = Vector((-0.9, -1.7, 0.5))
    at = (MY.hand_ball(m, "L") + MY.hand_ball(m, "R")) / 2 + Vector((0, 0, -0.04))   # her walkie clutched to her in both hands, its screen lit
    MY.walkie("HideWalkie", at, front=cam - at, scale=1.2, arm=m, bone="chest", lit=True)
    F.camera(tuple(cam), (0.1, 0.6, 0.45), 44, roll=-6)


def y2_hand():
    """A man's hand reaching in under the slide; she screams."""
    F.floor(0.16, -3, 3, -4, 4, trim=False)
    F.wall(2.0, -5, 5, 4, g=0.34)
    F.box((0.2, 0.6, 0.8), (2.2, 0.6, 0.04), F.flat(0.4), rot=(0, 0.55, 0))
    scream = B.pose(B.STRAIGHT, spine=196, chest=200, head=205, thigh_L=100, shin_L=-20, thigh_R=95, shin_R=-30,
                    upperarm_L=120, forearm_L=170, upperarm_R=110, forearm_R=160, dz=-0.35)
    MY.maya(scream, (0.45, 0.62, 0.0), facing=-1, size=0.6, smile="laugh")
    reach = B.pose(B.STRAIGHT, spine=130, chest=110, head=120, upperarm_R=70, forearm_R=75, thigh_L=40, thigh_R=-20)   # the arm under his face, his eye on her
    MY.thug(reach, (-0.85, 0.55, 0), facing=1)
    F.camera((0.7, -1.75, 0.55), (0.08, 0.6, 0.6), 49, roll=7)


def y3_taken():
    """Over his shoulder, carried off, reaching back for her father: "PAPA!" """
    F.floor(0.14, -3, 3, -4, 4, trim=False)
    F.wall(3.0, -6, 6, 5, g=0.32)
    walk = B.pose(B.STRAIGHT, thigh_L=25, shin_L=-5, thigh_R=-20, shin_R=-25, upperarm_L=100, forearm_L=150, upperarm_R=-10)
    MY.thug(walk, (0.3, 0.4, 0), facing=1)
    carried = B.rotated(B.pose(B.STRAIGHT, upperarm_L=200, forearm_L=200, upperarm_R=190, forearm_R=200, head=200, thigh_L=10, thigh_R=-10), -100, dz=0.0)
    MY.maya(carried, (0.15, 0.32, 0.95), facing=-1, size=0.6, smile="laugh")
    F.camera((-1.4, -2.2, 1.1), (0.0, 0.4, 1.15), 42, roll=-8)


def y4_glass():
    """The van's back doors slamming; a small hand pressed on the glass."""
    F.box((0, 0.6, 1.2), (3.0, 0.1, 2.4), F.flat(0.55))                              # the doors
    F.box((0.0, 0.54, 1.2), (0.03, 0.02, 2.4), F.flat(0.1))
    F.box((0.45, 0.54, 1.75), (0.6, 0.02, 0.45), F.flat(0.06))                       # the glass, dark inside
    for k in range(5):                                                               # her hand on it, pale
        F.ball((0.42 + (k - 2) * 0.03, 0.52, 1.8 + (0.05 if 0 < k < 4 else 0.02)), 0.012, F.flat(0.9))
    F.ball((0.42, 0.52, 1.74), 0.035, F.flat(0.9))
    F.camera((0.2, -1.2, 1.6), (0.35, 0.5, 1.7), 44, roll=4)


SHOTS = [y1_hide, y2_hand, y3_taken, y4_glass]


def grey(path):
    from PIL import Image
    Image.open(path).convert("L").convert("RGB").save(path)


if __name__ == "__main__":
    only = [int(a) for a in sys.argv[1:] if a.isdigit()]
    os.makedirs(MY.MEM, exist_ok=True)
    os.makedirs(MY.FLASH, exist_ok=True)
    jobs = [(0, ribbon, os.path.join(MY.MEM, "ribbon.png"), grey)]
    jobs += [(i, s, os.path.join(MY.FLASH, f"taken_{i}.png"), MY.harsh) for i, s in enumerate(SHOTS, 1)]
    for n, shot, path, post in jobs:
        if only and n not in only:
            continue
        F.reset()
        shot()
        sc = bpy.context.scene
        sc.render.filepath = path
        RB.shade()
        bpy.ops.render.render(write_still=True)
        RB.keep_red(path, post)
        print("rendered", path)
