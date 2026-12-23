"""The photograph in Voss's gallery (chapter 6): Voss standing, the hero at twenty on one knee before him with a wooden
sword, in the training yard at Kessel. An old sepia print, in the style of Story/Memories/vphoto.png.
    python3 tools/art_student_photo.py      -> Assets/Resources/Story/Memories/student.png"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
S, W, H = 3, 980, 700
im = Image.new("RGB", (W * S, H * S), (146, 124, 100))
d = ImageDraw.Draw(im)
INK, SOFT, EYE = (43, 32, 27), (74, 58, 47), (226, 207, 178)
k = lambda *v: [x * S for x in v]


def limb(pts, w, c=INK):
    p = [(x * S, y * S) for x, y in pts]
    d.line(p, fill=c, width=int(w * S), joint="curve")
    for x, y in p:
        d.ellipse((x - w * S / 2, y - w * S / 2, x + w * S / 2, y + w * S / 2), fill=c)


# the yard: a stone wall, the hill and a tower over it, the ground
d.rectangle(k(0, 0, W, 250), fill=(168, 146, 118))
d.polygon(k(0, 215, 220, 130, 470, 205, 720, 120, W, 190, W, 300, 0, 300), fill=(140, 118, 95))
d.rectangle(k(760, 40, 850, 260), fill=(118, 98, 79))
for i in range(4):
    d.rectangle(k(756 + i * 27, 24, 770 + i * 27, 44), fill=(118, 98, 79))
d.rectangle(k(0, 232, W, 500), fill=(128, 107, 86))
for r in range(6):
    y = 232 + r * 45
    d.line(k(0, y, W, y), fill=(110, 91, 73), width=2 * S)
    for c in range(9):
        x = c * 120 + (60 if r % 2 else 0)
        d.line(k(x, y, x, y + 45), fill=(110, 91, 73), width=2 * S)
d.rectangle(k(0, 500, W, H), fill=(112, 93, 75))
for y in range(520, H, 34):
    d.line(k(0, y, W, y + 6), fill=(103, 85, 68), width=2 * S)
# a rack of wooden swords on the wall
d.rectangle(k(60, 330, 260, 340), fill=SOFT)
d.rectangle(k(60, 430, 260, 440), fill=SOFT)
for x in range(80, 250, 34):
    limb([(x, 300), (x + 8, 470)], 8, (88, 68, 52))
# shadows on the ground
d.ellipse(k(500, 610, 780, 650), fill=(86, 70, 56))
d.ellipse(k(250, 625, 540, 662), fill=(86, 70, 56))

# VOSS: a long coat, grey hair, the cane, one hand on the young man's shoulder
limb([(612, 480), (606, 628)], 34); limb([(666, 480), (674, 628)], 34)
limb([(606, 630), (588, 634)], 24); limb([(674, 630), (692, 634)], 24)
d.polygon(k(584, 258, 694, 258, 722, 560, 556, 560), fill=INK)
d.line(k(640, 280, 640, 556), fill=(62, 48, 39), width=3 * S)
d.polygon(k(590, 256, 688, 256, 664, 300, 640, 276, 616, 300), fill=SOFT)
limb([(694, 280), (738, 372), (752, 440)], 30)
limb([(754, 446), (768, 636)], 8, SOFT); limb([(742, 442), (768, 438)], 12, EYE)
limb([(590, 284), (520, 352), (462, 392)], 30)
d.ellipse(k(576, 118, 704, 250), fill=INK)
d.pieslice(k(572, 106, 708, 236), 186, 354, fill=(150, 136, 118))
for x in range(584, 700, 19):
    d.ellipse(k(x - 11, 150, x + 11, 176), fill=INK if (x // 19) % 2 else (150, 136, 118))
d.ellipse(k(606, 176, 618, 200), fill=EYE); d.ellipse(k(652, 176, 664, 200), fill=EYE)

# HIM at twenty: on one knee, the wooden sword upright before him, both hands on it, looking at us
limb([(400, 530), (322, 546), (318, 640)], 36); limb([(318, 640), (290, 646)], 24)
limb([(412, 530), (468, 566), (452, 640), (530, 648)], 36)
limb([(406, 410), (404, 530)], 74)
limb([(378, 412), (336, 470), (352, 520)], 27); limb([(436, 412), (398, 486), (356, 534)], 27)
limb([(352, 640), (354, 330)], 13, (196, 168, 128)); d.rectangle(k(340, 496, 366, 505), fill=(120, 94, 68))
d.ellipse(k(338, 502, 372, 546), fill=INK)
d.ellipse(k(344, 266, 472, 396), fill=INK)
d.ellipse(k(374, 322, 386, 348), fill=EYE); d.ellipse(k(420, 322, 432, 348), fill=EYE)

im = im.resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(0.9))
a = np.asarray(im).astype(np.float32)
rng = np.random.default_rng(20)
yy, xx = np.mgrid[0:H, 0:W]
v = 1 - 0.5 * (((xx - W / 2) / (W * 0.62)) ** 2 + ((yy - H / 2) / (H * 0.62)) ** 2)
a *= np.clip(v, 0.35, 1)[..., None]
a += rng.normal(0, 4.5, (H, W, 1))
crease = np.exp(-((xx - 0.12 * yy - 700) / 1.6) ** 2)[..., None] * 34
a += crease                                                           # folded once, and flattened out again
im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
out = Image.new("RGB", (W + 44, H + 44), (214, 201, 178))              # the print's white border, yellowed
out.paste(im, (22, 22))
p = os.path.join(ROOT, "Assets", "Resources", "Story", "Memories", "student.png")
out.save(p, optimize=True)
print(p, out.size)
