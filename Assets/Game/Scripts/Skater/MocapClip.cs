using UnityEngine;

namespace FlickCity
{
    /// <summary>The joints a motion-capture clip is baked into (MocapClip.Points), the front side's before the back's.</summary>
    public static class MocapJoint
    {
        public const int Pelvis = 0, HipF = 1, HipB = 2, KneeF = 3, KneeB = 4, AnkleF = 5, AnkleB = 6, ToeF = 7, ToeB = 8,
            Spine = 9, Neck = 10, ShF = 11, ShB = 12, ElF = 13, ElB = 14, WrF = 15, WrB = 16, Head = 17, Count = 18;

        /// <summary>The same joint on the other side (front ↔ back), or itself down the middle.</summary>
        public static int Twin(int j)
        {
            switch (j)
            {
                case HipF: return HipB;
                case HipB: return HipF;
                case KneeF: return KneeB;
                case KneeB: return KneeF;
                case AnkleF: return AnkleB;
                case AnkleB: return AnkleF;
                case ToeF: return ToeB;
                case ToeB: return ToeF;
                case ShF: return ShB;
                case ShB: return ShF;
                case ElF: return ElB;
                case ElB: return ElF;
                case WrF: return WrB;
                case WrB: return WrF;
                default: return j;
            }
        }
    }

    /// <summary>
    /// A motion-capture clip of a real skater (pushing, cruising, standing), baked by the editor from an FBX in
    /// Assets/Game/Mocap (MocapImport) into what the rig needs: where each joint is, every frame, in rider space (+X the
    /// way the rider faces, +Y up, +Z toward the nose; the front foot is the one that stays on the board when pushing,
    /// a goofy recording mirrored to regular), measured in leg lengths (hip to ankle = 1) from the front ankle's spot
    /// on the board. SkaterRig plays it over its own pose (SkaterRig.Mocap.cs).
    /// </summary>
    public class MocapClip : ScriptableObject
    {
        public float FrameRate = 30f;
        public int Frames;
        /// <summary>Frames × MocapJoint.Count.</summary>
        public Vector3[] Points;
        /// <summary>Frames × 2 (front, back): each foot's turn in rider space, toes along +X and sole down when 1.</summary>
        public Quaternion[] Feet;
        /// <summary>Shoulder to wrist, straight, in leg lengths.</summary>
        public float ArmLength = 0.85f;
        /// <summary>The back foot comes off to push (Leave → Down on the ground → Lift → Back on the board, seconds).</summary>
        public bool Push;
        public float Leave, Down, Lift, Back;
        /// <summary>
        /// Both feet leave the ground together and come down again (a jump, or a fall that starts in the air): the knees
        /// start to bend (Crouch), deepest (Low), the feet leave the ground (TakeOff), the knees highest (Peak), the feet
        /// touch down (Touch) and the knees bend deepest soaking it up (Absorb), in seconds. Starting in the air, the first
        /// four are 0.
        /// </summary>
        public bool Jump;
        public float Crouch, Low, TakeOff, Peak, Touch, Absorb;
        /// <summary>
        /// A grind or a manual: the trucks land on it at Touch and the knees soak that up by Absorb (as a jump's do), then
        /// HoldFrom to HoldTo is a steady stretch that's looped for as long as it's held (seconds).
        /// </summary>
        public bool Hold;
        public float HoldFrom, HoldTo;

        public float Length => Frames > 1 ? (Frames - 1) / FrameRate : 0f;

        /// <summary>
        /// Which way the hips' line (back hip to front hip) points on average, in degrees about +Y from the board's line
        /// (+Z): 0 square to the board, negative turned toward the nose (the front hip toward the heel side).
        /// </summary>
        public float HipYaw()
        {
            if (Points == null || Frames < 1) return 0f;
            Vector2 sum = Vector2.zero;
            int n = MocapJoint.Count;
            for (int f = 0; f < Frames; f++)
            {
                Vector3 a = Points[f * n + MocapJoint.HipF] - Points[f * n + MocapJoint.HipB];
                sum += new Vector2(a.x, a.z).normalized;
            }
            return Mathf.Atan2(sum.x, sum.y) * Mathf.Rad2Deg;
        }

        /// <summary>Every joint at time t (seconds, held at the ends or wrapped round), into points (MocapJoint.Count).</summary>
        public void Sample(float t, bool loop, Vector3[] points, out Quaternion footF, out Quaternion footB)
        {
            float f = t * FrameRate;
            int last = Frames - 1;
            if (loop && last > 0) f = Mathf.Repeat(f, last);
            else f = Mathf.Clamp(f, 0f, last);
            int a = Mathf.Min((int)f, last), b = Mathf.Min(a + 1, last);
            float u = f - a;
            int n = MocapJoint.Count;
            for (int j = 0; j < n; j++) points[j] = Vector3.LerpUnclamped(Points[a * n + j], Points[b * n + j], u);
            footF = Quaternion.Slerp(Feet[a * 2], Feet[b * 2], u);
            footB = Quaternion.Slerp(Feet[a * 2 + 1], Feet[b * 2 + 1], u);
        }
    }
}
