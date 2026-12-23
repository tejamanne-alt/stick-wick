"""THE WHOLE STORY without Unity: a Pillow mock of the recap's screens (Assets/Scripts/Level/StoryRecap.cs), read from
the recap itself (its cards, words, timings) and laid out with the same numbers as its IMGUI code, in the game's fonts.
Unity's own text measuring isn't here: line breaks and heights are Pillow's, close to Unity's, not the same.

    python3 tools/ui_audit/recap_preview.py

Writes docs/previews/recap_cards.png (every card's picture with its title and length, and the WHO'S WHO portraits),
recap_layout.png (the title, WHO'S WHO, three cards and WHY IT HAPPENED at a phone's 20:9 and 16:9 and a tablet's
4:3) and recap_all_43.png (every card at 4:3, the tightest), and prints any card whose words don't fit its column."""
import os
import re
import sys

from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "audio"))
CS = os.path.join(ROOT, "Assets", "Scripts", "Level", "StoryRecap.cs")
RES = os.path.join(ROOT, "Assets", "Resources")
FONTS = os.path.join(RES, "Fonts")
OUT = os.path.join(ROOT, "docs", "previews")
K = 1.5                                   # mock pixels per GUI unit
BG = (3, 3, 4)
RED = (204, 15, 18)
OFF = (148, 204, 255)
BOSS = (255, 97, 56)
YOU = (255, 89, 84)
THREADS = {"BOOK": ("THE BOOK", (237, 227, 199)), "V": ("V.", (255, 107, 64)), "PROMISE": ("THE PROMISE", (255, 204, 102)),
           "RIBBON": ("THE RIBBON", (224, 26, 26)), "WALKIE": ("THE WALKIE", (148, 204, 255)), "SILAS": ("SILAS", (189, 163, 242)),
           "HARROW": ("HARROW", (140, 219, 189))}
ORDER = ["BOOK", "V", "PROMISE", "RIBBON", "WALKIE", "SILAS", "HARROW"]
ACTS = ["WHO HE WAS", "ONE NIGHT", "THE WAY HOME"]
NUM = ["I", "II", "III"]


# ---------------------------------------------------------------- the recap's own data

def parse():
    src = open(CS, encoding="utf-8").read()
    lit = re.compile(r'"((?:[^"\\]|\\.)*)"')

    def unesc(s):
        return s.replace('\\"', '"').replace("\\u2014", "—").replace("\\u00BA", "º")

    def block(head):
        i = src.index(head)
        return src[i:src.index("};", i)]

    def call(chunk, name):
        m = re.search(r"\b" + name + r"\(", chunk)
        if not m:
            return []
        i, depth, out = m.end(), 1, []
        while depth:
            if chunk[i] == '"':
                lm = lit.match(chunk, i)
                out.append(unesc(lm.group(1)))
                i = lm.end()
                continue
            depth += {"(": 1, ")": -1}.get(chunk[i], 0)
            i += 1
        return out

    cards = []
    for c in re.split(r"\bCard\(", block("static readonly RecapCard[] Recap ="))[1:]:
        head = lit.findall(c)
        nums = re.findall(r"(-?\d+(?:\.\d+)?)f", c.split("N(", 1)[0])
        lm = re.search(r"learned: L\(([^)]*)\)", c)
        cm = re.search(r"chapter: (\d+)", c)
        fm = re.search(r'fin: "([^"]*)"', c)
        cards.append(dict(act=int(c.split(",", 1)[0]), when=unesc(head[0]), axis=unesc(head[1]), title=unesc(head[2]), still=head[3],
                          focus=(float(nums[0]), float(nums[1])), narr=call(c, "N"), quotes=call(c, "Q"), threads=call(c, "T"),
                          learned=[int(x) for x in lm.group(1).split(",")] if lm else [], chapter=int(cm.group(1)) if cm else 0,
                          fin=fm.group(1) if fm else None))
    cast = re.findall(r'\{ "(\w+)", "((?:[^"\\]|\\.)*)", "((?:[^"\\]|\\.)*)" \}', block("static readonly string[,] Cast ="))
    chain = [unesc(s) for s in lit.findall(block("static readonly string[] Chain ="))]
    return cards, [(a, unesc(b), unesc(c)) for a, b, c in cast], chain


CARDS, CAST, CHAIN = parse()
import make_score  # noqa: E402
TIMES = make_score.recap_timeline(CS)


# ---------------------------------------------------------------- drawing in GUI units

_fonts = {}


def font(name, size):
    key = (name, size)
    if key not in _fonts:
        _fonts[key] = ImageFont.truetype(os.path.join(FONTS, name), max(4, int(round(size * K))))
    return _fonts[key]


def body(s):
    return font("BarlowCondensed-SemiBold.ttf", s)


def head(s):
    return font("BebasNeue-Regular.ttf", s)


def hand(s):
    return font("PermanentMarker-Regular.ttf", s)


def spaced(s):
    return " ".join(s)


