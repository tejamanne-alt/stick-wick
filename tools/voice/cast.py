# (the nine main people; the smaller parts and the moods are in cast_map.py)
# casting: each voice designed from words. usage: cast.py <out> <takes> name...
import sys,time

C={
"hero":("A man of about forty. Very low, dry, worn baritone with gravel at the edges and breath in it, close to the microphone. Neutral American. A man who rarely speaks: quiet, restrained, slow, tired, with pauses; the pain is held down, never shown. Not an announcer, not theatrical.",
 "If I've been here before... someone in there knows my face. ... Close your eyes, and count to three. When you open them, I'll be closer."),
"voss":("A very deep, low bass whisper-voice of an elderly man, breathy and close to the ear, slow, velvety, with a faint dry creak at the end of each phrase. Refined European aristocrat accent. Intimate, patient, deeply sinister, never raises his voice, enjoys the silence between words.",
 "Look at you. Six years out... and you still walk like one of mine. You still lead with your heart. I taught you better. Give me your hand, son."),
"maya":("A little girl, six years old. High, small, clear child's voice, slightly breathy, a tiny lisp, bright and curious, brave but a little scared. Natural, uneven child's rhythm, real kid talking to her dad on a toy walkie-talkie. Not an adult imitating a child.",
 "Papa? I can see you! You're tiny! ... My knee hurts. I was brave. I didn't cry... a lot. Over."),
"elena":("A woman of thirty-two. Warm, soft mezzo voice with a light Spanish accent and a smile in it, intimate, close, calm, loving, a little husky, as if speaking to someone falling asleep beside her. Slow and gentle.",
 "She has your frown. ... Promise me you'll always come home. ... Welcome home."),
"silas":("A man of thirty-three. Thin, sharp, high tenor voice, cold and nasal, whispery and unstable. Bitter, sneering, jealous; words are clipped and precise, then his voice cracks with hurt and a small breathless laugh. Posh British accent, spoiled son.",
 "You're early. I wasn't finished. ... Every day of my life it was you. He'd have done it cleaner. ... Of course you don't. Nobody ever remembers the son."),
"foreman":("A huge man in his fifties. Hoarse, rough, booming chest voice ruined by cigarettes, thick working-class New York accent, slow bully, chewing the words, grinning, mocking. Loud, heavy, phlegmy.",
 "Boss wants you breathing. For now. Arms and legs are optional. ... You don't even know who you are. Do you?"),
"driver":("A man of forty-five. Fast, dry, nasal, wiry voice, Cockney London accent, chatty cab driver, sarcastic, wounded pride under the jokes, talks quickly with a sniff and a crooked smile.",
 "Remember me? I drove you. Every job, eleven years. You'd sit in the back and never say a word. ... You owe me a car."),
"handler":("A man of fifty. Smooth, polished, silky mid-range voice, a salesman or a talent agent, warm and utterly false, bright American radio charm, quick and musical, smiling the whole time.",
 "Close. So close. You always did cut it fine. ... Ten years I made you look good! You owe me a thank you."),
"warden":("A giant old gatekeeper. The deepest possible bass voice, extremely slow and hollow, like stone moving, heavy Scottish Highland accent, very few words, no emotion, long pauses.",
 "Twenty years I kept his door. ... Mind your head. ... Go on up. He's waiting. He's been waiting years."),
}
def main():
    import torch,soundfile as sf,warnings; warnings.filterwarnings("ignore")
    from qwen_tts import Qwen3TTSModel
    out,takes,names=sys.argv[1],int(sys.argv[2]),sys.argv[3:] or list(C)
    torch.set_num_threads(4)
    t=time.time(); m=Qwen3TTSModel.from_pretrained("/home/user/voice-models/design",device_map="cpu",dtype=torch.bfloat16); print("load",round(time.time()-t),flush=True)
    for n in names:
        d,x=C[n]; t=time.time(); torch.manual_seed(abs(hash(n))%9999 if False else sum(map(ord,n)))
        w,sr=m.generate_voice_design(text=[x]*takes,language="English",instruct=[d]*takes,max_new_tokens=400)
        for i,a in enumerate(w): sf.write(f"{out}/{n}_{i+1}.wav",a,sr)
        print(n,[round(len(a)/sr,1) for a in w],"s audio in",round(time.time()-t),"s",flush=True)
if __name__=="__main__": main()
