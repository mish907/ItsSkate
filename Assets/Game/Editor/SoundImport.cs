using UnityEditor;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Import settings for the recorded skate sounds in Resources/Sounds (CC0, see Tools/sounds/CREDITS.md):
    /// mono, decoded when loaded (they are short and play often), stored as ADPCM, which is small and, unlike
    /// Vorbis, keeps the loops sample-exact so they repeat without a click.
    /// </summary>
    public class SoundImport : AssetPostprocessor
    {
        const string Folder = "Assets/Game/Resources/Sounds/";

        // raise this when the settings below change, so Unity imports the sounds again
        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var a = (AudioImporter)assetImporter;
            a.forceToMono = true;
            a.loadInBackground = false;
            var s = a.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.ADPCM;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = true;
            a.defaultSampleSettings = s;
        }
    }
}