class G:
    """A GUI canvas: w x h GUI units, drawn at K pixels each."""

    def __init__(self, w, h, safe=(0, 0, 0, 0)):
        self.w, self.h = w, h
        self.l, self.r, self.t, self.b = safe
        self.im = Image.new("RGBA", (int(w * K), int(h * K)), BG + (255,))
        self.d = ImageDraw.Draw(self.im)

    def fill(self, x, y, w, h, col, a=1.0):
        if w <= 0 or h <= 0:
            return
        ov = Image.new("RGBA", (max(1, int(w * K)), max(1, int(h * K))), tuple(col[:3]) + (int(255 * a),))
        self.im.alpha_composite(ov, (int(x * K), int(y * K)))

    def layer(self, box, draw):
        """Draw onto a clear layer over `box` (pixels) and composite it, so a colour's alpha blends as in the game
        (ImageDraw straight onto an RGBA image writes the alpha into the pixel instead: every faded text came out
        fully opaque)."""
        l, t, r, b = (int(v) for v in box)
        l, t = max(0, l), max(0, t)
        r, b = min(self.im.width, r), min(self.im.height, b)
        if r <= l or b <= t:
            return
        lay = Image.new("RGBA", (r - l, b - t), (0, 0, 0, 0))
        draw(ImageDraw.Draw(lay), l, t)
        self.im.alpha_composite(lay, (l, t))

    def text(self, x, y, s, f, col, a=1.0, anchor="la", shadow=True):
        if a <= 0 or not s:
            return
        px, py = x * K, y * K
        bl, bt, br, bb = self.d.textbbox((px, py), s, font=f, anchor=anchor)
        pad = 2 * K + 2

        def draw(d, ox, oy):
            if shadow:
                d.text((px + 1.5 * K - ox, py + 1.5 * K - oy), s, font=f, fill=(0, 0, 0, int(165 * a)), anchor=anchor)
            d.text((px - ox, py - oy), s, font=f, fill=tuple(col[:3]) + (int(255 * a),), anchor=anchor)
        self.layer((bl - pad, bt - pad, br + pad, bb + pad), draw)

    def ring(self, x0, y0, x1, y1, col, a, width):
        self.layer((x0 * K - 2, y0 * K - 2, x1 * K + 2, y1 * K + 2),
                   lambda d, ox, oy: d.ellipse((x0 * K - ox, y0 * K - oy, x1 * K - ox, y1 * K - oy), outline=tuple(col[:3]) + (int(255 * a),), width=width))

    def tw(self, s, f):
        return self.d.textlength(s, font=f) / K


def wrap(g, s, f, width):
    lines, cur = [], ""
    for wd in s.split(" "):
        t = (cur + " " + wd).strip()
        if g.tw(t, f) <= width or not cur:
            cur = t
        else:
            lines.append(cur)
            cur = wd
    if cur:
        lines.append(cur)
    return lines


def line_h(f):
    a, d = f.getmetrics()
    return (a + d) / K


def text_h(g, s, f, width):
    return len(wrap(g, s, f, width)) * line_h(f)


def para(g, x, y, s, f, width, col, a=1.0):
    lh = line_h(f)
    for i, ln in enumerate(wrap(g, s, f, width)):
        g.text(x, y + i * lh, ln, f, col, a)
    return len(wrap(g, s, f, width)) * lh


# ---------------------------------------------------------------- the pictures

def still(c):
    p = c["still"]
    if p.startswith("@"):
        return drawn(p)
    return Image.open(os.path.join(RES, p + ".png")).convert("RGB")


BASE = {"@open": (13, 13, 14), "@phone": (51, 51, 54)}


def contain(img, w, h, what):
    """A drawn card fitted whole inside w x h on its own ground (StoryRecap.RcPicture)."""
    s = min(w / 16, h / 9) * 1.03
    dw, dh = 16 * s, 9 * s
    out = Image.new("RGB", (int(w * K), int(h * K)), BASE.get(what, (20, 20, 23)))
    out.paste(img.resize((int(dw * K), int(dh * K)), Image.LANCZOS), (int((w - dw) / 2 * K), int((h - dh) / 2 * K)))
    return out


