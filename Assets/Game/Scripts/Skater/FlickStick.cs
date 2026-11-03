using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Turns trick-stick motion into tricks: pull back, then flick.
    /// The stick is cut into 8 zones: 0 = up, then clockwise in 45° steps
    /// (1 = up-right, 2 = right ... 7 = up-left). A move is the list of rim zones visited:
    /// moving one or two zones along is a swing round the rim, jumping three or more is a
    /// flick through the middle. Starting from the top instead of the bottom means a nollie.
    /// Carrying a move on right after its trick fires upgrades it (kickflip, keep sweeping
    /// round = double kickflip; ollie, flick straight back down = impossible).
    /// In the air a quick flick out and back, with no pull-back, is a late flip or late shove-it.
    /// It's forgiving with a thumb on glass (FlickStickTests plays sloppy thumb paths through it): the rim starts at
    /// half the stick's reach so curved swings stay swings, flicks may land a zone further round (a kickflip up-right
    /// or right), a quick half swing down to the side and let go is a flip rather than a shove-it, 360 flips may
    /// start down-left (laser flips down-right), and the position a thumb lifts off at still counts, carried on a
    /// little if it was still moving fast.
    /// </summary>
    public class FlickStick
    {
        public const int N = 0, NE = 1, E = 2, SE = 3, S = 4, SW = 5, W = 6, NW = 7;

        public struct Result
        {
            public bool Fired;     // a new trick
            public bool Upgraded;  // the trick that just fired turned into a bigger one
            public TrickId Trick;
            public bool Nollie;
            public float Power;    // 0 lazy flick .. 1 snappy flick: how high it pops
        }

        public float outer = 0.5f;          // past this the stick is "in" a zone
        public float center = 0.3f;         // below this it is back in the middle
        public float fullPull = 0.8f;       // a real pull-back (needed for let-go ollies)
        public float gestureTimeout = 0.5f; // time allowed in the middle during a flick
        public float upgradeWindow = 0.22f; // time to carry a move on into a bigger trick
        public float lateFlickTime = 0.24f; // a late flick has to be out and back this fast
        public float quickSwing = 0.16f;    // a half swing to the side let go within this is a flip, not a shove-it

        readonly List<int> seq = new List<int>(16);
        readonly List<bool> throughMiddle = new List<bool>(16);   // left the rim on the way to seq[i]
        bool gesture, needRearm, upgrading, leftRim;
        float clock, sinceZone, maxMag, gestureStart, leftStartAt, upgradeTimer;
        TrickId fired;
        bool firedNollie;
        int holdZone = -1;
        float holdTimer;
        Vector2 lastStick;

        /// <summary>The 8-way zone the stick has been held in briefly, else -1.</summary>
        public int HoldZone => holdTimer >= 0.15f ? holdZone : -1;
        public float HoldTime => holdZone >= 0 ? holdTimer : 0f;
        public float Magnitude { get; private set; }

        public static bool IsTop(int z) => z == N || z == NE || z == NW;
        public static bool IsBack(int z) => z == S || z == SW || z == SE;

        public Result Update(Vector2 stick, bool active, bool released, bool inAir, float dt)
        {
            var r = new Result { Power = 1f };
            clock += dt;
            float mag = Mathf.Min(1f, stick.magnitude);
            Magnitude = active ? mag : 0f;
            UpdateHold(stick, Magnitude, dt);

            if (released || !active)
            {
                if (released && !needRearm)
                {
                    // The touch's last position comes with its release, so a thumb that lifts off mid-flick still
                    // finishes the move; if it was still moving fast, carry it on a couple of frames.
                    Vector2 end = stick, moving = stick - lastStick;
                    if (moving.magnitude > 0.08f && mag > center) end = Vector2.ClampMagnitude(stick + moving * 2f, 1f);
                    Track(end, Mathf.Min(1f, end.magnitude), inAir, 0f, ref r);
                }
                if (released && !r.Fired && !r.Upgraded && gesture && !upgrading && !needRearm && seq.Count > 0)
                {
                    if (inAir && LateFlick(out TrickId late)) Fire(ref r, late, false);
                    else if (MatchRelease(inAir, out TrickId t, out bool n)) Fire(ref r, t, n);
                }
                Reset();
                return r;
            }
            lastStick = stick;
            if (needRearm)
            {
                if (mag < center) needRearm = false;
                return r;
            }
            Track(stick, mag, inAir, dt, ref r);
            return r;
        }

        // Follows the stick round the rim, firing a trick when the zones visited make one.
        void Track(Vector2 stick, float mag, bool inAir, float dt, ref Result r)
        {
            sinceZone += dt;
            if (mag >= outer)
            {
                int z = ZoneOf(stick);
                if (!gesture)
                {
                    gesture = true;
                    seq.Clear();
                    throughMiddle.Clear();
                    maxMag = 0f;
                    gestureStart = clock;
                }
                maxMag = Mathf.Max(maxMag, mag);
                sinceZone = 0f;
                if (seq.Count == 1 && z == seq[0]) leftStartAt = clock;
                if (seq.Count == 0 || seq[seq.Count - 1] != z)
                {
                    if (seq.Count == 0) leftStartAt = clock;
                    if (seq.Count >= 16)
                    {
                        seq.RemoveAt(1);
                        throughMiddle.RemoveAt(1);
                    }
                    seq.Add(z);
                    throughMiddle.Add(leftRim);
                    leftRim = false;
                    if (upgrading)
                    {
                        if (Match(out TrickId t, out bool n) && n == firedNollie &&
                            TrickBook.Get(t).Points > TrickBook.Get(fired).Points)
                        {
                            fired = t;
                            r.Upgraded = true;
                            r.Trick = t;
                            r.Nollie = n;
                            upgradeTimer = upgradeWindow;
                        }
                    }
                    else if (Match(out TrickId t, out bool n)) Fire(ref r, t, n);
                }
            }
            else if (gesture)
                leftRim = true;
            if (mag < outer && gesture && !upgrading)
            {
                if (inAir && mag < center && LateFlick(out TrickId late)) Fire(ref r, late, false);
                else if (mag < center && sinceZone > gestureTimeout)
                {
                    gesture = false;
                    seq.Clear();
                }
            }

            if (upgrading && !r.Fired)
            {
                upgradeTimer -= dt;
                if (upgradeTimer <= 0f)
                {
                    upgrading = false;
                    gesture = false;
                    seq.Clear();
                    needRearm = mag >= center;
                }
            }
        }

        void Fire(ref Result r, TrickId t, bool nollie)
        {
            r.Fired = true;
            r.Trick = t;
            r.Nollie = nollie;
            // a snappy flick pops higher than a slow push
            r.Power = Mathf.InverseLerp(0.3f, 0.07f, clock - leftStartAt);
            fired = t;
            firedNollie = nollie;
            upgrading = true;
            upgradeTimer = upgradeWindow;
        }

        public void Reset()
        {
            gesture = false;
            needRearm = false;
            upgrading = false;
            leftRim = false;
            seq.Clear();
            throughMiddle.Clear();
            maxMag = 0f;
            lastStick = Vector2.zero;
        }

        static int ZoneOf(Vector2 s)
        {
            float a = Mathf.Atan2(s.x, s.y) * Mathf.Rad2Deg;
            if (a < 0f) a += 360f;
            return Mathf.RoundToInt(a / 45f) % 8;
        }

        void UpdateHold(Vector2 stick, float mag, float dt)
        {
            int z = mag >= 0.3f ? ZoneOf(stick) : -1;
            if (z != holdZone)
            {
                holdZone = z;
                holdTimer = 0f;
            }
            else if (z >= 0) holdTimer += dt;
        }

        // Signed steps from zone a to zone b, -3..4 (positive = clockwise on the stick).
        static int Step(int a, int b)
        {
            int d = (b - a + 8) % 8;
            return d > 4 ? d - 8 : d;
        }

        // Skipping three zones, or two through the middle of the stick, is a flick, not a swing.
        bool IsFlick(int i, int step) => Mathf.Abs(step) > 2 || (Mathf.Abs(step) == 2 && throughMiddle[i]);

        // Nollie moves are the same shapes upside-down, so turn them the right way up first.
        int At(int i, bool nollie) => nollie ? (seq[i] + 4) % 8 : seq[i];

        struct Shape
        {
            public int First;     // where the move started
            public int Total;     // how far round the rim from straight down (+ = via the left), in zones
            public int Swing;     // how far round the rim from the start, in zones
            public bool Flicked;  // then flicked through the middle
            public int FlickTo;
            public int Follow;    // swept on round the rim after the flick
            public bool Returned; // and flicked back again
            public int ReturnTo;
        }

        Shape Read(bool nollie)
        {
            var s = new Shape { First = At(0, nollie), FlickTo = -1, ReturnTo = -1 };
            int n = seq.Count, i = 1;
            for (; i < n; i++)
            {
                int st = Step(At(i - 1, nollie), At(i, nollie));
                if (IsFlick(i, st)) break;
                s.Swing += st;
            }
            s.Total = Step(S, s.First) + s.Swing;
            if (i < n)
            {
                s.Flicked = true;
                s.FlickTo = At(i, nollie);
                int j = i + 1;
                for (; j < n; j++)
                {
                    int st = Step(At(j - 1, nollie), At(j, nollie));
                    if (IsFlick(j, st)) break;
                    s.Follow += st;
                }
                if (j < n)
                {
                    s.Returned = true;
                    s.ReturnTo = At(j, nollie);
                }
            }
            return s;
        }

        bool Match(out TrickId trick, out bool nollie)
        {
            trick = TrickId.Ollie;
            nollie = false;
            if (seq.Count < 2) return false;
            int z0 = seq[0];
            // Moves that start on a side (360 flips) can go either way up.
            if (!IsTop(z0) && MatchShape(Read(false), out trick)) return true;
            if ((IsTop(z0) || z0 == E || z0 == W) && MatchShape(Read(true), out trick))
            {
                nollie = true;
                return true;
            }
            return false;
        }

        static bool MatchShape(Shape s, out TrickId trick)
        {
            trick = TrickId.Ollie;

            // 360 flip / laser flip: start on one side, swing round the bottom to the other side.
            if ((s.First == W || s.First == SW) && !s.Flicked && s.Swing <= -4) { trick = TrickId.TreFlip; return true; }
            if ((s.First == E || s.First == SE) && !s.Flicked && s.Swing >= 4) { trick = TrickId.LaserFlip; return true; }
            if (!IsBack(s.First)) return false;

            if (!s.Flicked)
            {
                // round the left side = frontside shove-it, keep going round = 360 shove-it
                if (s.Total >= 6) { trick = TrickId.FS360Shove; return true; }
                if (s.Total >= 3) { trick = TrickId.FSShove; return true; }
                if (s.Total <= -6) { trick = TrickId.BS360Shove; return true; }
                if (s.Total <= -3) { trick = TrickId.BSShove; return true; }
                return false;
            }

            int pullTotal = s.Total;
            int to = s.FlickTo;
            // swung round to one side, then flicked across = shove-it plus a flip
            if (pullTotal >= 2) { if (to == NE || to == E) { trick = TrickId.Hardflip; return true; } return false; }
            if (pullTotal <= -2) { if (to == NW || to == W) { trick = TrickId.InwardHeelflip; return true; } return false; }

            int pull = (S + pullTotal + 8) % 8;
            if (pull == SW && (to == NE || to == E)) { trick = TrickId.VarialKickflip; return true; }
            if (pull == SE && (to == NW || to == W)) { trick = TrickId.VarialHeelflip; return true; }
            if (to == N)
            {
                trick = s.Returned && IsBack(s.ReturnTo) ? TrickId.Impossible : TrickId.Ollie;
                return true;
            }
            if (to == NE || to == E)
            {
                trick = s.Follow >= 2 ? TrickId.TripleKickflip : s.Follow >= 1 ? TrickId.DoubleKickflip : TrickId.Kickflip;
                return true;
            }
            if (to == NW || to == W)
            {
                trick = s.Follow <= -2 ? TrickId.TripleHeelflip : s.Follow <= -1 ? TrickId.DoubleHeelflip : TrickId.Heelflip;
                return true;
            }
            return false;
        }

        // Letting go also finishes a move: still pulled back = ollie, stopped on a side = shove-it.
        bool MatchRelease(bool inAir, out TrickId trick, out bool nollie)
        {
            trick = TrickId.Ollie;
            nollie = IsTop(seq[0]);
            Shape s = Read(nollie);
            if (s.Flicked) return false;
            if ((s.First == W || s.First == SW) && s.Swing <= -3) { trick = TrickId.TreFlip; return true; }
            if ((s.First == E || s.First == SE) && s.Swing >= 3) { trick = TrickId.LaserFlip; return true; }
            if (!IsBack(s.First)) return false;
            // a quick half swing from straight back to one side and let go is a flick that went wide: a flip
            if (s.First == S && Mathf.Abs(s.Swing) == 2 && clock - leftStartAt < quickSwing)
            {
                trick = s.Swing < 0 ? TrickId.Kickflip : TrickId.Heelflip;
                return true;
            }
            if (s.Total >= 2) { trick = TrickId.FSShove; return true; }
            if (s.Total <= -2) { trick = TrickId.BSShove; return true; }
            if (!inAir && maxMag >= fullPull) { trick = TrickId.Ollie; return true; }
            return false;
        }

        // In the air: a quick flick out to one side and straight back (or let go) with no pull-back.
        bool LateFlick(out TrickId trick)
        {
            trick = TrickId.Ollie;
            if (seq.Count == 0 || clock - gestureStart > lateFlickTime) return false;
            int z = seq[0];
            for (int i = 1; i < seq.Count; i++)
                if (Mathf.Abs(Step(z, seq[i])) > 1) return false;
            switch (z)
            {
                case NE: case E: trick = TrickId.Kickflip; return true;
                case NW: case W: trick = TrickId.Heelflip; return true;
                case SE: trick = TrickId.BSShove; return true;
                case SW: trick = TrickId.FSShove; return true;
                case N: trick = TrickId.Impossible; return true;
                default: return false;
            }
        }
    }
}
