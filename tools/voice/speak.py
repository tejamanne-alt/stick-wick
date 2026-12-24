#!/usr/bin/env python3
"""Speaks the lines (lines.json) from the references (refs/).
speak.py say <dir> [n=2] [--voice a,b] [--key k,k] : n takes of every line that has none good yet (<dir>/<key>_<i>.wav)
speak.py check <dir>                              : the words of each take read back and compared (<dir>/checked.json)
speak.py bake <dir>                               : the best take of each, through its effect, to Assets/Resources/Voice"""
import sys, os, json, time, glob, subprocess, warnings; warnings.filterwarnings("ignore")
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); R = os.path.dirname(os.path.dirname(H))
from refs import right, words, M
from cast_map import MOOD
OUT = R + "/Assets/Resources/Voice"
# her signal breaking up: seconds lost off the start and the end of what she says ("...pa? ...Papa?", "hear y—")
LOST = {"...pa? ...Papa?": (.17, 0), "Papa... I can't... hear y—": (0, .2)}
L = [e for e in json.load(open(H + "/lines.json")) if e["say"]]
REF = json.load(open(H + "/refs/refs.json")) if os.path.exists(H + "/refs/refs.json") else {}
opt = lambda n: next((a.split("=")[1].split(",") for a in sys.argv if a.startswith(n + "=")), None)
NUM = {"14": "fourteen", "417": "four seventeen", "41": "forty one", "9": "nine", "20": "twenty", "10": "ten", "11": "eleven", "6": "six", "1": "one", "2": "two", "3": "three", "4": "four", "19": "nineteen", "1000": "thousand", "2,": "two", "40": "forty"}
def norm(t):
    t = t.lower().replace("-", " ").replace("'cafe noir'", "cafe noir").replace("é", "e").replace("o'clock", "oclock").replace("mister", "mr").replace("detective", "det").replace("vee", "v")
    w = []
    for x in t.replace(",", " ").replace(".", " ").replace("?", " ").replace("!", " ").split(): w += NUM.get(x, x).split()
    return " ".join(w)