def drawn(what, W=960, H=540):
    """The cards drawn in code, roughly as StoryRecap.RecapDrawn draws them."""
    im = Image.new("RGB", (W, H), (20, 20, 23))
    d = ImageDraw.Draw(im)
    hf = lambda s: ImageFont.truetype(os.path.join(FONTS, "PermanentMarker-Regular.ttf"), s)
    cf = lambda s: ImageFont.truetype(os.path.join(FONTS, "BarlowCondensed-SemiBold.ttf"), s)
    bf = lambda s: ImageFont.truetype(os.path.join(FONTS, "BebasNeue-Regular.ttf"), s)
    if what == "@book":
        x0, y0, x1, y1 = W * 0.12, H * 0.1, W * 0.88, H * 0.9
        d.rectangle((x0 - 8, y0 - 6, x1 + 8, y1 + 6), fill=(5, 5, 6))
        d.rectangle((x0, y0, x1, y1), fill=(214, 212, 201))
        d.line(((x0 + x1) / 2, y0, (x0 + x1) / 2, y1), fill=(130, 130, 125), width=2)
        rows = ["K. ADLER  ·  40  ·  V.", "R. MOSS  ·  25  ·  V.", "T. VANCE  ·  30  ·  V.", "S. ORLOV  ·  50  ·  V.", "P. KANE  ·  35  ·  V.", "M. HOLT  ·  20  ·  V."]
        rows2 = ["D. GRAY  ·  45  ·  V.", "L. FINCH  ·  60  ·  V.", "A. STROM  ·  30  ·  V.", "J. LOWE  ·  40  ·  V.", "E. NASH  ·  25  ·  V."]
        ph = y1 - y0
        for i, r in enumerate(rows):
            d.text((x0 + 18, y0 + ph * (0.08 + i * 0.14)), r, font=hf(int(ph * 0.05)), fill=(25, 25, 30))
        for i, r in enumerate(rows2):
            d.text(((x0 + x1) / 2 + 18, y0 + ph * (0.08 + i * 0.14)), r, font=hf(int(ph * 0.05)), fill=(25, 25, 30))
        d.text(((x0 + x1) / 2 + 18, y0 + ph * 0.78), "41 — I'M OUT.", font=hf(int(ph * 0.05)), fill=(158, 13, 15))
    elif what == "@box":
        for i in range(5):
            for j in range(4):
                x, y = W * (0.06 + i * 0.18), H * (0.08 + j * 0.22)
                d.rectangle((x, y, x + W * 0.16, y + H * 0.19), fill=(77, 77, 79))
                it = i == 2 and j == 1
                d.text((x + W * 0.08, y + H * 0.06), str(415 + i + j * 5 - 5), font=cf(int(H * 0.06)), fill=(255, 255, 255) if it else (153, 153, 153), anchor="mm")
                if it:
                    d.rectangle((x, y + H * 0.19 - 3, x + W * 0.16, y + H * 0.19), fill=RED)
    elif what == "@card":
        d.rectangle((W * 0.2, H * 0.3, W * 0.56, H * 0.66), fill=(237, 237, 232))
        d.text((W * 0.38, H * 0.42), "DET. J. HARROW", font=cf(int(H * 0.05)), fill=(13, 13, 15), anchor="mm")
        d.text((W * 0.38, H * 0.52), spaced("ORGANISED CRIME"), font=cf(int(H * 0.029)), fill=(13, 13, 15), anchor="mm")
        d.rectangle((W * 0.59, H * 0.2, W * 0.93, H * 0.76), fill=(219, 217, 204))
        d.multiline_text((W * 0.61, H * 0.23), "He came again.\nSays you'd be safe\nif you talk.\nCall him?\n        — E.", font=hf(int(H * 0.045)), fill=(25, 25, 33), spacing=6)
    elif what == "@note":
        kh = H * 0.82
        kw = kh * 256 / 384
        kx, ky = W * 0.2, (H - kh) / 2
        d.rounded_rectangle((kx + kw * 0.12, ky + kh * 0.3, kx + kw * 0.88, ky + kh * 0.95), 18, fill=(60, 58, 55))
        d.ellipse((kx + kw * 0.35, ky, kx + kw * 0.65, ky + kh * 0.2), outline=(200, 200, 195), width=10)
        d.rectangle((kx + kw * 0.47, ky + kh * 0.18, kx + kw * 0.53, ky + kh * 0.34), fill=(200, 200, 195))
        d.text((kx + kw / 2, ky + kh * 0.74), spaced("MERIDIAN TRUST"), font=cf(int(kh * 0.04)), fill=(209, 209, 204), anchor="mm")
        d.text((kx + kw / 2, ky + kh * 0.85), "Nº 417", font=bf(int(kh * 0.075)), fill=(219, 219, 214), anchor="mm")
        nh = H * 0.56
        nw = nh * 1.55
        nx, ny = W * 0.5, (H - nh) / 2
        d.rectangle((nx, ny, nx + nw, ny + nh), fill=(214, 212, 204))
        d.multiline_text((nx + nw * 0.08, ny + nh * 0.08), "Only his hand opens 417.\nKeep him alive till nine.\nGet the book.\nThen finish him.\n\n                    — V.",
                         font=hf(int(nh * 0.08)), fill=(25, 25, 30), spacing=3)
    elif what == "@open":
        d.rectangle((0, 0, W, H), fill=(13, 13, 14))
        bx = (W * 0.22, H * 0.08, W * 0.92, H * 0.92)
        d.rectangle(bx, fill=(51, 51, 54))
        ix0, iy0, ix1, iy1 = bx[0] + (bx[2] - bx[0]) * 0.03, bx[1] + (bx[3] - bx[1]) * 0.05, bx[2] - (bx[2] - bx[0]) * 0.03, bx[3] - (bx[3] - bx[1]) * 0.05
        d.rectangle((ix0, iy0, ix1, iy1), fill=(26, 26, 28))
        iw, ih = ix1 - ix0, iy1 - iy0
        d.rectangle((ix0 + iw * 0.06, iy0 + ih * 0.12, ix0 + iw * 0.36, iy0 + ih * 0.88), fill=(8, 8, 9))
        d.rectangle((ix0 + iw * 0.36 - 4, iy0 + ih * 0.13, ix0 + iw * 0.36 - 1, iy0 + ih * 0.87), fill=(178, 176, 166))
        for i in range(2):
            px, py = ix0 + iw * (0.42 + i * 0.12), iy0 + ih * (0.1 + i * 0.04)
            d.rectangle((px, py, px + iw * 0.2, py + ih * 0.42), fill=(82, 82, 87), outline=(66, 66, 71), width=3)
            d.ellipse((px + iw * 0.06, py + ih * 0.09, px + iw * 0.14, py + ih * 0.17), fill=(190, 190, 184))
            d.text((px + iw * 0.1, py + ih * 0.32), spaced("PASSPORT"), font=cf(int(ih * 0.035)), fill=(204, 204, 199), anchor="mm")
        d.rectangle((ix0 + iw * 0.559, iy0 + ih * 0.552, ix0 + iw * 0.94, iy0 + ih * 0.942), fill=(173, 171, 158))
        d.text((ix0 + iw * 0.92, iy0 + ih * 0.58), "14 ALDER LANE", font=cf(int(ih * 0.035)), fill=(38, 38, 41), anchor="rm")
        d.rectangle((ix0 + iw * 0.45, iy0 + ih * 0.6, ix0 + iw * 0.79, iy0 + ih * 0.9), fill=(219, 217, 204))
        d.text((ix0 + iw * 0.5, iy0 + ih * 0.76), "to my lawyer", font=hf(int(ih * 0.06)), fill=(25, 25, 33))
        rs = ih * 0.17
        d.ellipse((ix0 + iw * 0.84, iy0 + ih * 0.2, ix0 + iw * 0.84 + rs, iy0 + ih * 0.2 + rs), outline=(242, 235, 209), width=6)
    elif what == "@phone":
        d.rectangle((0, 0, W, H), fill=(51, 51, 54))
        for i in range(1, 8):
            d.line((W * i / 8, 0, W * i / 8, H), fill=(31, 31, 33), width=2)
        for j in range(1, 5):
            d.line((0, H * j / 5, W, H * j / 5), fill=(31, 31, 33), width=2)
        ph, pw = H * 0.7, H * 0.35
        p = Image.new("RGBA", (int(pw), int(ph)), (8, 8, 9, 255))
        pd = ImageDraw.Draw(p)
        pd.rectangle((pw * 0.06, ph * 0.05, pw * 0.94, ph * 0.95), fill=(23, 26, 28))
        pd.ellipse((pw * 0.28, ph * 0.18, pw * 0.72, ph * 0.4), outline=(140, 140, 140), width=3)
        pd.text((pw / 2, ph * 0.29), "V.", font=bf(int(ph * 0.12)), fill=(255, 255, 255), anchor="mm")
        pd.text((pw / 2, ph * 0.52), spaced("CALL CONNECTED"), font=cf(int(ph * 0.04)), fill=(180, 180, 180), anchor="mm")
        p = p.rotate(14, expand=True, resample=Image.BICUBIC)
        im.paste(p, (int(W / 2 - p.width / 2), int(H / 2 - p.height / 2)), p)
    return im


