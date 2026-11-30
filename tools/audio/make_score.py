"""The score for the final level (docs/story/chapter5_fortress.md): original cues, synthesised here
(drums, strings, brass, a choir pad, piano, the music box) and layered with a few real recordings
from the Oculus audio pack (cinematic impacts, the pipe organ, the creepy strings, the orchestral
stingers). Everything grows out of Maya's music-box motif (memory_maya): in D minor for the
storm and the fights, back in the major for the end.

  storm   48 s loop  the climb and the cutscenes: low strings, slow timpani, the motif high and far
  fight   24 s loop  120 bpm: taiko, a driving string ostinato, brass stabs
  boss    32 s loop  130 bpm: organ, choir, brass, the motif turned menacing
  dark    16 s loop  the blackout: a heartbeat pulse, glassy harmonics, a drone
  duel    32 s loop  140 bpm: the last fight: everything at once, the motif in the brass
  finale  56 s       the reunion and the dawn: piano, strings, the music box, the choir, a full swell
  recap  ~5 min      THE WHOLE STORY after the end title, cut to the recap's own timeline (StoryRecap.cs)
  walkout 70 s       chapter 6's walk-out (docs/story/walkout.md), timed to the take, not a loop

    python tools/audio/make_score.py [cue ...]

Writes Assets/Resources/Audio/music_<cue>/music_<cue>_1.wav."""
import os
import subprocess
import sys
import wave

import numpy as np
from scipy.signal import butter, sosfilt

SR = 44100
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Audio")
O = "/home/user/facebookincubator/meta-open-sound/corpora/oculus-audio-pack/ogg"
rng = np.random.default_rng(5)


def hz(n):
    return 440.0 * 2 ** ((n - 69) / 12)


def t(sec):
    return np.arange(int(sec * SR)) / SR


def lp(x, f, order=2):
    return sosfilt(butter(order, f / (SR / 2), btype="low", output="sos"), x)


def hp(x, f, order=2):
    return sosfilt(butter(order, f / (SR / 2), btype="high", output="sos"), x)


def bp(x, lo, hi, order=2):
    return sosfilt(butter(order, [lo / (SR / 2), hi / (SR / 2)], btype="band", output="sos"), x)


def load(stem, start=0.0, dur=None):
    cmd = ["ffmpeg", "-v", "error", "-ss", f"{start}", "-i", os.path.join(O, stem + ".ogg")]
    if dur:
        cmd += ["-t", f"{dur}"]
    cmd += ["-ac", "1", "-ar", str(SR), "-f", "f32le", "-"]
    return np.frombuffer(subprocess.run(cmd, capture_output=True, check=True).stdout, np.float32).astype(np.float64)


def put(buf, x, at, gain=1.0):
    k = int(at * SR)
    if k >= len(buf):
        return
    n = min(len(x), len(buf) - k)
    buf[k:k + n] += x[:n] * gain


def env(n, a, r, sustain=1.0):
    e = np.ones(n) * sustain
    na, nr = int(a * SR), int(r * SR)
    if na:
        e[:na] = np.linspace(0, 1, na)
    if nr:
        e[-nr:] *= np.linspace(1, 0, nr)
    return e


def reverb(x, rt=2.4, wet=0.3):
    """A simple hall: a few comb filters into allpasses (Schroeder), dark."""
    out = np.zeros(len(x) + int(rt * SR))
    out[:len(x)] = x
    tail = np.zeros_like(out)
    for d in (0.0297, 0.0371, 0.0411, 0.0437):
        k = int(d * SR)
        g = 10 ** (-3 * d / rt)
        y = np.zeros_like(out)
        for i in range(k, len(out), k):
            n = min(k, len(out) - i)
            y[i:i + n] = out[i - k:i - k + n] + g * y[i - k:i - k + n]
        tail += y
    tail = lp(tail, 4000)
    return out * (1 - wet) + tail * wet * 0.25


# ---------------------------------------------------------------- instruments

def timpani(n=38, dur=2.2, vel=1.0):
    x = t(dur)
    f = hz(n) * (1 + 0.08 * np.exp(-x * 30))
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-x * 2.2)
    y += 0.5 * lp(rng.standard_normal(len(x)), 900) * np.exp(-x * 30)
    return y * vel


def taiko(vel=1.0, dur=1.2):
    x = t(dur)
    f = 62 * (1 + 0.6 * np.exp(-x * 40))
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-x * 4.5)
    y += 0.9 * lp(rng.standard_normal(len(x)), 500, 3) * np.exp(-x * 22)
    return np.tanh(1.6 * y) * vel


def rim(vel=0.5):
    x = t(0.15)
    return bp(rng.standard_normal(len(x)), 1800, 5000) * np.exp(-x * 60) * vel