def takes(d, k): return sorted(glob.glob(f"{d}/{k}_*.wav"))
def expect(e): return .45 + len(words(e["say"])) * .36 + e["say"].count(".") * .12
if __name__ == "__main__":
    d = sys.argv[2]; os.makedirs(d, exist_ok=True); cf = d + "/checked.json"; C = json.load(open(cf)) if os.path.exists(cf) else {}
    def good(e, f):
        c = C.get(os.path.basename(f)); return c and c["words"] >= (.88 if len(words(e["say"])) > 3 else .99) and .22 + .07 * len(words(e["say"])) < c["secs"] < expect(e) * 1.9 + .4
    if sys.argv[1] == "say":
        import torch, soundfile as sf
        from qwen_tts import Qwen3TTSModel
        torch.set_num_threads(4); n = int((opt("n") or ["2"])[0]); V, K = opt("voice"), opt("key")
        todo = []
        for e in L:
            if V and e["voice"] not in V or K and e["key"] not in K: continue
            have = takes(d, e["key"])
            if any(good(e, f) for f in have) and not K: continue
            todo += [(e, len(have) + i) for i in range(n - (len(have) if not C else 0) if not C else n)]
        todo.sort(key=lambda x: expect(x[0])); print(len(todo), "takes to say", flush=True)
        m = Qwen3TTSModel.from_pretrained(M + "base", device_map="cpu", dtype=torch.bfloat16); P = {}
        # the library turns the whole reference back into sound before every line, to throw it away: only its last two seconds
        # are needed to lead in (the rest is filled with silence, so its own cut lands where it should), a few lines at a time
        import numpy as np
        tok = m.model.speech_tokenizer; whole = tok.decode; lead = []
        def decode(items):
            out = []
            for i in range(0, len(items), 6):
                part = items[i:i + 6]; drop = [max(0, r - 25) for r in lead[i:i + 6]]
                w, sr = whole([{"audio_codes": x["audio_codes"][k:]} for x, k in zip(part, drop)])
                for x, k, a in zip(part, drop, w): out.append(np.concatenate([np.zeros(int(round(len(a) / max(1, x["audio_codes"].shape[0] - k) * k)), a.dtype), a]))
            return out, sr
        tok.decode = decode
        for k0 in range(0, len(todo), 24):
            b = todo[k0:k0 + 24]; t = time.time(); torch.manual_seed(500 + k0 + 7919 * b[0][1])
            for e, _ in b:
                r = f"{e['voice']}_{e['mood']}"
                if r not in P: P[r] = m.create_voice_clone_prompt(ref_audio=f"{H}/refs/{r}.flac", ref_text=REF[r])[0]
            lead[:] = [P[f"{e['voice']}_{e['mood']}"].ref_code.shape[0] for e, _ in b]
            w, sr = m.generate_voice_clone(text=[e["say"] for e, _ in b], language=["English"] * len(b), voice_clone_prompt=[P[f"{e['voice']}_{e['mood']}"] for e, _ in b],
                                           max_new_tokens=int(max(expect(e) for e, _ in b) * 1.9 * 12.5) + 16)
            for (e, i), a in zip(b, w): sf.write(f"{d}/{e['key']}_{i}.wav", a, sr)
            print(f"{k0 + len(b)}/{len(todo)}  {sum(map(len, w)) / sr:.0f} s of voice in {time.time() - t:.0f} s", flush=True)
    elif sys.argv[1] == "check":
        import librosa, fx
        from faster_whisper import WhisperModel
        asr = WhisperModel(M + "asr", device="cpu", compute_type="int8", cpu_threads=4)
        for e in L:
            for f in takes(d, e["key"]):
                n = os.path.basename(f)
                if n in C: continue
                a = librosa.load(f, sr=fx.SR)[0]
                try: a = fx.trim(a)
                except Exception: C[n] = {"words": 0, "secs": 0, "heard": ""}; continue
                import numpy as np
                x = np.pad(librosa.resample(a, orig_sr=fx.SR, target_sr=16000), 4000)
                best = (0, "")
                for hint in (None, e["say"]):                                       # (one word on its own is hard to make out: told what to expect, does it hear it?)
                    s = " ".join(g.text for g in asr.transcribe(x, language="en", beam_size=3, initial_prompt=hint, condition_on_previous_text=False)[0])
                    r = right(norm(e["say"]), norm(s)); best = max(best, (r - (.02 if hint else 0), s))
                    if r > .97: break
                C[n] = {"words": round(best[0] if best[0] < .97 else 1.0, 3), "secs": round(len(a) / fx.SR, 2), "heard": best[1].strip()}
            json.dump(C, open(cf, "w"))
        bad = [e for e in L if takes(d, e["key"]) and not any(good(e, f) for f in takes(d, e["key"]))]
        for e in bad: print(f"{e['key']} {e['voice']}_{e['mood']} WANTED {e['say']} HEARD", [(C[os.path.basename(f)]["heard"], C[os.path.basename(f)]["secs"]) for f in takes(d, e["key"])])
        print(len(bad), "lines with no good take")
    else:
        import librosa, fx, soundfile as sf, numpy as np
        os.makedirs(OUT, exist_ok=True); lens = {}; FIT = json.load(open(H + "/fit.json")) if os.path.exists(H + "/fit.json") else {}
        for e in L:
            t = [f for f in takes(d, e["key"]) if good(e, f)]
            if not t: print("no voice:", e["voice"], e["say"]); continue
            # the best: the words right, and nearest to the pace the line was written for
            f = min(t, key=lambda f: abs(C[os.path.basename(f)]["secs"] - min(e["secs"], expect(e) * 1.15)) + (1 - C[os.path.basename(f)]["words"]) * 3)
            a = fx.trim(librosa.load(f, sr=fx.SR)[0])
            lo, hi = LOST.get(e["line"], (0, 0)); a = a[int(lo * fx.SR):len(a) - int(hi * fx.SR)]
            if e["voice"] == "voss": a = fx.voss(a)
            want = FIT.get(e["key"], e["secs"] + .9)                                 # (fit.json: the longest it may be, where a scene can't wait)
            over = {"walkie": .26, "phone": .22, "memory": .5, "wall": .3, "hailer": .8}.get(e["fx"], .1)
            k = (len(a) / fx.SR + (over if e["key"] in FIT else 0)) / want
            if k > 1.02:
                k = min(k, 1.35 if e["key"] in FIT else 1.12); w = f"/tmp/fit_{os.getpid()}"; sf.write(w + "a.wav", a, fx.SR)
                subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", w + "a.wav", "-af", f"atempo={k:.3f}", w + "b.wav"], check=True); a = librosa.load(w + "b.wav", sr=fx.SR)[0]; os.remove(w + "a.wav"); os.remove(w + "b.wav")
            a = fx.finish(fx.fx(a, e["fx"], int(e["key"], 16) % 9999)); w = f"/tmp/bake_{os.getpid()}.wav"; sf.write(w, a, fx.SR)
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", w, "-ac", "1", "-c:a", "libvorbis", "-q:a", "5", f"{OUT}/{e['key']}.ogg"], check=True); os.remove(w); lens[e["key"]] = round(len(a) / fx.SR, 3)
        for f in glob.glob(OUT + "/*.ogg"):
            if os.path.basename(f)[:-4] not in lens: print("no line for", f)
        json.dump(lens, open(H + "/lengths.json", "w"), indent=0); print(len(lens), "voices,", round(sum(lens.values())), "s")