def cover(img, w, h, focus, z=1.06):
    """The picture cover-cropped into w x h round its subject (StoryRecap.RcPicture, halfway through its push-in)."""
    s = max(w / 16, h / 9) * z
    iw, ih = 16 * s, 9 * s
    f = (0.5 + (focus[0] - 0.5) * 0.5, 0.5 + (focus[1] - 0.5) * 0.5)
    x = min(0, max(w - iw, w / 2 - f[0] * iw))
    y = min(0, max(h - ih, h / 2 - f[1] * ih))
    big = img.resize((max(1, int(iw * K)), max(1, int(ih * K))), Image.LANCZOS)
    return big.crop((int(-x * K), int(-y * K), int(-x * K + w * K), int(-y * K + h * K)))


def grad_h(w, h):
    g = Image.new("L", (int(w * K), 1))
    for i in range(g.width):
        u = i / max(1, g.width - 1)
        g.putpixel((i, 0), int(255 * (1 - (3 * u * u - 2 * u * u * u))))
    return g.resize((int(w * K), max(1, int(h * K))))


def grad_v(w, h, up=False):
    g = Image.new("L", (1, max(1, int(h * K))))
    for i in range(g.height):
        u = i / max(1, g.height - 1)
        a = 3 * u * u - 2 * u * u * u
        g.putpixel((0, i), int(255 * ((1 - a) if up else a)))
    return g.resize((max(1, int(w * K)), max(1, int(h * K))))


# ---------------------------------------------------------------- the screens

BAND = 86


def card_x(i, x0, x1):
    n = len(CARDS)
    cell = (x1 - x0 - 44) / n
    return x0 + CARDS[i]["act"] * 22 + (i + 0.5) * cell


def foot(c):
    if c["fin"]:
        return "FINISHER  ·  " + c["fin"]
    if not c["learned"]:
        return None
    L = c["learned"]
    s = "HE LEARNED THIS IN CHAPTER " if len(L) == 1 else "HE LEARNED THIS IN CHAPTERS "
    return s + "".join((("" if k == 0 else (" AND " if k == len(L) - 1 else ", ")) + str(ch)) for k, ch in enumerate(L))


