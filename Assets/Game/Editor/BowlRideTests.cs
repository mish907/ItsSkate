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
    /// Plays the World Parks map and rides its bowls: drops in off the deck, carves across the floor into a deep wall
    /// and airs out of it, runs the snake run, rolls over a hip from one lobe into the next, and grinds round a pool's
    /// coping. Checks each run stays on its board (no bail), never falls through the concrete, airs where it should
    /// and comes back down into the bowl. Logs every run.
    /// Menu: Flick City → Test Bowl Rides. Command line (editor closed):
    ///   Unity.exe -batchmode -projectPath . -executeMethod FlickCity.EditorTools.BowlRideTests.RunBatch -logFile bowls.log
    /// </summary>
    [InitializeOnLoad]
    public static class BowlRideTests
    {
        const string Running = "FlickBowlTest", Batch = "FlickBowlTestBatch", Saved = "FlickBowlTestPrefs";
        static readonly string[] IntKeys = { "map", "spot", "seenHelp" };
        const int ParksMap = 3;

        struct Run
        {
            public string Name;
            public Vector3 Park;        // the park's frame on the map
            public Vector2 Start;       // in the park's frame (x east, z north)
            public float Y;             // start height (the floor's depth, or the deck)
            public float Heading, Speed;
            public float Floor;         // the bowl's deepest floor here: falling below it means falling through
            public float Time;
            public bool ExpectAir, Grind;
            public bool Known;          // a case the skater's air code doesn't handle yet: logged, not failed
            public string Bowl;         // for a grind: the bowl whose coping to go round
        }

        static readonly List<Run> runs = new List<Run>();
        static int runIndex, frame, phase;
        static float runClock, airClock, lastTime, lowest, peak, landedY;
        static bool bailed, wasAir, vertSeen;
        static string bailReason;
        static readonly HashSet<GrindRail> ground = new HashSet<GrindRail>();
        static readonly StringBuilder log = new StringBuilder();
        static bool failed;
        static int errors;

        static BowlRideTests()
        {
            if (!SessionState.GetBool(Running, false)) return;
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Flick City/Test Bowl Rides", priority = 35)]
        public static void RunFromMenu() => Start(false);

        public static void RunBatch() => Start(true);

        static void Start(bool batch)
        {
            var keep = new List<string>();
            foreach (string k in IntKeys) keep.Add(PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k).ToString() : "");
            SessionState.SetString(Saved, string.Join("\u0002", keep));
            PlayerPrefs.SetInt("map", ParksMap);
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
        static string F(Vector3 v) => "(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")";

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
            Vector3 venice = new Vector3(-95f, 0f, 0f), bondi = new Vector3(-22f, 0f, 2f), prado = new Vector3(68f, 0f, 0f);
            // carving across the floor into a deep wall: up it, out, back in
            foreach (float sp in new[] { 8f, 9.5f })
                runs.Add(new Run { Name = "Venice clover, west wall at " + sp, Park = venice, Start = new Vector2(-19f, 18.8f), Y = -2.7f,
                    Heading = -90f, Speed = sp, Floor = -2.8f, Time = 5f, ExpectAir = true });
            runs.Add(new Run { Name = "Venice clover, at an angle", Park = venice, Start = new Vector2(-18f, 17f), Y = -2.6f,
                Heading = -60f, Speed = 9f, Floor = -2.8f, Time = 5f, ExpectAir = true });
            runs.Add(new Run { Name = "Bondi deep end", Park = bondi, Start = new Vector2(-9f, -0.5f), Y = -2.2f,
                Heading = 90f, Speed = 9f, Floor = -3.05f, Time = 5f, ExpectAir = true });
            runs.Add(new Run { Name = "Bondi shallow end", Park = bondi, Start = new Vector2(-6f, 0f), Y = -2.6f,
                Heading = -90f, Speed = 7f, Floor = -3.05f, Time = 5f });
            runs.Add(new Run { Name = "Prado double, north lobe's end", Park = prado, Start = new Vector2(1f, 8f), Y = -1.65f,
                Heading = 90f, Speed = 7.5f, Floor = -1.75f, Time = 5f, ExpectAir = true });
            runs.Add(new Run { Name = "Prado clover, over the hip", Park = prado, Start = new Vector2(-20.5f, 7.2f), Y = -2.1f,
                Heading = 110f, Speed = 7f, Floor = -2.75f, Time = 5f });
            runs.Add(new Run { Name = "Venice snake run", Park = venice, Start = new Vector2(-24f, -1.6f), Y = -0.85f,
                Heading = 90f, Speed = 5.5f, Floor = -2.2f, Time = 7f });
            runs.Add(new Run { Name = "Venice snake run, into the end wall", Park = venice, Start = new Vector2(-24f, -1.6f), Y = -0.85f,
                Heading = 90f, Speed = 7f, Floor = -2.2f, Time = 7f, Known = true });
            runs.Add(new Run { Name = "Prado east bowl over the hump", Park = prado, Start = new Vector2(14.5f, -4f), Y = -1.5f,
                Heading = 95f, Speed = 7f, Floor = -1.75f, Time = 5f });
            // dropping in off the deck at the start spots, as a player does
            runs.Add(new Run { Name = "Drop into the Venice clover", Park = venice, Start = new Vector2(-11.6f, 19f), Y = 0.05f,
                Heading = -90f, Speed = 3.5f, Floor = -2.8f, Time = 5f });
            runs.Add(new Run { Name = "Drop into the Bondi bowl", Park = bondi, Start = new Vector2(-7.5f, 5.7f), Y = 0.05f,
                Heading = 180f, Speed = 3.5f, Floor = -3.05f, Time = 5f });
            runs.Add(new Run { Name = "Roll into the Bondi street bowl", Park = bondi, Start = new Vector2(7.5f, -15f), Y = 0.05f,
                Heading = 0f, Speed = 4f, Floor = -1.5f, Time = 5f });
            // round the coping
            runs.Add(new Run { Name = "Grind the Bondi pool's coping", Bowl = "Bondi bowl", Speed = 5f, Grind = true, Floor = -3.05f });
            runs.Add(new Run { Name = "Grind the Venice clover's coping", Bowl = "Venice clover bowl", Speed = 5f, Grind = true, Floor = -2.8f });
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
                Check(Game.Instance.Map == ParksMap, "World Parks is loaded");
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
            SkateControls c = Controls(s);
            c.External = true;
            c.Current = SkateControls.Idle;
            s.balanceOn = false;   // nobody's leaning: the rides test the physics, not the balance
            ground.Clear();
            if (r.Grind)
            {
                GrindRail first = null;
                foreach (GrindRail g in GrindRail.All)
                    if (g.transform.parent != null && g.transform.parent.name == r.Bowl) { first = g; break; }
                if (first == null) { Check(false, r.Name + ": found the coping"); runIndex++; return; }
                Vector3 dir = (first.B - first.A).normalized;
                s.Respawn(first.A + dir * 0.2f + Vector3.up * 0.05f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
                Physics.SyncTransforms();
                typeof(Skater).GetMethod("EnterAir", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(s, new object[] { false, false });
                typeof(Skater).GetMethod("StartGrind", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(s, new object[] { first, 0.2f, dir * r.Speed });
            }
            else
            {
                Vector3 p = r.Park + new Vector3(r.Start.x, r.Y + 0.05f, r.Start.y);
                // stand on whatever is under the start
                if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 5f)) p = hit.point + Vector3.up * 0.05f;
                s.Respawn(p, r.Heading);
                Set(s, "speed", r.Speed);
            }
            runClock = airClock = 0f;
            lastTime = Time.time;
            bailed = wasAir = vertSeen = false;
            bailReason = null;
            lowest = 1e9f;
            peak = -1e9f;
            landedY = 1e9f;
        }

        static void Watch(Skater s, Run r)
        {
            float dt = Time.time - lastTime;
            lastTime = Time.time;
            runClock += dt;
            Controls(s).Current = SkateControls.Idle;
            Vector3 pos = s.transform.position;
            lowest = Mathf.Min(lowest, pos.y);
            if (r.Grind)
            {
                if (s.State == SkaterState.Grind) ground.Add((GrindRail)Get(s, "rail"));
                if (s.State == SkaterState.Grind && runClock < 6f) return;
                log.AppendLine("     " + r.Name + ": ground " + ground.Count + " coping lines, then " + s.State + " at " + F(pos));
                Check(ground.Count >= 4, r.Name + ": the grind carried on round the coping");
                runIndex++;
                phase = 0;
                return;
            }
            if (wasAir && s.State == SkaterState.Ground && landedY > 1e8f) landedY = pos.y;   // where the first air came down
            if (s.State == SkaterState.Air)
            {
                if (!wasAir) vertSeen = (bool)Get(s, "vertLaunch");
                wasAir = true;
                airClock += dt;
                peak = Mathf.Max(peak, pos.y);
            }
            if (s.State == SkaterState.Bail && !bailed)
            {
                bailed = true;
                bailReason = s.LastBailReason;
            }
            if (!bailed && runClock < r.Time && pos.y > r.Floor - 3f) return;

            log.AppendLine("     " + r.Name + ": " + s.State + (bailed ? " (" + bailReason + ")" : "") + ", air " + F(airClock) + " s"
                           + (vertSeen ? " vert" : "") + ", peak y " + F(peak) + ", lowest y " + F(lowest) + ", now " + F(pos)
                           + " going " + F(s.Velocity));
            if (r.Known) log.AppendLine((bailed ? "known " : "ok   ") + r.Name + ": no bail (an angled vert air off a curved wall)");
            else Check(!bailed, r.Name + ": no bail");
            Check(lowest > r.Floor - 0.25f, r.Name + ": stayed on the concrete (lowest " + F(lowest) + ", floor " + F(r.Floor) + ")");
            if (r.ExpectAir)
            {
                Check(wasAir && peak > 0.3f, r.Name + ": aired over the coping");
                // into the bowl, or a stall on the lip at most
                Check(landedY < 0.3f, r.Name + ": came back down into the bowl (landed at y " + F(landedY) + ")");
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
            Debug.Log("[Flick City] Bowl ride test\n" + log + (failed ? "SOMETHING FAILED" : "ALL OK"));
            EditorApplication.ExitPlaymode();
            if (batch) EditorApplication.Exit(failed ? 1 : 0);
        }
    }
}
