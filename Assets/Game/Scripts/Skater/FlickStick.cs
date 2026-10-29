using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Turns trick-stick motion into tricks: pull back, then flick.
    /// The stick is cut into 8 zones: 0 = up, then clockwise in 45° steps
    /// (1 = up-right, 2 = right ... 7 = up-left). A move is the list of zones visited.
    /// Starting from the top instead of the bottom means a nollie.
    /// </summary>
    public class FlickStick
    {
        public const int N = 0, NE = 1, E = 2, SE = 3, S = 4, SW = 5, W = 6, NW = 7;

        public float outer = 0.6f;          // past this the stick is "in" a zone
        public float center = 0.3f;         // below this it is back in the middle
        public float fullPull = 0.8f;       // a real pull-back (needed for let-go ollies)
        public float gestureTimeout = 0.5f; // time allowed in the middle during a flick

        readonly List<int> seq = new List<int>(12);
        bool gesture, needRearm;
        float sinceZone, maxMag;
        int holdZone = -1;
        float holdTimer;

        /// <summary>N, E, S or W once the stick has been held there briefly, else -1.</summary>
        public int HoldZone => holdTimer >= 0.15f ? holdZone : -1;
        public float HoldTime => holdZone >= 0 ? holdTimer : 0f;
        public float Magnitude { get; private set; }

        public bool Update(Vector2 stick, bool active, bool released, float dt, out TrickId trick, out bool nollie)
        {
            trick = TrickId.Ollie;
            nollie = false;
            float mag = Mathf.Min(1f, stick.magnitude);
            Magnitude = active ? mag : 0f;
            UpdateHold(stick, Magnitude, dt);

            if (released)
            {
                bool fired = gesture && !needRearm && seq.Count > 0 && MatchRelease(out trick, out nollie);
                Reset();
                return fired;
            }
            if (!active)
            {
                Reset();
                return false;
            }
            if (needRearm)
            {
                if (mag < center) needRearm = false;
                return false;
            }

            sinceZone += dt;
            if (mag >= outer)
            {
                int z = ZoneOf(stick);
                if (!gesture)
                {
                    gesture = true;
                    seq.Clear();
                    maxMag = 0f;
                }
                maxMag = Mathf.Max(maxMag, mag);
                sinceZone = 0f;
                if (seq.Count == 0 || seq[seq.Count - 1] != z)
                {
                    if (seq.Count >= 12) seq.RemoveAt(1);
                    seq.Add(z);
                    if (MatchFlick(out trick, out nollie))
                    {
                        gesture = false;
                        seq.Clear();
                        needRearm = true;
                        return true;
                    }
                }
            }
            else if (gesture && mag < center && sinceZone > gestureTimeout)
            {
                gesture = false;
                seq.Clear();
            }
            return false;
        }

        public void Reset()
        {
            gesture = false;
            needRearm = false;
            seq.Clear();
            maxMag = 0f;
        }

        static int ZoneOf(Vector2 s)
        {
            float a = Mathf.Atan2(s.x, s.y) * Mathf.Rad2Deg;
            if (a < 0f) a += 360f;
            return Mathf.RoundToInt(a / 45f) % 8;
        }

        void UpdateHold(Vector2 stick, float mag, float dt)
        {
            int z = -1;
            if (mag >= 0.3f)
            {
                float a = Mathf.Atan2(stick.x, stick.y) * Mathf.Rad2Deg;
                if (a < 0f) a += 360f;
                z = (Mathf.RoundToInt(a / 90f) % 4) * 2;
            }
            if (z != holdZone)
            {
                holdZone = z;
                holdTimer = 0f;
            }
            else if (z >= 0) holdTimer += dt;
        }

        static bool IsTop(int z) => z == N || z == NE || z == NW;
        static bool IsBack(int z) => z == S || z == SW || z == SE;

        // Nollie moves are the same shapes upside-down, so turn them the right way up first.
        int At(int i, bool nollie) => nollie ? (seq[i] + 4) % 8 : seq[i];

        bool Visited(int zone, bool nollie)
        {
            for (int i = 1; i < seq.Count; i++)
                if (At(i, nollie) == zone) return true;
            return false;
        }

        bool VisitedBottom(bool nollie) => Visited(S, nollie) || Visited(SW, nollie) || Visited(SE, nollie);

        bool MatchFlick(out TrickId trick, out bool nollie)
        {
            trick = TrickId.Ollie;
            nollie = IsTop(seq[0]);
            if (seq.Count < 2) return false;
            int first = At(0, nollie), last = At(seq.Count - 1, nollie);

            // 360 flip / laser flip: start on one side, swing round the bottom to the other side.
            if (first == W && VisitedBottom(nollie) && (last == E || last == NE)) { trick = TrickId.TreFlip; return true; }
            if (first == E && VisitedBottom(nollie) && (last == W || last == NW)) { trick = TrickId.LaserFlip; return true; }

            if (!IsBack(first) || !IsTop(last)) return false;
            bool viaW = Visited(W, nollie), viaE = Visited(E, nollie);
            if (viaW && !viaE) { trick = TrickId.FSShove; return true; }
            if (viaE && !viaW) { trick = TrickId.BSShove; return true; }
            if (first == SW && last == NE) { trick = TrickId.VarialKickflip; return true; }
            if (first == SE && last == NW) { trick = TrickId.VarialHeelflip; return true; }
            trick = last == NE ? TrickId.Kickflip : last == NW ? TrickId.Heelflip : TrickId.Ollie;
            return true;
        }

        // Letting go also finishes a move: still pulled back = ollie, stopped on a side = shove-it.
        bool MatchRelease(out TrickId trick, out bool nollie)
        {
            trick = TrickId.Ollie;
            nollie = IsTop(seq[0]);
            int first = At(0, nollie), last = At(seq.Count - 1, nollie);

            if (first == W && VisitedBottom(nollie) && (last == SE || last == E)) { trick = TrickId.TreFlip; return true; }
            if (first == E && VisitedBottom(nollie) && (last == SW || last == W)) { trick = TrickId.LaserFlip; return true; }
            if (!IsBack(first)) return false;
            if (last == W || (last == NW && Visited(W, nollie))) { trick = TrickId.FSShove; return true; }
            if (last == E || (last == NE && Visited(E, nollie))) { trick = TrickId.BSShove; return true; }
            if (IsBack(last) && maxMag >= fullPull) { trick = TrickId.Ollie; return true; }
            return false;
        }
    }
}
