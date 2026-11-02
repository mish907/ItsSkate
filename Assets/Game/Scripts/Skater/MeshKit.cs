using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Builds one smooth mesh out of tubes, blobs and sheets, with a colour (linear RGB, A = gloss),
    /// a texture coordinate and bone weights per vertex. Normals are worked out at the end, smoothed
    /// across seams and repeated rings within a part but not between parts. Each colour can be given a
    /// <see cref="Kind"/> of material, which goes into the second texture coordinate for the shader.
    /// </summary>
    public class MeshKit
    {
        /// <summary>What a part is made of; FlickCity/Character lights each its own way (keep the numbers in step).</summary>
        public enum Kind { Plain = 0, Skin = 1, Hair = 2, Cloth = 3, Denim = 4, Eye = 5, Rubber = 6, Knit = 7 }

        public struct Ring
        {
            public Vector3 C;          // centre
            public Vector3 F, S;       // "front" and "side" directions (unit, across the tube)
            public float RF, RB, RS;   // radius toward F, toward -F, and toward ±S
            public float Sq;           // squareness: 2 = ellipse, higher = boxier
            public Color Col;
            public float V;            // texture coordinate along the tube
            public float Wrinkle;      // cloth irregularity (share of the radius)
        }

        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly List<int> partOf = new List<int>();
        readonly List<int> tris = new List<int>();
        readonly Dictionary<Color, Kind> kinds = new Dictionary<Color, Kind>();
        int part;

        /// <summary>The material for colours that weren't given a kind.</summary>
        public Kind DefaultKind = Kind.Plain;

        public int VertexCount => verts.Count;

        /// <summary>
        /// Linear colour for vertex colours, with gloss in alpha. Gloss is capped: a mirror-smooth highlight
        /// (wet eyes) overflows half precision in HDR and the bloom spreads it into black blocks.
        /// </summary>
        public static Color Lin(Color c, float gloss)
        {
            Color l = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
            l.a = Mathf.Min(gloss, 0.68f);
            return l;
        }

        /// <summary>Everything painted exactly this colour is made of <paramref name="kind"/>. The first one given wins.</summary>
        public void SetKind(Color c, Kind kind)
        {
            if (!kinds.ContainsKey(c)) kinds[c] = kind;
        }

        // ------------------------------------------------------------------ bone weights

        public static BoneWeight W1(int b) => new BoneWeight { boneIndex0 = b, weight0 = 1f };

        /// <summary>Blend from bone a to bone b (t = share of b).</summary>
        public static BoneWeight W2(int a, int b, float t)
        {
            t = Mathf.Clamp01(t);
            return Weights(a, 1f - t, b, t);
        }

        public static BoneWeight Weights(int b0, float w0, int b1 = 0, float w1 = 0f, int b2 = 0, float w2 = 0f, int b3 = 0, float w3 = 0f)
        {
            // merge duplicates, sort by weight, normalise
            var bi = new[] { b0, b1, b2, b3 };
            var bw = new[] { Mathf.Max(0f, w0), Mathf.Max(0f, w1), Mathf.Max(0f, w2), Mathf.Max(0f, w3) };
            for (int i = 0; i < 4; i++)
                for (int j = i + 1; j < 4; j++)
                    if (bw[j] > 0f && bi[j] == bi[i]) { bw[i] += bw[j]; bw[j] = 0f; }
            for (int i = 0; i < 4; i++)
                for (int j = i + 1; j < 4; j++)
                    if (bw[j] > bw[i])
                    {
                        (bw[i], bw[j]) = (bw[j], bw[i]);
                        (bi[i], bi[j]) = (bi[j], bi[i]);
                    }
            float sum = bw[0] + bw[1] + bw[2] + bw[3];
            if (sum <= 1e-5f) return W1(b0);
            for (int i = 0; i < 4; i++)
            {
                bw[i] /= sum;
                if (bw[i] <= 0f) bi[i] = 0;
            }
            return new BoneWeight
            {
                boneIndex0 = bi[0], weight0 = bw[0], boneIndex1 = bi[1], weight1 = bw[1],
                boneIndex2 = bi[2], weight2 = bw[2], boneIndex3 = bi[3], weight3 = bw[3],
            };
        }

        // Vector3.normalized gives zero below a length of 1e-5, which the face normals of a pupil or a pole
        // easily are; a zero normal makes the lighting NaN.
        static Vector3 Unit(Vector3 v)
        {
            float m = v.sqrMagnitude;
            return m > 1e-36f ? v / Mathf.Sqrt(m) : Vector3.zero;
        }

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // ------------------------------------------------------------------ the basic grid

        /// <summary>
        /// A grid of rows × cols points (cols already includes a repeated seam column for closed tubes).
        /// <paramref name="inside"/> is any point on the inner side, used to wind the triangles outward.
        /// </summary>
        public void Grid(Vector3[] p, Color[] c, Vector2[] uv, BoneWeight[] w, int rows, int cols, Vector3 inside, bool flip = false)
        {
            part++;
            int start = verts.Count;
            for (int i = 0; i < rows * cols; i++)
            {
                verts.Add(p[i]);
                colors.Add(c[i]);
                uvs.Add(uv[i]);
                weights.Add(w[i]);
                partOf.Add(part);
            }
            // which way round: test the biggest quad in the middle row
            bool outward = true;
            int r0 = Mathf.Clamp(rows / 2 - 1, 0, rows - 2);
            float best = 0f;
            for (int j = 0; j < cols - 1; j++)
            {
                Vector3 a = p[r0 * cols + j], b = p[(r0 + 1) * cols + j], d = p[r0 * cols + j + 1];
                Vector3 n = Vector3.Cross(b - a, d - a);
                if (n.sqrMagnitude > best)
                {
                    best = n.sqrMagnitude;
                    outward = Vector3.Dot(n, a - inside) > 0f;
                }
            }
            if (flip) outward = !outward;
            for (int r = 0; r < rows - 1; r++)
                for (int j = 0; j < cols - 1; j++)
                {
                    int a = start + r * cols + j, b = a + cols, d = a + 1, e = b + 1;
                    if (outward) { Tri(a, b, d); Tri(d, b, e); }
                    else { Tri(a, d, b); Tri(d, e, b); }
                }
        }

        void Tri(int a, int b, int c)
        {
            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
        }

        // ------------------------------------------------------------------ shapes

        /// <summary>
        /// A tube through the rings. With caps, each open end is closed by a rounded pole
        /// pushed out by <paramref name="capBulge"/> of the end ring's size.
        /// </summary>
        public void Tube(IList<Ring> rings, int segs, Func<Vector3, float, BoneWeight> weight, bool capStart = true,
            bool capEnd = true, float uvAround = 4f, float capBulge = 0.6f, int seed = 0)
        {
            int n = rings.Count;
            int rows = n + (capStart ? 1 : 0) + (capEnd ? 1 : 0);
            int cols = segs + 1;
            var p = new Vector3[rows * cols];
            var c = new Color[rows * cols];
            var uv = new Vector2[rows * cols];
            var w = new BoneWeight[rows * cols];
            Vector3 mid = Vector3.zero;
            foreach (Ring rg in rings) mid += rg.C;
            mid /= n;

            int row = 0;
            if (capStart) PoleRow(rings[0], rings[Mathf.Min(1, n - 1)], 0f, capBulge, cols, row++, p, c, uv, w, weight);
            for (int i = 0; i < n; i++, row++)
            {
                Ring rg = rings[i];
                float t = n > 1 ? i / (float)(n - 1) : 0f;
                float e = 2f / Mathf.Max(0.5f, rg.Sq <= 0f ? 2f : rg.Sq);
                for (int j = 0; j < cols; j++)
                {
                    float a = (j % segs) / (float)segs * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float cx = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), e);
                    float sx = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), e);
                    float wr = 1f;
                    if (rg.Wrinkle > 0f)
                        wr += rg.Wrinkle * (Mathf.PerlinNoise(seed * 7.3f + (j % segs) * 0.55f, rg.V * 9f + seed) - 0.5f) * 2f;
                    Vector3 q = rg.C + rg.F * ((cx > 0f ? rg.RF : rg.RB) * cx * wr) + rg.S * (rg.RS * sx * wr);
                    int k = row * cols + j;
                    p[k] = q;
                    c[k] = rg.Col;
                    uv[k] = new Vector2(j / (float)segs * uvAround, rg.V);
                    w[k] = weight(q, t);
                }
            }
            if (capEnd) PoleRow(rings[n - 1], rings[Mathf.Max(0, n - 2)], 1f, capBulge, cols, row, p, c, uv, w, weight);
            Grid(p, c, uv, w, rows, cols, mid);
        }

        static void PoleRow(Ring end, Ring next, float t, float bulge, int cols, int row, Vector3[] p, Color[] c, Vector2[] uv,
            BoneWeight[] w, Func<Vector3, float, BoneWeight> weight)
        {
            Vector3 axis = end.C - next.C;
            if (axis.sqrMagnitude < 1e-10f) axis = Vector3.Cross(end.F, end.S);
            axis.Normalize();
            float size = Mathf.Min(Mathf.Min(end.RF, end.RB), end.RS);
            Vector3 q = end.C + axis * (size * bulge);
            for (int j = 0; j < cols; j++)
            {
                int k = row * cols + j;
                p[k] = q;
                c[k] = end.Col;
                uv[k] = new Vector2(0.5f, end.V);
                w[k] = weight(q, t);
            }
        }

        /// <summary>An ellipsoid with radii along the rotated axes. <paramref name="bump"/> roughens it (hair, pom-poms).</summary>
        public void Blob(Vector3 center, Quaternion rot, Vector3 radii, Color col, BoneWeight weight, int lon = 10, int lat = 7,
            float bump = 0f, int seed = 0)
        {
            int rows = lat + 1, cols = lon + 1;
            var p = new Vector3[rows * cols];
            var c = new Color[rows * cols];
            var uv = new Vector2[rows * cols];
            var w = new BoneWeight[rows * cols];
            for (int i = 0; i < rows; i++)
            {
                float v = i / (float)lat;
                float phi = -Mathf.PI * 0.5f + Mathf.PI * v;
                for (int j = 0; j < cols; j++)
                {
                    float th = (j % lon) / (float)lon * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(phi) * Mathf.Cos(th), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(th));
                    float r = 1f;
                    if (bump > 0f && i > 0 && i < lat)
                        r += bump * (Mathf.PerlinNoise(seed + (j % lon) * 0.9f, i * 0.9f + seed * 0.37f) - 0.5f) * 2f;
                    int k = i * cols + j;
                    p[k] = center + rot * Vector3.Scale(d, radii) * r;
                    c[k] = col;
                    uv[k] = new Vector2(j / (float)lon * 2f, v);
                    w[k] = weight;
                }
            }
            Grid(p, c, uv, w, rows, cols, center);
        }

        /// <summary>A thin slab (cap brims): the top sheet is the grid, thickness hangs below along -up.</summary>
        public void Slab(Vector3[,] top, Vector3 up, float thick, Color col, BoneWeight weight)
        {
            int rows = top.GetLength(0), cols = top.GetLength(1);
            var pt = new Vector3[rows * cols];
            var pb = new Vector3[rows * cols];
            var c = new Color[rows * cols];
            var uv = new Vector2[rows * cols];
            var w = new BoneWeight[rows * cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    int k = i * cols + j;
                    pt[k] = top[i, j];
                    pb[k] = top[i, j] - up * thick;
                    c[k] = col;
                    uv[k] = new Vector2(j * 0.3f, i * 0.3f);
                    w[k] = weight;
                }
            Vector3 mid = top[rows / 2, cols / 2];
            Grid(pt, c, uv, w, rows, cols, mid - up);
            Grid(pb, c, uv, w, rows, cols, mid + up);
            // the four edges
            Edge(top, pt, pb, rows, cols, c[0], weight, mid - up * thick * 0.5f);
        }

        void Edge(Vector3[,] top, Vector3[] pt, Vector3[] pb, int rows, int cols, Color col, BoneWeight weight, Vector3 inside)
        {
            var ring = new List<int>();
            for (int j = 0; j < cols; j++) ring.Add(j);
            for (int i = 1; i < rows; i++) ring.Add(i * cols + cols - 1);
            for (int j = cols - 2; j >= 0; j--) ring.Add((rows - 1) * cols + j);
            for (int i = rows - 2; i >= 0; i--) ring.Add(i * cols);
            int n = ring.Count;
            var p = new Vector3[2 * n];
            var c = new Color[2 * n];
            var uv = new Vector2[2 * n];
            var w = new BoneWeight[2 * n];
            for (int k = 0; k < n; k++)
            {
                p[k] = pt[ring[k]];
                p[n + k] = pb[ring[k]];
                c[k] = c[n + k] = col;
                uv[k] = uv[n + k] = Vector2.zero;
                w[k] = w[n + k] = weight;
            }
            Grid(p, c, uv, w, 2, n, inside);
        }

        // ------------------------------------------------------------------ finish

        /// <summary>
        /// The finished mesh. <paramref name="mirror"/> reflects it left to right (x → -x) for goofy riders.
        /// </summary>
        public Mesh ToMesh(string name, bool mirror, bool skinned = true)
        {
            int n = verts.Count;
            var normals = new Vector3[n];
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                Vector3 fn = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                normals[a] += fn;
                normals[b] += fn;
                normals[c] += fn;
            }

            // smooth across seams, poles and repeated rings: the same spot in the same part,
            // as long as the faces there don't meet at a sharp angle
            var groups = new Dictionary<long, List<int>>();
            for (int i = 0; i < n; i++)
            {
                Vector3 v = verts[i];
                long key = ((long)partOf[i] << 48) ^ ((long)Mathf.RoundToInt(v.x * 8000f) & 0xFFFF) << 32
                           ^ ((long)Mathf.RoundToInt(v.y * 8000f) & 0xFFFF) << 16 ^ ((long)Mathf.RoundToInt(v.z * 8000f) & 0xFFFF);
                if (!groups.TryGetValue(key, out List<int> g)) groups[key] = g = new List<int>();
                g.Add(i);
            }
            var smoothed = new Vector3[n];
            foreach (List<int> g in groups.Values)
            {
                if (g.Count == 1) { smoothed[g[0]] = normals[g[0]]; continue; }
                foreach (int i in g)
                {
                    Vector3 ni = Unit(normals[i]), sum = Vector3.zero;
                    foreach (int j in g)
                        if (j == i || Vector3.Dot(ni, Unit(normals[j])) > 0.4f) sum += normals[j];
                    smoothed[i] = sum;
                }
            }

            var outV = new Vector3[n];
            var outN = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 nn = Unit(smoothed[i]);
                if (nn == Vector3.zero) nn = Vector3.up;
                Vector3 v = verts[i];
                if (mirror)
                {
                    v.x = -v.x;
                    nn.x = -nn.x;
                }
                outV[i] = v;
                outN[i] = nn;
            }
            var outT = tris.ToArray();
            if (mirror)
                for (int i = 0; i < outT.Length; i += 3)
                    (outT[i + 1], outT[i + 2]) = (outT[i + 2], outT[i + 1]);

            var m = new Mesh { name = name };
            if (n > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = outV;
            m.normals = outN;
            m.SetColors(colors);
            m.SetUVs(0, uvs);
            var kindUv = new Vector2[n];
            for (int i = 0; i < n; i++)
                kindUv[i] = new Vector2((float)(kinds.TryGetValue(colors[i], out Kind k) ? k : DefaultKind), 0f);
            m.SetUVs(1, kindUv);
            if (skinned) m.boneWeights = weights.ToArray();
            m.triangles = outT;
            m.RecalculateBounds();
            return m;
        }
    }
}
