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
        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            var path = assetPath.Replace('\\', '/');
            var imp = (AudioImporter)assetImporter;
            if (path.Contains("/Resources/Voice/"))
            {
                // the spoken lines: hundreds of them, one heard at a time, so each stays small in memory till it's spoken
                var v = imp.defaultSampleSettings;
                v.compressionFormat = AudioCompressionFormat.Vorbis;
                v.quality = 0.6f;
                v.loadType = AudioClipLoadType.CompressedInMemory;
                v.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                imp.defaultSampleSettings = v;
                imp.forceToMono = true;
                imp.loadInBackground = false;
                return;
            }
            if (!path.Contains("/Resources/Audio/")) return;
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