def saw(f, x, voices=5, detune=0.008):
    y = np.zeros(len(x))
    for v in range(voices):
        d = 1 + detune * (v - (voices - 1) / 2) / max(1, voices - 1) * 2
        ph = (f * d * x + rng.random()) % 1.0
        y += 2 * ph - 1
    return y / voices


def strings(notes, dur, vel=0.5, bright=2600, attack=0.6, release=0.8):
    x = t(dur)
    y = sum(saw(hz(n), x, 7, 0.01) for n in notes) / max(1, len(notes))
    y = lp(y, bright, 2) * env(len(x), attack, release)
    return y * vel * (1 + 0.05 * np.sin(2 * np.pi * 5.2 * x))


def staccato(n, vel=0.5, dur=0.22):
    x = t(dur)
    y = lp(saw(hz(n), x, 4, 0.006), 1800, 2) * np.exp(-x * 9)
    return y * vel


def brass(notes, dur, vel=0.6):
    x = t(dur)
    y = sum(saw(hz(n), x, 3, 0.004) for n in notes) / len(notes)
    cutoff = 400 + 2600 * np.minimum(1, x / 0.12) * np.exp(-x * 1.2) + 500
    out = np.zeros(len(x))
    seg = int(0.01 * SR)
    for i in range(0, len(x), seg):                                       # a crude swept filter, block by block
        out[i:i + seg] = lp(y[max(0, i - 2000):i + seg], float(np.clip(cutoff[i], 200, 8000)))[-len(y[i:i + seg]):]
    return np.tanh(1.4 * out) * env(len(x), 0.03, 0.3) * vel


def choir(notes, dur, vel=0.4):
    """An 'ah' pad: buzzy voices through vowel formants."""
    x = t(dur)
    src = sum(saw(hz(n), x, 6, 0.012) for n in notes) / len(notes)
    y = bp(src, 650, 1000) * 1.0 + bp(src, 1050, 1350) * 0.6 + bp(src, 2500, 3100) * 0.25
    return y * env(len(x), 1.2, 1.4) * vel * 3


def piano(n, dur=2.6, vel=0.6):
    x = t(dur)
    f = hz(n)
    y = sum(np.sin(2 * np.pi * f * k * x * (1 + 0.0004 * k * k)) / k ** 1.3 * np.exp(-x * (1.2 + 0.6 * k)) for k in range(1, 8))
    y += 0.2 * lp(rng.standard_normal(len(x)), 3000) * np.exp(-x * 80)
    return y * vel * np.minimum(1, x / 0.003)


def box(n, dur=2.2, vel=0.6):
    x = t(dur)
    f = hz(n)
    y = (np.sin(2 * np.pi * f * x) + 0.35 * np.sin(2 * np.pi * f * 2 * x) * np.exp(-x * 5)
         + 0.18 * np.sin(2 * np.pi * f * 3.98 * x) * np.exp(-x * 12))
    return y * np.exp(-x * 1.8) * vel * np.minimum(1, x / 0.002)


def heartbeat(vel=0.8):
    x = t(0.9)
    th = np.sin(2 * np.pi * 48 * x) * np.exp(-x * 14)
    y = th.copy()
    put(y, th * 0.7, 0.24)
    return lp(y, 200) * vel


# Maya's motif (memory_maya, in D): the first phrase and its answer
MOTIF = [(0, 74), (1, 78), (2, 81), (3, 79), (4, 78)]
ANSWER = [(0, 76), (1, 79), (2, 83), (3.5, 81)]


