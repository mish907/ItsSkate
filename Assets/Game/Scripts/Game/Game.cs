using UnityEngine;
using UnityEngine.Rendering;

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
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 45f;

            SetupLighting();
            city = CityBuilder.Build();

            controls = gameObject.AddComponent<SkateControls>();
            skater = new GameObject("Skater").AddComponent<Skater>();
            skater.Init(this, controls, score);
            SetupCamera();
            hud = gameObject.AddComponent<Hud>();
            hud.Init(skater, score, controls);
            controls.hud = hud;

            score.Banked += (pts, text) => hud.Flash("+" + pts.ToString("N0"), text, new Color(1f, 0.85f, 0.3f));
            RespawnAtSpot();

            if (PlayerPrefs.GetInt("seenHelp", 0) == 0) OpenHelp();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Update()
        {
            ControlFrame f = controls.Current;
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
            if (f.Reset) RespawnAtSpot();
            if (f.NextSpot)
            {
                spot = (spot + 1) % city.Spots.Count;
                RespawnAtSpot();
                hud.Flash(city.Spots[spot].Name, "", Color.white);
            }
            if (f.CameraToggle)
            {
                skateCam.lowMode = !skateCam.lowMode;
                hud.Flash(skateCam.lowMode ? "Low camera" : "High camera", "", Color.white);
            }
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
            hud.SpotName = s.Name;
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
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sunGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.64f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.47f, 0.49f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.28f, 0.25f);

            var sky = Resources.Load<Material>("FlickCity_Sky");
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 330f;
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
            if (RenderSettings.skybox != null) cam.clearFlags = CameraClearFlags.Skybox;
            else
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.6f, 0.75f, 0.9f);
            }
            skateCam = cam.gameObject.AddComponent<SkateCamera>();
            skateCam.target = skater;
        }
    }
}
