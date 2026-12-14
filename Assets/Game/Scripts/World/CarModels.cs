using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The parked cars' shapes, built in code once per kind and shared by every car of that kind. A car is lofted along
    /// its length from cross-sections: the lower body (rounded sides that bulge a little at the shoulder, a crowned
    /// hood and trunk, cut out over each wheel for its arch) and the cabin on top (the side glass leaning in, the roof,
    /// the windscreen and rear window as the sloping parts). Each part goes into the mesh for its material: paint,
    /// glass, black trim (the sills, bumpers' lower edges, grille, B-pillars, door seams, handles, wheel wells, the
    /// rims' dark insides), lamps, plates, tyres and alloy rims, so a car is a handful of draws in a block's batch.
    /// Car space: x to the right, y up, z toward the nose, the origin on the ground under the middle of the car.
    /// </summary>
    public static class CarModels
    {
        public class Model
        {
            public Mesh Paint, Glass, Trim, HeadLights, TailLights, Plates, Tyres, Rims;
            public float Length, Width, Height;
        }

        // A kind's shape: keys are (z, y), rear to front, smoothed between; window ranges are (from z, to z).
        struct Spec
        {
            public float L, W, R, AxleF, AxleR, Sill, Tumble, Inset, Crown, Tyre;
            public Vector2[] Top, Roof, Windows;
            public float[] Seams, Handles;
            public bool TallTail, BigGrille;
        }

        static Spec Make(Props.CarKind kind)
        {
            switch (kind)
            {
                case Props.CarKind.Hatch:
                    return new Spec
                    {
                        L = 4.0f, W = 1.76f, R = 0.31f, AxleF = 1.27f, AxleR = -1.3f, Sill = 0.29f, Tumble = 0.17f, Inset = 0.09f,
                        Crown = 0.035f, Tyre = 0.2f, TallTail = true,
                        Top = V(-2.0f, 0.8f, -1.93f, 0.96f, -1.6f, 0.99f, 0.85f, 0.97f, 1.4f, 0.88f, 1.88f, 0.76f, 2.0f, 0.64f),
                        Roof = V(-1.96f, 0.99f, -1.86f, 1.36f, -1.62f, 1.46f, 0.25f, 1.48f, 0.42f, 1.45f, 0.95f, 0.97f),
                        Windows = V(-1.52f, -0.11f, -0.03f, 0.72f),
                        Seams = new[] { 0.88f, -0.07f, -0.98f }, Handles = new[] { -0.02f, -0.95f },
                    };
                case Props.CarKind.Suv:
                    return new Spec
                    {
                        L = 4.7f, W = 1.9f, R = 0.37f, AxleF = 1.45f, AxleR = -1.38f, Sill = 0.42f, Tumble = 0.12f, Inset = 0.08f,
                        Crown = 0.03f, Tyre = 0.23f, TallTail = true, BigGrille = true,
                        Top = V(-2.35f, 0.95f, -2.28f, 1.12f, -2.0f, 1.16f, 1.1f, 1.15f, 1.7f, 1.1f, 2.2f, 1.0f, 2.35f, 0.84f),
                        Roof = V(-2.27f, 1.16f, -2.15f, 1.74f, -1.9f, 1.82f, 0.42f, 1.83f, 0.6f, 1.79f, 1.12f, 1.15f),
                        Windows = V(-2.04f, -1.3f, -1.2f, -0.08f, 0.02f, 0.86f),
                        Seams = new[] { 1.02f, -0.03f, -0.96f }, Handles = new[] { 0.08f, -0.88f },
                    };
                case Props.CarKind.Van:
                    return new Spec
                    {
                        L = 5.0f, W = 1.95f, R = 0.36f, AxleF = 1.65f, AxleR = -1.55f, Sill = 0.4f, Tumble = 0.05f, Inset = 0.03f,
                        Crown = 0.04f, Tyre = 0.23f, TallTail = true, BigGrille = true,
                        Top = V(-2.5f, 0.92f, -2.45f, 1.08f, 1.3f, 1.08f, 1.8f, 1.06f, 2.35f, 0.98f, 2.5f, 0.8f),
                        Roof = V(-2.48f, 1.08f, -2.45f, 2.0f, -2.32f, 2.08f, 1.08f, 2.08f, 1.3f, 2.0f, 1.86f, 1.08f),
                        Windows = V(0.42f, 1.5f),
                        Seams = new[] { 1.2f, 0.36f, 0.26f, -0.92f }, Handles = new[] { 0.45f, -0.8f },
                    };
                default:
                    return new Spec
                    {
                        L = 4.6f, W = 1.8f, R = 0.32f, AxleF = 1.38f, AxleR = -1.32f, Sill = 0.3f, Tumble = 0.19f, Inset = 0.09f,
                        Crown = 0.035f, Tyre = 0.21f,
                        Top = V(-2.3f, 0.8f, -2.18f, 0.93f, -1.9f, 0.98f, -1.2f, 0.99f, 0.95f, 0.97f, 1.6f, 0.9f, 2.15f, 0.79f, 2.3f, 0.66f),
                        Roof = V(-1.25f, 0.99f, -0.75f, 1.4f, -0.58f, 1.44f, 0.35f, 1.45f, 0.52f, 1.42f, 1.0f, 0.97f),
                        Windows = V(-0.62f, -0.06f, 0.04f, 0.8f),
                        Seams = new[] { 0.94f, -0.01f, -0.86f }, Handles = new[] { 0.1f, -0.74f },
                    };
            }
        }

        static Vector2[] V(params float[] f)
        {
            var v = new Vector2[f.Length / 2];
            for (int i = 0; i < v.Length; i++) v[i] = new Vector2(f[2 * i], f[2 * i + 1]);
            return v;
        }

        static readonly Dictionary<Props.CarKind, Model> models = new Dictionary<Props.CarKind, Model>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => models.Clear();

        public static Model Get(Props.CarKind kind)
        {
            if (!models.TryGetValue(kind, out Model m) || m == null || m.Paint == null) models[kind] = m = Build(Make(kind));
            return m;
        }

        // ------------------------------------------------------------------ the shape along the car

        static float Lin(Vector2[] k, float z)
        {
            if (z <= k[0].x) return k[0].y;
            for (int i = 1; i < k.Length; i++)
                if (z <= k[i].x) return Mathf.Lerp(k[i - 1].y, k[i].y, (z - k[i - 1].x) / Mathf.Max(k[i].x - k[i - 1].x, 1e-4f));
            return k[k.Length - 1].y;
        }

        // the keys joined by straight lines, then the corners rounded off over about 15 cm
        static float Smooth(Vector2[] k, float z) =>
            (Lin(k, z - 0.08f) + 2f * Lin(k, z - 0.04f) + 3f * Lin(k, z) + 2f * Lin(k, z + 0.04f) + Lin(k, z + 0.08f)) / 9f;

        // how far into the rounding at the very nose or tail z is (0 more than 6 cm in, 1 at the end), on a circle
        static float EndRound(Spec s, float z)
        {
            float d = Mathf.Min(s.L * 0.5f - z, z + s.L * 0.5f);
            if (d >= 0.06f) return 0f;
            float u = 1f - Mathf.Max(d, 0f) / 0.06f;
            return 1f - Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
        }

        static float Top(Spec s, float z) => Smooth(s.Top, z) - 0.06f * EndRound(s, z);

        static float Roof(Spec s, float z) => Smooth(s.Roof, z);

        static float HalfW(Spec s, float z)
        {
            float zf = s.L * 0.5f, zr = -zf;
            float ef = Mathf.Clamp01((z - (zf - 0.6f)) / 0.6f), er = Mathf.Clamp01((zr + 0.6f - z) / 0.6f);
            return s.W * 0.5f * (1f - 0.05f * ef * ef - 0.04f * er * er - 0.12f * EndRound(s, z));
        }

        // the sill, rising under the overhangs, and the arch over each wheel
        static float Bottom(Spec s, float z)
        {
            float zf = s.L * 0.5f, zr = -zf;
            float b = s.Sill + 0.07f * Mathf.Clamp01((z - (s.AxleF + 0.4f)) / Mathf.Max(zf - s.AxleF - 0.4f, 0.1f))
                             + 0.09f * Mathf.Clamp01((s.AxleR - 0.4f - z) / Mathf.Max(s.AxleR - 0.4f - zr, 0.1f));
            float ra = s.R + 0.07f;
            foreach (float a in new[] { s.AxleF, s.AxleR })
            {
                float dz = z - a;
                if (Mathf.Abs(dz) < ra) b = Mathf.Max(b, s.R + Mathf.Sqrt(ra * ra - dz * dz));
            }
            return b + 0.05f * EndRound(s, z);
        }

        // ------------------------------------------------------------------ building

        // One mesh in the making. Triangles are turned to face the way they're told is out, so the lofts needn't care
        // which way round their points go.
        class MB
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<int> T = new List<int>();

            public int Add(Vector3 p) { V.Add(p); return V.Count - 1; }

            public void Tri(int a, int b, int c, Vector3 outward)
            {
                Vector3 n = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
                if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, outward) < 0f) { int t = b; b = c; c = t; }
                T.Add(a); T.Add(b); T.Add(c);
            }

            public void Quad(int a, int b, int c, int d, Vector3 outward)
            {
                Tri(a, b, c, outward);
                Tri(a, c, d, outward);
            }

            // a box with its own corners on every face (flat shading)
            public void Box(Vector3 centre, Vector3 size, Quaternion rot)
            {
                Vector3 hx = rot * Vector3.right * (size.x * 0.5f), hy = rot * Vector3.up * (size.y * 0.5f), hz = rot * Vector3.forward * (size.z * 0.5f);
                Face(centre + hx, hy, hz); Face(centre - hx, hy, hz);
                Face(centre + hy, hx, hz); Face(centre - hy, hx, hz);
                Face(centre + hz, hx, hy); Face(centre - hz, hx, hy);
                void Face(Vector3 c, Vector3 u, Vector3 v)
                {
                    int a = Add(c - u - v), b = Add(c + u - v), cc = Add(c + u + v), d = Add(c - u + v);
                    Quad(a, b, cc, d, c - centre);
                }
            }

            public Mesh Finish(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(V);
                m.SetTriangles(T, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        // A loft: rings of points at stations along z joined into a skin. Each quad goes to the mesh pick() names (or
        // none), sharing its corners with its neighbours in the same mesh so the skin is smooth within each.
        static void Loft(List<Vector3[]> rings, bool closed, System.Func<int, int, MB> pick, System.Func<int, int, Vector3> outward)
        {
            var maps = new Dictionary<MB, Dictionary<int, int>>();
            int n = rings[0].Length, segs = closed ? n : n - 1;
            int Idx(MB mb, int r, int i)
            {
                if (!maps.TryGetValue(mb, out var map)) maps[mb] = map = new Dictionary<int, int>();
                int key = r * 256 + i;
                if (!map.TryGetValue(key, out int k)) map[key] = k = mb.Add(rings[r][i]);
                return k;
            }
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < segs; i++)
                {
                    MB mb = pick(r, i);
                    if (mb == null) continue;
                    int j = (i + 1) % n;
                    mb.Quad(Idx(mb, r, i), Idx(mb, r, j), Idx(mb, r + 1, j), Idx(mb, r + 1, i), outward(r, i));
                }
        }

        // A surface of revolution round the x axis through c (side +1: its +a faces +x; -1: faces -x). prof is (a, r)
        // pairs; each band faces away from awayFrom in the (a, r) plane.
        static void Lathe(MB mb, Vector3 c, float side, Vector2[] prof, Vector2 awayFrom, int segs = 13)
        {
            int baseIdx = mb.V.Count;
            for (int m = 0; m <= segs; m++)
            {
                float th = m * Mathf.PI * 2f / segs, cs = Mathf.Cos(th), sn = Mathf.Sin(th);
                foreach (var p in prof) mb.Add(c + new Vector3(side * p.x, p.y * cs, p.y * sn));
            }
            int np = prof.Length;
            for (int m = 0; m < segs; m++)
            {
                float th = (m + 0.5f) * Mathf.PI * 2f / segs, cs = Mathf.Cos(th), sn = Mathf.Sin(th);
                for (int k = 0; k + 1 < np; k++)
                {
                    Vector2 mid = (prof[k] + prof[k + 1]) * 0.5f, t = prof[k + 1] - prof[k];
                    Vector2 nrm = new Vector2(-t.y, t.x);
                    if (Vector2.Dot(nrm, mid - awayFrom) < 0f) nrm = -nrm;
                    Vector3 o = new Vector3(side * nrm.x, nrm.y * cs, nrm.y * sn);
                    int a = baseIdx + m * np + k, b = a + 1, d = a + np, e = d + 1;
                    mb.Quad(a, b, e, d, o);
                }
            }
        }

        static Model Build(Spec s)
        {
            var paint = new MB(); var glass = new MB(); var trim = new MB();
            var heads = new MB(); var tails = new MB(); var plates = new MB(); var tyres = new MB(); var rims = new MB();
            float zf = s.L * 0.5f, zr = -zf, ra = s.R + 0.07f;

            // ----- the lower body -----
            var zs = new List<float>();
            for (float z = zr; z < zf - 1e-4f;)
            {
                zs.Add(z);
                bool arch = Mathf.Abs(z - s.AxleF) < ra + 0.06f || Mathf.Abs(z - s.AxleR) < ra + 0.06f;
                bool end = z > zf - 0.07f || z < zr + 0.06f;
                z += end ? 0.015f : arch ? 0.065f : 0.2f;
            }
            zs.Add(zf);
            var rings = new List<Vector3[]>();
            foreach (float z in zs) rings.Add(Section(s, z));
            int npt = rings[0].Length, half = npt / 2;
            Loft(rings, true,
                (r, i) => i == 0 || i == npt - 2 || i == npt - 1 ? trim : paint,
                (r, i) =>
                {
                    Vector3 a = rings[r][i], b = rings[r][(i + 1) % npt];
                    if (i == npt - 1) return Vector3.down;
                    Vector3 mid = (a + b) * 0.5f;
                    float zm = (zs[r] + zs[r + 1]) * 0.5f;
                    return mid - new Vector3(0f, (Bottom(s, zm) + Top(s, zm)) * 0.5f, zm);
                });
            // the nose and tail faces
            for (int e = 0; e < 2; e++)
            {
                Vector3[] ring = rings[e == 0 ? 0 : rings.Count - 1];
                Vector3 centre = Vector3.zero;
                foreach (var p in ring) centre += p;
                centre /= ring.Length;
                int ci = paint.Add(centre);
                var idx = new int[ring.Length];
                for (int i = 0; i < ring.Length; i++) idx[i] = paint.Add(ring[i]);
                for (int i = 0; i < ring.Length; i++) paint.Tri(ci, idx[i], idx[(i + 1) % ring.Length], e == 0 ? Vector3.back : Vector3.forward);
            }

            // ----- the cabin -----
            float z0 = s.Roof[0].x, z1 = s.Roof[s.Roof.Length - 1].x, hMax = 0.01f;
            for (float z = z0; z <= z1; z += 0.05f) hMax = Mathf.Max(hMax, Roof(s, z) - Top(s, z));
            var gz = new List<float>();
            for (float z = z0; z < z1 - 1e-4f; z += 0.085f) gz.Add(z);
            gz.Add(z1);
            var grings = new List<Vector3[]>();
            foreach (float z in gz)
            {
                float y0 = Top(s, z) - 0.025f, h = Mathf.Max(0f, Roof(s, z) - Top(s, z)), k = Mathf.Clamp01(h / 0.15f);
                float bw = HalfW(s, z) - s.Inset, rw = bw - s.Tumble * Mathf.Clamp01(h / hMax);
                var pts = new[]
                {
                    new Vector3(bw, y0, z), new Vector3(rw, y0 + h - 0.07f * k, z), new Vector3(rw - 0.035f * k, y0 + h - 0.018f * k, z),
                    new Vector3(rw - 0.11f * k, y0 + h, z), new Vector3(0f, y0 + h + 0.025f * k, z),
                    new Vector3(-rw + 0.11f * k, y0 + h, z), new Vector3(-rw + 0.035f * k, y0 + h - 0.018f * k, z),
                    new Vector3(-rw, y0 + h - 0.07f * k, z), new Vector3(-bw, y0, z),
                };
                grings.Add(pts);
            }
            Loft(grings, false,
                (r, i) =>
                {
                    float zm = (gz[r] + gz[r + 1]) * 0.5f;
                    float slope = Mathf.Abs(Roof(s, zm + 0.02f) - Roof(s, zm - 0.02f)) / 0.04f;
                    if (i == 0 || i == 7) return InWindow(s, zm) ? glass : BetweenWindows(s, zm) ? trim : paint;
                    if (i == 3 || i == 4) return slope > 0.5f ? glass : paint;
                    return paint;
                },
                (r, i) =>
                {
                    float zm = (gz[r] + gz[r + 1]) * 0.5f;
                    Vector3 mid = (grings[r][i] + grings[r][i + 1]) * 0.5f;
                    return mid - new Vector3(0f, Top(s, zm) - 0.2f, zm);
                });

            // ----- wheels, arches' insides -----
            float tw = s.Tyre, ri = s.R * 0.64f;
            foreach (float az in new[] { s.AxleF, s.AxleR })
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float hw = HalfW(s, az);
                    Vector3 c = new Vector3(sx * (hw - tw * 0.5f - 0.02f), s.R, az);
                    Lathe(tyres, c, sx, new[]
                    {
                        new Vector2(-tw * 0.5f, ri), new Vector2(-tw * 0.5f, s.R * 0.88f), new Vector2(-tw * 0.42f, s.R * 0.98f),
                        new Vector2(-tw * 0.25f, s.R), new Vector2(tw * 0.25f, s.R), new Vector2(tw * 0.42f, s.R * 0.98f),
                        new Vector2(tw * 0.5f, s.R * 0.88f), new Vector2(tw * 0.47f, ri),
                    }, new Vector2(0f, (s.R + ri) * 0.5f));
                    // the rim's lip, its dark inside, five spokes and the hub
                    float face = tw * 0.47f;
                    Lathe(rims, c, sx, new[] { new Vector2(face, ri * 1.01f), new Vector2(face - 0.01f, ri * 0.9f), new Vector2(face - 0.03f, ri * 0.84f) },
                        new Vector2(-1f, 0f));
                    Lathe(trim, c, sx, new[] { new Vector2(face - 0.03f, ri * 0.85f), new Vector2(face - 0.07f, ri * 0.78f), new Vector2(face - 0.07f, 0.01f) },
                        new Vector2(-1f, 0f), 10);
                    for (int sp = 0; sp < 5; sp++)
                    {
                        float th = sp * Mathf.PI * 2f / 5f + 0.3f;
                        Vector3 radial = new Vector3(0f, Mathf.Cos(th), Mathf.Sin(th));
                        float r0 = s.R * 0.14f, r1 = ri * 0.86f;
                        rims.Box(c + new Vector3(sx * (face - 0.035f), 0f, 0f) + radial * ((r0 + r1) * 0.5f),
                            new Vector3(0.05f, r1 - r0, 0.03f), Quaternion.LookRotation(Vector3.right, radial));
                    }
                    rims.Box(c + new Vector3(sx * (face - 0.025f), 0f, 0f), new Vector3(0.05f, s.R * 0.3f, s.R * 0.3f), Quaternion.identity);
                    // the wheel well behind the tyre, so the arch shows dark round it rather than the other side
                    trim.Box(new Vector3(sx * (hw - 0.46f), s.R + 0.06f, az), new Vector3(0.42f, ra * 1.9f, ra * 2f), Quaternion.identity);
                }

            // ----- lamps, grille, bumpers' black parts, plates -----
            for (int sx = -1; sx <= 1; sx += 2)
            {
                // the headlamps up under the hood's front edge, sloping back with it, their outer ends swept back round
                // the corner; the tail lamps across the rear corners (upright on the tall kinds)
                float hz = zf - 0.09f, hy = Top(s, hz) - 0.045f;
                float hoodSlope = Mathf.Atan2(Top(s, zf - 0.2f) - Top(s, zf - 0.02f), 0.18f) * Mathf.Rad2Deg;
                heads.Box(new Vector3(sx * (HalfW(s, hz) - 0.3f), hy, hz), new Vector3(0.38f, 0.075f, 0.2f),
                    Quaternion.Euler(0f, sx * 12f, 0f) * Quaternion.Euler(-hoodSlope * 0.5f, 0f, 0f));
                float tz = zr + 0.07f, ty = Top(s, tz) - (s.TallTail ? 0.11f : 0.07f);
                Vector3 tsize = s.TallTail ? new Vector3(0.18f, 0.2f, 0.1f) : new Vector3(0.34f, 0.1f, 0.1f);
                tails.Box(new Vector3(sx * (HalfW(s, zr + 0.03f) - tsize.x * 0.5f - 0.06f), ty, tz), tsize, Quaternion.Euler(0f, -sx * 12f, 0f));
            }
            float fb = Bottom(s, zf - 0.05f), rb = Bottom(s, zr + 0.05f);
            trim.Box(new Vector3(0f, Top(s, zf) - (s.BigGrille ? 0.14f : 0.1f), zf - 0.04f), new Vector3(s.W * (s.BigGrille ? 0.5f : 0.36f), s.BigGrille ? 0.2f : 0.12f, 0.08f), Quaternion.identity);
            trim.Box(new Vector3(0f, fb + 0.06f, zf - 0.05f), new Vector3(s.W * 0.66f, 0.09f, 0.1f), Quaternion.identity);
            trim.Box(new Vector3(0f, rb + 0.05f, zr + 0.05f), new Vector3(s.W * 0.72f, 0.08f, 0.1f), Quaternion.identity);
            plates.Box(new Vector3(0f, fb + 0.2f, zf + 0.003f), new Vector3(0.5f, 0.11f, 0.02f), Quaternion.identity);
            plates.Box(new Vector3(0f, (rb + Top(s, zr)) * 0.5f + 0.04f, zr - 0.003f), new Vector3(0.5f, 0.11f, 0.02f), Quaternion.identity);

            // ----- mirrors, door seams and handles -----
            float zw = s.Roof[s.Roof.Length - 1].x - 0.2f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float my = Top(s, zw) + 0.1f, hw = HalfW(s, zw);
                paint.Box(new Vector3(sx * (hw + 0.07f), my, zw), new Vector3(0.17f, 0.11f, 0.09f), Quaternion.Euler(0f, sx * 6f, 0f));
                trim.Box(new Vector3(sx * (hw - 0.01f), my - 0.03f, zw + 0.01f), new Vector3(0.12f, 0.05f, 0.08f), Quaternion.identity);
                foreach (float z in s.Seams)
                {
                    Vector3[] ring = Section(s, z);
                    for (int i = 1; i < 4; i++)
                    {
                        Vector3 a = ring[sx > 0 ? i : npt - 1 - i], b = ring[sx > 0 ? i + 1 : npt - 2 - i];
                        Vector3 o = new Vector3(sx * 0.003f, 0f, 0f);
                        int p0 = trim.Add(a + o + Vector3.back * 0.005f), p1 = trim.Add(a + o + Vector3.forward * 0.005f);
                        int p2 = trim.Add(b + o + Vector3.forward * 0.005f), p3 = trim.Add(b + o + Vector3.back * 0.005f);
                        trim.Quad(p0, p1, p2, p3, new Vector3(sx, 0f, 0f));
                    }
                }
                foreach (float z in s.Handles)
                    trim.Box(new Vector3(sx * (HalfW(s, z) + 0.006f), Top(s, z) - 0.1f, z), new Vector3(0.03f, 0.028f, 0.14f), Quaternion.identity);
            }

            float roof = 0f;
            foreach (var k in s.Roof) roof = Mathf.Max(roof, k.y);
            return new Model
            {
                Paint = paint.Finish("Car paint"), Glass = glass.Finish("Car glass"), Trim = trim.Finish("Car trim"),
                HeadLights = heads.Finish("Car headlights"), TailLights = tails.Finish("Car tail lights"), Plates = plates.Finish("Car plates"),
                Tyres = tyres.Finish("Car tyres"), Rims = rims.Finish("Car rims"),
                Length = s.L, Width = s.W, Height = roof + s.Crown,
            };
        }

        // The lower body's cross-section at z, from the right sill up and over to the left sill (17 points; the last
        // band, back to the first, is the underside).
        static Vector3[] Section(Spec s, float z)
        {
            float w = HalfW(s, z), b = Bottom(s, z), t = Top(s, z), h = Mathf.Max(t - b, 0.12f), c = s.Crown * (1f - EndRound(s, z));
            var right = new[]
            {
                new Vector2(w - 0.09f, b), new Vector2(w - 0.015f, b + 0.05f), new Vector2(w, b + 0.3f * h),
                new Vector2(w + 0.012f, b + 0.6f * h), new Vector2(w - 0.005f, t - Mathf.Min(0.07f, 0.25f * h)),
                new Vector2(w - 0.05f, t - 0.015f), new Vector2(w - 0.14f, t), new Vector2(w * 0.45f, t + c * 0.8f),
            };
            var ring = new Vector3[right.Length * 2 + 1];
            for (int i = 0; i < right.Length; i++)
            {
                ring[i] = new Vector3(right[i].x, right[i].y, z);
                ring[ring.Length - 1 - i] = new Vector3(-right[i].x, right[i].y, z);
            }
            ring[right.Length] = new Vector3(0f, t + c, z);
            return ring;
        }

        static bool InWindow(Spec s, float z)
        {
            foreach (var w in s.Windows) if (z > w.x && z < w.y) return true;
            return false;
        }

        // the pillar between two side windows
        static bool BetweenWindows(Spec s, float z)
        {
            for (int i = 0; i + 1 < s.Windows.Length; i++) if (z >= s.Windows[i].y && z <= s.Windows[i + 1].x) return true;
            return false;
        }
    }
}