def save(cue, y, peak=0.85, fade_out=0.05):
    y = np.asarray(y, dtype=np.float64)
    y -= np.mean(y)
    y = y / (np.max(np.abs(y)) or 1) * peak
    n = int(fade_out * SR)
    if n:
        y[-n:] *= np.linspace(1, 0, n)
    d = os.path.join(ROOT, f"music_{cue}")
    os.makedirs(d, exist_ok=True)
    for f in os.listdir(d):
        if f.endswith(".wav") or f.endswith(".wav.meta"):
            os.remove(os.path.join(d, f))
    path = os.path.join(d, f"music_{cue}_1.wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(np.round(y * 32767).astype(np.int16).tobytes())
    print("wrote", os.path.relpath(path), f"{len(y) / SR:.1f}s")


def loop_tail(y, L):
    """Fold the tail past L back onto the start, so the loop joins without a click."""
    out = y[:L].copy()
    tail = y[L:]
    out[:len(tail)] += tail[:L]
    return out


# ---------------------------------------------------------------- the cues

def storm():
    L = 48.0
    buf = np.zeros(int((L + 4) * SR))
    prog = [(50, 57, 62), (46, 53, 62), (43, 50, 58), (45, 52, 61)]       # Dm  Bb  Gm  A
    for i in range(4):
        put(buf, strings(prog[i], 12.8, 0.55, 1600, 2.5, 2.5), i * 12.0)
        put(buf, strings([prog[i][0] - 12], 12.8, 0.5, 600, 2.0, 2.0), i * 12.0)
        for k in range(3):
            put(buf, timpani(38 if i != 3 else 33, 3.0, 0.7 - 0.15 * k), i * 12.0 + k * 4.0)
    # the motif, high and far, once
    for b, n in MOTIF:
        put(buf, strings([n + 12], 1.6, 0.12, 4000, 0.3, 0.8), 24.0 + b * 0.9)
    try:
        cs = load("MUSCStr_StringsCreepy_OS_01")
        put(buf, lp(cs, 3000) * 0.5, 6.0)
        put(buf, lp(load("DSGNDron_DroneCreepy_OS_01"), 1200) * 0.35, 30.0)
    except Exception:
        pass
    save("storm", loop_tail(reverb(buf, 3.0, 0.4), int(L * SR)), 0.8, 0.0)


def fight():
    bpm, bars = 120, 12
    beat = 60 / bpm
    L = bars * 4 * beat
    buf = np.zeros(int((L + 3) * SR))
    roots = [50, 50, 46, 46, 43, 43, 45, 45, 50, 50, 46, 45]
    ost = [0, 0, 3, 0, 2, 0, -2, 0]                                      # D D F D E D C D (over the root)
    for bar in range(bars):
        t0 = bar * 4 * beat
        r = roots[bar]
        for k in (0, 1.5, 2, 3, 3.5):                                     # the taiko pattern
            put(buf, taiko(1.0 if k == 0 else 0.7), t0 + k * beat)
        for k in (1, 3):
            put(buf, rim(0.5), t0 + k * beat)
        for i, step in enumerate(ost):                                    # the ostinato, in eighths
            put(buf, staccato(r + 12 + step, 0.42), t0 + i * beat / 2)
            put(buf, staccato(r + step, 0.3), t0 + i * beat / 2)
        if bar % 2 == 0:                                                  # brass stabs
            put(buf, brass([r + 12, r + 15, r + 19], 0.6, 0.5), t0)
            put(buf, brass([r + 12, r + 15, r + 19], 0.4, 0.4), t0 + 2.5 * beat)
        put(buf, strings([r + 24, r + 27], 4 * beat, 0.16, 3000, 0.4, 0.5), t0)
    try:
        hit = load("DSGNImpt_ImpactCreepyReverb_OS_01")
        put(buf, hit * 0.7, 0.0)
    except Exception:
        pass
    save("fight", loop_tail(reverb(buf, 1.6, 0.22), int(L * SR)), 0.86, 0.0)


def boss():
    bpm, bars = 130, 16
    beat = 60 / bpm
    L = bars * 4 * beat
    buf = np.zeros(int((L + 4) * SR))
    roots = [50, 50, 49, 49, 46, 46, 45, 45] * 2
    for bar in range(bars):
        t0 = bar * 4 * beat
        r = roots[bar]
        for k in range(8):                                                # driving eighths on the drums
            put(buf, taiko(0.95 if k % 4 == 0 else 0.45), t0 + k * beat / 2)
        if bar % 4 == 3:                                                  # a fill
            for k in range(8):
                put(buf, taiko(0.5 + k * 0.06), t0 + 2 * beat + k * beat / 4)
        for i in range(8):
            put(buf, staccato(r + (0 if i % 2 == 0 else 7), 0.4), t0 + i * beat / 2)
        if bar % 4 == 0:
            put(buf, choir([r + 12, r + 15, r + 19, r + 24], 8 * beat, 0.35), t0)
    # the motif, turned minor and slow, in the brass over it
    m = [(0, 74), (1, 77), (2, 81), (3, 79), (4, 77), (6, 76), (7, 74)]
    for rep in (0, 8):
        for b, n in m:
            put(buf, brass([n - 12, n - 24], beat * 1.8, 0.45), (rep * 4 + b) * beat * 1.0 + rep * 0)
    try:
        org = load("MUSCKeyd_PipeOrganCreepy_OS_01")
        put(buf, lp(org, 2500) * 0.6, 0.0)
        put(buf, lp(org, 2500) * 0.5, L / 2)
    except Exception:
        pass
    save("boss", loop_tail(reverb(buf, 2.4, 0.28), int(L * SR)), 0.88, 0.0)


def dark():
    L = 16.0
    buf = np.zeros(int((L + 3) * SR))
    for k in range(int(L / 0.95)):
        put(buf, heartbeat(0.8), k * 0.95)
    x = t(L)
    harm = (np.sin(2 * np.pi * hz(86) * x) * 0.05 + np.sin(2 * np.pi * hz(93) * x) * 0.03) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.13 * x))
    put(buf, harm, 0.0)
    try:
        put(buf, lp(load("DSGNDron_DroneCreepy_OS_02"), 900) * 0.5, 0.0)
    except Exception:
        pass
    save("dark", loop_tail(reverb(buf, 2.8, 0.35), int(L * SR)), 0.75, 0.0)


