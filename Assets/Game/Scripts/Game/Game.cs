using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FlickCity
{
    /// <summary>
    /// Starts everything: builds the map (Flick City or World Spots), the skater, the camera, the HUD and the menu,
    /// and wires them up. The game opens on the menu; it pauses the game again whenever it's up (except while the
    /// skater is just standing there, so the title screen stays alive). It creates itself when any scene loads, so
    /// the scene can be empty.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game Instance { get; private set; }

        public static readonly string[] MapNames = { "Flick City", "World Spots", "MACBA Barcelona", "World Parks", "World Streets" };

        City city;
        int map;
        Skater skater;
        SkateCamera skateCam;
        SkateControls controls;
        Hud hud;
        CustomizeMenu menu;
        GameMenu gameMenu;
        Challenges challenges;
        readonly DropPieces drops = new DropPieces();   // the DROP button's park pieces
        Tutorial tutorial;
        GoalTracker goals;
        ParkEditor parkEditor;
        VideoRecorder recorder;
        MiniMap miniMap;
        ReplayRecorder replayRec;
        ReplayEditor replay;
        bool skaterFromMenu, helpFromMenu, replayFromMenu;
        ReflectionProbe reflections;
        SkaterLook look;
        Light sun;
        Material skyMaterial;
        PostFX post;
        UniversalAdditionalCameraData camData;
        UniversalRenderPipelineAsset pipeline;
        int savedMsaa, savedCascades, savedShadowRes;
        float savedShadowDistance;
        bool highGraphics;
        const float FarClip = 450f;
        readonly ScoreKeeper score = new ScoreKeeper();
        int spot;
        float helpOpenedAt;
        // the session marker: a spot of your own to come back to (MARK drops it, BACK returns to it)
        bool hasMarker;
        Vector3 markerPos;
        float markerYaw;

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
            Volumes.Apply();

            SetupLighting();
            map = Mathf.Clamp(PlayerPrefs.GetInt("map", 0), 0, MapNames.Length - 1);
            city = BuildMap(map);
            ambience = gameObject.AddComponent<Ambience>();
            ambience.SetMap(map);
            spot = Mathf.Clamp(PlayerPrefs.GetInt("spot", 0), 0, city.Spots.Count - 1);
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
            gameMenu = gameObject.AddComponent<GameMenu>();
            gameMenu.Init(this);
            controls.gameMenu = gameMenu;

            score.Banked += (pts, text) => hud.ComboEnded(pts, text, true);
            score.Lost += text => hud.ComboEnded(0, text, false);
            goals = gameObject.AddComponent<GoalTracker>();
            goals.Init(this, skater, score, hud);
            goals.SetMap(city, map);
            challenges = gameObject.AddComponent<Challenges>();
            challenges.Init(this, skater, score, controls, hud, skateCam, look);
            // Learn to skate: a coach shows each of the basics, then it's your go
            tutorial = gameObject.AddComponent<Tutorial>();
            tutorial.Init(this, skater, score, controls, hud, skateCam, look);
            // the career: the player's name, rank and bests (Main menu → Career)
            gameObject.AddComponent<Career>().Init(hud, skater, score);
            // your own park on this map, from the park editor
            parkEditor = gameObject.AddComponent<ParkEditor>();
            parkEditor.Init(this);
            parkEditor.SetMap(map);
            controls.parkEditor = parkEditor;
            // REC records a video of the game; the mini map shows where you are
            recorder = gameObject.AddComponent<VideoRecorder>();
            recorder.Init(hud);
            hud.Recorder = recorder;
            miniMap = gameObject.AddComponent<MiniMap>();
            miniMap.Init(skater);
            hud.Map = miniMap;
            miniMap.Capture(city);
            // the last half minute, kept for REPLAY
            replayRec = gameObject.AddComponent<ReplayRecorder>();
            replayRec.Init(skateCam, skater);
            replay = gameObject.AddComponent<ReplayEditor>();
            replay.Init(replayRec, skateCam, recorder);
            replay.Closed += CloseReplay;
            controls.replay = replay;
            // your own songs, or Spotify / YouTube Music alongside (main menu → Music)
            music = gameObject.AddComponent<MusicPlayer>();
            music.Init(hud);
            RespawnAtSpot();
            OpenGameMenu();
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
            if (menu.Visible || parkEditor.Visible || replay.Visible) return;
            if (gameMenu.Visible)
            {
                // the world stays alive behind the menu while the skater is just standing there; a ride (or a challenge,
                // or a lesson) pauses
                Time.timeScale = skater.State == SkaterState.Ground && skater.Speed < 0.3f && !challenges.Active && !tutorial.Active ? 1f : 0f;
                return;
            }
            if (hud.HelpVisible)
            {
                if (Time.unscaledTime > helpOpenedAt + 0.3f && (f.Help || f.AnyPress || f.Menu)) CloseHelp();
                return;
            }
            // Trick Mode: with a finger on the trick board in the air (or drawing a move on it), time slows down to
            // give you longer to draw it, easing back once you let go. A lesson's coach shows a move in slow motion.
            float pace = tutorial.Active && tutorial.TimeScale < 1f ? tutorial.TimeScale
                : skater.TrickModeWanted ? SkateControls.TrickModeScale : 1f;
            Time.timeScale = Mathf.MoveTowards(Time.timeScale, pace, Time.unscaledDeltaTime * (pace < Time.timeScale ? 6f : 3f));
            if (f.MarkSet) SetMarker();
            if (f.MarkGo) GoToMarker();
            hud.FreeRide = !challenges.Active && !tutorial.Active;
            if (f.Drop && hud.FreeRide) drops.Drop(city.Root, skater, hud);
            if (f.Record) recorder.Toggle();
            if (f.Replay)
            {
                OpenReplay();
                return;
            }
            if (f.Menu)
            {
                OpenGameMenu();
                return;
            }
            if (f.Help)
            {
                OpenHelp();
                return;
            }
            if (f.Customize && !challenges.Active && !tutorial.Active)
            {
                OpenMenu();
                return;
            }
            if (f.Reset)
            {
                if (tutorial.Active) tutorial.OnReset();
                else if (challenges.Active) challenges.OnReset();
                else RespawnAtSpot();
            }
            if (f.NextSpot && !challenges.Active && !tutorial.Active) SetSpot((spot + 1) % city.Spots.Count);
            if (f.CameraToggle)
            {
                ToggleCamera();
                hud.Flash(Loc.T(skateCam.lowMode ? "Low camera" : "High camera"), "", Color.white);
            }
            if (f.GraphicsToggle)
            {
                ToggleGraphics();
                hud.Flash(Loc.T(highGraphics ? "High graphics" : "Low graphics"), highGraphics ? "" : Loc.T("faster on older phones"), Color.white);
            }
        }

        // ------------------------------------------------------------------ maps

        /// <summary>Builds a map, with the extra pieces to skate round its spots (SpotExtras).</summary>
        public static City BuildMap(int m)
        {
            City c = m == 4 ? WorldStreets.Build() : m == 3 ? WorldParks.Build() : m == 2 ? Macba.Build() : m == 1 ? WorldSpots.Build() : CityBuilder.Build();
            SpotExtras.Add(c, m);
            return c;
        }

        public void LoadMap(int m)
        {
            m = Mathf.Clamp(m, 0, MapNames.Length - 1);
            if (m == map && city != null) return;
            challenges.Stop();
            tutorial.Stop();
            // switched off now (colliders, grind lines), gone at the end of the frame
            city.Root.gameObject.SetActive(false);
            Destroy(city.Root.gameObject);
            map = m;
            city = BuildMap(map);
            hasMarker = false;   // it was on the other map
            hud.HasMarker = false;
            PlayerPrefs.SetInt("map", map);
            ambience.SetMap(map);
            goals.SetMap(city, map);
            parkEditor.SetMap(map);
            miniMap.Capture(city);
            replayRec.Clear();   // it was on the other map
            SetSpot(0);
            if (reflections != null) reflections.RenderProbe();
            Resources.UnloadUnusedAssets();
        }

        void SetSpot(int s)
        {
            drops.Clear();   // dropped pieces stay at the spot they were dropped at
            spot = Mathf.Clamp(s, 0, city.Spots.Count - 1);
            PlayerPrefs.SetInt("spot", spot);
            PlayerPrefs.Save();
            RespawnAtSpot();
        }

        // ------------------------------------------------------------------ the menu

        public int Map => map;
        public IReadOnlyList<City.Spot> Spots => city.Spots;
        public int SpotIndex => spot;
        public bool HighGraphics => highGraphics;
        public bool LowCamera => skateCam.lowMode;
        Ambience ambience;
        MusicPlayer music;
        public MusicPlayer Music => music;
        public City CurrentCity => city;
        public Challenges Challenges => challenges;
        public Tutorial Tutorial => tutorial;
        public GoalTracker Goals => goals;
        /// <summary>False on the title screen, until the player first skates.</summary>
        public bool Started { get; private set; }

        // the pause menu at the top, or (back from the help, the Skater screen, the park editor or the replay) the page
        // it was opened from
        void OpenGameMenu(bool back = false)
        {
            hud.MenuVisible = true;
            skateCam.attract = true;
            if (back) gameMenu.Reopen();
            else gameMenu.Open();
        }

        public void Resume()
        {
            gameMenu.Close();
            hud.MenuVisible = false;
            skateCam.attract = false;
            skateCam.Snap();
            Time.timeScale = 1f;
            // however the phone is held now is level for tilting forward and back (the way Skate It's "auto" does)
            SkateControls.LevelPitch();
            bool first = !Started;
            Started = true;
            if (first && PlayerPrefs.GetInt("seenHelp", 0) == 0) OpenHelp();
            else if (!challenges.Active && !tutorial.Active) hud.ShowLocation(city.Spots[spot].Name, goals.SpotSummary(city.Spots[spot].Name));
        }

        public void GoToSpot(int s)
        {
            challenges.Stop();
            tutorial.Stop();
            SetSpot(s);
            Resume();
        }

        /// <summary>Starts a challenge from the menu (Challenges.cs).</summary>
        public void StartChallenge(ChallengeMode m)
        {
            tutorial.Stop();
            drops.Clear();
            challenges.Begin(m);
            Resume();
        }

        /// <summary>Starts Learn to skate at this lesson (from the menu; Tutorial.cs).</summary>
        public void StartTutorial(int lesson)
        {
            drops.Clear();
            challenges.Stop();
            tutorial.Begin(lesson);
            Started = true;   // straight into the lesson, not the help screen
            Resume();
        }

        public int ParkPieces => parkEditor.Count;

        /// <summary>The park editor (from the menu): the game pauses and the editor's camera takes over, looking
        /// at where the skater is.</summary>
        public void OpenParkEditor()
        {
            challenges.Stop();
            tutorial.Stop();
            gameMenu.Close();
            hud.MenuVisible = true;
            skateCam.attract = false;
            skateCam.editing = true;
            Time.timeScale = 0f;
            Vector3 look = skater.TravelDirection;
            float yaw = look.sqrMagnitude > 0.01f ? Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg : 0f;
            parkEditor.Open(skater.transform.position, yaw);
        }

        /// <summary>The editor closed: skate from its cursor, facing the way it looked, or back to the menu.</summary>
        public void CloseParkEditor(bool skate, Vector3 at, float yaw)
        {
            skateCam.editing = false;
            miniMap.Capture(city);   // with the park's pieces as they are now
            replayRec.Clear();       // a replay from before would ride through pieces that have moved
            if (!skate)
            {
                OpenGameMenu(true);
                return;
            }
            skater.Respawn(at, yaw);
            Resume();
            hud.ShowLocation(Loc.T("Your park"), Loc.Count(parkEditor.Count, "{0} piece", "{0} pieces"));
        }

        /// <summary>There's enough recorded for a replay (a second or more).</summary>
        public bool CanReplay => replayRec != null && replayRec.Length >= 1f;

        /// <summary>
        /// The replay (the HUD's REPLAY, key 3, or the menu): the game pauses and the replay takes over the screen, the
        /// camera and the skaters; BACK comes back to where it was opened from.
        /// </summary>
        public void OpenReplay()
        {
            if (!CanReplay)
            {
                hud.Flash(Loc.T("Nothing to replay yet"), "", Color.white);
                return;
            }
            replayFromMenu = gameMenu.Visible;
            gameMenu.Close();
            hud.MenuVisible = true;
            skateCam.attract = false;
            Time.timeScale = 0f;
            replayRec.Paused = true;
            replay.Open();
        }

        void CloseReplay()
        {
            replayRec.Paused = false;
            if (replayFromMenu)
            {
                OpenGameMenu(true);
                return;
            }
            hud.MenuVisible = false;
            Time.timeScale = 1f;
        }

        public void OpenSkaterFromMenu()
        {
            gameMenu.Close();
            skateCam.attract = false;
            skaterFromMenu = true;
            OpenMenu();
        }

        public void OpenHelpFromMenu()
        {
            gameMenu.Close();
            hud.MenuVisible = false;
            helpFromMenu = true;
            OpenHelp();
        }

        public void ToggleGraphics()
        {
            highGraphics = !highGraphics;
            PlayerPrefs.SetInt("gfx", highGraphics ? 1 : 0);
            PlayerPrefs.Save();
            ApplyGraphics();
        }

        public void ToggleCamera() => skateCam.lowMode = !skateCam.lowMode;

        public void Quit()
        {
            PlayerPrefs.Save();
            Application.Quit();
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
            // the rooms seen through windows (FlickInterior.hlsl) are worked out per pixel: high graphics only
            Shader.SetGlobalFloat("_FlickRooms", highGraphics ? 1f : 0f);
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
            if (skaterFromMenu)
            {
                skaterFromMenu = false;
                OpenGameMenu(true);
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
            if (helpFromMenu)
            {
                helpFromMenu = false;
                OpenGameMenu(true);
            }
        }

        // Drops the session marker where the skater is rolling (on the ground, not in a challenge).
        void SetMarker()
        {
            if (tutorial.Active) return;   // the lesson puts you back on its start line
            if (challenges.Active) { hud.Flash(Loc.T("Not in a challenge"), "", Color.white); return; }
            if (skater.State != SkaterState.Ground) { hud.Flash(Loc.T("Land first"), Loc.T("then drop the marker"), Color.white); return; }
            Vector3 d = skater.TravelDirection;
            hasMarker = true;
            markerPos = skater.transform.position + Vector3.up * 0.05f;
            markerYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            hud.HasMarker = true;
            hud.Flash(Loc.T("Marker set"), Loc.T("BACK brings you here"), Ui.Accent);
        }

        void GoToMarker()
        {
            if (!hasMarker || challenges.Active || tutorial.Active) return;
            skater.Respawn(markerPos, markerYaw);
            skateCam.Snap();
        }

        public void RespawnAtSpot()
        {
            City.Spot s = city.Spots[spot];
            skater.Respawn(s.Position, s.Yaw);
            skateCam.Snap();
            hud.ShowLocation(s.Name, goals != null ? goals.SpotSummary(s.Name) : null);
        }

        public void OnBail(string reason)
        {
            if (challenges != null && challenges.Active) return;   // the challenge says what happened
            hud.Flash(Loc.T("Bail!"), reason, new Color(1f, 0.42f, 0.35f));
        }

        public void OnSlam(int slam)
        {
            if (slam <= 0 || (challenges != null && challenges.Active)) return;
            bool best = slam > score.BestSlam;
            if (best) score.BestSlam = slam;
            hud.Flash(Loc.F("Slam {0}", slam.ToString("N0")), best ? Loc.T("Your hardest slam yet") : "", new Color(1f, 0.6f, 0.3f));
        }

        void SetupLighting()
        {
            // A clear afternoon, low enough for long shadows. The camera renders in HDR and the post-processing tone
            // maps it, so the sun can be as much brighter than the sky's light as it really is: about four times, on
            // the ground. Shadows get only the sky's light (full strength), so they're properly dark and a little blue.
            var sunGo = new GameObject("Sun");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.85f);
            sun.intensity = 2.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.shadowNormalBias = 0.3f;
            sunGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            RenderSettings.sun = sun;

            // The light that isn't the sun: the blue sky from above, the sunlit street bouncing warm light back up
            // from below (under the board, the skater's legs, the soffits), and a mix of both from the sides.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.55f, 0.63f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.47f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.39f, 0.34f);

            // The cloudy sky, and the haze between the camera and the city (Sky sets it; FlickAtmosphere.hlsl draws it)
            // that the far city fades into. Unity's own fog stays on only so its keyword is set: our shaders draw the
            // haze themselves, and the mini map turns it off for its picture.
            skyMaterial = Sky.Setup(sun, FarClip - 10f);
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
            var probe = reflections = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 256;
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
            cam.farClipPlane = FarClip;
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
