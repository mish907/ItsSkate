using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// A concrete bowl or pool sunk into a park's deck, built from its coping line: a smooth curve through the points
    /// traced off the aerial photos. From each point on the coping the wall goes down and in, vertical first where the
    /// bowl is deeper than its transition, then round the transition's curve onto the floor. How deep the floor lies
    /// is given at a few places and blended between them, so one outline can hold a shallow end and a deep end, lobes
    /// of different depths, and the humps and hips where they meet. Where the bowl is narrower than its transition
    /// (a tight end, a channel) the curve tightens to fit, as it does in the real ones.
    /// </summary>
    public sealed class Bowl
    {
        public string Name;
        public float[] Outline;          // the coping's control points, x, z pairs (park metres, x east, z north)
        public float[] Depths;           // x, z, depth triples: how deep the floor is there
        public float Radius = 2.2f;      // the transition's radius where there's room for it
        public bool Pool;                // rounded concrete pool coping, rather than a steel pipe
        public bool Tiles;               // a band of tile under the coping
        public Color Wall = Palette.ParkConcrete;
        public Color Tile = Palette.PoolTile;

        // filled in by Build
        internal List<Vector2> Coping;

        public float DepthAt(Vector2 p)
        {
            if (Depths.Length == 3) return Depths[2];
            float sum = 0f, wsum = 0f;
            for (int i = 0; i + 2 < Depths.Length; i += 3)
            {
                float d2 = (p - new Vector2(Depths[i], Depths[i + 1])).sqrMagnitude;
                float w = 1f / (d2 * d2 + 0.05f);
                sum += w * Depths[i + 2];
                wsum += w;
            }
            return sum / wsum;
        }
    }

    public static class Bowls
    {
        const float Step = 0.4f;    // between columns along the coping
        const int Arc = 10;         // rows round the transition
        const float FloorCell = 0.5f;

        /// <summary>Builds the bowl under parent with its deck at height deck; returns the coping line (to cut the deck).</summary>
        public static List<Vector2> Build(Transform parent, Bowl b, float deck)
        {
            var root = new GameObject(b.Name).transform;
            root.SetParent(parent, false);
            List<Vector2> c = Resample(Smooth(Pairs(b.Outline)), Step);
            if (Footprints.Area(c) < 0f) c.Reverse();
            b.Coping = c;
            int n = c.Count;

            // inward normals (the inside is on the left of a counter-clockwise line), smoothed so they fan evenly
            var nin = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 d = c[(i + 1) % n] - c[(i + n - 1) % n];
                nin[i] = new Vector2(-d.y, d.x).normalized;
            }
            for (int pass = 0; pass < 3; pass++)
            {
                var s = new Vector2[n];
                for (int i = 0; i < n; i++) s[i] = (nin[(i + n - 1) % n] + nin[i] * 2f + nin[(i + 1) % n]).normalized;
                nin = s;
            }

            // How far in each column can go before it meets the wall opposite (half way across a channel, the middle
            // of a tight end), then the transition that fits there and how deep the floor is at its foot.
            var room = new float[n];
            for (int i = 0; i < n; i++)
            {
                room[i] = b.Radius * 1.5f;
                for (float s = 0.1f; s <= b.Radius * 1.5f; s += 0.1f)
                {
                    if (Distance(c[i] + nin[i] * s, c) < s - 0.06f) { room[i] = Mathf.Max(0.3f, s - 0.1f); break; }
                }
            }
            var rad = new float[n];
            var depth = new float[n];
            var reach = new float[n];
            for (int i = 0; i < n; i++) rad[i] = b.Radius;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    float d = b.DepthAt(c[i] + nin[i] * Mathf.Min(rad[i], room[i]));
                    depth[i] = Mathf.Max(0.2f, d);
                    // the curve reaches in sqrt(2RD - D²) for a bowl shallower than its radius, R for a deeper one
                    float r = rad[i];
                    float w = depth[i] >= r ? r : Mathf.Sqrt(2f * r * depth[i] - depth[i] * depth[i]);
                    if (w > room[i])
                    {
                        w = room[i];
                        r = depth[i] >= w ? w : (w * w + depth[i] * depth[i]) / (2f * depth[i]);
                    }
                    rad[i] = r;
                    reach[i] = w;
                }
                // even out the radius along the coping so the walls don't ripple
                for (int k = 0; k < 4; k++)
                {
                    var s = new float[n];
                    for (int i = 0; i < n; i++) s[i] = Mathf.Min(rad[i], (rad[(i + n - 1) % n] + rad[i] * 2f + rad[(i + 1) % n]) * 0.25f);
                    rad = s;
                }
            }

            // the wall: a grid of columns round the coping by rows from the lip down to the floor
            int rows = Arc + 3;   // the lip, the foot of the vertical, the curve, and a skirt tucked under the floor
            var v = new List<Vector3>(n * rows);
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < rows; k++)
                {
                    WallPoint(rad[i], depth[i], k, out float s, out float y);
                    Vector2 p = c[i] + nin[i] * s;
                    v.Add(new Vector3(p.x, deck + y, p.y));
                }
            }
            var tri = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int i2 = (i + 1) % n;
                for (int k = 0; k + 1 < rows; k++)
                {
                    int a = i * rows + k, bb = i2 * rows + k, cc = i2 * rows + k + 1, d = i * rows + k + 1;
                    // facing in and up, out of the bowl's concrete
                    tri.Add(a); tri.Add(cc); tri.Add(bb);
                    tri.Add(a); tri.Add(d); tri.Add(cc);
                }
            }
            Solid(root, "Walls", v, tri, b.Wall);

            // the floor: a sheet under the whole bowl at the blended depth, a little below the walls' feet
            Floor(root, b, c, deck);

            Coping(root, b, c, nin, rad, depth, deck);
            if (b.Tiles) TileBand(root, b, c, nin, rad, depth, deck);
            CopingRails(root, c, nin, deck + 0.02f);
            return c;
        }

        // Row k of a column: k = 0 the lip, k = 1 the foot of the vertical part (if any), then round the curve.
        static void WallPoint(float r, float depth, int k, out float s, out float y)
        {
            float start = depth >= r ? 0f : Mathf.Asin(Mathf.Clamp01((r - depth) / r));   // how far up the curve the lip is
            float top = depth >= r ? -(depth - r) : 0f;   // the vertical part's height (as y below the lip)
            float reach0 = r * Mathf.Cos(start);
            if (k == 0) { s = 0f; y = 0f; return; }
            if (k == Arc + 2) { s = reach0 + 0.25f; y = -depth - 0.05f; return; }   // under the floor's edge, so no crack shows
            if (k == 1) { s = 0f; y = top; return; }
            float t = (k - 1) / (float)Arc;
            float th = Mathf.Lerp(start, Mathf.PI * 0.5f, t);
            // the curve's centre is r in from the wall and r up from the floor
            s = reach0 - r * Mathf.Cos(th);
            y = -depth + r - r * Mathf.Sin(th);
        }

        static void Floor(Transform root, Bowl b, List<Vector2> c, float deck)
        {
            Vector2 lo = c[0], hi = c[0];
            foreach (Vector2 p in c) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            int nx = Mathf.CeilToInt((hi.x - lo.x) / FloorCell) + 1, nz = Mathf.CeilToInt((hi.y - lo.y) / FloorCell) + 1;
            var v = new List<Vector3>();
            var index = new Dictionary<int, int>();
            var tri = new List<int>();
            int Vert(int ix, int iz)
            {
                int key = iz * (nx + 1) + ix;
                if (index.TryGetValue(key, out int at)) return at;
                Vector2 p = lo + new Vector2(ix, iz) * FloorCell;
                at = v.Count;
                v.Add(new Vector3(p.x, deck - b.DepthAt(p) - 0.015f, p.y));
                index[key] = at;
                return at;
            }
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    Vector2 mid = lo + new Vector2(ix + 0.5f, iz + 0.5f) * FloorCell;
                    if (!Footprints.Inside(mid, c) && Distance(mid, c) > FloorCell * 0.8f) continue;
                    int a = Vert(ix, iz), bb = Vert(ix + 1, iz), cc = Vert(ix + 1, iz + 1), d = Vert(ix, iz + 1);
                    tri.Add(a); tri.Add(d); tri.Add(cc);
                    tri.Add(a); tri.Add(cc); tri.Add(bb);
                }
            Solid(root, "Floor", v, tri, b.Wall);
        }

        // Pool coping: the rounded concrete blocks along the lip, standing a little proud of the deck and over the
        // wall. A park bowl has a steel pipe there instead.
        static void Coping(Transform root, Bowl b, List<Vector2> c, Vector2[] nin, float[] rad, float[] depth, float deck)
        {
            // the profile: (out from the lip, up from the deck)
            Vector2[] prof = b.Pool
                ? new[] { new Vector2(0.02f, -0.12f), new Vector2(-0.045f, -0.1f), new Vector2(-0.065f, -0.05f), new Vector2(-0.055f, 0f),
                          new Vector2(-0.025f, 0.03f), new Vector2(0.03f, 0.04f), new Vector2(0.3f, 0.03f), new Vector2(0.32f, -0.02f) }
                : Circle(0.032f, new Vector2(-0.012f, 0.008f), 8);
            var v = new List<Vector3>();
            var tri = new List<int>();
            int n = c.Count, m = prof.Length;
            for (int i = 0; i < n; i++)
                foreach (Vector2 q in prof)
                {
                    Vector2 p = c[i] - nin[i] * q.x;
                    v.Add(new Vector3(p.x, deck + q.y, p.y));
                }
            int segs = b.Pool ? m - 1 : m;
            for (int i = 0; i < n; i++)
            {
                int i2 = (i + 1) % n;
                for (int k = 0; k < segs; k++)
                {
                    int k2 = (k + 1) % m;
                    int a = i * m + k, bb = i2 * m + k, cc = i2 * m + k2, d = i * m + k2;
                    tri.Add(a); tri.Add(bb); tri.Add(cc);
                    tri.Add(a); tri.Add(cc); tri.Add(d);
                }
            }
            var mesh = Make("Coping", v, tri);
            Shapes.Visual(root, "Coping", mesh, b.Pool ? Palette.PoolCoping : Palette.Metal, Vector3.zero, Quaternion.identity, Vector3.one,
                b.Pool ? 0.15f : 0.5f);
        }

        static Vector2[] Circle(float r, Vector2 centre, int k)
        {
            var p = new Vector2[k];
            for (int i = 0; i < k; i++)
            {
                float a = -i * Mathf.PI * 2f / k;   // clockwise, so the faces point out
                p[i] = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return p;
        }

        // the band of tile under a pool's coping, the waterline of a pool built to hold water
        static void TileBand(Transform root, Bowl b, List<Vector2> c, Vector2[] nin, float[] rad, float[] depth, float deck)
        {
            const float top = 0.1f, band = 0.16f;
            var v = new List<Vector3>();
            var tri = new List<int>();
            int n = c.Count;
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 2; k++)
                {
                    float below = top + band * k;
                    float s = ReachAt(rad[i], depth[i], below);
                    Vector2 p = c[i] + nin[i] * (s + 0.008f);
                    v.Add(new Vector3(p.x, deck - below, p.y));
                }
            }
            for (int i = 0; i < n; i++)
            {
                int i2 = (i + 1) % n;
                int a = i * 2, bb = i2 * 2, cc = i2 * 2 + 1, d = i * 2 + 1;
                tri.Add(a); tri.Add(cc); tri.Add(bb);
                tri.Add(a); tri.Add(d); tri.Add(cc);
            }
            Shapes.Visual(root, "Tile", Make("Tile", v, tri), b.Tile, Vector3.zero, Quaternion.identity, Vector3.one, 0.6f, false);
        }

        // how far in the wall is at a given depth below the lip
        static float ReachAt(float r, float depth, float below)
        {
            float vert = Mathf.Max(0f, depth - r);
            if (below <= vert) return 0f;
            float start = depth >= r ? 0f : Mathf.Asin(Mathf.Clamp01((r - depth) / r));
            float y = -depth + r;   // the curve's centre height, from the lip
            float sin = Mathf.Clamp01((y + below) / r);
            float th = Mathf.Max(start, Mathf.Asin(sin));
            return r * Mathf.Cos(start) - r * Mathf.Cos(th);
        }

        // The coping as grind lines: straight runs as long as the curve allows, each starting where the last ends so
        // a grind carries on round.
        static void CopingRails(Transform root, List<Vector2> c, Vector2[] nin, float y)
        {
            int n = c.Count;
            // start at the sharpest bend so no run straddles it
            int first = 0;
            float sharpest = 0f;
            for (int i = 0; i < n; i++)
            {
                float a = Vector2.Angle(c[i] - c[(i + n - 1) % n], c[(i + 1) % n] - c[i]);
                if (a > sharpest) { sharpest = a; first = i; }
            }
            Vector3 P(int i) { Vector2 p = c[i % n] + nin[i % n] * 0.03f; return new Vector3(p.x, y, p.y); }
            int at = first;
            int end = first + n;
            while (at < end)
            {
                int to = at + 1;
                Vector3 a = P(at);
                while (to < end)
                {
                    Vector3 dir = P(to) - a;
                    float len = dir.magnitude;
                    // how far the curve strays from the straight line
                    float off = 0f;
                    for (int k = at + 1; k < to; k++) off = Mathf.Max(off, Vector3.Cross(dir / len, P(k) - a).magnitude);
                    if (len > 1.6f || off > 0.05f) { to--; break; }
                    to++;
                }
                to = Mathf.Clamp(to, at + 1, end);
                GrindRail.Add(root, P(at), P(to), "Ledge");
                at = to;
            }
        }

        // ------------------------------------------------------------------ geometry

        static void Solid(Transform root, string name, List<Vector3> v, List<int> tri, Color color)
        {
            Mesh mesh = Make(name, v, tri);
            var go = Shapes.Visual(root, name, mesh, color, Vector3.zero, Quaternion.identity, Vector3.one);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        static Mesh Make(string name, List<Vector3> v, List<int> tri)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static List<Vector2> Pairs(float[] xz)
        {
            var p = new List<Vector2>();
            for (int i = 0; i + 1 < xz.Length; i += 2) p.Add(new Vector2(xz[i], xz[i + 1]));
            return p;
        }

        // a closed Catmull-Rom curve through the control points, finely sampled
        static List<Vector2> Smooth(List<Vector2> p)
        {
            var o = new List<Vector2>();
            int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = p[(i + n - 1) % n], p1 = p[i], p2 = p[(i + 1) % n], p3 = p[(i + 2) % n];
                int k = Mathf.Max(2, Mathf.CeilToInt((p2 - p1).magnitude / 0.1f));
                for (int j = 0; j < k; j++)
                {
                    float t = j / (float)k, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            return o;
        }

        // points evenly spaced along a closed line
        static List<Vector2> Resample(List<Vector2> p, float step)
        {
            float total = 0f;
            for (int i = 0; i < p.Count; i++) total += (p[(i + 1) % p.Count] - p[i]).magnitude;
            int count = Mathf.Max(8, Mathf.RoundToInt(total / step));
            float each = total / count;
            var o = new List<Vector2> { p[0] };
            float want = each, run = 0f;
            for (int i = 0; i < p.Count && o.Count < count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                float len = (b - a).magnitude;
                while (run + len >= want && o.Count < count)
                {
                    o.Add(Vector2.Lerp(a, b, (want - run) / len));
                    want += each;
                }
                run += len;
            }
            return o;
        }

        /// <summary>How far a point is from a closed line.</summary>
        public static float Distance(Vector2 q, List<Vector2> c)
        {
            float best = float.MaxValue;
            for (int i = 0; i < c.Count; i++)
            {
                Vector2 a = c[i], b = c[(i + 1) % c.Count], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
                best = Mathf.Min(best, (a + ab * t - q).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }
    }
}