def duel():
    bpm, bars = 140, 18
    beat = 60 / bpm
    L = bars * 4 * beat
    buf = np.zeros(int((L + 4) * SR))
    roots = [50, 50, 46, 46, 48, 48, 45, 45, 50, 50, 46, 46, 43, 43, 45, 45, 50, 45]
    for bar in range(bars):
        t0 = bar * 4 * beat
        r = roots[bar]
        for k in range(16):                                               # sixteenths: the strings, tremolo
            put(buf, staccato(r + 12 + (0, 7, 12, 7)[k % 4], 0.25, 0.12), t0 + k * beat / 4)
        for k in (0, 0.75, 1.5, 2, 3, 3.5):
            put(buf, taiko(1.0 if k in (0, 2) else 0.6), t0 + k * beat)
        put(buf, timpani(r - 12, 1.2, 0.6), t0)
        put(buf, piano(r + 24, 1.0, 0.25), t0)
        put(buf, piano(r + 27, 1.0, 0.2), t0 + 1.5 * beat)
        if bar % 2 == 1:
            put(buf, choir([r + 12, r + 15, r + 19], 8 * beat, 0.25), t0)
    for rep in (0, 9):                                                    # the motif, full, in the brass
        for b, n in MOTIF + [(b + 6, n) for b, n in ANSWER]:
            put(buf, brass([n - 12, n], beat * 1.6, 0.5), rep * 4 * beat + b * beat)
    save("duel", loop_tail(reverb(buf, 2.0, 0.25), int(L * SR)), 0.9, 0.0)


def finale():
    L = 56.0
    buf = np.zeros(int((L + 6) * SR))
    # 0-14: the music box alone, then the piano joins (D major)
    for i, (b, n) in enumerate(MOTIF + [(b + 6, n) for b, n in ANSWER]):
        put(buf, box(n + 12, 2.6, 0.5), 1.0 + b * 0.75)
    for k, n in enumerate([62, 66, 69, 66, 64, 67, 71, 67]):
        put(buf, piano(n, 3.0, 0.4), 7.0 + k * 0.9)
    # 14-34: strings come in under the motif, then the choir; the swell
    prog = [(50, 57, 62, 66), (47, 54, 62, 66), (43, 50, 59, 62), (45, 52, 57, 61)]
    for i, ch in enumerate(prog):
        put(buf, strings(ch, 5.6, 1.4, 2400, 1.5, 1.5), 14.0 + i * 5.0)
    for b, n in MOTIF + [(b + 6, n) for b, n in ANSWER]:
        put(buf, strings([n, n - 12], 1.8, 1.0, 3500, 0.15, 0.6), 18.0 + b * 1.0)
    put(buf, choir([50, 57, 62, 66, 69], 14.0, 1.2), 22.0)
    put(buf, timpani(38, 4.0, 0.9), 33.0)
    # 34: the climax, a full chord and an orchestral stinger, then it opens out
    put(buf, strings([38, 50, 57, 62, 66, 69, 74], 10.0, 0.9, 5000, 0.2, 4.0), 34.0)
    put(buf, brass([62, 66, 69], 6.0, 0.6), 34.0)
    try:
        put(buf, load("MUSCStngr_VictoryOrchestral_OS_02") * 0.8, 34.0)
    except Exception:
        pass
    # 44-56: the music box again, alone, ending on her note
    for b, n in MOTIF:
        put(buf, box(n + 12, 3.0, 0.45), 45.0 + b * 1.0)
    put(buf, box(74 + 12, 5.0, 0.4), 51.0)
    y = reverb(buf, 3.2, 0.35)[:int(L * SR)]
    save("finale", y, 0.88, 2.5)


RECAP_CS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Scripts", "Level", "StoryRecap.cs")


