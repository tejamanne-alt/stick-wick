"""CHAPTER 7 · HOME, the hall (StoryEpilogue.EpHall) without Unity: every shot rendered in Blender at a phone's 19.5:9,
letterboxed as the game letterboxes it, to docs/previews/hall/ (and _sheet.png).

What is in each frame is what the game puts there:
  the set      Assets/Art/Epilogue/EpilogueSet.fbx with its baked textures shown unlit (the game's Unlit/Texture);
               HallDrawerFront moved out by the clip's clock (StoryEpilogue.EpDrawerOpen, v4_ep_home.open_)
  her photo    Resources/Story/Memories/wed_5 on its quad over the frame, as the epilogue makes it
  him          Assets/Art/StickmanV4 (the body; the story clips: ep_drawer, walk, idle_loose), ink black with his white
               eyes and the ribbon on his left wrist, at EpiloguePlan.HallSpot facing -x (ep_drawer's frame)
  the book     MakeBook's block, in his left hand (from the wrist, as EdProps puts it) or in the drawer
  the camera   HallShots.cs's numbers (read from the file), the code's look-at and vertical field of view, near 0.1 m

    /home/user/.venv-blender/bin/python tools/blender/hall_shots.py

Maya is not drawn (she is only in the first shot, running ahead into the kitchen)."""
import math
import os
import re
import sys

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
os.environ.setdefault("ROAD_SHOTS_TMP", "/tmp/hall_shots")
import road_shots as R  # noqa: E402

ROOT = R.ROOT
ART = os.path.join(ROOT, "Assets", "Art", "Epilogue")
OUT = os.path.join(ROOT, "docs", "previews", "hall")
PLAN = R.parse_cs(os.path.join(R.LEVEL, "EpiloguePlan.cs"))
HS = R.parse_cs(os.path.join(R.LEVEL, "HallShots.cs"))
SRC = open(os.path.join(R.LEVEL, "StoryEpilogue.cs")).read()
ED = {m.group(1): int(m.group(2)) for m in re.finditer(r"\b(Ed[A-Z]\w*) = (\d+)\b", SRC)}
TRAVEL = PLAN["HallDrawerTravel"]
BOOK_FROM_WRIST = (0.07, -0.0495)                 # StoryEpilogue.EdBookFromWrist (forward, up)
BOOK_IN_DRAWER = Vector((-0.14, -0.0315, 0.0))    # StoryEpilogue.EdBookInDrawer


def V(name):
    return Vector(HS[name])


def at(v):
    """HallShots.At: an offset from the drawer's front, its y a height."""
    c = PLAN["HallDrawer"]
    return Vector((c.x + v.x, v.y, c.z + v.z))


def smooth(u):
    u = max(0.0, min(1.0, u))
    return u * u * (3 - 2 * u)


def drawer_open(f):
    g, o, r, s = ED["EdGrip"], ED["EdOpen"], ED["EdReady"], ED["EdShut"]
    if f <= g:
        return 0.0
    if f <= o:
        return smooth((f - g) / (o - g))
    if f <= r:
        return 1.0
    if f <= s:
        return 1.0 - smooth((f - r) / (s - r))
    return 0.0


def facing(d):
    """The Unity rotation turning +x (his facing at rest) to the ground direction d."""
    return R.euler_u(0, -math.degrees(math.atan2(d.z, d.x)), 0)