def chip_w(g, th):
    return 30 + g.tw(THREADS[th][0], body(12))


def chip_rows(g, c, tw):
    rows, x = (1 if c["threads"] else 0), 0
    for th in c["threads"]:
        cw = chip_w(g, th)
        if x > 0 and x + cw > tw:
            rows, x = rows + 1, 0
        x += cw + 6
    return rows


def fit(g, c, tw, avail):
    chips = chip_rows(g, c, tw) * 28
    fixed = 24 + 46 + 13 + 6 + 2 + chips + (26 if foot(c) else 4)
    for s in range(21, 15, -1):
        hh = fixed
        for n in c["narr"]:
            hh += text_h(g, n, body(s), tw) + 5
        for q in c["quotes"]:
            hh += 18 + text_h(g, "“" + q.split("|", 1)[1] + "”", body(s - 1), tw - 14) + 8
        if hh <= avail:
            return s, chips, hh
    return 15, chips, hh


def top(g, label):
    g.fill(16, 10, 56, 42, (255, 255, 255), 0.18)                                      # the HUD's pause button
    g.fill(16 + 28 - 9, 21, 6, 20, (255, 255, 255), 0.9)
    g.fill(16 + 28 + 3, 21, 6, 20, (255, 255, 255), 0.9)
    if label:
        g.text(max(88, g.l + 84), g.t + 14 + 4, label, body(14), (255, 255, 255), 0.6)
    x = g.w - g.r - 20 - 138
    g.fill(x, g.t + 12, 138, 40, (0, 0, 0), 0.55)
    g.fill(x, g.t + 12, 138, 1, (255, 255, 255), 0.4)
    g.fill(x, g.t + 12 + 39, 138, 1, (255, 255, 255), 0.4)
    g.text(x + 69, g.t + 32, spaced("SKIP"), head(18), (255, 255, 255), 0.9, anchor="mm", shadow=False)


def band(g, cur):
    n = len(CARDS)
    x0, x1, ty = g.l + 36, g.w - g.r - 36, g.h - g.b - BAND
    line_y = ty + 62
    cur_act = CARDS[cur]["act"] if 0 <= cur < n else -1
    cell = (x1 - x0 - 44) / n
    for act in range(3):
        idx = [i for i in range(n) if CARDS[i]["act"] == act]
        ax0, ax1 = card_x(idx[0], x0, x1) - cell / 2, card_x(idx[-1], x0, x1) + cell / 2
        on = act == cur_act
        g.fill(ax0, line_y, ax1 - ax0, 2, (255, 255, 255), 0.5 if on else 0.25)
        label = spaced(NUM[act] + "  ·  " + ACTS[act])
        if g.tw(label, body(12)) > ax1 - ax0 + 10:
            label = spaced(NUM[act])
        g.text((ax0 + ax1) / 2, ty + 11, label, body(12), (255, 255, 255), 0.9 if on else 0.4, anchor="mm")
    for k, th in enumerate(ORDER):
        idx = [i for i in range(n) if th in CARDS[i]["threads"]]
        if not idx or cur < idx[0]:
            continue
        ly = ty + 24 + k * 5
        last = min(idx[-1], cur)
        xa, xb = card_x(idx[0], x0, x1), card_x(last, x0, x1)
        col = THREADS[th][1]
        g.fill(xa, ly, max(2, xb - xa), 2, col, 0.7)
        for i in idx:
            if i <= cur:
                g.fill(card_x(i, x0, x1) - 2, ly - 1, 4, 4, col, 0.95)
    edge = -1e9
    shown = next((j for j in range(cur, -1, -1) if CARDS[j]["axis"]), -1) if 0 <= cur < n else -1
    cur_l, cur_r = 1e9, -1e9
    if 0 <= cur < n:
        cw = CARDS[cur]["axis"] or next((CARDS[j]["axis"] for j in range(cur, -1, -1) if CARDS[j]["axis"]), "")
        clw = g.tw(cw, body(11))
        cur_l = min(max(card_x(cur, x0, x1) - clw / 2, g.l + 6), g.w - g.r - clw - 6) - 8
        cur_r = cur_l + clw + 16
    for i in range(n):
        x = card_x(i, x0, x1)
        s = 11 if i == cur else 6
        g.fill(x - s / 2, line_y + 1 - s / 2, s, s, RED if i == cur else (255, 255, 255), 1.0 if i == cur else (0.75 if i < cur else 0.3))
        ax = CARDS[i]["axis"]
        if not ax or i == cur or i == shown:
            continue
        lw = g.tw(ax, body(11))
        if x - 3 < edge + 6 or x - 3 + lw > x1 + 30 or (x - 3 < cur_r and x - 3 + lw > cur_l):
            continue
        g.text(x - 3, line_y + 8, ax, body(11), (255, 255, 255), 0.42)
        edge = x - 3 + lw
    if 0 <= cur < n:
        c = CARDS[cur]
        when = c["axis"] or next((CARDS[j]["axis"] for j in range(cur, -1, -1) if CARDS[j]["axis"]), "")
        lw = g.tw(when, body(11))
        lx = min(max(card_x(cur, x0, x1) - lw / 2, g.l + 6), g.w - g.r - lw - 6)
        g.fill(lx - 4, line_y + 7, lw + 8, 16, BG, 0.95)
        g.text(lx, line_y + 8, when, body(11), (255, 140, 128), 1.0)
        for ch in c["learned"]:
            tgt = next((j for j in range(n) if CARDS[j]["chapter"] == ch), None)
            if tgt is None:
                continue
            xa, xb, yb, top_ = card_x(cur, x0, x1), card_x(tgt, x0, x1), line_y - 2, ty + 21
            dots = max(6, int(abs(xb - xa) / 5))
            for dd in range(dots + 1):
                u = dd / dots
                g.fill(xa + (xb - xa) * u - 1, yb - (yb - top_) * 4 * u * (1 - u) - 1, 2, 2, (255, 140, 128), 0.85)
            g.ring(xb - 8, yb - 6, xb + 8, yb + 10, (255, 140, 128), 0.86, int(2 * K))


