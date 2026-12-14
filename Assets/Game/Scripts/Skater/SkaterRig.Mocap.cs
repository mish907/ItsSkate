using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Motion capture over the rig's own pose: where there's a recorded clip for what the rider's doing (Resources/Mocap,
    /// baked by MocapImport), a real skater's hips, back, arms and knees take over from the rig's sums, while the board,
    /// the foot that's on it and where the rider looks stay the rig's. Riding along, a looping clip; pushing, a push
    /// clip stretched to the rig's own push timing (leaving the board, foot down, foot up, back on), with the foot
    /// on the ground the rig's (planted where it touched down, so it doesn't slide). Anything else (popping, in the
    /// air, a grind, a manual, a grab, a mongo push, standing with a foot down) fades back to the rig's own pose.
    /// </summary>
    public partial class SkaterRig
    {
        /// <summary>Whether recorded clips drive the rider where they can. Off, the rig poses itself.</summary>
        public static bool UseMocap = true;

        static bool mocapLoaded;
        static MocapClip mocapPush, mocapRide;
        // how far each clip's hips are turned toward the nose on average (MocapClip.HipYaw)
        static float yawPush, yawRide;
        /// <summary>
        /// How much of the difference between a clip's average body angle across the board and the rig's own is taken
        /// out (1: the body faces the way the rig's does, swinging about it as the recording's swings).
        /// </summary>
        public static float MocapTurn = 1f;

        readonly Vector3[] mcRaw = new Vector3[MocapJoint.Count], mcTmp = new Vector3[MocapJoint.Count];
        readonly Vector3[] mcRide = new Vector3[MocapJoint.Count], mcPushed = new Vector3[MocapJoint.Count];
        readonly Vector3[] mcPose = new Vector3[MocapJoint.Count];
        Quaternion mcFootF = Quaternion.identity, mcFootB = Quaternion.identity;
        float mocapW, mocapPushW, mocapRideT;
        bool mcFresh = true;

        /// <summary>Whether any clip was found.</summary>
        public static bool HasMocap
        {
            get
            {
                LoadMocap();
                return mocapPush != null || mocapRide != null;
            }
        }

        /// <summary>Plays these clips instead of the ones in Resources/Mocap (either may be null).</summary>
        public static void SetMocap(MocapClip push, MocapClip ride)
        {
            mocapLoaded = true;
            mocapPush = push;
            mocapRide = ride;
            MeasureMocap();
        }

        static void MeasureMocap()
        {
            yawPush = mocapPush != null ? mocapPush.HipYaw() : 0f;
            yawRide = mocapRide != null ? mocapRide.HipYaw() : yawPush;
            if (mocapPush == null) yawPush = yawRide;
        }

        static void LoadMocap()
        {
            if (mocapLoaded) return;
            mocapLoaded = true;
            MocapClip[] all = Resources.LoadAll<MocapClip>("Mocap");
            foreach (MocapClip c in all)
                if (c.Push && c.Frames > 1 && mocapPush == null) mocapPush = c;
            // riding along: one named for it, else any that isn't a push
            foreach (MocapClip c in all)
            {
                string n = c.name.ToLowerInvariant();
                if (!c.Push && c.Frames > 1 && (n.Contains("ride") || n.Contains("cruis") || n.Contains("idle") || n.Contains("skating")))
                {
                    mocapRide = c;
                    break;
                }
            }
            if (mocapRide == null)
                foreach (MocapClip c in all)
                    if (!c.Push && c.Frames > 1)
                    {
                        mocapRide = c;
                        break;
                    }
            MeasureMocap();
        }

        // Where in the push clip the rig's push is: each of its parts (reaching down, on the ground, coming back) stretched
        // over the clip's own. footMocap: how much the pushing foot follows the clip (not while it's on the ground, where
        // the rig plants it; a push straight after the last one comes down from wherever that one's foot got to).
        float MocapPushTime(MocapClip c, bool pushing, out float footMocap)
        {
            float t = pushTimer, ce = PushReach + pushContact;
            footMocap = 0f;
            if (!pushing) return c.Back;
            // (and onto the rig's own spot on the board at the end)
            footMocap = (1f - Smooth(PushReach - 0.05f, PushReach, t) * (1f - Smooth(ce - 0.02f, ce + 0.06f, t)))
                        * (1f - Smooth(ce + PushRecover * 0.6f, ce + PushRecover, t));
            if (t < PushReach)
            {
                if (pushChained) footMocap *= Smooth(0f, PushReach, t);
                return Mathf.Lerp(pushChained ? Mathf.Lerp(c.Leave, c.Down, 0.5f) : c.Leave, c.Down, t / PushReach);
            }
            if (t < ce) return Mathf.Lerp(c.Down, c.Lift, (t - PushReach) / pushContact);
            return Mathf.Lerp(c.Lift, c.Back, Mathf.Clamp01((t - ce) / PushRecover));
        }

        // One sample into the rig's rider space: anchored on the rig's ankle that's standing on the board (the clip's
        // `anchor` joint), scaled to the rig's legs (and the arms to its arms), front and back swapped and mirrored along
        // the board when the rig's pushing with its front foot rolling fakie.
        void MapMocap(MocapClip c, bool mirror, int anchor, Vector3 rigAnchor, Vector3[] into, ref Quaternion footF, ref Quaternion footB)
        {
            Vector3[] raw = mcRaw;
            if (mirror)
            {
                for (int j = 0; j < MocapJoint.Count; j++)
                {
                    Vector3 p = mcRaw[MocapJoint.Twin(j)];
                    mcTmp[j] = new Vector3(p.x, p.y, -p.z);
                }
                raw = mcTmp;
                Quaternion f = footF;
                footF = new Quaternion(-footB.x, -footB.y, footB.z, footB.w);
                footB = new Quaternion(-f.x, -f.y, f.z, f.w);
            }
            float s = dims.LegLength;
            Vector3 a = raw[anchor];
            for (int j = 0; j < MocapJoint.Count; j++) into[j] = rigAnchor + (raw[j] - a) * s;
            float armK = (dims.UpperArm + dims.ForeArm) / Mathf.Max(c.ArmLength * s, 0.01f);
            for (int side = 0; side < 2; side++)
            {
                int sh = side == 0 ? MocapJoint.ShF : MocapJoint.ShB;
                int el = side == 0 ? MocapJoint.ElF : MocapJoint.ElB;
                int wr = side == 0 ? MocapJoint.WrF : MocapJoint.WrB;
                into[el] = into[sh] + (into[el] - into[sh]) * armK;
                into[wr] = into[sh] + (into[wr] - into[sh]) * armK;
            }
        }

        // which way a limb bends at its middle joint, off the line from its root to its end (zero when it's straight)
        static Vector3 Bend(Vector3 root, Vector3 mid, Vector3 end)
        {
            Vector3 b = Vector3.ProjectOnPlane(mid - (root + end) * 0.5f, end - root);
            return b.sqrMagnitude > 1e-8f ? b.normalized : Vector3.zero;
        }

        static Vector3 BendBlend(Vector3 rig, Vector3 mocap, float w)
        {
            if (mocap == Vector3.zero) return rig;
            Vector3 b = Vector3.Lerp(rig, mocap, w);
            return b.sqrMagnitude > 1e-6f ? b : rig;
        }

        /// <summary>
        /// Runs once the rig has posed itself (before the hair). ok: nothing the clips don't cover is going on. pf / zs /
        /// mongo: the push's foot, direction and kind; lean: the carve (+ toward the toes); pushing: the rig's push is on.
        /// </summary>
        void ApplyMocap(float dt, bool ok, bool pushing, bool pf, float zs, bool mongo, float lean)
        {
            LoadMocap();
            bool pushClip = mocapPush != null && pushing && !mongo;
            bool want = UseMocap && ok && (pushing ? pushClip : mocapRide != null);
            float wantW = want ? 1f : 0f;
            mocapW = dt <= 0f ? wantW : Mathf.MoveTowards(mocapW, wantW, dt * 7f);
            float pushWant = pushClip ? 1f : 0f;
            mocapPushW = dt <= 0f ? pushWant : Mathf.MoveTowards(mocapPushW, pushWant, dt * (pushClip ? 12f : 5f));
            if (mocapRide != null) mocapRideT += dt;
            // a foot down standing still is the rig's (the weight goes over onto it)
            float w = Ease(mocapW) * (1f - Ease(idle));
            if (w < 0.001f || (mocapRide == null && mocapPushW < 0.001f))
            {
                mcFresh = true;
                return;
            }

            Vector3 ankF = footF.localPosition, ankB = footB.localPosition;
            // the foot standing on the board through the push: the back one when pushing with the front one (fakie)
            bool mirror = zs < 0f;
            float footMocap = 0f;
            Quaternion fF = Quaternion.identity, fB = Quaternion.identity;
            float pw = mocapPush != null ? (mocapRide != null ? Ease(mocapPushW) : 1f) : 0f;
            if (mocapRide != null)
            {
                mocapRide.Sample(mocapRideT, true, mcRaw, out fF, out fB);
                MapMocap(mocapRide, false, MocapJoint.AnkleF, ankF, mcRide, ref fF, ref fB);
            }
            if (pw > 0f)
            {
                Quaternion pF, pB;
                mocapPush.Sample(MocapPushTime(mocapPush, pushing && !mongo, out footMocap), false, mcRaw, out pF, out pB);
                MapMocap(mocapPush, mirror, mirror ? MocapJoint.AnkleB : MocapJoint.AnkleF, mirror ? ankB : ankF, mcPushed, ref pF, ref pB);
                if (mocapRide == null)
                {
                    fF = pF;
                    fB = pB;
                }
                else
                {
                    fF = Quaternion.Slerp(fF, pF, pw);
                    fB = Quaternion.Slerp(fB, pB, pw);
                }
            }
            // a jump in the clip (a push straight after the last one, a clip ending) eases over in a few hundredths
            float settle = mcFresh || dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 30f);
            for (int j = 0; j < MocapJoint.Count; j++)
            {
                Vector3 p = mocapRide == null ? mcPushed[j] : pw > 0f ? Vector3.Lerp(mcRide[j], mcPushed[j], pw) : mcRide[j];
                mcPose[j] = Vector3.Lerp(mcPose[j], p, settle);
            }
            mcFootF = Quaternion.Slerp(mcFootF, fF, settle);
            mcFootB = Quaternion.Slerp(mcFootB, fB, settle);
            mcFresh = false;

            // the recording's body turned (about its pelvis) to the rig's own angle across the board: one that rides with
            // its hips open toward the nose (Mixamo's, by some 50-60°) would otherwise point both knees down the board
            // like someone sitting facing the nose; how it twists about that angle (into the push, back) stays. The feet
            // aren't turned: the one on the board is the rig's, and the pushing one's path is along the board already.
            Vector3 rigHips = hips.localRotation * Vector3.forward;
            float rigYaw = Mathf.Atan2(rigHips.x, rigHips.z) * Mathf.Rad2Deg;
            float clipYaw = Mathf.Lerp(yawRide, mirror ? -yawPush : yawPush, pw);
            Quaternion turn = Quaternion.AngleAxis(Mathf.DeltaAngle(clipYaw, rigYaw) * MocapTurn, Vector3.up);
            Vector3 turnAt = mcPose[MocapJoint.Pelvis];

            // carving, the whole body leans into it over the foot on the board; the body's momentum tips it along the board
            Vector3 pivot = pf && pw > 0.5f ? ankB : ankF;
            Quaternion tip = Quaternion.AngleAxis(-lean * 9f, Vector3.forward) * Quaternion.AngleAxis(inertia * 60f, Vector3.right);
            Vector3[] m = mcPose;
            Vector3 P(int j)
            {
                Vector3 q = m[j];
                if (j != MocapJoint.AnkleF && j != MocapJoint.AnkleB && j != MocapJoint.ToeF && j != MocapJoint.ToeB)
                    q = turnAt + turn * (q - turnAt);
                return pivot + tip * (q - pivot);
            }

            // ----- the rig as it posed itself -----
            Vector3 hipsLP = hips.localPosition;
            Quaternion hipsLR = hips.localRotation, spineLR = spine.localRotation, chestLR = chest.localRotation, headR = head.rotation;
            Vector3 shF0 = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, dims.ShoulderHalf);
            Vector3 shB0 = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, -dims.ShoulderHalf);
            Vector3 handRelF = handF.position - shF0, handRelB = handB.position - shB0;
            Quaternion wristF = Quaternion.Inverse(foreF.rotation) * handF.rotation, wristB = Quaternion.Inverse(foreB.rotation) * handB.rotation;
            Vector3 elbowF = Bend(upperF.position, foreF.position, handF.position), elbowB = Bend(upperB.position, foreB.position, handB.position);
            Vector3 kneeF = Bend(thighF.position, shinF.position, footF.position), kneeB = Bend(thighB.position, shinB.position, footB.position);
            Vector3 ankFW = footF.position, ankBW = footB.position;
            Quaternion rotF = footF.rotation, rotB = footB.rotation;

            // ----- the body from the clip: hips, back and chest turned the way the recording's are -----
            Vector3 pelvis = P(MocapJoint.Pelvis);
            Vector3 hipAxis = P(MocapJoint.HipF) - P(MocapJoint.HipB), shAxis = P(MocapJoint.ShF) - P(MocapJoint.ShB);
            Vector3 lower = P(MocapJoint.Spine) - pelvis, upper = P(MocapJoint.Neck) - P(MocapJoint.Spine);
            if (hipAxis.sqrMagnitude < 1e-6f || shAxis.sqrMagnitude < 1e-6f || lower.sqrMagnitude < 1e-6f || upper.sqrMagnitude < 1e-6f) return;
            Quaternion qH = Quaternion.LookRotation(hipAxis, lower), qC = Quaternion.LookRotation(shAxis, upper);
            Quaternion qS = Quaternion.Slerp(qH, qC, 0.5f);
            hips.localPosition = Vector3.Lerp(hipsLP, pelvis + qH * new Vector3(0f, dims.HipsUp, 0f), w);
            hips.localRotation = Quaternion.Slerp(hipsLR, qH, w);
            spine.localRotation = Quaternion.Slerp(spineLR, Quaternion.Inverse(qH) * qS, w);
            chest.localRotation = Quaternion.Slerp(chestLR, Quaternion.Inverse(qS) * qC, w);
            // still looking where the rig was looking
            head.rotation = headR;

            // ----- legs: the knees bend the way the recording's do; the foot pushing goes where it went, except on
            // the ground -----
            float footW = w * footMocap * pw;
            Vector3 MocapAnkle(int j)
            {
                Vector3 a = P(j);
                a.y = Mathf.Max(a.y, dims.Ankle);
                return transform.TransformPoint(a);
            }
            if (footW > 0f)
            {
                Quaternion root = transform.rotation;
                if (pf)
                {
                    ankFW = Vector3.Lerp(ankFW, MocapAnkle(MocapJoint.AnkleF), footW);
                    rotF = Quaternion.Slerp(rotF, root * mcFootF, footW);
                }
                else
                {
                    ankBW = Vector3.Lerp(ankBW, MocapAnkle(MocapJoint.AnkleB), footW);
                    rotB = Quaternion.Slerp(rotB, root * mcFootB, footW);
                }
            }
            Vector3 mKneeF = transform.TransformDirection(Bend(P(MocapJoint.HipF), P(MocapJoint.KneeF), P(MocapJoint.AnkleF)));
            Vector3 mKneeB = transform.TransformDirection(Bend(P(MocapJoint.HipB), P(MocapJoint.KneeB), P(MocapJoint.AnkleB)));
            Vector3 hipF = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, dims.HipHalf));
            Vector3 hipB = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, -dims.HipHalf));
            SolveLimb(thighF, shinF, hipF, ankFW, dims.Thigh, dims.Shin, BendBlend(kneeF, mKneeF, w));
            SolveLimb(thighB, shinB, hipB, ankBW, dims.Thigh, dims.Shin, BendBlend(kneeB, mKneeB, w));
            footF.SetPositionAndRotation(shinF.TransformPoint(0f, -dims.Shin, 0f), rotF);
            footB.SetPositionAndRotation(shinB.TransformPoint(0f, -dims.Shin, 0f), rotB);

            // ----- arms: the hands where the recording's are off the shoulders, the elbows bending the same way -----
            Vector3 shF = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, dims.ShoulderHalf);
            Vector3 shB = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, -dims.ShoulderHalf);
            Vector3 mHandF = transform.TransformVector(P(MocapJoint.WrF) - P(MocapJoint.ShF));
            Vector3 mHandB = transform.TransformVector(P(MocapJoint.WrB) - P(MocapJoint.ShB));
            Vector3 mElbowF = transform.TransformDirection(Bend(P(MocapJoint.ShF), P(MocapJoint.ElF), P(MocapJoint.WrF)));
            Vector3 mElbowB = transform.TransformDirection(Bend(P(MocapJoint.ShB), P(MocapJoint.ElB), P(MocapJoint.WrB)));
            SolveLimb(upperF, foreF, shF, shF + Vector3.Lerp(handRelF, mHandF, w), dims.UpperArm, dims.ForeArm, BendBlend(elbowF, mElbowF, w));
            SolveLimb(upperB, foreB, shB, shB + Vector3.Lerp(handRelB, mHandB, w), dims.UpperArm, dims.ForeArm, BendBlend(elbowB, mElbowB, w));
            handF.SetPositionAndRotation(foreF.TransformPoint(0f, -dims.ForeArm, 0f), foreF.rotation * wristF);
            handB.SetPositionAndRotation(foreB.TransformPoint(0f, -dims.ForeArm, 0f), foreB.rotation * wristB);
        }
    }
}
