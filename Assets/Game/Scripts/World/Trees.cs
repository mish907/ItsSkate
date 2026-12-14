using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlickCity
{
    /// <summary>
    /// Street trees and palms: a bark trunk that tapers into a few branches, and a crown of leaf cards cut out of a
    /// leaf texture drawn in code (the FlickCity/Foliage shader: both sides, light through the leaves, a little wind).
    /// The cards' normals point out from the middle of the crown, so it shades like a round mass of leaves.
    /// </summary>
    public static class Trees
    {
        static Texture2D atlas;
        static readonly Dictionary<int, Material> leafMats = new Dictionary<int, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            atlas = null;
            leafMats.Clear();
        }

        // ------------------------------------------------------------------ trees

        /// <summary>A broadleaf street tree standing on basePos (in b's space), about 6 m tall at scale 1.</summary>
        public static void Tree(Transform b, Vector3 basePos, float scale, System.Random rng)
        {
            var root = new GameObject("Tree").transform;
            root.SetParent(b, false);
            root.localPosition = basePos;
            root.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

            // trunk and branches
            var bark = new TubeBuilder();
            float trunkH = 2.5f * scale, r0 = 0.16f * scale;
            Vector3 lean = new Vector3(R(rng, -0.15f, 0.15f), 0f, R(rng, -0.15f, 0.15f)) * scale;
            Vector3 top = new Vector3(0f, trunkH, 0f) + lean;
            bark.Tube(Vector3.zero, top, r0 * 1.25f, r0 * 0.8f, 8);
            Vector3 crown = top + Vector3.up * (1.5f * scale);
            int branches = 4 + rng.Next(2);
            var tips = new List<Vector3>();
            for (int i = 0; i < branches; i++)
            {
                float a = (i + R(rng, -0.25f, 0.25f)) / branches * Mathf.PI * 2f;
                Vector3 tip = top + new Vector3(Mathf.Cos(a) * R(rng, 0.9f, 1.4f), R(rng, 1.2f, 2.0f), Mathf.Sin(a) * R(rng, 0.9f, 1.4f)) * scale;
                bark.Tube(top - Vector3.up * 0.2f * scale, tip, r0 * 0.6f, r0 * 0.18f, 6);
                tips.Add(tip);
            }
            bark.Tube(top - Vector3.up * 0.1f * scale, crown + Vector3.up * 0.8f * scale, r0 * 0.6f, r0 * 0.15f, 6);
            var trunk = bark.Make(root, "Trunk", Palette.Get(Palette.Trunk));
            var col = trunk.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, trunkH * 0.5f, 0f);
            col.radius = r0 * 1.1f;
            col.height = trunkH;

            // the crown: clumps of crossed leaf cards round the branch tips and over the top
            var leaves = new CardBuilder();
            float rx = 2.3f * scale, ry = 1.9f * scale;
            Vector3 centre = crown + Vector3.up * (0.2f * scale);
            int clumps = 16 + rng.Next(6);
            for (int i = 0; i < clumps; i++)
            {
                Vector3 p;
                if (i < tips.Count) p = tips[i] + Vector3.up * 0.3f * scale;
                else
                {
                    Vector3 d = Random3(rng);
                    d.y = Mathf.Abs(d.y) * 0.9f - 0.15f;
                    p = centre + new Vector3(d.x * rx, d.y * ry, d.z * rx) * R(rng, 0.45f, 0.95f);
                }
                float size = R(rng, 1.5f, 2.2f) * scale;
                Color tint = Color.Lerp(new Color(0.78f, 0.86f, 0.72f), new Color(1.08f, 1.05f, 0.85f), Mathf.Clamp01((p.y - centre.y) / ry * 0.5f + 0.5f));
                tint *= R(rng, 0.9f, 1.08f);
                leaves.Clump(p, centre, size, 3, rng, tint, 0f, 0.5f);
            }
            leaves.Make(root, "Leaves", LeafMaterial(0));
        }

        /// <summary>A palm: a tall, slightly curved ringed trunk and a head of drooping fronds.</summary>
        public static void Palm(Transform b, Vector3 basePos, float height, System.Random rng)
        {
            var root = new GameObject("Palm").transform;
            root.SetParent(b, false);
            root.localPosition = basePos;
            root.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

            var bark = new TubeBuilder();
            Vector3 bend = new Vector3(R(rng, 0.3f, 0.7f), 0f, R(rng, -0.2f, 0.2f));
            Vector3 prev = Vector3.zero;
            int segs = 6;
            for (int i = 1; i <= segs; i++)
            {
                float t = i / (float)segs;
                Vector3 p = new Vector3(0f, height * t, 0f) + bend * (t * t);
                bark.Tube(prev, p, Mathf.Lerp(0.2f, 0.15f, (i - 1f) / segs), Mathf.Lerp(0.2f, 0.15f, t), 8);
                prev = p;
            }
            var trunk = bark.Make(root, "Palm trunk", Palette.Get(Palette.Trunk));
            var col = trunk.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.radius = 0.2f;
            col.height = height;

            var fronds = new CardBuilder();
            Vector3 head = prev;
            int n = 10 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                float yaw = i * (360f / n) + R(rng, -12f, 12f);
                float rise = R(rng, -15f, 35f);
                fronds.Frond(head, yaw, rise, R(rng, 2.6f, 3.4f), R(rng, 0.9f, 1.2f), rng);
            }
            fronds.Make(root, "Fronds", LeafMaterial(1));
        }

        // ------------------------------------------------------------------ bushes and hedges

        /// <summary>
        /// A shrub standing on basePos: a low rounded mass of leaf clumps, <paramref name="radius"/> across its middle
        /// and <paramref name="height"/> tall, with a box you bump into if <paramref name="solid"/>.
        /// </summary>
        public static void Bush(Transform b, Vector3 basePos, float radius, float height, System.Random rng, bool solid = true)
        {
            var root = new GameObject("Bush").transform;
            root.SetParent(b, false);
            root.localPosition = basePos;
            root.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            var leaves = new CardBuilder();
            Vector3 centre = new Vector3(0f, height * 0.5f, 0f);
            int clumps = Mathf.Clamp(Mathf.RoundToInt(radius * radius * 9f + 4f), 5, 16);
            Color shade = Color.Lerp(new Color(0.72f, 0.82f, 0.62f), new Color(0.9f, 0.95f, 0.72f), (float)rng.NextDouble());
            for (int i = 0; i < clumps; i++)
            {
                Vector3 d = Random3(rng);
                d.y = Mathf.Abs(d.y) * 0.8f - 0.1f;
                Vector3 p = centre + new Vector3(d.x * radius, d.y * height * 0.5f, d.z * radius) * R(rng, 0.35f, 0.8f);
                Color tint = shade * Mathf.Lerp(0.78f, 1.06f, Mathf.Clamp01(p.y / height)) * R(rng, 0.92f, 1.05f);
                leaves.Clump(p, centre - Vector3.up * (height * 0.2f), R(rng, 0.9f, 1.25f) * Mathf.Max(radius, height * 0.6f), 3, rng, tint, 0f, 0.5f);
            }
            leaves.Make(root, "Bush leaves", LeafMaterial(0));
            if (solid)
            {
                var box = root.gameObject.AddComponent<BoxCollider>();
                box.center = centre;
                box.size = new Vector3(radius * 1.5f, height, radius * 1.5f);
            }
        }

        /// <summary>
        /// A clipped hedge from a to c (both on the ground): a dense green core you can't see through, covered in
        /// leaf clumps so its top and sides are ragged, and solid.
        /// </summary>
        public static void Hedge(Transform b, Vector3 a, Vector3 c, float height, float width, System.Random rng)
        {
            Vector3 along = c - a;
            along.y = 0f;
            float len = along.magnitude;
            if (len < 0.3f) return;
            Vector3 dir = along / len;
            Quaternion q = Quaternion.LookRotation(dir);
            Vector3 mid = (a + c) * 0.5f;
            var core = Shapes.Visual(b, "Hedge", Shapes.Cube, HedgeCore, mid + Vector3.up * (height * 0.45f), q,
                new Vector3(width * 0.8f, height * 0.9f, len - 0.1f), 0.1f, true);
            core.AddComponent<BoxCollider>();

            var root = new GameObject("Hedge leaves").transform;
            root.SetParent(b, false);
            root.localPosition = mid;
            var leaves = new CardBuilder();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            int n = Mathf.Max(2, Mathf.CeilToInt(len / 0.45f));
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n - 0.5f;
                for (int row = 0; row < 3; row++)
                {
                    // two rows down the sides, one along the top
                    Vector3 off = row == 2 ? Vector3.up * height * R(rng, 0.88f, 1f)
                        : side * ((row == 0 ? -1f : 1f) * width * 0.42f) + Vector3.up * height * R(rng, 0.3f, 0.75f);
                    Vector3 p = dir * (t * len) + off;
                    Vector3 centre = dir * (t * len) + Vector3.up * (height * 0.45f);
                    Color tint = new Color(0.62f, 0.74f, 0.52f) * R(rng, 0.88f, 1.06f) * (row == 2 ? 1.1f : 1f);
                    leaves.Clump(p, centre, R(rng, 0.65f, 0.9f), 2, rng, tint, 0f, 0.5f);
                }
            }
            leaves.Make(root, "Hedge leaves", LeafMaterial(0));
        }

        /// <summary>The colour inside a hedge, where the leaves are in their own shade.</summary>
        public static readonly Color HedgeCore = new Color(0.11f, 0.17f, 0.07f);

        /// <summary>
        /// Woods on the hills round the city, too far off for trunks: each tree a crown of a few leaf clumps, all of them
        /// in a handful of meshes (one per part of the ring, so the ones behind you aren't drawn), no shadows.
        /// </summary>
        public static void Forest(Transform parent, List<Vector3> trees, List<float> sizes, System.Random rng, int sectors = 8)
        {
            var builders = new CardBuilder[sectors];
            for (int i = 0; i < trees.Count; i++)
            {
                Vector3 p = trees[i];
                float ang = Mathf.Atan2(p.z, p.x) / (Mathf.PI * 2f) + 0.5f;
                int s = Mathf.Clamp((int)(ang * sectors), 0, sectors - 1);
                var cb = builders[s] ?? (builders[s] = new CardBuilder());
                float size = sizes[i];
                bool pine = rng.NextDouble() < 0.45;
                Vector3 centre = p + Vector3.up * (size * (pine ? 1.6f : 1.25f));
                Color tint = (pine ? new Color(0.5f, 0.62f, 0.5f) : new Color(0.66f, 0.76f, 0.56f)) * R(rng, 0.85f, 1.08f);
                int clumps = pine ? 4 : 3;
                for (int k = 0; k < clumps; k++)
                {
                    // pines: clumps stacked up a narrow cone; broadleaf: a rounder cluster
                    Vector3 o = pine
                        ? new Vector3(R(rng, -0.15f, 0.15f) * size, (k - 1.2f) * size * 0.75f, R(rng, -0.15f, 0.15f) * size)
                        : new Vector3(R(rng, -0.5f, 0.5f) * size, R(rng, -0.3f, 0.4f) * size, R(rng, -0.5f, 0.5f) * size);
                    float cs = pine ? size * Mathf.Lerp(1.7f, 0.8f, k / (clumps - 1f)) : size * R(rng, 1.6f, 2.1f);
                    cb.Clump(centre + o, centre - Vector3.up * size, cs, 2, rng, tint, 0f, 0.5f);
                }
            }
            for (int s = 0; s < sectors; s++)
            {
                if (builders[s] == null) continue;
                var go = builders[s].Make(parent, "Forest", LeafMaterial(0));
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------------ materials and the leaf texture

        static Material LeafMaterial(int kind)
        {
            if (leafMats.TryGetValue(kind, out Material m) && m != null) return m;
            var template = Resources.Load<Material>("FlickCity_Foliage");
            Shader sh = Shader.Find("FlickCity/Foliage");
            m = template != null ? new Material(template) : new Material(sh != null ? sh : Shader.Find("Universal Render Pipeline/Lit"));
            m.name = kind == 0 ? "Leaves" : "Palm fronds";
            m.SetTexture("_BaseMap", Atlas());
            m.SetColor("_Color", kind == 0 ? new Color(0.95f, 1f, 0.9f) : new Color(1f, 1f, 0.92f));
            m.SetFloat("_Cutoff", 0.45f);
            m.SetFloat("_Translucency", kind == 0 ? 0.55f : 0.4f);
            m.SetFloat("_Wind", kind == 0 ? 0.06f : 0.1f);
            m.SetFloat("_Smoothness", 0.25f);
            m.enableInstancing = false;
            leafMats[kind] = m;
            return m;
        }

        const int AtlasH = 256, AtlasW = 512;

        // Left half: a clump of broad leaves round a twig. Right half: a palm frond along u.
        static Texture2D Atlas()
        {
            if (atlas != null) return atlas;
            var px = new Color[AtlasW * AtlasH];
            // the see-through background is leaf green too, so mipmaps don't darken the edges
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.2f, 0.32f, 0.1f, 0f);
            var rng = new System.Random(77);

            // leaf clump
            for (int i = 0; i < 230; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)rng.NextDouble()) * 100f;
                float cx = 128f + Mathf.Cos(a) * r, cy = 128f + Mathf.Sin(a) * r;
                float len = R(rng, 16f, 26f), wid = len * R(rng, 0.42f, 0.55f);
                float rot = (float)rng.NextDouble() * Mathf.PI * 2f;
                Color c = Color.Lerp(new Color(0.13f, 0.27f, 0.07f), new Color(0.32f, 0.45f, 0.12f), (float)rng.NextDouble());
                c = Color.Lerp(c, new Color(0.38f, 0.40f, 0.14f), (float)rng.NextDouble() * 0.25f);
                Leaf(px, 0, cx, cy, len, wid, rot, c);
            }
            // palm frond: a rib along u with long narrow leaflets swept toward the tip
            for (int x = 260; x < 506; x++)
            {
                float t = (x - 260f) / 246f;
                int y = Mathf.RoundToInt(128f + t * t * 6f);
                for (int dy = -2; dy <= 2; dy++) Put(px, x, y + dy, new Color(0.30f, 0.32f, 0.14f), 1f);
            }
            for (int i = 0; i < 70; i++)
            {
                float t = i / 70f;
                float bx = 262f + t * 236f, by = 128f + t * t * 6f;
                float len = Mathf.Lerp(105f, 30f, t * t) * R(rng, 0.85f, 1.05f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float ang = s * Mathf.Lerp(48f, 30f, t) * Mathf.Deg2Rad;
                    Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Color c = Color.Lerp(new Color(0.16f, 0.30f, 0.08f), new Color(0.36f, 0.44f, 0.14f), (float)rng.NextDouble());
                    for (float k = 0; k < len; k += 0.5f)
                    {
                        float w = Mathf.Lerp(3.2f, 0.8f, k / len);
                        float px0 = bx + d.x * k, py0 = by + d.y * k;
                        for (float q = -w; q <= w; q += 0.5f)
                            Put(px, Mathf.RoundToInt(px0 - d.y * q), Mathf.RoundToInt(py0 + d.x * q), c * (0.85f + 0.15f * (1f - Mathf.Abs(q) / w)), 1f);
                    }
                }
            }

            atlas = new Texture2D(AtlasW, AtlasH, TextureFormat.RGBA32, true, false)
            {
                name = "Leaf atlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 2,
            };
            atlas.SetPixels(px);
            atlas.Apply(true, false);
            // mipmaps average the cut-out edges away and far trees go thin: boost the alpha down the chain
            for (int m = 1; m < atlas.mipmapCount; m++)
            {
                Color[] mp = atlas.GetPixels(m);
                float k = 1f + 0.45f * m;
                for (int i = 0; i < mp.Length; i++) mp[i].a = Mathf.Clamp01(mp[i].a * k);
                atlas.SetPixels(mp, m);
            }
            atlas.Apply(false, true);
            return atlas;
        }

        static void Leaf(Color[] px, int ox, float cx, float cy, float len, float wid, float rot, Color c)
        {
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            int ext = Mathf.CeilToInt(len);
            for (int y = -ext; y <= ext; y++)
                for (int x = -ext; x <= ext; x++)
                {
                    // leaf space: u along the leaf (-1 stem .. 1 tip), v across
                    float u = (x * cs + y * sn) / (len * 0.5f), v = (-x * sn + y * cs) / (wid * 0.5f);
                    float halfW = Mathf.Sin(Mathf.Clamp01((u + 1f) * 0.5f) * Mathf.PI) * (u > 0f ? 1f - u * 0.25f : 1f);
                    if (Mathf.Abs(u) > 1f || Mathf.Abs(v) > halfW) continue;
                    float shade = 0.8f + 0.25f * (1f - Mathf.Abs(v) / Mathf.Max(halfW, 0.01f)) + (v > 0 ? 0.06f : -0.04f);
                    if (Mathf.Abs(v) < 0.07f && u < 0.85f) shade *= 0.8f;   // the midrib
                    Put(px, Mathf.RoundToInt(cx + x) + ox, Mathf.RoundToInt(cy + y), c * shade, 1f);
                }
        }

        static void Put(Color[] px, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= AtlasW || y >= AtlasH) return;
            c.a = a;
            px[y * AtlasW + x] = c;
        }

        static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static Vector3 Random3(System.Random rng)
        {
            Vector3 v;
            do v = new Vector3(R(rng, -1f, 1f), R(rng, -1f, 1f), R(rng, -1f, 1f));
            while (v.sqrMagnitude > 1f || v.sqrMagnitude < 0.05f);
            return v.normalized;
        }

        // ------------------------------------------------------------------ mesh builders

        /// <summary>Tapered tubes (trunks, branches) with smooth normals; the bark is drawn in world space.</summary>
        class TubeBuilder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<int> tri = new List<int>();

            public void Tube(Vector3 a, Vector3 b, float ra, float rb, int sides)
            {
                Vector3 axis = (b - a).normalized;
                Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                Vector3 fwd = Vector3.Cross(side, axis);
                int s = v.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float ang = i / (float)sides * Mathf.PI * 2f;
                    Vector3 d = side * Mathf.Cos(ang) + fwd * Mathf.Sin(ang);
                    v.Add(a + d * ra); n.Add(d);
                    v.Add(b + d * rb); n.Add(d);
                }
                for (int i = 0; i < sides; i++)
                {
                    int a0 = s + i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                    tri.Add(a0); tri.Add(a1); tri.Add(b1);
                    tri.Add(a0); tri.Add(b1); tri.Add(b0);
                }
            }

            public GameObject Make(Transform parent, string name, Material mat)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                return go;
            }
        }

        /// <summary>Leaf cards: quads with atlas UVs, a tint and a wind weight in the vertex colour.</summary>
        class CardBuilder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color> col = new List<Color>();
            readonly List<int> tri = new List<int>();

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd,
                Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color tint, float windA, float windB)
            {
                int s = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                n.Add(na); n.Add(nb); n.Add(nc); n.Add(nd);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                col.Add(new Color(tint.r, tint.g, tint.b, windA)); col.Add(new Color(tint.r, tint.g, tint.b, windA));
                col.Add(new Color(tint.r, tint.g, tint.b, windB)); col.Add(new Color(tint.r, tint.g, tint.b, windB));
                tri.Add(s); tri.Add(s + 1); tri.Add(s + 2);
                tri.Add(s); tri.Add(s + 2); tri.Add(s + 3);
            }

            /// <summary>A clump of crossed square cards at p, lit as part of a round crown about <paramref name="centre"/>.</summary>
            public void Clump(Vector3 p, Vector3 centre, float size, int cards, System.Random rng, Color tint, float u0, float u1)
            {
                Vector3 outward = (p - centre).sqrMagnitude > 1e-4f ? (p - centre).normalized : Vector3.up;
                for (int k = 0; k < cards; k++)
                {
                    Quaternion q = Quaternion.Euler(R(rng, -60f, 60f), k * (180f / cards) + R(rng, -20f, 20f), R(rng, -30f, 30f));
                    Vector3 rgt = q * Vector3.right * (size * 0.5f), up = q * Vector3.up * (size * 0.5f);
                    Vector3 a = p - rgt - up, b = p + rgt - up, c = p + rgt + up, d = p - rgt + up;
                    Vector3 Nrm(Vector3 x) => Vector3.Lerp((x - centre).normalized, outward, 0.35f).normalized;
                    Quad(a, b, c, d, Nrm(a), Nrm(b), Nrm(c), Nrm(d),
                        new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, 1f), new Vector2(u0, 1f), tint, 0.7f, 1f);
                }
            }

            /// <summary>A palm frond from head: out along yaw, rising then drooping, the atlas's frond along its length.</summary>
            public void Frond(Vector3 head, float yaw, float rise, float length, float width, System.Random rng)
            {
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                int segs = 5;
                Vector3 prev = head, side = q * Vector3.right * (width * 0.5f);
                Color tint = Color.white * R(rng, 0.88f, 1.05f);
                for (int i = 1; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    float pitch = rise - t * t * 75f;
                    Vector3 dir = q * Quaternion.Euler(-pitch, 0f, 0f) * Vector3.forward;
                    Vector3 p = prev + dir * (length / segs);
                    float t0 = (i - 1f) / segs;
                    Vector3 up = Vector3.Cross(dir, side.normalized).normalized;
                    if (up.y < 0f) up = -up;
                    // the frond's two halves fold up a little from the rib
                    Vector3 fold = up * (width * 0.18f);
                    float ua = 0.5f + 0.5f * t0, ub = 0.5f + 0.5f * t;
                    Quad(prev - side + fold, prev, p, p - side + fold, up, up, up, up,
                        new Vector2(ua, 0f), new Vector2(ua, 0.5f), new Vector2(ub, 0.5f), new Vector2(ub, 0f), tint, t0, t);
                    Quad(prev, prev + side + fold, p + side + fold, p, up, up, up, up,
                        new Vector2(ua, 0.5f), new Vector2(ua, 1f), new Vector2(ub, 1f), new Vector2(ub, 0.5f), tint, t0, t);
                    prev = p;
                }
            }

            public GameObject Make(Transform parent, string name, Material mat)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetUVs(0, uv);
                mesh.SetColors(col);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.On;
                return go;
            }
        }
    }
}
