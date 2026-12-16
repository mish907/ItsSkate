using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The trick list: every move with a picture of how to do it on the trick stick, like a game guide's chart. Each
    /// picture is drawn here into a small texture: the stick's ring, then the move in gold, a dot where the thumb
    /// starts and an arrow where it goes (or a big dot to hold the stick at). The moves are FlickStick's, GrabBook's
    /// and GrindBook's, so the pictures match what the game actually reads. With the trick board (BoardPad) the
    /// picture is the board from above instead, the same move drawn on it from where the thumb goes down, holds as a
    /// dot on the part to press and taps as a ring.
    /// </summary>
    public static class TrickList
    {
        public class Entry
        {
            public string Name, How;
            public Texture2D Icon;
            internal Gesture G;
        }

        public class Category
        {
            public string Name, Note;
            public readonly List<Entry> Entries = new List<Entry>();
        }

        // ------------------------------------------------------------------ the moves, as strokes on the stick

        // Stick angles: 0 = up, clockwise, like FlickStick's zones (N = 0, NE = 45 ...).
        const float Up = 0f, UpRight = 45f, Right = 90f, DownRight = 135f, Down = 180f, DownLeft = 225f, Left = 270f, UpLeft = 315f;

        internal class Gesture
        {
            public readonly List<List<Vector2>> Strokes = new List<List<Vector2>>();   // each ends in an arrow
            public Vector2? Start, Hold;
            public bool Nothing;   // no stick at all
            List<Vector2> cur;
            Vector2 at;

            static Vector2 P(float a, float r) => new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * r;

            public Gesture From(float a, float r = 0.85f)
            {
                at = P(a, r);
                Start ??= at;
                cur = new List<Vector2> { at };
                Strokes.Add(cur);
                return this;
            }

            public Gesture FromCenter()
            {
                at = Vector2.zero;
                Start ??= at;
                cur = new List<Vector2> { at };
                Strokes.Add(cur);
                return this;
            }

            public Gesture Line(float a, float r = 0.85f)
            {
                at = P(a, r);
                cur.Add(at);
                return this;
            }

            /// <summary>Round the rim to angle `to` (it may run past 360 or below 0, to say which way round).</summary>
            public Gesture Arc(float from, float to, float r = 0.85f)
            {
                int n = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(to - from) / 8f));
                for (int i = 1; i <= n; i++) cur.Add(at = P(Mathf.Lerp(from, to, i / (float)n), r));
                return this;
            }

            /// <summary>A second stroke beside the first, shifted sideways (back down after an impossible's flick).</summary>
            public Gesture Then(float a0, float a1, Vector2 shift)
            {
                cur = new List<Vector2> { P(a0, 0.85f) + shift, P(a1, 0.85f) + shift };
                Strokes.Add(cur);
                return this;
            }

            public static Gesture HoldAt(float a, float r = 0.8f) => new Gesture { Hold = P(a, r) };
            public static Gesture None() => new Gesture { Nothing = true };

            /// <summary>On the trick board: a quick tap there (drawn as a ring).</summary>
            public static Gesture TapAt(float a, float r = 0.8f) => new Gesture { Tap = P(a, r) };

            /// <summary>On the trick board: tap there, then hold it (a ring round a dot).</summary>
            public static Gesture TapThenHold(float a, float r = 0.8f) => new Gesture { Tap = P(a, r), Hold = P(a, r) };

            public Vector2? Tap;
        }

        static Gesture G() => new Gesture();

        static readonly List<Category> categories = new List<Category>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => categories.Clear();

        static Category Cat(string name, string note)
        {
            var c = new Category { Name = name, Note = note };
            categories.Add(c);
            return c;
        }

        static void Add(Category c, string name, string how, Gesture g) => c.Entries.Add(new Entry { Name = name, How = how, G = g });

        /// <summary>The categories, their pictures drawn the first time they're asked for.</summary>
        public static List<Category> Categories
        {
            get
            {
                if (categories.Count == 0) Build();
                return categories;
            }
        }

        /// <summary>Draw the list again (the controls changed between the trick board and the stick).</summary>
        public static void Rebuild()
        {
            foreach (Category c in categories)
                foreach (Entry e in c.Entries)
                    if (e.Icon != null) Object.Destroy(e.Icon);
            categories.Clear();
        }

        /// <summary>The pictures show the trick board (a phone with a board scheme) rather than the stick.</summary>
        static bool OnBoard => Application.isMobilePlatform && SkateControls.Scheme != ControlScheme.Stick;

        static bool board;

        // the stick's words, or the trick board's
        static string Say(string stick, string onBoard) => board ? onBoard : stick;

        static void Build()
        {
            board = OnBoard;
            Category f = Cat("FLIP TRICKS", Say(
                "Pull the stick back, then flick it. A snappy flick pops higher. Swinging round the edge is a shove-it: " +
                "round the right backside, round the left frontside.",
                "Put your thumb on the tail, then swipe. A snappy swipe pops higher. Swinging round an edge is a " +
                "shove-it: round the right backside, round the left frontside."));
            Add(f, "Ollie", Say("Back, then up", "Tail, then straight up the board"), G().From(Down).Line(Up));
            Add(f, "Kickflip", Say("Back, then flick up-right", "Tail, then up and out past the nose's right corner"),
                G().From(Down).Line(UpRight));
            Add(f, "Heelflip", Say("Back, then flick up-left", "Tail, then up and out past the nose's left corner"),
                G().From(Down).Line(UpLeft));
            Add(f, "Double Kickflip", Say("Kickflip, keep sweeping round", "Kickflip, keep curling round"),
                G().From(Down).Line(UpRight).Arc(UpRight, 125f));
            Add(f, "Triple / Quad Kickflip", Say("Kickflip, sweep on round to the bottom (heelflips: the other way)",
                    "Kickflip, keep curling right round the tail (heelflips: the other way)"),
                G().From(Down).Line(UpRight).Arc(UpRight, 175f));
            Add(f, "BS Pop Shove-it", Say("Back, round to the right", "Tail, round the right edge"), G().From(Down).Arc(Down, Right));
            Add(f, "FS Pop Shove-it", Say("Back, round to the left", "Tail, round the left edge"), G().From(Down).Arc(Down, Left));
            Add(f, "BS 360 Shove-it", Say("Left, round the bottom to the right", "Left edge, round the tail to the right edge"),
                G().From(Left).Arc(Left, Right));
            Add(f, "FS 360 Shove-it", Say("Right, round the bottom to the left", "Right edge, round the tail to the left edge"),
                G().From(Right).Arc(Right, Left));
            Add(f, "Impossible", Say("Back, up, and straight back down", "Tail, up, and straight back down"),
                G().From(Down).Line(Up).Then(Up, Down, new Vector2(0.16f, 0f)));
            // the front foot steps off onto the ground: that's the brake, the left thumb's
            Add(f, "No Comply", Say("Brake (left thumb down) while you hold it back, then up",
                    "Brake (left side down) with your thumb on the tail, then straight up"),
                G().From(Down).Line(Up));

            // A shove-it and a flip in one: the shove-it's swing, then the flip's flick (or swing on into it).
            Category v = Cat("SHOVE-IT + FLIP", Say(
                "Do the shove-it part round the edge, then flick the flip: up-right a kickflip, up-left a heelflip. From " +
                "straight back it's a 180 shove-it, from the other side round the bottom a 360.",
                "Do the shove-it part round the tail, then flick the flip off a corner of the nose: the right a " +
                "kickflip, the left a heelflip. From the tail it's a 180 shove-it, from the other edge round the tail a 360."));
            Add(v, "Varial Kickflip", Say("BS shove-it + kickflip: back, a little right, up-right",
                    "BS shove-it + kickflip: tail, slide right, then flick out past the right corner"),
                G().From(Down).Arc(Down, DownRight).Line(UpRight));
            Add(v, "Inward Heelflip", Say("BS shove-it + heelflip: back, a little right, flick up-left",
                    "BS shove-it + heelflip: tail, slide right, then flick out past the left corner"),
                G().From(Down).Arc(Down, DownRight).Line(UpLeft));
            Add(v, "Hardflip", Say("FS shove-it + kickflip: back, a little left, flick up-right",
                    "FS shove-it + kickflip: tail, slide left, then flick out past the right corner"),
                G().From(Down).Arc(Down, DownLeft).Line(UpRight));
            Add(v, "Varial Heelflip", Say("FS shove-it + heelflip: back, a little left, up-left",
                    "FS shove-it + heelflip: tail, slide left, then flick out past the left corner"),
                G().From(Down).Arc(Down, DownLeft).Line(UpLeft));
            Add(v, "360 Flip", Say("BS 360 shove-it + kickflip: left, down, flick up-right",
                    "BS 360 shove-it + kickflip: left edge, round the tail, flick out past the right corner"),
                G().From(Left).Arc(Left, Down).Line(UpRight));
            Add(v, "360 Inward Heelflip", Say("BS 360 shove-it + heelflip: left, down, flick up-left",
                    "BS 360 shove-it + heelflip: left edge, round the tail, flick out past the left corner"),
                G().From(Left).Arc(Left, Down).Line(UpLeft));
            Add(v, "360 Hardflip", Say("FS 360 shove-it + kickflip: right, down, flick up-right",
                    "FS 360 shove-it + kickflip: right edge, round the tail, flick out past the right corner"),
                G().From(Right).Arc(Right, Down).Line(UpRight));
            Add(v, "Laser Flip", Say("FS 360 shove-it + heelflip: right, down, flick up-left",
                    "FS 360 shove-it + heelflip: right edge, round the tail, flick out past the left corner"),
                G().From(Right).Arc(Right, Down).Line(UpLeft));

            Category n = Cat("NOLLIE & LATE", Say(
                "Nollie: push the stick up first instead of back, the same moves upside down. Late tricks: in the air, a " +
                "quick flick out and straight back (toward the tail's corners, the back foot flicks).",
                "Nollie: start on the nose instead of the tail, the same moves upside down. Late tricks: in the air, a " +
                "quick tap on the board, or a flick out to it from the middle (the tail's corners: the back foot)."));
            Add(n, "Nollie", Say("Up, then down", "Nose, then straight down the board"), G().From(Up).Line(Down));
            Add(n, "Nollie Kickflip", Say("Up, then flick down-left", "Nose, then off the tail's left corner"), G().From(Up).Line(DownLeft));
            Add(n, "Nollie Heelflip", Say("Up, then flick down-right", "Nose, then off the tail's right corner"), G().From(Up).Line(DownRight));
            Add(n, "Nollie Shove-it", Say("Up, round to either side", "Nose, round either edge"), G().From(Up).Arc(Up, Right));
            Add(n, "Late Kickflip", Say("In the air: out right and back", "In the air: tap the right edge"),
                board ? Gesture.TapAt(Right) : G().FromCenter().Line(Right).Back(Right));
            Add(n, "Late Heelflip", Say("In the air: out left and back", "In the air: tap the left edge"),
                board ? Gesture.TapAt(Left) : G().FromCenter().Line(Left).Back(Left));
            Add(n, "Late Shove-it", Say("In the air: back, round to the right (BS) or left (FS)",
                    "In the air: tail, round the right edge (BS) or the left (FS)"),
                G().From(Down).Arc(Down, Right));
            Add(n, "Late Impossible", Say("In the air: out up and back", "In the air: tap the nose"),
                board ? Gesture.TapAt(Up) : G().FromCenter().Line(Up).Back(Up));
            Add(n, "Late Backfoot Kickflip", Say("In the air: out down-right and back", "In the air: tap the tail's right corner"),
                board ? Gesture.TapAt(DownRight) : G().FromCenter().Line(DownRight).Back(DownRight));
            Add(n, "Late Backfoot Heelflip", Say("In the air: out down-left and back", "In the air: tap the tail's left corner"),
                board ? Gesture.TapAt(DownLeft) : G().FromCenter().Line(DownLeft).Back(DownLeft));

            Category g = Cat("GRABS", Say(
                "In the air: hold the stick. Let go before you land. Holding one, slide to tweak it (the next two tabs).",
                "In the air: hold part of the board. Let go before you land. Holding one, slide to tweak it (the next two tabs)."));
            Add(g, "Indy", Say("Hold right", "Hold the right edge"), Gesture.HoldAt(Right));
            Add(g, "Melon", Say("Hold left", "Hold the left edge"), Gesture.HoldAt(Left));
            Add(g, "Tail Grab", Say("Hold down", "Hold the tail"), Gesture.HoldAt(Down));
            Add(g, "Nose Grab", Say("Hold up", "Hold the nose"), Gesture.HoldAt(Up));
            Add(g, "Mute", Say("Hold up-right", "Hold the nose's right corner"), Gesture.HoldAt(UpRight));
            Add(g, "Method", Say("Hold up-left", "Hold the nose's left corner"), Gesture.HoldAt(UpLeft));
            Add(g, "Crail", Say("Hold down-right", "Hold the tail's right corner"), Gesture.HoldAt(DownRight));
            Add(g, "Stalefish", Say("Hold down-left", "Hold the tail's left corner"), Gesture.HoldAt(DownLeft));

            // Advanced grabs: hold a plain grab, then slide from there: toward the nose, toward the tail, or across.
            Category tw = Cat("TWEAKED GRABS", Say(
                "Hold a grab, then slide the stick from there: up toward the nose bones the front leg, down toward the " +
                "tail the back leg, across to the other side tucks a knee. Slide back to undo it.",
                "Hold a grab, then slide your thumb along the board: toward the nose bones the front leg, toward the " +
                "tail the back leg, across to the other edge tucks a knee. Slide back to undo it."));
            Add(tw, "Nosebone", Say("Indy, slide up", "Indy (right edge), slide up to the nose"), G().From(Right, 0.8f).Arc(Right, Up, 0.8f));
            Add(tw, "Tailbone", Say("Indy, slide down", "Indy, slide down to the tail"), G().From(Right, 0.8f).Arc(Right, Down, 0.8f));
            Add(tw, "Tuck Knee", Say("Indy, slide across to the left", "Indy, slide across to the left edge"),
                G().From(Right, 0.8f).Line(Left, 0.8f));
            Add(tw, "Mute Nosebone", Say("Mute, slide up", "Mute (nose's right corner), slide up to the nose"),
                G().From(UpRight, 0.8f).Arc(UpRight, Up, 0.8f));
            Add(tw, "Mute Tailbone", Say("Mute, slide down the right side", "Mute, slide down the right edge"),
                G().From(UpRight, 0.8f).Arc(UpRight, 125f, 0.8f));
            Add(tw, "Mute Tuck Knee", Say("Mute, slide across to the left", "Mute, slide across to the left edge"),
                G().From(UpRight, 0.8f).Line(Left, 0.8f));
            Add(tw, "Stale Nosebone", Say("Stalefish, slide up the left side", "Stalefish (tail's left corner), slide up the left edge"),
                G().From(DownLeft, 0.8f).Arc(DownLeft, 290f, 0.8f));
            Add(tw, "Stale Tailbone", Say("Stalefish, slide down", "Stalefish, slide down to the tail"),
                G().From(DownLeft, 0.8f).Arc(DownLeft, Down, 0.8f));
            Add(tw, "Stale Tuck Knee", Say("Stalefish, slide across to the right", "Stalefish, slide across to the right edge"),
                G().From(DownLeft, 0.8f).Line(Right, 0.8f));
            Add(tw, "BS Tweak", Say("Melon, slide up", "Melon (left edge), slide up to the nose"), G().From(Left, 0.8f).Arc(Left, 360f, 0.8f));
            Add(tw, "Stiffy", Say("Melon, slide down", "Melon, slide down to the tail"), G().From(Left, 0.8f).Arc(Left, Down, 0.8f));
            Add(tw, "Double Grab", Say("Melon, slide across to the right", "Melon, slide across to the right edge"),
                G().From(Left, 0.8f).Line(Right, 0.8f));

            Category big = Cat("BIG GRABS", Say(
                "The same slides from method, the nose grab and the tail grab. From the nose or tail, sliding sideways " +
                "is a shifty: to the right frontside, to the left backside. They need a big air.",
                "The same slides from method, the nose grab and the tail grab. From the nose or tail, sliding sideways " +
                "is a shifty: to the right frontside, to the left backside. They need a big air."));
            Add(big, "Christ Air", Say("Method, slide up", "Method (nose's left corner), slide up to the nose"),
                G().From(UpLeft, 0.8f).Arc(UpLeft, 360f, 0.8f));
            Add(big, "Coffin", Say("Method, slide down the left side", "Method, slide down the left edge"),
                G().From(UpLeft, 0.8f).Arc(UpLeft, 250f, 0.8f));
            Add(big, "Cross Bone", Say("Method, slide across to the right", "Method, slide across to the right edge"),
                G().From(UpLeft, 0.8f).Line(Right, 0.8f));
            Add(big, "Rocket Air", Say("Nose grab, slide down", "Nose grab, slide down to the tail"), G().From(Up, 0.8f).Line(Down, 0.8f));
            Add(big, "FS Shifty Nose Grab", Say("Nose grab, slide right", "Nose grab, slide to the right"),
                G().From(Up, 0.8f).Arc(Up, 70f, 0.8f));
            Add(big, "BS Shifty Nose Grab", Say("Nose grab, slide left", "Nose grab, slide to the left"),
                G().From(Up, 0.8f).Arc(Up, -70f, 0.8f));
            Add(big, "No-foot Air", Say("Tail grab, slide up", "Tail grab, slide up to the nose"), G().From(Down, 0.8f).Line(Up, 0.8f));
            Add(big, "FS Shifty Tail Grab", Say("Tail grab, slide right", "Tail grab, slide to the right"),
                G().From(Down, 0.8f).Arc(Down, 110f, 0.8f));
            Add(big, "BS Shifty Tail Grab", Say("Tail grab, slide left", "Tail grab, slide to the left"),
                G().From(Down, 0.8f).Arc(Down, 250f, 0.8f));

            // Grinds: pushed in the air as you come onto it, read against the rail's side (drawn here with the rail on
            // your right): down then toward it, like the user's drawings. On the board: the part of it you press.
            Category r = Cat("GRINDS & WALLS", Say(
                "Jump at a rail, ledge or curb and push the stick in the air (no push, no grind). Board straight along " +
                "it. Drawn with the rail on your right; on your left, the other way. Hold another way to change grind; " +
                "push the same way again for its other version.",
                "Jump at a rail, ledge or curb and press the board in the air (no press, no grind). Board straight along " +
                "it. Drawn with the rail on your right; on your left, the other way. Press somewhere else to change grind; " +
                "press the same spot again for its other version."));
            Add(r, "5-0 (Tail Grind)", Say("Down, then toward the rail", "The tail's corner on the rail's side"),
                board ? Gesture.HoldAt(DownRight) : G().FromCenter().Line(Down, 0.6f).Line(131f, 0.92f));
            Add(r, "Nosegrind", Say("Up, then toward the rail", "The nose's corner on the rail's side"),
                board ? Gesture.HoldAt(UpRight) : G().FromCenter().Line(Up, 0.6f).Line(49f, 0.92f));
            Add(r, "50-50", Say("Toward the rail", "The middle (or the edge on the rail's side)"),
                board ? Gesture.HoldAt(0f, 0f) : G().FromCenter().Line(Right));
            Add(r, "Feeble", Say("Down", "The tail"), board ? Gesture.HoldAt(Down) : G().FromCenter().Line(Down));
            Add(r, "Crooked", Say("Up", "The nose"), board ? Gesture.HoldAt(Up) : G().FromCenter().Line(Up));
            Add(r, "Smith", Say("Down, then away from the rail", "The tail's corner away from the rail"),
                board ? Gesture.HoldAt(DownLeft) : G().FromCenter().Line(Down, 0.6f).Line(229f, 0.92f));
            Add(r, "Overcrook", Say("Up, then away from the rail", "The nose's corner away from the rail"),
                board ? Gesture.HoldAt(UpLeft) : G().FromCenter().Line(Up, 0.6f).Line(311f, 0.92f));
            Add(r, "Willy", Say("Away from the rail", "The edge away from the rail"),
                board ? Gesture.HoldAt(Left) : G().FromCenter().Line(Left));
            Add(r, "Salad Grind", Say("Smith, let go, then push the same way again", "Smith, then press that corner again"),
                board ? Gesture.TapThenHold(DownLeft) : G().FromCenter().Line(Down, 0.6f).Line(229f, 0.92f).Twice());
            Add(r, "Overwilly", Say("Willy, let go, then push away again", "Willy, then press that edge again"),
                board ? Gesture.TapThenHold(Left) : G().FromCenter().Line(Left).Twice());
            Add(r, "Suski", Say("Feeble, let go, then push down again", "Feeble, then press the tail again"),
                board ? Gesture.TapThenHold(Down) : G().FromCenter().Line(Down).Twice());
            Add(r, "Wallride", Say("Going along a wall, jump and push toward it (here on your right)",
                    "Going along a wall, jump and press the edge on its side (here on your right)"),
                board ? Gesture.HoldAt(Right) : G().FromCenter().Line(Right));

            Category s = Cat("SLIDES & MANUALS", Say(
                "Slides: the same, with the board turned sideways across it. Manuals: on the ground, hold the stick " +
                "halfway, or land with it held; flick from there for a trick out of it.",
                "Slides: the same, with the board turned sideways across it. Manuals: on the ground, tap the tail (nose) " +
                "then hold it, or land with your thumb on it; swipe from there for a trick out of it."));
            Add(s, "Boardslide", Say("Toward the rail (Lipslide if the tail went over)", "The middle (Lipslide if the tail went over)"),
                board ? Gesture.HoldAt(0f, 0f) : G().FromCenter().Line(Right));
            Add(s, "Tailslide", Say("Down, then toward the rail", "The tail's corner on the rail's side"),
                board ? Gesture.HoldAt(DownRight) : G().FromCenter().Line(Down, 0.6f).Line(131f, 0.92f));
            Add(s, "Noseslide", Say("Up, then toward the rail", "The nose's corner on the rail's side"),
                board ? Gesture.HoldAt(UpRight) : G().FromCenter().Line(Up, 0.6f).Line(49f, 0.92f));
            Add(s, "Bluntslide", Say("Down", "The tail"), board ? Gesture.HoldAt(Down) : G().FromCenter().Line(Down));
            Add(s, "Nosebluntslide", Say("Up", "The nose"), board ? Gesture.HoldAt(Up) : G().FromCenter().Line(Up));
            Add(s, "Darkslide", Say("Boardslide, let go, then push toward the rail again", "Boardslide, then press the middle again"),
                board ? Gesture.TapThenHold(0f, 0f) : G().FromCenter().Line(Right).Twice());
            Add(s, "Manual", Say("Hold halfway back", "Tap the tail, then hold it"),
                board ? Gesture.TapThenHold(Down) : Gesture.HoldAt(Down, 0.42f));
            Add(s, "Nose Manual", Say("Hold halfway up", "Tap the nose, then hold it"),
                board ? Gesture.TapThenHold(Up) : Gesture.HoldAt(Up, 0.42f));
            Add(s, "Primo", Say("On the ground, hold halfway left or right", "Tap an edge, then hold it"),
                board ? Gesture.TapThenHold(Right) : Gesture.HoldAt(Right, 0.42f));

            // Spins and body flips come from steering and the push / brake side, not the trick stick. (Each note is
            // whole, so it's translated whole.)
            Category sp = Cat("SPINS & FLIPS", board && SkateControls.Scheme == ControlScheme.TiltBoard
                ? "Spins: steer hard as you pop and in the air; hold it longer to go further round. Body flips: in the air " +
                  "with time to go round, tip the phone forward (back), or push (brake) with your left thumb. Keep holding " +
                  "for a double. Land right way up or slam."
                : "Spins: steer hard as you pop and in the air; hold it longer to go further round. Body flips: in the air " +
                  "with time to go round, push (brake): up (down) on the left thumb, W (S), or the left stick. Keep " +
                  "holding for a double. Land right way up or slam.");
            Add(sp, "FS / BS 180, 360 ...", Say("Steer and hold it through the air", "Tilt (steer) and hold it through the air"), Gesture.None());
            Add(sp, "Half-Cab", Say("Rolling fakie, ollie with a 180", "Rolling fakie, ollie with a 180"), Gesture.None());
            Add(sp, "Cab", Say("Rolling fakie, ollie with a 360", "Rolling fakie, ollie with a 360"), Gesture.None());
            Add(sp, "Half-Cab Flip", Say("Rolling fakie, kickflip with a 180", "Rolling fakie, kickflip with a 180"), Gesture.None());
            Add(sp, "Bigspin", Say("BS 360 shove-it with a BS 180", "BS 360 shove-it with a BS 180"), G().From(Left).Arc(Left, Right));
            Add(sp, "Backflip", Say("Big air: pull back (brake side)", "Big air: tip the phone back or pull back"), Gesture.None());
            Add(sp, "Frontflip", Say("Big air: push forward", "Big air: tip the phone forward or push forward"), Gesture.None());
            Add(sp, "Double Backflip", Say("Huge air: keep holding back", "Huge air: keep holding it back"), Gesture.None());

            foreach (Category c in categories)
                foreach (Entry e in c.Entries)
                    e.Icon = Draw(e.G);
        }

        // pushed the same way again: the move drawn a second time, beside the first
        static Gesture Twice(this Gesture g)
        {
            var shift = new Vector2(0.13f, 0.09f);
            var copy = new List<Vector2>();
            foreach (Vector2 p in g.Strokes[0]) copy.Add(p + shift);
            g.Strokes.Add(copy);
            return g;
        }

        // "out and back": a second stroke from the far point home to the middle, beside the first
        static Gesture Back(this Gesture g, float a)
        {
            Vector2 side = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), -Mathf.Sin(a * Mathf.Deg2Rad)) * 0.14f;
            Vector2 far = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * 0.85f;
            var stroke = new List<Vector2> { far + side, side * 0.6f };
            // the way out sits on the other side of the line
            List<Vector2> first = g.Strokes[0];
            for (int i = 0; i < first.Count; i++) first[i] -= side;
            g.Start = first[0];
            g.Strokes.Add(stroke);
            return g;
        }

        // ------------------------------------------------------------------ drawing the pictures

        const int Size = 96;
        static readonly Color Gold = new Color(1f, 0.80f, 0.22f), Ring = new Color(0.62f, 0.64f, 0.68f);

        static Texture2D Draw(Gesture g)
        {
            var ring = new float[Size * Size];
            var ink = new float[Size * Size];
            float half = Size * 0.5f, scale = half * 0.82f;
            // on the trick board the stick's sides are the board's edges, so the picture is squeezed sideways onto it
            float sx = board ? 0.6f : 1f;
            Vector2 C(Vector2 p) => new Vector2(half + p.x * scale * sx, half + p.y * scale);

            if (board)
            {
                // the deck from above, nose up: its outline and the lines where the tail and nose kick up
                float hw = scale * 0.5f, hh = half * 0.96f, straight = hh - hw;
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float cx = x + 0.5f - half, cy = y + 0.5f - half;
                        float d = new Vector2(cx, Mathf.Max(0f, Mathf.Abs(cy) - straight)).magnitude - hw;
                        float kick = d < 0f ? Mathf.Clamp01(1.2f - Mathf.Abs(Mathf.Abs(cy) - hh * 0.62f)) * 0.5f : 0f;
                        ring[y * Size + x] = Mathf.Max(Mathf.Clamp01(1.6f - Mathf.Abs(d)), kick);
                    }
            }
            else
            {
                // the stick's ring, and a faint centre
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float d = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude;
                        ring[y * Size + x] = Mathf.Max(Mathf.Clamp01(1.6f - Mathf.Abs(d - scale)),
                            Mathf.Clamp01(2.5f - d) * 0.6f);
                    }
            }

            float w = Size * 0.055f;
            foreach (List<Vector2> s in g.Strokes)
            {
                for (int i = 1; i < s.Count; i++) Segment(ink, C(s[i - 1]), C(s[i]), w);
                if (s.Count >= 2)
                {
                    // an arrowhead along the stroke's last stretch
                    Vector2 tip = C(s[s.Count - 1]);
                    Vector2 back = tip, prev = tip;
                    for (int i = s.Count - 2; i >= 0; i--)
                    {
                        prev = C(s[i]);
                        if ((prev - tip).magnitude > Size * 0.12f) break;
                    }
                    Vector2 dir = (tip - prev).normalized;
                    float len = Size * 0.13f;
                    Segment(ink, tip, tip - (Vector2)(Quaternion.Euler(0f, 0f, 30f) * dir) * len, w);
                    Segment(ink, tip, tip - (Vector2)(Quaternion.Euler(0f, 0f, -30f) * dir) * len, w);
                }
            }
            if (g.Start.HasValue && g.Strokes.Count > 0) Disc(ink, C(g.Start.Value), Size * 0.055f);
            if (g.Hold.HasValue)
            {
                // on the stick, pushed out there from the middle; on the board, pressed right there
                if (!board) Segment(ink, C(Vector2.zero), C(g.Hold.Value), w * 0.7f);
                Disc(ink, C(g.Hold.Value), Size * (g.Tap.HasValue ? 0.07f : 0.11f));
            }
            if (g.Tap.HasValue)
            {
                // a ring for a tap
                Vector2 c = C(g.Tap.Value);
                float rad = Size * 0.13f;
                for (int i = 0; i < 24; i++)
                {
                    float a0 = i * Mathf.PI * 2f / 24f, a1 = (i + 1) * Mathf.PI * 2f / 24f;
                    Segment(ink, c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * rad,
                        c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * rad, w * 0.6f);
                }
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[Size * Size];
            for (int i = 0; i < px.Length; i++)
            {
                float a = Mathf.Max(ring[i] * 0.8f, ink[i]);
                px[i] = Color.Lerp(Ring, Gold, ink[i]);
                px[i].a = (byte)(a * 255f);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        // a thick line, antialiased, kept as the strongest cover per pixel
        static void Segment(float[] buf, Vector2 a, Vector2 b, float width)
        {
            float r = width * 0.5f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 1)), x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 1)), y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 1));
            Vector2 ab = b - a;
            float l2 = Mathf.Max(ab.sqrMagnitude, 1e-6f);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                    float d = (p - (a + ab * t)).magnitude;
                    int i = y * Size + x;
                    buf[i] = Mathf.Max(buf[i], Mathf.Clamp01(r - d + 0.5f));
                }
        }

        static void Disc(float[] buf, Vector2 c, float radius) => Segment(buf, c, c, radius * 2f);
    }
}
