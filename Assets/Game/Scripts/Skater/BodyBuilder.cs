using System;
using System.Collections.Generic;
using UnityEngine;
using Ring = FlickCity.MeshKit.Ring;

namespace FlickCity
{
    /// <summary>The skater's bones, in the order the skinned mesh uses them.</summary>
    public static class RigBone
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Head = 3,
            ThighF = 4, ShinF = 5, FootF = 6, ThighB = 7, ShinB = 8, FootB = 9,
            UpperF = 10, ForeF = 11, HandF = 12, UpperB = 13, ForeB = 14, HandB = 15,
            Hair = 16, Count = 17;

        public static readonly string[] Names =
        {
            "Hips", "Spine", "Chest", "Head", "ThighF", "ShinF", "FootF", "ThighB", "ShinB", "FootB",
            "UpperArmF", "ForeArmF", "HandF", "UpperArmB", "ForeArmB", "HandB", "Hair",
        };
    }

    /// <summary>
    /// Body measurements for a look, in metres. The bind pose stands with the soles at y = 0,
    /// facing +X with the left side toward +Z (the "F" limbs; they lead on a regular rider).
    /// </summary>
    public struct BodyDims
    {
        public bool Female;
        public float K;            // height scale
        public float W;            // build: girth
        public float Head;         // head size
        public float Ankle, Shin, Thigh, HipHalf, HipsUp, SpineUp, ChestUp, ShoulderUp, NeckUp, HeadUp, ShoulderHalf;
        public float UpperArm, ForeArm, Hand, Foot;

        public float HipJointY => Ankle + Shin + Thigh;
        public float HipsY => HipJointY + HipsUp;
        public float SpineY => HipsY + SpineUp;
        public float ChestY => SpineY + ChestUp;
        public float ShoulderY => SpineY + ShoulderUp;
        public float NeckY => SpineY + NeckUp;
        public float HeadY => SpineY + HeadUp;
        public float LegLength => Thigh + Shin;

        public static BodyDims For(SkaterLook look)
        {
            bool f = look.Female;
            float k = (f ? 0.94f : 1f) * Wardrobe.HeightScale[look.Height];
            float w = Wardrobe.BuildScale[look.Build];
            return new BodyDims
            {
                Female = f,
                K = k,
                W = w,
                Head = f ? 0.95f : 1f,
                Ankle = 0.075f * k,
                Shin = 0.43f * k,
                Thigh = 0.43f * k,
                HipHalf = (f ? 0.094f : 0.09f) * k * Mathf.Lerp(1f, w, 0.5f),
                HipsUp = 0.05f * k,
                SpineUp = 0.07f * k,
                ChestUp = 0.2f * k,
                ShoulderUp = 0.375f * k,
                NeckUp = 0.415f * k,
                HeadUp = 0.525f * k,
                ShoulderHalf = (f ? 0.166f : 0.185f) * k * Mathf.Lerp(1f, w, 0.6f),
                UpperArm = 0.295f * k,
                ForeArm = 0.255f * k,
                Hand = 0.18f * k,
                Foot = (f ? 0.92f : 1f) * Mathf.Lerp(1f, k, 0.5f),
            };
        }
    }

    /// <summary>Where the joints are in the bind pose (rider space), filled in by the rig.</summary>
    public struct BindJoints
    {
        public Vector3 Hips, Spine, Chest, Neck, Head;
        public Vector3 HipF, KneeF, AnkleF, HipB, KneeB, AnkleB;
        public Vector3 ShF, ElF, WrF, ShB, ElB, WrB;
        public Vector3 HairRoot;
    }

    /// <summary>
    /// Makes the skater's body as one skinned mesh: a shaped torso, limbs that bend smoothly at the
    /// joints, hands, a modelled face (eyes, lids, brows, nose, lips, ears), hair, headwear, clothes
    /// and shoes, all painted with vertex colours.
    /// </summary>
    public static class BodyBuilder
    {
        // gloss per material (vertex alpha)
        const float SkinGloss = 0.38f, ClothGloss = 0.12f, DenimGloss = 0.1f, HairGloss = 0.42f, ShoeGloss = 0.3f, SoleGloss = 0.18f;

        // Head rings (head space: origin at the top of the neck, +X face, +Z left): y, centre x, front, back, side.
        struct HeadRing
        {
            public float Y, Cx, RF, RB, RS;
            public HeadRing(float y, float cx, float rf, float rb, float rs) { Y = y; Cx = cx; RF = rf; RB = rb; RS = rs; }
        }

        static readonly HeadRing[] HeadRings =
        {
            new HeadRing(-0.038f, 0.052f, 0.004f, 0.004f, 0.005f),
            new HeadRing(-0.033f, 0.050f, 0.024f, 0.026f, 0.027f),
            new HeadRing(-0.020f, 0.042f, 0.045f, 0.050f, 0.046f),
            new HeadRing(-0.004f, 0.030f, 0.063f, 0.060f, 0.058f),
            new HeadRing(0.012f, 0.020f, 0.077f, 0.072f, 0.064f),
            new HeadRing(0.030f, 0.012f, 0.087f, 0.086f, 0.070f),
            new HeadRing(0.050f, 0.006f, 0.093f, 0.097f, 0.075f),
            new HeadRing(0.072f, 0.002f, 0.095f, 0.103f, 0.078f),
            new HeadRing(0.092f, -0.002f, 0.096f, 0.106f, 0.079f),
            new HeadRing(0.115f, -0.005f, 0.092f, 0.106f, 0.079f),
            new HeadRing(0.140f, -0.008f, 0.083f, 0.100f, 0.075f),
            new HeadRing(0.162f, -0.010f, 0.068f, 0.088f, 0.066f),
            new HeadRing(0.180f, -0.011f, 0.048f, 0.066f, 0.050f),
            new HeadRing(0.193f, -0.012f, 0.026f, 0.038f, 0.028f),
            new HeadRing(0.200f, -0.012f, 0.002f, 0.002f, 0.002f),
        };

        const float HeadBottom = -0.038f, HeadTop = 0.200f, HeadWide = 0.095f;
        const float EyeY = 0.075f, EyeTh = 0.43f;

        class Ctx
        {
            public SkaterLook Look;
            public BodyDims D;
            public BindJoints J;
            public MeshKit Kit;
            public Color Skin, Lip, Top, Accent, Bottom, Sock, Shoe, Sole, Hair, Hat;
            public bool Female;
            public float Hs;   // head scale
            public int Seed;
        }

        public static Mesh Build(SkaterLook look, BodyDims d, BindJoints j, bool mirror)
        {
            var c = new Ctx
            {
                Look = look, D = d, J = j, Kit = new MeshKit(), Female = look.Female, Hs = d.Head * Mathf.Lerp(1f, d.K, 0.3f),
                Seed = 3,
            };
            Color skin = Wardrobe.SkinTones[look.Skin].Color;
            c.Skin = MeshKit.Lin(skin, SkinGloss);
            Color lip = Color.Lerp(skin, new Color(skin.r * 0.86f, skin.g * 0.6f, skin.b * 0.6f), look.Female ? 0.75f : 0.55f);
            c.Lip = MeshKit.Lin(lip, 0.45f);
            c.Top = MeshKit.Lin(Wardrobe.Colors[look.TopColor].Color, ClothGloss);
            c.Accent = MeshKit.Lin(Wardrobe.Colors[look.TopAccent].Color, ClothGloss);
            c.Bottom = MeshKit.Lin(Wardrobe.Colors[look.BottomColor].Color, look.Bottom == 2 ? ClothGloss : DenimGloss);
            c.Sock = MeshKit.Lin(Wardrobe.Colors[look.Socks].Color, ClothGloss);
            c.Shoe = MeshKit.Lin(Wardrobe.Colors[look.ShoeColor].Color, ShoeGloss);
            c.Sole = MeshKit.Lin(Wardrobe.Soles[look.Sole].Color, SoleGloss);
            c.Hair = MeshKit.Lin(Wardrobe.HairColors[look.HairColor].Color, HairGloss);
            c.Hat = MeshKit.Lin(Wardrobe.Colors[look.HatColor].Color, look.Headwear == 5 ? 0.55f : ClothGloss);

            // what each colour is made of (anything else, like pockets, cuffs and laces, is cloth)
            MeshKit kit = c.Kit;
            kit.DefaultKind = MeshKit.Kind.Cloth;
            kit.SetKind(c.Skin, MeshKit.Kind.Skin);
            kit.SetKind(c.Lip, MeshKit.Kind.Skin);
            kit.SetKind(c.Hair, MeshKit.Kind.Hair);
            kit.SetKind(c.Bottom, look.Bottom <= 1 ? MeshKit.Kind.Denim : MeshKit.Kind.Cloth);
            kit.SetKind(c.Sock, MeshKit.Kind.Knit);
            kit.SetKind(c.Hat, look.Headwear == 1 || look.Headwear == 2 ? MeshKit.Kind.Knit
                : look.Headwear == 5 ? MeshKit.Kind.Plain : MeshKit.Kind.Cloth);
            kit.SetKind(c.Shoe, look.Shoes == 1 ? MeshKit.Kind.Plain : MeshKit.Kind.Cloth);   // puffy shoes are leather
            kit.SetKind(c.Sole, MeshKit.Kind.Rubber);

            Torso(c);
            Neck(c);
            Arm(c, true);
            Arm(c, false);
            Leg(c, true);
            Leg(c, false);
            Shoe(c, true);
            Shoe(c, false);
            Head(c);
            Hair(c);
            Headwear(c);
            return c.Kit.ToMesh("Skater body", mirror);
        }

        // ------------------------------------------------------------------ helpers

        static Ring R(Vector3 c, Vector3 f, Vector3 s, float rf, float rb, float rs, Color col, float v, float wrinkle = 0f, float sq = 2f)
        {
            return new Ring { C = c, F = f, S = s, RF = rf, RB = rb, RS = rs, Col = col, V = v, Wrinkle = wrinkle, Sq = sq };
        }

        // Where one garment ends and the next begins at the same spot: a step from the old ring to the new
        // one, painted like the garment on the outside (a hem's underside, or a collar's top edge).
        static void Edge(List<Ring> rings, Ring old, Ring next)
        {
            rings.Add(old);
            if (next.RF + next.RB + next.RS >= old.RF + old.RB + old.RS)
            {
                Ring o = old;
                o.Col = next.Col;
                rings.Add(o);
            }
            else
            {
                Ring n = next;
                n.Col = old.Col;
                rings.Add(n);
            }
            rings.Add(next);
        }

        static List<float> Marks(float from, float to, float step, params float[] extra)
        {
            var m = new List<float>();
            for (float t = from; t < to - step * 0.3f; t += step) m.Add(t);
            m.Add(to);
            foreach (float e in extra)
                if (e > from && e < to) m.Add(e);
            m.Sort();
            // drop plain steps that crowd a garment edge (or the ends)
            bool Keep(float x) => x == from || x == to || Array.IndexOf(extra, x) >= 0;
            for (int i = m.Count - 1; i > 0; i--)
            {
                if (m[i] - m[i - 1] >= 0.003f) continue;
                if (!Keep(m[i]) || m[i] == m[i - 1]) m.RemoveAt(i);
                else if (!Keep(m[i - 1])) m.RemoveAt(i - 1);
            }
            return m;
        }

        // ------------------------------------------------------------------ torso

        // s = 0 at the hip joints, 1 at the base of the neck: cx, front, back, side
        static readonly float[,] TorsoMale =
        {
            { -0.14f, 0.000f, 0.035f, 0.045f, 0.050f },
            { -0.09f, 0.000f, 0.070f, 0.085f, 0.135f },
            { -0.03f, 0.000f, 0.082f, 0.100f, 0.160f },
            { 0.04f, 0.000f, 0.085f, 0.102f, 0.168f },
            { 0.12f, 0.005f, 0.088f, 0.092f, 0.162f },
            { 0.22f, 0.008f, 0.090f, 0.082f, 0.150f },
            { 0.33f, 0.010f, 0.095f, 0.082f, 0.152f },
            { 0.45f, 0.012f, 0.102f, 0.087f, 0.160f },
            { 0.57f, 0.012f, 0.108f, 0.092f, 0.168f },
            { 0.68f, 0.010f, 0.110f, 0.095f, 0.172f },
            { 0.78f, 0.000f, 0.100f, 0.097f, 0.175f },
            { 0.87f, -0.010f, 0.085f, 0.092f, 0.176f },
            { 0.94f, -0.015f, 0.065f, 0.080f, 0.150f },
            { 1.00f, -0.015f, 0.052f, 0.058f, 0.072f },
        };

        static readonly float[,] TorsoFemale =
        {
            { -0.14f, 0.000f, 0.035f, 0.045f, 0.055f },
            { -0.09f, 0.000f, 0.070f, 0.090f, 0.145f },
            { -0.03f, 0.000f, 0.080f, 0.105f, 0.172f },
            { 0.04f, 0.000f, 0.082f, 0.108f, 0.178f },
            { 0.12f, 0.005f, 0.082f, 0.095f, 0.165f },
            { 0.22f, 0.008f, 0.078f, 0.075f, 0.128f },
            { 0.33f, 0.010f, 0.082f, 0.075f, 0.130f },
            { 0.45f, 0.015f, 0.098f, 0.078f, 0.140f },
            { 0.57f, 0.020f, 0.122f, 0.085f, 0.148f },
            { 0.66f, 0.015f, 0.118f, 0.088f, 0.150f },
            { 0.76f, 0.005f, 0.098f, 0.088f, 0.152f },
            { 0.86f, -0.008f, 0.080f, 0.085f, 0.155f },
            { 0.94f, -0.012f, 0.060f, 0.072f, 0.132f },
            { 1.00f, -0.012f, 0.047f, 0.052f, 0.064f },
        };

        static void TorsoAt(Ctx c, float s, out float cx, out float rf, out float rb, out float rs)
        {
            float[,] t = c.Female ? TorsoFemale : TorsoMale;
            int n = t.GetLength(0);
            int i = 0;
            while (i < n - 2 && s > t[i + 1, 0]) i++;
            float u = Mathf.Clamp01((s - t[i, 0]) / (t[i + 1, 0] - t[i, 0]));
            float g = c.D.K * c.D.W;
            cx = Mathf.Lerp(t[i, 1], t[i + 1, 1], u) * c.D.K;
            rf = Mathf.Lerp(t[i, 2], t[i + 1, 2], u) * g;
            rb = Mathf.Lerp(t[i, 3], t[i + 1, 3], u) * g;
            rs = Mathf.Lerp(t[i, 4], t[i + 1, 4], u) * c.D.K * Mathf.Lerp(1f, c.D.W, 0.7f);
        }

        static BoneWeight TorsoWeight(Ctx c, Vector3 p)
        {
            BodyDims d = c.D;
            float y = p.y;
            float a = MeshKit.Smooth(d.HipsY - 0.02f, d.SpineY + 0.05f, y);
            float b = MeshKit.Smooth(d.SpineY + 0.06f, d.ChestY + 0.04f, y);
            float wh = 1f - a, ws = a * (1f - b), wc = a * b;
            float side = Mathf.Abs(p.z);
            // the seat and the crotch go with the thighs
            float wt = MeshKit.Smooth(d.HipJointY + 0.03f, d.HipJointY - 0.07f, y) * Mathf.Clamp01(side / d.HipHalf) * 0.6f;
            // the tops of the shoulders go a little with the arms
            float wa = MeshKit.Smooth(d.ShoulderHalf - 0.075f, d.ShoulderHalf + 0.01f, side)
                       * MeshKit.Smooth(d.ShoulderY - 0.13f, d.ShoulderY - 0.03f, y) * 0.5f;
            // low down the thighs pull on it, high up the arms do; never both
            int extra = wt >= wa ? (p.z >= 0f ? RigBone.ThighF : RigBone.ThighB) : (p.z >= 0f ? RigBone.UpperF : RigBone.UpperB);
            float we = Mathf.Max(wt, wa), rest = 1f - we;
            return MeshKit.Weights(RigBone.Hips, wh * rest, RigBone.Spine, ws * rest, RigBone.Chest, wc * rest, extra, we);
        }

        static void Torso(Ctx c)
        {
            BodyDims d = c.D;
            float y0 = d.HipJointY, y1 = d.NeckY;
            int top = c.Look.Top;   // 0 hoodie, 1 tee, 2 striped, 3 long sleeve, 4 tank
            float ease = top == 0 ? 0.024f : top == 4 ? 0.007f : 0.012f;
            float hemS = top == 0 ? -0.03f : 0.0f;
            float neckS = top == 0 ? 2f : top == 4 ? 0.86f : 0.975f;
            float wrinkle = top == 0 ? 0.045f : 0.025f;
            const float stripe = 0.09f, stripeStart = 0.06f;

            var edges = new List<float> { hemS, hemS + 0.04f, neckS, neckS - 0.025f };
            if (top == 2)
                for (float s = hemS + stripeStart; s < neckS - 0.03f; s += stripe)
                {
                    edges.Add(s);
                    edges.Add(s + stripe * 0.5f);
                }
            List<float> marks = Marks(-0.14f, 1f, 0.035f, edges.ToArray());

            // 0 trousers, 1 the top, 2 skin above the neckline
            int Region(float s) => s < hemS ? 0 : s < neckS ? 1 : 2;
            Ring Make(float s, int region)
            {
                TorsoAt(c, s, out float cx, out float rf, out float rb, out float rs);
                float e = 0f, wr = 0f;
                Color col = c.Skin;
                if (region == 0)
                {
                    e = c.Look.Bottom == 1 ? 0.02f : 0.008f;
                    wr = 0.02f;
                    col = c.Bottom;
                }
                else if (region == 1)
                {
                    e = ease;
                    wr = wrinkle;
                    col = c.Top;
                    if (top == 0)
                    {
                        // a hoodie hangs straight from the chest; its ribbed hem hugs the hips
                        float hang = Mathf.InverseLerp(0.5f, 0.05f, s);
                        rs = Mathf.Max(rs, Mathf.Lerp(rs, 0.165f * d.K * d.W, hang));
                        rf = Mathf.Max(rf, Mathf.Lerp(rf, 0.1f * d.K * d.W, hang));
                        if (s < hemS + 0.04f) { e -= 0.008f; wr = 0.015f; }
                        if (s > 0.96f) e = 0.012f;
                    }
                    if (top == 2 && s >= hemS + stripeStart - 0.001f && Mathf.Repeat(s - hemS - stripeStart + 0.001f, stripe) < stripe * 0.5f)
                        col = c.Accent;
                    if (top != 0 && top != 4 && s >= neckS - 0.026f) col = c.Accent;   // ribbed collar
                }
                return R(new Vector3(cx, Mathf.Lerp(y0, y1, s), 0f), Vector3.right, Vector3.forward, rf + e, rb + e, rs + e, col,
                    s * (y1 - y0) * 4f, wr);
            }

            var rings = new List<Ring>();
            int prevRegion = -1;
            Color prevCol = default;
            foreach (float s in marks)
            {
                int rg = Region(s);
                Ring ring = Make(s, rg);
                if (prevRegion >= 0 && rg != prevRegion)
                {
                    Ring old = Make(s, prevRegion);
                    old.Col = prevCol;
                    Edge(rings, old, ring);
                }
                else if (prevRegion >= 0 && ring.Col != prevCol)
                {
                    Ring old = ring;
                    old.Col = prevCol;
                    rings.Add(old);
                    rings.Add(ring);
                }
                else rings.Add(ring);
                prevRegion = rg;
                prevCol = ring.Col;
            }
            c.Kit.Tube(rings, 28, (p, t) => TorsoWeight(c, p), true, true, 7f, 0.4f, c.Seed);

            if (top == 0) Hoodie(c);
            if (top == 4) TankStraps(c);
        }

        static void Hoodie(Ctx c)
        {
            BodyDims d = c.D;
            BoneWeight wc = MeshKit.W1(RigBone.Chest);
            // the hood, bunched up behind the neck
            c.Kit.Blob(new Vector3(-0.085f * d.K, d.NeckY - 0.025f * d.K, 0f), Quaternion.Euler(0f, 0f, -15f),
                new Vector3(0.07f, 0.075f, 0.135f) * d.K * d.W, c.Top, wc, 14, 9, 0.06f, 5);
            // the collar round the neck
            var col = new List<Ring>();
            for (int i = 0; i < 3; i++)
            {
                float y = d.NeckY - 0.03f * d.K + i * 0.02f * d.K;
                col.Add(R(new Vector3(-0.008f * d.K, y, 0f), Vector3.right, Vector3.forward, 0.072f * d.K, 0.078f * d.K,
                    0.08f * d.K * d.W, c.Top, i * 0.1f, 0.05f));
            }
            c.Kit.Tube(col, 20, (p, t) => wc, true, true, 3f, 0.2f, 9);
            // kangaroo pocket and drawstrings
            TorsoAt(c, 0.28f, out float cx, out float rf, out _, out _);
            float yP = Mathf.Lerp(d.HipJointY, d.NeckY, 0.25f);
            Color pocket = Color.Lerp(c.Top, Color.black, 0.12f);
            pocket.a = ClothGloss;
            c.Kit.Blob(new Vector3(cx + rf + 0.024f, yP, 0f), Quaternion.identity, new Vector3(0.012f, 0.06f, 0.11f) * d.K * d.W,
                pocket, MeshKit.W2(RigBone.Spine, RigBone.Hips, 0.3f), 10, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                TorsoAt(c, 0.86f, out float cx2, out float rf2, out _, out _);
                Vector3 a = new Vector3(cx2 + rf2 + 0.028f, d.NeckY - 0.05f * d.K, 0.035f * s * d.K);
                Vector3 b = a + new Vector3(0.012f, -0.13f * d.K, 0.004f * s);
                var str = new List<Ring>
                {
                    R(a, Vector3.right, Vector3.forward, 0.004f, 0.004f, 0.004f, c.Accent, 0f),
                    R(b, Vector3.right, Vector3.forward, 0.004f, 0.004f, 0.004f, c.Accent, 0.3f),
                };
                c.Kit.Tube(str, 6, (p, t) => wc, true, true, 1f, 1.5f);
            }
        }

        static void TankStraps(Ctx c)
        {
            BodyDims d = c.D;
            for (int s = -1; s <= 1; s += 2)
            {
                var rings = new List<Ring>();
                float z = 0.105f * d.K * s;
                for (int i = 0; i <= 6; i++)
                {
                    float a = Mathf.Lerp(-1.2f, 1.2f, i / 6f);
                    var p = new Vector3(Mathf.Sin(a) * 0.09f * d.K * d.W, d.NeckY - 0.015f * d.K + Mathf.Cos(a) * 0.012f - Mathf.Abs(Mathf.Sin(a)) * 0.05f * d.K, z);
                    rings.Add(R(p, Vector3.up, Vector3.forward, 0.006f, 0.006f, 0.018f, c.Top, i * 0.1f, 0f, 3f));
                }
                c.Kit.Tube(rings, 8, (p, t) => MeshKit.W1(RigBone.Chest), true, true);
            }
        }

        static void Neck(Ctx c)
        {
            BodyDims d = c.D;
            float g = d.K * Mathf.Lerp(1f, d.W, 0.6f) * (c.Female ? 0.88f : 1f);
            float y0 = d.NeckY - 0.04f * d.K, y1 = d.HeadY + 0.035f * d.K;
            var rings = new List<Ring>();
            for (int i = 0; i <= 5; i++)
            {
                float t = i / 5f;
                float y = Mathf.Lerp(y0, y1, t);
                float cx = Mathf.Lerp(-0.008f, 0.012f, t) * d.K;
                rings.Add(R(new Vector3(cx, y, 0f), Vector3.right, Vector3.forward, 0.052f * g, 0.058f * g, 0.055f * g, c.Skin, t));
            }
            c.Kit.Tube(rings, 18, (p, t) =>
            {
                float h = Mathf.InverseLerp(y0, y1, p.y);
                return MeshKit.W2(RigBone.Chest, RigBone.Head, MeshKit.Smooth(0.25f, 0.95f, h));
            }, false, true, 2f, 0.5f);
        }

        // ------------------------------------------------------------------ limbs

        static void Frame(Vector3 a, Vector3 b, Vector3 frontHint, out Vector3 axis, out Vector3 front, out Vector3 side)
        {
            axis = (b - a).normalized;
            front = Vector3.ProjectOnPlane(frontHint, axis).normalized;
            side = Vector3.Cross(axis, front).normalized;
        }

        /// <summary>What covers a limb: cloth from the top down to End (a cuff from CuffFrom), then skin, then socks.</summary>
        struct Garment
        {
            public float End, Ease, Min, Wrinkle, CuffFrom, SockFrom;
            public Color Cloth, Cuff, Sock;

            public static Garment Bare => new Garment { End = -9f, CuffFrom = 9f, SockFrom = 9f };
        }

        // One limb segment from a to b with a radius profile (t, front, back, side) and what it's wearing.
        static void Limb(Ctx c, Vector3 a, Vector3 b, Vector3 frontHint, float[,] profile, float scale, float tStart, float tEnd,
            Garment g, Func<Vector3, float, BoneWeight> weight, float capBulge = 0.7f)
        {
            Frame(a, b, frontHint, out Vector3 axis, out Vector3 front, out Vector3 side);
            float len = Vector3.Distance(a, b);
            var extra = new List<float> { g.End, g.CuffFrom, g.SockFrom };
            for (int i = 0; i < profile.GetLength(0); i++) extra.Add(profile[i, 0]);
            List<float> marks = Marks(tStart, tEnd, 0.07f, extra.ToArray());

            // 0 cloth, 1 cuff, 2 skin, 3 sock
            int Region(float t) => t < g.End ? (t >= g.CuffFrom ? 1 : 0) : t >= g.SockFrom ? 3 : 2;
            Ring Make(float t, int region)
            {
                Profile(profile, t, out float rf, out float rb, out float rs);
                rf *= scale; rb *= scale; rs *= scale;
                float wr = 0f;
                Color col = c.Skin;
                if (region <= 1)
                {
                    rf = Mathf.Max(rf + g.Ease, g.Min);
                    rb = Mathf.Max(rb + g.Ease, g.Min);
                    rs = Mathf.Max(rs + g.Ease, g.Min);
                    wr = g.Wrinkle;
                    col = g.Cloth;
                    if (region == 1)
                    {
                        rf -= 0.006f; rb -= 0.006f; rs -= 0.006f;
                        wr = 0.01f;
                        col = g.Cuff;
                    }
                }
                else if (region == 3)
                {
                    rf += 0.003f; rb += 0.003f; rs += 0.003f;
                    wr = 0.03f;
                    col = g.Sock;
                }
                return R(a + axis * (len * t), front, side, rf, rb, rs, col, t * len * 4f, wr);
            }

            var rings = new List<Ring>();
            int prev = -1;
            Color prevCol = default;
            foreach (float t in marks)
            {
                int rg = Region(t);
                Ring ring = Make(t, rg);
                if (prev >= 0 && rg != prev)
                {
                    Ring old = Make(t, prev);
                    old.Col = prevCol;
                    Edge(rings, old, ring);
                }
                else rings.Add(ring);
                prev = rg;
                prevCol = ring.Col;
            }
            c.Kit.Tube(rings, 16, (p, t) => weight(p, Vector3.Dot(p - a, axis) / len), true, true, 3f, capBulge, c.Seed++);
        }

        static void Profile(float[,] p, float t, out float rf, out float rb, out float rs)
        {
            int n = p.GetLength(0);
            int i = 0;
            while (i < n - 2 && t > p[i + 1, 0]) i++;
            float u = Mathf.Clamp01((t - p[i, 0]) / (p[i + 1, 0] - p[i, 0]));
            rf = Mathf.Lerp(p[i, 1], p[i + 1, 1], u);
            rb = Mathf.Lerp(p[i, 2], p[i + 1, 2], u);
            rs = Mathf.Lerp(p[i, 3], p[i + 1, 3], u);
        }

        static readonly float[,] UpperArmProfile =
        {
            { -0.25f, 0.035f, 0.035f, 0.035f },
            { -0.12f, 0.050f, 0.052f, 0.052f },
            { 0.05f, 0.050f, 0.050f, 0.050f },
            { 0.35f, 0.046f, 0.044f, 0.040f },
            { 0.70f, 0.040f, 0.040f, 0.036f },
            { 1.00f, 0.034f, 0.038f, 0.035f },
            { 1.12f, 0.032f, 0.034f, 0.033f },
        };

        static readonly float[,] ForeArmProfile =
        {
            { -0.12f, 0.032f, 0.034f, 0.033f },
            { 0.00f, 0.035f, 0.038f, 0.036f },
            { 0.20f, 0.037f, 0.036f, 0.038f },
            { 0.60f, 0.030f, 0.028f, 0.031f },
            { 0.95f, 0.021f, 0.020f, 0.027f },
            { 1.02f, 0.020f, 0.019f, 0.026f },
        };

        static void Arm(Ctx c, bool front)
        {
            BodyDims d = c.D;
            BindJoints j = c.J;
            Vector3 sh = front ? j.ShF : j.ShB, el = front ? j.ElF : j.ElB, wr = front ? j.WrF : j.WrB;
            int up = front ? RigBone.UpperF : RigBone.UpperB, fo = front ? RigBone.ForeF : RigBone.ForeB;
            int hand = front ? RigBone.HandF : RigBone.HandB;
            float g = d.K * d.W * (c.Female ? 0.88f : 1f);
            int top = c.Look.Top;
            bool longSleeve = top == 0 || top == 3;
            float ease = top == 0 ? 0.016f : 0.01f;

            Garment upper = Garment.Bare;
            if (top != 4)
            {
                upper = new Garment
                {
                    End = longSleeve ? 9f : 0.42f, Ease = ease, Wrinkle = top == 0 ? 0.04f : 0.025f, Cloth = c.Top,
                    CuffFrom = longSleeve ? 9f : 0.36f, Cuff = c.Accent, SockFrom = 9f,
                };
            }
            // the top starts just above the joint, tucked into the torso, so the shoulder slopes instead of bulging
            Limb(c, sh, el, Vector3.right, UpperArmProfile, g, -0.16f, 1.12f, upper, (p, t) =>
            {
                float wChest = 1f - MeshKit.Smooth(-0.16f, 0.15f, t);
                float wFore = MeshKit.Smooth(0.85f, 1.12f, t);
                return MeshKit.Weights(RigBone.Chest, wChest, up, 1f - wChest - wFore, fo, wFore);
            }, 0.25f);

            Garment lower = Garment.Bare;
            if (longSleeve)
            {
                lower = new Garment
                {
                    End = 0.97f, Ease = ease, Wrinkle = 0.05f, Cloth = c.Top, CuffFrom = 0.86f, Cuff = top == 0 ? c.Top : c.Accent,
                    SockFrom = 9f,
                };
            }
            Limb(c, el, wr, Vector3.right, ForeArmProfile, g, -0.12f, 1.02f, lower, (p, t) =>
            {
                float wUp = 1f - MeshKit.Smooth(-0.12f, 0.15f, t);
                float wHand = MeshKit.Smooth(0.9f, 1.02f, t) * 0.5f;
                return MeshKit.Weights(up, wUp, fo, 1f - wUp - wHand, hand, wHand);
            });

            Hand(c, wr, (wr - el).normalized, front, hand, fo);
        }

        static void Hand(Ctx c, Vector3 wrist, Vector3 down, bool front, int hand, int fore)
        {
            float k = c.D.K * (c.Female ? 0.9f : 1f);
            Vector3 thumb = Vector3.ProjectOnPlane(Vector3.right, down).normalized;      // anterior
            Vector3 palm = Vector3.Cross(down, thumb).normalized;                         // across the palm
            if (Vector3.Dot(palm, front ? Vector3.back : Vector3.forward) < 0f) palm = -palm; // palms face the body
            Quaternion rot = Quaternion.LookRotation(palm, -down);   // x = thumb side(±), y = up the arm, z = into the palm
            BoneWeight wh = MeshKit.W1(hand);
            BoneWeight wWrist = MeshKit.W2(fore, hand, 0.6f);
            // palm, fingers curled a little toward the palm, thumb
            c.Kit.Blob(wrist + down * (0.045f * k), rot, new Vector3(0.042f, 0.05f, 0.017f) * k, c.Skin, wWrist, 10, 7);
            c.Kit.Blob(wrist + down * (0.112f * k) + palm * (0.008f * k), rot * Quaternion.Euler(-12f, 0f, 0f),
                new Vector3(0.038f, 0.045f, 0.014f) * k, c.Skin, wh, 10, 7);
            Vector3 tp = wrist + down * (0.06f * k) + thumb * (0.036f * k) + palm * (0.012f * k);
            c.Kit.Blob(tp, Quaternion.LookRotation(palm, -(down + thumb * 0.6f).normalized), new Vector3(0.012f, 0.032f, 0.012f) * k,
                c.Skin, wh, 8, 6);
        }

        static readonly float[,] ThighProfile =
        {
            { -0.18f, 0.050f, 0.060f, 0.055f },
            { -0.05f, 0.072f, 0.085f, 0.080f },
            { 0.10f, 0.080f, 0.082f, 0.080f },
            { 0.40f, 0.072f, 0.070f, 0.070f },
            { 0.70f, 0.062f, 0.058f, 0.060f },
            { 0.92f, 0.054f, 0.050f, 0.052f },
            { 1.00f, 0.052f, 0.049f, 0.051f },
            { 1.10f, 0.048f, 0.046f, 0.048f },
        };

        static readonly float[,] ShinProfile =
        {
            { -0.10f, 0.048f, 0.046f, 0.048f },
            { 0.00f, 0.050f, 0.050f, 0.050f },
            { 0.12f, 0.045f, 0.060f, 0.050f },
            { 0.30f, 0.042f, 0.066f, 0.052f },
            { 0.55f, 0.036f, 0.048f, 0.043f },
            { 0.80f, 0.030f, 0.034f, 0.034f },
            { 0.95f, 0.028f, 0.030f, 0.031f },
            { 1.02f, 0.026f, 0.028f, 0.029f },
        };

        static void Leg(Ctx c, bool front)
        {
            BodyDims d = c.D;
            BindJoints j = c.J;
            Vector3 hip = front ? j.HipF : j.HipB, knee = front ? j.KneeF : j.KneeB, ankle = front ? j.AnkleF : j.AnkleB;
            int th = front ? RigBone.ThighF : RigBone.ThighB, sh = front ? RigBone.ShinF : RigBone.ShinB;
            int ft = front ? RigBone.FootF : RigBone.FootB;
            float g = d.K * d.W * (c.Female ? 0.97f : 1f);
            int bottom = c.Look.Bottom;   // 0 jeans, 1 baggy, 2 slim, 3 shorts
            float ease = bottom == 1 ? 0.03f : bottom == 2 ? 0.005f : 0.013f;
            float wrinkle = bottom == 1 ? 0.07f : bottom == 2 ? 0.02f : 0.035f;
            float thighMin = bottom == 1 ? 0.095f * d.K : bottom == 3 ? 0.078f * d.K : 0f;

            var thighCloth = new Garment
            {
                End = bottom == 3 ? 0.98f : 9f, Ease = ease, Min = thighMin, Wrinkle = wrinkle, Cloth = c.Bottom, CuffFrom = 9f, SockFrom = 9f,
            };
            Limb(c, hip, knee, Vector3.right, ThighProfile, g, -0.18f, 1.1f, thighCloth, (p, t) =>
            {
                float wHips = 1f - MeshKit.Smooth(-0.18f, 0.2f, t);
                float wShin = MeshKit.Smooth(0.85f, 1.12f, t);
                return MeshKit.Weights(RigBone.Hips, wHips, th, 1f - wHips - wShin, sh, wShin);
            });

            float shinMin = bottom == 1 ? 0.085f * d.K : bottom == 0 ? 0.055f * d.K : 0f;
            var shinCloth = new Garment
            {
                End = bottom == 3 ? -9f : 0.93f, Ease = ease, Min = shinMin, Wrinkle = wrinkle, Cloth = c.Bottom, CuffFrom = 9f,
                SockFrom = bottom == 3 ? 0.72f : 9f, Sock = c.Sock,
            };
            Limb(c, knee, ankle, Vector3.right, ShinProfile, g, -0.1f, 1.02f, shinCloth, (p, t) =>
            {
                float wThigh = 1f - MeshKit.Smooth(-0.1f, 0.15f, t);
                float wFoot = MeshKit.Smooth(0.86f, 1.0f, t) * 0.6f;
                return MeshKit.Weights(th, wThigh, sh, 1f - wThigh - wFoot, ft, wFoot);
            });
        }

        // ------------------------------------------------------------------ shoes

        // x along the foot from the ankle, then the sole-top height, upper top and half width (shoe space: ground at 0)
        static readonly float[,] ShoeLow =
        {
            { -0.078f, 0.024f, 0.058f, 0.022f },
            { -0.070f, 0.016f, 0.082f, 0.038f },
            { -0.045f, 0.016f, 0.090f, 0.045f },
            { 0.000f, 0.016f, 0.086f, 0.048f },
            { 0.040f, 0.016f, 0.082f, 0.050f },
            { 0.080f, 0.016f, 0.070f, 0.053f },
            { 0.120f, 0.016f, 0.058f, 0.054f },
            { 0.160f, 0.016f, 0.048f, 0.050f },
            { 0.190f, 0.016f, 0.040f, 0.043f },
            { 0.210f, 0.019f, 0.033f, 0.030f },
        };

        static void Shoe(Ctx c, bool front)
        {
            BodyDims d = c.D;
            Vector3 ankle = front ? c.J.AnkleF : c.J.AnkleB;
            int ft = front ? RigBone.FootF : RigBone.FootB;
            BoneWeight w = MeshKit.W1(ft);
            int style = c.Look.Shoes;   // 0 vulc, 1 puffy, 2 high-top
            float k = d.Foot;
            float puff = style == 1 ? 1f : 0f;
            float sole = style == 1 ? 0.03f : 0.02f;
            Vector3 o = new Vector3(ankle.x, ankle.y - d.Ankle, ankle.z);   // under the ankle, on the ground

            var upper = new List<Ring>();
            int n = ShoeLow.GetLength(0);
            for (int i = 0; i < n; i++)
            {
                float x = ShoeLow[i, 0], yb = ShoeLow[i, 1] + (sole - 0.02f), yt = ShoeLow[i, 2] + (sole - 0.02f), hw = ShoeLow[i, 3];
                hw += puff * 0.006f;
                yt += puff * 0.008f;
                if (style == 2 && x > -0.075f && x < 0.06f)
                {
                    // high-top collar round the ankle
                    float u = Mathf.InverseLerp(-0.075f, 0.06f, x);
                    yt += Mathf.Sin(u * Mathf.PI) * 0.075f;
                }
                if (style == 1 && x > -0.06f && x < 0.05f) yt += 0.008f;   // padded collar
                Vector3 cc = o + new Vector3(x * k, (yb + yt) * 0.5f * k, 0f);
                upper.Add(R(cc, Vector3.up, Vector3.forward, (yt - yb) * 0.5f * k, (yt - yb) * 0.5f * k, hw * k, c.Shoe, i * 0.2f, 0f, 2.6f));
            }
            c.Kit.Tube(upper, 16, (p, t) => w, true, true, 2f, 0.5f);

            // sole (and the vulc foxing stripe round it)
            var soleRings = new List<Ring>();
            for (int i = 0; i < n; i++)
            {
                float x = ShoeLow[i, 0], hw = ShoeLow[i, 3] + 0.004f + puff * 0.008f;
                if (i == 0) x -= 0.006f;
                if (i == n - 1) x += 0.008f;
                Vector3 cc = o + new Vector3(x * k, sole * 0.5f * k, 0f);
                soleRings.Add(R(cc, Vector3.up, Vector3.forward, sole * 0.5f * k, sole * 0.5f * k, hw * k, c.Sole, i * 0.2f, 0f, 4f));
            }
            c.Kit.Tube(soleRings, 16, (p, t) => w, true, true, 2f, 0.3f);

            // laces down the top
            Color lace = Color.Lerp(c.Shoe, new Color(0.85f, 0.85f, 0.85f, ShoeGloss), 0.4f);
            var laces = new List<Ring>();
            for (int i = 0; i <= 5; i++)
            {
                float x = Mathf.Lerp(0.025f, 0.125f, i / 5f);
                float yt = Mathf.Lerp(0.083f, 0.06f, i / 5f) + (sole - 0.02f) + puff * 0.008f;
                laces.Add(R(o + new Vector3(x * k, (yt + 0.001f) * k, 0f), Vector3.up, Vector3.forward, 0.004f * k, 0.004f * k,
                    0.017f * k, lace, i * 0.2f, 0f, 3f));
            }
            c.Kit.Tube(laces, 10, (p, t) => w, true, true);

            // a stripe on each side, in the sole colour
            for (int s = -1; s <= 1; s += 2)
            {
                float hw = (0.052f + puff * 0.006f) * k;
                Vector3 sp = o + new Vector3(0.07f * k, (0.046f + sole - 0.02f) * k, hw * s);
                Vector3 radii = style == 2 ? new Vector3(0.018f, 0.018f, 0.003f) : new Vector3(0.05f, 0.0045f, 0.0025f);
                Vector3 pos = style == 2 ? o + new Vector3(-0.02f * k, 0.1f * k, 0.0478f * k * s) : sp;
                c.Kit.Blob(pos, Quaternion.Euler(0f, 0f, style == 2 ? 0f : 12f), radii * k, c.Sole, w, 10, 6);
            }
        }

        // ------------------------------------------------------------------ head

        static HeadRing HeadAt(float y)
        {
            int n = HeadRings.Length;
            if (y <= HeadRings[0].Y) return HeadRings[0];
            if (y >= HeadRings[n - 1].Y) return HeadRings[n - 1];
            int i = 0;
            while (i < n - 2 && y > HeadRings[i + 1].Y) i++;
            HeadRing a = HeadRings[i], b = HeadRings[i + 1];
            float u = (y - a.Y) / (b.Y - a.Y);
            // round the joins a little
            u = u * u * (3f - 2f * u) * 0.35f + u * 0.65f;
            return new HeadRing(y, Mathf.Lerp(a.Cx, b.Cx, u), Mathf.Lerp(a.RF, b.RF, u), Mathf.Lerp(a.RB, b.RB, u), Mathf.Lerp(a.RS, b.RS, u));
        }

        // A point on the skull in head space (unscaled), th = 0 the face, ±π/2 the ears, π the back.
        static Vector3 HeadPoint(Ctx c, float y, float th)
        {
            HeadRing r = HeadAt(y);
            float ca = Mathf.Cos(th), sa = Mathf.Sin(th);
            float rs = r.RS;
            if (y < 0.035f) rs *= c.Female ? 0.9f : 1.04f;   // jaw
            return new Vector3(r.Cx + (ca > 0f ? r.RF : r.RB) * ca, y, rs * sa);
        }

        static Vector3 HeadNormal(Ctx c, float y, float th)
        {
            const float e = 0.002f;
            Vector3 dy = HeadPoint(c, Mathf.Min(y + e, HeadTop), th) - HeadPoint(c, Mathf.Max(y - e, HeadBottom), th);
            Vector3 dt = HeadPoint(c, y, th + 0.02f) - HeadPoint(c, y, th - 0.02f);
            Vector3 n = Vector3.Cross(dt, dy);
            HeadRing r = HeadAt(y);
            Vector3 out0 = HeadPoint(c, y, th) - new Vector3(r.Cx, y - 0.02f, 0f);
            if (n.sqrMagnitude < 1e-12f) n = out0;
            if (Vector3.Dot(n, out0) < 0f) n = -n;
            return n.normalized;
        }

        // Head space → bind space.
        static Vector3 HP(Ctx c, Vector3 local) => c.J.Head + local * c.Hs;

        static void Head(Ctx c)
        {
            BoneWeight wh = MeshKit.W1(RigBone.Head);
            bool stubble = !c.Female && c.Look.FacialHair == 1;
            Color stubbleCol = Color.Lerp(c.Skin, c.Hair, 0.33f);
            stubbleCol.a = SkinGloss * 0.7f;
            c.Kit.SetKind(stubbleCol, MeshKit.Kind.Skin);

            // the skull and face, rows from chin to crown
            const int rows = 30, segs = 30;
            int cols = segs + 1;
            var p = new Vector3[rows * cols];
            var col = new Color[rows * cols];
            var uv = new Vector2[rows * cols];
            var w = new BoneWeight[rows * cols];
            for (int i = 0; i < rows; i++)
            {
                float v = i / (float)(rows - 1);
                float y = Mathf.Lerp(HeadBottom, HeadTop, 0.5f - 0.5f * Mathf.Cos(v * Mathf.PI));
                for (int j = 0; j < cols; j++)
                {
                    float th = (j % segs) / (float)segs * Mathf.PI * 2f;
                    Vector3 q = HeadPoint(c, y, th);
                    // eye sockets, cheekbones, a chin
                    float ts = Mathf.DeltaAngle(th * Mathf.Rad2Deg, 0f) * Mathf.Deg2Rad;
                    float dEye = Mathf.Min(Sq((ts - EyeTh) / 0.16f), Sq((ts + EyeTh) / 0.16f)) + Sq((y - EyeY) / 0.013f);
                    float dCheek = Mathf.Min(Sq((ts - 0.85f) / 0.25f), Sq((ts + 0.85f) / 0.25f)) + Sq((y - 0.045f) / 0.02f);
                    float push = -0.0035f * Mathf.Exp(-dEye) + 0.002f * Mathf.Exp(-dCheek);
                    if (!c.Female) push += 0.003f * Mathf.Exp(-Sq(ts / 0.25f) - Sq((y + 0.022f) / 0.012f));
                    if (Mathf.Abs(push) > 1e-5f) q += HeadNormal(c, y, th) * push;
                    int k = i * cols + j;
                    p[k] = HP(c, q);
                    Color sc = c.Skin;
                    if (stubble)
                    {
                        float beard = Mathf.Abs(ts) < 1.45f && y < 0.04f && y > -0.036f ? 1f : 0f;
                        bool mouth = Mathf.Abs(ts) < 0.38f && y > -0.002f && y < 0.03f;
                        bool upperLip = Mathf.Abs(ts) < 0.4f && y >= 0.026f && y < 0.04f;
                        if ((beard > 0f && !mouth) || upperLip) sc = stubbleCol;
                    }
                    col[k] = sc;
                    uv[k] = new Vector2(0.5f, 0.5f);
                    w[k] = wh;
                }
            }
            c.Kit.Grid(p, col, uv, w, rows, cols, HP(c, new Vector3(0f, 0.08f, 0f)));

            Face(c, wh);
        }

        static float Sq(float x) => x * x;

        // A feature sitting on the face at (y, th), pushed out along the skin's normal.
        static void Feature(Ctx c, float y, float th, float outward, Vector3 radii, Color col, Vector3 extraEuler, Vector3 shift = default,
            int lon = 8, int lat = 6)
        {
            Vector3 n = HeadNormal(c, y, th);
            Vector3 t = Vector3.Cross(Vector3.up, n).normalized;   // across the face
            Vector3 up = Vector3.Cross(n, t).normalized;
            // local x = into/out of the skin, y = up the face, z = across it: radii are (out, up, across)
            Quaternion rot = Quaternion.LookRotation(t, up) * Quaternion.Euler(extraEuler);
            Vector3 q = HeadPoint(c, y, th) + n * outward + shift;
            c.Kit.Blob(HP(c, q), rot, radii * c.Hs, col, MeshKit.W1(RigBone.Head), lon, lat);
        }

        static void Face(Ctx c, BoneWeight wh)
        {
            bool f = c.Female;
            Color white = MeshKit.Lin(new Color(0.93f, 0.92f, 0.89f), 0.85f);
            Color iris = MeshKit.Lin(Wardrobe.EyeColors[c.Look.Eyes].Color, 0.9f);
            Color pupil = MeshKit.Lin(new Color(0.02f, 0.02f, 0.02f), 0.95f);
            Color brow = c.Hair;
            brow.a = 0.2f;
            if (c.Look.Hair == 0 && !f) brow = MeshKit.Lin(Wardrobe.HairColors[Mathf.Min(c.Look.HairColor, 2)].Color, 0.2f);
            Color lash = MeshKit.Lin(new Color(0.05f, 0.04f, 0.04f), 0.3f);
            c.Kit.SetKind(white, MeshKit.Kind.Eye);
            c.Kit.SetKind(iris, MeshKit.Kind.Eye);
            c.Kit.SetKind(pupil, MeshKit.Kind.Eye);
            c.Kit.SetKind(brow, MeshKit.Kind.Hair);
            c.Kit.SetKind(lash, MeshKit.Kind.Hair);

            for (int s = -1; s <= 1; s += 2)
            {
                float th = EyeTh * s;
                Vector3 n = HeadNormal(c, EyeY, th);
                float er = f ? 0.0118f : 0.0112f;
                Vector3 eyeC = HeadPoint(c, EyeY, th) - n * (er - 0.003f);
                c.Kit.Blob(HP(c, eyeC), Quaternion.identity, new Vector3(er, er * 0.92f, er * 1.08f) * c.Hs, white, wh, 10, 8);
                // iris and pupil look straight ahead (z of the disc along the gaze)
                Quaternion gaze = Quaternion.LookRotation(new Vector3(1f, 0f, -0.06f * s).normalized);
                Vector3 look = gaze * Vector3.forward;
                c.Kit.Blob(HP(c, eyeC + look * (er * 0.9f)), gaze, new Vector3(0.0062f, 0.0062f, 0.0022f) * c.Hs, iris, wh, 10, 6);
                c.Kit.Blob(HP(c, eyeC + look * (er * 1.0f)), gaze, new Vector3(0.0028f, 0.0028f, 0.0012f) * c.Hs, pupil, wh, 8, 5);

                // lids give the eye its shape
                Vector3 t = Vector3.Cross(Vector3.up, n).normalized;
                Quaternion lidRot = Quaternion.LookRotation(t, Vector3.Cross(n, t));
                c.Kit.Blob(HP(c, eyeC + Vector3.up * 0.0074f + n * 0.0016f), lidRot * Quaternion.Euler(0f, 0f, 6f * s),
                    new Vector3(0.0105f, 0.0064f, 0.014f) * c.Hs, c.Skin, wh, 10, 6);
                c.Kit.Blob(HP(c, eyeC - Vector3.up * 0.0088f + n * 0.0012f), lidRot,
                    new Vector3(0.0098f, 0.0042f, 0.0128f) * c.Hs, c.Skin, wh, 10, 6);
                if (f)
                    c.Kit.Blob(HP(c, eyeC + Vector3.up * 0.0064f + n * 0.0098f), lidRot * Quaternion.Euler(0f, 0f, 6f * s),
                        new Vector3(0.0024f, 0.0017f, 0.0138f) * c.Hs, lash, wh, 8, 4);

                // brows
                Feature(c, 0.095f, 0.44f * s, 0.003f, new Vector3(f ? 0.0035f : 0.0048f, f ? 0.0028f : 0.0042f, 0.0185f), brow,
                    new Vector3(6f * s, 0f, 0f));

                // ears
                Feature(c, 0.06f, (Mathf.PI * 0.5f + 0.1f) * s, 0.004f, new Vector3(0.0085f, 0.029f, 0.018f), c.Skin,
                    new Vector3(0f, 0f, 0f), Vector3.zero, 10, 7);
                // nostril wings
                Feature(c, 0.035f, 0.13f * s, 0.0032f, new Vector3(0.0062f, 0.0062f, 0.0082f), c.Skin, Vector3.zero);
            }

            // nose: a bridge that widens to the tip
            float nk = f ? 0.88f : 1f;
            Feature(c, 0.062f, 0f, 0.0042f * nk, new Vector3(0.0105f, 0.026f, 0.0088f) * nk, c.Skin, new Vector3(0f, 0f, -16f),
                Vector3.zero, 10, 8);
            Feature(c, 0.04f, 0f, 0.0078f * nk, new Vector3(0.0112f, 0.0098f, 0.0118f) * nk, c.Skin, Vector3.zero, Vector3.zero, 10, 8);
            // lips (the chin is in the skull's shape)
            float lk = f ? 1.12f : 1f;
            Feature(c, 0.0155f, 0f, 0.0004f, new Vector3(0.0052f * lk, 0.0042f * lk, 0.0195f), c.Lip, Vector3.zero, Vector3.zero, 10, 6);
            Feature(c, 0.0055f, 0f, 0.0003f, new Vector3(0.006f * lk, 0.0048f * lk, 0.0172f), c.Lip, Vector3.zero, Vector3.zero, 10, 6);

            // facial hair
            if (!f && c.Look.FacialHair == 2) Beard(c, false);
            if (!f && c.Look.FacialHair == 3) Beard(c, true);
        }

        // ------------------------------------------------------------------ shells over the head (hair, hats, beards)

        // The surface under a shell: the skull, or for long hair below the widest ring, a curtain hanging straight down.
        static Vector3 ShellBase(Ctx c, float y, float th, bool hang, out Vector3 n)
        {
            if (hang && y < HeadWide)
            {
                Vector3 top = HeadPoint(c, HeadWide, th);
                n = HeadNormal(c, HeadWide, th);
                n = new Vector3(n.x, 0f, n.z).normalized;
                float drop = HeadWide - y;
                // hair falls in a little under the jaw, then out over the shoulders
                float flare = -0.08f * Mathf.Min(drop, 0.06f) + 0.12f * Mathf.Max(0f, drop - 0.12f);
                return new Vector3(top.x, y, top.z) + n * flare;
            }
            n = HeadNormal(c, Mathf.Clamp(y, HeadBottom + 0.003f, HeadTop - 0.002f), th);
            return HeadPoint(c, y, th);
        }

        /// <summary>
        /// A shell over the head. For each direction th, it runs from <paramref name="edge"/>(th) up to the
        /// crown (h = 0 → 1) and stands <paramref name="thick"/>(th, h) off the skull.
        /// </summary>
        static void Shell(Ctx c, Func<float, float> edge, Func<float, float, float> thick, Func<float, float, Color> color,
            bool hang, int rows, int segs, Func<float, float, BoneWeight> weight, float thLo = -Mathf.PI, float thHi = Mathf.PI,
            float topY = HeadTop, bool twoSided = false, float uvAround = 6f, Func<float, float> topOf = null)
        {
            bool closed = thHi - thLo > 6.2f;
            int cols = segs + 1;
            var p = new Vector3[rows * cols];
            var pin = twoSided ? new Vector3[rows * cols] : null;
            var col = new Color[rows * cols];
            var uv = new Vector2[rows * cols];
            var w = new BoneWeight[rows * cols];
            for (int i = 0; i < rows; i++)
            {
                float h = i / (float)(rows - 1);
                for (int j = 0; j < cols; j++)
                {
                    float th = closed ? thLo + (j % segs) / (float)segs * (thHi - thLo) : Mathf.Lerp(thLo, thHi, j / (float)segs);
                    float y0 = edge(th);
                    // rows bunch up toward the edge so it stays crisp
                    float hh = h * h * 0.4f + h * 0.6f;
                    float yTop = topOf != null ? topOf(th) : topY;
                    float y = Mathf.Lerp(y0, yTop, hh);
                    Vector3 b = ShellBase(c, y, th, hang, out Vector3 n);
                    float t = thick(th, h);
                    if (h >= 1f && yTop >= HeadTop)
                    {
                        // one point at the crown, or the shell comes to a spike
                        b = HeadPoint(c, HeadTop, 0f);
                        n = Vector3.up;
                        t = thick(0f, 1f);
                    }
                    int k = i * cols + j;
                    p[k] = HP(c, b + n * t);
                    if (twoSided) pin[k] = HP(c, b + n * Mathf.Min(t * 0.4f, Mathf.Max(0.002f, t - 0.008f)));
                    col[k] = color(th, h);
                    uv[k] = new Vector2(j / (float)segs * uvAround, h * 0.6f);
                    w[k] = weight(y, th);
                }
            }
            Vector3 inside = HP(c, new Vector3(0f, 0.09f, 0f));
            if (hang) inside = HP(c, new Vector3(0.01f, 0.02f, 0f));
            c.Kit.Grid(p, col, uv, w, rows, cols, inside);
            if (twoSided)
            {
                c.Kit.Grid(pin, col, uv, w, rows, cols, inside, true);
                // close the bottom edge between the outer and inner layers
                var ep = new Vector3[2 * cols];
                var ec = new Color[2 * cols];
                var eu = new Vector2[2 * cols];
                var ew = new BoneWeight[2 * cols];
                for (int j = 0; j < cols; j++)
                {
                    ep[j] = p[j];
                    ep[cols + j] = pin[j];
                    ec[j] = ec[cols + j] = col[j];
                    eu[j] = eu[cols + j] = uv[j];
                    ew[j] = ew[cols + j] = w[j];
                }
                Vector3 below = p[cols / 2] + Vector3.up * 0.1f;
                c.Kit.Grid(ep, ec, eu, ew, 2, cols, below);
            }
        }

        static float Noise(float th, float h, int seed) => Mathf.PerlinNoise(seed * 3.1f + th * 2.2f, h * 7f + seed);

        // Hairline height round the head: th = 0 the forehead, π the nape.
        static float Hairline(Ctx c, float th, int style)
        {
            float a = Mathf.Abs(Mathf.DeltaAngle(th * Mathf.Rad2Deg, 0f)) * Mathf.Deg2Rad;   // 0 front .. π back
            float front = style == 3 ? 0.118f : style == 7 ? 0.13f : 0.142f;
            float temple = style == 3 ? 0.1f : 0.128f;
            float side = style == 3 || style == 7 ? 0.06f : c.Female ? 0.075f : 0.085f;
            float back = style == 3 ? -0.012f : style == 1 ? 0.012f : 0.0f;
            if (a < 0.6f) return Mathf.Lerp(front, temple, MeshKit.Smooth(0f, 0.6f, a));
            if (a < 1.45f) return Mathf.Lerp(temple, side, MeshKit.Smooth(0.6f, 1.45f, a));
            return Mathf.Lerp(side, back, MeshKit.Smooth(1.45f, 2.6f, a));
        }

        // How far a hat's crown stands off the skull (hair under it is clamped below this).
        static bool HatCovers(Ctx c, float y, float th, out float hatEdge)
        {
            int hw = c.Look.Headwear;
            hatEdge = 99f;
            if (hw == 0) return false;
            hatEdge = HatEdge(c, th);
            return y > hatEdge;
        }

        static float HatEdge(Ctx c, float th)
        {
            int hw = c.Look.Headwear;
            float ca = Mathf.Cos(th);
            if (hw == 4) ca = -ca;   // cap backwards
            float front, back, side;
            switch (hw)
            {
                case 1: case 2: front = 0.128f; back = 0.055f; side = 0.085f; break;   // beanies
                case 3: case 4: front = 0.132f; back = 0.085f; side = 0.1f; break;     // caps
                default: front = 0.13f; back = 0.035f; side = 0.075f; break;          // helmet
            }
            return ca >= 0f ? Mathf.Lerp(side, front, ca * ca) : Mathf.Lerp(side, back, ca * ca);
        }

        static float HatThick(Ctx c) => c.Look.Headwear == 5 ? 0.03f : c.Look.Headwear >= 3 ? 0.012f : 0.017f;

        static void Hair(Ctx c)
        {
            int style = c.Look.Hair;   // bald, buzz, short, shaggy, long, ponytail, bun, curly
            if (style == 0) return;
            float t0 = style == 1 ? 0.0035f : style == 2 ? 0.011f : style == 3 ? 0.02f : style == 7 ? 0.042f : 0.009f;
            float bumps = style == 1 ? 0f : style == 2 ? 0.006f : style == 3 ? 0.012f : style == 7 ? 0.022f : 0.004f;
            if (style == 4) { t0 = 0.013f; bumps = 0.005f; }
            bool hang = style == 4;
            bool hat = c.Look.Headwear != 0;
            float hatT = HatThick(c);
            int seed = 21 + style;

            Func<float, float> edge = th =>
            {
                float y = Hairline(c, th, style);
                if (hang)
                {
                    float a = Mathf.Abs(Mathf.DeltaAngle(th * Mathf.Rad2Deg, 0f)) * Mathf.Deg2Rad;
                    // long hair falls past the jaw at the sides and to the shoulders at the back
                    float drop = Mathf.Lerp(-0.08f, -0.2f, MeshKit.Smooth(1.3f, Mathf.PI, a));
                    y = Mathf.Lerp(y, drop, MeshKit.Smooth(0.72f, 1.05f, a));
                }
                return y;
            };
            Func<float, float, float> thick = (th, h) =>
            {
                float t = t0 * MeshKit.Smooth(0f, hang ? 0.02f : 0.12f, h)
                          + bumps * (Noise(th, h, seed) - 0.5f) * 2f * MeshKit.Smooth(0f, 0.2f, h) * MeshKit.Smooth(1f, 0.8f, h);
                if (style == 7) t += 0.012f * MeshKit.Smooth(0.2f, 0.6f, h);
                if (style == 2 || style == 3) t += 0.006f * MeshKit.Smooth(0.5f, 0.9f, h);   // fuller on top
                if (hang) t = Mathf.Max(t, 0.004f);
                if (hat)
                {
                    float y = Mathf.Lerp(edge(th), HeadTop, h * h * 0.4f + h * 0.6f);
                    if (HatCovers(c, y - 0.006f, th, out _)) t = Mathf.Min(t, hatT - 0.006f);
                }
                return t;
            };
            Func<float, float, BoneWeight> weight = (y, th) =>
            {
                if (!hang) return MeshKit.W1(RigBone.Head);
                float swing = MeshKit.Smooth(0.04f, -0.12f, y);
                return MeshKit.W2(RigBone.Head, RigBone.Hair, swing * 0.8f);
            };
            Color hc = c.Hair;
            Shell(c, edge, thick, (th, h) => hc, hang, hang ? 22 : 14, 32, weight, -Mathf.PI, Mathf.PI, HeadTop, hang, 8f);

            if (style == 5) Ponytail(c);
            if (style == 6)
                c.Kit.Blob(HP(c, new Vector3(-0.085f, 0.165f, 0f)), Quaternion.Euler(0f, 0f, 30f), new Vector3(0.036f, 0.042f, 0.044f) * c.Hs,
                    c.Hair, MeshKit.W1(RigBone.Head), 12, 9, 0.12f, 4);
        }

        static void Ponytail(Ctx c)
        {
            // tied at the back of the crown, hanging down; the lower part swings on the hair bone
            Vector3 root = HeadPoint(c, 0.125f, Mathf.PI) + new Vector3(-0.012f, 0f, 0f);
            var pts = new[]
            {
                root,
                root + new Vector3(-0.035f, -0.012f, 0f),
                root + new Vector3(-0.055f, -0.06f, 0f),
                root + new Vector3(-0.055f, -0.13f, 0f),
                root + new Vector3(-0.045f, -0.2f, 0f),
                root + new Vector3(-0.035f, -0.24f, 0f),
            };
            float[] radius = { 0.012f, 0.02f, 0.024f, 0.021f, 0.013f, 0.004f };
            var rings = new List<Ring>();
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 tan = (pts[Mathf.Min(i + 1, pts.Length - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 f = Vector3.ProjectOnPlane(Vector3.back, tan).normalized;
                Vector3 s = Vector3.Cross(tan, f);
                Color col = i == 1 ? MeshKit.Lin(Wardrobe.Colors[c.Look.TopAccent].Color, 0.4f) : c.Hair;
                if (i == 1)
                {
                    rings.Add(R(HP(c, pts[i] - tan * 0.006f), f, s, radius[i] * c.Hs, radius[i] * c.Hs, radius[i] * c.Hs, c.Hair, i * 0.3f));
                    rings.Add(R(HP(c, pts[i] - tan * 0.006f), f, s, radius[i] * c.Hs, radius[i] * c.Hs, radius[i] * c.Hs, col, i * 0.3f));
                    rings.Add(R(HP(c, pts[i] + tan * 0.006f), f, s, radius[i] * c.Hs, radius[i] * c.Hs, radius[i] * c.Hs, col, i * 0.3f));
                    rings.Add(R(HP(c, pts[i] + tan * 0.006f), f, s, radius[i] * 1.1f * c.Hs, radius[i] * 1.1f * c.Hs, radius[i] * 1.1f * c.Hs, c.Hair, i * 0.3f));
                    continue;
                }
                rings.Add(R(HP(c, pts[i]), f, s, radius[i] * c.Hs, radius[i] * c.Hs, radius[i] * 1.15f * c.Hs, col, i * 0.3f, 0.12f));
            }
            Vector3 hr = HP(c, root);
            c.Kit.Tube(rings, 10, (p, t) =>
            {
                float d = Vector3.Distance(p, hr) / c.Hs;
                return MeshKit.W2(RigBone.Head, RigBone.Hair, MeshKit.Smooth(0.02f, 0.09f, d));
            }, true, true, 3f, 0.6f, 31);
        }

        static void Beard(Ctx c, bool moustacheOnly)
        {
            Color hc = c.Hair;
            BoneWeight wh = MeshKit.W1(RigBone.Head);
            if (!moustacheOnly)
            {
                // along the jaw from ear to ear: under the lower lip on the chin, up the cheeks to the sideburns
                Shell(c, th => -0.036f + 0.02f * MeshKit.Smooth(0.8f, 1.5f, Mathf.Abs(th)),
                    (th, h) => 0.0055f * MeshKit.Smooth(0f, 0.15f, h) * MeshKit.Smooth(1f, 0.7f, h) + 0.002f * (Noise(th, h, 5) - 0.5f),
                    (th, h) => hc, false, 9, 26, (y, th) => wh, -1.5f, 1.5f, 0.05f, false, 6f,
                    th => Mathf.Lerp(Mathf.Lerp(-0.008f, 0.05f, MeshKit.Smooth(0.33f, 0.75f, Mathf.Abs(th))), 0.075f,
                        MeshKit.Smooth(1.15f, 1.45f, Mathf.Abs(th))));
            }
            // moustache over the upper lip
            Shell(c, th => 0.022f + 0.012f * Mathf.Abs(th), (th, h) => 0.0045f * MeshKit.Smooth(0f, 0.3f, h) * MeshKit.Smooth(1f, 0.6f, h),
                (th, h) => hc, false, 5, 12, (y, th) => wh, -0.5f, 0.5f, 0.036f);
        }

        static void Headwear(Ctx c)
        {
            int hw = c.Look.Headwear;   // none, beanie, pom beanie, cap, cap backwards, helmet
            if (hw == 0) return;
            float T = HatThick(c);
            Color main = c.Hat;
            Color dark = Color.Lerp(main, Color.black, 0.35f);
            dark.a = main.a;
            Color accent = MeshKit.Lin(Wardrobe.Colors[c.Look.TopAccent].Color, main.a);
            if (hw == 5)
            {
                // the helmet is all hard plastic
                c.Kit.SetKind(dark, MeshKit.Kind.Plain);
                c.Kit.SetKind(accent, MeshKit.Kind.Plain);
            }
            BoneWeight wh = MeshKit.W1(RigBone.Head);
            bool afro = c.Look.Hair == 7;
            if (afro) T += 0.02f;

            if (hw == 1 || hw == 2)
            {
                // knitted beanie with a folded cuff, slouching back a little
                Shell(c, th => HatEdge(c, th),
                    (th, h) =>
                    {
                        // the knit slouches out at the back, then rounds over the crown
                        float slouch = MeshKit.Smooth(0.35f, 0.7f, h) * MeshKit.Smooth(1f, 0.82f, h) * Mathf.Max(0f, -Mathf.Cos(th));
                        float t = T + (h < 0.22f ? 0.006f : 0f) + 0.016f * slouch
                                  + 0.0015f * (Noise(th * 4f, h, 3) - 0.5f) * MeshKit.Smooth(1f, 0.8f, h);
                        return h <= 0f ? 0.002f : t;
                    },
                    (th, h) => h < 0.22f ? main : Color.Lerp(main, dark, 0.12f), false, 16, 32, (y, th) => wh);
                if (hw == 2)
                    c.Kit.Blob(HP(c, new Vector3(-0.02f, HeadTop + T + 0.03f, 0f)), Quaternion.identity, Vector3.one * 0.032f * c.Hs,
                        accent, wh, 12, 9, 0.18f, 7);
                return;
            }
            if (hw == 3 || hw == 4)
            {
                float dir = hw == 3 ? 0f : Mathf.PI;
                // six-panel crown, a button on top, and the brim
                Shell(c, th => HatEdge(c, th), (th, h) => h <= 0f ? 0.002f : T + 0.004f * MeshKit.Smooth(0.3f, 0.8f, h),
                    (th, h) => main, false, 14, 32, (y, th) => wh);
                c.Kit.Blob(HP(c, new Vector3(-0.012f, HeadTop + T + 0.002f, 0f)), Quaternion.identity, new Vector3(0.008f, 0.004f, 0.008f) * c.Hs,
                    main, wh, 8, 5);
                const int rows = 5, cols = 13;
                var grid = new Vector3[rows, cols];
                for (int j = 0; j < cols; j++)
                {
                    float th = dir + Mathf.Lerp(-1.15f, 1.15f, j / (float)(cols - 1));
                    float y0 = HatEdge(c, th);
                    Vector3 basePt = HeadPoint(c, y0, th) + HeadNormal(c, y0, th) * (T * 0.6f);
                    Vector3 fwd = new Vector3(Mathf.Cos(dir), 0f, 0f);
                    Vector3 radial = new Vector3(Mathf.Cos(th), 0f, Mathf.Sin(th));
                    Vector3 outDir = (fwd * 0.75f + radial * 0.5f).normalized;
                    float len = 0.075f * Mathf.Cos((j / (float)(cols - 1) - 0.5f) * 2.2f);
                    for (int i = 0; i < rows; i++)
                    {
                        float u = i / (float)(rows - 1);
                        float sideDrop = Sq(j / (float)(cols - 1) - 0.5f) * 0.03f;
                        grid[i, j] = HP(c, basePt + outDir * (len * u) + Vector3.down * (u * (0.012f + sideDrop)));
                    }
                }
                c.Kit.Slab(grid, Vector3.up, 0.004f * c.Hs, main, wh);
                return;
            }
            // skate helmet: a thick rounded shell with a rim, vents and a chin strap
            Shell(c, th => HatEdge(c, th),
                (th, h) =>
                {
                    if (h <= 0f) return 0.004f;
                    float t = T;
                    float vent = Mathf.Abs(Mathf.Sin(th * 3f)) < 0.18f && h > 0.35f && h < 0.8f ? -0.006f : 0f;
                    return t + vent;
                },
                (th, h) =>
                {
                    if (h < 0.1f) return accent;
                    if (Mathf.Abs(Mathf.Sin(th * 3f)) < 0.18f && h > 0.35f && h < 0.8f) return dark;
                    return main;
                }, false, 16, 36, (y, th) => wh);
            Color strap = MeshKit.Lin(new Color(0.08f, 0.08f, 0.09f), 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = HeadPoint(c, 0.075f, (Mathf.PI * 0.5f - 0.05f) * s) + new Vector3(0f, 0f, 0.012f * s);
                Vector3 b = HeadPoint(c, -0.03f, 0.55f * s) + new Vector3(0.0f, -0.004f, 0.004f * s);
                var rings = new List<Ring>();
                for (int i = 0; i <= 4; i++)
                {
                    float u = i / 4f;
                    Vector3 q = Vector3.Lerp(a, b, u) + new Vector3(0f, 0f, 0.012f * s) * Mathf.Sin(u * Mathf.PI);
                    rings.Add(R(HP(c, q), Vector3.right, Vector3.forward, 0.006f * c.Hs, 0.006f * c.Hs, 0.0018f * c.Hs, strap, u, 0f, 3f));
                }
                c.Kit.Tube(rings, 6, (p, t) => wh, true, true);
            }
        }
    }
}
