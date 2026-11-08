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
            public bool Landed;   // the board came down on this frame: the rest of the path is on the ground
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

            /// <summary>The board lands (the thumb stays where it is): from here on it's on the ground.</summary>
            public Path Landed()
            {
                Frames.Add(new Frame { Stick = at, Landed = true });
                return this;
            }

            /// <summary>One frame at exactly this stick value (the trick board's paths are made of these).</summary>
            public void Point(Vector2 stick, bool released)
            {
                at = stick;
                Frames.Add(new Frame { Stick = stick, Released = released });
            }
        }

        static Path P() => new Path();

        /// <summary>
        /// A finger on the trick board, in pixels: where it comes down (across: -1 the left edge .. 1 the right; along:
        /// -1 the tail's end .. 1 the nose's), then where it goes. Played through a <see cref="BoardPad"/> the size of
        /// one on a 1080p phone into stick values.
        /// </summary>
        class BoardPath
        {
            static readonly BoardPad Pad = new BoardPad { Center = Vector2.zero, Length = 600f, Width = 204f };
            public readonly Path Path = new Path();
            Vector2 at;

            static Vector2 Px(float across, float along) => new Vector2(across * Pad.Width * 0.5f, along * Pad.Length * 0.5f);

            static Vector2 Dir(float deg) => new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad));

            public BoardPath Touch(float across, float along)
            {
                at = Px(across, along);
                Path.Point(Pad.Begin(at), false);
                return this;
            }

            /// <summary>The finger slides by (dx, dy) pixels (y up the board) in that time.</summary>
            public BoardPath Move(float dx, float dy, float seconds)
            {
                Vector2 from = at, to = at + new Vector2(dx, dy);
                int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
                for (int i = 1; i <= n; i++)
                {
                    at = Vector2.Lerp(from, to, i / (float)n);
                    Path.Point(Pad.StickAt(at), false);
                }
                return this;
            }

            /// <summary>Round a circle of that radius (pixels) from one angle to another (0 = up, clockwise).</summary>
            public BoardPath Swing(float fromDeg, float toDeg, float radius, float seconds)
            {
                Vector2 c = at - Dir(fromDeg) * radius;
                int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
                for (int i = 1; i <= n; i++)
                {
                    at = c + Dir(Mathf.Lerp(fromDeg, toDeg, i / (float)n)) * radius;
                    Path.Point(Pad.StickAt(at), false);
                }
                return this;
            }

            public BoardPath Hold(float seconds)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
                for (int i = 0; i < n; i++) Path.Point(Pad.StickAt(at), false);
                return this;
            }

            public Path Lift()
            {
                Path.Point(Pad.StickAt(at), true);
                return Path;
            }
        }

        static BoardPath B() => new BoardPath();

        static void AddBoard(string name, Path p, TrickId? want, bool nollie = false, bool inAir = false) =>
            cases.Add(new Case { Name = "board: " + name, Path = p, Want = want, Nollie = nollie, InAir = inAir, Board = true });

        struct Case
        {
            public string Name;
            public Path Path;
            public TrickId? Want;   // null: nothing may fire
            public bool Nollie, InAir;
            public bool Manual;     // the skater is in a manual the whole time (FlickStick.HeldPull)
            public bool Board;      // a finger on the trick board (no let-go ollie)
        }

        static readonly List<Case> cases = new List<Case>();

        static void Add(string name, Path p, TrickId? want, bool nollie = false, bool inAir = false, bool manual = false) =>
            cases.Add(new Case { Name = name, Path = p, Want = want, Nollie = nollie, InAir = inAir, Manual = manual });

        static void Build()
        {
            cases.Clear();
            // ----- clean moves: a shove-it swing round the rim, then the flip's flick -----
            Add("ollie", P().To(180, 1, 0.08f).To(0, 1, 0.07f).Lift(), TrickId.Ollie);
            Add("kickflip", P().To(180, 1, 0.08f).To(45, 1, 0.07f).Lift(), TrickId.Kickflip);
            Add("heelflip", P().To(180, 1, 0.08f).To(315, 1, 0.07f).Lift(), TrickId.Heelflip);
            Add("bs shove-it", P().To(180, 1, 0.08f).Arc(180, 90, 1, 1, 0.15f).Lift(), TrickId.BSShove);
            Add("fs shove-it", P().To(180, 1, 0.08f).Arc(180, 270, 1, 1, 0.15f).Lift(), TrickId.FSShove);
            Add("bs 360 shove-it", P().To(270, 1, 0.08f).Arc(270, 90, 1, 1, 0.2f).Lift(), TrickId.BS360Shove);
            Add("fs 360 shove-it", P().To(90, 1, 0.08f).Arc(90, 270, 1, 1, 0.2f).Lift(), TrickId.FS360Shove);
            // the user's drawings: left, round to the bottom, flick up-right ...
            Add("360 flip (drawn)", P().To(270, 1, 0.08f).Arc(270, 180, 1, 1, 0.1f).To(45, 1, 0.07f).Lift(), TrickId.TreFlip);
            // ... back, round a little to the right, flick up-left ...
            Add("inward heelflip (drawn)", P().To(180, 1, 0.08f).Arc(180, 140, 1, 1, 0.06f).To(315, 1, 0.07f).Lift(), TrickId.InwardHeelflip);
            // ... back, round to the right and on up to up-right
            Add("varial kickflip (drawn)", P().To(180, 1, 0.08f).Arc(180, 140, 1, 1, 0.06f).To(40, 1, 0.08f).Lift(), TrickId.VarialKickflip);
            Add("varial kickflip round the rim", P().To(180, 1, 0.08f).Arc(180, 45, 1, 1, 0.15f).Lift(), TrickId.VarialKickflip);
            Add("varial heelflip", P().To(180, 1, 0.08f).Arc(180, 225, 1, 1, 0.06f).To(315, 1, 0.08f).Lift(), TrickId.VarialHeelflip);
            Add("hardflip", P().To(180, 1, 0.08f).Arc(180, 225, 1, 1, 0.06f).To(45, 1, 0.07f).Lift(), TrickId.Hardflip);
            Add("laser flip", P().To(90, 1, 0.08f).Arc(90, 180, 1, 1, 0.1f).To(315, 1, 0.07f).Lift(), TrickId.LaserFlip);
            Add("360 hardflip", P().To(90, 1, 0.08f).Arc(90, 180, 1, 1, 0.1f).To(45, 1, 0.07f).Lift(), TrickId.Hardflip360);
            Add("360 inward heelflip", P().To(270, 1, 0.08f).Arc(270, 180, 1, 1, 0.1f).To(315, 1, 0.07f).Lift(), TrickId.InwardHeelflip360);
            Add("360 flip round the rim", P().To(270, 1, 0.08f).Arc(270, 45, 1, 1, 0.22f).Lift(), TrickId.TreFlip);
            Add("laser flip round the rim", P().To(90, 1, 0.08f).Arc(90, 315, 1, 1, 0.22f).Lift(), TrickId.LaserFlip);
            Add("bs shove-it, flicked up", P().To(180, 1, 0.08f).Arc(180, 135, 1, 1, 0.06f).To(0, 1, 0.07f).Lift(), TrickId.BSShove);
            Add("impossible", P().To(180, 1, 0.08f).To(0, 1, 0.06f).To(180, 1, 0.06f).Lift(), TrickId.Impossible);
            Add("double kickflip", P().To(180, 1, 0.08f).To(45, 1, 0.07f).Arc(45, 110, 1, 1, 0.08f).Lift(), TrickId.DoubleKickflip);
            Add("nollie kickflip", P().To(0, 1, 0.08f).To(225, 1, 0.07f).Lift(), TrickId.Kickflip, nollie: true);
            Add("nollie", P().To(0, 1, 0.08f).To(180, 1, 0.07f).Lift(), TrickId.Ollie, nollie: true);
            Add("nollie bs shove-it", P().To(0, 1, 0.08f).Arc(0, -90, 1, 1, 0.15f).Lift(), TrickId.BSShove, nollie: true);
            Add("nollie 360 flip", P().To(90, 1, 0.08f).Arc(90, 0, 1, 1, 0.1f).To(225, 1, 0.07f).Lift(), TrickId.TreFlip, nollie: true);
            Add("let-go ollie", P().To(180, 1, 0.08f).Hold(0.1f).Lift(), TrickId.Ollie);
            Add("late kickflip", P().To(80, 1, 0.06f).To(80, 0, 0.06f).Lift(), TrickId.Kickflip, inAir: true);

            // ----- a thumb on glass -----
            Add("kickflip landing right (E)", P().To(180, 0.9f, 0.08f).To(60, 0.3f, 0.03f).To(85, 0.9f, 0.05f).Lift(), TrickId.Kickflip);
            Add("heelflip landing left (W)", P().To(180, 0.9f, 0.08f).To(300, 0.3f, 0.03f).To(275, 0.9f, 0.05f).Lift(), TrickId.Heelflip);
            Add("kickflip, short pull", P().To(175, 0.7f, 0.06f).To(50, 0.8f, 0.07f).Lift(), TrickId.Kickflip);
            Add("kickflip, pull lands down-left", P().To(212, 0.9f, 0.06f).Arc(212, 185, 0.9f, 0.95f, 0.05f).To(45, 1, 0.07f).Lift(), TrickId.Kickflip);
            // flicks that clip the rim on their way across (straight lines, not swings)
            Add("kickflip, pull drifts right", P().To(185, 1, 0.08f).Arc(185, 162, 1, 1, 0.05f).To(45, 1, 0.07f).Lift(), TrickId.Kickflip);
            Add("kickflip, drift and a slower flick", P().To(185, 1, 0.08f).Arc(185, 160, 1, 1, 0.05f).To(50, 1, 0.1f).Lift(), TrickId.Kickflip);
            Add("kickflip flicked wide (65°)", P().To(180, 1, 0.08f).To(65, 1, 0.07f).Lift(), TrickId.Kickflip);
            Add("heelflip flicked wide (295°)", P().To(180, 1, 0.08f).To(295, 1, 0.07f).Lift(), TrickId.Heelflip);
            Add("heelflip, pull drifts left", P().To(175, 1, 0.08f).Arc(175, 198, 1, 1, 0.05f).To(315, 1, 0.07f).Lift(), TrickId.Heelflip);
            Add("heelflip, pull lands down-right", P().To(150, 0.9f, 0.08f).To(315, 0.9f, 0.07f).Lift(), TrickId.Heelflip);
            Add("kickflip, thumb lifts mid-flick", P().To(180, 1, 0.08f).Hold(0.03f).LiftAt(45, 1), TrickId.Kickflip);
            Add("kickflip, thumb lifts early", P().To(180, 1, 0.08f).To(70, 0.25f, 0.03f).LiftAt(55, 0.5f), TrickId.Kickflip);
            Add("ollie, thumb lifts mid-flick", P().To(180, 1, 0.08f).Hold(0.03f).LiftAt(5, 0.9f), TrickId.Ollie);
            Add("360 flip from down-left", P().To(240, 0.85f, 0.08f).Arc(240, 180, 0.85f, 0.85f, 0.08f).To(50, 0.85f, 0.07f).Lift(), TrickId.TreFlip);
            Add("360 flip flicked early", P().To(270, 0.9f, 0.08f).Arc(270, 220, 0.9f, 0.9f, 0.06f).To(45, 0.9f, 0.07f).Lift(), TrickId.TreFlip);
            Add("360 flip small circle", P().To(270, 0.65f, 0.08f).Arc(270, 180, 0.65f, 0.7f, 0.1f).To(50, 0.7f, 0.07f).Lift(), TrickId.TreFlip);
            Add("360 flip, thumb lifts mid-flick", P().To(270, 1, 0.08f).Arc(270, 180, 1, 1, 0.1f).Hold(0.02f).LiftAt(45, 0.9f), TrickId.TreFlip);
            Add("360 flip cutting inside", P().To(265, 0.9f, 0.08f).Arc(265, 175, 0.9f, 0.9f, 0.1f, 0.55f).To(50, 0.9f, 0.07f).Lift(), TrickId.TreFlip);
            Add("laser flip from down-right", P().To(125, 0.85f, 0.08f).Arc(125, 180, 0.85f, 0.85f, 0.08f).To(310, 0.85f, 0.07f).Lift(), TrickId.LaserFlip);
            Add("varial kickflip, short swing", P().To(180, 0.9f, 0.08f).Arc(180, 148, 0.9f, 0.9f, 0.05f).To(45, 0.9f, 0.07f).Lift(), TrickId.VarialKickflip);
            Add("inward heelflip, swing to the side", P().To(180, 1, 0.08f).Arc(180, 95, 1, 1, 0.1f).To(315, 1, 0.07f).Lift(), TrickId.InwardHeelflip);
            Add("hardflip landing E", P().To(180, 1, 0.08f).Arc(180, 230, 1, 1, 0.06f).To(80, 1, 0.07f).Lift(), TrickId.Hardflip);
            Add("bs shove-it dipping", P().To(180, 0.9f, 0.08f).Arc(180, 90, 0.9f, 0.9f, 0.14f, 0.6f).Lift(), TrickId.BSShove);
            Add("fs shove-it dipping", P().To(180, 0.9f, 0.08f).Arc(180, 270, 0.9f, 0.9f, 0.14f, 0.6f).Lift(), TrickId.FSShove);
            Add("slow kickflip", P().To(180, 0.9f, 0.15f).Hold(0.1f).To(40, 0.9f, 0.15f).Lift(), TrickId.Kickflip);
            Add("lazy bs shove-it, let go at the side", P().To(180, 1, 0.08f).Arc(180, 95, 1, 1, 0.3f).Lift(), TrickId.BSShove);
            Add("360 shove-it let go early", P().To(270, 1, 0.08f).Arc(270, 150, 1, 1, 0.14f).Lift(), TrickId.BS360Shove);
            Add("sideways sweep from the back is a shove-it", P().To(180, 0.9f, 0.08f).To(85, 0.9f, 0.08f).Lift(), TrickId.BSShove);
            Add("nollie heelflip", P().To(0, 1, 0.08f).To(135, 1, 0.07f).Lift(), TrickId.Heelflip, nollie: true);
            Add("late heelflip", P().To(280, 1, 0.06f).To(280, 0, 0.06f).Lift(), TrickId.Heelflip, inAir: true);
            Add("late backfoot kickflip", P().To(135, 1, 0.06f).To(135, 0, 0.06f).Lift(), TrickId.BackfootKickflip, inAir: true);
            Add("late backfoot heelflip", P().To(225, 1, 0.06f).To(225, 0, 0.06f).Lift(), TrickId.BackfootHeelflip, inAir: true);
            Add("late bs shove-it (swing)", P().To(180, 1, 0.06f).Arc(180, 90, 1, 1, 0.12f).Lift(), TrickId.BSShove, inAir: true);
            Add("triple kickflip", P().To(180, 1, 0.08f).To(45, 1, 0.07f).Arc(45, 140, 1, 1, 0.1f).Lift(), TrickId.TripleKickflip);
            Add("quad kickflip", P().To(180, 1, 0.08f).To(45, 1, 0.07f).Arc(45, 185, 1, 1, 0.14f).Lift(), TrickId.QuadKickflip);
            Add("quad heelflip", P().To(180, 1, 0.08f).To(315, 1, 0.07f).Arc(315, 175, 1, 1, 0.14f).Lift(), TrickId.QuadHeelflip);

            // ----- must not fire -----
            Add("manual hold (half back)", P().To(180, 0.45f, 0.1f).Hold(0.8f).Lift(), null);
            Add("thumb rests in the middle", P().To(30, 0.2f, 0.1f).Hold(0.5f).Lift(), null);
            Add("pull back, drift, let go in the air", P().To(180, 1, 0.08f).Arc(180, 160, 1, 1, 0.05f).Hold(0.1f).Lift(), null, inAir: true);
            Add("held back from the air into a manual, let go", P().To(180, 1, 0.08f).Hold(0.2f).Landed().Hold(0.4f).Lift(), null, inAir: true);
            Add("manual, thumb resting, let go", P().To(180, 0.42f, 0.1f).Hold(0.8f).Lift(), null, manual: true);

            // ----- out of manuals: the thumb resting on the tail short of the rim is the pull-back -----
            Add("kickflip out of a manual", P().To(180, 0.42f, 0.1f).Hold(0.4f).To(45, 1, 0.08f).Lift(), TrickId.Kickflip, manual: true);
            Add("ollie out of a manual", P().To(180, 0.4f, 0.1f).Hold(0.4f).To(0, 1, 0.08f).Lift(), TrickId.Ollie, manual: true);
            Add("nollie out of a nose manual", P().To(0, 0.4f, 0.1f).Hold(0.4f).To(180, 1, 0.08f).Lift(), TrickId.Ollie, nollie: true, manual: true);
            Add("bs shove-it out of a manual", P().To(180, 0.42f, 0.1f).Hold(0.3f).Arc(180, 85, 0.42f, 1f, 0.12f).Lift(), TrickId.BSShove, manual: true);
            Add("held back from the air into a manual, flick", P().To(180, 1, 0.08f).Hold(0.2f).Landed().Hold(0.3f).To(0, 1, 0.07f).Lift(), TrickId.Ollie, inAir: true);

            // ----- the trick board: finger paths in pixels on a 600 × 204 px board -----
            AddBoard("ollie, up the board", B().Touch(0f, -0.75f).Move(0f, 300f, 0.1f).Lift(), TrickId.Ollie);
            AddBoard("ollie, short swipe", B().Touch(0f, -0.7f).Move(0f, 200f, 0.08f).Lift(), TrickId.Ollie);
            AddBoard("ollie, thumb drifts right (8°)", B().Touch(0.1f, -0.75f).Move(40f, 300f, 0.1f).Lift(), TrickId.Ollie);
            AddBoard("ollie, thumb drifts left (9°)", B().Touch(0f, -0.75f).Move(-45f, 290f, 0.1f).Lift(), TrickId.Ollie);
            AddBoard("ollie, touched off-centre on the tail", B().Touch(0.55f, -0.7f).Move(-10f, 280f, 0.1f).Lift(), TrickId.Ollie);
            AddBoard("ollie, rest on the tail first", B().Touch(0f, -0.75f).Hold(0.4f).Move(0f, 280f, 0.1f).Lift(), TrickId.Ollie);
            AddBoard("kickflip, up and out past the nose's corner", B().Touch(0f, -0.75f).Move(140f, 320f, 0.1f).Lift(), TrickId.Kickflip);
            AddBoard("kickflip, up-right", B().Touch(0f, -0.75f).Move(130f, 280f, 0.1f).Lift(), TrickId.Kickflip);
            AddBoard("kickflip, short and wide", B().Touch(0f, -0.75f).Move(110f, 190f, 0.08f).Lift(), TrickId.Kickflip);
            AddBoard("heelflip, up and out to the left", B().Touch(0f, -0.75f).Move(-140f, 320f, 0.1f).Lift(), TrickId.Heelflip);
            AddBoard("bs shove-it, round the right edge", B().Touch(0f, -0.75f).Swing(180f, 90f, 110f, 0.15f).Lift(), TrickId.BSShove);
            AddBoard("fs shove-it, round the left edge", B().Touch(0f, -0.75f).Swing(180f, 270f, 110f, 0.15f).Lift(), TrickId.FSShove);
            AddBoard("bs shove-it, a hook out to the right", B().Touch(0f, -0.75f).Move(90f, 60f, 0.12f).Lift(), TrickId.BSShove);
            AddBoard("varial kickflip: slide right, flick up-right", B().Touch(0f, -0.75f).Move(80f, 0f, 0.06f).Move(80f, 260f, 0.08f).Lift(),
                TrickId.VarialKickflip);
            // (the flick's straight line takes in the end of the slide, so the slide has to go out to the board's edge)
            AddBoard("hardflip: slide to the left edge, flick up-right", B().Touch(0f, -0.75f).Move(-100f, 0f, 0.07f).Move(210f, 260f, 0.08f).Lift(),
                TrickId.Hardflip);
            AddBoard("inward heelflip: slide to the right edge, flick up-left", B().Touch(0f, -0.75f).Move(100f, 0f, 0.07f).Move(-210f, 260f, 0.08f).Lift(),
                TrickId.InwardHeelflip);
            // a swipe that curves a little out to the right, with no corner in it, is just a kickflip (as on the stick)
            AddBoard("curved kickflip swipe stays a kickflip", B().Touch(0f, -0.75f).Swing(180f, 140f, 90f, 0.05f).Move(110f, 260f, 0.08f).Lift(),
                TrickId.Kickflip);
            AddBoard("360 flip, left edge round the tail", B().Touch(-0.9f, 0f).Swing(270f, 180f, 120f, 0.12f).Move(120f, 280f, 0.08f).Lift(),
                TrickId.TreFlip);
            AddBoard("nollie, down the board", B().Touch(0f, 0.75f).Move(0f, -300f, 0.1f).Lift(), TrickId.Ollie, nollie: true);
            AddBoard("late kickflip, tap the right edge", B().Touch(0.9f, 0.05f).Hold(0.06f).Lift(), TrickId.Kickflip, inAir: true);
            AddBoard("late heelflip, flick to the left edge", B().Touch(0f, 0f).Move(-120f, 0f, 0.06f).Lift(), TrickId.Heelflip, inAir: true);
            AddBoard("late backfoot kickflip, tap the tail's right corner", B().Touch(0.8f, -0.9f).Hold(0.06f).Lift(),
                TrickId.BackfootKickflip, inAir: true);
            AddBoard("tail tapped: nothing", B().Touch(0f, -0.75f).Hold(0.1f).Lift(), null);
            AddBoard("tail held then let go: nothing", B().Touch(0f, -0.75f).Hold(0.8f).Lift(), null);
            AddBoard("middle pressed: nothing", B().Touch(0f, 0f).Hold(0.5f).Lift(), null);
            AddBoard("grab held in the air: nothing fires", B().Touch(0.9f, 0f).Hold(0.6f).Lift(), null, inAir: true);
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
                var stick = new FlickStick { HeldPull = c.Manual, ReleaseOllie = !c.Board };
                TrickId? got = null;
                bool nollie = false, air = c.InAir;
                foreach (Frame f in c.Path.Frames)
                {
                    if (f.Landed) air = false;
                    FlickStick.Result r = f.Released
                        ? stick.Update(f.Stick, false, true, air, Dt)
                        : stick.Update(f.Stick, true, false, air, Dt);
                    if (r.Fired) { got = r.Trick; nollie = r.Nollie; }
                    else if (r.Upgraded) got = r.Trick;
                }
                bool ok = c.Want == null ? got == null : got == c.Want && nollie == c.Nollie;
                if (!ok) failed++;
                sb.AppendLine((ok ? "PASS  " : "FAIL  ") + c.Name.PadRight(34) + " want " + (c.Want?.ToString() ?? "nothing") +
                              (c.Nollie ? " (nollie)" : "") + ", got " + (got?.ToString() ?? "nothing") + (got != null && nollie ? " (nollie)" : ""));
            }
            int stickFailed = failed;
            sb.Insert(0, "[Flick City] Trick stick: " + (cases.Count - stickFailed) + "/" + cases.Count + " passed\n");

            // Grab tweaks: holding a plain grab where it's held, sliding to another zone (FlickStick N = 0, clockwise).
            int[,] tweaks =
            {
                // plain, from, to, want
                { GrabBook.Indy, FlickStick.E, FlickStick.N, GrabBook.Nosebone },
                { GrabBook.Indy, FlickStick.E, FlickStick.NE, GrabBook.Nosebone },
                { GrabBook.Indy, FlickStick.E, FlickStick.S, GrabBook.Tailbone },
                { GrabBook.Indy, FlickStick.E, FlickStick.W, GrabBook.TuckKnee },
                { GrabBook.Mute, FlickStick.NE, FlickStick.N, GrabBook.MuteNosebone },
                { GrabBook.Mute, FlickStick.NE, FlickStick.E, GrabBook.MuteTailbone },
                { GrabBook.Mute, FlickStick.NE, FlickStick.W, GrabBook.MuteTuckKnee },
                { GrabBook.Stalefish, FlickStick.SW, FlickStick.W, GrabBook.StaleNosebone },
                { GrabBook.Stalefish, FlickStick.SW, FlickStick.S, GrabBook.StaleTailbone },
                { GrabBook.Stalefish, FlickStick.SW, FlickStick.E, GrabBook.StaleTuckKnee },
                { GrabBook.Melon, FlickStick.W, FlickStick.N, GrabBook.BSTweak },
                { GrabBook.Melon, FlickStick.W, FlickStick.S, GrabBook.Stiffy },
                { GrabBook.Melon, FlickStick.W, FlickStick.E, GrabBook.DoubleGrab },
                { GrabBook.Method, FlickStick.NW, FlickStick.N, GrabBook.ChristAir },
                { GrabBook.Method, FlickStick.NW, FlickStick.W, GrabBook.Coffin },
                { GrabBook.Method, FlickStick.NW, FlickStick.E, GrabBook.CrossBone },
                { GrabBook.NoseGrab, FlickStick.N, FlickStick.S, GrabBook.RocketAir },
                { GrabBook.NoseGrab, FlickStick.N, FlickStick.NE, GrabBook.FSShiftyNose },
                { GrabBook.NoseGrab, FlickStick.N, FlickStick.NW, GrabBook.BSShiftyNose },
                { GrabBook.TailGrab, FlickStick.S, FlickStick.N, GrabBook.NoFootAir },
                { GrabBook.TailGrab, FlickStick.S, FlickStick.SE, GrabBook.FSShiftyTail },
                { GrabBook.TailGrab, FlickStick.S, FlickStick.SW, GrabBook.BSShiftyTail },
                { GrabBook.Crail, FlickStick.SE, FlickStick.N, 0 },
                { GrabBook.Indy, FlickStick.E, FlickStick.E, 0 },
            };
            int n = tweaks.GetLength(0), tweakFailed = 0;
            var tb = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                int got = GrabBook.Tweak(tweaks[i, 0], tweaks[i, 1], tweaks[i, 2]);
                bool ok = got == tweaks[i, 3];
                if (!ok) tweakFailed++;
                tb.AppendLine((ok ? "PASS  " : "FAIL  ") + ("grab " + GrabBook.Name(tweaks[i, 0]) + " " + tweaks[i, 1] + "→" + tweaks[i, 2]).PadRight(34) +
                              " want " + (tweaks[i, 3] == 0 ? "nothing" : GrabBook.Name(tweaks[i, 3])) + ", got " + (got == 0 ? "nothing" : GrabBook.Name(got)));
            }
            // every advanced grab can be reached and finds its way back to its plain grab
            for (int g = GrabBook.Stalefish + 1; g < GrabBook.Count; g++)
            {
                int plain = GrabBook.Plain(g);
                bool reach = false;
                for (int to = 0; to < 8 && plain > 0; to++) reach |= GrabBook.Tweak(plain, GrabBook.Home(plain), to) == g;
                if (!reach) { tweakFailed++; tb.AppendLine("FAIL  " + GrabBook.Name(g) + " can't be reached"); }
            }
            failed += tweakFailed;
            sb.AppendLine("[Flick City] Grab tweaks: " + (n - tweakFailed) + "/" + n + " passed (and every advanced grab reachable: " +
                          (tweakFailed == 0 ? "yes" : "no") + ")");
            sb.Append(tb);
            return sb.ToString();
        }
    }
}
