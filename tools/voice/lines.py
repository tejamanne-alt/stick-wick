#!/usr/bin/env python3
"""Every line spoken in the story, read out of the C#, with who says it, in which mood, through what, and how long it is
on the screen: tools/voice/lines.json. A line is found by its key, which the game works out the same way
(StoryVoice.Key: FNV-1a of WHO|line). Usage: lines.py [--list]"""
import re, glob, json, os, sys
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
L = os.path.join(R, "Assets/Scripts")
STR = r'"((?:[^"\\]|\\.)*)"'
def un(s): return s.replace('\\"', '"').replace("\\n", " ")
def key(who, line):
    h = 0x811C9DC5
    for b in (who.upper() + "|" + line).encode("utf-8"): h = ((h ^ b) * 0x01000193) & 0xFFFFFFFF
    return f"{h:08x}"
src = {os.path.basename(f): open(f, encoding="utf-8").read() for f in glob.glob(L + "/**/*.cs", recursive=True)}
got = {}
def add(who, line, secs, at):
    k = key(who, line)
    e = got.setdefault(k, {"key": k, "who": who.upper(), "line": line, "secs": secs, "at": []})
    if e["who"] + e["line"] != who.upper() + line: sys.exit("two lines with one key: " + line)
    e["secs"] = min(e["secs"], secs); e["at"].append(at)
def table(name, f):
    m = re.search(r"\b" + name + r"\s*=\s*\{(.*?)\n?\s*\};", src[f], re.S); return m.group(1)
for f, s in src.items():
    if f.startswith("ArenaBoss") or f in ("StoryArena.cs", "ArenaFinish.cs"): continue       # (fight mode has no words)
    def at(m): return f"{f[:-3]}:{s.count(chr(10), 0, m.start()) + 1}"
    for m in re.finditer(r'\bSay(?:Line)?\(\s*' + STR + r'\s*,\s*' + STR + r'\s*,\s*([\d.]+)f?', s): add(m[1], un(m[2]), float(m[3]), at(m))
    for m in re.finditer(r'\b(?:Walkie|WalkieLine|Her)\(\s*' + STR + r'\s*,\s*([\d.]+)f?', s): add("WALKIE", un(m[1]), float(m[2]), at(m))
    for m in re.finditer(r'\bTalk\(\s*' + STR + r'\s*,\s*([\d.]+)f?', s): add("YOU", un(m[1]), float(m[2]), at(m))
    for m in re.finditer(r'\bThunderGap\([^,]*,[^,]*,\s*(true|false)((?:\s*,\s*' + STR + r')+)\)', s):
        for q in re.finditer(STR, m[2]): add("WALKIE", un(q[1]), 1.0 if m[1] == "true" else 1.5, at(m))
    for m in re.finditer(r'\b(?:HomeFlash|VossFlash)\([^,]*,\s*([\d.]+)f?\s*,\s*' + STR + r'\s*,\s*' + STR, s): add(m[2], un(m[3]), float(m[1]), at(m))
    for m in re.finditer(r'\bLesson\(\s*"\w+"\s*,\s*' + STR, s): add("VOSS MEMORY", un(m[1]), 3.4, at(m))
for name, f, who, secs in (("BookBarks", "StoryFortress.cs", "THUG", 2.0), ("KesselBarks", "StoryKessel.cs", "THUG", 2.0), ("PincerLines", "StoryCrossfire.cs", "THUG", 1.4),
                           ("TeacherLines", "StoryRoofRace.cs", "VOSS", 2.8), ("HandsLines", "StoryRoofRace.cs", "VOSS", 2.8)):
    for m in re.finditer(STR, table(name, f)): add(who, un(m[1]), secs, name)
for m in re.finditer(r'\(' + STR + r',\s*' + STR + r',\s*([\d.]+)f\)', table(r"MayaTells", "StoryBackyardV2.cs")): add("WALKIE", un(m[2]), float(m[3]), "MayaTells")
for m in re.finditer(r'\(\d+,\s*[\d.]+f,\s*' + STR + r',\s*([\d.]+)f\)', table("MemoryLines", "StoryBank.cs")): add("HER", un(m[1]), float(m[2]), "MemoryLines")
# said from a variable: the words must still be in the file they came from
for f, who, secs, lines in (
    ("StoryHomeV2.cs", "YOU", 2.0, ["Where is my daughter?", "Why Elena?", "Who are you?", "Why are you still here?"]),
    ("StoryRoofRace.cs", "VOSS", 2.8, ["Your guard drops when you're angry. It always did."]),
    ("StoryRoofRounds.cs", "VOSS", 1.9, ["You showed me that one already.", "Again? I know that cut. I taught it."]),
    ("StoryRoofRounds.cs", "VOSS", 1.3, ["Too soon. Wait for it.", "Too late."]),
    ("StoryRoofRounds.cs", "VOSS", 0.8, ["High.", "Low.", "Side.", "Straight."])):
    for l in lines:
        if l not in src[f]: sys.exit(f"{f} no longer says: {l}")
        add(who, l, secs, f[:-3])
# THE WHOLE STORY: each card's lines (StoryRecap.RcVoice: whose voice)
for m in re.finditer(r"\bQ\(((?:\s*" + STR + r"\s*,?)+)\)", src["StoryRecap.cs"]):
    for q in re.finditer(STR, m[1]):
        who, line = un(q[1]).split("|", 1)
        who = "PHONE" if "ON THE PHONE" in who else "VOSS MEMORY" if who.startswith("V.") else "THE CLEANER" if who == "SILAS" else "WALKIE" if who.startswith("MAYA") else "YOU" if who == "HIS LETTER" else who
        k = key(who, line); add(who, line, got[k]["secs"] if k in got else 5.0, "StoryRecap")
if __name__ == "__main__":
    E = sorted(got.values(), key=lambda e: (e["who"], e["at"][0]))
    import cast_map
    for e in E: cast_map.direct(e)
    json.dump(E, open(os.path.join(R, "tools/voice/lines.json"), "w"), ensure_ascii=False, indent=0)
    if "--list" in sys.argv:
        for e in E: print(f"{e['voice']:9s} {e['mood']:7s} {e['fx']:7s} {e['secs']:.1f} {e['line']}")
    print(len(E), "lines,", sum(len(e["line"].split()) for e in E), "words")
