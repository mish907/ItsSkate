using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The visible skater and board, built from code for a <see cref="SkaterLook"/> and posed every frame
    /// (legs and arms use two-bone IK). Purely visual: physics lives on the Skater.
    /// Rig space: origin where the wheels touch the ground, nose toward +Z.
    ///
    /// The body is one skinned mesh. Poses are worked out in "rider space", where the rider always
    /// stands regular: facing +X (toe side), left foot forward. A hidden skeleton holds that pose and is
    /// copied onto the skinned bones every frame; for a goofy rider the copy is mirrored left to right
    /// (and so is the mesh), which puts the right foot forward and flips every trick the right way.
    /// </summary>
    public partial class SkaterRig : MonoBehaviour
    {
        public class Segment
        {
            public string Name;
            public Transform T;
            public int Parent;
            public float Mass;
            public bool Capsule;          // capsule hanging along local -Y, else a box
            public float Length, Width;
            public Vector3 BoxCenter, BoxSize;
            public float Swing = 45f;
        }

        public struct RigState
        {
            public float Crouch;      // 0 tall .. 1 deep crouch
            public float Lean;        // board roll toward rig +X (-1 .. 1)
            public int Manual;        // 0 none, 1 tail down, 2 nose down
            public int Grab;          // 0 none, else a GrabBook grab
            public float ArmsOut;     // 0..1 balancing arms
            public bool Fakie;        // look the other way
            public int Grind;         // a GrindId, or -1
            public int NearSide;      // the side of the rail we came from: +1 rig +X, -1 rig -X
            public float Powerslide;  // -1 board swung counter-clockwise, 1 clockwise, 0 none
            public bool Rolling;      // wheels on the ground, turning at WheelSpeed
            public float WheelSpeed;  // m/s, negative going fakie
            public float SpinRate;    // deg/s in the air, + = clockwise from above
            public int Showroom;      // 0 skating, 1 standing beside the board (customising), 2 standing on it to show the stance
            public bool Windup;       // set for an ollie: back foot on the tail, front foot in the middle
            public bool WindupNollie; // ... for a nollie: front foot on the nose, back foot in the middle
            public float LandIn;      // in the air: seconds until the wheels come down (about), 9 if nothing's below
            public bool WallRide;     // the board's on a wall (the whole rig is turned up onto it)
            public float BodyFlip;    // a backflip (-) or frontflip (+) in progress: how far round, degrees
            public int Primo;         // the board up on its edge (a primo): +1 rolled over onto its rig +X side, -1 its -X side
            public bool NoComplySet;  // set for a no comply: the front foot stepped off onto the ground, the tail held down
        }

        /// <summary>From tapping push to the pushing foot touching down; the board speeds up while it's down.</summary>
        public const float PushReach = 0.16f;
        /// <summary>How far the board can roll under a planted foot before the leg runs out (m).</summary>
        public const float PushStroke = 0.72f;

        /// <summary>How far the rig's origin sits below a rail's top while grinding on the trucks.</summary>
        public const float GrindSink = 0.03f;
        /// <summary>... and while sliding on the deck.</summary>
        public const float SlideSink = BoardBuilder.PivotY + BoardBuilder.DeckBottom;

        const float PivotY = BoardBuilder.PivotY, AxleZ = BoardBuilder.AxleZ;
        const float GripTop = BoardBuilder.DeckBottom + BoardBuilder.DeckThick + 0.002f;
        const float PushRecover = 0.3f, WobbleTime = 0.6f, TurnTime = 0.32f;
        // where the shoes stand on the board (rider space), and how they're turned: the front foot over the
        // front bolts angled toward the nose, the back foot across the back bolts
        static readonly Vector3 FrontFoot = new Vector3(-0.045f, GripTop, 0.19f);
        static readonly Vector3 BackFoot = new Vector3(-0.04f, GripTop, -0.2f);
        const float FrontYaw = -32f, BackYaw = 4f;
        // set up for an ollie: the ball of the back foot on the tail, the front foot just behind the front bolts and
        // squared up across the board more than riding, ready to drag (a nollie the other way round). At 50° toward the
        // nose the front foot looked, from the side, to be standing along the board.
        static readonly Vector3 OllieFront = new Vector3(-0.035f, GripTop, 0.09f);
        static readonly Vector3 OllieBack = new Vector3(-0.025f, GripTop + BoardBuilder.Kick(0.3f), -0.3f);
        const float OllieFrontYaw = -20f, OllieBackYaw = -8f;
        // popping, how far the dragging foot turns toward the nose (the tail, a nollie) as it slides up on the side of
        // the shoe: a rider's drags across the board at about 40-45°, not along it (72° looked like it was)
        const float DragYaw = 42f;
        // popping, the other foot slides up the board to just short of the kick
        const float SlideZ = 0.25f;
        // in the air the board comes up under the feet (m); flipping, the feet also lift clear of it
        const float OllieTuck = 0.2f, FlipClear = 0.1f;
        // A no comply's front foot steps off the heel side onto the ground beside the front of the board, turned toward
        // the nose; upside down in a darkslide the feet stand inboard of the trucks (sticking up), nearly straight across.
        static readonly Vector3 NoComplyFoot = new Vector3(-0.25f, 0f, 0.13f);
        const float NoComplyYaw = -62f, DarkFootZ = 0.085f;
        // the ball and heel of the foot, ahead of and behind the ankle (× BodyDims.Foot), and half the sole's width
        const float BallX = 0.14f, HeelX = -0.06f, SoleHalf = 0.045f;

        // mirror for goofy: points x → -x; bones R → Rx(180)·R·Rz(180) (they're built mirrored too); the board R → M·R·M
        static readonly Quaternion QX = new Quaternion(1f, 0f, 0f, 0f), QZ = new Quaternion(0f, 0f, 1f, 0f);

        public readonly List<Segment> Segments = new List<Segment>();
        public Transform BoardPivot { get; private set; }
        public Transform[] Bones { get; private set; }
        /// <summary>For each bone, the Segment whose rigid body it rides on in a ragdoll.</summary>
        public int[] BoneSegment { get; private set; }
        public SkinnedMeshRenderer Body { get; private set; }
        /// <summary>The real person worn instead of the code-built body, or null.</summary>
        public HumanBody Human => human;
        /// <summary>Standing right foot forward: a goofy rider, or a regular one riding switch.</summary>
        public bool Goofy { get; private set; }
        /// <summary>Which way the rider's chest faces (world, flat).</summary>
        public Vector3 Facing => transform.right * (Goofy ? -1f : 1f);
        /// <summary>
        /// Goes up by one every time the skater and board are rebuilt (a new look), and the frame that happened in:
        /// the replay keeps a copy of the rig, so it starts a new one (once the old parts are gone, the frame after).
        /// </summary>
        public int Version { get; private set; }
        public int BuiltFrame { get; private set; }
        /// <summary>The board's wheels (they spin round their axles, rig-local X).</summary>
        public IReadOnlyList<Transform> Wheels => board != null ? board.Wheels : null;
        /// <summary>How far the wheels have turned in all, degrees, not wrapped round (the replay spins them from it).</summary>
        public double WheelTurn { get; private set; }

        SkaterLook look;
        BodyDims dims;
        HumanBody human;
        float hipStand, hipCrouch;
        // the code-built body's mesh for each way round (it's built mirrored for goofy), made when first needed
        readonly Mesh[] bodyMeshes = new Mesh[2];
        bool switched;
        BoardBuilder.Parts board;

        // the rider-space skeleton
        readonly Transform[] pose = new Transform[RigBone.Count];
        Transform hips, spine, chest, head, hair;
        Transform thighF, shinF, footF, thighB, shinB, footB;
        Transform upperF, foreF, handF, upperB, foreB, handB;
        Vector3 hairRoot, hairRest;

        float crouch, lean, armsOut, grabBlend, look_, spinTwist, wallBend, manualW;
        int grab;
        // body flips and the coffin's lie-back as shown (degrees), eased toward what the Skater says
        float flipShown, lieShown;
        bool flipping, nollieFlip;
        float flipAmount, shoveAmount, wrapAmount, flipDuration, flipTime, flickDelay;
        float popTimer = 9f, pushTimer = 9f, wobbleTimer = 9f, turnTimer = 9f, wobbleSide, setup, setupNollie;
        // the legs as springs: squash is extra crouch soaking up a landing (or, negative, the legs snapping straight to
        // pop), tuck how far the board has come up toward the hips in the air
        float squash, squashVel, tuck, tuckVel;
        // Pushing: the foot touches down PushReach after the push, stays put on the ground for pushContact while the board
        // rolls on (pushTravel so far) and lifts off at pushLift. A push straight after the last one starts from where
        // the foot is, not from the board. pushFront: the front foot (rider space) pushes; pushW fades the push out.
        bool pushChained, pushFakie, pushFront;
        float pushContact = 0.25f, pushTravel, pushW, pushGround, pushTurn;
        Vector3 pushFrom, pushLift, lastPusher;
        float wheelSpeed, wheelAngle, slideYaw;
        float clock, idleTime, idle;
        // The body's own momentum against the board (m along it, + toward the nose): a push drives the hips on ahead of
        // the standing foot, which the board then catches up with; braking or a powerslide slows the board under them
        // and they carry on a little. The upper body tips with them.
        float inertia, inertiaVel, lastWheel;
        bool wheelKnown;
        // how far over the rider is folded to push, and how far the pushing knee is held pointing ahead, eased (a push
        // cut short by a pop doesn't snap the body upright or the knee round)
        float pushLean, kneeHeld;
        // standing with a foot down: the foot left on the board idly rolls it to and fro under it (m along the board)
        float fidget;
        Vector3 hairTip, hairVel;
        bool hairSnap = true;
        // The hands on their springs (rig-local, rider space, off where the pose puts them) and how fast they swing;
        // where each real shoulder was and how fast it was going (world); each hand last frame and its speed on the
        // board (rig-local), for the wrists.
        Vector3 swingF, swingB, swingVelF, swingVelB, shPrevF, shPrevB, shVelF, shVelB, handPrevF, handPrevB, handVelF, handVelB;
        int swingSettle = 2;
        float landTimer = 9f, openArms;
        RigState last = new RigState { Crouch = 0.1f, ArmsOut = 0.15f, Grind = -1, NearSide = 1, Rolling = true };

        // The board's pose (manuals, grinds, grab tweaks) as a rigid move in rider space: x → poseR·x + poseT.
        Quaternion poseR = Quaternion.identity;
        Vector3 poseT, rigOffset;
        // the ollie's tail snap, pivoting on the back (or front) wheels
        Quaternion popQ = Quaternion.identity;
        Vector3 popPivot;
        // The board turned about its long axis on its own, the feet staying level: upside down for a darkslide (darkRoll,
        // degrees), up on its edge for a primo (primoW 0..1, onto the rider-space side primoSide). flipRollNow: how far a
        // flip has rolled the board right now (a flip caught half way onto a rail goes on into a darkslide from there).
        float darkRoll, primoW, primoSide = 1f, flipRollNow;
        // A no comply: the front foot stepped off onto the ground (footDownW 0..1, set up for it), and the pop off it
        // (noComply, timed by popTimer; ncDown: how far down the foot already was).
        float footDownW, ncDown;
        bool noComply;

        public static SkaterRig Build(Transform skater, SkaterLook look)
        {
            var go = new GameObject("Rig");
            go.transform.SetParent(skater, false);
            var rig = go.AddComponent<SkaterRig>();
            rig.BoardPivot = rig.Joint("BoardPivot", rig.transform);
            rig.BuildSkeleton();
            rig.ApplyLook(look);
            return rig;
        }

        // ---------- events from the Skater ----------

        public void StartFlip(float flip, float shove, float wrap, float duration, bool nollie, bool pop)
        {
            if (pop)
            {
                popTimer = 0f;
                // the legs snap straight as the tail goes down
                squashVel = Mathf.Min(squashVel, -4.5f);
            }
            nollieFlip = nollie;
            flipping = duration > 0f;
            flipAmount = flip;
            shoveAmount = shove;
            wrapAmount = wrap;
            flipDuration = Mathf.Max(0.05f, duration);
            flipTime = 0f;
            // popped, the board only starts turning once the foot flicks it, a moment after the tail hits
            flickDelay = pop ? 0.05f : 0f;
        }

        /// <summary>The flip turned into a bigger one just after it started (kickflip → double kickflip).</summary>
        public void UpgradeFlip(float flip, float shove, float wrap, float duration, float elapsed)
        {
            flipping = duration > 0f;
            flipAmount = flip;
            shoveAmount = shove;
            wrapAmount = wrap;
            flipDuration = Mathf.Max(0.05f, duration);
            flipTime = elapsed;
        }

        public void EndFlip() => flipping = false;

        /// <summary>The flip in progress has the board about upside down (grip toward the ground).</summary>
        public bool BoardUpsideDown => flipping && Mathf.Abs(Mathf.DeltaAngle(flipRollNow, 180f)) < 90f;

        /// <summary>Caught onto a rail half way through a flip: the board turns on over from where the flip had it.</summary>
        public void RollFromFlip() => darkRoll = 180f + Mathf.DeltaAngle(180f, flipRollNow);

        /// <summary>
        /// A no comply's pop (just after StartFlip): the front foot pushes off the ground it stepped onto and comes back
        /// onto the board as the back foot pops it up.
        /// </summary>
        public void StartNoComply()
        {
            noComply = true;
            ncDown = footDownW;
            footDownW = 0f;
        }

        /// <summary>
        /// The pushing foot (rider space): the rider's own pushing foot in every stance. That's the back foot riding
        /// your natural way (the front one if you push mongo), and the other one riding switch, where the rig stands
        /// mirrored, so a goofy rider pushes with the left foot whether natural, switch or fakie.
        /// </summary>
        bool PushesWithFront => switched != (look != null && look.Mongo);

        /// <summary>
        /// A push: the foot touches down <see cref="PushReach"/> after this and pushes for <paramref name="contact"/>
        /// seconds (the Skater speeds the board up meanwhile), staying where it touched the ground as the board rolls on.
        /// </summary>
        public void Push(float contact)
        {
            bool fakie = last.Fakie, front = PushesWithFront;
            float recover = pushTimer - PushReach - pushContact;
            // still off the board from the last push (the same foot, the same way): swing it forward again from there
            pushChained = recover >= 0f && recover < PushRecover * 0.8f && fakie == pushFakie && front == pushFront;
            pushFrom = lastPusher;
            pushFakie = fakie;
            pushFront = front;
            pushContact = Mathf.Max(0.05f, contact);
            pushTravel = 0f;
            pushTimer = 0f;
        }

        /// <param name="wobble">0 for a clean landing, else how sketchy it was (sign = which way).</param>
        public void Land(float impact, float wobble)
        {
            // the knees give: the harder the landing, the deeper they bend before the legs spring back
            squashVel = Mathf.Max(squashVel, 0f) + Mathf.Clamp(impact * 3.4f, 3f, 16f);
            TrickLanded(impact);
            tuck = Mathf.Min(tuck, 0.04f);
            tuckVel = 0f;
            landTimer = 0f;
            if (Mathf.Abs(wobble) > 0.01f)
            {
                wobbleTimer = 0f;
                wobbleSide = Mathf.Clamp(wobble, -1f, 1f);
            }
        }

        /// <summary>
        /// Riding switch: the rider stands the other stance's way round (mirrored, like goofy for a regular rider).
        /// With <paramref name="turn"/> they hop and spin round onto it over the board; without, they were already
        /// standing that way (rolling fakie, the board turned round under them) and only their posture changes.
        /// </summary>
        public void SetSwitch(bool on, bool turn)
        {
            if (on == switched) return;
            switched = on;
            Goofy = look.Goofy != on;
            if (human == null) UseBodyMesh();
            // mirrored and turned round the pose is the same rider facing the same way, so the head keeps looking
            // where it was; a push in progress stops
            look_ = -look_;
            pushTimer = 9f;
            pushChained = false;
            pushW = 0f;
            turnTimer = turn ? 0f : 9f;
            // the real body is now mirrored the other way: the hands start swinging afresh
            StillHands();
        }

        void StillHands()
        {
            swingF = swingB = swingVelF = swingVelB = handVelF = handVelB = Vector3.zero;
            swingSettle = 2;
        }

        public void ResetPose()
        {
            flipping = false;
            grabBlend = 0f;
            darkRoll = primoW = footDownW = ncDown = flipRollNow = 0f;
            noComply = false;
            popTimer = pushTimer = wobbleTimer = turnTimer = landTimer = 9f;
            setup = setupNollie = 0f;
            squash = squashVel = tuck = tuckVel = pushW = openArms = 0f;
            mcTrickW = mcAirT = mcImpact = 0f;
            mcTrickClip = null;
            mcHard = mcTrickMirror = mcAirMirror = false;
            mcHoldT = 0f;
            mcHolding = mcHoldFromAir = mcWasAir = false;
            StillHands();
            pushChained = false;
            poseR = Quaternion.identity;
            poseT = rigOffset = Vector3.zero;
            slideYaw = wheelSpeed = 0f;
            flipShown = lieShown = 0f;
            idleTime = idle = 0f;
            inertia = inertiaVel = fidget = pushLean = kneeHeld = 0f;
            wheelKnown = false;
            hairSnap = true;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>A point to frame in the customise screen (world).</summary>
        public Vector3 FocusPoint(int focus)
        {
            switch (focus)
            {
                case 1: return Bones[RigBone.Head].position + transform.up * (0.08f * dims.K);
                case 2: return Bones[RigBone.Chest].position + transform.up * (0.02f * dims.K);
                case 3: return transform.TransformPoint(0f, 0.55f * dims.K, 0f);
                case 4: return transform.TransformPoint(0f, 0.1f, 0f);
                case 5: return BoardPivot.position;
                default: return transform.TransformPoint(0f, 0.92f * dims.K, 0f);
            }
        }

        // ---------- building ----------

        Transform Joint(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        void BuildSkeleton()
        {
            // rider-space pose (hidden)
            hips = Joint("PoseHips", transform);
            spine = Joint("PoseSpine", hips);
            chest = Joint("PoseChest", spine);
            head = Joint("PoseHead", chest);
            hair = Joint("PoseHair", head);
            thighF = Joint("PoseThighF", transform);
            shinF = Joint("PoseShinF", transform);
            footF = Joint("PoseFootF", transform);
            thighB = Joint("PoseThighB", transform);
            shinB = Joint("PoseShinB", transform);
            footB = Joint("PoseFootB", transform);
            upperF = Joint("PoseUpperArmF", transform);
            foreF = Joint("PoseForeArmF", transform);
            handF = Joint("PoseHandF", transform);
            upperB = Joint("PoseUpperArmB", transform);
            foreB = Joint("PoseForeArmB", transform);
            handB = Joint("PoseHandB", transform);
            Transform[] p =
            {
                hips, spine, chest, head, thighF, shinF, footF, thighB, shinB, footB,
                upperF, foreF, handF, upperB, foreB, handB, hair,
            };
            for (int i = 0; i < RigBone.Count; i++) pose[i] = p[i];

            // the bones the mesh is skinned to (and the ragdoll copies)
            Bones = new Transform[RigBone.Count];
            for (int i = 0; i < RigBone.Count; i++) Bones[i] = Joint(RigBone.Names[i], transform);

            int sHips = AddSegment("Hips", RigBone.Hips, -1, 11f, false);
            int sSpine = AddSegment("Spine", RigBone.Spine, sHips, 20f, false, 35f);
            int sHead = AddSegment("Head", RigBone.Head, sSpine, 5f, false, 30f);
            int sThighF = AddSegment("ThighF", RigBone.ThighF, sHips, 8f, true, 60f);
            int sShinF = AddSegment("ShinF", RigBone.ShinF, sThighF, 4f, true, 60f);
            int sFootF = AddSegment("FootF", RigBone.FootF, sShinF, 1f, false, 30f);
            int sThighB = AddSegment("ThighB", RigBone.ThighB, sHips, 8f, true, 60f);
            int sShinB = AddSegment("ShinB", RigBone.ShinB, sThighB, 4f, true, 60f);
            int sFootB = AddSegment("FootB", RigBone.FootB, sShinB, 1f, false, 30f);
            int sUpperF = AddSegment("UpperArmF", RigBone.UpperF, sSpine, 2.5f, true, 60f);
            int sForeF = AddSegment("ForeArmF", RigBone.ForeF, sUpperF, 1.8f, true, 60f);
            int sUpperB = AddSegment("UpperArmB", RigBone.UpperB, sSpine, 2.5f, true, 60f);
            int sForeB = AddSegment("ForeArmB", RigBone.ForeB, sUpperB, 1.8f, true, 60f);

            BoneSegment = new int[RigBone.Count];
            BoneSegment[RigBone.Hips] = sHips;
            BoneSegment[RigBone.Spine] = sSpine;
            BoneSegment[RigBone.Chest] = sSpine;
            BoneSegment[RigBone.Head] = sHead;
            BoneSegment[RigBone.Hair] = sHead;
            BoneSegment[RigBone.ThighF] = sThighF;
            BoneSegment[RigBone.ShinF] = sShinF;
            BoneSegment[RigBone.FootF] = sFootF;
            BoneSegment[RigBone.ThighB] = sThighB;
            BoneSegment[RigBone.ShinB] = sShinB;
            BoneSegment[RigBone.FootB] = sFootB;
            BoneSegment[RigBone.UpperF] = sUpperF;
            BoneSegment[RigBone.ForeF] = sForeF;
            BoneSegment[RigBone.HandF] = sForeF;
            BoneSegment[RigBone.UpperB] = sUpperB;
            BoneSegment[RigBone.ForeB] = sForeB;
            BoneSegment[RigBone.HandB] = sForeB;

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(transform, false);
            Body = bodyGo.AddComponent<SkinnedMeshRenderer>();
            Body.sharedMaterial = LookMaterials.Body();
            Body.bones = Bones;
            Body.rootBone = Bones[RigBone.Hips];
            Body.localBounds = new Bounds(new Vector3(0f, 0.25f, 0f), new Vector3(2.4f, 2.6f, 2.4f));
            Body.updateWhenOffscreen = false;
        }

        int AddSegment(string name, int bone, int parent, float mass, bool capsule, float swing = 45f)
        {
            Segments.Add(new Segment { Name = name, T = Bones[bone], Parent = parent, Mass = mass, Capsule = capsule, Swing = swing });
            return Segments.Count - 1;
        }

        /// <summary>Rebuilds the body and the board for a new look (and stance).</summary>
        public void ApplyLook(SkaterLook l)
        {
            look = l.Clone();
            Goofy = look.Goofy != switched;
            Vector3 savedPos = transform.localPosition;
            Quaternion savedRot = transform.localRotation;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            // a real person brings their own proportions, and the skeleton takes them on
            if (human != null) human.Destroy();
            human = look.Person > 0
                ? HumanBody.Create(transform, look.Person - 1, Wardrobe.HeightScale[look.Height], Body.gameObject.layer)
                : null;
            dims = human != null ? human.Dims : BodyDims.For(look);
            float boardTop = PivotY + GripTop;
            hipStand = boardTop + dims.Ankle + dims.LegLength * 0.985f + dims.HipsUp;
            hipCrouch = boardTop + dims.Ankle + dims.LegLength * 0.56f + dims.HipsUp;
            SizeSegments();

            // ----- body: pose the skeleton in its bind pose, build the mesh against it (a real person has their own) -----
            BindJoints j = PlaceBindPose();
            CopyPose();
            for (int i = 0; i < bodyMeshes.Length; i++)
            {
                if (bodyMeshes[i] != null) Destroy(bodyMeshes[i]);
                bodyMeshes[i] = null;
            }
            if (human == null) BuildBodyMesh(j);
            Body.sharedMesh = human == null ? bodyMeshes[Goofy ? 1 : 0] : null;
            Body.enabled = human == null;
            transform.localPosition = savedPos;
            transform.localRotation = savedRot;

            // ----- board -----
            if (board != null)
                foreach (Object o in board.Owned)
                    if (o != null) Destroy(o);
            for (int i = BoardPivot.childCount - 1; i >= 0; i--)
            {
                GameObject ch = BoardPivot.GetChild(i).gameObject;
                ch.SetActive(false);
                Destroy(ch);
            }
            board = BoardBuilder.Build(BoardPivot, look);
            Version++;
            BuiltFrame = Time.frameCount;

            hairSnap = true;
            Animate(0f, last);
        }

        // The code-built body for the way round the rider stands now, skinned to the bones in their bind pose.
        void BuildBodyMesh(BindJoints j)
        {
            Mesh mesh = BodyBuilder.Build(look, dims, j, Goofy);
            var bind = new Matrix4x4[RigBone.Count];
            for (int i = 0; i < RigBone.Count; i++)
                bind[i] = Matrix4x4.TRS(Bones[i].localPosition, Bones[i].localRotation, Vector3.one).inverse;
            mesh.bindposes = bind;
            bodyMeshes[Goofy ? 1 : 0] = mesh;
        }

        // Switching stance mid-ride: the code-built body's mesh for the other way round, built the first time.
        void UseBodyMesh()
        {
            int k = Goofy ? 1 : 0;
            if (bodyMeshes[k] == null)
            {
                Vector3 savedPos = transform.localPosition;
                Quaternion savedRot = transform.localRotation;
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                BindJoints j = PlaceBindPose();
                CopyPose();
                BuildBodyMesh(j);
                transform.localPosition = savedPos;
                transform.localRotation = savedRot;
            }
            Body.sharedMesh = bodyMeshes[k];
        }

        void SizeSegments()
        {
            float k = dims.K, w = dims.W, hs = dims.Head;
            foreach (Segment s in Segments)
            {
                switch (s.Name)
                {
                    case "Hips": s.BoxCenter = new Vector3(0f, -0.04f * k, 0f); s.BoxSize = new Vector3(0.2f, 0.2f, 0.34f) * k * w; break;
                    case "Spine": s.BoxCenter = new Vector3(0f, 0.2f * k, 0f); s.BoxSize = new Vector3(0.22f * w, 0.46f, 0.36f * w) * k; break;
                    case "Head": s.BoxCenter = new Vector3(0f, 0.08f, 0f) * hs; s.BoxSize = new Vector3(0.21f, 0.25f, 0.17f) * hs; break;
                    case "FootF":
                    case "FootB": s.BoxCenter = new Vector3(0.07f, -0.035f, 0f) * dims.Foot; s.BoxSize = new Vector3(0.3f, 0.09f, 0.11f) * dims.Foot; break;
                    case "ThighF":
                    case "ThighB": s.Length = dims.Thigh; s.Width = 0.15f * w; break;
                    case "ShinF":
                    case "ShinB": s.Length = dims.Shin; s.Width = 0.12f * w; break;
                    case "UpperArmF":
                    case "UpperArmB": s.Length = dims.UpperArm; s.Width = 0.1f * w; break;
                    case "ForeArmF":
                    case "ForeArmB": s.Length = dims.ForeArm + dims.Hand * 0.6f; s.Width = 0.08f * w; break;
                }
            }
        }

        // Standing on the ground (soles at y = 0), arms hanging a little out, elbows and knees nearly straight.
        BindJoints PlaceBindPose()
        {
            BodyDims d = dims;
            hips.localPosition = new Vector3(0f, d.HipsY, 0f);
            hips.localRotation = Quaternion.identity;
            spine.localPosition = new Vector3(0f, d.SpineUp, 0f);
            spine.localRotation = Quaternion.identity;
            chest.localPosition = new Vector3(0f, d.ChestUp, 0f);
            chest.localRotation = Quaternion.identity;
            head.localPosition = new Vector3(0f, d.HeadUp - d.ChestUp, 0f);
            head.localRotation = Quaternion.identity;
            float hs = d.Head * Mathf.Lerp(1f, d.K, 0.3f);
            hairRoot = new Vector3(-0.1f, look.Hair == 5 ? 0.12f : 0.09f, 0f) * hs;
            hairRest = new Vector3(-0.25f, -1f, 0f).normalized;
            hair.localPosition = hairRoot;
            hair.localRotation = Quaternion.identity;

            Vector3 right = transform.right, fwd = transform.forward, up = transform.up;
            var j = new BindJoints();
            for (int s = -1; s <= 1; s += 2)
            {
                bool f = s > 0;
                Vector3 hip = hips.TransformPoint(0f, -d.HipsUp, d.HipHalf * s);
                Vector3 ankle = transform.TransformPoint(0f, d.Ankle, d.HipHalf * s);
                SolveLimb(f ? thighF : thighB, f ? shinF : shinB, hip, ankle, d.Thigh, d.Shin, right + fwd * (0.35f * s));
                Transform foot = f ? footF : footB;
                foot.SetPositionAndRotation(ankle, transform.rotation);

                Vector3 sh = chest.TransformPoint(0f, d.ShoulderY - d.ChestY, d.ShoulderHalf * s);
                Vector3 dir = (up * -1f + right * 0.12f + fwd * (0.2f * s)).normalized;
                Vector3 wrist = sh + dir * ((d.UpperArm + d.ForeArm) * 0.97f);
                Transform upper = f ? upperF : upperB, fore = f ? foreF : foreB, hand = f ? handF : handB;
                // the same elbow direction as relaxed arms (PoseArms), so the hands keep their palms in
                SolveLimb(upper, fore, sh, wrist, d.UpperArm, d.ForeArm, -right * 0.8f + fwd * (0.15f * s) - up * 0.3f);
                hand.SetPositionAndRotation(fore.TransformPoint(0f, -d.ForeArm, 0f), fore.rotation);

                Vector3 L(Transform t) => transform.InverseTransformPoint(t.position);
                if (f)
                {
                    j.HipF = transform.InverseTransformPoint(hip); j.KneeF = L(shinF); j.AnkleF = L(footF);
                    j.ShF = transform.InverseTransformPoint(sh); j.ElF = L(foreF); j.WrF = L(handF);
                }
                else
                {
                    j.HipB = transform.InverseTransformPoint(hip); j.KneeB = L(shinB); j.AnkleB = L(footB);
                    j.ShB = transform.InverseTransformPoint(sh); j.ElB = L(foreB); j.WrB = L(handB);
                }
            }
            j.Hips = transform.InverseTransformPoint(hips.position);
            j.Spine = transform.InverseTransformPoint(spine.position);
            j.Chest = transform.InverseTransformPoint(chest.position);
            j.Neck = new Vector3(0f, d.NeckY, 0f);
            j.Head = transform.InverseTransformPoint(head.position);
            j.HairRoot = transform.InverseTransformPoint(hair.position);
            return j;
        }

        // The rider-space pose onto the skinned bones (mirrored for goofy), the whole body turned by `turn` degrees
        // round the middle of the board and lifted `hop` (turning round to ride switch).
        void CopyPose(float turn = 0f, float hop = 0f)
        {
            Quaternion inv = Quaternion.Inverse(transform.rotation);
            Quaternion spin = Quaternion.Euler(0f, turn, 0f);
            for (int i = 0; i < RigBone.Count; i++)
            {
                Vector3 lp = transform.InverseTransformPoint(pose[i].position);
                Quaternion lr = inv * pose[i].rotation;
                if (Goofy)
                {
                    lp.x = -lp.x;
                    lr = QX * lr * QZ;
                }
                if (turn != 0f)
                {
                    lp = spin * lp;
                    lr = spin * lr;
                }
                lp.y += hop;
                Bones[i].localPosition = lp;
                Bones[i].localRotation = lr;
            }
            if (human != null) human.Pose(Bones, Goofy);
        }

        void OnDestroy()
        {
            if (human != null) human.Destroy();
        }

        // ---------- posing ----------

        static float Ease(float p) => p * p * (3f - 2f * p);
        // 0 before a, easing up to 1 at b
        static float Smooth(float a, float b, float t) => Ease(Mathf.Clamp01((t - a) / (b - a)));
        // 0 before a, up to 1 at b, back to 0 by c
        static float Bump(float t, float a, float b, float c) => Smooth(a, b, t) * (1f - Smooth(b, c, t));
        static Quaternion Yaw(float deg) => Quaternion.Euler(0f, deg, 0f);
        static Vector3 ZMirror(Vector3 v) => new Vector3(v.x, v.y, -v.z);

        // A damped spring pulling x toward target: w how stiff (rad/s), zeta the damping (1 settles without overshoot).
        static void Spring(ref float x, ref float v, float target, float w, float zeta, float dt)
        {
            if (dt <= 0f) return;
            dt = Mathf.Min(dt, 0.05f);
            int n = Mathf.CeilToInt(dt / 0.01f);
            float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                v += (-w * w * (x - target) - 2f * zeta * w * v) * h;
                x += v * h;
            }
        }

        // Where a rig-space point on the unposed board ends up.
        Vector3 Posed(Vector3 x) => poseR * (popPivot + popQ * (x - popPivot)) + poseT;

        // The ankle of a foot whose sole stands at `sole` (the point under the ankle) turned `flat`, tipped up onto the
        // ball of the foot (pitch < 0), back onto the heel (pitch > 0) or onto one edge (roll), pivoting there.
        Vector3 Ankle(Vector3 sole, Quaternion flat, float pitch, float roll)
        {
            float f = dims.Foot;
            var pivot = new Vector3((pitch < 0f ? BallX : HeelX) * f, 0f, (roll > 0f ? SoleHalf : -SoleHalf) * f);
            var ankle = new Vector3(0f, dims.Ankle, 0f);
            return sole + flat * (pivot + Quaternion.Euler(roll, 0f, pitch) * (ankle - pivot));
        }

        public void Animate(float dt, RigState s)
        {
            last = s;
            float st = Goofy ? -1f : 1f;
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 12f);
            float kPose = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 16f);
            clock += dt;
            if (s.Showroom == 1)
            {
                AnimateShowroom(dt, k);
                return;
            }

            // rider space: + lean is toward the toes, yaws turn the other way for goofy
            // (straight after a pop the legs come out of the crouch fast)
            float kc = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * (popTimer < 0.15f ? 28f : 12f));
            crouch = Mathf.Lerp(crouch, s.Crouch, kc);
            lean = Mathf.Lerp(lean, s.Lean * st, k);
            armsOut = Mathf.Lerp(armsOut, s.ArmsOut, k);
            float fakieSign = s.Fakie ? -1f : 1f;
            look_ = Mathf.Lerp(look_, (s.Fakie ? 65f : -65f) + fakieSign * lean * 18f, k * 0.6f);
            spinTwist = Mathf.Lerp(spinTwist, Mathf.Clamp(s.SpinRate * st * 0.05f, -28f, 28f), k);
            bool ollieSet = s.Windup && !s.WindupNollie, nollieSet = s.Windup && s.WindupNollie;
            setup = dt <= 0f ? (ollieSet ? 1f : 0f) : Mathf.MoveTowards(setup, ollieSet ? 1f : 0f, dt * (ollieSet ? 6f : 3f));
            setupNollie = dt <= 0f ? (nollieSet ? 1f : 0f) : Mathf.MoveTowards(setupNollie, nollieSet ? 1f : 0f, dt * (nollieSet ? 6f : 3f));
            if (s.Grab > 0) grab = s.Grab;
            grabBlend = dt <= 0f ? (s.Grab > 0 ? 1f : 0f) : Mathf.MoveTowards(grabBlend, s.Grab > 0 ? 1f : 0f, dt * 7f);
            // the board rolled over on its own: upside down (a darkslide), up on its edge (a primo); the front foot down
            // on the ground set for a no comply
            float darkWant = s.Grind == (int)GrindId.Darkslide ? 180f : 0f;
            darkRoll = dt <= 0f ? darkWant : Mathf.MoveTowards(darkRoll, darkWant, dt * 800f);
            if (s.Primo != 0) primoSide = s.Primo * st;
            primoW = dt <= 0f ? (s.Primo != 0 ? 1f : 0f) : Mathf.MoveTowards(primoW, s.Primo != 0 ? 1f : 0f, dt * 6.5f);
            footDownW = dt <= 0f ? (s.NoComplySet ? 1f : 0f) : Mathf.MoveTowards(footDownW, s.NoComplySet ? 1f : 0f, dt * 6f);
            if (noComply && (popTimer > 0.6f || s.Grind >= 0 || s.WallRide)) noComply = false;

            popTimer += dt;
            pushTimer += dt;
            wobbleTimer += dt;
            turnTimer += dt;
            landTimer += dt;

            // stopped for a moment, the pushing foot steps off onto the ground
            bool still = s.Rolling && Mathf.Abs(s.WheelSpeed) < 0.15f && s.Grind < 0 && s.Manual == 0 && s.Primo == 0 && !s.NoComplySet
                         && s.Showroom != 2;
            idleTime = still ? idleTime + dt : 0f;
            float idleWant = idleTime > 0.7f ? 1f : 0f;
            idle = dt <= 0f ? idleWant : Mathf.MoveTowards(idle, idleWant, dt * 2.5f);
            // and the foot left on the board idly rolls it to and fro a few centimetres
            float fidgetWas = fidget, fidgetWant = idle * (Mathf.PerlinNoise(clock * 0.3f, 8.2f) - 0.5f) * 0.14f;
            fidget = dt <= 0f ? fidgetWant : Mathf.Lerp(fidget, fidgetWant, 1f - Mathf.Exp(-dt * 4f));
            float fidgetSpeed = dt > 0f ? (fidget - fidgetWas) / dt : 0f;

            // ----- wheels roll, trucks steer (the board's own frame, physical) -----
            // (up on its edge for a primo, the wheels are off the ground too)
            wheelSpeed = s.Rolling && s.Primo == 0 ? s.WheelSpeed : Mathf.MoveTowards(wheelSpeed, 0f, dt * 1.5f);
            SpinWheels(dt, lean * st, fidgetSpeed);

            // ----- the board's pose: manual, grind or grab tweak -----
            Quaternion tR = Quaternion.identity;
            Vector3 tPivot = Vector3.zero, tShift = Vector3.zero, tOffset = Vector3.zero;
            if (s.Grind >= 0) GrindPose((GrindId)s.Grind, s.NearSide * (Goofy ? -1 : 1), out tR, out tPivot, out tOffset);
            else if (s.Manual == 1) { tR = Quaternion.Euler(-14f, 0f, 0f); tPivot = new Vector3(0f, 0f, -AxleZ); }
            else if (s.Manual == 2) { tR = Quaternion.Euler(16f, 0f, 0f); tPivot = new Vector3(0f, 0f, AxleZ); }
            else if (s.Grab > 0)
            {
                GrabTweak(s.Grab, out tR, out tShift);
                tPivot = new Vector3(0f, PivotY + 0.42f, 0f);
            }
            poseR = Quaternion.Slerp(poseR, tR, kPose);
            poseT = Vector3.Lerp(poseT, tPivot - tR * tPivot + tShift, kPose);
            rigOffset = Vector3.Lerp(rigOffset, tOffset, kPose);

            // sketchy landings wobble; powerslides kick the whole board (and rider) sideways (physical)
            float wob = wobbleTimer < WobbleTime ? Mathf.Sin(wobbleTimer * 26f) * (1f - wobbleTimer / WobbleTime) * wobbleSide : 0f;
            slideYaw = Mathf.Lerp(slideYaw, s.Powerslide * 80f, k * 0.9f);
            // Body flips turn the whole rider (and the board held under the feet) end over end round the board's long
            // axis, about the tucked body's middle; the coffin lies the rider back round the board (legs straight).
            // + rolls the head back toward the heels.
            float lieWant = grab == GrabBook.Coffin ? 70f * grabBlend : 0f;
            flipShown = dt <= 0f ? s.BodyFlip : Mathf.MoveTowardsAngle(flipShown, s.BodyFlip, dt * 1500f);
            lieShown = dt <= 0f ? lieWant : Mathf.MoveTowards(lieShown, lieWant, dt * 300f);
            Quaternion yawQ = Quaternion.Euler(0f, slideYaw + wob * 9f, 0f);
            Vector3 rollPivot = Vector3.zero;
            float roll = 0f;
            if (Mathf.Abs(Mathf.DeltaAngle(0f, flipShown)) > 0.01f)
            {
                roll = -flipShown * st;
                rollPivot = new Vector3(0f, 0.75f * dims.K, 0f);
            }
            else if (lieShown > 0.01f)
            {
                roll = lieShown * st;
                rollPivot = new Vector3(0f, PivotY, 0f);
            }
            Quaternion rollQ = Quaternion.AngleAxis(roll, Vector3.forward);
            transform.localPosition = rigOffset + rollPivot - rollQ * rollPivot;
            transform.localRotation = rollQ * yawQ;
            float bodyLean = lean + wob * st * 0.5f;
            float slideR = slideYaw * st;
            float arms = Mathf.Max(armsOut, wobbleTimer < WobbleTime ? 0.9f * (1f - wobbleTimer / WobbleTime) : 0f);

            // Rolling over the ground: a little road buzz through the board, soaked up by the legs, and the
            // slow sway of a body keeping its balance.
            float speed = Mathf.Abs(s.WheelSpeed);
            float buzz = s.Rolling && s.Grind < 0 ? Mathf.Clamp01(speed / 7f) : 0f;
            float jitter = (Mathf.PerlinNoise(clock * 21f, 0.37f) - 0.5f) * 0.007f * buzz;
            float sway = (Mathf.PerlinNoise(clock * 0.6f, 5.1f) - 0.5f) * 2f * (1f - idle);
            float swayFast = (Mathf.PerlinNoise(clock * 1.9f, 9.7f) - 0.5f) * 2f;

            // The body's momentum against the board. While the pushing foot is shoving, the push goes into the body
            // through that leg and the hips lead; otherwise whatever speeds the board up or slows it (a powerslide,
            // braking, a landing) acts on the board first and the body lags behind or carries on.
            float accel = 0f;
            if (s.Rolling && dt > 0f && wheelKnown) accel = Mathf.Clamp((s.WheelSpeed - lastWheel) / dt, -14f, 14f);
            wheelKnown = s.Rolling && dt > 0f;
            lastWheel = s.WheelSpeed;
            bool shoving = pushTimer >= PushReach && pushTimer < PushReach + pushContact;
            Spring(ref inertia, ref inertiaVel, shoving ? accel * 0.007f : -accel * 0.005f, 8f, 0.6f, dt);
            inertia = Mathf.Clamp(inertia, -0.08f, 0.08f);
            // Pushing, the rider's weight goes out over the side the foot pushes from (the heel side, mongo), and the
            // board rolls a little onto that edge while the foot's down.
            float shoveW = pushTimer < 9f ? Bump(pushTimer, PushReach * 0.4f, PushReach + pushContact * 0.4f, PushReach + pushContact + PushRecover * 0.6f) : 0f;
            float pushSide = pushFront == !pushFakie ? -1f : 1f;

            // ----- the legs as springs -----
            bool airborne = !s.Rolling && s.Grind < 0;
            float tuckWant = 0f;
            if (airborne)
            {
                // The board comes up under the feet and the knees come up with it, then the legs reach back down for
                // the ground just before it. Rolling off a drop without popping there's hardly any.
                float most = flipping || popTimer < 1.5f ? OllieTuck : 0.05f;
                tuckWant = most * Smooth(0.06f, 0.26f, s.LandIn);
            }
            Spring(ref tuck, ref tuckVel, tuckWant, 22f, 1f, dt);
            // squash bends the knees when a landing comes in, and springs back with a little give
            Spring(ref squash, ref squashVel, 0f, 13f, 0.7f, dt);

            // ----- board -----
            // the ollie: the back foot snaps the tail down so the nose comes up, then the front foot levels it
            float popPitch = (nollieFlip ? 1f : -1f) * 24f * Smooth(0f, 0.06f, popTimer) * (1f - Smooth(0.11f, 0.28f, popTimer));
            // a no comply's: with no front foot on it to level it, the board comes up steeper and stays up longer, up
            // toward the front knee
            float ncLift = 0f;
            if (noComply)
            {
                popPitch = -38f * Smooth(0f, 0.07f, popTimer) * (1f - Smooth(0.16f, 0.4f, popTimer));
                ncLift = 0.1f * Bump(popTimer, 0.03f, 0.15f, 0.42f);
            }
            popQ = Quaternion.Euler(popPitch, 0f, 0f);
            popPivot = new Vector3(0f, 0f, nollieFlip ? AxleZ : -AxleZ);
            float flipP = 0f, flipE = 0f;
            if (flipping)
            {
                flipTime += dt;
                flipP = Mathf.Clamp01(flipTime / flipDuration);
                // flicked, the board turns fast at once and slows as the feet come down to catch it
                float q = Mathf.Clamp01((flipTime - flickDelay) / Mathf.Max(0.05f, flipDuration - flickDelay));
                flipE = 1.5f * q - 0.5f * q * q * q;
                if (flipP >= 1f)
                {
                    flipping = false;
                    squashVel += 1.5f;   // caught: the feet stamp down on it
                }
            }
            float grabLift = grabBlend * 0.42f;
            float lift = Mathf.Max(tuck, grabLift) + ncLift;

            Quaternion leanQ = Quaternion.Euler(0f, 0f, -bodyLean * 9f + swayFast * buzz * 0.6f - pushSide * 3.5f * shoveW);
            Quaternion flipQ = Quaternion.identity;
            Vector3 wrapShift = Vector3.zero;
            if (flipping)
            {
                // an impossible wraps the board round the popping foot, end over end the way the pop tipped it
                Quaternion wrapQ = Quaternion.AngleAxis(wrapAmount * flipE * (nollieFlip ? 1f : -1f), Vector3.right);
                flipQ = Quaternion.AngleAxis(shoveAmount * flipE, Vector3.up) * Quaternion.AngleAxis(flipAmount * flipE, Vector3.forward)
                        * wrapQ;
                var around = new Vector3(0f, GripTop, nollieFlip ? -BackFoot.z : BackFoot.z);
                wrapShift = around - wrapQ * around;
            }
            flipRollNow = flipAmount * flipE;
            Quaternion poseQ = poseR * popQ;
            // Rolled over on its own (darkslide, primo): about the middle of the deck's thickness, so upside down the grip
            // lies where the underside was. Up on its edge it stands on that side's wheels, which stick out a little past
            // the deck, and the edge on top comes under the middle of the feet.
            float pe = Ease(primoW);
            float halfW = look != null ? Wardrobe.DeckWidthMetres[look.DeckWidth] * 0.5f : 0.105f;
            Quaternion boardRollQ = Quaternion.AngleAxis(darkRoll - 90f * primoSide * pe, Vector3.forward);
            var deckMid = new Vector3(0f, BoardBuilder.DeckBottom + BoardBuilder.DeckThick * 0.5f, 0f);
            float onEdge = halfW + 0.006f - deckMid.y;   // the board's origin above the ground, up on its edge
            // rolling over into a darkslide (or back out) it goes over on its edge, not through the rail, and the feet ride
            // up on the edge on top
            float darkA = darkRoll * Mathf.Deg2Rad;
            float darkEdge = halfW * Mathf.Abs(Mathf.Sin(darkA)) + BoardBuilder.DeckThick * 0.5f * (Mathf.Abs(Mathf.Cos(darkA)) - 1f);
            Vector3 rollShift = deckMid - boardRollQ * deckMid + Vector3.up * ((onEdge - PivotY) * pe + darkEdge);
            float feetUp = (onEdge + deckMid.y + halfW - PivotY - GripTop) * pe + 2f * darkEdge;   // the feet up on the edge on top
            Vector3 boardPos = Posed(new Vector3(0f, PivotY + lift + jitter, fidget)) + poseQ * (leanQ * (wrapShift + rollShift));
            Quaternion boardRot = poseQ * leanQ * flipQ * boardRollQ;
            SetBoard(boardPos, boardRot);

            // ----- feet follow the board's pop, tilt and grind angle, not its flips -----
            Vector3 feetRest = new Vector3(0f, PivotY + lift + jitter + feetUp, fidget);
            float su = Ease(setup), sn = Ease(setupNollie);
            Vector3 frontSpot = Vector3.Lerp(Vector3.Lerp(FrontFoot, OllieFront, su), ZMirror(OllieBack), sn);
            Vector3 backSpot = Vector3.Lerp(Vector3.Lerp(BackFoot, OllieBack, su), ZMirror(OllieFront), sn);
            float frontYaw = Mathf.Lerp(Mathf.Lerp(FrontYaw, OllieFrontYaw, su), -OllieBackYaw, sn);
            float backYaw = Mathf.Lerp(Mathf.Lerp(BackYaw, OllieBackYaw, su), -OllieFrontYaw, sn);
            float frontPitch = 0f, backPitch = 0f, frontRoll = 0f, backRoll = 0f;
            // upside down, the feet stand inboard of the trucks sticking up, nearly straight across
            float dw = Ease(Mathf.Clamp01(Mathf.Abs(darkRoll) / 180f));
            if (dw > 0.001f)
            {
                frontSpot = Vector3.Lerp(frontSpot, new Vector3(FrontFoot.x, GripTop, DarkFootZ), dw);
                backSpot = Vector3.Lerp(backSpot, new Vector3(BackFoot.x, GripTop, -DarkFootZ), dw);
                frontYaw = Mathf.Lerp(frontYaw, -10f, dw);
                backYaw = Mathf.Lerp(backYaw, 6f, dw);
            }
            // Popping, the other foot slides up the board on the side of the shoe, turning toward the nose, to level the nose
            // (the tail for a nollie), while the popping foot's ankle snaps the kick down.
            // (a no comply's front foot is down on the ground: no slide)
            float slide = noComply ? 0f : Smooth(0.02f, 0.13f, popTimer) * (1f - Smooth(0.24f, 0.5f, popTimer));
            float snap = Bump(popTimer, 0f, 0.03f, 0.12f);
            if (nollieFlip)
            {
                backSpot = Vector3.Lerp(backSpot, new Vector3(-0.03f, GripTop, -SlideZ), slide);
                backYaw = Mathf.Lerp(backYaw, DragYaw, slide);
                backRoll = -28f * slide;
                frontPitch = -14f * snap;
            }
            else
            {
                frontSpot = Vector3.Lerp(frontSpot, new Vector3(-0.03f, GripTop, SlideZ), slide);
                frontYaw = Mathf.Lerp(frontYaw, -DragYaw, slide);
                frontRoll = 28f * slide;
                backPitch = -14f * snap;
            }
            Vector3 front = Posed(feetRest + leanQ * frontSpot);
            Vector3 back = Posed(feetRest + leanQ * backSpot);
            Quaternion feetRot = poseQ * leanQ;

            // Grabs with the legs doing something else: a knee tucked up off the board, both feet on the tail (rocket),
            // or both feet off it altogether (no-foot, christ air), hanging under the rider.
            if (grabBlend > 0.001f && grab > 0)
            {
                GrabPose gp = GrabPoseOf(grab);
                float w = Ease(grabBlend);
                if (gp.Rocket) front = Vector3.Lerp(front, Posed(feetRest + leanQ * new Vector3(frontSpot.x, frontSpot.y, BackFoot.z + 0.13f)), w);
                front += gp.TuckF * w;
                if (gp.FeetOff > 0f)
                {
                    var under = new Vector3(0f, PivotY, 0f);
                    front = Vector3.Lerp(front, under + gp.OffF, w * gp.FeetOff);
                    back = Vector3.Lerp(back, under + gp.OffB, w * gp.FeetOff);
                }
            }

            // Flip tricks: the feet leave the board so it can turn under them, the front one flicking it off the corner
            // of the nose (off the heel side for a kickflip, with the heel off the toe side for a heelflip; the back foot
            // off the tail for a nollie) and the popping one scooping a shove-it round. They come back down on it to
            // catch it.
            if (flipping)
            {
                float tf = flipTime, ze = nollieFlip ? -1f : 1f;
                bool wraps = Mathf.Abs(wrapAmount) > 1f, kick = flipAmount > 0f;
                float off = Smooth(0.03f, 0.11f, tf) * (1f - Smooth(0.8f, 0.97f, flipP));
                float flick = Mathf.Abs(flipAmount) > 1f ? Bump(tf, 0.02f, 0.09f, 0.2f) : 0f;
                float scoop = Mathf.Abs(shoveAmount) > 1f ? Bump(tf, 0.01f, 0.07f, 0.18f) : 0f;
                // an impossible wraps round the popping foot, so that one stays on and the other gets well out of the way
                Vector3 flickOff = new Vector3(kick ? -0.13f : 0.14f, -0.02f, ze * 0.22f) * flick
                                   + new Vector3(0f, FlipClear * (wraps ? 2f : 1f), wraps ? ze * 0.1f : 0f) * off;
                Vector3 popOff = new Vector3(-Mathf.Sign(shoveAmount) * ze * 0.1f, 0f, -ze * 0.04f) * scoop
                                 + Vector3.up * (FlipClear * (wraps ? 0.15f : 0.85f) * off);
                // the toes hang a little once off the board; the flick is on the side of the shoe, or the heel
                float flickRoll = (kick ? 30f : -12f) * ze * flick, flickPitch = (kick ? 0f : 24f) * flick - 12f * off;
                if (nollieFlip)
                {
                    back += feetRot * flickOff;
                    front += feetRot * popOff;
                    backRoll += flickRoll;
                    backPitch += flickPitch;
                    frontPitch -= 12f * off;
                }
                else
                {
                    front += feetRot * flickOff;
                    back += feetRot * popOff;
                    frontRoll += flickRoll;
                    frontPitch += flickPitch;
                    backPitch -= 12f * off;
                }
            }

            // ----- a no comply: the front foot down on the ground beside the board, then back up onto it -----
            // Set up for it, the front foot steps off the heel side onto the ground. Popped, it pushes off the ground (the
            // body rising away from it) and comes back up onto the board as the back foot pops it up toward the knee.
            float ncW = Ease(footDownW);
            if (noComply)
                ncW = Mathf.Max(ncW, Mathf.Lerp(ncDown, 1f, Smooth(0f, 0.04f, popTimer)) * (1f - Smooth(0.07f, 0.3f, popTimer)));
            if (ncW > 0.001f)
            {
                // stepping off (and back on), the foot comes up over the board's edge
                front = Vector3.Lerp(front, NoComplyFoot, ncW) + Vector3.up * (Mathf.Sin(ncW * Mathf.PI) * 0.08f);
                frontYaw = Mathf.Lerp(frontYaw, NoComplyYaw, ncW);
            }

            // ----- standing still and pushing -----
            // Both are the rider's own pushing foot, whichever way they ride (PushesWithFront). With the foot at the back
            // of the way you're rolling (the back foot rolling forward, the front one fakie) it's an ordinary push from
            // the toe side, standing on the leading bolts. With the one at the front of it (riding switch, or fakie in
            // your natural stance) it's mongo: from the heel side, standing on the trailing bolts.
            float pushEnd = PushReach + pushContact + PushRecover;
            // the board leaving the ground (or a manual, or a powerslide) cuts a push short: the foot goes straight back
            // on (pushW fades it out)
            if (pushTimer < pushEnd && !(s.Rolling && s.Grind < 0 && s.Manual == 0 && s.Powerslide == 0f && s.Primo == 0)) pushTimer = 9f;
            bool pushing = pushTimer < pushEnd;
            pushW = pushing ? 1f : dt <= 0f ? 0f : Mathf.MoveTowards(pushW, 0f, dt * 9f);
            bool pf = pushing || pushW > 0f ? pushFront : PushesWithFront;
            float zs = (pushing || pushW > 0f) && pushFakie ? -1f : 1f;
            bool mongo = pf == zs > 0f;
            float sideX = mongo ? -1f : 1f;   // the side of the board the pushing foot goes down on
            Vector3 pFoot = pf ? front : back, pHome = pFoot, stFoot = pf ? back : front;
            float pYaw = pf ? frontYaw : backYaw, stYaw = pf ? backYaw : frontYaw, pGround = 0f, pPitch = 0f;
            float stZ = (pf ? backSpot : frontSpot).z;
            float turn = 0f;
            // standing still for a while, the pushing foot steps down beside the board, turned toward the nose
            if (idle > 0.001f)
            {
                float q = Ease(idle);
                var spot = new Vector3(mongo ? -0.26f : 0.24f, 0f, stZ + (mongo ? 0.22f : -0.25f) * zs);
                pFoot = Vector3.Lerp(pFoot, spot, q) + Vector3.up * (Mathf.Sin(q * Mathf.PI) * 0.1f);
                pYaw = Mathf.Lerp(pYaw, -55f * zs, q);
                pGround = q;
                turn = 0.85f * q;
            }

            // Pushing: the foot that stays on pivots to point the way you're rolling and takes the weight, bending to
            // let the other reach the ground. That one touches down beside it, stays where it touched down while the
            // board rolls on (the leg sweeping back, the faster you go the further), pushes off the ball of the foot and
            // lifts, the heel kicking up behind, then comes forward onto the board again (or down for the next push).
            float pushCrouch = 0f, armSwing = 0f;
            // While the pushing foot is down or swinging back up from behind, its knee points the way you're rolling,
            // whatever the foot is doing (turned back toward its spot on the board, the knee swung out sideways and
            // the leg folded like a flamingo's).
            float kneeHold = 0f;
            if (pushing)
            {
                float t = pushTimer, contactEnd = PushReach + pushContact;
                float tp = (pushChained ? 1f : Ease(Mathf.Clamp01(t / PushReach)))
                           * (1f - Smooth(pushEnd - PushRecover * 0.45f, pushEnd, t));
                turn = Mathf.Max(turn, tp);
                // it touches down beside the standing foot; mongo, well ahead of it (under the hips), and pushes back past it
                var plant = new Vector3(0.2f * sideX, 0f, stZ + (mongo ? 0.3f : -0.03f) * zs);
                Vector3 foot;
                float ground, down;
                if (t < PushReach)
                {
                    // reaching down beside the board, toes first
                    float q = Ease(t / PushReach);
                    foot = Vector3.Lerp(pushChained ? pushFrom : pFoot, plant, q) + Vector3.up * (Mathf.Sin(q * Mathf.PI) * (pushChained ? 0.05f : 0.07f));
                    ground = pushChained ? 1f : Mathf.Max(pGround, q);
                    pPitch = -16f * Mathf.Sin(q * Mathf.PI);
                    down = q;
                    pushTravel = 0f;
                    pushLift = plant;
                }
                else if (t < contactEnd)
                {
                    pushTravel += Mathf.Abs(s.WheelSpeed) * dt;
                    float u = (t - PushReach) / pushContact;
                    foot = plant - Vector3.forward * (zs * Mathf.Min(pushTravel, PushStroke));
                    ground = 1f;
                    pPitch = -36f * Smooth(0.45f, 1f, u);
                    down = 1f;
                    pushLift = foot;
                    kneeHold = 1f;
                }
                else
                {
                    // the heel kicks up high behind (the knee folding), then the foot swings forward over to the board
                    float q = (t - contactEnd) / PushRecover, e = Ease(q), r = 1f - e;
                    // (higher the faster the leg swept back: a slow push hardly lifts it)
                    Vector3 heelUp = pushLift + Vector3.up * Mathf.Lerp(0.2f, 0.4f, Mathf.Clamp01(speed / 6.5f)) - Vector3.forward * (0.06f * zs);
                    Vector3 over = pHome + Vector3.up * 0.22f;
                    foot = r * r * r * pushLift + 3f * r * r * e * heelUp + 3f * r * e * e * over + e * e * e * pHome;
                    ground = 1f - Ease(Mathf.Clamp01(q * 1.6f));
                    pPitch = -48f * (1f - Smooth(0.15f, 0.7f, q));
                    down = 1f - e;
                    kneeHold = 1f - Smooth(0.7f, 1f, q);
                }
                lastPusher = foot;
                pushGround = ground;
                pushTurn = tp;
                pFoot = foot;
                pGround = ground;
                // the pushing foot points the way you're rolling
                pYaw = Mathf.Lerp(pYaw, -88f * zs, tp);
                pushCrouch = 0.56f * down;
                armSwing = Mathf.Sin(Mathf.Clamp01((t - PushReach * 0.6f) / (pushContact + PushRecover * 0.4f)) * Mathf.PI);
            }
            else if (pushW > 0f)
            {
                // finished or cut short: back onto the board from wherever it got to
                float w = Ease(pushW);
                pFoot = Vector3.Lerp(pFoot, lastPusher, w);
                pGround = Mathf.Lerp(pGround, pushGround, w);
                pYaw = Mathf.Lerp(pYaw, -88f * zs, pushTurn * w);
                turn = Mathf.Max(turn, pushTurn * w);
            }
            float ease = 1f - Mathf.Exp(-dt * 14f);
            pushLean = dt <= 0f ? pushCrouch : Mathf.Lerp(pushLean, pushCrouch, ease);
            pushCrouch = pushLean;
            kneeHeld = dt <= 0f ? kneeHold : Mathf.Lerp(kneeHeld, kneeHold, ease);
            kneeHold = kneeHeld;
            // the foot that stays on pivots on its ball to point along the board, the way you're rolling
            float stYawNow = Mathf.Lerp(stYaw, (mongo ? -72f : -86f) * zs, turn);
            var ball = new Vector3(BallX * dims.Foot, 0f, 0f);
            stFoot += feetRot * (Yaw(stYaw) * ball - Yaw(stYawNow) * ball);
            float frontGround = 0f, backGround = 0f;
            if (pf)
            {
                front = pFoot; frontYaw = pYaw; frontGround = pGround; frontPitch += pPitch;
                back = stFoot; backYaw = stYawNow;
            }
            else
            {
                back = pFoot; backYaw = pYaw; backGround = pGround; backPitch += pPitch;
                front = stFoot; frontYaw = stYawNow;
            }
            frontGround = Mathf.Max(frontGround, ncW);

            // carving: heel-side the rider sits back into it, toe-side the knees drive forward
            float carveCrouch = Mathf.Max(0f, -bodyLean) * 0.16f + Mathf.Max(0f, bodyLean) * 0.08f;
            float c = Mathf.Clamp01(crouch + pushCrouch + grabBlend * 0.3f + squash + carveCrouch + (su + sn) * 0.05f - idle * 0.05f);
            float breath = Mathf.Sin(clock * Mathf.PI * 2f * 0.24f);

            // ----- body: the hips ride over wherever the board has been posed -----
            Vector3 boardShift = Posed(feetRest) - feetRest;
            float noseUp = (poseR * Vector3.forward).y;   // + when the nose is up (manual, 5-0 ...)
            float hipY = Mathf.Lerp(hipStand, hipCrouch, c) + Mathf.Max(grabLift * 0.25f, tuck * 0.15f) + boardShift.y * 0.8f + feetUp
                         + breath * (0.002f + idle * 0.003f) + jitter * 0.35f;
            // Weight a touch over the back foot, more so set up for an ollie (over the front one for a nollie); with a
            // foot off the board, over the one that's on it.
            // In a manual the weight is right over the truck that's down: back over the tail, or for a nose manual well
            // forward over the nose, the body tipping that way too, so the two read differently even from behind.
            int manualWant = s.Manual == 1 ? -1 : s.Manual == 2 ? 1 : 0;
            manualW = dt <= 0f ? manualWant : Mathf.MoveTowards(manualW, manualWant, dt * 6f);
            float hipZ = Mathf.Clamp(-noseUp * 0.42f, -0.2f, 0.2f) + boardShift.z * 0.5f + turn * 0.08f * (pf ? -1f : 1f) - 0.012f
                         - su * 0.04f + sn * 0.05f + manualW * 0.08f
                         // folded over to push, the hips sit back to balance the chest out over the front foot
                         - pushCrouch * 0.06f * zs;
            // the knees go forward over the toes as the rider sinks, so the hips go back over the heels to balance
            float hipX = bodyLean * 0.1f - c * 0.085f - grabBlend * 0.05f + boardShift.x * 0.6f - 0.02f + turn * 0.03f * sideX + sway * 0.01f;
            // Standing with a foot down, the weight's on that foot: the hips go over toward it and down until that leg is
            // nearly straight (the ground is lower than the board), so the knee on the board bends, and the pelvis drops
            // a little on the ground foot's side while the shoulders stay about level.
            float hipTilt = 0f;
            Vector3 tiltAxis = Vector3.forward;
            if (idle > 0.001f)
            {
                float q = Ease(idle);
                Vector3 onGround = pf ? front : back, onBoard = pf ? back : front;
                Vector3 weight = Vector3.Lerp(onBoard, onGround, 0.6f);
                hipX = Mathf.Lerp(hipX, weight.x, q * 0.75f);
                hipZ = Mathf.Lerp(hipZ, weight.z, q * 0.75f);
                float flat = Mathf.Max(0f, new Vector2(onGround.x - hipX, onGround.z - hipZ).magnitude - dims.HipHalf * 0.7f);
                float reach = dims.LegLength * 0.97f;
                float lowY = onGround.y + dims.Ankle + Mathf.Sqrt(Mathf.Max(reach * reach - flat * flat, 0.01f)) + dims.HipsUp;
                hipY = Mathf.Lerp(hipY, Mathf.Min(hipY, lowY), q);
                var toGround = new Vector3(onGround.x - onBoard.x, 0f, onGround.z - onBoard.z);
                if (toGround.sqrMagnitude > 1e-4f)
                {
                    tiltAxis = Vector3.Cross(Vector3.up, toGround.normalized);   // + tips the ground side down
                    hipTilt = 5f * q;
                }
            }
            // Set for a no comply, the weight goes over toward the foot on the ground, the hips down until that leg can
            // reach it.
            float fdw = Ease(footDownW);
            if (fdw > 0.001f)
            {
                Vector3 weight = Vector3.Lerp(back, front, 0.5f);
                hipX = Mathf.Lerp(hipX, weight.x, fdw * 0.6f);
                hipZ = Mathf.Lerp(hipZ, weight.z, fdw * 0.5f);
                float flat = Mathf.Max(0f, new Vector2(front.x - hipX, front.z - hipZ).magnitude - dims.HipHalf * 0.7f);
                float reach = dims.LegLength * 0.97f;
                float lowY = front.y + dims.Ankle + Mathf.Sqrt(Mathf.Max(reach * reach - flat * flat, 0.01f)) + dims.HipsUp;
                hipY = Mathf.Lerp(hipY, Mathf.Min(hipY, lowY), fdw);
            }
            hipZ += inertia;
            hips.localPosition = new Vector3(hipX, hipY, hipZ);
            // Pushing (or standing with a foot down) the hips and shoulders turn right round to face the way you're
            // rolling. Riding they stay a little open toward it (toward the tail rolling fakie), the chest turned more
            // than the hips, and lead into a carve.
            float open = (1f - turn) * fakieSign;
            // On a wall the board stands nearly upright, so the body would stick straight out from it like a flag: the
            // legs push out against the wall and the rider bends at the hips and waist back up, nearly upright (forward
            // over the toes for a frontside wall ride, back over the heels for a backside one).
            float wallWant = 0f;
            if (s.WallRide)
            {
                Vector3 sky = transform.InverseTransformDirection(Vector3.up);
                wallWant = Mathf.Atan2(sky.x * st, sky.y) * Mathf.Rad2Deg * 0.85f;
            }
            wallBend = Mathf.Lerp(wallBend, wallWant, k);
            float hipYaw = -turn * 62f * zs - 12f * open - slideR * 0.3f + bodyLean * 4f;
            // (tipped with the body's momentum against the board, hinged forward at the hips to push (most of a real
            // push's lean is there, not in the back), and the pelvis dropping toward a foot on the ground)
            float hinge = inertia * 110f + pushCrouch * 30f * zs;
            hips.localRotation = Quaternion.AngleAxis(hipTilt, tiltAxis) * Quaternion.AngleAxis(hinge, Vector3.right)
                                 * Quaternion.Euler(0f, hipYaw, -bodyLean * 14f + sway * 1.5f - wallBend * 0.35f);
            // set up for a pop the rider folds forward over the knees; pushing, right over (about 40° all told with
            // the hips' hinge, the chest out over the front foot and the head up to see ahead)
            float bend = (c - pushCrouch) * 26f + grabBlend * 28f + 6f + (su + sn) * 14f + pushCrouch * 55f;
            float spineYaw = -turn * 14f * zs - 8f * open + spinTwist * 0.4f + bodyLean * 5f;
            float chestYaw = -turn * 12f * zs - 10f * open + spinTwist * 0.6f - slideR * 0.15f + bodyLean * 9f;
            spine.localRotation = Quaternion.Euler(manualW * 9f, spineYaw, -bend * 0.6f - sway * 1.2f - wallBend * 0.35f);
            if (hipTilt > 0f)
            {
                // the spine takes most of the pelvis's tilt back out (rider space, brought into the hips' frame)
                Quaternion hl = hips.localRotation;
                spine.localRotation = Quaternion.Inverse(hl) * Quaternion.AngleAxis(-hipTilt * 0.8f, tiltAxis) * hl * spine.localRotation;
            }
            chest.localRotation = Quaternion.Euler(manualW * 7f, chestYaw, -bend * 0.4f - breath * (1.1f + idle * 1.2f) - wallBend * 0.3f);
            float headYaw = Mathf.Clamp(look_ - hipYaw - spineYaw - chestYaw + spinTwist * 0.6f, -85f, 85f);
            float headPitch = bend * 0.6f;
            if (idle > 0.001f)
            {
                headYaw += idle * (Mathf.PerlinNoise(clock * 0.25f, 3.1f) - 0.5f) * 80f;
                headPitch += idle * (Mathf.PerlinNoise(7.3f, clock * 0.21f) - 0.5f) * 22f;
            }
            head.localRotation = Quaternion.Euler(0f, headYaw, headPitch);

            Vector3 rideRight = transform.right, rideFwd = transform.forward, rideUp = transform.up;

            // legs: each foot flat on the board (or the ground), tipped onto its ball, heel or side
            Quaternion rootRot = transform.rotation;
            Quaternion flatF = Quaternion.Slerp(feetRot * Yaw(frontYaw), Yaw(frontYaw), frontGround);
            Quaternion flatB = Quaternion.Slerp(feetRot * Yaw(backYaw), Yaw(backYaw), backGround);
            PoseLegs(transform.TransformPoint(Ankle(front, flatF, frontPitch, frontRoll)), rootRot * flatF * Quaternion.Euler(frontRoll, 0f, frontPitch),
                transform.TransformPoint(Ankle(back, flatB, backPitch, backRoll)), rootRot * flatB * Quaternion.Euler(backRoll, 0f, backPitch),
                rideRight, rideFwd, KneeTurn(frontYaw - FrontYaw, -88f * zs - FrontYaw, pf ? kneeHold : 0f),
                KneeTurn(backYaw - BackYaw, -88f * zs - BackYaw, pf ? 0f : kneeHold));

            // ----- arms: relaxed, out for balance, swinging with a push, thrown up with a pop, or reaching for a grab -----
            Vector3 shF = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, dims.ShoulderHalf);
            Vector3 shB = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, -dims.ShoulderHalf);
            float side = dims.HipHalf + 0.13f * dims.K;
            // relaxed arms hang with the elbows a little bent, hands by the front of the thighs
            Vector3 relaxF = hips.TransformPoint(new Vector3(0.12f, -0.035f * dims.K, side));
            Vector3 relaxB = hips.TransformPoint(new Vector3(0.07f, -0.06f * dims.K, -side));
            // balancing: out along the board, a little below the shoulders and a touch in front, elbows soft
            Vector3 balF = chest.TransformPoint(new Vector3(0.1f, 0.07f * dims.K, 0.68f * dims.K));
            Vector3 balB = chest.TransformPoint(new Vector3(0.05f, 0.03f * dims.K, -0.68f * dims.K));
            // a flip or a landing brings them out too
            arms = Mathf.Max(arms, flipping ? 0.62f : 0f, 0.55f * (1f - Smooth(0.1f, 0.55f, landTimer)));
            Vector3 handFt = Vector3.Lerp(relaxF, balF, arms);
            Vector3 handBt = Vector3.Lerp(relaxB, balB, arms);
            // Setting up an ollie the rider folds over the knees and the arms hang down in front of them, loading up.
            // With the jump they swing up high, near the head, and open out wide, one toward the nose and one toward the
            // tail, staying open about shoulder height for balance until the landing.
            float load = Mathf.Max(su, sn) * (popTimer < 0.6f ? 1f - Smooth(0f, 0.12f, popTimer) : 1f);
            handFt = Vector3.Lerp(handFt, hips.TransformPoint(new Vector3(0.24f, -0.26f * dims.K, side - 0.02f)), load * 0.8f);
            handBt = Vector3.Lerp(handBt, hips.TransformPoint(new Vector3(0.2f, -0.24f * dims.K, -side + 0.02f)), load * 0.8f);
            openArms = dt <= 0f ? (airborne ? 1f : 0f) : Mathf.MoveTowards(openArms, airborne ? 1f : 0f, dt * (airborne ? 8f : 2.5f));
            if (openArms > 0.001f)
            {
                // the pop throws the front arm up and forward toward the nose, the back one out behind and lower
                float thrown = Bump(popTimer, 0f, 0.08f, 0.28f);
                Vector3 openF = chest.TransformPoint(new Vector3(0.1f + 0.14f * thrown, (0.17f + 0.22f * thrown) * dims.K, (0.68f - 0.08f * thrown) * dims.K));
                Vector3 openB = chest.TransformPoint(new Vector3(0.05f - 0.06f * thrown, (0.14f + 0.08f * thrown) * dims.K, -0.68f * dims.K));
                float o = Ease(openArms);
                handFt = Vector3.Lerp(handFt, openF, o);
                handBt = Vector3.Lerp(handBt, openB, o);
            }
            // spinning, the arms lead the way round
            if (Mathf.Abs(spinTwist) > 0.1f)
            {
                Quaternion leadQ = Quaternion.AngleAxis(spinTwist * 0.9f, rideUp);
                Vector3 mid = chest.position;
                handFt = mid + leadQ * (handFt - mid);
                handBt = mid + leadQ * (handBt - mid);
            }
            // a sketchy landing: the arms wheel round to catch the balance
            if (wobbleTimer < WobbleTime)
            {
                float a = wobbleTimer * 15f * Mathf.Sign(wobbleSide), r = 0.17f * Mathf.Abs(wobbleSide) * (1f - wobbleTimer / WobbleTime);
                Vector3 wheel = (rideRight * (Mathf.Cos(a) - 1f) + rideUp * Mathf.Sin(a)) * r;
                handFt += wheel;
                handBt += wheel;
            }
            // balancing a manual or a grind, the arms see-saw and sway a little, catching it
            if (s.Manual > 0 || s.Grind >= 0)
            {
                float see = (Mathf.PerlinNoise(clock * 0.8f, 2.3f) - 0.5f) * 0.22f * arms;
                float fore = (Mathf.PerlinNoise(4.7f, clock * 0.7f) - 0.5f) * 0.14f * arms;
                handFt += rideUp * see + rideRight * fore;
                handBt += -rideUp * see + rideRight * fore;
            }
            // counterbalance the lean, and swing the arm on the pushing leg's side the way you're rolling as the leg
            // sweeps back
            Vector3 counter = -rideRight * (bodyLean * 0.1f);
            Vector3 rolling = rideFwd * zs;
            // (wide, like running: the arms swing out to the sides as well, elbows bent)
            Vector3 bigSwing = rolling * (armSwing * 0.34f) + rideRight * (armSwing * 0.16f * sideX) + rideUp * (armSwing * 0.12f);
            Vector3 smallSwing = -rolling * (armSwing * 0.2f) - rideRight * (armSwing * 0.1f * sideX) + rideUp * (armSwing * 0.04f);
            handFt += counter + (pf ? bigSwing : smallSwing);
            handBt += counter + (pf ? smallSwing : bigSwing);
            // the hands drift as the body balances, a little more the faster it goes
            float drift = (1f - grabBlend) * (0.6f + buzz * 0.4f);
            handFt += (rideUp * (Mathf.Sin(clock * 1.7f) * 0.01f) + rideRight * (sway * 0.025f) + rideFwd * (swayFast * buzz * 0.012f)) * drift;
            handBt += (rideUp * (Mathf.Sin(clock * 1.3f + 1f) * 0.01f) + rideRight * (sway * 0.03f) - rideFwd * (swayFast * buzz * 0.012f)) * drift;

            // The hands swing with the body: each hangs on its arm like a weight on a spring, and the shoulder's
            // acceleration throws it about (it trails as a push takes off, dips as you pop, floats as you fall and
            // flings down as you land). A grab holds on.
            if (dt <= 0f || dt > 0.1f) swingSettle = 2;
            Vector3 accF = ShoulderAccel(shF, ref shPrevF, ref shVelF, dt);
            Vector3 accB = ShoulderAccel(shB, ref shPrevB, ref shVelB, dt);
            if (swingSettle > 0 && dt > 0f) swingSettle--;
            Swing(ref swingF, ref swingVelF, accF, dt);
            Swing(ref swingB, ref swingVelB, accB, dt);
            float loose = 1f - grabBlend;
            handFt += transform.TransformVector(swingF) * loose;
            handBt += transform.TransformVector(swingB) * loose;
            if (grabBlend > 0.001f)
            {
                GrabPose gp = GrabPoseOf(grab);
                if ((gp.Hands & 1) != 0) handFt = Vector3.Lerp(handFt, transform.TransformPoint(boardPos + boardRot * gp.HandF), grabBlend);
                if ((gp.Hands & 2) != 0) handBt = Vector3.Lerp(handBt, transform.TransformPoint(boardPos + boardRot * gp.HandB), grabBlend);
                if (gp.Hands == 4)
                {
                    // arms folded across the chest
                    handFt = Vector3.Lerp(handFt, chest.TransformPoint(new Vector3(0.18f, 0.02f * dims.K, -0.06f * dims.K)), grabBlend);
                    handBt = Vector3.Lerp(handBt, chest.TransformPoint(new Vector3(0.18f, 0.05f * dims.K, 0.06f * dims.K)), grabBlend);
                }
                // the free arm (the back one) thrown out wide and up
                if (gp.ArmOut) handBt = Vector3.Lerp(handBt, chest.TransformPoint(new Vector3(0f, 0.3f * dims.K, -0.8f * dims.K)), grabBlend);
            }
            // how fast each hand is going on the board, for the wrists to flop with
            Vector3 hlF = transform.InverseTransformPoint(handFt), hlB = transform.InverseTransformPoint(handBt);
            if (dt > 0f && swingSettle == 0)
            {
                handVelF = Vector3.Lerp(handVelF, (hlF - handPrevF) / dt, 0.35f);
                handVelB = Vector3.Lerp(handVelB, (hlB - handPrevB) / dt, 0.35f);
            }
            else handVelF = handVelB = Vector3.zero;
            handPrevF = hlF;
            handPrevB = hlB;
            PoseArms(shF, handFt, shB, handBt, rideRight, rideFwd, rideUp, grabBlend > 0.5f ? grab : 0, Mathf.Max(arms, grabBlend, openArms),
                transform.TransformVector(handVelF) * loose, transform.TransformVector(handVelB) * loose);

            // a real skater's recorded hips, back, arms and knees over all that, riding along and pushing
            bool mocapOk = s.Rolling && s.Grind < 0 && s.Manual == 0 && s.Powerslide == 0f && !s.WallRide && s.Grab == 0
                           && grabBlend < 0.01f && su < 0.01f && sn < 0.01f && s.Crouch < 0.5f && s.Showroom == 0
                           && Mathf.Abs(s.BodyFlip) < 0.01f && turnTimer >= TurnTime && landTimer > 0.3f && wobbleTimer >= WobbleTime;
            ApplyMocap(dt, mocapOk, pushing, pf, zs, mongo, bodyLean);

            PoseHair(dt, s.WheelSpeed);
            // Turning round to ride switch: a hop, spinning the body (not the board) half a turn, chest first past the
            // way you're rolling. It starts where the rider was, the other way round from the new stance.
            float turnYaw = 0f, hop = 0f;
            if (turnTimer < TurnTime)
            {
                float p = turnTimer / TurnTime;
                turnYaw = (Goofy ? 180f : -180f) * (1f - Ease(p));
                hop = Mathf.Sin(p * Mathf.PI) * 0.13f;
            }
            CopyPose(turnYaw, hop);
        }

        // extra: the board rolling under the rider beyond the skater's own speed (standing, rolled to and fro), m/s
        void SpinWheels(float dt, float physicalLean, float extra = 0f)
        {
            if (board == null) return;
            float r = Wardrobe.WheelRadius[look.WheelSize];
            float turn = (wheelSpeed + extra) / r * Mathf.Rad2Deg * dt;
            WheelTurn += turn;
            wheelAngle = Mathf.Repeat(wheelAngle + turn, 360f);
            Quaternion spin = Quaternion.Euler(wheelAngle, 0f, 0f);
            foreach (Transform w in board.Wheels) w.localRotation = spin;
            board.TruckF.localRotation = Quaternion.Euler(0f, physicalLean * 9f, 0f);
            board.TruckB.localRotation = Quaternion.Euler(0f, -physicalLean * 9f, 0f);
        }

        // The board's rider-space pose onto the real board (mirrored for goofy: the deck is symmetric).
        void SetBoard(Vector3 pos, Quaternion rot)
        {
            if (Goofy)
            {
                pos.x = -pos.x;
                rot = new Quaternion(rot.x, -rot.y, -rot.z, rot.w);
            }
            BoardPivot.localPosition = pos;
            BoardPivot.localRotation = rot;
        }

        // how far a knee turns from where it points riding: with its foot, or held pointing along the way you're rolling
        static float KneeTurn(float foot, float along, float hold) => Mathf.Lerp(foot, along, hold);

        // turnF/turnB: how far each foot has turned from where it stands riding (degrees); the knee turns with it, over
        // the toes
        void PoseLegs(Vector3 ankF, Quaternion rotF, Vector3 ankB, Quaternion rotB, Vector3 rideRight, Vector3 rideFwd,
            float turnF = 0f, float turnB = 0f)
        {
            Vector3 hipF = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, dims.HipHalf));
            Vector3 hipB = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, -dims.HipHalf));
            Vector3 up = transform.up;
            SolveLimb(thighF, shinF, hipF, ankF, dims.Thigh, dims.Shin, Quaternion.AngleAxis(turnF * 0.8f, up) * (rideRight + rideFwd * 0.35f));
            SolveLimb(thighB, shinB, hipB, ankB, dims.Thigh, dims.Shin, Quaternion.AngleAxis(turnB * 0.8f, up) * (rideRight - rideFwd * 0.35f));
            // the IK may not reach: keep each foot on the end of its shin
            footF.SetPositionAndRotation(shinF.TransformPoint(0f, -dims.Shin, 0f), rotF);
            footB.SetPositionAndRotation(shinB.TransformPoint(0f, -dims.Shin, 0f), rotB);
        }

        // out = 0: arms hang, elbows pointing back; 1: held out along the board, elbows out and back. velF/velB: how fast
        // each hand is moving (world), which flops it at the wrist the other way.
        void PoseArms(Vector3 shF, Vector3 tF, Vector3 shB, Vector3 tB, Vector3 rideRight, Vector3 rideFwd, Vector3 rideUp, int grabbing,
            float out_, Vector3 velF = default, Vector3 velB = default)
        {
            float reach = dims.ForeArm;
            float wide = Mathf.Lerp(0.15f, 0.6f, out_);
            Vector3 hint = -rideRight * Mathf.Lerp(0.8f, 0.4f, out_) - rideUp * 0.3f;
            SolveLimb(upperF, foreF, shF, tF, dims.UpperArm, reach, hint + rideFwd * wide);
            SolveLimb(upperB, foreB, shB, tB, dims.UpperArm, reach, hint - rideFwd * wide);
            // wrists relaxed, a little cocked back; gripping the board, flexed toward it. A loose hand lags behind the
            // way the arm moves: + flex tips it toward the forearm's -X (the side the elbow bends to).
            float flexF = GrabsWithFront(grabbing) ? 25f : 8f + Mathf.Clamp(Vector3.Dot(velF, foreF.right) * 18f, -25f, 25f);
            float flexB = GrabsWithBack(grabbing) ? 25f : 8f + Mathf.Clamp(Vector3.Dot(velB, foreB.right) * 18f, -25f, 25f);
            handF.SetPositionAndRotation(foreF.TransformPoint(0f, -reach, 0f), foreF.rotation * Quaternion.Euler(0f, 0f, -flexF));
            handB.SetPositionAndRotation(foreB.TransformPoint(0f, -reach, 0f), foreB.rotation * Quaternion.Euler(0f, 0f, -flexB));
        }

        // How a point on the rider-space skeleton is accelerating, as a rig-local, rider-space vector. It's worked out
        // where the real body is (mirrored for goofy), so pulls across the board go the right way round. swingSettle
        // counts down the frames it needs after a reset or a jump in time: one to know where the point was, one to know
        // how fast it was going.
        Vector3 ShoulderAccel(Vector3 riderWorld, ref Vector3 prev, ref Vector3 vel, float dt)
        {
            Vector3 l = transform.InverseTransformPoint(riderWorld);
            if (Goofy) l.x = -l.x;
            Vector3 p = transform.TransformPoint(l);
            if (swingSettle > 1 || dt <= 0f)
            {
                prev = p;
                vel = Vector3.zero;
                return Vector3.zero;
            }
            Vector3 v = (p - prev) / dt;
            Vector3 a = swingSettle > 0 ? Vector3.zero : (v - vel) / dt;
            prev = p;
            vel = v;
            a = transform.InverseTransformDirection(a);
            if (Goofy) a.x = -a.x;
            // a pop or a landing changes the speed in a frame or two: don't let that snap the arms about
            return Vector3.ClampMagnitude(a, 150f);
        }

        // A hand on its spring (rider space, off where the pose puts it): the arm pulls it back (w, loosely damped) and
        // the shoulder's acceleration throws it the other way.
        static void Swing(ref Vector3 off, ref Vector3 vel, Vector3 acc, float dt)
        {
            if (dt <= 0f) return;
            const float w = 11f, zeta = 0.5f, give = 0.35f, most = 0.25f;
            dt = Mathf.Min(dt, 0.05f);
            int n = Mathf.CeilToInt(dt / 0.01f);
            float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                vel += (-w * w * off - 2f * zeta * w * vel - acc * give) * h;
                off += vel * h;
            }
            if (off.sqrMagnitude > most * most)
            {
                off = off.normalized * most;
                vel *= 0.5f;
            }
        }

        // A ponytail or long hair swings on a damped spring, worked out relative to the rig so riding along
        // doesn't blow it back; speed adds a little breeze.
        void PoseHair(float dt, float speed)
        {
            Vector3 anchor = transform.InverseTransformPoint(hair.position);
            Quaternion headL = Quaternion.Inverse(transform.rotation) * head.rotation;
            Vector3 rest = headL * hairRest;
            Vector3 want = (rest + Vector3.down * 0.7f + Vector3.back * (Mathf.Clamp(speed, -10f, 10f) * 0.03f)).normalized;
            const float len = 0.2f;
            if (hairSnap || dt <= 0f)
            {
                hairTip = anchor + want * len;
                hairVel = Vector3.zero;
                hairSnap = false;
            }
            else
            {
                float h = Mathf.Min(dt, 0.05f);
                hairVel += ((anchor + want * len - hairTip) * 90f - hairVel * 9f) * h;
                hairTip += hairVel * h;
                Vector3 d = hairTip - anchor;
                if (d.sqrMagnitude < 1e-6f) d = want;
                // keep it on its length, and from swinging round through the head
                d = Vector3.RotateTowards(rest, d.normalized, 70f * Mathf.Deg2Rad, 0f);
                hairTip = anchor + d * len;
            }
            Quaternion swing = Quaternion.FromToRotation(rest, (hairTip - anchor).normalized);
            hair.rotation = transform.rotation * swing * headL;
        }

        // Customising: standing on the ground beside the board, which is up on its tail in the front hand,
        // graphic facing out; breathing, shifting weight, looking around.
        void AnimateShowroom(float dt, float k)
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            slideYaw = 0f;
            flipping = false;
            grabBlend = 0f;
            idle = 1f;
            StillHands();
            wheelSpeed = 0f;
            SpinWheels(0f, 0f);
            float breath = Mathf.Sin(clock * Mathf.PI * 2f * 0.24f);
            float sway = Mathf.Sin(clock * 0.55f) * 0.5f + Mathf.Sin(clock * 0.21f) * 0.5f;

            // the board on its tail beside the front leg, leaning in, bottom toward the viewer
            Quaternion boardRot = Quaternion.AngleAxis(-14f, Vector3.right) * Quaternion.LookRotation(Vector3.up, Vector3.left);
            Vector3 tail = new Vector3(0f, BoardBuilder.DeckBottom + BoardBuilder.Kick(BoardBuilder.DeckHalfL), -BoardBuilder.DeckHalfL);
            Vector3 boardPos = new Vector3(0.05f, 0f, 0.37f * dims.K);
            boardPos.y = 0.004f - (boardRot * tail).y;
            SetBoard(boardPos, boardRot);

            // feet a little apart and turned out, weight drifting from one to the other
            Vector3 fF = new Vector3(-0.01f, 0f, 0.11f * dims.K), fB = new Vector3(-0.01f, 0f, -0.11f * dims.K);
            float hipY = dims.Ankle + dims.LegLength * 0.985f + dims.HipsUp + breath * 0.002f - Mathf.Abs(sway) * 0.006f;
            hips.localPosition = new Vector3(-0.01f, hipY, sway * 0.02f);
            hips.localRotation = Quaternion.Euler(0f, sway * 4f, sway * 3f);
            spine.localRotation = Quaternion.Euler(0f, 0f, 2f);
            chest.localRotation = Quaternion.Euler(0f, -sway * 3f, 1f - breath * 1.2f);
            float headYaw = (Mathf.PerlinNoise(clock * 0.2f, 1.7f) - 0.5f) * 50f;
            float headPitch = (Mathf.PerlinNoise(5.1f, clock * 0.17f) - 0.5f) * 14f - sway * 3f;
            head.localRotation = Quaternion.Euler(0f, headYaw, headPitch);

            Vector3 rideRight = transform.right, rideFwd = transform.forward, rideUp = transform.up;
            Quaternion rootRot = transform.rotation;
            PoseLegs(transform.TransformPoint(fF + Vector3.up * dims.Ankle), rootRot * Quaternion.Euler(0f, -12f, 0f),
                transform.TransformPoint(fB + Vector3.up * dims.Ankle), rootRot * Quaternion.Euler(0f, 12f, 0f), rideRight, rideFwd);

            Vector3 shF = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, dims.ShoulderHalf);
            Vector3 shB = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, -dims.ShoulderHalf);
            Vector3 nose = boardPos + boardRot * new Vector3(0f, BoardBuilder.DeckBottom + BoardBuilder.DeckThick, BoardBuilder.DeckHalfL - 0.02f);
            Vector3 handFt = transform.TransformPoint(nose + new Vector3(0.0f, 0.075f, -0.01f));
            Vector3 handBt = hips.TransformPoint(new Vector3(0.03f, -0.12f * dims.K, -(dims.HipHalf + 0.13f * dims.K)));
            PoseArms(shF, handFt, shB, handBt, rideRight, rideFwd, rideUp, 4, 0f);
            PoseHair(dt, 0f);
            CopyPose();
        }

        /// <summary>
        /// The board's angle on the rail for each grind, as a rotation about the point that's on the rail.
        /// <paramref name="s"/> is the side we came from (+1 toe side, rider space): smiths and crooked grinds hang
        /// toward it, feebles and overcrooks away from it. Nose/tail slides shift the whole rig so that end is on the rail.
        /// </summary>
        static void GrindPose(GrindId g, int s, out Quaternion r, out Vector3 pivot, out Vector3 offset)
        {
            r = Quaternion.identity;
            pivot = Vector3.zero;
            offset = Vector3.zero;
            Vector3 back = new Vector3(0f, GrindSink, -AxleZ), front = new Vector3(0f, GrindSink, AxleZ);
            switch (g)
            {
                case GrindId.FiveO: r = Quaternion.Euler(-10f, 0f, 0f); pivot = back; break;
                case GrindId.Nosegrind: r = Quaternion.Euler(10f, 0f, 0f); pivot = front; break;
                case GrindId.Smith: r = Quaternion.Euler(14f, 16f * s, -18f * s); pivot = back; break;
                case GrindId.Feeble: r = Quaternion.Euler(14f, -16f * s, 18f * s); pivot = back; break;
                case GrindId.Crooked: r = Quaternion.Euler(10f, -18f * s, 10f * s); pivot = front; break;
                case GrindId.Overcrook: r = Quaternion.Euler(10f, 18f * s, -10f * s); pivot = front; break;
                case GrindId.Willy: r = Quaternion.Euler(6f, 14f * s, -6f * s); pivot = back; break;
                case GrindId.Suski: r = Quaternion.Euler(6f, -14f * s, 6f * s); pivot = front; break;
                // a smith with the nose lifted out over the near side instead of hanging down
                case GrindId.Salad: r = Quaternion.Euler(-8f, 18f * s, -6f * s); pivot = back; break;
                // a willy turned over the far side
                case GrindId.Overwilly: r = Quaternion.Euler(8f, -20f * s, 10f * s); pivot = back; break;
                case GrindId.Noseslide: EndOnRail(0.31f, 5f, out r, out pivot, out offset); break;
                case GrindId.Tailslide: EndOnRail(-0.31f, -5f, out r, out pivot, out offset); break;
                case GrindId.Bluntslide: EndOnRail(-0.29f, -30f, out r, out pivot, out offset); break;
                case GrindId.Nosebluntslide: EndOnRail(0.29f, 30f, out r, out pivot, out offset); break;
            }
        }

        // Put the underside of the deck at z on the rail, tipped by pitch (+ = nose down).
        static void EndOnRail(float z, float pitch, out Quaternion r, out Vector3 pivot, out Vector3 offset)
        {
            pivot = new Vector3(0f, BoardBuilder.UnderY(z), z);
            r = Quaternion.Euler(pitch, 0f, 0f);
            offset = new Vector3(0f, SlideSink - pivot.y, -z);
        }

        /// <summary>
        /// How a grab looks, in rider space (+X the toe side, Z toward the nose): the board's tweak (a rotation about a
        /// point near the hips, plus a shift), which hand holds where on the board, and what the legs do.
        /// </summary>
        struct GrabPose
        {
            public Vector3 Tweak;          // euler: x tips the nose down, y turns it (a shifty), z lifts the toe edge
            public Vector3 Shift;
            public int Hands;              // 1 the front hand, 2 the back hand, 3 both, 4 none (crossed on the chest)
            public Vector3 HandF, HandB;   // where on the board (board space)
            public Vector3 TuckF;          // the front foot pulled up off the board toward the chest
            public float FeetOff;          // 0..1: both feet off the board, to OffF / OffB under the rider
            public Vector3 OffF, OffB;
            public bool Rocket;            // both feet on the tail
            public bool ArmOut;            // the free arm thrown out wide (christ air)
        }

        static readonly Vector3 ToeMid = new Vector3(0.1f, 0f, 0.02f), HeelMid = new Vector3(-0.1f, 0f, 0.04f);
        static readonly Vector3 Nose = new Vector3(0f, 0.02f, 0.34f), Tail = new Vector3(0f, 0.02f, -0.34f);
        static readonly Vector3 Tuck = new Vector3(0.05f, 0.28f, -0.06f);

        static GrabPose GrabPoseOf(int g)
        {
            var p = new GrabPose { Hands = 2, HandB = ToeMid, HandF = HeelMid };
            switch (g)
            {
                // the plain grabs
                case GrabBook.Indy: p.Tweak = new Vector3(0f, 0f, 8f); break;
                case GrabBook.Melon: p.Tweak = new Vector3(0f, 0f, -8f); p.Hands = 1; break;
                case GrabBook.TailGrab: p.Tweak = new Vector3(12f, 0f, 0f); p.HandB = Tail; break;
                case GrabBook.NoseGrab: p.Tweak = new Vector3(-12f, 0f, 0f); p.Hands = 1; p.HandF = Nose; break;
                case GrabBook.Mute: p.Tweak = new Vector3(0f, 0f, 16f); p.Hands = 1; p.HandF = new Vector3(0.1f, 0f, 0.12f); break;
                case GrabBook.Method:   // kicked out behind
                    p.Tweak = new Vector3(6f, 0f, -40f); p.Shift = new Vector3(-0.12f, 0.06f, -0.04f);
                    p.Hands = 1; p.HandF = new Vector3(-0.1f, 0f, 0.08f); break;
                case GrabBook.Crail: p.Tweak = new Vector3(-20f, 0f, 6f); p.HandB = new Vector3(0.08f, 0.02f, 0.3f); break;
                case GrabBook.Stalefish:
                    p.Tweak = new Vector3(0f, 0f, -20f); p.Shift = new Vector3(-0.05f, 0f, 0f);
                    p.HandB = new Vector3(-0.1f, 0f, -0.08f); break;

                // bones: the nose (tail) pushed down and out, so that leg straightens
                case GrabBook.Nosebone: p.Tweak = new Vector3(18f, 0f, 10f); p.Shift = new Vector3(0f, -0.08f, 0.1f); break;
                case GrabBook.Tailbone: p.Tweak = new Vector3(-18f, 0f, 10f); p.Shift = new Vector3(0f, -0.08f, -0.1f); break;
                case GrabBook.TuckKnee: p.Tweak = new Vector3(0f, 0f, 10f); p.TuckF = Tuck; break;
                case GrabBook.MuteNosebone:
                    p.Tweak = new Vector3(18f, 0f, 18f); p.Shift = new Vector3(0f, -0.08f, 0.1f);
                    p.Hands = 1; p.HandF = new Vector3(0.1f, 0f, 0.1f); break;
                case GrabBook.MuteTailbone:
                    p.Tweak = new Vector3(-18f, 0f, 18f); p.Shift = new Vector3(0f, -0.08f, -0.1f);
                    p.Hands = 1; p.HandF = new Vector3(0.1f, 0f, 0.06f); break;
                case GrabBook.MuteTuckKnee:
                    p.Tweak = new Vector3(0f, 0f, 16f); p.Hands = 1; p.HandF = new Vector3(0.1f, 0f, 0.02f); p.TuckF = Tuck; break;
                case GrabBook.StaleNosebone:
                    p.Tweak = new Vector3(18f, 0f, -20f); p.Shift = new Vector3(-0.05f, -0.08f, 0.1f);
                    p.HandB = new Vector3(-0.1f, 0f, -0.08f); break;
                case GrabBook.StaleTailbone:
                    p.Tweak = new Vector3(-18f, 0f, -20f); p.Shift = new Vector3(-0.05f, -0.08f, -0.1f);
                    p.HandB = new Vector3(-0.1f, 0f, -0.08f); break;
                case GrabBook.StaleTuckKnee:
                    p.Tweak = new Vector3(0f, 0f, -20f); p.Shift = new Vector3(-0.05f, 0f, 0f);
                    p.HandB = new Vector3(-0.1f, 0f, -0.08f); p.TuckF = Tuck; break;

                // melon's: tweaked out behind, legs locked straight, or both hands
                case GrabBook.BSTweak:
                    p.Tweak = new Vector3(0f, -25f, -35f); p.Shift = new Vector3(-0.15f, 0.04f, 0f); p.Hands = 1; break;
                case GrabBook.Stiffy: p.Tweak = new Vector3(0f, 0f, -10f); p.Shift = new Vector3(0f, -0.3f, 0f); p.Hands = 1; break;
                case GrabBook.DoubleGrab: p.Hands = 3; break;

                // method's: held out with the other arm spread, lying back with legs straight, or a boned method
                case GrabBook.ChristAir:
                    p.Tweak = new Vector3(-50f, 0f, -20f); p.Shift = new Vector3(-0.05f, 0.2f, 0.35f);
                    p.Hands = 1; p.HandF = new Vector3(0f, 0.02f, 0.2f); p.ArmOut = true;
                    p.FeetOff = 1f; p.OffF = new Vector3(0.02f, -0.05f, 0.1f); p.OffB = new Vector3(0.02f, -0.05f, -0.1f); break;
                case GrabBook.Coffin: p.Shift = new Vector3(0f, -0.4f, 0f); p.Hands = 4; break;
                case GrabBook.CrossBone:
                    p.Tweak = new Vector3(10f, 0f, -45f); p.Shift = new Vector3(-0.15f, -0.04f, -0.05f);
                    p.Hands = 1; p.HandF = new Vector3(-0.1f, 0f, 0.08f); break;

                // nose and tail: rocket (both hands on the nose, feet on the tail), shifties, no-foot
                case GrabBook.RocketAir:
                    p.Tweak = new Vector3(-65f, 0f, 0f); p.Shift = new Vector3(0.12f, 0.05f, 0f);
                    p.Hands = 3; p.HandF = new Vector3(-0.05f, 0.02f, 0.36f); p.HandB = new Vector3(0.05f, 0.02f, 0.36f);
                    p.Rocket = true; break;
                case GrabBook.FSShiftyNose: p.Tweak = new Vector3(-12f, 35f, 0f); p.Hands = 1; p.HandF = Nose; break;
                case GrabBook.BSShiftyNose: p.Tweak = new Vector3(-12f, -35f, 0f); p.Hands = 1; p.HandF = Nose; break;
                case GrabBook.FSShiftyTail: p.Tweak = new Vector3(12f, 35f, 0f); p.HandB = Tail; break;
                case GrabBook.BSShiftyTail: p.Tweak = new Vector3(12f, -35f, 0f); p.HandB = Tail; break;
                case GrabBook.NoFootAir:
                    p.Shift = new Vector3(0.12f, 0.12f, 0f); p.Hands = 3; p.HandF = new Vector3(0f, 0.02f, 0.3f); p.HandB = new Vector3(0f, 0.02f, -0.3f);
                    p.FeetOff = 1f; p.OffF = new Vector3(-0.1f, -0.1f, 0.35f); p.OffB = new Vector3(-0.1f, -0.1f, -0.35f); break;
            }
            return p;
        }

        static void GrabTweak(int g, out Quaternion r, out Vector3 shift)
        {
            GrabPose p = GrabPoseOf(g);
            r = Quaternion.Euler(p.Tweak);
            shift = p.Shift;
        }

        static bool GrabsWithFront(int g) => g > 0 && (GrabPoseOf(g).Hands & 1) != 0;
        static bool GrabsWithBack(int g) => g > 0 && (GrabPoseOf(g).Hands & 2) != 0;

        static void SolveLimb(Transform upper, Transform lower, Vector3 root, Vector3 target, float a, float b, Vector3 hint)
        {
            Vector3 d = target - root;
            float dist = Mathf.Clamp(d.magnitude, 0.05f, a + b - 0.001f);
            Vector3 dir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.down;
            float cosA = Mathf.Clamp((a * a + dist * dist - b * b) / (2f * a * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 bend = Vector3.ProjectOnPlane(hint, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(Vector3.forward, dir);
            bend.Normalize();
            Vector3 mid = root + dir * (a * cosA) + bend * (a * sinA);
            Vector3 end = root + dir * dist;
            upper.SetPositionAndRotation(root, Aim(mid - root, bend));
            lower.SetPositionAndRotation(mid, Aim(end - mid, bend));
        }

        // Limbs hang along local -Y, so point -Y down the bone.
        static Quaternion Aim(Vector3 bone, Vector3 front)
        {
            Vector3 down = bone.normalized;
            Vector3 side = Vector3.Cross(front, down);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(Vector3.forward, down);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(Vector3.right, down);
            return Quaternion.LookRotation(side.normalized, -down);
        }
    }
}
