using UnityEngine;

namespace FlickCity
{
    public enum GoalKind { Trick, Gap, Grind, Manual, Air, Combo, Speed }

    /// <summary>
    /// A goal at a spot ("Kickflip down the 7-stair", "Boardslide the Hubba"), made by the map's builder with boxes in
    /// world space and checked by <see cref="GoalTracker"/> against what the player's skater reports.
    /// Trick: an air that took off in A and landed in B (if given), at least Min down, with Trick (if Any is false).
    /// Gap: took off in A and landed in B, either way round. Grind: on a rail in A, at least Min metres (and Grind in its
    /// name, if given). Manual: started and ended in A, at least Min metres. Air: took off in A, at least Min metres up.
    /// Combo: a combo of at least Min points banked in A. Speed: at least Min m/s in A.
    /// </summary>
    public class Goal
    {
        public string Id, Spot, Text;
        public GoalKind Kind;
        public Bounds A, B;
        public bool HasB;
        public bool AnyTrick = true;
        public TrickId Trick;
        public string Grind;     // part of the grind's name, e.g. "Boardslide" (null: any)
        public float Min;
    }

    public static class GoalBuilder
    {
        static Bounds Box(Transform b, Vector3 min, Vector3 max)
        {
            Vector3 a = b.TransformPoint(min), c = b.TransformPoint(max);
            var bounds = new Bounds((a + c) * 0.5f, Vector3.zero);
            bounds.Encapsulate(a);
            bounds.Encapsulate(c);
            return bounds;
        }

        static Goal Add(City city, string spot, string text, GoalKind kind)
        {
            var g = new Goal { Id = spot + "|" + text, Spot = spot, Text = text, Kind = kind };
            city.Goals.Add(g);
            return g;
        }

        /// <summary>A trick (any, or the given one) from the box at the top to the box at the bottom, dropping at least minDrop.</summary>
        public static void TrickGoal(this City city, Transform b, string spot, string text, TrickId? trick,
            Vector3 fromMin, Vector3 fromMax, Vector3 toMin, Vector3 toMax, float minDrop)
        {
            Goal g = Add(city, spot, text, GoalKind.Trick);
            g.A = Box(b, fromMin, fromMax);
            g.B = Box(b, toMin, toMax);
            g.HasB = true;
            g.AnyTrick = trick == null;
            g.Trick = trick ?? TrickId.Ollie;
            g.Min = minDrop;
        }

        /// <summary>A trick taking off in a box (off a kicker, out of a bank), no landing area.</summary>
        public static void TrickOffGoal(this City city, Transform b, string spot, string text, TrickId trick, Vector3 min, Vector3 max)
        {
            Goal g = Add(city, spot, text, GoalKind.Trick);
            g.A = Box(b, min, max);
            g.AnyTrick = false;
            g.Trick = trick;
            g.Min = -99f;
        }

        public static void GapGoal(this City city, Transform b, string spot, string text, Vector3 aMin, Vector3 aMax, Vector3 bMin, Vector3 bMax)
        {
            Goal g = Add(city, spot, text, GoalKind.Gap);
            g.A = Box(b, aMin, aMax);
            g.B = Box(b, bMin, bMax);
            g.HasB = true;
        }

        public static void GrindGoal(this City city, Transform b, string spot, string text, string grind, Vector3 min, Vector3 max, float metres)
        {
            Goal g = Add(city, spot, text, GoalKind.Grind);
            g.A = Box(b, min, max);
            g.Grind = grind;
            g.Min = metres;
        }

        public static void ManualGoal(this City city, Transform b, string spot, string text, Vector3 min, Vector3 max, float metres)
        {
            Goal g = Add(city, spot, text, GoalKind.Manual);
            g.A = Box(b, min, max);
            g.Min = metres;
        }

        public static void AirGoal(this City city, Transform b, string spot, string text, Vector3 min, Vector3 max, float height)
        {
            Goal g = Add(city, spot, text, GoalKind.Air);
            g.A = Box(b, min, max);
            g.Min = height;
        }

        public static void ComboGoal(this City city, Transform b, string spot, string text, Vector3 min, Vector3 max, float points)
        {
            Goal g = Add(city, spot, text, GoalKind.Combo);
            g.A = Box(b, min, max);
            g.Min = points;
        }

        public static void SpeedGoal(this City city, Transform b, string spot, string text, Vector3 min, Vector3 max, float metresPerSecond)
        {
            Goal g = Add(city, spot, text, GoalKind.Speed);
            g.A = Box(b, min, max);
            g.Min = metresPerSecond;
        }
    }
}
