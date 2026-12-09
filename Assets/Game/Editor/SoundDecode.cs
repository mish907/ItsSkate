using System.IO;
using UnityEditor;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Step 2 of the sound pipeline (see Tools/sounds/README.md): decodes the downloaded Freesound previews in
    /// Tools/sounds/raw (*.ogg) to 32-bit float WAVs in Tools/sounds/wav, which Tools/sounds/cut.py turns into the
    /// game's clips. Batch only: -executeMethod FlickCity.EditorTools.SoundDecode.RunBatch
    /// </summary>
    public static class SoundDecode
    {
        public static void RunBatch()
        {
            const string tmp = "Assets/_SoundDecode";
            Directory.CreateDirectory(tmp);
            Directory.CreateDirectory("Tools/sounds/wav");
            foreach (string f in Directory.GetFiles("Tools/sounds/raw", "*.ogg")) File.Copy(f, Path.Combine(tmp, Path.GetFileName(f)), true);
            AssetDatabase.Refresh();
            foreach (string f in Directory.GetFiles(tmp, "*.ogg"))
            {
                string p = f.Replace(Path.DirectorySeparatorChar, '/');
                var imp = (AudioImporter)AssetImporter.GetAtPath(p);
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.PCM;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                var data = new float[clip.samples * clip.channels];
                clip.GetData(data, 0);
                Write(Path.Combine("Tools/sounds/wav", Path.GetFileNameWithoutExtension(p) + ".wav"), data, clip.channels, clip.frequency);
                Debug.Log("[decode] " + p + " " + clip.length + "s " + clip.channels + "ch " + clip.frequency);
            }
            AssetDatabase.DeleteAsset(tmp);
            EditorApplication.Exit(0);
        }

        static void Write(string path, float[] d, int ch, int rate)
        {
            using var w = new BinaryWriter(File.Create(path));
            w.Write("RIFF".ToCharArray()); w.Write(36 + d.Length * 4); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)3); w.Write((short)ch); w.Write(rate);
            w.Write(rate * ch * 4); w.Write((short)(ch * 4)); w.Write((short)32);
            w.Write("data".ToCharArray()); w.Write(d.Length * 4);
            foreach (float v in d) w.Write(v);
        }
    }
}
