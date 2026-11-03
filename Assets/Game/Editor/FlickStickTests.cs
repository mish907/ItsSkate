using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Thumb-path tests for the trick stick: clean moves, and the sloppy ones a thumb on a phone really makes (flicks
    /// that land too far round, arcs that cut inside the rim, a thumb that lifts off mid-flick). Each path is played
    /// into a new <see cref="FlickStick"/> at 60 frames a second and must give the expected trick, or nothing.
    /// Menu: Flick City → Test Trick Stick. Command line:
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod FlickCity.EditorTools.FlickStickTests.RunBatch
    /// </summary>
    public static class FlickStickTests
    {
        const float Dt = 1f / 60f;

        struct Frame
        {
            public Vector2 Stick;
            public bool Released;
        }

        class Path
        {
            public readonly List<Frame> Frames = new List<Frame>();
            Vector2 at;

            static Vector2 Dir(float deg, float r) =>
                new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad)) * r;

            void Add(Vector2 v)
            {
                at = v;
                Frames.Add(new Frame { Stick = v });
            }

            /// <summary>Straight to the point at that angle (0 = up, clockwise) and radius.</summary>
            public Path To(float deg, float r, float seconds)
            {
                Vector2 from = at, to = Dir(deg, r);
                int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
                for (int i = 1; i <= n; i++) Add(Vector2.Lerp(from, to, i / (float)n));
                return this;
            }

            /// <summary>Round from one angle to another (degrees may run past 360), the radius going r0 → dip (half way) → r1.</summary>
            public Path Arc(float fromDeg, float toDeg, float r0, float r1, float seconds, float dip = -1f)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n;
                    float r = Mathf.Lerp(r0, r1, t);
                    if (dip > 0f) r = Mathf.Lerp(r, dip, Mathf.Sin(t * Mathf.PI));
                    Add(Dir(Mathf.Lerp(fromDeg, toDeg, t), r));
                }
                return this;
            }

            public Path Hold(float seconds)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
                for (int i = 0; i < n; i++) Add(at);
                return this;
            }

            /// <summary>The thumb comes off: the touch's last position comes with it.</summary>
            public Path LiftAt(float deg, float r)
            {
                Frames.Add(new Frame { Stick = Dir(deg, r), Released = true });
                return this;
            }

            public Path Lift()
            {
                Frames.Add(new Frame { Stick = at, Released = true });
                return this;
            }
        }

        static Path P() => new Path();

        struct Case
        {
            public string Name;
            public Path Path;
            public TrickId? Want;   // null: nothing may fire
            public bool Nollie, InAir;
        }

        static readonly List<Case> cases = new List<Case>();

        static void Add(string name, Path p, TrickId? want, bool nollie = false, bool inAir = false) =>
            cases.Add(new Case { Name = name, Path = p, Want = want, Nollie = nollie, InAir = inAir });

        static void Build()
        {
            cases.Clear();
            // ----- clean moves -----
            Add("ollie", P().To(180, 1, 0.08f).To(0, 1, 0.07f).Lift(), TrickId.Ollie);
            Add("kickflip", P().To(180, 1, 0.08f).To(45, 1, 0.07f).Lift(), TrickId.Kickflip);
            Add("heelflip", P().To(180, 1, 0.08f).To(315, 1, 0.07f).Lift(), TrickId.Heelflip);
            Add("fs shove-it", P().To(180, 1, 0.08f).Arc(180, 315, 1, 1, 0.15f).Lift(), TrickId.FSShove);
            Add("bs shove-it", P().To(180, 1, 0.08f).Arc(180, 45, 1, 1, 0.15f).Lift(), TrickId.BSShove);
            Add("360 flip", P().To(270, 1, 0.08f).Arc(270, 90, 1, 1, 0.2f).Lift(), TrickId.TreFlip);
            Add("laser flip", P().To(90, 1, 0.08f).Arc(90, 270, 1, 1, 0.2f).Lift(), TrickId.LaserFlip);
            Add("varial kickflip", P().To(225, 1, 0.08f).To(45, 1, 0.07f).Lift(), TrickId.VarialKickflip);
            Add("varial heelflip", P().To(135, 1, 0.08f).To(315, 1, 0.07f).Lift(), TrickId.VarialHeelflip);
            Add("hardflip", P().To(180, 1, 0.08f).Arc(180, 270, 1, 1, 0.1f).To(45, 1, 0.07f).Lift(), TrickId.Hardflip);
            Add("inward heelflip", P().To(180, 1, 0.08f).Arc(180, 90, 1, 1, 0.1f).To(315, 1, 0.07f).Lift(), TrickId.InwardHeelflip);
            Add("impossible", P().To(180, 1, 0.08f).To(0, 1, 0.06f).To(180, 1, 0.06f).Lift(), TrickId.Impossible);
            Add("double kickflip", P().To(180, 1, 0.08f).To(45, 1, 0.07f).Arc(45, 110, 1, 1, 0.08f).Lift(), TrickId.DoubleKickflip);
            Add("nollie kickflip", P().To(0, 1, 0.08f).To(225, 1, 0.07f).Lift(), TrickId.Kickflip, nollie: true);
            Add("nollie", P().To(0, 1, 0.08f).To(180, 1, 0.07f).Lift(), TrickId.Ollie, nollie: true);
            Add("let-go ollie", P().To(180, 1, 0.08f).Hold(0.1f).Lift(), TrickId.Ollie);
            Add("late kickflip", P().To(80, 1, 0.06f).To(80, 0, 0.06f).Lift(), TrickId.Kickflip, inAir: true);

            // ----- a thumb on glass -----
            Add("kickflip landing right (E)", P().To(180, 0.9f, 0.08f).To(85, 0.9f, 0.08f).Lift(), TrickId.Kickflip);
            Add("heelflip landing left (W)", P().To(180, 0.9f, 0.08f).To(275, 0.9f, 0.08f).Lift(), TrickId.Heelflip);
            Add("kickflip, short pull", P().To(175, 0.7f, 0.06f).To(50, 0.8f, 0.07f).Lift(), TrickId.Kickflip);
            Add("kickflip, thumb lifts mid-flick", P().To(180, 1, 0.08f).Hold(0.03f).LiftAt(45, 1), TrickId.Kickflip);
            Add("kickflip, thumb lifts early", P().To(180, 1, 0.08f).To(70, 0.25f, 0.03f).LiftAt(55, 0.5f), TrickId.Kickflip);
            Add("ollie, thumb lifts mid-flick", P().To(180, 1, 0.08f).Hold(0.03f).LiftAt(5, 0.9f), TrickId.Ollie);
            Add("360 flip from down-left", P().To(235, 0.85f, 0.08f).Arc(235, 70, 0.85f, 0.85f, 0.22f).Lift(), TrickId.TreFlip);
            Add("360 flip cutting inside", P().To(265, 0.9f, 0.08f).Arc(265, 85, 0.9f, 0.9f, 0.22f, 0.5f).Lift(), TrickId.TreFlip);
            Add("360 flip small circle", P().To(270, 0.65f, 0.08f).Arc(270, 80, 0.65f, 0.7f, 0.2f).Lift(), TrickId.TreFlip);
            Add("360 flip let go early", P().To(270, 1, 0.08f).Arc(270, 125, 1, 1, 0.16f).Lift(), TrickId.TreFlip);
            Add("laser flip from down-right", P().To(125, 0.85f, 0.08f).Arc(125, 290, 0.85f, 0.85f, 0.22f).Lift(), TrickId.LaserFlip);
            Add("bs shove-it dipping", P().To(180, 0.9f, 0.08f).Arc(180, 45, 0.9f, 0.9f, 0.16f, 0.55f).Lift(), TrickId.BSShove);
            Add("fs shove-it dipping", P().To(180, 0.9f, 0.08f).Arc(180, 315, 0.9f, 0.9f, 0.16f, 0.55f).Lift(), TrickId.FSShove);
            Add("varial kickflip landing E", P().To(220, 0.9f, 0.08f).To(80, 0.9f, 0.08f).Lift(), TrickId.VarialKickflip);
            Add("hardflip landing E", P().To(180, 1, 0.08f).Arc(180, 265, 1, 1, 0.1f).To(80, 1, 0.07f).Lift(), TrickId.Hardflip);
            Add("slow kickflip", P().To(180, 0.9f, 0.15f).Hold(0.1f).To(40, 0.9f, 0.15f).Lift(), TrickId.Kickflip);
            Add("360 shove-it", P().To(180, 1, 0.08f).Arc(180, -90, 1, 1, 0.25f).Lift(), TrickId.BS360Shove);
            Add("lazy bs shove-it, let go at the side", P().To(180, 1, 0.08f).Arc(180, 95, 1, 1, 0.3f).Lift(), TrickId.BSShove);
            Add("nollie heelflip", P().To(0, 1, 0.08f).To(135, 1, 0.07f).Lift(), TrickId.Heelflip, nollie: true);
            Add("late heelflip", P().To(280, 1, 0.06f).To(280, 0, 0.06f).Lift(), TrickId.Heelflip, inAir: true);
            Add("laser flip let go early", P().To(90, 1, 0.08f).Arc(90, 235, 1, 1, 0.16f).Lift(), TrickId.LaserFlip);

            // ----- must not fire -----
            Add("manual hold (half back)", P().To(180, 0.45f, 0.1f).Hold(0.8f).Lift(), null);
            Add("thumb rests in the middle", P().To(30, 0.2f, 0.1f).Hold(0.5f).Lift(), null);
        }

        [MenuItem("Flick City/Test Trick Stick", priority = 30)]
        public static void RunFromMenu() => Debug.Log(Run(out _));

        public static void RunBatch()
        {
            string report = Run(out int failed);
            Debug.Log(report);
            string outPath = System.Environment.GetEnvironmentVariable("FLICK_TEST_OUT");
            if (!string.IsNullOrEmpty(outPath)) System.IO.File.WriteAllText(outPath, report);
            EditorApplication.Exit(failed == 0 ? 0 : 1);
        }

        public static string Run(out int failed)
        {
            Build();
            var sb = new StringBuilder();
            failed = 0;
            foreach (Case c in cases)
            {
                var stick = new FlickStick();
                TrickId? got = null;
                bool nollie = false;
                foreach (Frame f in c.Path.Frames)
                {
                    FlickStick.Result r = f.Released
                        ? stick.Update(f.Stick, false, true, c.InAir, Dt)
                        : stick.Update(f.Stick, true, false, c.InAir, Dt);
                    if (r.Fired) { got = r.Trick; nollie = r.Nollie; }
                    else if (r.Upgraded) got = r.Trick;
                }
                bool ok = c.Want == null ? got == null : got == c.Want && nollie == c.Nollie;
                if (!ok) failed++;
                sb.AppendLine((ok ? "PASS  " : "FAIL  ") + c.Name.PadRight(34) + " want " + (c.Want?.ToString() ?? "nothing") +
                              (c.Nollie ? " (nollie)" : "") + ", got " + (got?.ToString() ?? "nothing") + (got != null && nollie ? " (nollie)" : ""));
            }
            sb.Insert(0, "[Flick City] Trick stick: " + (cases.Count - failed) + "/" + cases.Count + " passed\n");
            return sb.ToString();
        }
    }
}
