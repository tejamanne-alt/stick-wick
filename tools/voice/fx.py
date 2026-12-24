"""What a voice is heard through. dry: the room, close. phone, walkie, hailer (a loudhailer on a wall), wall (from behind a
door), memory (remembered). And Voss's own treatment, under every one of them: a shadow an octave below him, and a breath
of whisper over him."""
import numpy as np
from pedalboard import (Pedalboard, Compressor, HighpassFilter, LowpassFilter, LowShelfFilter, HighShelfFilter, PeakFilter, Reverb, Distortion, Bitcrush, Limiter, PitchShift, Gain, Resample)
SR = 32000
def db(x): return 10 ** (x / 20)
def run(a, *fx): return Pedalboard(list(fx))(a.astype(np.float32), SR)
def level(a, target=-18.0):
    """To one loudness: the loud half of it, so a line with long pauses isn't pushed up."""
    n = int(SR * .05); r = np.sqrt(np.convolve(a ** 2, np.ones(n) / n, "same") + 1e-12); v = r[r > r.max() * .1]
    return a * db(target) / np.sqrt(np.mean(v ** 2)) if len(v) else a
def trim(a, lead=.075, tail=.14):
    r = np.abs(a) > max(np.abs(a).max() * .015, 1e-4); i = np.flatnonzero(r)
    a = a[max(0, i[0] - int(SR * lead)):i[-1] + int(SR * tail)].copy()
    k = int(SR * .012); a[:k] *= np.linspace(0, 1, k); k = int(SR * .07); a[-k:] *= np.linspace(1, 0, k) ** 2
    return a
def whisper(a, seed=1):
    """The same words with no voice in them: every slice's spectrum, its phase thrown away."""
    n, h = 1024, 256; w = np.hanning(n); g = np.random.default_rng(seed); p = np.pad(a, n); o = np.zeros(len(p))
    for i in range(0, len(p) - n, h):
        s = np.abs(np.fft.rfft(p[i:i + n] * w)); s = np.convolve(s, np.ones(9) / 9, "same")
        o[i:i + n] += np.fft.irfft(s * np.exp(2j * np.pi * g.random(len(s)))) * w
    return o[n:n + len(a)]
def deeper(a, k):
    """Lower and larger (throat and all) by k, and that much slower."""
    x = np.arange(0, len(a) - 1, k); return np.interp(x, np.arange(len(a)), a)
def voss(a, much=1.0):
    a = deeper(a, .955); a = level(a)
    a = run(a, HighpassFilter(45), LowShelfFilter(150, 4.5 * much), PeakFilter(330, -2.5, 1.0), PeakFilter(3200, 2.0, 1.0), Compressor(-26, 3.0, 4, 120), Gain(3))
    low = run(a, PitchShift(-12), LowpassFilter(420), HighpassFilter(38), Compressor(-30, 4, 5, 150), Gain(4))
    air = run(level(whisper(a)), HighpassFilter(1800), LowpassFilter(9000)); d = int(SR * .014)
    air = np.concatenate([np.zeros(d), air])[:len(a)]
    a = a + low * db(-9) * much + air * db(-19) * much
    return run(np.pad(a, (0, int(SR * .35))), Reverb(room_size=.28, damping=.85, wet_level=.055 * much, dry_level=1.0, width=0))
def hiss(n, lo, hi, amp, seed=2): return run(np.random.default_rng(seed).standard_normal(n), HighpassFilter(lo), LowpassFilter(hi)) * amp
def fx(a, kind, seed=0):
    g = np.random.default_rng(seed); a = level(a)
    if kind == "dry": return run(a, HighpassFilter(60), Compressor(-22, 2.2, 5, 120), Limiter(-1.5))
    if kind == "phone":
        a = run(a, HighpassFilter(330), HighpassFilter(330), LowpassFilter(3300), LowpassFilter(3300), PeakFilter(1500, 4, .8), Compressor(-26, 5, 3, 80), Distortion(7), Bitcrush(9)); a = level(run(a, LowpassFilter(3500), HighpassFilter(280)), -19)
        p = np.pad(a, (int(SR * .06), int(SR * .16))); n = hiss(len(p), 500, 3200, .0045, seed)
        for t in g.integers(0, len(p) - 200, max(1, int(len(p) / SR * 1.5))): n[t:t + 60] += g.uniform(-.025, .025) * np.hanning(60)       # crackle on the line
        return p + n
    if kind == "walkie":
        a = run(a, HighpassFilter(450), HighpassFilter(450), LowpassFilter(2900), LowpassFilter(2900), PeakFilter(1900, 6, 1.0), Compressor(-28, 8, 2, 60), Distortion(12), Bitcrush(8)); a = level(run(a, LowpassFilter(3100), HighpassFilter(420)), -18.5)
        lead, tail = int(SR * .09), int(SR * .17); p = np.pad(a, (lead, tail)); n = hiss(len(p), 700, 3600, .011, seed)
        n[-tail:] += hiss(tail, 900, 5000, .09, seed + 1) * np.concatenate([np.zeros(int(tail * .25)), np.ones(tail - int(tail * .25) - 400), np.linspace(1, 0, 400)])    # the squelch as the key's let go
        return p + n
    if kind == "hailer":
        a = run(a, HighpassFilter(500), LowpassFilter(3800), PeakFilter(1400, 8, 1.2), Compressor(-26, 6, 2, 80), Distortion(16)); a = level(a, -18); p = np.pad(a, (0, int(SR * .9)))
        for t, v in ((.23, .3), (.51, .15)): k = int(SR * t); p[k:k + len(a)] += run(a, LowpassFilter(1500)) * v                             # off the walls
        return run(p, Reverb(room_size=.8, damping=.5, wet_level=.12, dry_level=.9, width=0))
    if kind == "wall": return level(run(np.pad(a, (0, int(SR * .3))), LowpassFilter(900), LowpassFilter(1500), LowShelfFilter(200, 3), Reverb(room_size=.5, damping=.7, wet_level=.2, dry_level=.8, width=0)), -20)
    if kind == "memory":
        p = np.pad(a, (0, int(SR * .7))); return level(run(p, HighpassFilter(160), HighShelfFilter(4500, -5), Reverb(room_size=.78, damping=.55, wet_level=.26, dry_level=.72, width=0)), -19)
    raise ValueError(kind)
def finish(a): m = np.abs(a).max(); return a * min(1.0, db(-1.2) / m) if m > 0 else a
