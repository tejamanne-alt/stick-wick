using UnityEditor;
using UnityEngine;

namespace ProjectInk.EditorTools
{
    /// <summary>Import settings for the sound bank (Resources/Audio): one-shots decompress on
    /// load so they play on the exact frame; the long ambience loops stream from disk; the
    /// recap's five-minute score stays compressed in memory (decoded as it plays: decompressed
    /// whole it would be about 28 MB, decoded on the main thread as it loads; it can still be
    /// sought, which THE WHOLE STORY does on every step). Vorbis throughout, which keeps the
    /// APK small.</summary>
    public class AudioImport : AssetPostprocessor
    {
        // bumped when the rules change, so Unity imports the sound bank again by them
        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Audio/")) return;
            var imp = (AudioImporter)assetImporter;
            bool loop = assetPath.Contains("/amb_");
            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = loop ? 0.5f : 0.7f;
            bool longCue = assetPath.Contains("/music_recap");
            s.loadType = loop ? AudioClipLoadType.Streaming : longCue ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            imp.defaultSampleSettings = s;
            imp.forceToMono = !loop;
            imp.loadInBackground = loop;
        }
    }
}