def recap_timeline(path=RECAP_CS):
    """THE WHOLE STORY's timeline, worked out from the recap itself (Assets/Scripts/Level/StoryRecap.cs) by the
    same rule the game uses (StoryIntro.RcReveal): the title, WHO'S WHO, each card as long as its words take to
    read, WHY IT HAPPENED, the end. Returns the starts of every moment and the cards' acts and titles."""
    import re
    src = open(path, encoding="utf-8").read()
    lit = re.compile(r'"((?:[^"\\]|\\.)*)"')
    k = {}
    for m in re.finditer(r"const float ([^;]+);", src):
        for part in m.group(1).split(","):
            name, _, val = part.partition("=")
            if name.strip().startswith("Rc"):
                k[name.strip()] = float(val.strip().rstrip("f"))

    def block(head):
        i = src.index(head)
        j = src.index("};", i)
        return src[i:j]

    def call(chunk, name):
        """The string literals inside name(...) in a card's text."""
        m = re.search(r"\b" + name + r"\(", chunk)
        if not m:
            return []
        i, depth, out = m.end(), 1, []
        while depth:
            if chunk[i] == '"':
                lm = lit.match(chunk, i)
                out.append(lm.group(1))
                i = lm.end()
                continue
            depth += {"(": 1, ")": -1}.get(chunk[i], 0)
            i += 1
        return out

    def words(s):
        return len(re.findall(r"[A-Za-z0-9'’]+", s.replace('\\"', " ")))

    cards = re.split(r"\bCard\(", block("static readonly RecapCard[] Recap ="))[1:]
    chain = len(lit.findall(block("static readonly string[] Chain =")))
    t = 0.0
    out = {"title": 0.0}
    t += k["RcTitleSecs"]
    out["cast"] = t
    t += k["RcCastSecs"]
    starts, acts, titles = [], [], []
    for c in cards:
        starts.append(t)
        acts.append(int(c.split(",", 1)[0]))
        titles.append(lit.findall(c)[2].replace('\\"', '"'))
        r = k["RcFadeIn"]
        for n in call(c, "N"):
            r += k["RcSentGap"] + words(n) / k["RcWps"]
        r += k["RcQuoteGap"]
        for q in call(c, "Q"):
            r += k["RcQuotePad"] + words(q.split("|", 1)[1]) / k["RcWps"]
        t += r + k["RcHold"]
    out["chain"] = t
    t += k["RcChainLead"] + chain * k["RcChainStep"] + k["RcChainHold"]
    out["end"] = t
    t += k["RcEndSecs"]
    out.update(total=t, starts=starts, acts=acts, titles=titles)
    return out


