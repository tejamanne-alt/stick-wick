#!/usr/bin/env python3
"""The reference recordings every line is spoken from, one per voice and mood: refs/<voice>_<mood>.flac + refs/refs.json.
refs.py takes <dir>  : three tries of each (the voice designed from its words + the mood)
refs.py choose <dir> : for each, the try that says the words and is closest to the chosen voice (its calm take)"""
import sys, os, json, re, difflib, warnings; warnings.filterwarnings("ignore")
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H)
from cast_map import D, MOOD
from cast import C
CHOSEN = {"hero": 1, "voss": 3, "maya": 1, "elena": 1, "silas": 2, "foreman": 1, "driver": 1, "handler": 1, "warden": 2}
# picked by ear of the pitch (a man's voice that came out a woman's, a banker in Voss's register), over the first choice
PICK = {"thuga_calm": 0, "thuga_shout": 2, "captain_calm": 0, "pell_calm": 0, "clerk_calm": 2, "clerk_whisper": 1, "voss_broken": 2}
M = "/home/user/voice-models/"
JOBS = [(v, m, *MOOD[v][m]) for v in MOOD for m in MOOD[v] if MOOD[v][m]]
def words(t): return re.sub(r"[^a-z' ]", " ", t.lower().replace("’", "'")).split()
def right(a, b): return difflib.SequenceMatcher(None, words(a), words(b)).ratio()
def emb(m, f):
    e = m.create_voice_clone_prompt(ref_audio=f, ref_text=None, x_vector_only_mode=True)[0].ref_spk_embedding.float().flatten().numpy()
    return e / (e @ e) ** .5
if __name__ == "__main__":
    import torch, soundfile as sf
    from qwen_tts import Qwen3TTSModel
    d = sys.argv[2]; os.makedirs(d, exist_ok=True); torch.set_num_threads(4)
    if sys.argv[1] == "takes":
        m = Qwen3TTSModel.from_pretrained(M + "design", device_map="cpu", dtype=torch.bfloat16)
        import time
        todo = [(v, mo, how, say, i) for v, mo, how, say in JOBS for i in range(3) if (v == "voss") == ("voss" in sys.argv[3:]) if not os.path.exists(f"{d}/{v}_{mo}_{i}.wav")]
        todo.sort(key=lambda x: len(x[3]))
        for k in range(0, len(todo), 6):
            b = todo[k:k + 6]; t = time.time(); torch.manual_seed(1000 + k)
            w, sr = m.generate_voice_design(text=[x[3] for x in b], language="English", instruct=[(D[x[0]] + " " + x[2]).strip() for x in b], max_new_tokens=260)
            for x, a in zip(b, w): sf.write(f"{d}/{x[0]}_{x[1]}_{x[4]}.wav", a, sr)
            print(f"{k + len(b)}/{len(todo)}  {sum(len(a) for a in w) / sr:.0f} s of voice in {time.time() - t:.0f} s", flush=True)
    else:
        import librosa
        from faster_whisper import WhisperModel
        asr = WhisperModel(M + "asr", device="cpu", compute_type="int8", cpu_threads=4)
        m = Qwen3TTSModel.from_pretrained(M + "base", device_map="cpu", dtype=torch.bfloat16)
        os.makedirs(H + "/refs", exist_ok=True); out = {}; base = {}
        for v, n in CHOSEN.items():
            a, sr = sf.read(f"{H}/cast/{v}_{n}.flac"); sf.write(f"{H}/refs/{v}_calm.flac", a, sr)
            out[f"{v}_calm"] = re.sub(r"\s*\.\.\.\s*(?=[A-Z])", " ", C[v][1]); base[v] = emb(m, f"{H}/refs/{v}_calm.flac")
        for v, mo, how, say in sorted(JOBS, key=lambda j: j[1] != "calm"):
            best = None
            for i in range(3):
                f = f"{d}/{v}_{mo}_{i}.wav"; a = librosa.load(f, sr=16000)[0]
                t = " ".join(x.text for x in asr.transcribe(a, language="en")[0]); r = right(say, t); e = emb(m, f)
                if v in base: s = float(e @ base[v])
                else: s = -max(float(e @ b) for b in base.values())                    # a new voice: the least like anyone else's
                sc = (min(r, 0.9) * 2 + s, i, r, s, e)
                print(f"  {v}_{mo} {i}: words {r:.2f} voice {s:.2f} {len(a) / 16000:.1f}s")
                if PICK.get(f"{v}_{mo}", i) == i and (best is None or sc[0] > best[0]): best = sc
            a, sr = sf.read(f"{d}/{v}_{mo}_{best[1]}.wav"); sf.write(f"{H}/refs/{v}_{mo}.flac", a, sr); out[f"{v}_{mo}"] = say
            if v not in base: base[v] = best[4]
            print(f"{v}_{mo}: try {best[1]}, words {best[2]:.2f}, voice {best[3]:.2f}", flush=True)
        json.dump(out, open(H + "/refs/refs.json", "w"), indent=0)
