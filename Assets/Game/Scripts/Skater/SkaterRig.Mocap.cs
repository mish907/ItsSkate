using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Motion capture over the rig's own pose: where there's a recorded clip for what the rider's doing (Resources/Mocap,
    /// baked by MocapImport), a real skater's hips, back, arms and knees take over from the rig's sums, while the board,
    /// the foot that's on it and where the rider looks stay the rig's. Riding along, a looping clip; pushing, a push
    /// clip stretched to the rig's own push timing (leaving the board, foot down, foot up, back on), with the foot
    /// on the ground the rig's (planted where it touched down, so it doesn't slide). Tricks: a recorded jump's crouch,
    /// spring, knees coming up and landing, stretched over the rig's own wind-up, pop, air time and landing (and a fall's
    /// over a drop rolled off or a hard landing), for the hips, back and knees only: the feet stay on the board and the
    /// arms and head stay the rig's. Grinds and manuals the same way: a recorded one's landing on it, then its steady
    /// stretch looped for as long as it's held (a 50-50 for the grinds on both trucks, a 5-0 for those on one, played
    /// front to back for those on the front truck, a manual for both manuals, a boardslide for the slides). Anything else
    /// (a grab, a body flip, a mongo push, standing with a foot down, a grind or slide with no clip) fades back to the
    /// rig's own pose.
    /// </summary>
    public partial class SkaterRig
    {
        /// <summary>Whether recorded clips drive the rider where they can. Off, the rig poses itself.</summary>
        public static bool UseMocap = true;

        static bool mocapLoaded;
        static MocapClip mocapPush, mocapRide, mocapJump, mocapFall;
        // held: a 50-50, a 5-0, a manual, a boardslide
        static MocapClip mocapFifty, mocapFiveO, mocapManual, mocapSlide;
        // how far each clip's hips are turned toward the nose on average (MocapClip.HipYaw)
        static float yawPush, yawRide;
        static readonly Dictionary<MocapClip, float> mocapYaw = new Dictionary<MocapClip, float>();
        /// <summary>Coming down faster than this (m/s), the landing is the fall clip's (a big drop), not the jump's.</summary>
        public const float HardLanding = 4.6f;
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
        // the trick layer: the pose from the jump (or fall) clip, its weight, time in the air, a hard landing
        readonly Vector3[] mcTrick = new Vector3[MocapJoint.Count], mcTrickPose = new Vector3[MocapJoint.Count];
        float mcTrickW, mcAirT, mcTrickYaw, mcImpact;
        // mirrored front to back: a nollie, popped off the nose by the front foot (and its landing)
        bool mcTrickFresh = true, mcHard, mcTrickMirror, mcAirMirror;
        MocapClip mcTrickClip;
        float mcTrickT;
        // a grind or a manual: how long it's been held, whether it was landed on from the air (else rolled into)
        float mcHoldT;
        bool mcHolding, mcHoldFromAir, mcWasAir;

        /// <summary>Whether any clip was found.</summary>
        public static bool HasMocap
        {
            get
            {
                LoadMocap();
                return mocapPush != null || mocapRide != null || mocapJump != null;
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
            mocapYaw.Clear();
        }

        static float YawOf(MocapClip c)
        {
            if (c == null) return 0f;
            if (!mocapYaw.TryGetValue(c, out float y)) mocapYaw[c] = y = c.HipYaw();
            return y;
        }

        /// <summary>Plays these clips for grinds and manuals instead of the ones in Resources/Mocap (any may be null).</summary>
        public static void SetHoldMocap(MocapClip fifty, MocapClip fiveO, MocapClip manual, MocapClip slide)
        {
            LoadMocap();
            mocapFifty = fifty;
            mocapFiveO = fiveO;
            mocapManual = manual;
            mocapSlide = slide;
            MeasureMocap();
        }

        /// <summary>Plays these jump and fall clips for tricks instead of the ones in Resources/Mocap (either may be null).</summary>
        public static void SetTrickMocap(MocapClip jump, MocapClip fall)
        {
            LoadMocap();
            mocapJump = jump;
            mocapFall = fall;
            MeasureMocap();
        }

        void TrickLanded(float impact)
        {
            mcHard = impact > HardLanding;
            mcImpact = impact;
        }

        static void LoadMocap()
        {
            if (mocapLoaded) return;
            mocapLoaded = true;
            MocapClip[] all = Resources.LoadAll<MocapClip>("Mocap");
            foreach (MocapClip c in all)
                if (c.Push && c.Frames > 1 && mocapPush == null) mocapPush = c;
            // a jump from the ground for tricks, and one that starts in the air (a fall) for drops and hard landings
            foreach (MocapClip c in all)
            {
                if (!c.Jump || c.Push || c.Frames < 2 || c.Touch <= 0f) continue;
                if (c.TakeOff > 0f && c.Peak > c.TakeOff && c.Touch > c.Peak) { if (mocapJump == null) mocapJump = c; }
                else if (c.TakeOff <= 0f && mocapFall == null) mocapFall = c;
            }
            // grinds and manuals, by name
            foreach (MocapClip c in all)
            {
                if (!c.Hold || c.Frames < 2) continue;
                string n = c.name.ToLowerInvariant();
                if (n.Contains("manual")) { if (mocapManual == null) mocapManual = c; }
                else if (n.Contains("slide")) { if (mocapSlide == null) mocapSlide = c; }
                else if (n.Contains("5-0") && !n.Contains("50-50")) { if (mocapFiveO == null) mocapFiveO = c; }
                else if (mocapFifty == null) mocapFifty = c;
            }
            // riding along: one named for it, else any that isn't a push
            foreach (MocapClip c in all)
            {
                string n = c.name.ToLowerInvariant();
                if (!c.Push && !c.Jump && !c.Hold && c.Frames > 1 && (n.Contains("ride") || n.Contains("cruis") || n.Contains("idle") || n.Contains("skating")))
                {
                    mocapRide = c;
                    break;
                }
            }
            if (mocapRide == null)
                foreach (MocapClip c in all)
                    if (!c.Push && !c.Jump && !c.Hold && c.Frames > 1)
                    {
                        mocapRide = c;
                        break;
                    }
            MeasureMocap();
        }

        // Off the ground, the pushing foot's toes point down no further than this (degrees): the recording's hang nearly
        // straight down as the heel kicks up after the push, on tiptoe.
        const float PushToesDown = 50f;

        // A foot (rider space, toes along +X) with its toes pointing down at most `most` degrees, the same way round.
        static Quaternion ToesDownAtMost(Quaternion q, float most)
        {
            Vector3 toe = q * Vector3.right;
            if (-toe.y <= Mathf.Sin(most * Mathf.Deg2Rad)) return q;
            Vector3 way = new Vector3(toe.x, 0f, toe.z);
            // straight down: the toes come up the way the top of the foot faces
            if (way.sqrMagnitude < 1e-6f) way = Vector3.ProjectOnPlane(q * Vector3.up, Vector3.up);
            if (way.sqrMagnitude < 1e-8f) return q;
            Vector3 to = way.normalized * Mathf.Cos(most * Mathf.Deg2Rad) + Vector3.down * Mathf.Sin(most * Mathf.Deg2Rad);
            return Quaternion.FromToRotation(toe, to) * q;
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
        // `anchor` joint; -1: the middle of the two ankles, on the middle of the rig's), scaled to the rig's legs (and the arms to its arms), front and back swapped and mirrored along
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
            Vector3 a = anchor < 0 ? (raw[MocapJoint.AnkleF] + raw[MocapJoint.AnkleB]) * 0.5f : raw[anchor];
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

        // Where in a jump clip the rig's air is: rising at the clip's own pace to where the knees are highest, held there
        // through a long air, and reaching down for the ground at the clip's pace as it comes (landIn: seconds to go,
        // about); an air shorter than the clip's squeezes it all in.
        static float AirClipTime(MocapClip c, float air, float landIn)
        {
            float rise = Mathf.Max(c.Peak - c.TakeOff, 0.01f), fall = Mathf.Max(c.Touch - c.Peak, 0.01f), total = air + landIn;
            if (total >= rise + fall)
                return air < rise ? c.TakeOff + air : landIn < fall ? c.Touch - landIn : c.Peak;
            return c.TakeOff + Mathf.Clamp01(air / Mathf.Max(total, 0.01f)) * (rise + fall);
        }

        // The held clip for the grind or manual on, and whether it's played front to back (a nose manual, a grind on the
        // front truck): null if there's none for it.
        MocapClip HoldClip(out bool mirror)
        {
            mirror = false;
            if (last.Manual != 0)
            {
                mirror = last.Manual == 2;
                return mocapManual;
            }
            switch ((GrindId)last.Grind)
            {
                case GrindId.FiftyFifty:
                    return mocapFifty != null ? mocapFifty : mocapFiveO;
                case GrindId.FiveO: case GrindId.Smith: case GrindId.Feeble: case GrindId.Willy: case GrindId.Salad: case GrindId.Overwilly:
                    return mocapFiveO != null ? mocapFiveO : mocapFifty;
                case GrindId.Nosegrind: case GrindId.Crooked: case GrindId.Overcrook: case GrindId.Suski:
                    mirror = mocapFiveO != null;
                    return mocapFiveO != null ? mocapFiveO : mocapFifty;
                default:
                    return mocapSlide;
            }
        }

        // Where in a held clip the rig is, `held` seconds in: landed on from the air, its landing on it and soaking that up
        // at its own pace; then (or straight away, rolled into) to and fro over its steady stretch.
        static float HoldClipTime(MocapClip c, float held, bool fromAir)
        {
            float u = (fromAir ? c.Touch : c.HoldFrom) + held;
            if (u < c.HoldFrom) return u;
            float len = Mathf.Max(c.HoldTo - c.HoldFrom, 0.05f);
            float m = Mathf.Repeat(u - c.HoldFrom, 2f * len);
            return c.HoldFrom + (m < len ? m : 2f * len - m);
        }

        // The trick clip and where in it the rig is (null: none; want: how much of the body it should have). Winding up,
        // the clip's crouch as deep as the wind-up's gone; popping, its spring off the ground squeezed into a tenth of a
        // second (the tail snaps fast); in the air AirClipTime; landing, its own pace from touching down. Rolling off a
        // drop without popping, and landing hard, the fall clip. mirror: a nollie's, the clip front to back.
        MocapClip TrickClip(out float t, out float want, out bool mirror)
        {
            t = 0f;
            want = 0f;
            mirror = false;
            if (last.Grind >= 0 || last.Manual != 0)
            {
                if (!UseMocap || last.WallRide || last.Grab != 0 || last.Showroom != 0 || Mathf.Abs(last.BodyFlip) >= 0.01f
                    || turnTimer < TurnTime) return null;
                MocapClip h = HoldClip(out mirror);
                if (h == null) return null;
                t = HoldClipTime(h, mcHoldT, mcHoldFromAir);
                want = 1f;
                return h;
            }
            MocapClip j = mocapJump;
            bool ok = UseMocap && j != null && last.Grind < 0 && last.Manual == 0 && !last.WallRide && last.Grab == 0
                      && last.Showroom == 0 && Mathf.Abs(last.BodyFlip) < 0.01f && last.Powerslide == 0f && turnTimer >= TurnTime;
            if (!ok) return null;
            float rise = Mathf.Clamp(j.TakeOff - j.Low, 0.05f, 0.1f);
            if (popTimer < rise)
            {
                t = Mathf.Lerp(j.Low, j.TakeOff, popTimer / rise);
                want = 1f;
                mirror = mcAirMirror = nollieFlip;
                return j;
            }
            if (!last.Rolling)
            {
                want = 1f;
                // this air started with a pop (popTimer counts from the pop, mcAirT from the wheels leaving the ground)
                bool popped = popTimer < mcAirT + rise + 0.25f;
                mirror = mcAirMirror = popped && nollieFlip;
                if (popped || mocapFall == null)
                {
                    t = AirClipTime(j, Mathf.Max(0f, popped ? popTimer - rise : mcAirT), last.LandIn);
                    return j;
                }
                t = Mathf.Clamp(mocapFall.Touch - last.LandIn, 0f, mocapFall.Touch);
                return mocapFall;
            }
            MocapClip c = mcHard && mocapFall != null ? mocapFall : j;
            float soak = Mathf.Max(c.Absorb - c.Touch, 0.05f);
            if (landTimer < soak + 0.45f)
            {
                t = c.Touch + landTimer;
                mirror = mcAirMirror;
                want = 1f - Smooth(soak + 0.1f, soak + 0.45f, landTimer);
                return c;
            }
            float wind = Mathf.Max(setup, setupNollie);
            if (wind > 0.001f)
            {
                // a clip that starts crouched already (a video cut just before the pop) has no way down into it to play:
                // its crouch comes in over the rig's own as the wind-up deepens
                bool down = j.Low - j.Crouch > 0.05f;
                t = down ? Mathf.Lerp(j.Crouch, j.Low, Ease(wind)) : j.Low;
                want = down ? 1f : Ease(wind);
                mirror = setupNollie > setup;
                return j;
            }
            return null;
        }

        /// <summary>
        /// Runs once the rig has posed itself (before the hair). ok: nothing the ride and push clips don't cover is going
        /// on. pf / zs / mongo: the push's foot, direction and kind; lean: the carve (+ toward the toes); pushing: the
        /// rig's push is on.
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
            if (mocapRide == null && mocapPushW < 0.001f) w = 0f;

            // tricks: a fresh sample where there's a trick on, else the last one held while it fades
            mcAirT = !last.Rolling && last.Grind < 0 ? mcAirT + dt : 0f;
            bool holding = last.Grind >= 0 || last.Manual != 0;
            if (holding && !mcHolding)
            {
                mcHoldT = 0f;
                mcHoldFromAir = mcWasAir || landTimer < 0.15f;
            }
            else if (holding) mcHoldT += dt;
            mcHolding = holding;
            mcWasAir = !last.Rolling && last.Grind < 0;
            MocapClip tc = TrickClip(out float tt, out float trickWant, out bool trickMirror);
            if (tc != null)
            {
                mcTrickClip = tc;
                mcTrickT = tt;
                mcTrickMirror = trickMirror;
            }
            mcTrickW = dt <= 0f ? trickWant : Mathf.MoveTowards(mcTrickW, trickWant, dt * (trickWant > mcTrickW ? 10f : 6f));
            float tw = mcTrickClip != null ? Ease(mcTrickW) * (1f - Ease(idle)) : 0f;

            if (w < 0.001f && tw < 0.001f)
            {
                mcFresh = mcTrickFresh = true;
                return;
            }

            Vector3 ankF = footF.localPosition, ankB = footB.localPosition;
            // the foot standing on the board through the push: the back one when pushing with the front one (fakie)
            bool mirror = zs < 0f;
            float footMocap = 0f;
            float pw = mocapPush != null ? (mocapRide != null ? Ease(mocapPushW) : 1f) : 0f;
            if (w >= 0.001f)
            {
                Quaternion fF = Quaternion.identity, fB = Quaternion.identity;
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
            }
            else mcFresh = true;
            if (tw >= 0.001f)
            {
                // anchored on the middle of the feet: a jump's feet are side by side, a hip-width apart, the rig's along
                // the board, so the hips come between them
                Quaternion tF = Quaternion.identity, tB = Quaternion.identity;
                mcTrickClip.Sample(mcTrickT, false, mcRaw, out tF, out tB);
                MapMocap(mcTrickClip, mcTrickMirror, -1, (ankF + ankB) * 0.5f, mcTrick, ref tF, ref tB);
                // Landing harder than the recorded jump did (a drop with no fall clip to play), the body sinks further
                // by the rig's own spring in the knees: none of it for an ollie's landing (the clip soaks that up its
                // own way), all of it from a hard landing up
                if (mcTrickClip == mocapJump && last.Rolling && squash > 0f)
                {
                    float sink = squash * (hipStand - hipCrouch) * Smooth(2.5f, HardLanding, mcImpact);
                    for (int j = 0; j < MocapJoint.Count; j++)
                        if (j != MocapJoint.AnkleF && j != MocapJoint.AnkleB && j != MocapJoint.ToeF && j != MocapJoint.ToeB)
                            mcTrick[j].y -= sink;
                }
                float settle = mcTrickFresh || dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 30f);
                for (int j = 0; j < MocapJoint.Count; j++) mcTrickPose[j] = Vector3.Lerp(mcTrickPose[j], mcTrick[j], settle);
                float yaw = YawOf(mcTrickClip) * (mcTrickMirror ? -1f : 1f);
                mcTrickYaw = mcTrickFresh ? yaw : Mathf.Lerp(mcTrickYaw, yaw, settle);
                mcTrickFresh = false;
            }
            else mcTrickFresh = true;

            // the recording's body turned (about its pelvis) to the rig's own angle across the board: one that rides with
            // its hips open toward the nose (Mixamo's, by some 50-60°) would otherwise point both knees down the board
            // like someone sitting facing the nose; how it twists about that angle (into the push, back) stays. The feet
            // aren't turned: the one on the board is the rig's, and the pushing one's path is along the board already.
            Vector3 rigHips = hips.localRotation * Vector3.forward;
            float rigYaw = Mathf.Atan2(rigHips.x, rigHips.z) * Mathf.Rad2Deg;
            float clipYaw = Mathf.Lerp(yawRide, mirror ? -yawPush : yawPush, pw);
            Quaternion turn = Quaternion.AngleAxis(Mathf.DeltaAngle(clipYaw, rigYaw) * MocapTurn, Vector3.up);
            Quaternion turnT = Quaternion.AngleAxis(Mathf.DeltaAngle(mcTrickYaw, rigYaw) * MocapTurn, Vector3.up);
            Vector3 turnAt = mcPose[MocapJoint.Pelvis], turnAtT = mcTrickPose[MocapJoint.Pelvis];

            // carving, the whole body leans into it over the foot on the board; the body's momentum tips it along the board
            Vector3 pivot = pf && pw > 0.5f ? ankB : ankF;
            Quaternion tip = Quaternion.AngleAxis(-lean * 9f, Vector3.forward) * Quaternion.AngleAxis(inertia * 60f, Vector3.right);
            bool Foot(int j) => j == MocapJoint.AnkleF || j == MocapJoint.AnkleB || j == MocapJoint.ToeF || j == MocapJoint.ToeB;
            // riding and pushing
            Vector3 Pr(int j)
            {
                Vector3 q = mcPose[j];
                if (!Foot(j)) q = turnAt + turn * (q - turnAt);
                return pivot + tip * (q - pivot);
            }
            // the trick
            Vector3 Pt(int j)
            {
                Vector3 q = mcTrickPose[j];
                if (!Foot(j)) q = turnAtT + turnT * (q - turnAtT);
                return pivot + tip * (q - pivot);
            }
            // the body (hips, back, knees): how much of it is the trick's, and how much of it is recorded at all
            float share = tw / Mathf.Max(w + tw, 1e-4f);
            float bw = 1f - (1f - w) * (1f - tw);
            Vector3 P(int j) => share <= 0f ? Pr(j) : share >= 1f ? Pt(j) : Vector3.Lerp(Pr(j), Pt(j), share);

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
            // In a trick the arms are the rig's own, and so is the way the chest faces across the board, which they're
            // posed for (how far a recording's shoulders twist from its hips is what a tracker sees worst, filmed from
            // in front): the chest only leans and bends the way the recording's does, and its shoulders riding up with
            // its arms thrown about don't tip it over
            if (share > 0f)
            {
                Vector3 rigSh = transform.InverseTransformVector(shF0 - shB0);
                if (rigSh.sqrMagnitude > 1e-6f) shAxis = Vector3.Lerp(shAxis, rigSh.normalized * shAxis.magnitude, share);
                shAxis = Vector3.Lerp(shAxis, Vector3.ProjectOnPlane(shAxis, upper), share);
            }
            if (shAxis.sqrMagnitude < 1e-6f) return;
            Quaternion qH = Quaternion.LookRotation(hipAxis, lower), qC = Quaternion.LookRotation(shAxis, upper);
            Quaternion qS = Quaternion.Slerp(qH, qC, 0.5f);
            hips.localPosition = Vector3.Lerp(hipsLP, pelvis + qH * new Vector3(0f, dims.HipsUp, 0f), bw);
            hips.localRotation = Quaternion.Slerp(hipsLR, qH, bw);
            spine.localRotation = Quaternion.Slerp(spineLR, Quaternion.Inverse(qH) * qS, bw);
            chest.localRotation = Quaternion.Slerp(chestLR, Quaternion.Inverse(qS) * qC, bw);
            // still looking where the rig was looking
            head.rotation = headR;

            // ----- legs: the knees bend the way the recording's do; the foot pushing goes where it went, except on
            // the ground -----
            float footW = w * footMocap * pw;
            Vector3 MocapAnkle(int j)
            {
                Vector3 a = Pr(j);
                a.y = Mathf.Max(a.y, dims.Ankle);
                return transform.TransformPoint(a);
            }
            if (footW > 0f)
            {
                Quaternion root = transform.rotation;
                if (pf)
                {
                    ankFW = Vector3.Lerp(ankFW, MocapAnkle(MocapJoint.AnkleF), footW);
                    rotF = Quaternion.Slerp(rotF, root * ToesDownAtMost(mcFootF, PushToesDown), footW);
                }
                else
                {
                    ankBW = Vector3.Lerp(ankBW, MocapAnkle(MocapJoint.AnkleB), footW);
                    rotB = Quaternion.Slerp(rotB, root * ToesDownAtMost(mcFootB, PushToesDown), footW);
                }
            }
            if (tw >= 0.001f)
            {
                // the legs have to reach the feet on the board: a recording standing taller than that (springing off its
                // toes) comes down to them
                float reach = (dims.Thigh + dims.Shin) * 0.985f;
                for (int it = 0; it < 2; it++)
                    for (int side = 0; side < 2; side++)
                    {
                        Vector3 hj = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, side == 0 ? dims.HipHalf : -dims.HipHalf));
                        Vector3 d = (side == 0 ? ankFW : ankBW) - hj;
                        float over = d.magnitude - reach;
                        if (over > 0f) hips.position += d.normalized * (over * share);
                    }
            }
            Vector3 mKneeF = transform.TransformDirection(Bend(P(MocapJoint.HipF), P(MocapJoint.KneeF), P(MocapJoint.AnkleF)));
            Vector3 mKneeB = transform.TransformDirection(Bend(P(MocapJoint.HipB), P(MocapJoint.KneeB), P(MocapJoint.AnkleB)));
            // A trick's, grind's or manual's knees turn with its body, feet and all: a grind's hips sit as much as 40° off
            // the rig's across the board, and turning the hips and knees round without the feet pointed a nearly straight
            // leg's knee out over the heels. And a leg that's nearly straight in the recording bends the rig's way, its
            // recorded bend too slight to say which way it goes.
            if (share > 0f && mcTrickClip != null)
            {
                Vector3 Held(int h, int k, int a, Vector3 rig)
                {
                    Vector3 hp = mcTrickPose[h], ap = mcTrickPose[a];
                    Vector3 off = Vector3.ProjectOnPlane(mcTrickPose[k] - (hp + ap) * 0.5f, ap - hp);
                    float sure = Smooth(0.03f, 0.1f, off.magnitude / Mathf.Max(dims.LegLength, 0.01f));
                    if (sure <= 0f) return rig;
                    Vector3 d = transform.TransformDirection(tip * (turnT * off.normalized));
                    return Vector3.Slerp(rig.sqrMagnitude > 1e-6f ? rig.normalized : d, d, sure);
                }
                Vector3 heldF = Held(MocapJoint.HipF, MocapJoint.KneeF, MocapJoint.AnkleF, kneeF);
                Vector3 heldB = Held(MocapJoint.HipB, MocapJoint.KneeB, MocapJoint.AnkleB, kneeB);
                mKneeF = mKneeF == Vector3.zero ? heldF : Vector3.Slerp(mKneeF, heldF, share);
                mKneeB = mKneeB == Vector3.zero ? heldB : Vector3.Slerp(mKneeB, heldB, share);
            }
            Vector3 hipF = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, dims.HipHalf));
            Vector3 hipB = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, -dims.HipHalf));
            SolveLimb(thighF, shinF, hipF, ankFW, dims.Thigh, dims.Shin, BendBlend(kneeF, mKneeF, bw));
            SolveLimb(thighB, shinB, hipB, ankBW, dims.Thigh, dims.Shin, BendBlend(kneeB, mKneeB, bw));
            footF.SetPositionAndRotation(shinF.TransformPoint(0f, -dims.Shin, 0f), rotF);
            footB.SetPositionAndRotation(shinB.TransformPoint(0f, -dims.Shin, 0f), rotB);

            // ----- arms: riding and pushing, the hands where the recording's are off the shoulders, the elbows bending
            // the same way; in a trick they're the rig's -----
            Vector3 shF = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, dims.ShoulderHalf);
            Vector3 shB = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, -dims.ShoulderHalf);
            if (w < 0.001f)
            {
                // the hands stay where the rig put them off the shoulders, which moved with the body
                SolveLimb(upperF, foreF, shF, shF + handRelF, dims.UpperArm, dims.ForeArm, elbowF);
                SolveLimb(upperB, foreB, shB, shB + handRelB, dims.UpperArm, dims.ForeArm, elbowB);
            }
            else
            {
                Vector3 mHandF = transform.TransformVector(Pr(MocapJoint.WrF) - Pr(MocapJoint.ShF));
                Vector3 mHandB = transform.TransformVector(Pr(MocapJoint.WrB) - Pr(MocapJoint.ShB));
                Vector3 mElbowF = transform.TransformDirection(Bend(Pr(MocapJoint.ShF), Pr(MocapJoint.ElF), Pr(MocapJoint.WrF)));
                Vector3 mElbowB = transform.TransformDirection(Bend(Pr(MocapJoint.ShB), Pr(MocapJoint.ElB), Pr(MocapJoint.WrB)));
                SolveLimb(upperF, foreF, shF, shF + Vector3.Lerp(handRelF, mHandF, w), dims.UpperArm, dims.ForeArm, BendBlend(elbowF, mElbowF, w));
                SolveLimb(upperB, foreB, shB, shB + Vector3.Lerp(handRelB, mHandB, w), dims.UpperArm, dims.ForeArm, BendBlend(elbowB, mElbowB, w));
            }
            handF.SetPositionAndRotation(foreF.TransformPoint(0f, -dims.ForeArm, 0f), foreF.rotation * wristF);
            handB.SetPositionAndRotation(foreB.TransformPoint(0f, -dims.ForeArm, 0f), foreB.rotation * wristB);
        }
    }
}
