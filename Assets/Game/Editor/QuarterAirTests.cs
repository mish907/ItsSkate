using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Plays the game and rolls the skater into the park editor's ramps (quarter pipes, the corner quarters, the spine)
    /// high above the city on a floor of their own, at a few speeds and angles, and checks each air: it leaves the lip,
    /// goes up and comes back down onto the ramp, lands without a bail and rolls away from it. Logs every run.
    /// Menu: Flick City → Test Quarter Airs. Command line (editor closed):
    ///   Unity.exe -batchmode -projectPath . -executeMethod FlickCity.EditorTools.QuarterAirTests.RunBatch -logFile quarter.log
    /// </summary>
    [InitializeOnLoad]
    public static class QuarterAirTests
    {
        const string Running = "FlickQuarterTest", Batch = "FlickQuarterTestBatch", Saved = "FlickQuarterTestPrefs";
        static readonly string[] IntKeys = { "map", "spot", "seenHelp" };
        const float FloorY = 400f;

        struct Run
        {
            public string Name;
            public PieceKind Kind;
            public float Yaw;           // the piece turned this far (its ramps face the rider at 0)
            public Vector3 Start;       // relative to the piece
            public float Heading;       // the rider's yaw
            public float Speed;
            public int GrabKey;         // held through the air
            public bool StickHold;      // the trick stick held down (a grab on the phone) once in the air
            public bool ExpectAir;      // should leave the lip
            public bool ExpectTransfer; // should come down on the far side (a spine)
            public bool Grind;          // put on the coping's first grind line, grinding along it
        }

        static readonly List<Run> runs = new List<Run>();
        static int runIndex, frame, phase;
        static float runClock, airClock, landClock, lastTime;
        static bool wasAir, bailed, vertSeen, grabbed;
        static int rideNearFrames, airFrames;
        static readonly HashSet<GrindRail> ground = new HashSet<GrindRail>();
        static float peakY, lipY;
        static Vector3 takeoff, landing;
        static string bailReason, detail;
        static GameObject root;
        static readonly StringBuilder log = new StringBuilder();
        static bool failed;
        static int errors;

        static QuarterAirTests()
        {
            if (!SessionState.GetBool(Running, false)) return;
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Flick City/Test Quarter Airs", priority = 34)]
        public static void RunFromMenu() => Start(false);

        public static void RunBatch() => Start(true);

        static void Start(bool batch)
        {
            var keep = new List<string>();
            foreach (string k in IntKeys) keep.Add(PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k).ToString() : "");
            SessionState.SetString(Saved, string.Join("\u0002", keep));
            PlayerPrefs.SetInt("map", 0);
            PlayerPrefs.SetInt("spot", 0);
            PlayerPrefs.SetInt("seenHelp", 1);
            PlayerPrefs.Save();
            SessionState.SetBool(Running, true);
            SessionState.SetBool(Batch, batch);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
            EditorApplication.EnterPlaymode();
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || (type == LogType.Assert && !string.IsNullOrEmpty(stack)))
            {
                errors++;
                log.AppendLine("LOGGED " + type + ": " + message);
            }
        }

        static void Check(bool ok, string what)
        {
            log.AppendLine((ok ? "ok   " : "FAIL ") + what);
            if (!ok) failed = true;
        }

        static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
        static string F(Vector3 v) => "(" + F(v.x) + ", " + F(v.y - FloorY) + ", " + F(v.z) + ")";
        static string V(Vector3 v) => "(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")";

        static Skater Player => Game.Instance != null
            ? (Skater)typeof(Game).GetField("skater", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Game.Instance) : null;

        static object Get(Skater s, string field) =>
            typeof(Skater).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(s);

        static void Set(Skater s, string field, object value) =>
            typeof(Skater).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(s, value);

        static SkateControls Controls(Skater s) => (SkateControls)Get(s, "controls");

        static void MakeRuns()
        {
            runs.Clear();
            // a quarter (1.4 m, 72°) and a big quarter (2.7 m, 85°): straight in, at an angle, grabbing
            // too slow to clear the coping: up, a stall at most, and back down fakie
            runs.Add(new Run { Name = "Quarter too slow 5.8", Kind = PieceKind.QuarterPipe, Start = new Vector3(0f, 0.05f, -12f), Speed = 5.8f });
            runs.Add(new Run { Name = "Big quarter too slow 7.6", Kind = PieceKind.BigQuarter, Start = new Vector3(0f, 0.05f, -14f), Speed = 7.6f });
            foreach (float sp in new[] { 6.5f, 7.5f, 9f })
                runs.Add(new Run { Name = "Quarter straight " + sp, Kind = PieceKind.QuarterPipe, Start = new Vector3(0f, 0.05f, -12f), Speed = sp, ExpectAir = sp >= 7f });
            runs.Add(new Run { Name = "Quarter at 15°", Kind = PieceKind.QuarterPipe, Start = new Vector3(-4.5f, 0.05f, -11f), Heading = 15f, Speed = 8f, ExpectAir = true });
            runs.Add(new Run { Name = "Quarter + indy key", Kind = PieceKind.QuarterPipe, Start = new Vector3(0f, 0.05f, -12f), Speed = 8.5f, GrabKey = 1, ExpectAir = true });
            runs.Add(new Run { Name = "Quarter + stick grab", Kind = PieceKind.QuarterPipe, Start = new Vector3(0f, 0.05f, -12f), Speed = 8.5f, StickHold = true, ExpectAir = true });
            runs.Add(new Run { Name = "Quarter turned 90", Kind = PieceKind.QuarterPipe, Yaw = 90f, Start = new Vector3(-12f, 0.05f, 0f), Heading = 90f, Speed = 8f, ExpectAir = true });
            foreach (float sp in new[] { 8.5f, 10f })
                runs.Add(new Run { Name = "Big quarter straight " + sp, Kind = PieceKind.BigQuarter, Start = new Vector3(0f, 0.05f, -14f), Speed = sp, ExpectAir = true });
            runs.Add(new Run { Name = "Big quarter + stick grab", Kind = PieceKind.BigQuarter, Start = new Vector3(0f, 0.05f, -14f), Speed = 10f, StickHold = true, ExpectAir = true });
            runs.Add(new Run { Name = "Spine transfer", Kind = PieceKind.Spine, Start = new Vector3(0f, 0.05f, -12f), Speed = 8f, ExpectAir = true, ExpectTransfer = true });
            // the corner quarters, if this build has them
            foreach (string corner in new[] { "QuarterCorner", "QuarterRound" })
            {
                if (!Enum.TryParse(corner, out PieceKind k)) continue;
                runs.Add(new Run { Name = corner + " middle", Kind = k, Start = new Vector3(0f, 0.05f, -12f), Speed = 8f, ExpectAir = true });
                // carving up one side of the curve, coming down further round it (the corner is short: a gentler angle)
                float a = k == PieceKind.QuarterCorner ? 15f : 35f, x = k == PieceKind.QuarterCorner ? 4f : 6f;
                runs.Add(new Run { Name = corner + " at " + a + "°", Kind = k, Start = new Vector3(-x, 0.05f, -10f), Heading = a, Speed = 8f, ExpectAir = true });
                runs.Add(new Run { Name = corner + " at -" + a + "°", Kind = k, Start = new Vector3(x, 0.05f, -10f), Heading = -a, Speed = 8f, ExpectAir = true });
                runs.Add(new Run { Name = corner + " coping grind", Kind = k, Speed = 5f, Grind = true });
            }
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            frame++;
            try
            {
                Step();
            }
            catch (Exception e)
            {
                Check(false, "threw " + e);
                Finish();
            }
        }

        static void Step()
        {
            if (frame < 60) return;
            if (frame == 60)
            {
                Check(Game.Instance != null && Player != null, "the game started");
                Game.Instance.Resume();
                MakeRuns();
                runIndex = 0;
                phase = 0;
                return;
            }
            Skater s = Player;
            if (phase == 0)
            {
                if (runIndex >= runs.Count)
                {
                    Finish();
                    return;
                }
                SetUp(s, runs[runIndex]);
                phase = 1;
                return;
            }
            Watch(s, runs[runIndex]);
        }

        static void SetUp(Skater s, Run r)
        {
            s.balanceOn = false;   // nobody's leaning: the airs test the physics, not the balance
            if (root != null) UnityEngine.Object.Destroy(root);
            root = new GameObject("Quarter test");
            root.transform.position = new Vector3(0f, FloorY, 0f);
            Shapes.Box(root.transform, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), Palette.Concrete);
            ParkPiece p = ParkKit.Build(root.transform, r.Kind);
            p.transform.localRotation = Quaternion.Euler(0f, r.Yaw, 0f);
            p.SyncRails();
            lipY = p.WorldBounds().max.y;
            Physics.SyncTransforms();

            SkateControls c = Controls(s);
            c.External = true;
            c.Current = SkateControls.Idle;
            s.Respawn(root.transform.position + r.Start, r.Heading);
            Set(s, "speed", r.Speed);
            ground.Clear();
            if (r.Grind)
            {
                // onto the first coping line, going along it
                GrindRail first = p.GetComponentsInChildren<GrindRail>()[0];
                Vector3 dir = (first.B - first.A).normalized;
                s.Respawn(first.A + dir * 0.2f + Vector3.up * 0.05f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
                Physics.SyncTransforms();
                typeof(Skater).GetMethod("EnterAir", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(s, new object[] { false, false });
                typeof(Skater).GetMethod("StartGrind", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(s, new object[] { first, 0.2f, dir * r.Speed });
            }
            runClock = airClock = landClock = 0f;
            lastTime = Time.time;
            takeoff = landing = root.transform.position;
            wasAir = bailed = vertSeen = grabbed = false;
            rideNearFrames = airFrames = 0;
            peakY = -1e9f;
            bailReason = null;
            detail = "";
        }

        static void Watch(Skater s, Run r)
        {
            float dt = Time.time - lastTime;
            lastTime = Time.time;
            runClock += dt;
            SkateControls c = Controls(s);
            ControlFrame f = SkateControls.Idle;
            if (r.Grind)
            {
                if (s.State == SkaterState.Grind) ground.Add((GrindRail)Get(s, "rail"));
                if (s.State == SkaterState.Grind && runClock < 6f) return;
                int count = root.GetComponentsInChildren<GrindRail>().Length;
                log.AppendLine("     " + r.Name + ": ground " + ground.Count + " of " + count + " coping lines, then " + s.State + " at " + F(s.transform.position));
                Check(ground.Count >= Mathf.Min(count, 4), r.Name + ": the grind carried on round the coping");
                runIndex++;
                phase = 0;
                return;
            }
            bool air = s.State == SkaterState.Air;
            if (air)
            {
                f.GrabKey = r.GrabKey;
                if (r.StickHold && airClock > 0.08f)
                {
                    f.FlickActive = true;
                    f.Flick = new Vector2(0f, -0.8f);   // held at the bottom of the stick: a plain grab
                }
            }
            c.Current = f;

            if (air)
            {
                if (!wasAir)
                {
                    takeoff = s.transform.position;
                    detail = "up " + V(s.Velocity) + " turn " + F((float)Get(s, "autoSpinLeft") * (float)Get(s, "autoSpinDir"));
                    vertSeen = (bool)Get(s, "vertLaunch");
                }
                airClock += dt;
                airFrames++;
                if ((bool)Get(s, "rideNear")) rideNearFrames++;
                if ((bool)Get(s, "grabbing")) grabbed = true;
                peakY = Mathf.Max(peakY, s.transform.position.y);
            }
            if (wasAir && s.State != SkaterState.Air && landClock == 0f)
            {
                landing = s.transform.position;
                detail += ", down " + V(s.Velocity) + " facing " + V(s.transform.forward) + " speed " + F((float)Get(s, "speed"));
            }
            if (wasAir && s.State != SkaterState.Air) landClock += dt;
            wasAir |= air;
            if (s.State == SkaterState.Bail && !bailed)
            {
                bailed = true;
                bailReason = s.LastBailReason;
            }

            bool done = bailed || landClock > 1.5f || runClock > 8f;
            if (!done) return;

            Vector3 pos = s.transform.position, vel = s.Velocity;
            Vector3 face = Quaternion.Euler(0f, r.Yaw, 0f) * Vector3.forward;   // toward the ramp
            float away = -Vector3.Dot(new Vector3(vel.x, 0f, vel.z), face);
            log.AppendLine("     (time scale " + F(Time.timeScale) + ", frame dt " + F(Time.unscaledDeltaTime) + ", " + frame + " frames)");
            log.AppendLine("     " + r.Name + ": state " + s.State + (bailed ? " (" + bailReason + ")" : "")
                           + ", air " + F(airClock) + " s" + (vertSeen ? " vert" : "") + ", takeoff " + F(takeoff)
                           + ", peak " + F(peakY - lipY) + " over the lip, landed " + F(landing)
                           + ", grab " + grabbed + ", by-rail frames " + rideNearFrames + "/" + airFrames
                           + ", " + detail + ", now " + F(pos) + " going " + V(vel) + " (" + F(away) + " away)");
            if (r.ExpectAir)
            {
                Check(wasAir && airClock > 0.3f, r.Name + ": got air");
                Check(!bailed, r.Name + ": no bail");
                if (r.ExpectTransfer) Check(Vector3.Dot(pos - root.transform.position, face) > 0.5f && !bailed, r.Name + ": came down the far side");
                else Check(away > 1f && !bailed, r.Name + ": rolling back away from the ramp");
                if (r.GrabKey != 0 || r.StickHold) Check(grabbed, r.Name + ": the grab happened");
            }
            else
            {
                Check(!bailed, r.Name + ": no bail");
                Check(away > 1f && !bailed, r.Name + ": rolling back away from the ramp");
            }
            runIndex++;
            phase = 0;
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            Check(errors == 0, errors + " errors logged while playing");
            string[] keep = SessionState.GetString(Saved, "").Split('\u0002');
            for (int i = 0; i < IntKeys.Length && i < keep.Length; i++)
                if (keep[i].Length == 0) PlayerPrefs.DeleteKey(IntKeys[i]);
                else PlayerPrefs.SetInt(IntKeys[i], int.Parse(keep[i]));
            PlayerPrefs.Save();
            bool batch = SessionState.GetBool(Batch, false);
            SessionState.EraseBool(Running);
            Debug.Log("[Flick City] Quarter air test\n" + log + (failed ? "SOMETHING FAILED" : "ALL OK"));
            EditorApplication.ExitPlaymode();
            if (batch) EditorApplication.Exit(failed ? 1 : 0);
        }
    }
}
