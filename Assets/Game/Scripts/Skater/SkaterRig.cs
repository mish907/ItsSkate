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
    public class SkaterRig : MonoBehaviour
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
        }

        /// <summary>How far the rig's origin sits below a rail's top while grinding on the trucks.</summary>
        public const float GrindSink = 0.03f;
        /// <summary>... and while sliding on the deck.</summary>
        public const float SlideSink = BoardBuilder.PivotY + BoardBuilder.DeckBottom;

        const float PivotY = BoardBuilder.PivotY, AxleZ = BoardBuilder.AxleZ;
        const float GripTop = BoardBuilder.DeckBottom + BoardBuilder.DeckThick + 0.002f;
        const float PushTime = 0.6f, WobbleTime = 0.6f, TurnTime = 0.32f;
        // where the shoes stand on the board (rider space), and how they're turned: the front foot over the
        // front bolts angled toward the nose, the back foot across the back bolts
        static readonly Vector3 FrontFoot = new Vector3(-0.045f, GripTop, 0.19f);
        static readonly Vector3 BackFoot = new Vector3(-0.04f, GripTop, -0.2f);
        const float FrontYaw = -32f, BackYaw = 4f;
        // set up for an ollie: the ball of the back foot on the tail, the front foot just behind the front bolts
        static readonly Vector3 OllieFront = new Vector3(-0.035f, GripTop, 0.09f);
        static readonly Vector3 OllieBack = new Vector3(-0.025f, GripTop + BoardBuilder.Kick(0.3f), -0.3f);
        const float OllieFrontYaw = -50f, OllieBackYaw = -8f;
        // standing still, the back foot rests on the ground beside the board
        static readonly Vector3 IdleSpot = new Vector3(0.24f, 0f, -0.06f);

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

        float crouch, lean, armsOut, grabBlend, look_, spinTwist;
        int grab;
        bool flipping, nollieFlip;
        float flipAmount, shoveAmount, wrapAmount, flipDuration, flipTime;
        float popTimer = 9f, pushTimer = 9f, landTimer = 9f, wobbleTimer = 9f, turnTimer = 9f, landSquash, wobbleSide, setup;
        // a push straight after the last one starts from where the foot is, not from the board
        bool pushChained, pushFakie;
        Vector3 pushFrom, lastPusher;
        float lastPusherGround;
        float wheelSpeed, wheelAngle, slideYaw;
        float clock, idleTime, idle;
        Vector3 hairTip, hairVel;
        bool hairSnap = true;
        RigState last = new RigState { Crouch = 0.1f, ArmsOut = 0.15f, Grind = -1, NearSide = 1, Rolling = true };

        // The board's pose (manuals, grinds, grab tweaks) as a rigid move in rider space: x → poseR·x + poseT.
        Quaternion poseR = Quaternion.identity;
        Vector3 poseT, rigOffset;
        // the ollie's tail snap, pivoting on the back (or front) wheels
        Quaternion popQ = Quaternion.identity;
        Vector3 popPivot;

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
            if (pop) popTimer = 0f;
            nollieFlip = nollie;
            flipping = duration > 0f;
            flipAmount = flip;
            shoveAmount = shove;
            wrapAmount = wrap;
            flipDuration = Mathf.Max(0.05f, duration);
            flipTime = 0f;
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
        public void Push()
        {
            if (pushTimer < PushTime * 0.75f) return;
            // Rolling fakie (tail first) the front foot pushes instead, toward the nose: always the foot at the back of
            // the way you're going.
            bool fakie = last.Fakie;
            // still off the board from the last push (with the same foot): swing it forward again from there
            pushChained = pushTimer < PushTime && lastPusherGround > 0.3f && fakie == pushFakie;
            pushFrom = lastPusher;
            pushFakie = fakie;
            pushTimer = 0f;
        }

        /// <param name="wobble">0 for a clean landing, else how sketchy it was (sign = which way).</param>
        public void Land(float impact, float wobble)
        {
            landTimer = 0f;
            landSquash = Mathf.Clamp(impact / 12f, 0.15f, 0.55f);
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
            turnTimer = turn ? 0f : 9f;
        }

        public void ResetPose()
        {
            flipping = false;
            grabBlend = 0f;
            popTimer = pushTimer = landTimer = wobbleTimer = turnTimer = 9f;
            setup = 0f;
            pushChained = false;
            poseR = Quaternion.identity;
            poseT = rigOffset = Vector3.zero;
            slideYaw = wheelSpeed = 0f;
            idleTime = idle = 0f;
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

        // Where a rig-space point on the unposed board ends up.
        Vector3 Posed(Vector3 x) => poseR * (popPivot + popQ * (x - popPivot)) + poseT;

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
            crouch = Mathf.Lerp(crouch, s.Crouch, k);
            lean = Mathf.Lerp(lean, s.Lean * st, k);
            armsOut = Mathf.Lerp(armsOut, s.ArmsOut, k);
            float fakieSign = s.Fakie ? -1f : 1f;
            look_ = Mathf.Lerp(look_, (s.Fakie ? 65f : -65f) + fakieSign * lean * 18f, k * 0.6f);
            spinTwist = Mathf.Lerp(spinTwist, Mathf.Clamp(s.SpinRate * st * 0.05f, -28f, 28f), k);
            setup = dt <= 0f ? (s.Windup ? 1f : 0f) : Mathf.MoveTowards(setup, s.Windup ? 1f : 0f, dt * (s.Windup ? 6f : 3f));
            if (s.Grab > 0) grab = s.Grab;
            grabBlend = dt <= 0f ? (s.Grab > 0 ? 1f : 0f) : Mathf.MoveTowards(grabBlend, s.Grab > 0 ? 1f : 0f, dt * 7f);

            popTimer += dt;
            pushTimer += dt;
            landTimer += dt;
            wobbleTimer += dt;
            turnTimer += dt;

            // standing still for a moment, the back foot steps off onto the ground
            bool still = s.Rolling && Mathf.Abs(s.WheelSpeed) < 0.15f && s.Grind < 0 && s.Manual == 0 && s.Showroom != 2;
            idleTime = still ? idleTime + dt : 0f;
            float idleWant = idleTime > 1.2f ? 1f : 0f;
            idle = dt <= 0f ? idleWant : Mathf.MoveTowards(idle, idleWant, dt * 2.5f);

            // ----- wheels roll, trucks steer (the board's own frame, physical) -----
            wheelSpeed = s.Rolling ? s.WheelSpeed : Mathf.MoveTowards(wheelSpeed, 0f, dt * 1.5f);
            SpinWheels(dt, lean * st);

            // ----- the board's pose: manual, grind or grab tweak -----
            Quaternion tR = Quaternion.identity;
            Vector3 tPivot = Vector3.zero, tShift = Vector3.zero, tOffset = Vector3.zero;
            if (s.Grind >= 0) GrindPose((GrindId)s.Grind, s.NearSide * (Goofy ? -1 : 1), out tR, out tPivot, out tOffset);
            else if (s.Manual == 1) { tR = Quaternion.Euler(-14f, 0f, 0f); tPivot = new Vector3(0f, 0f, -AxleZ); }
            else if (s.Manual == 2) { tR = Quaternion.Euler(14f, 0f, 0f); tPivot = new Vector3(0f, 0f, AxleZ); }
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
            transform.localPosition = rigOffset;
            transform.localRotation = Quaternion.Euler(0f, slideYaw + wob * 9f, 0f);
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

            // ----- board -----
            float popPitch = popTimer < 0.28f ? (nollieFlip ? 1f : -1f) * 26f * Mathf.Sin(Mathf.PI * popTimer / 0.28f) : 0f;
            popQ = Quaternion.Euler(popPitch, 0f, 0f);
            popPivot = new Vector3(0f, 0f, nollieFlip ? AxleZ : -AxleZ);
            float flipP = 0f;
            if (flipping)
            {
                flipTime += dt;
                flipP = Mathf.Clamp01(flipTime / flipDuration);
                if (flipP >= 1f) flipping = false;
            }
            float trickLift = flipping ? Mathf.Sin(Mathf.PI * flipP) * 0.2f : 0f;
            float grabLift = grabBlend * 0.42f;

            Quaternion leanQ = Quaternion.Euler(0f, 0f, -bodyLean * 9f + swayFast * buzz * 0.6f);
            Quaternion flipQ = Quaternion.identity;
            if (flipping)
            {
                float e = Ease(flipP);
                flipQ = Quaternion.AngleAxis(shoveAmount * e, Vector3.up) * Quaternion.AngleAxis(flipAmount * e, Vector3.forward)
                        * Quaternion.AngleAxis(wrapAmount * e, Vector3.right);
            }
            Quaternion poseQ = poseR * popQ;
            Vector3 boardPos = Posed(new Vector3(0f, PivotY + trickLift + grabLift + jitter, 0f));
            Quaternion boardRot = poseQ * leanQ * flipQ;
            SetBoard(boardPos, boardRot);

            // ----- feet follow the board's pop, tilt and grind angle, not its flips -----
            Vector3 feetRest = new Vector3(0f, PivotY + grabLift + jitter, 0f);
            float feetLift = flipping ? Mathf.Sin(Mathf.PI * flipP) * 0.26f : 0f;
            // popping, the front foot slides up toward the nose
            float slideUp = popTimer < 0.3f ? Mathf.Sin(Mathf.PI * popTimer / 0.3f) : 0f;
            float su = Ease(setup);
            Vector3 frontOnBoard = Vector3.Lerp(FrontFoot, OllieFront, su) + new Vector3(0f, 0.015f, nollieFlip ? -0.06f : 0.06f) * slideUp;
            Vector3 front = Posed(feetRest + leanQ * frontOnBoard) + Vector3.up * feetLift;
            Vector3 boardBack = Posed(feetRest + leanQ * Vector3.Lerp(BackFoot, OllieBack, su)) + Vector3.up * feetLift;
            Vector3 back = boardBack;
            float frontYaw = Mathf.Lerp(FrontYaw, OllieFrontYaw, su), backYaw = Mathf.Lerp(BackYaw, OllieBackYaw, su), backGround = 0f;
            Quaternion feetRot = poseQ * leanQ;
            Vector3 boardUp = feetRot * Vector3.up;

            // idle: back foot down on the ground, turned toward the nose
            float turn = 0f;
            if (idle > 0.001f)
            {
                float q = Ease(idle);
                back = Vector3.Lerp(back, IdleSpot, q) + Vector3.up * (Mathf.Sin(q * Mathf.PI) * 0.1f);
                backYaw = Mathf.Lerp(backYaw, -55f, q);
                backGround = q;
                turn = 0.45f * q;
            }

            // pushing: the foot that stays on pivots to point the way you're rolling, the other steps down beside it,
            // sweeps back and comes back up onto the board (or swings forward again for the next push). Rolling
            // forward the back foot pushes toward the tail; fakie the front foot pushes toward the nose (zs = -1).
            float pushCrouch = 0f, armSwing = 0f, frontGround = 0f;
            bool fakiePush = pushFakie && pushTimer < PushTime;
            float zs = fakiePush ? -1f : 1f;
            if (pushTimer < PushTime)
            {
                float p = pushTimer / PushTime;
                float tp = (pushChained ? 1f : Ease(Mathf.Clamp01(p / 0.2f))) * (1f - Ease(Mathf.Clamp01((p - 0.78f) / 0.22f)));
                turn = Mathf.Max(turn, tp);
                Vector3 home = fakiePush ? front : boardBack;
                Vector3 foot = fakiePush ? front : back;
                float ground = fakiePush ? 0f : backGround;
                Vector3 plant = new Vector3(0.2f, 0f, 0.14f * zs), end = new Vector3(0.18f, 0f, -0.52f * zs);
                if (p < 0.22f)
                {
                    float q = Ease(p / 0.22f);
                    foot = Vector3.Lerp(pushChained ? pushFrom : foot, plant, q) + Vector3.up * (Mathf.Sin(q * Mathf.PI) * 0.07f);
                    ground = pushChained ? 1f : Mathf.Max(ground, q);
                }
                else if (p < 0.66f)
                {
                    foot = Vector3.Lerp(plant, end, Ease((p - 0.22f) / 0.44f));
                    ground = 1f;
                }
                else
                {
                    float q = Ease((p - 0.66f) / 0.34f);
                    foot = Vector3.Lerp(end, home, q) + Vector3.up * (Mathf.Sin(q * Mathf.PI) * 0.12f);
                    ground = 1f - q;
                }
                // the pushing foot points the way you're rolling
                if (fakiePush)
                {
                    front = foot;
                    frontGround = ground;
                    frontYaw = Mathf.Lerp(frontYaw, 82f, tp);
                }
                else
                {
                    back = foot;
                    backGround = ground;
                    backYaw = Mathf.Lerp(backYaw, -82f, tp);
                }
                lastPusher = foot;
                lastPusherGround = ground;
                pushCrouch = Mathf.Sin(Mathf.Clamp01(p * 1.15f) * Mathf.PI) * 0.45f;
                armSwing = Mathf.Sin(Mathf.Clamp01((p - 0.15f) / 0.6f) * Mathf.PI);
            }
            else lastPusherGround = 0f;
            // the foot that stays turns along the board (toward the nose, or the tail fakie) and sits further on
            if (fakiePush)
            {
                backYaw = Mathf.Lerp(backYaw, 64f, turn);
                back += feetRot * new Vector3(0.035f, 0f, 0.04f) * turn;
            }
            else
            {
                frontYaw = Mathf.Lerp(frontYaw, -64f, turn);
                front += feetRot * new Vector3(0.035f, 0f, -0.04f) * turn;
            }

            float squash = landTimer < 0.35f ? landSquash * (1f - landTimer / 0.35f) : 0f;
            // carving: heel-side the rider sits back into it, toe-side the knees drive forward
            float carveCrouch = Mathf.Max(0f, -bodyLean) * 0.16f + Mathf.Max(0f, bodyLean) * 0.08f;
            float c = Mathf.Clamp01(crouch + pushCrouch + grabBlend * 0.3f + squash + carveCrouch + su * 0.05f - idle * 0.05f);
            float breath = Mathf.Sin(clock * Mathf.PI * 2f * 0.24f);

            // ----- body: the hips ride over wherever the board has been posed -----
            Vector3 boardShift = Posed(feetRest) - feetRest;
            float noseUp = (poseR * Vector3.forward).y;   // + when the nose is up (manual, 5-0 ...)
            float hipY = Mathf.Lerp(hipStand, hipCrouch, c) + grabLift * 0.25f + feetLift * 0.35f + boardShift.y * 0.8f + breath * 0.002f
                         + jitter * 0.35f;
            // weight a touch over the back foot, more so set up for an ollie
            float hipZ = Mathf.Clamp(-noseUp * 0.42f, -0.2f, 0.2f) + boardShift.z * 0.5f + turn * 0.07f * zs - 0.012f - su * 0.04f;
            // the knees go forward over the toes as the rider sinks, so the hips go back over the heels to balance
            float hipX = bodyLean * 0.1f - c * 0.085f - grabBlend * 0.05f + boardShift.x * 0.6f - 0.02f + turn * 0.03f + sway * 0.01f;
            hips.localPosition = new Vector3(hipX, hipY, hipZ);
            // pushing (or standing with a foot down) the hips turn toward the way you're rolling
            float hipYaw = -turn * 38f * zs - slideR * 0.3f + bodyLean * 4f;
            hips.localRotation = Quaternion.Euler(0f, hipYaw, -bodyLean * 14f + sway * 1.5f);
            float bend = c * 26f + grabBlend * 28f + 6f;
            // shoulders a little open toward the nose, and leading into a carve
            float spineYaw = -turn * 12f * zs + spinTwist * 0.4f + bodyLean * 5f - 3f;
            float chestYaw = -turn * 8f * zs + spinTwist * 0.6f - slideR * 0.15f + bodyLean * 9f - 5f * (1f - idle);
            spine.localRotation = Quaternion.Euler(0f, spineYaw, -bend * 0.6f - sway * 1.2f);
            chest.localRotation = Quaternion.Euler(0f, chestYaw, -bend * 0.4f - breath * 1.1f);
            float headYaw = Mathf.Clamp(look_ - hipYaw - spineYaw - chestYaw + spinTwist * 0.6f, -85f, 85f);
            float headPitch = bend * 0.6f;
            if (idle > 0.001f)
            {
                headYaw += idle * (Mathf.PerlinNoise(clock * 0.25f, 3.1f) - 0.5f) * 80f;
                headPitch += idle * (Mathf.PerlinNoise(7.3f, clock * 0.21f) - 0.5f) * 22f;
            }
            head.localRotation = Quaternion.Euler(0f, headYaw, headPitch);

            Vector3 rideRight = transform.right, rideFwd = transform.forward, rideUp = transform.up;

            // legs
            Quaternion rootRot = transform.rotation;
            Quaternion frontRot = Quaternion.Slerp(rootRot * feetRot * Quaternion.Euler(0f, frontYaw, 0f),
                rootRot * Quaternion.Euler(0f, frontYaw, 0f), frontGround);
            Quaternion backRot = Quaternion.Slerp(rootRot * feetRot * Quaternion.Euler(0f, backYaw, 0f),
                rootRot * Quaternion.Euler(0f, backYaw, 0f), backGround);
            Vector3 frontUp = Vector3.Slerp(boardUp, Vector3.up, frontGround);
            Vector3 backUp = Vector3.Slerp(boardUp, Vector3.up, backGround);
            PoseLegs(transform.TransformPoint(front + frontUp * dims.Ankle), frontRot,
                transform.TransformPoint(back + backUp * dims.Ankle), backRot, rideRight, rideFwd);

            // arms: relaxed, out for balance, swinging with a push, or reaching for a grab
            Vector3 shF = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, dims.ShoulderHalf);
            Vector3 shB = chest.TransformPoint(0f, dims.ShoulderY - dims.ChestY, -dims.ShoulderHalf);
            float side = dims.HipHalf + 0.13f * dims.K;
            // relaxed arms hang with the elbows a little bent, hands by the front of the thighs
            Vector3 relaxF = hips.TransformPoint(new Vector3(0.12f, -0.035f * dims.K, side));
            Vector3 relaxB = hips.TransformPoint(new Vector3(0.07f, -0.06f * dims.K, -side));
            Vector3 balF = chest.TransformPoint(new Vector3(0.05f, 0.12f * dims.K, 0.76f * dims.K));
            Vector3 balB = chest.TransformPoint(new Vector3(0.02f, 0.08f * dims.K, -0.76f * dims.K));
            Vector3 handFt = Vector3.Lerp(relaxF, balF, arms);
            Vector3 handBt = Vector3.Lerp(relaxB, balB, arms);
            // counterbalance the lean, and swing the other arm the way you're rolling as the pushing leg sweeps back
            // (the back arm, or the front one pushing fakie)
            Vector3 counter = -rideRight * (bodyLean * 0.1f);
            Vector3 rolling = rideFwd * zs;
            Vector3 bigSwing = rolling * (armSwing * 0.3f) + rideRight * (armSwing * 0.12f) + rideUp * (armSwing * 0.08f);
            Vector3 smallSwing = -rolling * (armSwing * 0.12f) + rideRight * (armSwing * 0.05f);
            handFt += counter + (fakiePush ? bigSwing : smallSwing);
            handBt += counter + (fakiePush ? smallSwing : bigSwing);
            // the hands drift as the body balances, a little more the faster it goes
            float drift = (1f - grabBlend) * (0.6f + buzz * 0.4f);
            handFt += (rideUp * (Mathf.Sin(clock * 1.7f) * 0.01f) + rideRight * (sway * 0.025f) + rideFwd * (swayFast * buzz * 0.012f)) * drift;
            handBt += (rideUp * (Mathf.Sin(clock * 1.3f + 1f) * 0.01f) + rideRight * (sway * 0.03f) - rideFwd * (swayFast * buzz * 0.012f)) * drift;
            if (grabBlend > 0.001f)
            {
                Vector3 g = transform.TransformPoint(boardPos + boardRot * GrabPoint(grab));
                if (BackHandGrab(grab)) handBt = Vector3.Lerp(handBt, g, grabBlend);
                else handFt = Vector3.Lerp(handFt, g, grabBlend);
            }
            PoseArms(shF, handFt, shB, handBt, rideRight, rideFwd, rideUp, grabBlend > 0.5f ? grab : 0, Mathf.Max(arms, grabBlend));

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

        void SpinWheels(float dt, float physicalLean)
        {
            if (board == null) return;
            float r = Wardrobe.WheelRadius[look.WheelSize];
            wheelAngle = Mathf.Repeat(wheelAngle + wheelSpeed / r * Mathf.Rad2Deg * dt, 360f);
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

        void PoseLegs(Vector3 ankF, Quaternion rotF, Vector3 ankB, Quaternion rotB, Vector3 rideRight, Vector3 rideFwd)
        {
            Vector3 hipF = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, dims.HipHalf));
            Vector3 hipB = hips.TransformPoint(new Vector3(0f, -dims.HipsUp, -dims.HipHalf));
            SolveLimb(thighF, shinF, hipF, ankF, dims.Thigh, dims.Shin, rideRight + rideFwd * 0.35f);
            SolveLimb(thighB, shinB, hipB, ankB, dims.Thigh, dims.Shin, rideRight - rideFwd * 0.35f);
            // the IK may not reach: keep each foot on the end of its shin
            footF.SetPositionAndRotation(shinF.TransformPoint(0f, -dims.Shin, 0f), rotF);
            footB.SetPositionAndRotation(shinB.TransformPoint(0f, -dims.Shin, 0f), rotB);
        }

        // out = 0: arms hang, elbows pointing back; 1: held out along the board, elbows out and back
        void PoseArms(Vector3 shF, Vector3 tF, Vector3 shB, Vector3 tB, Vector3 rideRight, Vector3 rideFwd, Vector3 rideUp, int grabbing,
            float out_)
        {
            float reach = dims.ForeArm;
            float wide = Mathf.Lerp(0.15f, 0.6f, out_);
            Vector3 hint = -rideRight * Mathf.Lerp(0.8f, 0.4f, out_) - rideUp * 0.3f;
            SolveLimb(upperF, foreF, shF, tF, dims.UpperArm, reach, hint + rideFwd * wide);
            SolveLimb(upperB, foreB, shB, tB, dims.UpperArm, reach, hint - rideFwd * wide);
            // wrists relaxed, a little cocked back; gripping the board, flexed toward it
            float flexF = grabbing > 0 && !BackHandGrab(grabbing) ? 25f : 8f;
            float flexB = grabbing > 0 && BackHandGrab(grabbing) ? 25f : 8f;
            handF.SetPositionAndRotation(foreF.TransformPoint(0f, -reach, 0f), foreF.rotation * Quaternion.Euler(0f, 0f, -flexF));
            handB.SetPositionAndRotation(foreB.TransformPoint(0f, -reach, 0f), foreB.rotation * Quaternion.Euler(0f, 0f, -flexB));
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

        static void GrabTweak(int g, out Quaternion r, out Vector3 shift)
        {
            shift = Vector3.zero;
            switch (g)
            {
                case 1: r = Quaternion.Euler(0f, 0f, 8f); break;                                    // indy
                case 2: r = Quaternion.Euler(0f, 0f, -8f); break;                                   // melon
                case 3: r = Quaternion.Euler(12f, 0f, 0f); break;                                   // tail grab: tail pulled up
                case 4: r = Quaternion.Euler(-12f, 0f, 0f); break;                                  // nose grab
                case 5: r = Quaternion.Euler(0f, 0f, 16f); break;                                   // mute
                case 6: r = Quaternion.Euler(6f, 0f, -40f); shift = new Vector3(-0.12f, 0.06f, -0.04f); break;   // method: kicked out behind
                case 7: r = Quaternion.Euler(-20f, 0f, 6f); break;                                  // crail: nose pulled up
                case 8: r = Quaternion.Euler(0f, 0f, -20f); shift = new Vector3(-0.05f, 0f, 0f); break;           // stalefish
                default: r = Quaternion.identity; break;
            }
        }

        static bool BackHandGrab(int g) => g == 1 || g == 3 || g == 7 || g == 8;

        static Vector3 GrabPoint(int g)
        {
            switch (g)
            {
                case 1: return new Vector3(0.1f, 0f, 0.02f);     // indy: back hand, toe edge
                case 2: return new Vector3(-0.1f, 0f, 0.04f);    // melon: front hand, heel edge
                case 3: return new Vector3(0f, 0.02f, -0.34f);   // tail grab
                case 4: return new Vector3(0f, 0.02f, 0.34f);    // nose grab
                case 5: return new Vector3(0.1f, 0f, 0.12f);     // mute: front hand, toe edge
                case 6: return new Vector3(-0.1f, 0f, 0.08f);    // method: front hand, heel edge
                case 7: return new Vector3(0.08f, 0.02f, 0.3f);  // crail: back hand, nose
                default: return new Vector3(-0.1f, 0f, -0.08f);  // stalefish: back hand, heel edge behind the back leg
            }
        }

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
