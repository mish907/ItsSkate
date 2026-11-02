using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FlickCity
{
    /// <summary>
    /// Starts everything: builds the city, the skater, the camera and the HUD and wires them up.
    /// It creates itself when any scene loads, so the scene can be empty.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game Instance { get; private set; }

        City city;
        Skater skater;
        SkateCamera skateCam;
        SkateControls controls;
        Hud hud;
        CustomizeMenu menu;
        SkaterLook look;
        Light sun;
        Material skyMaterial;
        PostFX post;
        UniversalAdditionalCameraData camData;
        UniversalRenderPipelineAsset pipeline;
        int savedMsaa, savedCascades, savedShadowRes;
        float savedShadowDistance;
        bool highGraphics;
        readonly ScoreKeeper score = new ScoreKeeper();
        int spot;
        float helpOpenedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.fixedDeltaTime = 1f / 60f;
            highGraphics = PlayerPrefs.GetInt("gfx", 1) == 1;

            SetupLighting();
            city = CityBuilder.Build();
            SetupReflections();

            controls = gameObject.AddComponent<SkateControls>();
            look = SkaterLook.Load();
            skater = new GameObject("Skater").AddComponent<Skater>();
            skater.Init(this, controls, score, look);
            SetupCamera();
            ApplyGraphics();
            hud = gameObject.AddComponent<Hud>();
            hud.Init(skater, score, controls);
            controls.hud = hud;
            menu = gameObject.AddComponent<CustomizeMenu>();
            menu.Init(skater, skateCam, look);
            menu.Closed += CloseMenu;
            controls.menu = menu;

            score.Banked += (pts, text) => hud.ComboEnded(pts, text, true);
            score.Lost += text => hud.ComboEnded(0, text, false);
            RespawnAtSpot();

            if (PlayerPrefs.GetInt("seenHelp", 0) == 0) OpenHelp();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            if (skyMaterial != null)
            {
                Destroy(skyMaterial.GetTexture("_CloudTex"));
                Destroy(skyMaterial);
            }
            // the graphics setting changes the pipeline asset itself: in the editor, leave it as it was
            if (pipeline != null)
            {
                pipeline.msaaSampleCount = savedMsaa;
                pipeline.shadowCascadeCount = savedCascades;
                pipeline.mainLightShadowmapResolution = savedShadowRes;
                pipeline.shadowDistance = savedShadowDistance;
            }
        }

        void Update()
        {
            ControlFrame f = controls.Current;
            if (menu.Visible) return;
            if (hud.HelpVisible)
            {
                if (Time.unscaledTime > helpOpenedAt + 0.3f && (f.Help || f.AnyPress)) CloseHelp();
                return;
            }
            if (f.Help)
            {
                OpenHelp();
                return;
            }
            if (f.Customize)
            {
                OpenMenu();
                return;
            }
            if (f.Reset) RespawnAtSpot();
            if (f.NextSpot)
            {
                spot = (spot + 1) % city.Spots.Count;
                RespawnAtSpot();
            }
            if (f.CameraToggle)
            {
                skateCam.lowMode = !skateCam.lowMode;
                hud.Flash(skateCam.lowMode ? "Low camera" : "High camera", "", Color.white);
            }
            if (f.GraphicsToggle)
            {
                highGraphics = !highGraphics;
                PlayerPrefs.SetInt("gfx", highGraphics ? 1 : 0);
                PlayerPrefs.Save();
                ApplyGraphics();
                hud.Flash(highGraphics ? "High graphics" : "Low graphics", highGraphics ? "" : "faster on older phones", Color.white);
            }
        }

        // High: soft shadows in four cascades (the nearest one sharp enough for the skater's own shadows), 4x MSAA,
        // ambient occlusion and a finer bloom. Low is for older phones: hard shadows in two cascades,
        // FXAA, no ambient occlusion (the second renderer in the pipeline asset).
        void ApplyGraphics()
        {
            if (pipeline == null && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                pipeline = urp;
                savedMsaa = urp.msaaSampleCount;
                savedCascades = urp.shadowCascadeCount;
                savedShadowRes = urp.mainLightShadowmapResolution;
                savedShadowDistance = urp.shadowDistance;
            }
            if (pipeline != null)
            {
                pipeline.msaaSampleCount = highGraphics ? 4 : 1;
                pipeline.shadowCascadeCount = highGraphics ? 4 : 2;
                pipeline.mainLightShadowmapResolution = highGraphics ? 2048 : 1024;
                pipeline.shadowDistance = highGraphics ? 70f : 45f;
            }
            if (camData != null)
            {
                camData.SetRenderer(highGraphics ? 0 : 1);
                camData.antialiasing = highGraphics ? AntialiasingMode.None : AntialiasingMode.FastApproximateAntialiasing;
            }
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            if (sun != null) sun.shadows = highGraphics ? LightShadows.Soft : LightShadows.Hard;
            if (post != null) post.SetHigh(highGraphics);
        }

        // The Skater screen pauses the game; the skater stands where they were (or at the last flat spot).
        void OpenMenu()
        {
            hud.MenuVisible = true;
            Time.timeScale = 0f;
            menu.Open();
        }

        void CloseMenu()
        {
            hud.MenuVisible = false;
            Time.timeScale = 1f;
        }

        void OpenHelp()
        {
            hud.HelpVisible = true;
            helpOpenedAt = Time.unscaledTime;
            Time.timeScale = 0f;
        }

        void CloseHelp()
        {
            hud.HelpVisible = false;
            Time.timeScale = 1f;
            PlayerPrefs.SetInt("seenHelp", 1);
            PlayerPrefs.Save();
        }

        public void RespawnAtSpot()
        {
            City.Spot s = city.Spots[spot];
            skater.Respawn(s.Position, s.Yaw);
            skateCam.Snap();
            hud.ShowLocation(s.Name);
        }

        public void OnBail(string reason)
        {
            hud.Flash("Bail!", reason, new Color(1f, 0.42f, 0.35f));
        }

        public void OnSlam(int slam)
        {
            if (slam <= 0) return;
            bool best = slam > score.BestSlam;
            if (best) score.BestSlam = slam;
            hud.Flash("Slam " + slam.ToString("N0"), best ? "Your hardest slam yet" : "", new Color(1f, 0.6f, 0.3f));
        }

        void SetupLighting()
        {
            // A clear afternoon, low enough for long shadows. The camera renders in HDR and the
            // post-processing tone maps it, so the sun can be properly bright.
            var sunGo = new GameObject("Sun");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            sun.shadowNormalBias = 0.3f;
            sunGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.58f, 0.70f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.48f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.27f, 0.26f, 0.24f);

            // the cloudy sky, and a haze that fades the far city into its horizon (Sky sets the fog colour)
            skyMaterial = Sky.Setup(sun);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 50f;
            RenderSettings.fogEndDistance = 420f;
        }

        // One reflection of the whole city, taken at startup, for windows, rails and glossy stone.
        void SetupReflections()
        {
            QualitySettings.realtimeReflectionProbes = true;
            var go = new GameObject("Reflections");
            go.transform.position = new Vector3(0f, 6f, 20f);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 128;
            probe.size = new Vector3(480f, 160f, 540f);
            probe.hdr = true;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~(1 << 2);
            probe.shadowDistance = 0f;
            probe.RenderProbe();
        }

        void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 450f;
            cam.fieldOfView = 76f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.renderShadows = true;
            camData.dithering = true;   // hides banding in the sky
            post = cam.gameObject.AddComponent<PostFX>();
            if (RenderSettings.skybox != null) cam.clearFlags = CameraClearFlags.Skybox;
            else
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.6f, 0.75f, 0.9f);
            }
            skateCam = cam.gameObject.AddComponent<SkateCamera>();
            skateCam.target = skater;
            post.follow = skateCam;
        }
    }
}
