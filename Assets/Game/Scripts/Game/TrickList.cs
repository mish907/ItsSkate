using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The trick list: every move with a picture of how to do it on the trick stick, like a game guide's chart. Each
    /// picture is drawn here into a small texture: the stick's ring, then the move in gold, a dot where the thumb
    /// starts and an arrow where it goes (or a big dot to hold the stick at). The moves are FlickStick's, GrabBook's
    /// and GrindBook's, so the pictures match what the game actually reads.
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

        static void Build()
        {
            Category f = Cat("FLIP TRICKS", "Pull the stick back, then flick it. A snappy flick pops higher. Swinging round " +
                                            "the edge is a shove-it: round the right backside, round the left frontside.");
            Add(f, "Ollie", "Back, then up", G().From(Down).Line(Up));
            Add(f, "Kickflip", "Back, then flick up-right", G().From(Down).Line(UpRight));
            Add(f, "Heelflip", "Back, then flick up-left", G().From(Down).Line(UpLeft));
            Add(f, "Double Kickflip", "Kickflip, keep sweeping round", G().From(Down).Line(UpRight).Arc(UpRight, 125f));
            Add(f, "BS Pop Shove-it", "Back, round to the right", G().From(Down).Arc(Down, Right));
            Add(f, "FS Pop Shove-it", "Back, round to the left", G().From(Down).Arc(Down, Left));
            Add(f, "BS 360 Shove-it", "Left, round the bottom to the right", G().From(Left).Arc(Left, Right));
            Add(f, "FS 360 Shove-it", "Right, round the bottom to the left", G().From(Right).Arc(Right, Left));
            Add(f, "Impossible", "Back, up, and straight back down",
                G().From(Down).Line(Up).Then(Up, Down, new Vector2(0.16f, 0f)));

            // A shove-it and a flip in one: the shove-it's swing, then the flip's flick (or swing on into it).
            Category v = Cat("SHOVE-IT + FLIP", "Do the shove-it part round the edge, then flick the flip: up-right a " +
                                                "kickflip, up-left a heelflip. From straight back it's a 180 shove-it, " +
                                                "from the other side round the bottom a 360.");
            Add(v, "Varial Kickflip", "BS shove-it + kickflip: back, a little right, up-right",
                G().From(Down).Arc(Down, DownRight).Line(UpRight));
            Add(v, "Inward Heelflip", "BS shove-it + heelflip: back, a little right, flick up-left",
                G().From(Down).Arc(Down, DownRight).Line(UpLeft));
            Add(v, "Hardflip", "FS shove-it + kickflip: back, a little left, flick up-right",
                G().From(Down).Arc(Down, DownLeft).Line(UpRight));
            Add(v, "Varial Heelflip", "FS shove-it + heelflip: back, a little left, up-left",
                G().From(Down).Arc(Down, DownLeft).Line(UpLeft));
            Add(v, "360 Flip", "BS 360 shove-it + kickflip: left, down, flick up-right",
                G().From(Left).Arc(Left, Down).Line(UpRight));
            Add(v, "360 Inward Heelflip", "BS 360 shove-it + heelflip: left, down, flick up-left",
                G().From(Left).Arc(Left, Down).Line(UpLeft));
            Add(v, "360 Hardflip", "FS 360 shove-it + kickflip: right, down, flick up-right",
                G().From(Right).Arc(Right, Down).Line(UpRight));
            Add(v, "Laser Flip", "FS 360 shove-it + heelflip: right, down, flick up-left",
                G().From(Right).Arc(Right, Down).Line(UpLeft));

            Category n = Cat("NOLLIE & LATE", "Nollie: push the stick up first instead of back, the same moves upside down. " +
                                              "Late tricks: in the air, a quick flick out and straight back.");
            Add(n, "Nollie", "Up, then down", G().From(Up).Line(Down));
            Add(n, "Nollie Kickflip", "Up, then flick down-left", G().From(Up).Line(DownLeft));
            Add(n, "Nollie Heelflip", "Up, then flick down-right", G().From(Up).Line(DownRight));
            Add(n, "Nollie Shove-it", "Up, round to either side", G().From(Up).Arc(Up, Right));
            Add(n, "Late Kickflip", "In the air: out right and back", G().FromCenter().Line(Right).Back(Right));
            Add(n, "Late Heelflip", "In the air: out left and back", G().FromCenter().Line(Left).Back(Left));
            Add(n, "Late Shove-it", "In the air: out down-right (BS) or down-left (FS) and back",
                G().FromCenter().Line(DownRight).Back(DownRight));
            Add(n, "Late Impossible", "In the air: out up and back", G().FromCenter().Line(Up).Back(Up));

            Category g = Cat("GRABS", "In the air: hold the stick. Let go before you land.");
            Add(g, "Indy", "Hold right", Gesture.HoldAt(Right));
            Add(g, "Melon", "Hold left", Gesture.HoldAt(Left));
            Add(g, "Tail Grab", "Hold down", Gesture.HoldAt(Down));
            Add(g, "Nose Grab", "Hold up", Gesture.HoldAt(Up));
            Add(g, "Mute", "Hold up-right", Gesture.HoldAt(UpRight));
            Add(g, "Method", "Hold up-left", Gesture.HoldAt(UpLeft));
            Add(g, "Crail", "Hold down-right", Gesture.HoldAt(DownRight));
            Add(g, "Stalefish", "Hold down-left", Gesture.HoldAt(DownLeft));

            // Grinds: pushed in the air as you come onto it, read against the rail's side (drawn here with the rail on
            // your right): down then toward it, like the user's drawings.
            Category r = Cat("GRINDS & WALLS", "Jump at a rail, ledge or curb and push the stick in the air (no push, no " +
                                               "grind). Board straight along it. Drawn with the rail on your right; on your " +
                                               "left, the other way. Hold another way to change grind.");
            Add(r, "5-0 (Tail Grind)", "Down, then toward the rail", G().FromCenter().Line(Down, 0.6f).Line(131f, 0.92f));
            Add(r, "Nosegrind", "Up, then toward the rail", G().FromCenter().Line(Up, 0.6f).Line(49f, 0.92f));
            Add(r, "50-50", "Toward the rail", G().FromCenter().Line(Right));
            Add(r, "Feeble", "Down", G().FromCenter().Line(Down));
            Add(r, "Crooked", "Up", G().FromCenter().Line(Up));
            Add(r, "Smith", "Down, then away from the rail", G().FromCenter().Line(Down, 0.6f).Line(229f, 0.92f));
            Add(r, "Overcrook", "Up, then away from the rail", G().FromCenter().Line(Up, 0.6f).Line(311f, 0.92f));
            Add(r, "Willy", "Away from the rail", G().FromCenter().Line(Left));
            Add(r, "Wallride", "Going along a wall, jump and push toward it (here on your right)", G().FromCenter().Line(Right));

            Category s = Cat("SLIDES & MANUALS", "Slides: the same, with the board turned sideways across it. Manuals: on " +
                                                 "the ground, hold the stick halfway, or land with it held; flick from there " +
                                                 "for a trick out of it.");
            Add(s, "Boardslide", "Toward the rail (Lipslide if the tail went over)", G().FromCenter().Line(Right));
            Add(s, "Tailslide", "Down, then toward the rail", G().FromCenter().Line(Down, 0.6f).Line(131f, 0.92f));
            Add(s, "Noseslide", "Up, then toward the rail", G().FromCenter().Line(Up, 0.6f).Line(49f, 0.92f));
            Add(s, "Bluntslide", "Down", G().FromCenter().Line(Down));
            Add(s, "Nosebluntslide", "Up", G().FromCenter().Line(Up));
            Add(s, "Manual", "Hold halfway back", Gesture.HoldAt(Down, 0.42f));
            Add(s, "Nose Manual", "Hold halfway up", Gesture.HoldAt(Up, 0.42f));

            foreach (Category c in categories)
                foreach (Entry e in c.Entries)
                    e.Icon = Draw(e.G);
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
            Vector2 C(Vector2 p) => new Vector2(half + p.x * scale, half + p.y * scale);

            // the stick's ring, and a faint centre
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude;
                    ring[y * Size + x] = Mathf.Max(Mathf.Clamp01(1.6f - Mathf.Abs(d - scale)),
                        Mathf.Clamp01(2.5f - d) * 0.6f);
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
                Segment(ink, C(Vector2.zero), C(g.Hold.Value), w * 0.7f);
                Disc(ink, C(g.Hold.Value), Size * 0.11f);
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