def card_screen(g, i):
    c = CARDS[i]
    x0 = g.l + 30
    tw = min(470, max(300, g.w * 0.4))
    ix = x0 + tw * (0.9 if g.w < 820 else 0.75)
    iw, ih = g.w - ix, g.h - g.b - BAND
    pic = contain(still(c), iw, ih, c["still"]) if c["still"].startswith("@") else cover(still(c), iw, ih, c["focus"])
    g.im.paste(pic, (int(ix * K), 0))
    gw = min(240, max(90, iw * 0.32))
    shade = Image.new("RGBA", (int(gw * K), int(ih * K)), BG + (255,))
    shade.putalpha(grad_h(gw, ih))
    g.im.alpha_composite(shade, (int((ix - 1) * K), 0))
    sb = Image.new("RGBA", (int(iw * K), int(71 * K)), BG + (217,))
    sb.putalpha(grad_v(iw, 71).point(lambda v: int(v * 0.85)))
    g.im.alpha_composite(sb, (int(ix * K), int((ih - 70) * K)))
    st = Image.new("RGBA", (int(iw * K), int(60 * K)), BG + (153,))
    st.putalpha(grad_v(iw, 60, up=True).point(lambda v: int(v * 0.6)))
    g.im.alpha_composite(st, (int(ix * K), 0))
    # the words
    y0 = g.t + 58
    avail = g.h - g.b - BAND - 8 - y0
    size, chips, need = fit(g, c, tw, avail)
    y = y0
    g.text(x0, y + 3, spaced(c["when"]), body(15), (242, 54, 56))
    y += 24
    ts = 40
    if g.tw(c["title"], head(40)) > tw:
        ts = max(26, int(40 * tw / g.tw(c["title"], head(40))))
    g.text(x0, y, c["title"], head(ts), (255, 255, 255))
    y += 46
    g.fill(x0, y, 80, 3, RED)
    y += 13
    for n in c["narr"]:
        y += para(g, x0, y, n, body(size), tw, (255, 255, 255), 0.92) + 5
    y += 6
    for q in c["quotes"]:
        who, line = q.split("|", 1)
        col = YOU if who.startswith(("YOU", "HIS")) else OFF if who.startswith(("HER", "MAYA")) else BOSS
        qh = text_h(g, "“" + line + "”", body(size - 1), tw - 14)
        g.fill(x0, y + 3, 3, 18 + qh, col)
        g.text(x0 + 12, y + 2, spaced(who), body(13), col)
        para(g, x0 + 12, y + 18, "“" + line + "”", body(size - 1), tw - 14, (255, 255, 255))
        y += 18 + qh + 8
    ft = foot(c)
    yb = y + 2
    if ft:
        g.fill(x0, yb + 8, 6, 6, (255, 255, 255) if c["fin"] else RED)
        g.text(x0 + 14, yb + 4, spaced(ft), body(13), (255, 255, 255), 0.75)
    x, yc = x0, yb + (26 if ft else 4)
    first = {th: next(j for j in range(len(CARDS)) if th in CARDS[j]["threads"]) for th in ORDER if any(th in cc["threads"] for cc in CARDS)}
    for th in c["threads"]:
        cw = chip_w(g, th)
        if x > x0 and x + cw > x0 + tw:
            x, yc = x0, yc + 28
        name, col = THREADS[th]
        fresh = first.get(th) == i
        g.fill(x, yc, cw, 24, col, 0.4 if fresh else 0.16)
        g.fill(x, yc, 3, 24, col)
        g.fill(x + 9, yc + 6, 10, 12, col)
        g.text(x + 25, yc + 5, name, body(12), (255, 255, 255), 0.92)
        x += cw + 6
    over = need - avail
    band(g, i)
    top(g, spaced("THE WHOLE STORY") + "     " + spaced(NUM[c["act"]] + "  ·  " + ACTS[c["act"]]))
    return size, over


