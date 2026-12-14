using UnityEditor;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Import settings for the real people in Resources/Skaters (Microsoft Rocketbox avatars, MIT licence): no
    /// animation, cameras, lights or materials (HumanBody makes its own), and textures at phone size with the
    /// normal maps marked as such.
    /// </summary>
    public class HumanImport : AssetPostprocessor
    {
        const string Folder = "Assets/Game/Resources/Skaters/";

        bool Ours => assetPath.StartsWith(Folder);

        // raise this when the settings below change, so Unity imports the people again
        public override uint GetVersion() => 3;

        void OnPreprocessModel()
        {
            if (!Ours) return;
            var m = (ModelImporter)assetImporter;
            m.animationType = ModelImporterAnimationType.Generic;
            m.importAnimation = false;
            m.importCameras = false;
            m.importLights = false;
            m.importBlendShapes = false;
            m.importVisibility = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.optimizeGameObjects = false;
            m.isReadable = false;
            m.meshCompression = ModelImporterMeshCompression.Medium;
            // the normal maps need tangents
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!Ours) return;
            // some of the library's files name the skeleton Bip02
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("Bip02")) t.name = t.name.Replace("Bip02", "Bip01");
        }

        void OnPreprocessTexture()
        {
            if (!Ours) return;
            var t = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            // the face is what the camera comes closest to: it keeps the library's full size where the file has it
            t.maxTextureSize = n == "head_color" || n == "head_normal" ? 2048 : 1024;
            t.mipmapEnabled = true;
            t.textureType = n.EndsWith("_normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !n.EndsWith("_normal") && !n.EndsWith("_specular");
            t.alphaSource = n == "opacity_color" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            t.alphaIsTransparency = n == "opacity_color";
            t.anisoLevel = 2;
        }
    }
}
