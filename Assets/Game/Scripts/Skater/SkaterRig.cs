using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The visible skater and board, built from simple shapes and posed from code every frame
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
            public float Crouch;   // 0 tall .. 1 deep crouch
            public float Lean;     // -1 heel side .. 1 toe side
            public int Manual;     // 0 none, 1 tail down, 2 nose down
            public int Grab;       // 0 none, 1 indy, 2 melon, 3 tail grab, 4 nose grab
            public float ArmsOut;  // 0..1 balancing arms
            public bool Fakie;     // look the other way
        }

        public readonly List<Segment> Segments = new List<Segment>();
        public Transform BoardPivot { get; private set; }

        // Our own skater: teal hoodie, orange beanie, red deck.
        static readonly Color Hoodie = new Color(0.13f, 0.55f, 0.52f);
        static readonly Color HoodieDark = new Color(0.10f, 0.44f, 0.42f);
        static readonly Color Pants = new Color(0.17f, 0.20f, 0.29f);
        static readonly Color Skin = new Color(0.86f, 0.66f, 0.50f);
        static readonly Color Beanie = new Color(0.93f, 0.46f, 0.16f);
        static readonly Color Eye = new Color(0.10f, 0.10f, 0.12f);
        static readonly Color Shoe = new Color(0.92f, 0.92f, 0.90f);
        static readonly Color Sole = new Color(0.22f, 0.22f, 0.22f);
        static readonly Color DeckColor = new Color(0.80f, 0.18f, 0.20f);
        static readonly Color Grip = new Color(0.10f, 0.10f, 0.11f);
        static readonly Color TruckColor = new Color(0.72f, 0.74f, 0.77f);
        static readonly Color WheelColor = new Color(0.95f, 0.93f, 0.85f);

        const float PivotY = 0.09f, DeckTop = 0.105f, AnkleUp = 0.075f;
        const float ThighLen = 0.45f, ShinLen = 0.44f, UpperArmLen = 0.29f, ForeArmLen = 0.27f;
        const float HipStand = 0.99f, HipCrouch = 0.62f, PushTime = 0.5f;
        static readonly Vector3 FrontFoot = new Vector3(0.01f, DeckTop - PivotY, 0.19f);
        static readonly Vector3 BackFoot = new Vector3(0.01f, DeckTop - PivotY, -0.2f);

        Transform hips, spine, head;
        Transform thighF, shinF, footF, thighB, shinB, footB;
        Transform upperF, foreF, upperB, foreB;

        float crouch, lean, manualTilt, armsOut, grabBlend, look;
        int grab;
        bool flipping, nollieFlip;
        float flipAmount, shoveAmount, flipDuration, flipTime;
        float popTimer = 9f, pushTimer = 9f, landTimer = 9f, landSquash;

        public static SkaterRig Build(Transform skater)
        {
            var go = new GameObject("Rig");
            go.transform.SetParent(skater, false);
            var rig = go.AddComponent<SkaterRig>();
            rig.BuildBoard();
            rig.BuildRider();
            rig.Animate(0f, new RigState { Crouch = 0.1f, ArmsOut = 0.15f });
            return rig;
        }

        // ---------- events from the Skater ----------

        public void StartFlip(float flip, float shove, float duration, bool nollie)
        {
            popTimer = 0f;
            nollieFlip = nollie;
            flipping = duration > 0f;
            flipAmount = flip;
            shoveAmount = shove;
            flipDuration = Mathf.Max(0.05f, duration);
            flipTime = 0f;
        }

        public void EndFlip() => flipping = false;
        public void Push() { if (pushTimer > PushTime) pushTimer = 0f; }

        public void Land(float impact)
        {
            landTimer = 0f;
            landSquash = Mathf.Clamp(impact / 12f, 0.15f, 0.55f);
        }

        public void ResetPose()
        {
            flipping = false;
            grabBlend = 0f;
            popTimer = pushTimer = landTimer = 9f;
            manualTilt = 0f;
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
            V(BoardPivot, "VisDeck", Shapes.Cube, DeckColor, Vector3.zero, id, new Vector3(0.21f, 0.022f, 0.62f));
            V(BoardPivot, "VisGrip", Shapes.Cube, Grip, new Vector3(0f, 0.012f, 0f), id, new Vector3(0.205f, 0.004f, 0.6f));
            V(BoardPivot, "VisNose", Shapes.Cube, DeckColor, new Vector3(0f, 0.019f, 0.367f), Quaternion.Euler(-18f, 0f, 0f), new Vector3(0.21f, 0.022f, 0.13f));
            V(BoardPivot, "VisTail", Shapes.Cube, DeckColor, new Vector3(0f, 0.019f, -0.367f), Quaternion.Euler(18f, 0f, 0f), new Vector3(0.21f, 0.022f, 0.13f));
            for (int i = -1; i <= 1; i += 2)
            {
                V(BoardPivot, "VisTruck", Shapes.Cube, TruckColor, new Vector3(0f, -0.035f, 0.22f * i), id, new Vector3(0.17f, 0.03f, 0.05f));
                for (int s = -1; s <= 1; s += 2)
                    V(BoardPivot, "VisWheel", Shapes.Cylinder, WheelColor, new Vector3(0.09f * s, -0.058f, 0.22f * i),
                        Quaternion.Euler(0f, 0f, 90f), new Vector3(0.056f, 0.02f, 0.056f));
            }
        }

        void BuildRider()
        {
            Quaternion id = Quaternion.identity;

            hips = Joint("Hips", transform);
            V(hips, "VisPelvis", Shapes.Cube, Pants, new Vector3(0f, -0.02f, 0f), id, new Vector3(0.2f, 0.18f, 0.34f));
            int iHips = AddSegment("Hips", hips, -1, 11f, false, 0f, 0f, new Vector3(0f, -0.02f, 0f), new Vector3(0.2f, 0.18f, 0.34f));

            spine = Joint("Spine", hips);
            spine.localPosition = new Vector3(0f, 0.07f, 0f);
            V(spine, "VisChest", Shapes.Cube, Hoodie, new Vector3(0f, 0.25f, 0f), id, new Vector3(0.24f, 0.5f, 0.4f));
            V(spine, "VisPocket", Shapes.Cube, HoodieDark, new Vector3(0.115f, 0.1f, 0f), id, new Vector3(0.02f, 0.12f, 0.24f));
            V(spine, "VisHood", Shapes.Cube, HoodieDark, new Vector3(-0.1f, 0.47f, 0f), id, new Vector3(0.09f, 0.1f, 0.26f));
            int iSpine = AddSegment("Spine", spine, iHips, 20f, false, 0f, 0f, new Vector3(0f, 0.25f, 0f), new Vector3(0.24f, 0.5f, 0.4f), 35f);

            head = Joint("Head", spine);
            head.localPosition = new Vector3(0f, 0.53f, 0f);
            V(head, "VisNeck", Shapes.Capsule, Skin, new Vector3(0f, 0.03f, 0f), id, new Vector3(0.09f, 0.05f, 0.09f));
            V(head, "VisHead", Shapes.Sphere, Skin, new Vector3(0f, 0.15f, 0f), id, new Vector3(0.21f, 0.24f, 0.21f));
            V(head, "VisBeanie", Shapes.Sphere, Beanie, new Vector3(-0.005f, 0.22f, 0f), id, new Vector3(0.225f, 0.17f, 0.225f));
            V(head, "VisEyeL", Shapes.Cube, Eye, new Vector3(0.1f, 0.16f, 0.045f), id, new Vector3(0.02f, 0.03f, 0.025f));
            V(head, "VisEyeR", Shapes.Cube, Eye, new Vector3(0.1f, 0.16f, -0.045f), id, new Vector3(0.02f, 0.03f, 0.025f));
            AddSegment("Head", head, iSpine, 5f, false, 0f, 0f, new Vector3(0f, 0.15f, 0f), new Vector3(0.21f, 0.24f, 0.21f), 30f);

            thighF = Limb("ThighF", Pants, ThighLen, 0.15f, iHips, 8f, out int iThighF);
            shinF = Limb("ShinF", Pants, ShinLen, 0.12f, iThighF, 4f, out int iShinF);
            footF = Foot("FootF", iShinF);
            thighB = Limb("ThighB", Pants, ThighLen, 0.15f, iHips, 8f, out int iThighB);
            shinB = Limb("ShinB", Pants, ShinLen, 0.12f, iThighB, 4f, out int iShinB);
            footB = Foot("FootB", iShinB);

            upperF = Limb("UpperArmF", Hoodie, UpperArmLen, 0.1f, iSpine, 2.5f, out int iUpperF);
            foreF = Limb("ForeArmF", Hoodie, ForeArmLen, 0.085f, iUpperF, 1.8f, out _);
            V(foreF, "VisHand", Shapes.Cube, Skin, new Vector3(0f, -ForeArmLen - 0.04f, 0f), id, new Vector3(0.05f, 0.09f, 0.07f));
            upperB = Limb("UpperArmB", Hoodie, UpperArmLen, 0.1f, iSpine, 2.5f, out int iUpperB);
            foreB = Limb("ForeArmB", Hoodie, ForeArmLen, 0.085f, iUpperB, 1.8f, out _);
            V(foreB, "VisHand", Shapes.Cube, Skin, new Vector3(0f, -ForeArmLen - 0.04f, 0f), id, new Vector3(0.05f, 0.09f, 0.07f));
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
            V(t, "VisShoe", Shapes.Cube, Shoe, new Vector3(0.05f, -0.035f, 0f), Quaternion.identity, new Vector3(0.27f, 0.07f, 0.1f));
            V(t, "VisSole", Shapes.Cube, Sole, new Vector3(0.05f, -0.072f, 0f), Quaternion.identity, new Vector3(0.275f, 0.016f, 0.104f));
            AddSegment(name, t, parent, 1f, false, 0f, 0f, new Vector3(0.05f, -0.04f, 0f), new Vector3(0.27f, 0.08f, 0.1f), 30f);
            return t;
        }

        // ---------- posing ----------

        static float Ease(float p) => p * p * (3f - 2f * p);

        public void Animate(float dt, RigState s)
        {
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 12f);
            crouch = Mathf.Lerp(crouch, s.Crouch, k);
            lean = Mathf.Lerp(lean, s.Lean, k);
            armsOut = Mathf.Lerp(armsOut, s.ArmsOut, k);
            look = Mathf.Lerp(look, s.Fakie ? 65f : -65f, k * 0.6f);
            float tilt = s.Manual == 1 ? -14f : s.Manual == 2 ? 14f : 0f;
            manualTilt = Mathf.Lerp(manualTilt, tilt, k);
            if (s.Grab > 0) grab = s.Grab;
            grabBlend = dt <= 0f ? (s.Grab > 0 ? 1f : 0f) : Mathf.MoveTowards(grabBlend, s.Grab > 0 ? 1f : 0f, dt * 7f);

            popTimer += dt;
            pushTimer += dt;
            landTimer += dt;

            // ----- board -----
            float popPitch = popTimer < 0.28f ? (nollieFlip ? 1f : -1f) * 26f * Mathf.Sin(Mathf.PI * popTimer / 0.28f) : 0f;
            float pitch = manualTilt + popPitch;
            float tiltLift = Mathf.Abs(Mathf.Sin(pitch * Mathf.Deg2Rad)) * 0.22f;  // it pivots on the truck that stays down
            float flipP = 0f;
            if (flipping)
            {
                flipTime += dt;
                flipP = Mathf.Clamp01(flipTime / flipDuration);
                if (flipP >= 1f) flipping = false;
            }
            float trickLift = flipping ? Mathf.Sin(Mathf.PI * flipP) * 0.2f : 0f;
            float grabLift = grabBlend * 0.42f;

            Quaternion pitchQ = Quaternion.Euler(pitch, 0f, -lean * 6f);
            Quaternion flipQ = flipping
                ? Quaternion.AngleAxis(shoveAmount * Ease(flipP), Vector3.up) * Quaternion.AngleAxis(flipAmount * Ease(flipP), Vector3.forward)
                : Quaternion.identity;
            BoardPivot.localPosition = new Vector3(0f, PivotY + tiltLift + trickLift + grabLift, 0f);
            BoardPivot.localRotation = pitchQ * flipQ;

            // ----- feet follow the board's pop and tilt, not its flips -----
            Vector3 feetBase = new Vector3(0f, PivotY + tiltLift + grabLift, 0f);
            float feetLift = flipping ? Mathf.Sin(Mathf.PI * flipP) * 0.26f : 0f;
            Vector3 front = feetBase + pitchQ * FrontFoot + Vector3.up * feetLift;
            Vector3 back = feetBase + pitchQ * BackFoot + Vector3.up * feetLift;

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

            // ----- body -----
            float hipY = Mathf.Lerp(HipStand, HipCrouch, c) + (tiltLift + grabLift) * 0.25f + feetLift * 0.35f;
            float manualShift = Mathf.Clamp(manualTilt / 14f, -1f, 1f) * 0.1f;   // hips go back over the tail
            hips.localPosition = new Vector3(lean * 0.07f - c * 0.05f - grabBlend * 0.05f, hipY, manualShift);
            hips.localRotation = Quaternion.Euler(0f, 0f, -lean * 10f);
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
            Quaternion feetRot = transform.rotation * pitchQ;
            footF.SetPositionAndRotation(ankF, feetRot * Quaternion.Euler(0f, -8f, 0f));
            footB.SetPositionAndRotation(ankB, feetRot * Quaternion.Euler(0f, 8f, 0f));

            // arms: relaxed, out for balance, or reaching for a grab
            Vector3 shF = spine.TransformPoint(new Vector3(0f, 0.46f, 0.21f));
            Vector3 shB = spine.TransformPoint(new Vector3(0f, 0.46f, -0.21f));
            Vector3 handF = Vector3.Lerp(hips.TransformPoint(new Vector3(0.12f, 0.05f, 0.36f)), spine.TransformPoint(new Vector3(0.05f, 0.35f, 0.78f)), armsOut);
            Vector3 handB = Vector3.Lerp(hips.TransformPoint(new Vector3(0.06f, -0.02f, -0.36f)), spine.TransformPoint(new Vector3(0.02f, 0.3f, -0.78f)), armsOut);
            if (grabBlend > 0.001f)
            {
                Vector3 g = BoardPivot.TransformPoint(GrabPoint(grab));
                if (grab == 1 || grab == 3) handB = Vector3.Lerp(handB, g, grabBlend);
                else handF = Vector3.Lerp(handF, g, grabBlend);
            }
            SolveLimb(upperF, foreF, shF, handF, UpperArmLen, ForeArmLen + 0.05f, -rideRight * 0.4f + rideFwd * 0.6f - rideUp * 0.3f);
            SolveLimb(upperB, foreB, shB, handB, UpperArmLen, ForeArmLen + 0.05f, -rideRight * 0.4f - rideFwd * 0.6f - rideUp * 0.3f);
        }

        static Vector3 GrabPoint(int g)
        {
            switch (g)
            {
                case 1: return new Vector3(0.1f, 0f, 0.02f);    // indy: back hand, toe edge
                case 2: return new Vector3(-0.1f, 0f, 0.04f);   // melon: front hand, heel edge
                case 3: return new Vector3(0f, 0.02f, -0.34f);  // tail grab
                default: return new Vector3(0f, 0.02f, 0.34f);  // nose grab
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
