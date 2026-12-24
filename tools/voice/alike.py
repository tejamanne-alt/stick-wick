# how alike two voices are, by the voice model's own speaker fingerprint (1 = the same person)
import glob,torch,numpy as np,warnings,librosa; warnings.filterwarnings("ignore")
from qwen_tts import Qwen3TTSModel
m=Qwen3TTSModel.from_pretrained("/home/user/voice-models/base",device_map="cpu",dtype=torch.bfloat16)
fs=sorted(glob.glob("cast/*.wav")); E=[]
for f in fs:
    p=m.create_voice_clone_prompt(ref_audio=f,ref_text=None,x_vector_only_mode=True)[0]
    e=p.ref_spk_embedding.float().flatten().numpy(); E.append(e/np.linalg.norm(e))
E=np.array(E); E0=E-E.mean(0); E0/=np.linalg.norm(E0,axis=1,keepdims=True); S=E0@E0.T
n=[f.split("/")[-1][:-4] for f in fs]
for i,a in enumerate(n):
    o=[(S[i,j],n[j]) for j in range(len(n)) if n[j].split("_")[0]!=a.split("_")[0]]; own=[S[i,j] for j in range(len(n)) if j!=i and n[j].split("_")[0]==a.split("_")[0]]
    print(f"{a:10s} own other take {own[0]:.2f} | closest others "+", ".join(f"{y} {x:.2f}" for x,y in sorted(o,reverse=True)[:3]))
