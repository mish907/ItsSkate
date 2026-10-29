using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Sets the project up the first time Unity opens it, so nothing has to be done by hand:
    /// the main scene, the build scene list, the materials the Android build needs,
    /// linear colour space, and the Android player settings (landscape, ARM64, IL2CPP).
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Game/Scenes/Main.unity";
        public const string ProductName = "Flick City";
        public const string AppId = "com.misha.flickcity";
        const string ResourcesDir = "Assets/Game/Resources";
        const string BaseMatPath = ResourcesDir + "/FlickCity_Base.mat";
        const string SkyMatPath = ResourcesDir + "/FlickCity_Sky.mat";
        const string PostMatPath = ResourcesDir + "/FlickCity_Post.mat";
        const string CharacterMatPath = ResourcesDir + "/FlickCity_Character.mat";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () => Run(false);
        }

        [MenuItem("Flick City/Run Project Setup Again", priority = 20)]
        static void RunFromMenu() => Run(true);

        /// <summary>For the command line: -executeMethod FlickCity.EditorTools.ProjectSetup.RunBatch</summary>
        public static void RunBatch() => Run(false);

        public static void Run(bool force)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureFolder("Assets/Game/Scenes");
            EnsureFolder(ResourcesDir);
            EnsureMaterials();
            EnsureScene();
            // Realistic lighting needs linear colour space (the default is gamma).
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            if (force || PlayerSettings.productName != ProductName) ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // Materials saved in Resources make sure their shaders end up in the phone build.
        static void EnsureMaterials()
        {
            Shader world = Shader.Find("FlickCity/World");
            var baseMat = AssetDatabase.LoadAssetAtPath<Material>(BaseMatPath);
            if (baseMat == null)
            {
                var m = new Material(world != null ? world : Shader.Find("Standard")) { name = "FlickCity_Base" };
                m.SetFloat("_Glossiness", 0.1f);
                AssetDatabase.CreateAsset(m, BaseMatPath);
            }
            else if (world != null && baseMat.shader != world)
            {
                baseMat.shader = world;
                EditorUtility.SetDirty(baseMat);
            }
            Shader post = Shader.Find("Hidden/FlickCity/Post");
            if (post != null && AssetDatabase.LoadAssetAtPath<Material>(PostMatPath) == null)
                AssetDatabase.CreateAsset(new Material(post) { name = "FlickCity_Post" }, PostMatPath);
            Shader character = Shader.Find("FlickCity/Character");
            if (character != null && AssetDatabase.LoadAssetAtPath<Material>(CharacterMatPath) == null)
                AssetDatabase.CreateAsset(new Material(character) { name = "FlickCity_Character" }, CharacterMatPath);
            if (AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath) == null)
            {
                Shader s = Shader.Find("Skybox/Procedural");
                if (s != null)
                {
                    var sky = new Material(s) { name = "FlickCity_Sky" };
                    sky.SetFloat("_SunSize", 0.035f);
                    sky.SetFloat("_AtmosphereThickness", 0.9f);
                    sky.SetColor("_SkyTint", new Color(0.52f, 0.62f, 0.78f));
                    sky.SetColor("_GroundColor", new Color(0.42f, 0.42f, 0.42f));
                    sky.SetFloat("_Exposure", 1.25f);
                    AssetDatabase.CreateAsset(sky, SkyMatPath);
                }
            }
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Scene active = SceneManager.GetActiveScene();
                if (active.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Game").AddComponent<Game>();

                // Fog and sky are saved in the scene so the build keeps their shader variants.
                RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
                RenderSettings.fogStartDistance = 90f;
                RenderSettings.fogEndDistance = 330f;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[Flick City] Created " + ScenePath);
            }

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Length != 1 || scenes[0].path != ScenePath || !scenes[0].enabled)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            // Open it, so pressing Play starts the game straight away.
            if (!Application.isBatchMode && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                EditorSceneManager.OpenScene(ScenePath);
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Misha";
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            Debug.Log("[Flick City] Player settings applied (Android: landscape, ARM64, IL2CPP, " + AppId + ")");
        }
    }
}
