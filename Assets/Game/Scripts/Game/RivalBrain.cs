using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>One element of a flatground line: a pop (a trick, a spin, a grab, a late flip) or a manual.</summary>
    public struct Move
    {
        public bool IsManual;
        public float Seconds;     // manuals
        public bool Nose;
        public bool HasTrick;     // pops: false = an ollie
        public TrickId Trick;
        public bool Nollie;
        public int SpinDeg;       // 0, 180, 360
        public bool SpinFS;
        public int Grab;
        public bool HasLate;
        public TrickId Late;

        public static Move Pop(TrickId t, bool nollie = false, int spin = 0, bool fs = false) =>
            new Move { HasTrick = t != TrickId.Ollie, Trick = t, Nollie = nollie, SpinDeg = spin, SpinFS = fs };

        public static Move Manual(float s, bool nose = false) => new Move { IsManual = true, Seconds = s, Nose = nose };

        public static Move From(AirRecord r) => new Move
        {
            HasTrick = r.HasTrick, Trick = r.Trick, Nollie = r.Nollie, SpinDeg = r.SpinDeg, SpinFS = r.SpinFS,
            Grab = r.Grab, HasLate = r.HasLate, Late = r.Late,
        };

        /// <summary>Roughly what it scores (before the combo's multiplier).</summary>
        public float Points
        {
            get
            {
                if (IsManual) return 50f + 140f * Seconds;
                float p = HasTrick ? TrickBook.Get(Trick).Points : 100f;
                if (Nollie) p *= 1.25f;
                if (SpinDeg == 180) p += 200f;
                if (HasLate) p += TrickBook.Get(Late).Points * 1.3f;
                if (Grab != 0) p += 200f;
                return p;
            }
        }

        /// <summary>How hard it is to land, 0 (an ollie) to about 1.</summary>
        public float Difficulty
        {
            get
            {
                if (IsManual) return 0.05f + Seconds * 0.03f;
                float d = HasTrick ? TrickBook.Get(Trick).Points / 1000f : 0.05f;
                if (Nollie) d += 0.08f;
                if (SpinDeg == 180) d += 0.12f;
                if (SpinDeg >= 360) d += 0.5f;
                if (HasLate) d += 0.2f;
                if (Grab != 0) d += 0.08f;
                return d;
            }
        }
    }

    /// <summary>A line to skate: the stance to ride, whether to roll in fakie, and its moves in order.</summary>
    public class Recipe
    {
        public bool Switch, Fakie;
        public float Speed = 4.7f;
        public readonly List<Move> Moves = new List<Move>();

        public Recipe Add(Move m)
        {
            Moves.Add(m);
            return this;
        }

        /// <summary>
        /// The name the combo will get (as the score keeper writes it), to tell a repeat in S.K.A.T.E. before trying it.
        /// Stance prefixes follow Skater.StartTrick: the other foot popping the leading end is a nollie, the trailing
        /// end switch; your own foot on the leading end fakie.
        /// </summary>
        public string PredictName()
        {
            var parts = new List<string>();
            bool fakie = Fakie;
            foreach (Move m in Moves)
            {
                if (m.IsManual)
                {
                    parts.Add((Switch ? "Switch " : "") + (m.Nose ? "Nose Manual" : "Manual"));
                    continue;
                }
                bool otherFoot = m.Nollie != Switch, leading = m.Nollie != fakie;
                string prefix = otherFoot ? (leading ? "Nollie " : "Switch ") : (leading ? "Fakie " : "");
                TrickId t = m.HasTrick ? m.Trick : TrickId.Ollie;
                string spin = m.SpinDeg == 180 ? TrickBook.SpinName(t, m.SpinFS) : null;
                if (spin != null) parts.Add(prefix + spin);
                else
                {
                    parts.Add(prefix + TrickBook.Get(t).Name);
                    if (m.SpinDeg > 0) parts.Add((m.SpinFS ? "FS " : "BS ") + m.SpinDeg);
                }
                if (m.HasLate) parts.Add("Late " + TrickBook.Get(m.Late).Name);
                if (m.Grab != 0) parts.Add(GrabBook.Name(m.Grab));
                if (m.SpinDeg == 180 || m.SpinDeg == 540) fakie = !fakie;
            }
            return string.Join(" + ", parts);
        }

        public float Difficulty
        {
            get
            {
                float d = Switch ? 0.12f : 0f;
                if (Fakie) d += 0.05f;
                foreach (Move m in Moves) d += m.Difficulty;
                return d;
            }
        }

        /// <summary>The combo it should score: points × elements.</summary>
        public float Estimate
        {
            get
            {
                float p = 0f;
                int n = 0;
                foreach (Move m in Moves)
                {
                    p += m.Points * (Switch && !m.IsManual ? 1.5f : 1f);
                    n += m.SpinDeg > 0 ? 2 : 1;
                    if (m.Grab != 0) n++;
                    if (m.HasLate) n++;
                }
                return p * n;
            }
        }
    }

    public enum Level { Easy, Medium, Hard }

    /// <summary>
    /// The computer rival: skates a <see cref="Recipe"/> by feeding its skater one <see cref="ControlFrame"/> a frame,
    /// the way a player would (push up to speed, pop with the trick, steer through the spin, hold the grab, flick the
    /// late trick, hold a manual, roll away), and misses some tricks by bailing before it lands. How often it misses
    /// depends on its level and how hard the line is. It also picks lines to set (S.K.A.T.E.) and lines that should
    /// beat a score (1-Up).
    /// </summary>
    public class RivalBrain
    {
        public Level Level = Level.Medium;
        readonly Skater sk;
        IEnumerator<ControlFrame> plan;
        readonly System.Random rng = new System.Random();

        public RivalBrain(Skater s) => sk = s;

        public bool Busy => plan != null;

        public void Stop() => plan = null;

        /// <summary>Starts skating the line; it lands it or not depending on <see cref="WillLand"/>.</summary>
        public void Skate(Recipe r)
        {
            int miss = WillLand(r) ? -1 : PickMiss(r);
            plan = Run(r, miss).GetEnumerator();
        }

        /// <summary>The frame for this frame (call once a frame, before the skater reads it).</summary>
        public ControlFrame Tick()
        {
            if (plan != null)
            {
                if (plan.MoveNext()) return plan.Current;
                plan = null;
            }
            return SkateControls.Idle;
        }

        // ------------------------------------------------------------------ deciding

        float Base => Level == Level.Easy ? 0.82f : Level == Level.Medium ? 0.92f : 0.985f;
        float Penalty => Level == Level.Easy ? 0.55f : Level == Level.Medium ? 0.38f : 0.2f;

        public float LandChance(Recipe r) => Mathf.Clamp(Base - r.Difficulty * Penalty, 0.12f, 0.97f);

        bool WillLand(Recipe r) => rng.NextDouble() < LandChance(r);

        int PickMiss(Recipe r)
        {
            var pops = new List<int>();
            for (int i = 0; i < r.Moves.Count; i++) if (!r.Moves[i].IsManual) pops.Add(i);
            return pops.Count == 0 ? 0 : pops[rng.Next(pops.Count)];
        }

        static readonly TrickId[] EasyTricks = { TrickId.Ollie, TrickId.Kickflip, TrickId.Heelflip, TrickId.BSShove, TrickId.FSShove };
        static readonly TrickId[] MediumTricks =
        {
            TrickId.Kickflip, TrickId.Heelflip, TrickId.VarialKickflip, TrickId.VarialHeelflip, TrickId.Hardflip,
            TrickId.InwardHeelflip, TrickId.BS360Shove, TrickId.FS360Shove, TrickId.BSShove, TrickId.FSShove,
        };
        static readonly TrickId[] HardTricks =
        {
            TrickId.TreFlip, TrickId.LaserFlip, TrickId.DoubleKickflip, TrickId.DoubleHeelflip, TrickId.Impossible,
            TrickId.Hardflip, TrickId.InwardHeelflip, TrickId.VarialKickflip, TrickId.Hardflip360, TrickId.InwardHeelflip360,
        };

        TrickId[] Pool => Level == Level.Easy ? EasyTricks : Level == Level.Medium ? MediumTricks : HardTricks;

        T Pick<T>(T[] a) => a[rng.Next(a.Length)];

        /// <summary>A trick to set in S.K.A.T.E.: one pop, sometimes with a stance, a 180 or a manual, at its level.</summary>
        public Recipe SetTrick(int attempt)
        {
            var r = new Recipe();
            Move m = Move.Pop(Pick(Pool));
            double roll = rng.NextDouble();
            if (Level != Level.Easy)
            {
                if (roll < 0.15) m.Nollie = true;
                else if (roll < 0.27) r.Switch = true;
                else if (roll < 0.37 && (m.Trick == TrickId.Ollie || m.Trick == TrickId.Kickflip || m.Trick == TrickId.Heelflip
                                         || m.Trick == TrickId.BS360Shove || m.Trick == TrickId.TreFlip))
                {
                    m.SpinDeg = 180;
                    m.SpinFS = rng.NextDouble() < 0.5;
                }
            }
            else if (roll < 0.15) m.Nollie = true;
            r.Add(m);
            if (rng.NextDouble() < (Level == Level.Hard ? 0.25 : 0.12)) r.Add(Move.Manual(1.2f + (float)rng.NextDouble() * 0.6f));
            // a later attempt in the same game tries something different (the caller checks for repeats too)
            if (attempt > 3 && rng.NextDouble() < 0.4) r.Moves[0] = Move.Pop(Pick(Pool), rng.NextDouble() < 0.3);
            return r;
        }

        /// <summary>
        /// A flatground line meant to beat <paramref name="target"/> points (a manual between each pop): of a dozen
        /// candidate lines, the one it's likeliest to land that still beats it (or, if none can, the biggest).
        /// </summary>
        public Recipe Beat(float target)
        {
            int maxPops = Level == Level.Easy ? 3 : Level == Level.Medium ? 5 : 7;
            float want = Mathf.Max(target * 1.08f, 400f);
            Recipe best = null, biggest = null;
            for (int c = 0; c < 14; c++)
            {
                var r = new Recipe { Speed = 5.4f };
                TrickId[] pool = rng.NextDouble() < 0.5 ? EasyTricks : Pool;
                r.Add(Move.Pop(Pick(pool)));
                for (int i = 1; i < maxPops && r.Estimate < want; i++)
                {
                    r.Add(Move.Manual(0.9f + (float)rng.NextDouble() * 0.5f, rng.NextDouble() < 0.3));
                    r.Add(Move.Pop(Pick(rng.NextDouble() < 0.5 ? EasyTricks : Pool), rng.NextDouble() < 0.2));
                }
                if (biggest == null || r.Estimate > biggest.Estimate) biggest = r;
                if (r.Estimate >= want && (best == null || LandChance(r) > LandChance(best))) best = r;
            }
            return best ?? biggest;
        }

        // ------------------------------------------------------------------ skating it

        static ControlFrame F() => SkateControls.Idle;

        IEnumerable<ControlFrame> Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return F();
        }

        IEnumerable<ControlFrame> Run(Recipe r, int miss)
        {
            foreach (var f in Wait(0.35f)) yield return f;
            if (r.Switch != sk.IsSwitch)
            {
                var sw = F();
                sw.Switch = true;
                yield return sw;
                foreach (var f in Wait(0.6f)) yield return f;
            }

            if (r.Fakie)
            {
                sk.Launch(-r.Speed);
                foreach (var f in Wait(0.7f)) yield return f;
            }
            else
            {
                // push up to speed
                for (float t = 0f; t < 6f && sk.Speed < r.Speed && sk.State == SkaterState.Ground; t += Time.deltaTime)
                {
                    var p = F();
                    p.PushHeld = true;
                    p.Steer.y = 1f;
                    yield return p;
                }
                foreach (var f in Wait(0.45f)) yield return f;
            }

            for (int i = 0; i < r.Moves.Count; i++)
            {
                if (sk.State == SkaterState.Bail) yield break;
                Move m = r.Moves[i];
                bool manualNext = i + 1 < r.Moves.Count && r.Moves[i + 1].IsManual;
                if (m.IsManual)
                {
                    for (float t = 0f; t < m.Seconds; t += Time.deltaTime)
                    {
                        var h = F();
                        h.ManualKey = m.Nose ? 2 : 1;
                        yield return h;
                    }
                    continue;
                }

                // a 360 off flat ground takes a charged pop (Skater.spinCharge): first the tail (nose) held down a
                // second, the way a player charges it
                if (m.SpinDeg >= 360)
                    for (float t = 0f; t < 1.05f && sk.State == SkaterState.Ground; t += Time.deltaTime)
                    {
                        var w = F();
                        w.Flick = new Vector2(0f, m.Nollie ? 1f : -1f);
                        w.FlickActive = true;
                        yield return w;
                    }

                // the pop: the trick (or an ollie), steering into the spin from the start
                float steer = 0f;
                if (m.SpinDeg > 0)
                {
                    float g = sk.Goofy ? -1f : 1f, fk = (r.Fakie || sk.IsFakie) ? -1f : 1f;
                    steer = (m.SpinFS ? -1f : 1f) * g * fk;
                }
                var pop = F();
                pop.DirectTrick = (int)(m.HasTrick ? m.Trick : TrickId.Ollie);
                pop.NollieKey = m.Nollie;
                pop.Steer.x = steer;
                if (i > 0 && r.Moves[i - 1].IsManual) pop.ManualKey = r.Moves[i - 1].Nose ? 2 : 1;
                yield return pop;

                // wait to leave the ground (a frame or two)
                for (int k = 0; k < 6 && sk.State == SkaterState.Ground; k++) yield return F();
                bool lateDone = false;
                float trickTime = m.HasTrick ? TrickBook.Get(m.Trick).Duration : 0f;
                while (sk.State == SkaterState.Air)
                {
                    var a = F();
                    float air = sk.AirTime;
                    if (m.SpinDeg > 0 && Mathf.Abs(sk.AirSpin) < m.SpinDeg - 25f) a.Steer.x = steer;
                    if (m.Grab != 0 && air > 0.12f && sk.Velocity.y > -1.6f) a.GrabKey = m.Grab;
                    if (m.HasLate && !lateDone && air > trickTime + 0.04f)
                    {
                        a.DirectTrick = (int)m.Late;
                        lateDone = true;
                    }
                    // ready for the manual that comes next: the board goes onto its back wheels as it lands
                    if (manualNext && sk.Velocity.y < -0.5f) a.ManualKey = r.Moves[i + 1].Nose ? 2 : 1;
                    // the miss: it doesn't get its feet back on the board
                    if (i == miss && air > 0.3f && sk.Velocity.y < -0.4f)
                    {
                        sk.Bail(MissReason(m));
                        yield break;
                    }
                    yield return a;
                }
                if (sk.State != SkaterState.Ground) yield break;
                if (!manualNext && i + 1 < r.Moves.Count)
                    foreach (var f in Wait(0.3f)) yield return f;
            }
            // roll away clean so it banks
            foreach (var f in Wait(2.2f)) yield return f;
        }

        string MissReason(Move m)
        {
            string[] reasons = m.HasTrick
                ? new[] { Loc.F("Didn't catch the {0}", TrickBook.Get(m.Trick).Name), Loc.T("Landed primo"), Loc.T("Shot the board out"), Loc.T("Over-flipped it") }
                : new[] { Loc.T("Landed primo"), Loc.T("Slipped off the tail"), Loc.T("Shot the board out") };
            return reasons[rng.Next(reasons.Length)];
        }
    }
}
