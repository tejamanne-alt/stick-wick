"""The direction: who speaks each line, in which mood, and through what (phone, walkie, a memory, a wall)."""
import re
from cast import C
D = {k: v[0] for k, v in C.items()}
# the smaller parts
D.update({
"pell": "A sixty-five year old English bank manager. Prim, dry, reedy light tenor, very precise old-fashioned Received Pronunciation, discreet, deferential, slightly quavering, unhurried.",
"clerk": "A twenty-six year old woman, a bank receptionist. Bright, clear, light voice, neutral American, professional smile that is a little too polished.",
"harrow": "A tired police detective, a man of fifty-five. Dry, nasal, gravel-edged Chicago accent, flat and sceptical, kind underneath, speaks slowly, half to himself.",
"usher": "A friendly old doorman of sixty, warm soft round voice, gentle Irish accent.",
"thuga": "A young street thug of twenty-five, rough mid-pitched voice, aggressive, cocky, thick Boston accent.",
"thugb": "A heavy, dull-witted gangster of forty, low thick throaty voice, Eastern European accent, menacing.",
"thugc": "A wiry nervous gangster of thirty, high rasping hoarse voice, South London accent, wired and mean.",
"captain": "A hard military guard captain of forty-five, sharp barking commanding voice, clipped German accent.",
})
# mood: (how it is played, what the reference says). None: the take that was chosen at the casting.
MOOD = {
"hero": {"calm": None,
  "soft": ("Now he is speaking to his little daughter: hushed, tender, warm, a smile through exhaustion, reassuring her, very close to the microphone.", "I'm here, sweetheart. I'm coming for you. Stay where you are, and keep quiet for me. It's going to be all right."),
  "strain": ("Now he is hurt and overwhelmed: voice cracking, breath shaking, barely getting the words out, fighting tears.", "No... no, that wasn't... I didn't... Oh God. Elena. I was too late."),
  "anger": ("Now he is furious: low and hard, teeth clenched, the voice raised, demanding an answer.", "Tell me who I am. Who sent you? Look at me when I'm talking to you! Where is she?")},
"voss": {"calm": None,
  "anger": ("Now the tenderness is gone: cold fury, a low bass growl, heavy and hard, every word bitten off, rising to one hoarse, thunderous command.", "Enough. You were nothing when I found you. Nothing! Give it to me. Then die, with empty hands."),
  "broken": ("Now he is a grieving father: a deep, winded, trembling murmur, hardly above a whisper, all pride gone, long breaths.", "I know. And I still loved him. He was my boy. That's what fathers do. Give me your hand, son.")},
"maya": {"calm": None,
  "scared": ("Now she is frightened and whispering into the walkie so nobody hears, voice trembling, little breaths.", "Papa? The bad men came. There was a big bang, and I hid. I was so quiet. Please hurry, Papa."),
  "shout": ("Now she is shouting with all her might, thrilled and urgent, calling across a playground.", "Papa! Papa, I see you! Look out! Get him, Papa! You're so high! Higher!"),
  "sad": ("Now she is quiet and sleepy, soft and a little sad, trusting, asking her dad something important.", "Papa? Did you find Mama? Mama said you'd always come home. I know you're not bad. You're my papa.")},
"elena": {"calm": None,
  "happy": ("Now she is laughing and delighted, teasing him, overjoyed, almost out of breath.", "You're soaked! You'll catch a cold, you know! Yes... yes! Of course, yes!")},
"silas": {"calm": None,
  "anger": ("Now he explodes: shouting, shrill and cracking with years of jealousy.", "You taught all of us! Then you just left! You left us with him! It was always you!")},
"foreman": {"calm": None},
"driver": {"calm": None,
  "weak": ("Now he is beaten, lying on the wet street, short of breath, coughing, still smirking, quieter and slower.", "Ha... ask him yourself. You two go way back. You'll want to go home first. You'll see what's waiting.")},
"handler": {"calm": None,
  "shout": ("Now the charm snaps: he is yelling, indignant, voice rising.", "Ten years I made you look good! Ten years! You owe me everything, you hear me? You owe me a thank you!"),
  "weak": ("Now he is beaten and giving in: winded, in pain, low and hurried, the charm in tatters.", "All right, all right. Kessel Hill. The old fort. He won't hurt her, she was only the bait.")},
"warden": {"calm": None,
  "weak": ("Now he is dying: a hollow whisper, long broken breaths.", "Boss falls... the hill burns. Go on up. He's waiting. He's been waiting years.")},
"pell": {"calm": ("", "We haven't seen you in a long time, sir. This way, if you please. Your instructions are still in place, sir.")},
"clerk": {"calm": ("", "Good morning, and welcome to Meridian Trust. How can I help you today? Of course. Someone will take you down."),
  "whisper": ("Now she is whispering into a telephone behind her hand, nervous, hurried, frightened of being overheard.", "Yes, sir. He's here. He's opening it now. No, he didn't see me. He's leaving with it.")},
"harrow": {"calm": ("", "I've been looking for you a long time. Half of those men are in pieces. You wouldn't know anything about that, would you?")},
"usher": {"calm": ("", "Morning, sir. Mind the step, now. Lovely day for it. In you go.")},
"thuga": {"calm": ("", "He's awake. Easy, boss wants him breathing. Put him back in the chair. Go on, show us what you've got."),
  "shout": ("Shouting in the middle of a fight, out of breath.", "Get him! Get behind him! Box him in! He's only one man! Come on, take his back!")},
"thugb": {"calm": ("", "The book. Hand it over. Have it your way. He wants it off your body. Stay down this time."),
  "shout": ("Bellowing in the middle of a fight.", "The book! Get the book! Take it off his body! The boss is watching!")},
"thugc": {"calm": ("", "He's different, this one. Who are you, eh? Bag the rest, quick, before the police come back."),
  "shout": ("Yelling in the middle of a fight, frantic.", "One man! He's one man! Other side, now! Go round! The chair goes to whoever gets him!")},
"captain": {"calm": ("", "He is in. Close the gate. Nobody touches the girl. Everybody touches him. Every man to the wall, now!")},
}
def has(l, *w): return any(x in l for x in w)
THUGS = ("thuga", "thugb", "thugc")
def direct(e):
    """Fills in e: voice, mood, fx, say (what the voice is given to read)."""
    w, l = e["who"], e["line"]; at = " ".join(e["at"])
    v, m, fx = "hero", "calm", "dry"
    if w == "YOU":
        if has(l, "sweetheart", "Papa", "I'm here", "hopscotch", "Are you hurt", "Where are you now", "I'm coming for you", "I see you", "Later. I'll", "I'm coming up", "thunder", "The storm's over", "When we hear", "Not any more.", "I'll practise",
               "That's the battery", "Turn it on only", "two clicks", "Two clicks", "Over and out", "Did you hear that", "Right under it", "Don't drink", "Let's go home", "Maya. The door", "...Always.", "I came home.", "...Coming.", "Your car.") and l not in ("Your car. I'm borrowing it.", "I was."): m = "soft"
        if l in ("Then I'll keep the other.", "I'm hers.", "I have a daughter.", "...And a little girl."): m = "soft"
        if has(l, "...No.", "No... no", "No...  no", "That wasn't", "...Where...?", "Rope...", "...I'm home.", "...Elena.", "...Maya.", "Elena.", "...Where are you, sweetheart") and not has(l, "Your boy"): m = "strain"
        if has(l, "WHO SENT", "What do you want from me", "What book? What old", "Look at me.", "Where is my daughter", "Let her go", "Who is V?", "All of you.", "No. We're not.", "And I killed him", "Where's the van", "What's waiting at home", "Why Elena"): m = "anger"
        if l == "I'm out, Voss.": fx = "memory"
    elif w in ("VOSS", "PHONE", "VOSS MEMORY", "VOICE, FROM THE TOWER"):
        v = "voss"; fx = {"PHONE": "phone", "VOSS MEMORY": "memory", "VOICE, FROM THE TOWER": "walkie"}.get(w, "dry")
        if has(l, "Silas!", "Enough of the old", "die with empty hands", "Bring them to me", "Give it to me."): m = "anger"
        if has(l, "I still loved him", "Give me your hand", "...Good boy.", "...What are you doing", "...Silas?", "We're the same", "So here we are"): m = "broken"
        if l.startswith("Bring them to me"): fx = "memory"
    elif w in ("WALKIE", "MAYA"):
        v = "maya"; fx = "walkie" if w == "WALKIE" else "dry"
        if has(l, "bad men", "Mama gave me the walkie", "big bang", "so quiet", "found me with", "dropped my ribbon", "lots of shouting", "I can't... hear", "...pa?", "...Papa?", "In a van", "The cane man is taking", "big room", "light is blinking", "Can we go home"): m = "scared"
        if has(l, "PAPA", "Papa!", "hurry!", "HIGHER", "Higher", "Get him", "Look!", "hungry!", "Only two!", "One! It was", "That was loud", "I'll count", "heard it together", "I can see you!"): m = "shout"
        if has(l, "did you find Mama", "She'll be worried", "bad man", "used to be like him", "caterpillars", "good one", "You're my papa", "music box", "you came", "always come home", "So Mama can hear", "When will you come"): m = "sad"
        if l == "Papa! Look!": fx = "memory"
    elif w == "HER":
        v = "elena"; fx = "memory"
        if has(l, "soaked", "YES!"): m = "happy"
    elif w == "THE CLEANER":
        v = "silas"
        if has(l, "taught all of us"): m = "anger"
        if l == "Alive. She's leverage. That's all you get.": m = "calm"
    elif w == "THE FOREMAN": v = "foreman"
    elif w == "THE DRIVER":
        v = "driver"
        if has(l, "Ha...", "go home first", "You'll see", "We got there", "never say a word"): m = "weak"
    elif w == "THE HANDLER":
        v = "handler"
        if has(l, "look good!"): m = "shout"
        elif has(l, "Kessel", "won't hurt", "off the street", "killed Silas"): m = "weak"
    elif w == "THE WARDEN":
        v = "warden"
        if has(l, "Go on up", "Boss falls"): m = "weak"
    elif w == "MR. PELL": v = "pell"
    elif w == "CLERK": v = "clerk"; m = "whisper" if "Mr. V" in l else "calm"
    elif w == "DETECTIVE HARROW": v = "harrow"
    elif w == "GUARD" and "Morning" in l: v = "usher"
    elif w in ("VOICE, FROM THE WALLS", "VOICE, FROM ABOVE"): v = "captain"; fx = "hailer"
    else:                                                   # one of Voss's men: the same line is always the same man
        v = THUGS[int(e["key"], 16) % 3]
        if w.startswith("VOICE, BEYOND"): fx = "wall"; v = "thuga" if has(l, "waking", "Dead,") else "thugb"
        if w == "VOICE, UPSTAIRS": v = "thugc"; fx = "wall"
        if w == "VOICE, IN THE VAN": v = "thugb"; fx = "walkie"
        if w == "MAN": v = "thugb"
        if "Who ARE you" in l or "different" in l: v = "thugc"
        if l.startswith(("The book. Hand", "Have it your way")): v = "thugb"
        if has(l, "!") and w in ("THUG", "GUARD") : m = "shout"
        if "Round the back" in l or "Other side" in l or "I've got the front" in l: m = "shout"
    say = l.replace("\"", "").replace("“", "").replace("”", "")
    for a, b in (("— V.", "Vee."), ("Mr. V...", "Mr. Vee..."), ("Mr. V.", "Mr. Vee."), ("V wants it", "Vee wants it"), ("who the hell is V?", "who the hell is Vee?"), ("Whoever V is", "Whoever Vee is"), ("what V wants", "what Vee wants"),
                 ("Who is V?", "Who is Vee?"), ("signed... V.", "signed... Vee."), ("...V.", "Vee."), ("Papa... I can't... hear y—", "Papa, I can't hear you."), ("E. — always. Who is E...?", "E, always. Who is E?"), ("They'll come for E.", "They'll come for E."), ("four-one-seven", "four one seven"),
                 ("WHO SENT YOU?", "Who sent you?"), ("ONE MAN!", "One man!"), ("Who ARE you", "Who are you"), ("PAPA!", "Papa!"), ("LOOK OUT!", "Look out!"), ("HIGHER!", "Higher!"), ("LEFT!", "left!"), ("YES!", "yes!"), ("went kssh", "went ksshh"), ("...pa? ...Papa?", "Papa? Papa?")):
        say = say.replace(a, b)
    say = re.sub(r"^\.\.\.\s*", "", say).replace(" ...", " ").replace("  ", " ").strip()
    e.update(voice=v, mood=m, fx=fx, say=say if re.search(r"\w", say) else "")
    if m not in MOOD[v]: raise SystemExit(f"{v} has no mood {m}: {l}")