class Hall(R.Scene):
    def __init__(self):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        sc = bpy.context.scene
        sc.render.engine = "CYCLES"
        sc.cycles.device = "CPU"
        sc.cycles.samples = 12
        sc.cycles.use_denoising = False
        sc.cycles.max_bounces = 0
        sc.cycles.transparent_max_bounces = 8
        sc.render.resolution_x, sc.render.resolution_y = R.W, R.H
        sc.view_settings.view_transform = "Standard"
        w = bpy.data.worlds.new("W")
        sc.world = w
        w.use_nodes = True
        bg = w.node_tree.nodes["Background"]
        bg.inputs[0].default_value = (R.lin(0.75), R.lin(0.76), R.lin(0.78), 1)
        bg.inputs[1].default_value = 1.0
        self.before = False
        self.load_set()
        self.load_hero()
        self.make_book()
        self.make_photo()
        cd = bpy.data.cameras.new("Cam")
        cd.sensor_fit = "VERTICAL"
        cd.clip_start = 0.1
        cd.clip_end = 600.0
        self.cam = bpy.data.objects.new("Cam", cd)
        sc.collection.objects.link(self.cam)
        sc.camera = self.cam

    def load_set(self):
        bpy.ops.import_scene.fbx(filepath=os.path.join(ART, "EpilogueSet.fbx"))
        self.obj = {o.name: o for o in bpy.context.scene.objects}
        for n, o in list(self.obj.items()):
            if n.startswith("Mark_"):
                bpy.data.objects.remove(o)
                self.obj.pop(n)
                continue
            if o.type != "MESH":
                continue
            png = os.path.join(ART, "Story_%s.png" % n)
            m = R.unlit("Set_" + n, img=R.tex(png)) if os.path.exists(png) else R.unlit("Set_" + n, color=(0.9, 0.9, 0.9))
            o.data.materials.clear()
            o.data.materials.append(m)
            for p in o.data.polygons:
                p.material_index = 0
        self.front = self.obj.get("HallDrawerFront")
        self.front0 = self.front.matrix_world.translation.copy() if self.front else None

    def make_book(self):
        """MakeBook, turned as the epilogue turns it (Euler 0, 90, 0: its length across the drawer, the spine to +z)."""
        dark, pale = R.unlit("BookCover", color=(0.07, 0.07, 0.075)), R.unlit("BookPages", color=(0.86, 0.85, 0.8))
        self.book = []
        # (Blender offset, Blender dims): local (x, y, z) -> Unity world (-z, y, x) -> Blender (-z, x, y)
        for off, dims, m in (((0, 0, 0.0145), (0.14, 0.2, 0.006), dark), ((0, 0, -0.0145), (0.14, 0.2, 0.006), dark),
                             ((0, 0.097, 0), (0.14, 0.006, 0.035), dark), ((0, -0.003, 0), (0.132, 0.19, 0.023), pale)):
            bpy.ops.mesh.primitive_cube_add(size=1.0)
            o = bpy.context.active_object
            o.scale = dims
            o.data.materials.append(m)
            self.book.append((o, Vector(off)))

    def place_book(self, pos_u):
        for o, off in self.book:
            o.hide_render = pos_u is None
            if pos_u is not None:
                o.location = R.B(pos_u) + off

    def make_photo(self):
        img = R.tex(os.path.join(ROOT, "Assets", "Resources", "Story", "Memories", "wed_5.png"))
        c = PLAN["HallPhoto"] + Vector((0.012, 0, 0))
        hw, hh = 0.12, 0.085
        corners = [c + Vector((0, -hh, -hw)), c + Vector((0, -hh, hw)), c + Vector((0, hh, hw)), c + Vector((0, hh, -hw))]
        R.quad("ElenaPhoto", [R.B(p) for p in corners], [(0, 0), (1, 0), (1, 1), (0, 1)], R.unlit("ElenaPhoto", img=img, cull=False))

    def set_drawer(self, f):
        if self.front is not None:
            M = self.front.matrix_world.copy()
            M.translation = self.front0 + Vector((TRAVEL * drawer_open(f), 0, 0))
            self.front.matrix_world = M
            bpy.context.view_layer.update()

    def head_u(self):
        return self.bone_world_u("head")[0] + Vector((0, 0.1, 0))


