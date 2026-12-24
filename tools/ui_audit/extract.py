#!/usr/bin/env python3
"""Inputs for the training-ground layout check: the two faces' metrics (fontTools) and every lesson's
title and steps, read from StoryTraining.cs and TrainingWeapons.cs. Usage: extract.py <repo> <out_dir>"""
import json, re, sys, os
from fontTools.ttLib import TTFont

repo, out = sys.argv[1], sys.argv[2]
fonts = {}
for key, name in (("display", "BebasNeue-Regular"), ("body", "BarlowCondensed-SemiBold")):
    f = TTFont(os.path.join(repo, "Assets/Resources/Fonts", name + ".ttf"))
    upm = f["head"].unitsPerEm
    cmap, hmtx, hhea = f.getBestCmap(), f["hmtx"], f["hhea"]
    adv = {str(cp): hmtx[g][0] / upm for cp, g in cmap.items() if cp < 0x2100}
    fonts[key] = {"adv": adv, "line": (hhea.ascent - hhea.descent + hhea.lineGap) / upm}

def close(s, i):                      # the index after the paren matching s[i] == '('
    d = 0
    for j in range(i, len(s)):
        d += s[j] == '('; d -= s[j] == ')'
        if d == 0: return j + 1
    return len(s)

lessons = []
for fn in ("Assets/Scripts/Level/StoryTraining.cs", "Assets/Scripts/Level/TrainingWeapons.cs"):
    src = open(os.path.join(repo, fn)).read()
    for m in re.finditer(r'new Lesson \{ title = "([^"]+)"(.*?)steps = new\[\] \{', src, re.S):
        title, head = m.group(1), m.group(2)
        start = m.end(); depth = 1; i = start
        while depth: depth += src[i] == '{'; depth -= src[i] == '}'; i += 1
        body = src[start:i - 1]
        reps = re.search(r'reps = (\d+)', head + src[i:i + 400].split('new Lesson')[0])
        thumbs = [(t.start(), close(body, t.end() - 1)) for t in re.finditer(r'Thumbs\(', body)]
        steps = []
        for s in re.finditer(r'S\(Gest\.(\w+), "([^"]*)"\)', body):
            g, say = s.group(1), s.group(2)
            near = "High" if g == "TapHigh" else "Low" if g == "TapLow" else "None"; far = "None"
            for a, b in thumbs:
                if a < s.start() < b:
                    near, far = re.search(r'Pad\.(\w+), Pad\.(\w+)\)$', body[a:b]).groups()
            steps.append({"g": g, "say": say, "near": near, "far": far})
        lessons.append({"title": title, "reps": int(reps.group(1)) if reps else 1, "steps": steps})
# the lessons in the story's own fights (StoryLessons.cs)
live = []
src = open(os.path.join(repo, "Assets/Scripts/Level/StoryLessons.cs")).read()
src = src[src.index("void BuildLives()"):src.index("bool OnScreen(")]
heads = [(m.start(), m.group(1), m.group(2), m.group(3)) for m in re.finditer(r'L\(\d+, "(\w+)", "([^"]+)", "([^"]+)"', src)] + \
        [(m.start(), m.group(1), m.group(2), m.group(3)) for m in re.finditer(r'id = "(\w+)", title = "([^"]+)", why = "([^"]+)"', src)]
heads.sort()
for i, (at, lid, title, why) in enumerate(heads):
    body = src[at:heads[i + 1][0] if i + 1 < len(heads) else len(src)]
    steps = []
    for m in re.finditer(r'(?:Teach|new LiveStep)\(Gest\.(\w+), "([^"]*)"|Both\(Pad\.(\w+), Pad\.(\w+), "([^"]*)"', body):
        if m.group(1):
            g, say = m.group(1), m.group(2)
            steps.append({"g": g, "say": say, "near": "High" if g == "TapHigh" else "Low" if g == "TapLow" else "None", "far": "None", "look": "look = true" in body})
        else: steps.append({"g": "TapHigh", "say": m.group(5), "near": m.group(3), "far": m.group(4), "look": False})
    live.append({"id": lid, "title": title, "why": why, "steps": steps})
print(f"{len(live)} live lessons, {sum(len(l['steps']) for l in live)} steps")
json.dump({"fonts": fonts, "lessons": lessons, "live": live}, open(os.path.join(out, "inputs.json"), "w"))
print(f"{len(lessons)} lessons, {sum(len(l['steps']) for l in lessons)} steps")
