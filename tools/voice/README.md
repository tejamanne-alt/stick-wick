# Voices

Every line in the story is spoken. The game finds a line's clip by who says it and its words (`Voice.Key`), so:

**after adding or changing a line, run the steps again**; only what is new is recorded. Until then the line is subtitled, silent.

| Step | What it does |
|---|---|
| `lines.py` | reads every line out of the C# into `lines.json`, with its voice, mood, what it's heard through, and its time on screen (`cast_map.py` decides) |
| `refs.py takes / choose <dir>` | the reference recordings: a voice designed from words (`cast.py`, `cast_map.py`), one per mood (`refs/`) |
| `speak.py say <dir>` | speaks each line from its reference, two takes |
| `speak.py check <dir>` | listens to every take and compares the words |
| `speak.py bake <dir>` | the best take, through its effect (`fx.py`), to `Assets/Resources/Voice/<key>.ogg`; `lengths.json` |

**Heard through:** `phone` (thin, compressed, a crackle on the line), `walkie` (narrow, gritty, the squelch as the key's let go), `memory`,
`wall` (behind a door), `hailer` (a loudhailer off the walls). **Voss** has a treatment nobody else has: a shadow an octave
below him and a breath of whisper over him.

**In the game** (`Core/Voice.cs`): one person speaks at a time; the score and the weather step back; the subtitle stays up as long as
the voice; a scene's wait holds on till the line is done (`StoryIntro.LineHolds`); pause, lessons and SKIP are respected.
`fit.json`: lines that must be no longer than so many seconds, where a scene is cut to a clock and can't wait.

The tool: Qwen3-TTS 1.7B (VoiceDesign and Base, Apache 2.0), run locally. The voices are designed from descriptions; none is a real person's.
Needs `pip install qwen-tts soundfile faster-whisper pedalboard librosa` and ffmpeg; models in `/home/user/voice-models/{design,base,asr}`.