def shot_list():
    spot = PLAN["HallSpot"]
    photo = PLAN["HallPhoto"]
    kitchen = Vector((PLAN["KitchenDoor"].x, PLAN["HallFloorY"], PLAN["KitchenDoor"].z))
    a = Vector((PLAN["BackDoor"].x + 0.05, PLAN["HallFloorY"], PLAN["HallZ0"] + 0.15))
    w1, w2 = kitchen + Vector((-0.65, 0, 0.75)), kitchen + Vector((0.45, 0, 0))
    west = facing(Vector((-1, 0, 0)))

    def wide(u, hero_pos):
        e = smooth(u)
        f = HS["FarFollow0"] + (HS["FarFollow1"] - HS["FarFollow0"]) * e
        return at(V("FarPos")) + V("FarPush") * e, at(V("FarLook")).lerp(hero_pos + Vector((0, 0.9, 0)), f), HS["FarFov"]

    ots = lambda sc: (at(V("OtsPos")), photo + Vector((0, -HS["OtsDrop"], 0)), HS["OtsFov"])  # noqa: E731
    face = lambda sc: (at(V("FacePos")), sc.head_u().lerp(photo, HS["FaceToPhoto"]), HS["FaceFov"])  # noqa: E731
    profile = lambda sc: (at(V("ProfilePos")), at(V("ProfileLook")), HS["ProfileFov"])  # noqa: E731
    book = lambda sc: (at(V("BookPos")), at(V("BookLook")), HS["BookFov"])  # noqa: E731
    insert = lambda sc: (at(V("InsertPos")), at(V("InsertLook")), HS["InsertFov"])  # noqa: E731
    medium = lambda sc: (at(V("MediumPos")), at(V("MediumLook")), HS["MediumFov"])  # noqa: E731

    def rise(u):
        def f(sc):
            p0, l0, f0 = profile(sc)
            p1, l1, f1 = p0 + V("RiseBy"), photo + Vector((0, -HS["RiseDrop"], 0)), HS["RiseFov"]
            return p0.lerp(p1, u), l0.lerp(l1, u), f0 + (f1 - f0) * u
        return f

    def end(sc, hero_pos):
        return at(V("EndPos")), at(V("EndLook")).lerp(hero_pos + Vector((0, 0.8, 0)), HS["EndFollow"]), HS["EndFov"]

    d_in = (spot - a).normalized()
    p1 = a.lerp(spot, 0.15)
    p2 = spot.lerp(w1, 0.55)
    p3 = w1.lerp(w2, 0.45)
    E = ED
    return [
        ("01", "in by the back door", lambda sc: wide(0.15, p1), ("walk", 8, p1, facing(d_in)), 0, None, None),
        ("02", "up the hall to the cabinet", lambda sc: wide(1.0, spot), ("ep_drawer", 1, spot, west), 0, None, None),
        ("03", "her photo, over his shoulder", ots, ("ep_drawer", 40, spot, west), 40, None, None),
        ("04", "his face, looking up at her", face, ("ep_drawer", 70, spot, west), 70, None, None),
        ("05", "the knob", profile, ("ep_drawer", E["EdGrip"], spot, west), E["EdGrip"], None, None),
        ("06", "pulled open", profile, ("ep_drawer", E["EdOpen"] + 2, spot, west), E["EdOpen"] + 2, None, None),
        ("07", "the book from his coat", book, ("ep_drawer", E["EdOut"] + 2, spot, west), E["EdOut"] + 2, None, None),
        ("08", "Forty-one names.", book, ("ep_drawer", 190, spot, west), 190, ("YOU", "Forty-one names."), None),
        ("09", "laid in the drawer", insert, ("ep_drawer", E["EdBookOff"] + 12, spot, west), E["EdBookOff"] + 12, None, None),
        ("10", "his hand on it", medium, ("ep_drawer", 300, spot, west), 300,
         ("YOU", "Somebody should remember them. It'll be me."), None),
        ("11", "the drag: CLOSE THE DRAWER", profile, ("ep_drawer", E["EdReady"], spot, west), E["EdReady"], None, "CLOSE THE DRAWER  ·  DRAG LEFT"),
        ("12", "pushing it shut", profile, ("ep_drawer", E["EdReady"] + 12, spot, west), E["EdReady"] + 12, None, None),
        ("13", "shut; up to her photo", rise(1.0), ("ep_drawer", 412, spot, west), 412, None, None),
        ("14", "her photo again", ots, ("ep_drawer", E["EdN"] - 2, spot, west), E["EdN"] - 2, None, None),
        ("15", "Papa, I'm hungry!", face, ("ep_drawer", E["EdN"] - 1, spot, west), E["EdN"] - 1, ("MAYA", "Papa, I'm hungry!"), None),
        ("16", "...Coming. Down the hall", lambda sc: end(sc, p2), ("walk", 8, p2, facing(w1 - spot)), 999, ("YOU", "...Coming."), None),
        ("17", "in at the kitchen door", lambda sc: end(sc, p3), ("walk", 20, p3, facing(w2 - w1)), 999, None, None),
        ("18", "her photo over the drawer", lambda sc: (at(V("FinalPos")), photo + Vector((0, -HS["FinalDrop"], 0)), HS["FinalFov"]),
         None, 999, None, None),
    ]


def render_all():
    sc = Hall()
    R.OUT = OUT
    ids = []
    for sid, label, cam, hero, f, sub, prompt in shot_list():
        sc.set_drawer(f)
        if hero is None:
            sc.pose_hero(None, 1, None, None)
        else:
            clip, frame, pos, Ru = hero
            sc.pose_hero(clip, frame, pos, Ru)
        # the book: in his left hand from his coat until laid, then in the drawer
        if hero is not None and hero[0] == "ep_drawer" and ED["EdBookOn"] <= f < ED["EdBookOff"]:
            wrist = sc.bone_world_u("hand.L")[0]
            sc.place_book(wrist + Vector((-BOOK_FROM_WRIST[0], BOOK_FROM_WRIST[1], 0)))
        elif f >= ED["EdBookOff"] and sc.front is not None:
            fb = sc.front.matrix_world.translation
            sc.place_book(Vector((fb.x, fb.z, fb.y)) + BOOK_IN_DRAWER)
        else:
            sc.place_book(None)
        pos, look, fov = cam(sc)
        sc.frame(pos, look, fov)
        sc.render(os.path.join(OUT, sid + ".png"), subtitle=sub, prompt=prompt)
        print("rendered", sid, label, flush=True)
        ids.append(sid)
    R.contact_sheet(ids)


if __name__ == "__main__":
    render_all()
