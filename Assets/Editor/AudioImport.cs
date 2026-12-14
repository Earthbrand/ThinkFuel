// Import settings for Think Fuel's sounds (OrbitNorth sound standard, Dec 11 2026), so nobody has to set them by hand:
// effects are mono and decompressed on load (no lag on the first tap); music, when there is some, streams.
using UnityEditor;
using UnityEngine;

namespace ThinkFuel.EditorTools
{
    public class AudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.StartsWith("Assets/Resources/Audio/")) return;
            var imp = (AudioImporter)assetImporter;
            bool music = path.StartsWith("Assets/Resources/Audio/Music/");
            imp.forceToMono = !music;
            imp.loadInBackground = music;
            var s = imp.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? .6f : .7f;
            s.preloadAudioData = !music;
            imp.defaultSampleSettings = s;
        }
    }
}
