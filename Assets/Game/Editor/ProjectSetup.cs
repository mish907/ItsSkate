using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Sets the project up the first time Unity opens it, so nothing has to be done by hand:
    /// the main scene, the build scene list, the materials the Android build needs, the Universal
    /// Render Pipeline and its settings, linear colour space, and the Android player settings
    /// (landscape, ARM64, IL2CPP).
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
        const string CharacterMatPath = ResourcesDir + "/FlickCity_Character.mat";
        const string SettingsDir = "Assets/Game/Settings";
        const string PipelinePath = SettingsDir + "/FlickCity_URP.asset";
        const string HighRendererPath = SettingsDir + "/FlickCity_URP_High.asset";
        const string LowRendererPath = SettingsDir + "/FlickCity_URP_Low.asset";
        const string PostDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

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
            EnsurePipeline();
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
                var m = new Material(world != null ? world : Shader.Find("Universal Render Pipeline/Lit")) { name = "FlickCity_Base" };
                m.SetFloat("_Glossiness", 0.1f);
                AssetDatabase.CreateAsset(m, BaseMatPath);
            }
            else if (world != null && baseMat.shader != world)
            {
                baseMat.shader = world;
                EditorUtility.SetDirty(baseMat);
            }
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

        // The Universal Render Pipeline, set up for a phone: HDR, soft sun shadows in four cascades, no extra
        // lights, one reflection probe. Two renderers: 0 (High) with ambient occlusion, 1 (Low) without. The game
        // picks the renderer for the Gfx setting and changes the shadows and anti-aliasing at runtime.
        static void EnsurePipeline()
        {
            EnsureFolder(SettingsDir);
            UniversalRendererData high = EnsureRenderer(HighRendererPath, true);
            UniversalRendererData low = EnsureRenderer(LowRendererPath, false);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create(high);
                AssetDatabase.CreateAsset(asset, PipelinePath);
            }

            var so = new SerializedObject(asset);
            SerializedProperty list = so.FindProperty("m_RendererDataList");
            list.arraySize = 2;
            list.GetArrayElementAtIndex(0).objectReferenceValue = high;
            list.GetArrayElementAtIndex(1).objectReferenceValue = low;
            Set(so, "m_DefaultRendererIndex", 0);
            Set(so, "m_SupportsHDR", true);
            Set(so, "m_MSAA", (int)MsaaQuality._4x);
            Set(so, "m_RenderScale", 1f);
            Set(so, "m_RequireDepthTexture", false);
            Set(so, "m_RequireOpaqueTexture", false);
            Set(so, "m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel);
            Set(so, "m_MainLightShadowsSupported", true);
            Set(so, "m_MainLightShadowmapResolution", (int)UnityEngine.Rendering.Universal.ShadowResolution._2048);
            Set(so, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.Disabled);
            Set(so, "m_ReflectionProbeBlending", false);
            Set(so, "m_ReflectionProbeBoxProjection", false);
            Set(so, "m_ReflectionProbeAtlas", false);
            Set(so, "m_ShadowDistance", 70f);
            Set(so, "m_ShadowCascadeCount", 4);
            // the first cascade covers the nearest 3 m: sharp shadows on and under the skater
            so.FindProperty("m_Cascade4Split").vector3Value = new Vector3(0.04f, 0.13f, 0.38f);
            Set(so, "m_CascadeBorder", 0.15f);
            Set(so, "m_SoftShadowsSupported", true);
            Set(so, "m_SoftShadowQuality", (int)UnityEngine.Rendering.Universal.SoftShadowQuality.Medium);
            Set(so, "m_SupportsLightCookies", false);
            Set(so, "m_SupportDataDrivenLensFlare", false);
            Set(so, "m_SupportScreenSpaceLensFlare", false);
            Set(so, "m_ColorGradingMode", (int)ColorGradingMode.HighDynamicRange);
            Set(so, "m_UseAdaptivePerformance", false);
            Set(so, "m_EnableLODCrossFade", false);
            so.ApplyModifiedPropertiesWithoutUndo();

            if (GraphicsSettings.defaultRenderPipeline != asset) GraphicsSettings.defaultRenderPipeline = asset;
        }

        static UniversalRendererData EnsureRenderer(string path, bool ambientOcclusion)
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostDataPath);
                AssetDatabase.CreateAsset(data, path);
            }
            else if (data.postProcessData == null)
            {
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostDataPath);
                EditorUtility.SetDirty(data);
            }

            var ssao = data.rendererFeatures.Find(f => f is ScreenSpaceAmbientOcclusion) as ScreenSpaceAmbientOcclusion;
            if (ambientOcclusion && ssao == null)
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "Ambient Occlusion";
                AssetDatabase.AddObjectToAsset(ssao, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long id);
                var so = new SerializedObject(data);
                SerializedProperty features = so.FindProperty("m_RendererFeatures");
                SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
                features.arraySize++;
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = ssao;
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (ssao != null)
            {
                // soft contact shadows where things meet: in corners, under benches, round the skater's feet
                var so = new SerializedObject(ssao);
                Set(so, "m_Settings.Intensity", 1.4f);
                Set(so, "m_Settings.Radius", 0.3f);
                Set(so, "m_Settings.DirectLightingStrength", 0.2f);
                Set(so, "m_Settings.Falloff", 60f);
                Set(so, "m_Settings.Downsample", true);
                Set(so, "m_Settings.Source", 1);        // depth and normals
                Set(so, "m_Settings.AOMethod", 0);      // blue noise
                Set(so, "m_Settings.Samples", 1);       // medium
                Set(so, "m_Settings.BlurQuality", 1);   // gaussian
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return data;
        }

        static void Set(SerializedObject so, string name, bool value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
            else Debug.LogWarning("[Flick City] No setting " + name + " on " + so.targetObject.name);
        }

        static void Set(SerializedObject so, string name, int value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.intValue = value;
            else Debug.LogWarning("[Flick City] No setting " + name + " on " + so.targetObject.name);
        }

        static void Set(SerializedObject so, string name, float value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
            else Debug.LogWarning("[Flick City] No setting " + name + " on " + so.targetObject.name);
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
