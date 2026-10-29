using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The visible skater and board, built from code and posed every frame
    /// (legs and arms use two-bone IK). Purely visual: physics lives on the Skater.
    /// Rig space: origin where the wheels touch the ground, nose toward +Z.
    /// The rider stands sideways facing +X (toe side), left foot forward (regular stance).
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
            public float Lean;        // -1 heel side .. 1 toe side
            public int Manual;        // 0 none, 1 tail down, 2 nose down
            public int Grab;          // 0 none, else a GrabBook grab
            public float ArmsOut;     // 0..1 balancing arms
            public bool Fakie;        // look the other way
            public int Grind;         // a GrindId, or -1
            public int NearSide;      // the side of the rail we came from: +1 toe side, -1 heel side
            public float Powerslide;  // -1 frontside, 1 backside, 0 none
            public bool Rolling;      // wheels on the ground, turning at WheelSpeed
            public float WheelSpeed;  // m/s
        }

        /// <summary>How far the rig's origin sits below a rail's top while grinding on the trucks.</summary>
        public const float GrindSink = 0.03f;
        /// <summary>... and while sliding on the deck.</summary>
        public const float SlideSink = PivotY + DeckBottom;

        public readonly List<Segment> Segments = new List<Segment>();
        public Transform BoardPivot { get; private set; }

        // Our own skater: teal hoodie, orange beanie, red deck.
        static readonly Color Hoodie = new Color(0.13f, 0.55f, 0.52f);
        static readonly Color HoodieDark = new Color(0.10f, 0.44f, 0.42f);
        static readonly Color Pants = new Color(0.17f, 0.20f, 0.29f);
        static readonly Color Belt = new Color(0.08f, 0.08f, 0.09f);
        static readonly Color Skin = new Color(0.86f, 0.66f, 0.50f);
        static readonly Color Beanie = new Color(0.93f, 0.46f, 0.16f);
        static readonly Color BeanieCuff = new Color(0.85f, 0.40f, 0.13f);
        static readonly Color Eye = new Color(0.10f, 0.10f, 0.12f);
        static readonly Color Shoe = new Color(0.92f, 0.92f, 0.90f);
        static readonly Color Sole = new Color(0.22f, 0.22f, 0.22f);
        static readonly Color Lace = new Color(0.15f, 0.15f, 0.17f);
        static readonly Color DeckColor = new Color(0.80f, 0.18f, 0.20f);
        static readonly Color Ply = new Color(0.86f, 0.74f, 0.55f);
        static readonly Color Grip = new Color(0.10f, 0.10f, 0.11f);
        static readonly Color TruckColor = new Color(0.72f, 0.74f, 0.77f);
        static readonly Color Bushing = new Color(0.95f, 0.70f, 0.15f);
        static readonly Color Bolt = new Color(0.30f, 0.30f, 0.32f);
        static readonly Color WheelColor = new Color(0.95f, 0.93f, 0.85f);
        static readonly Color WheelLogo = new Color(0.85f, 0.22f, 0.20f);

        // board: popsicle shape, 80 cm long, 20.5 cm wide, 20° kicks, a little concave
        const float PivotY = 0.09f, DeckBottom = -0.004f, DeckThick = 0.012f;
        const float DeckHalfW = 0.1025f, DeckHalfL = 0.40f, KickStart = 0.255f, KickTan = 0.364f, Concave = 0.006f;
        const float AxleZ = 0.185f, WheelRadius = 0.027f;

        const float AnkleUp = 0.075f;
        const float ThighLen = 0.45f, ShinLen = 0.44f, UpperArmLen = 0.29f, ForeArmLen = 0.27f;
        const float HipStand = 0.99f, HipCrouch = 0.62f, PushTime = 0.5f, WobbleTime = 0.6f;
        static readonly Vector3 FrontFoot = new Vector3(0.01f, DeckBottom + DeckThick + 0.009f, 0.19f);
        static readonly Vector3 BackFoot = new Vector3(0.01f, DeckBottom + DeckThick + 0.009f, -0.2f);

        static Mesh deckTop, deckBody, deckEdge;

        Transform hips, spine, head;
        Transform thighF, shinF, footF, thighB, shinB, footB;
        Transform upperF, foreF, upperB, foreB;
        Transform truckF, truckB;
        readonly List<Transform> wheels = new List<Transform>();

        float crouch, lean, armsOut, grabBlend, look;
        int grab;
        bool flipping, nollieFlip;
        float flipAmount, shoveAmount, wrapAmount, flipDuration, flipTime;
        float popTimer = 9f, pushTimer = 9f, landTimer = 9f, wobbleTimer = 9f, landSquash, wobbleSide;
        float wheelSpeed, wheelAngle, slideYaw;

        // The board's pose (manuals, grinds, grab tweaks) as a rigid move in rig space: x → poseR·x + poseT.
        Quaternion poseR = Quaternion.identity;
        Vector3 poseT, rigOffset;
        // the ollie's tail snap, pivoting on the back (or front) wheels
        Quaternion popQ = Quaternion.identity;
        Vector3 popPivot;

        public static SkaterRig Build(Transform skater)
        {
            var go = new GameObject("Rig");
            go.transform.SetParent(skater, false);
            var rig = go.AddComponent<SkaterRig>();
            rig.BuildBoard();
            rig.BuildRider();
            rig.Animate(0f, new RigState { Crouch = 0.1f, ArmsOut = 0.15f, Grind = -1, NearSide = 1 });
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
        public void Push() { if (pushTimer > PushTime) pushTimer = 0f; }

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

        public void ResetPose()
        {
            flipping = false;
            grabBlend = 0f;
            popTimer = pushTimer = landTimer = wobbleTimer = 9f;
            poseR = Quaternion.identity;
            poseT = rigOffset = Vector3.zero;
            slideYaw = wheelSpeed = 0f;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        // ---------- building ----------

        Transform Joint(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject V(Transform parent, string name, Mesh mesh, Color c, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            return Shapes.Visual(parent, name, mesh, c, pos, rot, scale, 0.25f);
        }

        int AddSegment(string name, Transform t, int parent, float mass, bool capsule, float length, float width,
            Vector3 boxCenter, Vector3 boxSize, float swing = 45f)
        {
            Segments.Add(new Segment
            {
                Name = name, T = t, Parent = parent, Mass = mass, Capsule = capsule, Length = length, Width = width,
                BoxCenter = boxCenter, BoxSize = boxSize, Swing = swing,
            });
            return Segments.Count - 1;
        }

        void BuildBoard()
        {
            BoardPivot = Joint("BoardPivot", transform);
            BoardPivot.localPosition = new Vector3(0f, PivotY, 0f);
            Quaternion id = Quaternion.identity;
            EnsureDeckMeshes();
            V(BoardPivot, "VisDeck", deckBody, DeckColor, Vector3.zero, id, Vector3.one);
            V(BoardPivot, "VisDeckEdge", deckEdge, Ply, Vector3.zero, id, Vector3.one);
            V(BoardPivot, "VisGrip", deckTop, Grip, Vector3.zero, id, Vector3.one);

            Quaternion side = Quaternion.Euler(0f, 0f, 90f);
            for (int i = -1; i <= 1; i += 2)
            {
                float z = AxleZ * i;
                V(BoardPivot, "VisBaseplate", Shapes.Cube, TruckColor, new Vector3(0f, -0.010f, z), id, new Vector3(0.065f, 0.012f, 0.09f));
                for (int bx = -1; bx <= 1; bx += 2)
                    for (int bz = -1; bz <= 1; bz += 2)
                        V(BoardPivot, "VisBolt", Shapes.Cube, Bolt, new Vector3(0.022f * bx, DeckBottom + DeckThick + 0.0015f, z + 0.03f * bz),
                            id, new Vector3(0.009f, 0.003f, 0.009f));

                // the hanger and wheels turn on the kingpin when the board leans
                Transform truck = Joint(i < 0 ? "TruckB" : "TruckF", BoardPivot);
                truck.localPosition = new Vector3(0f, -0.04f, z);
                V(truck, "VisBushing", Shapes.Cylinder, Bushing, new Vector3(0f, 0.012f, 0f), id, new Vector3(0.028f, 0.012f, 0.028f));
                V(truck, "VisHanger", Shapes.Cube, TruckColor, new Vector3(0f, -0.012f, 0f), id, new Vector3(0.15f, 0.024f, 0.032f));
                V(truck, "VisAxle", Shapes.Cylinder, TruckColor, new Vector3(0f, -0.023f, 0f), side, new Vector3(0.008f, 0.105f, 0.008f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform hub = Joint("Wheel", truck);
                    hub.localPosition = new Vector3(0.092f * s, -0.023f, 0f);
                    V(hub, "VisWheel", Shapes.Cylinder, WheelColor, Vector3.zero, side, new Vector3(WheelRadius * 2f, 0.016f, WheelRadius * 2f));
                    V(hub, "VisWheelLogo", Shapes.Cube, WheelLogo, new Vector3(0.0165f * s, 0.013f, 0f), id, new Vector3(0.002f, 0.012f, 0.007f));
                    wheels.Add(hub);
                }
                if (i < 0) truckB = truck;
                else truckF = truck;
            }
        }

        void BuildRider()
        {
            Quaternion id = Quaternion.identity;

            hips = Joint("Hips", transform);
            V(hips, "VisPelvis", Shapes.Capsule, Pants, new Vector3(0f, -0.02f, 0f), id, new Vector3(0.21f, 0.11f, 0.34f));
            V(hips, "VisBelt", Shapes.Cylinder, Belt, new Vector3(0f, 0.05f, 0f), id, new Vector3(0.2f, 0.015f, 0.33f));
            int iHips = AddSegment("Hips", hips, -1, 11f, false, 0f, 0f, new Vector3(0f, -0.02f, 0f), new Vector3(0.2f, 0.18f, 0.34f));

            spine = Joint("Spine", hips);
            spine.localPosition = new Vector3(0f, 0.07f, 0f);
            V(spine, "VisChest", Shapes.Capsule, Hoodie, new Vector3(0f, 0.26f, 0f), id, new Vector3(0.25f, 0.27f, 0.41f));
            V(spine, "VisPocket", Shapes.Cube, HoodieDark, new Vector3(0.118f, 0.1f, 0f), id, new Vector3(0.02f, 0.12f, 0.24f));
            V(spine, "VisHood", Shapes.Sphere, HoodieDark, new Vector3(-0.09f, 0.48f, 0f), id, new Vector3(0.13f, 0.11f, 0.27f));
            for (int s = -1; s <= 1; s += 2)
                V(spine, "VisString", Shapes.Cylinder, Shoe, new Vector3(0.122f, 0.36f, 0.045f * s), id, new Vector3(0.008f, 0.05f, 0.008f));
            int iSpine = AddSegment("Spine", spine, iHips, 20f, false, 0f, 0f, new Vector3(0f, 0.25f, 0f), new Vector3(0.24f, 0.5f, 0.4f), 35f);

            head = Joint("Head", spine);
            head.localPosition = new Vector3(0f, 0.53f, 0f);
            V(head, "VisNeck", Shapes.Capsule, Skin, new Vector3(0f, 0.03f, 0f), id, new Vector3(0.09f, 0.05f, 0.09f));
            V(head, "VisHead", Shapes.Sphere, Skin, new Vector3(0f, 0.15f, 0f), id, new Vector3(0.2f, 0.24f, 0.2f));
            V(head, "VisNose", Shapes.Sphere, Skin, new Vector3(0.1f, 0.135f, 0f), id, new Vector3(0.035f, 0.04f, 0.03f));
            for (int s = -1; s <= 1; s += 2)
            {
                V(head, "VisEar", Shapes.Sphere, Skin, new Vector3(0f, 0.15f, 0.1f * s), id, new Vector3(0.035f, 0.055f, 0.025f));
                V(head, "VisEye", Shapes.Sphere, Eye, new Vector3(0.093f, 0.16f, 0.042f * s), id, new Vector3(0.018f, 0.026f, 0.022f));
            }
            V(head, "VisBeanie", Shapes.Sphere, Beanie, new Vector3(-0.005f, 0.215f, 0f), id, new Vector3(0.215f, 0.18f, 0.215f));
            V(head, "VisBeanieCuff", Shapes.Cylinder, BeanieCuff, new Vector3(-0.003f, 0.205f, 0f), Quaternion.Euler(0f, 0f, 6f), new Vector3(0.222f, 0.022f, 0.222f));
            AddSegment("Head", head, iSpine, 5f, false, 0f, 0f, new Vector3(0f, 0.15f, 0f), new Vector3(0.21f, 0.24f, 0.21f), 30f);

            thighF = Limb("ThighF", Pants, ThighLen, 0.15f, iHips, 8f, out int iThighF);
            shinF = Limb("ShinF", Pants, ShinLen, 0.125f, iThighF, 4f, out int iShinF);
            footF = Foot("FootF", iShinF);
            thighB = Limb("ThighB", Pants, ThighLen, 0.15f, iHips, 8f, out int iThighB);
            shinB = Limb("ShinB", Pants, ShinLen, 0.125f, iThighB, 4f, out int iShinB);
            footB = Foot("FootB", iShinB);

            upperF = Limb("UpperArmF", Hoodie, UpperArmLen, 0.1f, iSpine, 2.5f, out int iUpperF);
            foreF = Limb("ForeArmF", Hoodie, ForeArmLen, 0.085f, iUpperF, 1.8f, out _);
            V(foreF, "VisHand", Shapes.Sphere, Skin, new Vector3(0f, -ForeArmLen - 0.045f, 0f), id, new Vector3(0.055f, 0.095f, 0.075f));
            upperB = Limb("UpperArmB", Hoodie, UpperArmLen, 0.1f, iSpine, 2.5f, out int iUpperB);
            foreB = Limb("ForeArmB", Hoodie, ForeArmLen, 0.085f, iUpperB, 1.8f, out _);
            V(foreB, "VisHand", Shapes.Sphere, Skin, new Vector3(0f, -ForeArmLen - 0.045f, 0f), id, new Vector3(0.055f, 0.095f, 0.075f));
        }

        Transform Limb(string name, Color color, float length, float width, int parent, float mass, out int index)
        {
            Transform t = Joint(name, transform);
            V(t, "Vis", Shapes.Capsule, color, new Vector3(0f, -length * 0.5f, 0f), Quaternion.identity,
                new Vector3(width, length * 0.5f, width));
            index = AddSegment(name, t, parent, mass, true, length, width, Vector3.zero, Vector3.zero, 60f);
            return t;
        }

        Transform Foot(string name, int parent)
        {
            Transform t = Joint(name, transform);
            Quaternion along = Quaternion.Euler(0f, 0f, 90f);
            V(t, "VisShoe", Shapes.Capsule, Shoe, new Vector3(0.05f, -0.032f, 0f), along, new Vector3(0.095f, 0.14f, 0.105f));
            V(t, "VisLaces", Shapes.Cube, Lace, new Vector3(0.055f, 0.012f, 0f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.1f, 0.008f, 0.045f));
            V(t, "VisSole", Shapes.Capsule, Sole, new Vector3(0.05f, -0.074f, 0f), along, new Vector3(0.02f, 0.142f, 0.108f));
            AddSegment(name, t, parent, 1f, false, 0f, 0f, new Vector3(0.05f, -0.04f, 0f), new Vector3(0.27f, 0.08f, 0.1f), 30f);
            return t;
        }

        // ---------- the deck mesh ----------

        static float Kick(float z)
        {
            float k = Mathf.Abs(z) - KickStart;
            if (k <= 0f) return 0f;
            // curves up over the first 3 cm, then straight
            return k < 0.03f ? KickTan * k * k / 0.06f : KickTan * (k - 0.015f);
        }

        static float DeckLift(float x, float z)
        {
            float cx = x / DeckHalfW;
            return Kick(z) + Concave * cx * cx;
        }

        /// <summary>Height of the underside of the deck above the ground at z (rig space).</summary>
        static float UnderY(float z) => PivotY + DeckBottom + Kick(z);

        static Vector2 CapRow(float end, float t, float l0)
        {
            float a = t * Mathf.PI * 0.5f;
            return new Vector2(end * (l0 + DeckHalfW * Mathf.Sin(a)), Mathf.Max(DeckHalfW * Mathf.Cos(a), 0.004f));
        }

        static void EnsureDeckMeshes()
        {
            if (deckTop != null) return;
            // rows along the board (z, half-width): round tail, straight middle, round nose
            var rows = new List<Vector2>();
            float l0 = DeckHalfL - DeckHalfW;
            const int cap = 8, mid = 12, cols = 8;
            for (int i = cap; i >= 1; i--) rows.Add(CapRow(-1f, i / (float)cap, l0));
            for (int i = 0; i <= mid; i++) rows.Add(new Vector2(-l0 + 2f * l0 * i / mid, DeckHalfW));
            for (int i = 1; i <= cap; i++) rows.Add(CapRow(1f, i / (float)cap, l0));

            var top = new List<Vector3>();
            var bot = new List<Vector3>();
            foreach (Vector2 r in rows)
                for (int j = 0; j <= cols; j++)
                {
                    float x = Mathf.Lerp(-r.y, r.y, j / (float)cols);
                    float y = DeckLift(x, r.x);
                    top.Add(new Vector3(x, DeckBottom + DeckThick + y, r.x));
                    bot.Add(new Vector3(x, DeckBottom + y, r.x));
                }

            var tTop = new List<int>();
            var tBot = new List<int>();
            int w = cols + 1;
            for (int r = 0; r < rows.Count - 1; r++)
                for (int j = 0; j < cols; j++)
                {
                    int v00 = r * w + j, v01 = v00 + 1, v10 = v00 + w, v11 = v10 + 1;
                    tTop.Add(v00); tTop.Add(v10); tTop.Add(v11);
                    tTop.Add(v00); tTop.Add(v11); tTop.Add(v01);
                    tBot.Add(v00); tBot.Add(v11); tBot.Add(v10);
                    tBot.Add(v00); tBot.Add(v01); tBot.Add(v11);
                }
            deckTop = MakeMesh("Grip", top, tTop);
            deckBody = MakeMesh("Deck", bot, tBot);

            // the plywood edge all the way round
            var edge = new List<Vector3>();
            var tEdge = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int j = side == 0 ? cols : 0;
                int start = edge.Count;
                for (int r = 0; r < rows.Count; r++)
                {
                    edge.Add(bot[r * w + j]);
                    edge.Add(top[r * w + j]);
                }
                for (int r = 0; r < rows.Count - 1; r++)
                {
                    int b0 = start + r * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                    if (side == 0) { tEdge.Add(b0); tEdge.Add(t0); tEdge.Add(t1); tEdge.Add(b0); tEdge.Add(t1); tEdge.Add(b1); }
                    else { tEdge.Add(b0); tEdge.Add(t1); tEdge.Add(t0); tEdge.Add(b0); tEdge.Add(b1); tEdge.Add(t1); }
                }
            }
            deckEdge = MakeMesh("Deck edge", edge, tEdge);
        }

        static Mesh MakeMesh(string name, List<Vector3> verts, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------- posing ----------

        static float Ease(float p) => p * p * (3f - 2f * p);

        // Where a rig-space point on the unposed board ends up.
        Vector3 Posed(Vector3 x) => poseR * (popPivot + popQ * (x - popPivot)) + poseT;

        public void Animate(float dt, RigState s)
        {
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 12f);
            float kPose = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 16f);
            crouch = Mathf.Lerp(crouch, s.Crouch, k);
            lean = Mathf.Lerp(lean, s.Lean, k);
            armsOut = Mathf.Lerp(armsOut, s.ArmsOut, k);
            look = Mathf.Lerp(look, s.Fakie ? 65f : -65f, k * 0.6f);
            if (s.Grab > 0) grab = s.Grab;
            grabBlend = dt <= 0f ? (s.Grab > 0 ? 1f : 0f) : Mathf.MoveTowards(grabBlend, s.Grab > 0 ? 1f : 0f, dt * 7f);

            popTimer += dt;
            pushTimer += dt;
            landTimer += dt;
            wobbleTimer += dt;

            // ----- wheels roll, trucks steer -----
            wheelSpeed = s.Rolling ? s.WheelSpeed : Mathf.MoveTowards(wheelSpeed, 0f, dt * 1.5f);
            wheelAngle = Mathf.Repeat(wheelAngle + wheelSpeed / WheelRadius * Mathf.Rad2Deg * dt, 360f);
            Quaternion spin = Quaternion.Euler(wheelAngle, 0f, 0f);
            foreach (Transform w in wheels) w.localRotation = spin;
            truckF.localRotation = Quaternion.Euler(0f, lean * 9f, 0f);
            truckB.localRotation = Quaternion.Euler(0f, -lean * 9f, 0f);

            // ----- the board's pose: manual, grind or grab tweak -----
            Quaternion tR = Quaternion.identity;
            Vector3 tPivot = Vector3.zero, tShift = Vector3.zero, tOffset = Vector3.zero;
            if (s.Grind >= 0) GrindPose((GrindId)s.Grind, s.NearSide, out tR, out tPivot, out tOffset);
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

            // sketchy landings wobble; powerslides kick the whole board (and rider) sideways
            float wob = wobbleTimer < WobbleTime ? Mathf.Sin(wobbleTimer * 26f) * (1f - wobbleTimer / WobbleTime) * wobbleSide : 0f;
            slideYaw = Mathf.Lerp(slideYaw, s.Powerslide * 80f, k * 0.9f);
            transform.localPosition = rigOffset;
            transform.localRotation = Quaternion.Euler(0f, slideYaw + wob * 9f, 0f);
            float bodyLean = lean + wob * 0.5f;
            float arms = Mathf.Max(armsOut, wobbleTimer < WobbleTime ? 0.9f * (1f - wobbleTimer / WobbleTime) : 0f);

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

            Quaternion leanQ = Quaternion.Euler(0f, 0f, -bodyLean * 6f);
            Quaternion flipQ = Quaternion.identity;
            if (flipping)
            {
                float e = Ease(flipP);
                flipQ = Quaternion.AngleAxis(shoveAmount * e, Vector3.up) * Quaternion.AngleAxis(flipAmount * e, Vector3.forward)
                        * Quaternion.AngleAxis(wrapAmount * e, Vector3.right);
            }
            Quaternion poseQ = poseR * popQ;
            BoardPivot.localPosition = Posed(new Vector3(0f, PivotY + trickLift + grabLift, 0f));
            BoardPivot.localRotation = poseQ * leanQ * flipQ;

            // ----- feet follow the board's pop, tilt and grind angle, not its flips -----
            Vector3 feetRest = new Vector3(0f, PivotY + grabLift, 0f);
            float feetLift = flipping ? Mathf.Sin(Mathf.PI * flipP) * 0.26f : 0f;
            Vector3 front = Posed(feetRest + leanQ * FrontFoot) + Vector3.up * feetLift;
            Vector3 back = Posed(feetRest + leanQ * BackFoot) + Vector3.up * feetLift;

            float pushCrouch = 0f;
            if (pushTimer < PushTime)
            {
                // the back foot steps off on the toe side, sweeps back along the ground and comes back
                float p = pushTimer / PushTime;
                Vector3 a = new Vector3(0.2f, 0.0f, 0.12f), b = new Vector3(0.2f, 0.0f, -0.55f);
                if (p < 0.2f) back = Vector3.Lerp(back, a + Vector3.up * 0.06f, p / 0.2f);
                else if (p < 0.65f) back = Vector3.Lerp(a, b, (p - 0.2f) / 0.45f);
                else
                {
                    float q = (p - 0.65f) / 0.35f;
                    back = Vector3.Lerp(b, back, q) + Vector3.up * (Mathf.Sin(q * Mathf.PI) * 0.1f);
                }
                pushCrouch = Mathf.Sin(p * Mathf.PI) * 0.4f;
            }

            float squash = landTimer < 0.35f ? landSquash * (1f - landTimer / 0.35f) : 0f;
            float c = Mathf.Clamp01(crouch + pushCrouch + grabBlend * 0.3f + squash);

            // ----- body: the hips ride over wherever the board has been posed -----
            Vector3 boardShift = Posed(feetRest) - feetRest;
            float noseUp = (poseR * Vector3.forward).y;   // + when the nose is up (manual, 5-0 ...)
            float hipY = Mathf.Lerp(HipStand, HipCrouch, c) + grabLift * 0.25f + feetLift * 0.35f + boardShift.y * 0.8f;
            float hipZ = Mathf.Clamp(-noseUp * 0.42f, -0.2f, 0.2f) + boardShift.z * 0.5f;
            hips.localPosition = new Vector3(bodyLean * 0.07f - c * 0.05f - grabBlend * 0.05f + boardShift.x * 0.6f, hipY, hipZ);
            hips.localRotation = Quaternion.Euler(0f, 0f, -bodyLean * 10f);
            float bend = c * 22f + grabBlend * 28f;
            spine.localRotation = Quaternion.Euler(0f, 0f, -bend);
            head.localRotation = Quaternion.Euler(0f, look, bend * 0.6f);

            Vector3 rideRight = transform.right, rideFwd = transform.forward, rideUp = transform.up;

            // legs
            Vector3 hipF = hips.TransformPoint(new Vector3(0f, -0.05f, 0.1f));
            Vector3 hipB = hips.TransformPoint(new Vector3(0f, -0.05f, -0.1f));
            Vector3 ankF = transform.TransformPoint(front + Vector3.up * AnkleUp);
            Vector3 ankB = transform.TransformPoint(back + Vector3.up * AnkleUp);
            SolveLimb(thighF, shinF, hipF, ankF, ThighLen, ShinLen, rideRight + rideFwd * 0.35f);
            SolveLimb(thighB, shinB, hipB, ankB, ThighLen, ShinLen, rideRight - rideFwd * 0.35f);
            Quaternion feetRot = transform.rotation * poseQ * leanQ;
            footF.SetPositionAndRotation(ankF, feetRot * Quaternion.Euler(0f, -8f, 0f));
            footB.SetPositionAndRotation(ankB, feetRot * Quaternion.Euler(0f, 8f, 0f));

            // arms: relaxed, out for balance, or reaching for a grab
            Vector3 shF = spine.TransformPoint(new Vector3(0f, 0.46f, 0.21f));
            Vector3 shB = spine.TransformPoint(new Vector3(0f, 0.46f, -0.21f));
            Vector3 handF = Vector3.Lerp(hips.TransformPoint(new Vector3(0.12f, 0.05f, 0.36f)), spine.TransformPoint(new Vector3(0.05f, 0.35f, 0.78f)), arms);
            Vector3 handB = Vector3.Lerp(hips.TransformPoint(new Vector3(0.06f, -0.02f, -0.36f)), spine.TransformPoint(new Vector3(0.02f, 0.3f, -0.78f)), arms);
            if (grabBlend > 0.001f)
            {
                Vector3 g = BoardPivot.TransformPoint(GrabPoint(grab));
                if (BackHandGrab(grab)) handB = Vector3.Lerp(handB, g, grabBlend);
                else handF = Vector3.Lerp(handF, g, grabBlend);
            }
            SolveLimb(upperF, foreF, shF, handF, UpperArmLen, ForeArmLen + 0.05f, -rideRight * 0.4f + rideFwd * 0.6f - rideUp * 0.3f);
            SolveLimb(upperB, foreB, shB, handB, UpperArmLen, ForeArmLen + 0.05f, -rideRight * 0.4f - rideFwd * 0.6f - rideUp * 0.3f);
        }

        /// <summary>
        /// The board's angle on the rail for each grind, as a rotation about the point that's on the rail.
        /// <paramref name="s"/> is the side we came from (+1 toe side): smiths and crooked grinds hang toward it,
        /// feebles and overcrooks away from it. Nose/tail slides shift the whole rig so that end is on the rail.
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
            pivot = new Vector3(0f, UnderY(z), z);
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

        // Limb meshes hang along local -Y, so point -Y down the bone.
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
