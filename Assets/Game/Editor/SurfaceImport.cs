using UnityEditor;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Import settings for the photo surfaces in Resources/Surfaces (ambientCG, CC0): each surface is two
    /// textures, <c>&lt;id&gt;_c</c> (sRGB colour, smoothness in alpha) and <c>&lt;id&gt;_n</c> (linear: normal xy,
    /// ambient occlusion, height). They tile, so they repeat and get mipmaps and a little anisotropic filtering.
    /// The normal pack isn't marked as a normal map: the world shader reads its four channels itself.
    /// </summary>
    public class SurfaceImport : AssetPostprocessor
    {
        const string Folder = "Assets/Game/Resources/Surfaces/";

        // raise this when the settings below change, so Unity imports the surfaces again
        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var t = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool normal = n.EndsWith("_n");
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = !normal;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = false;
            t.mipmapEnabled = true;
            t.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.maxTextureSize = 1024;
            t.textureCompression = TextureImporterCompression.Compressed;

            var android = t.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 50;
            t.SetPlatformTextureSettings(android);
        }
    }
}