def recap():
    """THE WHOLE STORY (the recap after the end title), cut to its own timeline (recap_timeline: the cards' words
    set their length, so the score is re-cut whenever they change), in five movements that follow its acts:
      the title, WHO'S WHO and the student and the book   the piano alone, low and slow, Maya's motif in D minor
      Elena to the detective                           the family: the music box, strings under it, D major
      ONE NIGHT                                        the light goes: a low drone, a heartbeat, a pulse in the strings
      THE WAY HOME to the last roof                    the strings build, the motif climbs, timpani at Kessel Hill,
                                                       the choir on the roof, brass at the duel, a taiko at the fall
      dawn, home, WHY IT HAPPENED, HE CAME HOME          the music box alone, then one full chord, home
    The game moves the score with the cards when the player steps through them (Sound.MusicSeek)."""
    T = recap_timeline()
    L = T["total"]
    S, acts, titles = T["starts"], T["acts"], T["titles"]
    n = len(S)

    def at(title, act=None, default=None):
        for i in range(n):
            if titles[i] == title and (act is None or acts[i] == act):
                return S[i]
        return default

    def end_of(start):
        later = [s for s in S if s > start] + [T["chain"]]
        return min(later)

    m2 = at("ELENA", 0, S[min(2, n - 1)])
    m3 = next((S[i] for i in range(n) if acts[i] == 1), m2 + 40)
    m4 = next((S[i] for i in range(n) if acts[i] == 2), m3 + 40)
    hill = at("KESSEL HILL", 2, m4 + 100)
    roof = at("THE LAST ROOF", 2, hill + 15)
    duel = at("THE STUDENT", 2, roof + 15)
    m5 = at("OVER AND OUT", 2, end_of(duel))
    chain, fin = T["chain"], T["end"]
    print(f"recap: {L:.1f}s  family {m2:.1f}  night {m3:.1f}  chapters {m4:.1f}  hill {hill:.1f}  roof {roof:.1f}  "
          f"duel {duel:.1f}  dawn {m5:.1f}  chain {chain:.1f}  end {fin:.1f}")
    buf = np.zeros(int((L + 8) * SR))
    minor = [(0, 74), (1, 77), (2, 81), (3, 79), (4, 77)]
    # 1 the past: a slow bass line on the piano, the motif in the minor, low strings
    bass = [50, 53, 57, 53, 48, 52, 55, 52, 46, 50, 53, 50, 45, 49, 52, 57]
    t, k = 1.0, 0
    while t < m2 - 2.5:
        put(buf, piano(bass[k % len(bass)], 3.4, 0.38), t)
        t, k = t + 1.7, k + 1
    for b, nn in minor:
        put(buf, piano(nn, 3.0, 0.32), max(10.0, m2 * 0.42) + b * 1.4)
    put(buf, strings([38, 45, 50], max(8.0, m2 - 6.0), 0.5, 1400, 3.0, 4.0), 5.0)
    # 2 the family: D major, the music box over the strings, as long as the family lasts
    tune = MOTIF + [(b + 6, nn) for b, nn in ANSWER]
    r = m2 + 1.0
    while r + 11.5 < m3 - 1.0:
        for b, nn in tune:
            put(buf, box(nn + 12, 2.6, 0.42), r + b * 0.95)
        r += 13.0
    chords = [(50, 57, 62, 66), (47, 54, 62, 66), (43, 50, 59, 62), (45, 52, 57, 61)]
    t, i = m2, 0
    while t < m3 - 3.0:
        put(buf, strings(chords[i % 4], 6.0, 0.9, 2200, 1.6, 1.6), t)
        t, i = t + 5.5, i + 1
    put(buf, strings([38, 45, 50, 53], 7.0, 0.7, 1200, 2.0, 3.0), m3 - 7.0)     # the detective: the minor comes back under it
    # 3 the night: a drone, a heartbeat, a pulse in the strings
    nl = m4 - m3
    x = np.arange(int(nl * SR)) / SR
    drone = (np.sin(2 * np.pi * hz(26) * x) + 0.5 * np.sin(2 * np.pi * hz(33) * x)) * np.minimum(1, x / 4) * np.minimum(1, (nl - x) / 4)
    put(buf, lp(drone, 300) * 0.45, m3)                                    # (a little under the first cut: it lasts longer)
    t = m3 + 1.0
    while t < m4 - 1.0:
        put(buf, heartbeat(0.55 + 0.4 * (t - m3) / nl), t)
        t += 1.35
    t, k = m3 + 6.0, 0
    while t < m4 - 1.5:
        put(buf, staccato(38 + (3 if (k // 8) % 2 else 0), 0.25, 0.18), t)
        t, k = t + 0.5, k + 1
    put(buf, piano(74, 4.0, 0.35), m3 + nl * 0.3)
    put(buf, piano(73, 4.0, 0.35), m3 + nl * 0.62)
    # 4 the way home: the strings build chapter by chapter, the motif climbs, the storm, the roof, the fall
    prog = [(38, 50, 57, 62), (41, 53, 57, 65), (43, 55, 59, 62), (45, 57, 61, 64)]
    t, i = m4, 0
    span = m5 - m4
    while t < m5 - 1.0:
        u = (t - m4) / span
        put(buf, strings(list(prog[i % 4]), 4.8, 0.7 + 0.35 * u, 2200 + 1800 * u, 0.6, 1.2), t)
        t, i = t + 4.6, i + 1
    climb = MOTIF + [(b + 6, nn) for b, nn in ANSWER] + [(b + 12, nn + 2) for b, nn in MOTIF]
    for b, nn in climb:
        put(buf, strings([nn, nn - 12], 1.6, 0.7, 3600, 0.1, 0.5), m4 + 6.0 + b * 1.25)
    for b, nn in climb:                                                      # again, higher, as the road climbs the hill
        put(buf, strings([nn + 12, nn], 1.6, 0.6, 4000, 0.1, 0.5), hill - 22.0 + b * 1.25)
    t = hill
    while t < roof:
        put(buf, timpani(38, 2.4, 0.55 + 0.25 * (t - hill) / max(1.0, roof - hill)), t)
        t += 3.0
    put(buf, choir([50, 57, 62, 66, 69], max(8.0, m5 - roof), 1.0), roof)
    put(buf, brass([62, 66, 69], 5.0, 0.5), duel + 2.0)
    put(buf, taiko(1.0), m5 - 2.0)                                           # the stone gives
    # 5 the dawn: the music box alone, the walk home, then the whole story's last chord
    for b, nn in tune:
        put(buf, box(nn + 12, 3.0, 0.45), m5 + 1.0 + b * 1.15)
    put(buf, strings([50, 57, 62], max(6.0, chain - m5 - 2.0), 0.35, 1600, 3.0, 3.0), m5 + 1.0)
    for b, nn in tune:                                                       # home: the motif once more, lower, at the grave
        put(buf, box(nn, 3.0, 0.38), m5 + 16.0 + b * 1.15)
    put(buf, strings([38, 50, 57, 62, 66, 69, 74], L - chain + 2.0, 0.8, 4200, 2.5, 6.0), chain)
    put(buf, piano(62, 6.0, 0.4), chain)
    put(buf, box(74 + 12, 7.0, 0.4), fin)
    y = reverb(buf, 3.4, 0.36)[:int(L * SR)]
    save("recap", y, 0.86, 4.0)


def pluck(n, vel=0.5, dur=0.7, bright=1500):
    """A dark plucked string, guitar-ish: a detuned saw through a low-pass, the bright part
    dying fast and the body ringing on."""
    x = t(dur)
    s = saw(hz(n), x, 3, 0.007)
    y = lp(s, bright, 2) * np.exp(-x * 13) + lp(s, bright * 0.35, 2) * np.exp(-x * 4.5)
    return y * vel * np.minimum(1, x / 0.003) * np.minimum(1, (dur - x) / 0.05)


def kick(vel=0.8):
    """A deep, soft kick: a footstep and a heartbeat at once."""
    x = t(0.7)
    f = 44 * (1 + 1.2 * np.exp(-x * 32))
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-x * 6.5)
    y += 0.18 * lp(rng.standard_normal(len(x)), 900) * np.exp(-x * 70)
    return lp(np.tanh(1.4 * y), 500) * vel


def walkout():
    """OVER AND OUT (chapter 6, docs/story/walkout.md): the walk out of Kessel Hill, one take,
    timed to the second. Not a loop; t = 0 is the start of the take, 70 s in all.
      0-4.3      a low drone, cello and basses on D, fading in (the dark doorway)
      4.3-16     his steps: a deep kick every 0.86 s, a dark plucked ostinato in D minor coming
                 in over it and building
      16-25      they stop and talk on the walkies: no kick, the drone and a quiet pluck
      25-46.7    the long walk to the gate: the kick back and growing, the ostinato, the strings
                 swelling Dm Bb Gm A, the tension climbing, a timpani roll in the last 4 s
      46.7       everything cuts (the plunger goes down: half a second of nothing)
      47.2       one huge low D minor hit, brass, strings and timpani, gone by 48.5
      48.5-53.5  silence: the fortress goes up in a chain, the explosions own this
      53.5-70    the slow motion: Maya's music box, slow, over a soft string pad; no note starts
                 in 61.2-64.6 (the walkie clicks at 62.0-62.9 and 63.6-64.5); her last note, on
                 the A over G, unresolved at 68, left to ring out by 70"""
    L = 70.0
    STEP, T0, TALK, BUILD, CUT, HIT, HUSH, SLOW = 0.86, 4.3, 16.0, 25.0, 46.7, 47.2, 48.5, 53.5

    # --- A: the walk, 0 to the cut
    a = np.zeros(int((CUT + 4) * SR))
    x = t(CUT)
    grow = np.interp(x, [0, T0, TALK, BUILD, 38.0, CUT], [0.55, 0.75, 1.0, 0.85, 1.15, 1.6])
    drone = strings([38, 45], CUT, 0.5, 520, 3.8, 0.05) * grow
    drone += lp(np.sin(2 * np.pi * hz(26) * x), 120) * 0.25 * np.minimum(1, x / 4.3) ** 2 * grow   # the basses' D
    put(a, drone, 0.0)

    OST = [[50, 57, 53, 57, 50, 57, 55, 57],                              # Dm: D A F A D A G A
           [46, 53, 50, 53, 46, 53, 55, 53],                              # Bb
           [43, 50, 46, 50, 43, 50, 53, 50],                              # Gm
           [45, 52, 49, 52, 45, 52, 53, 52]]                              # A (with the F rubbing)

    def chord_at(tt):
        if tt < TALK:
            return int((tt - T0 + 1e-6) // (4 * STEP)) % 4                # Dm Bb Gm A, a bar of four steps
        if tt < BUILD:
            return 0 if tt < 20.5 else 2
        if tt < 40.0:
            return int((tt - BUILD + 1e-6) // (8 * STEP)) % 3             # Dm Bb Gm, two bars each
        return 3                                                          # then A, held to the cut

    for j in range(int((CUT - T0) / (STEP / 2)) + 1):
        tt = T0 + j * STEP / 2
        if tt >= CUT - 0.02:
            break
        ch = OST[chord_at(tt)]
        k = j % 8
        on_step = j % 2 == 0
        if tt < 8.5:                                                      # first only the step, the root
            if on_step:
                put(a, pluck(ch[0], 0.16 + 0.01 * (tt - T0)), tt)
        elif tt < TALK:                                                   # the full ostinato, building
            v = 0.2 + 0.1 * (tt - 8.5) / (TALK - 8.5)
            put(a, pluck(ch[k], v), tt)
            if tt >= 12.5:
                put(a, pluck(ch[k] + 12, v * 0.35, 0.5, 2200), tt)
        elif tt < BUILD:                                                  # they talk: one quiet pluck a bar
            if on_step and j % 4 == 0:
                put(a, pluck(ch[0], 0.13, 1.2), tt)
        else:                                                             # on again, building to the gate
            p = (tt - BUILD) / (CUT - BUILD)
            v = 0.2 + 0.2 * p
            put(a, pluck(ch[k], v, 0.6, 1500 + 600 * p), tt)
            if tt >= 31.0:
                put(a, pluck(ch[k] + 12, v * (0.3 + 0.3 * p), 0.45, 2200 + 600 * p), tt)
    for k in range(80):
        tt = T0 + k * STEP
        if tt >= CUT - 0.05:
            break
        if TALK <= tt < BUILD:
            continue
        if tt < TALK:
            put(a, kick(0.55 + 0.25 * (tt - T0) / (TALK - T0)), tt)
        else:
            p = (tt - BUILD) / (CUT - BUILD)
            put(a, kick(0.6 + 0.6 * p), tt)
            if tt >= 36.0:
                put(a, taiko(0.15 + 0.2 * (tt - 36.0) / (CUT - 36.0), 0.8), tt)
    # strings: low under the walk, quiet under the talk, then the long swell
    put(a, strings([50, 57, 62], 6.5, 0.2, 1100, 3.0, 2.0), 10.0)
    put(a, strings([43, 50, 58], 5.5, 0.1, 900, 2.0, 2.0), 20.5)          # the plunger's handle comes up
    for at, ch, dur, v, br in ((BUILD, [50, 57, 62], 7.2, 0.18, 1100),      # Dm
                               (31.6, [46, 53, 58, 62], 7.2, 0.26, 1400),   # Bb
                               (35.9, [43, 50, 58, 62, 67], 4.6, 0.32, 1700)):  # Gm
        put(a, strings(ch, dur, v, br, 2.5, 1.5), at)
    xa = t(CUT - 40.0)
    rise = (xa / xa[-1]) ** 1.5
    put(a, strings([45, 52, 57, 61, 64, 69], CUT - 40.0, 0.3, 2200, 1.0, 0.04) * (1 + 0.9 * rise), 40.0)   # A, swelling to the cut
    put(a, strings([81], CUT - 38.0, 0.06, 4000, 4.0, 0.04) * np.interp(t(CUT - 38.0), [0, CUT - 38.0], [0.5, 1.6]), 38.0)
    for k in range(int((CUT - 42.0) / (STEP / 4))):                      # tremolo, climbing
        tt = 42.0 + k * STEP / 4
        put(a, staccato((69, 73, 76, 81)[min(3, k // 6)], 0.06 + 0.006 * k, 0.15), tt)
    for k in range(int((CUT - 42.7) / 0.09)):                            # the timpani roll, the last 4 s
        put(a, timpani(33, 0.6, 0.05 + 0.012 * k), 42.7 + k * 0.09)
    a = reverb(a, 2.6, 0.3)
    gate = np.clip((CUT + 0.06 - np.arange(len(a)) / SR) / 0.06, 0, 1)  # cut: gone in 60 ms
    a *= gate

    # --- H: the hit
    h = np.zeros(int(4 * SR))
    put(h, strings([26, 38, 45, 50, 53, 57, 62, 65], 1.6, 2.0, 4500, 0.004, 0.7), 0.0)
    put(h, brass([38, 45, 50, 53], 1.3, 0.9), 0.0)
    put(h, brass([50, 57, 62, 65], 1.3, 0.6), 0.0)
    put(h, timpani(26, 2.5, 1.6), 0.0)
    put(h, timpani(38, 2.0, 0.9), 0.0)
    put(h, taiko(1.5, 1.5), 0.0)
    xh = t(1.6)
    put(h, np.sin(2 * np.pi * hz(26) * xh) * np.exp(-xh * 1.5) * 0.7, 0.0)
    try:
        put(h, lp(load("DSGNImpt_ImpactCreepyReverb_OS_01"), 3000) * 0.5, 0.0)
    except Exception:
        pass
    h = reverb(h, 3.0, 0.35)
    hx = np.arange(len(h)) / SR
    h *= np.clip((HUSH - HIT - hx) / (HUSH - HIT - 0.5), 0, 1) ** 2      # held, then gone by 48.5

    # --- B: the slow motion
    b = np.zeros(int((L + 5) * SR))
    put(b, strings([50, 57, 62, 66], 8.3, 0.4, 1300, 2.5, 2.2), SLOW)    # D
    put(b, strings([38], 8.3, 0.17, 400, 2.5, 2.2), SLOW)
    put(b, strings([47, 54, 62, 66], 4.4, 0.13, 1000, 1.5, 1.5), 60.6)   # Bm, held low under the clicks
    put(b, strings([43, 50, 59, 62, 69], L - 64.2, 0.4, 1300, 1.6, 3.6), 64.2)   # G with the A on top: never home
    put(b, strings([31], L - 64.2, 0.15, 400, 1.6, 3.6), 64.2)
    # Maya's music box: MOTIF before the clicks, ANSWER after them
    for (bt, n) in MOTIF:
        put(b, box(n + 12, 3.2 if bt < 4 else 2.4, 0.6), 54.5 + bt * 1.3)  # 54.5 .. 59.7, rung out by 62
    for at, (bt, n) in zip((64.7, 65.8, 66.9, 68.0), ANSWER):
        put(b, box(n + 12, 2.0 if at >= 68.0 else 3.2, 0.58), at)          # her last note, the A, at 68
    b = reverb(b, 3.2, 0.4)

    y = np.zeros(int(L * SR))
    put(y, a, 0.0)
    put(y, h, HIT, 1.5)                                                    # the hit stands well above the build
    put(y, b[int(SLOW * SR):], SLOW)
    save("walkout", hp(y, 18), 0.85, 0.4)                                  # no DC left in the silences


CUES = {"storm": storm, "fight": fight, "boss": boss, "dark": dark, "duel": duel, "finale": finale, "recap": recap,
        "walkout": walkout}

if __name__ == "__main__":
    for name in (sys.argv[1:] or list(CUES)):
        CUES[name]()