def cast_screen(g):
    x0, x1 = g.l + 30, g.w - g.r - 30
    topy, bottom = g.t + 56, g.h - g.b - BAND - 10
    g.text(x0, topy - 6, spaced("WHO'S WHO"), head(34), (255, 255, 255))
    g.fill(x0, topy + 34, 70, 3, RED)
    cols, gap = 5, 12
    cw = (x1 - x0 - gap * (cols - 1)) / cols
    text_h_ = max(text_h(g, line, body(14), cw) for _, _, line in CAST) + 28
    grid = topy + 48
    ph = min(cw * 1.2, (bottom - grid - 2 * text_h_ - gap) / 2)
    for i, (key, name, line) in enumerate(CAST):
        c, r = i % cols, i // cols
        x, y = x0 + c * (cw + gap), grid + r * (ph + text_h_ + gap)
        p = Image.open(os.path.join(RES, "Story", "Recap", f"cast_{key}.png")).convert("RGB")
        ta, ca = p.width / p.height, cw / ph
        if ca >= ta:
            hu = ta / ca
            top_ = min(max(0.36 - hu / 2, 0), 1 - hu)
            box = (0, int(p.height * top_), p.width, int(p.height * (top_ + hu)))
        else:
            wu = ca / ta
            box = (int(p.width * (1 - wu) / 2), 0, int(p.width * (1 + wu) / 2), p.height)
        g.im.paste(p.crop(box).resize((int(cw * K), int(ph * K))), (int(x * K), int(y * K)))
        ns = 20
        if g.tw(name, head(20)) > cw:
            ns = max(14, int(20 * cw / g.tw(name, head(20))))
        g.text(x, y + ph + 4, name, head(ns), (255, 255, 255))
        para(g, x, y + ph + 26, line, body(14), cw, (255, 255, 255), 0.78)
    band(g, -1)
    top(g, spaced("THE WHOLE STORY") + "     " + spaced("WHO'S WHO"))


def chain_size(g, tw, th):
    """The size (14 down to 11) at which every link's words fit its box, wrapped (StoryRecap.RcChainSize)."""
    for s in range(14, 11, -1):
        if all(len(wrap(g, c, body(s), tw)) * line_h(body(s)) <= th for c in CHAIN):
            return s
    return 11


def chain_screen(g):
    x0, x1 = g.l + 30, g.w - g.r - 30
    topy = g.t + 58
    g.text(g.w / 2, topy + 18, spaced("WHY IT HAPPENED"), head(40), (255, 255, 255), anchor="mm")
    g.fill(g.w / 2 - 80, topy + 40, 160, 3, RED)
    n = len(CHAIN)
    per = 6 if g.w >= 1050 else 5 if g.w >= 850 else 4
    rows = (n + per - 1) // per
    gap, bh = 30, 56
    bw = (x1 - x0 - gap * (per - 1)) / per
    avail = g.h - g.b - BAND - 10 - (topy + 56)
    rg = min(46, max(22, (avail - rows * bh) / max(1, rows - 1)))
    gt = topy + 56 + max(0, (avail - rows * bh - (rows - 1) * rg) * 0.4)
    fs = chain_size(g, bw - 12, bh - 8)
    for i, s in enumerate(CHAIN):
        row, col = i // per, i % per
        if row % 2:
            col = per - 1 - col
        x, y = x0 + col * (bw + gap), gt + row * (bh + rg)
        g.fill(x, y, bw, bh, RED if i == n - 1 else (255, 255, 255), 1.0 if i == n - 1 else 0.09)
        g.fill(x, y, 3, bh, RED)
        lines = wrap(g, s, body(fs), bw - 12)
        for k, ln in enumerate(lines):
            g.text(x + bw / 2 + 2, y + bh / 2 + (k - (len(lines) - 1) / 2) * line_h(body(fs)), ln, body(fs), (255, 255, 255), anchor="mm")
        if i < n - 1:
            if (i + 1) // per == row:
                right = row % 2 == 0
                ax = x + bw + 5 if right else x - gap + 5
                g.fill(ax, y + bh / 2 - 1, gap - 10, 2, (255, 255, 255), 0.6)
            else:
                g.fill(x + bw / 2 - 1, y + bh + 4, 2, rg - 8, (255, 255, 255), 0.6)
    band(g, len(CARDS))
    top(g, spaced("THE WHOLE STORY") + "     " + spaced("WHY IT HAPPENED"))


