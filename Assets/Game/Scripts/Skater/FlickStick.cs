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
    /// Tricks are put together the way skaters name them, a shove-it plus a flip. The swing round the rim is the
    /// shove-it: round the right side is backside, the left side frontside; from straight back it's a 180, from the
    /// far side round the bottom a 360. Where the stick goes after it is the flip: up-right a kickflip, up-left a
    /// heelflip, up none. So a varial kickflip is back, a little round to the right, then up-right; a 360 flip is
    /// left, round the bottom, then up-right; a BS shove-it on its own is back, round to the right. Swinging on round
    /// the rim into the flip works as well as flicking across the middle.
    /// Carrying a move on right after its trick fires upgrades it (shove-it, swing on up = varial; kickflip, keep
    /// sweeping round = double kickflip, and on round to triple and quad; ollie, flick straight back down = impossible).
    /// In the air a quick flick out and back, with no pull-back, is a late flip: toward the nose's side the front foot's
    /// (late kickflip, heelflip, impossible), toward the tail's corners the back foot's (late backfoot kickflip /
    /// heelflip). A shove-it's swing in the air is a late shove-it.
    /// In a manual the thumb rests on the tail (or nose) short of the rim; that counts as the pull-back, so you can
    /// flick a trick straight out of it (HeldPull). A pull-back held from the air into a landing is for a manual, so
    /// letting go of it isn't an ollie.
    /// It's forgiving with a thumb on glass (FlickStickTests plays sloppy thumb paths through it): the rim starts at
    /// half the stick's reach so curved swings stay swings; a flick is a straight line, so one that clips the rim on
    /// its way across still counts as a flick; a swing is measured in degrees, so a pull-back that drifts a little
    /// isn't a shove-it; flicks may land a zone further round (a kickflip up-right or right); and the position a thumb
    /// lifts off at still counts, carried on a little if it was still moving fast.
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
        public float straightness = 0.12f;  // a flick may bow this far off a straight line

        /// <summary>
        /// Set while the skater holds a manual: the thumb resting on the tail (or the nose) short of the rim is the
        /// pull-back, so a flick from there pops a trick out of the manual.
        /// </summary>
        public bool HeldPull;

        /// <summary>
        /// Letting go of a full pull-back pops an ollie (the stick's way). Off on the trick board: there a thumb resting
        /// on the tail is only getting ready, and lifting it off isn't a trick.
        /// </summary>
        public bool ReleaseOllie = true;

        const int PathSize = 48;

        readonly List<int> seq = new List<int>(16);
        readonly List<bool> throughMiddle = new List<bool>(16);   // left the rim on the way to seq[i]
        readonly List<float> angles = new List<float>(16);        // the stick's angle last seen in seq[i] (unwrapped)
        readonly List<int> entered = new List<int>(16);           // the sample seq[i] was reached at
        // the move's last samples (a ring), with the unwrapped angle at each
        readonly Vector2[] path = new Vector2[PathSize];
        readonly float[] pathAngle = new float[PathSize];
        int samples;
        bool gesture, needRearm, upgrading, leftRim;
        bool restPull;      // the move started from a thumb resting short of the rim (a manual) and hasn't reached it yet
        bool startedInAir;  // ... started in the air: letting go of it after landing isn't an ollie
        float clock, sinceZone, maxMag, gestureStart, leftStartAt, upgradeTimer;
        float startAngle, rimAngle, rimRaw;   // where the move first reached the rim, and how far round it's gone since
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
            int z = ZoneOf(stick);
            // in a manual, the thumb resting on the tail (or nose) short of the rim: the pull-back, waiting for the flick
            bool rest = HeldPull && mag >= center && (IsBack(z) || IsTop(z)) && holdZone == z && holdTimer >= 0.1f
                        && (!gesture || (restPull && seq.Count == 1 && seq[0] == z));
            if (mag >= outer || (rest && !gesture))
            {
                float raw = AngleOf(stick);
                if (!gesture)
                {
                    gesture = true;
                    seq.Clear();
                    throughMiddle.Clear();
                    angles.Clear();
                    entered.Clear();
                    samples = 0;
                    maxMag = 0f;
                    gestureStart = clock;
                    startAngle = rimAngle = raw;
                    startedInAir = inAir;
                    restPull = mag < outer;
                }
                else rimAngle += Mathf.DeltaAngle(rimRaw, raw);
                if (mag >= outer) restPull = false;
                rimRaw = raw;
                Record(stick);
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
                        angles.RemoveAt(1);
                        entered.RemoveAt(1);
                    }
                    seq.Add(z);
                    throughMiddle.Add(leftRim);
                    angles.Add(rimAngle);
                    entered.Add(samples - 1);
                    leftRim = false;
                    StraightenFlick();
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
                else angles[angles.Count - 1] = rimAngle;
            }
            else if (gesture)
            {
                if (rest)
                {
                    sinceZone = 0f;
                    leftStartAt = clock;   // the flick's snap counts from when it leaves the tail
                }
                // resting short of the rim isn't leaving it; only the middle is
                if (!restPull || mag < center) leftRim = true;
                Record(stick);
            }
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

        void Record(Vector2 stick)
        {
            path[samples % PathSize] = stick;
            pathAngle[samples % PathSize] = rimAngle;
            samples++;
        }

        // A flick is a straight line. When the stick reaches a new zone, look back for where the straight line it came
        // along began. If that line crossed three zones, or two through the middle, it was a flick from there, even
        // where it stayed outside the middle and passed through zones on the way (a kickflip flicked from a pull-back
        // a little to one side clips the rim): those zones come out of the move. Either way, a flick's swing ended
        // where its line began.
        void StraightenFlick()
        {
            int last = seq.Count - 1;
            if (last < 1) return;
            int a = StraightFrom(entered[last], out float inner);
            if (a >= entered[last]) return;
            int e = last - 1;
            while (e > 0 && entered[e] > a) e--;   // the zone the line began in
            if (e < last - 1)
            {
                int span = Mathf.Abs(Step(seq[e], seq[last]));
                if (span < 3 && !(span == 2 && inner < outer)) return;
                int cut = last - 1 - e;
                seq.RemoveRange(e + 1, cut);
                throughMiddle.RemoveRange(e + 1, cut);
                angles.RemoveRange(e + 1, cut);
                entered.RemoveRange(e + 1, cut);
                throughMiddle[e + 1] = true;
            }
            else if (!IsFlick(last, Step(seq[e], seq[last]))) return;
            angles[e] = pathAngle[a % PathSize];
        }

        // The earliest rim sample the stick came from to sample m in a straight line (bowing no more than
        // `straightness`), and how close to the middle that line came.
        int StraightFrom(int m, out float inner)
        {
            Vector2 pm = path[m % PathSize];
            int oldest = Mathf.Max(0, samples - PathSize), best = m;
            float run = pm.magnitude;
            inner = run;
            for (int a = m - 1; a >= oldest; a--)
            {
                Vector2 pa = path[a % PathSize], d = pm - pa;
                float len = d.magnitude;
                for (int k = a + 1; k < m; k++)
                {
                    Vector2 q = path[k % PathSize] - pa;
                    bool on;
                    if (len < 0.05f) on = q.magnitude <= straightness;   // resting on the spot
                    else
                    {
                        float along = Vector2.Dot(q, d) / len, off = Mathf.Abs(q.x * d.y - q.y * d.x) / len;
                        on = off <= straightness && along >= -straightness && along <= len + straightness;
                    }
                    if (!on) return best;
                }
                run = Mathf.Min(run, pa.magnitude);
                if (pa.magnitude >= outer)
                {
                    best = a;
                    inner = run;
                }
            }
            return best;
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
            restPull = false;
            upgrading = false;
            leftRim = false;
            seq.Clear();
            throughMiddle.Clear();
            angles.Clear();
            entered.Clear();
            samples = 0;
            maxMag = 0f;
            lastStick = Vector2.zero;
        }

        // 0 = up, clockwise, 0..360
        static float AngleOf(Vector2 s)
        {
            float a = Mathf.Atan2(s.x, s.y) * Mathf.Rad2Deg;
            return a < 0f ? a + 360f : a;
        }

        static int ZoneOf(Vector2 s) => Mathf.RoundToInt(AngleOf(s) / 45f) % 8;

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
            public int First;       // where the move started
            public int Swing;       // how far round the rim from the start before any flick, in zones (+ = clockwise, via the left)
            public float StartOff;  // where it started, in degrees round from straight back (+ = the left side)
            public float SwingDeg;  // the same swing in degrees
            public bool Flicked;    // then flicked through the middle
            public int FlickTo;
            public int Follow;      // swept on round the rim after the flick
            public bool Returned;   // and flicked back again
            public int ReturnTo;
            public int Total => Step(S, First) + Swing;   // where the swing got to, in zones from straight back
        }

        Shape Read(bool nollie)
        {
            var s = new Shape { First = At(0, nollie), FlickTo = -1, ReturnTo = -1 };
            s.StartOff = Mathf.DeltaAngle(nollie ? 0f : 180f, startAngle);
            int n = seq.Count, i = 1;
            for (; i < n; i++)
            {
                int st = Step(At(i - 1, nollie), At(i, nollie));
                if (IsFlick(i, st)) break;
                s.Swing += st;
            }
            s.SwingDeg = angles[i - 1] - startAngle;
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
            // Moves that start on a side (the 360s) can go either way up.
            if (!IsTop(z0) && MatchShape(Read(false), out trick)) return true;
            if ((IsTop(z0) || z0 == E || z0 == W) && MatchShape(Read(true), out trick))
            {
                nollie = true;
                return true;
            }
            return false;
        }

        // A move starts at the back, or on a side to swing down round the bottom (a 360); anything else is the other
        // way up.
        static bool Starts(Shape s)
        {
            int o = Step(S, s.First);
            if (Mathf.Abs(o) <= 1) return true;
            return Mathf.Abs(o) == 2 && s.Swing * o < 0;
        }

        /// <summary>
        /// The move's shove-it, from its swing round the rim before the flick: which way (-1 backside, round the
        /// right side; +1 frontside, round the left; 0 none), and whether it's a 360 (started out on the far side and
        /// came round the bottom) or a 180 (swung from the back a good way toward the side).
        /// </summary>
        static int ShoveOf(Shape s, out bool is360, out float past)
        {
            int d = s.SwingDeg < 0f ? -1 : 1;
            float far = -d * s.StartOff;                // how far round the other side it started
            float swept = Mathf.Abs(s.SwingDeg);
            past = d * (s.StartOff + s.SwingDeg);       // how far past straight back it got, the way it swung
            is360 = far >= 50f && swept >= 35f && far + swept >= 100f;
            if (is360) return d;
            return swept >= 30f && past >= 25f ? d : 0;
        }

        // The shove-it part and the flip part put together (flip: +1 kickflip, -1 heelflip, 0 none).
        static TrickId Combine(int shove, bool is360, int flip)
        {
            if (shove < 0)
            {
                if (flip > 0) return is360 ? TrickId.TreFlip : TrickId.VarialKickflip;
                if (flip < 0) return is360 ? TrickId.InwardHeelflip360 : TrickId.InwardHeelflip;
                return is360 ? TrickId.BS360Shove : TrickId.BSShove;
            }
            if (flip > 0) return is360 ? TrickId.Hardflip360 : TrickId.Hardflip;
            if (flip < 0) return is360 ? TrickId.LaserFlip : TrickId.VarialHeelflip;
            return is360 ? TrickId.FS360Shove : TrickId.FSShove;
        }

        static bool MatchShape(Shape s, out TrickId trick)
        {
            trick = TrickId.Ollie;
            if (!Starts(s)) return false;
            int shove = ShoveOf(s, out bool is360, out _);

            if (!s.Flicked)
            {
                // Swinging round the rim: reaching the side is the shove-it; on round to the corner above it is the flip
                // as well (backside into up-right = kickflip, frontside into up-left = heelflip).
                if (s.Swing == 0) return false;
                int d = s.Swing < 0 ? -1 : 1, end = s.Total * d;   // zones past straight back, the way it swung
                bool full = is360 && shove == d;
                if (end >= 3) { trick = Combine(d, full, d < 0 ? 1 : -1); return true; }
                if (end >= 2) { trick = Combine(d, full, 0); return true; }
                return false;
            }

            int to = s.FlickTo;
            int flip = to == NE || to == E ? 1 : to == NW || to == W ? -1 : to == N ? 0 : 2;
            if (flip == 2) return false;
            if (shove != 0)
            {
                trick = Combine(shove, is360, flip);
                return true;
            }

            // no shove-it: a straight flip from a pull-back
            if (Mathf.Abs(s.Total) > 1) return false;
            if (flip == 0) trick = s.Returned && IsBack(s.ReturnTo) ? TrickId.Impossible : TrickId.Ollie;
            else if (flip > 0)
                trick = s.Follow >= 3 ? TrickId.QuadKickflip : s.Follow >= 2 ? TrickId.TripleKickflip
                    : s.Follow >= 1 ? TrickId.DoubleKickflip : TrickId.Kickflip;
            else
                trick = s.Follow <= -3 ? TrickId.QuadHeelflip : s.Follow <= -2 ? TrickId.TripleHeelflip
                    : s.Follow <= -1 ? TrickId.DoubleHeelflip : TrickId.Heelflip;
            return true;
        }

        // Letting go also finishes a move: a shove-it swing let go on its way round, or still pulled back = an ollie.
        bool MatchRelease(bool inAir, out TrickId trick, out bool nollie)
        {
            trick = TrickId.Ollie;
            nollie = false;
            int z0 = seq[0];
            if (!IsTop(z0) && ReleaseShape(Read(false), inAir, out trick)) return true;
            if ((IsTop(z0) || z0 == E || z0 == W) && ReleaseShape(Read(true), inAir, out trick))
            {
                nollie = true;
                return true;
            }
            return false;
        }

        bool ReleaseShape(Shape s, bool inAir, out TrickId trick)
        {
            trick = TrickId.Ollie;
            if (s.Flicked || !Starts(s)) return false;
            int shove = ShoveOf(s, out bool is360, out float past);
            if (shove != 0 && (is360 ? past >= 20f : past >= 45f))
            {
                trick = Combine(shove, is360, 0);
                return true;
            }
            if (!IsBack(s.First)) return false;
            // (a pull-back held from the air into the landing is for a manual, not an ollie)
            if (ReleaseOllie && !inAir && !startedInAir && maxMag >= fullPull) { trick = TrickId.Ollie; return true; }
            return false;
        }

        // In the air: a quick flick out to one side and straight back (or let go) with no pull-back. Toward the nose's
        // side it's the front foot flicking (a late kickflip or heelflip), toward the tail's corners the back foot (a
        // late backfoot flip). Late shove-its are the shove-it's swing round the tail, read as a whole move.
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
                case SE: trick = TrickId.BackfootKickflip; return true;
                case SW: trick = TrickId.BackfootHeelflip; return true;
                case N: trick = TrickId.Impossible; return true;
                default: return false;
            }
        }
    }
}
