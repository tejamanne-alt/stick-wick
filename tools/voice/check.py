# what was said, how high and how fast. usage: check.py wav...
import sys,parselmouth,numpy as np,librosa
from faster_whisper import WhisperModel
m=WhisperModel("/home/user/voice-models/asr",device="cpu",compute_type="int8",cpu_threads=2)
for f in sys.argv[1:]:
    s=parselmouth.Sound(f); p=s.to_pitch(None,55,600).selected_array["frequency"]; p=p[p>0]
    seg,_=m.transcribe(librosa.load(f,sr=16000)[0],language="en",beam_size=3); t=" ".join(x.text.strip() for x in seg)
    print(f"{f.split('/')[-1]:16s} {s.duration:5.1f}s pitch {np.median(p):4.0f} Hz ({np.percentile(p,10):.0f}-{np.percentile(p,90):.0f}) {len(t.split())/s.duration:.1f} w/s | {t}")