def title_screen(g):
    cy = g.t + (g.h - g.t - g.b) * 0.38
    g.text(g.w / 2, cy - 57, spaced("STICK WICK"), body(16), (255, 255, 255), 0.5, anchor="mm")
    s = 72
    if g.tw(spaced("THE WHOLE STORY"), head(72)) > g.w - 60:
        s = int(72 * (g.w - 60) / g.tw(spaced("THE WHOLE STORY"), head(72)))
    g.text(g.w / 2, cy + 1, spaced("THE WHOLE STORY"), head(s), (255, 255, 255), anchor="mm")
    g.fill(g.w / 2 - 130, cy + 46, 260, 3, RED)
    g.text(g.w / 2, cy + 64 + 12, "Everything that happened, in the order it happened.", body(22), (255, 255, 255), 0.85, anchor="mm")
    g.text(g.w / 2, cy + 121, spaced("I  ·  WHO HE WAS") + "        " + spaced("II  ·  ONE NIGHT") + "        " + spaced("III  ·  THE WAY HOME"),
           body(15), (255, 255, 255), 0.7, anchor="mm")
    g.text(g.w / 2, g.h - g.b - 48, spaced("TAP  ·  NEXT") + "      " + spaced("LEFT SIDE  ·  BACK") + "      " + spaced("TIMELINE  ·  JUMP"),
           body(13), (255, 255, 255), 0.45, anchor="mm")
    top(g, None)


# phones in landscape (the game's mobile boost: 720 / 1.35 = 533 GUI units tall), with a notch's inset on the left
SCREENS = {"20:9 phone": (533.3 * 20 / 9, 533.3, (30, 0, 0, 12)), "16:9 phone": (533.3 * 16 / 9, 533.3, (0, 0, 0, 0)),
           "4:3 tablet": (533.3 * 4 / 3, 533.3, (0, 0, 0, 0))}


def label(im, s):
    out = Image.new("RGB", (im.width, im.height + 34), (40, 40, 44))
    out.paste(im.convert("RGB"), (0, 34))
    ImageDraw.Draw(out).text((10, 6), s, font=ImageFont.truetype(os.path.join(FONTS, "BarlowCondensed-SemiBold.ttf"), 22), fill=(255, 220, 0))
    return out


def sheet(images, cols, cell_w):
    rows = (len(images) + cols - 1) // cols
    th = [int(im.height * cell_w / im.width) for im in images]
    rh = max(th)
    out = Image.new("RGB", (cols * cell_w + (cols - 1) * 8, rows * rh + (rows - 1) * 8), (22, 22, 24))
    for i, im in enumerate(images):
        out.paste(im.resize((cell_w, th[i]), Image.LANCZOS), ((i % cols) * (cell_w + 8), (i // cols) * (rh + 8)))
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    starts = TIMES["starts"] + [TIMES["chain"]]
    # every card's picture, with when and its title
    cells = []
    for i, c in enumerate(CARDS):
        im = still(c).resize((480, 270), Image.LANCZOS).convert("RGBA")
        d = ImageDraw.Draw(im)
        d.rectangle((0, 204, 480, 270), fill=(0, 0, 0, 200))
        d.text((10, 210), f"{i + 1:02d}  ·  {NUM[c['act']]}  ·  {c['when']}  ·  {starts[i + 1] - starts[i]:.1f} s", font=ImageFont.truetype(os.path.join(FONTS, "BarlowCondensed-SemiBold.ttf"), 17), fill=(242, 80, 80))
        d.text((10, 230), c["title"], font=ImageFont.truetype(os.path.join(FONTS, "BebasNeue-Regular.ttf"), 32), fill=(255, 255, 255))
        cells.append(im)
    for key, name, _ in CAST:
        p = Image.open(os.path.join(RES, "Story", "Recap", f"cast_{key}.png")).convert("RGBA")
        im = Image.new("RGBA", (480, 270), (22, 22, 24, 255))
        p = p.resize((int(270 * p.width / p.height), 270))
        im.paste(p, ((480 - p.width) // 2, 0))
        ImageDraw.Draw(im).text((10, 236), "WHO'S WHO  ·  " + name, font=ImageFont.truetype(os.path.join(FONTS, "BebasNeue-Regular.ttf"), 26), fill=(255, 255, 255))
        cells.append(im)
    sheet([c.convert("RGB") for c in cells], 5, 480).save(os.path.join(OUT, "recap_cards.png"), optimize=True)
    # moments at each screen
    shots = []
    for name, (w, h, safe) in SCREENS.items():
        for kind in ("title", "cast", 7, 12, 17, "chain"):
            g = G(w, h, safe)
            if kind == "title":
                title_screen(g)
            elif kind == "cast":
                cast_screen(g)
            elif kind == "chain":
                chain_screen(g)
            else:
                card_screen(g, kind)
            shots.append(label(g.im, f"{name}  ·  {kind if isinstance(kind, str) else CARDS[kind]['title']}"))
    sheet(shots, 3, 760).save(os.path.join(OUT, "recap_layout.png"), optimize=True)
    # every card at each screen: does it fit?
    worst = []
    for name, (w, h, safe) in SCREENS.items():
        imgs = []
        for i in range(len(CARDS)):
            g = G(w, h, safe)
            size, over = card_screen(g, i)
            if over > 0:
                worst.append((name, CARDS[i]["title"], round(over, 1)))
            imgs.append(label(g.im, f"{name}  ·  {i + 1:02d} {CARDS[i]['title']}  ·  body {size}"))
        if name.startswith("4:3"):
            sheet(imgs, 4, 520).save(os.path.join(OUT, "recap_all_43.png"), optimize=True)
    print("total", round(TIMES["total"], 1), "s")
    print("overflow:", worst or "none")


if __name__ == "__main__":
    main()
