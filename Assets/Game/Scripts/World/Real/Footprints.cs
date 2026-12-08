using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Meshes from real map outlines (OpenStreetMap footprints, as x, z pairs counter-clockwise seen from above):
    /// a footprint raised into a solid building, its facade of photo windows, a flat paved area, a street strip.
    /// All of them flat-shaded; the world shader puts its photo surfaces on in world space, so no UVs are needed
    /// except on the facades.
    /// </summary>
    public static class Footprints
    {
        /// <summary>The points of a flat x, z array, from index <paramref name="start"/> on.</summary>
        public static List<Vector2> Ring(float[] xz, int start = 0)
        {
            var p = new List<Vector2>();
            for (int i = start; i + 1 < xz.Length; i += 2) p.Add(new Vector2(xz[i], xz[i + 1]));
            if (Area(p) < 0f) p.Reverse();
            return p;
        }

        public static float Area(List<Vector2> p)
        {
            float a = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 u = p[i], v = p[(i + 1) % p.Count];
                a += u.x * v.y - v.x * u.y;
            }
            return a * 0.5f;
        }

        public static Vector2 Centre(List<Vector2> p)
        {
            Vector2 c = Vector2.zero;
            foreach (Vector2 q in p) c += q;
            return c / p.Count;
        }

        public static bool Inside(Vector2 pt, List<Vector2> poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > pt.y) != (b.y > pt.y) && pt.x < (b.x - a.x) * (pt.y - a.y) / (b.y - a.y) + a.x) c = !c;
            }
            return c;
        }

        /// <summary>Triangles (index triples into p) covering a simple counter-clockwise polygon, by ear clipping.</summary>
        public static List<int> Triangulate(List<Vector2> p)
        {
            var tris = new List<int>();
            var idx = new List<int>();
            for (int i = 0; i < p.Count; i++) idx.Add(i);
            int guard = p.Count * p.Count + 10;
            int start = 0;
            while (idx.Count > 3 && guard-- > 0)
            {
                bool clipped = false;
                for (int j = 0; j < idx.Count; j++)
                {
                    // look on from the last ear, so a long outline isn't scanned from its start every time
                    int i = (start + j) % idx.Count;
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    Vector2 a = p[ia], b = p[ib], c = p[ic];
                    if (Cross(b - a, c - b) <= 1e-6f) continue;   // a reflex (or flat) corner is no ear
                    bool empty = true;
                    for (int k = 0; k < idx.Count && empty; k++)
                    {
                        int ik = idx[k];
                        if (ik == ia || ik == ib || ik == ic) continue;
                        Vector2 q = p[ik];
                        // a hole's cut visits its ends twice: the copies of a corner don't spoil its ear
                        if ((q - a).sqrMagnitude < 1e-8f || (q - b).sqrMagnitude < 1e-8f || (q - c).sqrMagnitude < 1e-8f) continue;
                        if (InTriangle(q, a, b, c)) empty = false;
                    }
                    if (!empty) continue;
                    tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    idx.RemoveAt(i);
                    start = Mathf.Max(0, i - 1);
                    clipped = true;
                    break;
                }
                if (!clipped)
                {
                    // a self-touching outline: drop its flattest corner and carry on
                    idx.RemoveAt(0);
                }
            }
            if (idx.Count == 3) { tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]); }
            return tris;
        }

        /// <summary>
        /// A flat surface at height y over a counter-clockwise outline with holes cut in it (a skatepark's deck with
        /// its bowls), facing up. Each hole is joined to the outline by a cut so the whole is one polygon to clip.
        /// </summary>
        public static Mesh FlatWithHoles(List<Vector2> outer, List<List<Vector2>> holes, float y)
        {
            var poly = new List<Vector2>(outer);
            if (Area(poly) < 0f) poly.Reverse();
            var sorted = new List<List<Vector2>>();
            foreach (List<Vector2> h in holes)
            {
                var c = new List<Vector2>(h);
                if (Area(c) > 0f) c.Reverse();   // holes run clockwise
                sorted.Add(c);
            }
            // the holes furthest east first, each joined to the nearest point it can see
            sorted.Sort((a, b) => MaxX(b).CompareTo(MaxX(a)));
            for (int hi = 0; hi < sorted.Count; hi++)
            {
                List<Vector2> h = sorted[hi];
                int m = 0;
                for (int i = 1; i < h.Count; i++) if (h[i].x > h[m].x) m = i;
                Vector2 mp = h[m];
                int best = -1;
                float bestD = float.MaxValue;
                for (int i = 0; i < poly.Count; i++)
                {
                    float d = (poly[i] - mp).sqrMagnitude;
                    if (d >= bestD || !Visible(mp, poly[i], poly, sorted, hi)) continue;
                    best = i;
                    bestD = d;
                }
                if (best < 0) continue;   // can't be joined: leave it uncut
                var merged = new List<Vector2>(poly.Count + h.Count + 2);
                for (int i = 0; i <= best; i++) merged.Add(poly[i]);
                for (int i = 0; i <= h.Count; i++) merged.Add(h[(m + i) % h.Count]);
                for (int i = best; i < poly.Count; i++) merged.Add(poly[i]);
                poly = merged;
            }
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            foreach (Vector2 q in poly) { v.Add(new Vector3(q.x, y, q.y)); n.Add(Vector3.up); }
            List<int> cap = Triangulate(poly);
            var tri = new List<int>();
            for (int i = 0; i < cap.Count; i += 3) { tri.Add(cap[i]); tri.Add(cap[i + 2]); tri.Add(cap[i + 1]); }
            // what the triangles cover should be the outline less its holes: a shortfall is a gap you'd fall through
            float want = Mathf.Abs(Area(outer)), got = 0f;
            foreach (List<Vector2> h in holes) want -= Mathf.Abs(Area(h));
            for (int i = 0; i < cap.Count; i += 3) got += Mathf.Abs(Cross(poly[cap[i + 1]] - poly[cap[i]], poly[cap[i + 2]] - poly[cap[i]])) * 0.5f;
            if (Mathf.Abs(got - want) > want * 0.002f + 0.5f)
                Debug.LogWarning("[Flick City] A deck's triangles cover " + got.ToString("0.0") + " m² of its " + want.ToString("0.0") + " m²");
            var mesh = new Mesh { name = "Deck" };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static float MaxX(List<Vector2> p)
        {
            float m = float.MinValue;
            foreach (Vector2 q in p) m = Mathf.Max(m, q.x);
            return m;
        }

        // Whether the cut from a to b crosses no edge of the outline so far or of a hole still to be joined.
        static bool Visible(Vector2 a, Vector2 b, List<Vector2> poly, List<List<Vector2>> holes, int from)
        {
            if (Crosses(a, b, poly)) return false;
            for (int i = from; i < holes.Count; i++) if (Crosses(a, b, holes[i])) return false;
            return true;
        }

        static bool Crosses(Vector2 a, Vector2 b, List<Vector2> ring)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 c = ring[i], d = ring[(i + 1) % ring.Count];
                if ((c - a).sqrMagnitude < 1e-8f || (d - a).sqrMagnitude < 1e-8f || (c - b).sqrMagnitude < 1e-8f || (d - b).sqrMagnitude < 1e-8f) continue;
                float d1 = Cross(b - a, c - a), d2 = Cross(b - a, d - a), d3 = Cross(d - c, a - c), d4 = Cross(d - c, b - c);
                if (d1 * d2 < 0f && d3 * d4 < 0f) return true;
            }
            return false;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c) =>
            Cross(b - a, p - a) >= 0f && Cross(c - b, p - b) >= 0f && Cross(a - c, p - c) >= 0f;

        /// <summary>A solid prism: the footprint's walls from y0 to y1, its roof, and its underside if it floats.</summary>
        public static Mesh Prism(List<Vector2> p, float y0, float y1)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tri = new List<int>();
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                Vector2 d = b - a;
                if (d.sqrMagnitude < 1e-6f) continue;
                Vector3 normal = new Vector3(d.y, 0f, -d.x).normalized;   // outward for a counter-clockwise ring
                int s = v.Count;
                v.Add(new Vector3(a.x, y0, a.y)); v.Add(new Vector3(b.x, y0, b.y));
                v.Add(new Vector3(b.x, y1, b.y)); v.Add(new Vector3(a.x, y1, a.y));
                for (int k = 0; k < 4; k++) n.Add(normal);
                // Unity front faces wind clockwise seen from the front
                tri.Add(s); tri.Add(s + 2); tri.Add(s + 1);
                tri.Add(s); tri.Add(s + 3); tri.Add(s + 2);
            }
            List<int> cap = Triangulate(p);
            int top = v.Count;
            foreach (Vector2 q in p) { v.Add(new Vector3(q.x, y1, q.y)); n.Add(Vector3.up); }
            for (int i = 0; i < cap.Count; i += 3) { tri.Add(top + cap[i]); tri.Add(top + cap[i + 2]); tri.Add(top + cap[i + 1]); }
            if (y0 > 0.01f)
            {
                int bottom = v.Count;
                foreach (Vector2 q in p) { v.Add(new Vector3(q.x, y0, q.y)); n.Add(Vector3.down); }
                for (int i = 0; i < cap.Count; i += 3) { tri.Add(bottom + cap[i]); tri.Add(bottom + cap[i + 1]); tri.Add(bottom + cap[i + 2]); }
            }
            var mesh = new Mesh { name = "Prism" };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A flat polygon facing up at height y (a paved square, a painted area).</summary>
        public static Mesh Flat(List<Vector2> p, float y)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            foreach (Vector2 q in p) { v.Add(new Vector3(q.x, y, q.y)); n.Add(Vector3.up); }
            List<int> cap = Triangulate(p);
            var tri = new List<int>();
            for (int i = 0; i < cap.Count; i += 3) { tri.Add(cap[i]); tri.Add(cap[i + 2]); tri.Add(cap[i + 1]); }
            var mesh = new Mesh { name = "Flat" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A strip <paramref name="width"/> wide along a polyline, lying flat at height y.</summary>
        public static Mesh Strip(List<Vector2> line, float width, float y)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tri = new List<int>();
            float h = width * 0.5f;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector2 a = line[i], b = line[i + 1];
                Vector2 d = b - a;
                if (d.sqrMagnitude < 1e-4f) continue;
                d.Normalize();
                Vector2 side = new Vector2(-d.y, d.x) * h;
                // run a little past each end so the joins between pieces are covered
                a -= d * h * 0.5f;
                b += d * h * 0.5f;
                int s = v.Count;
                v.Add(new Vector3(a.x - side.x, y, a.y - side.y)); v.Add(new Vector3(a.x + side.x, y, a.y + side.y));
                v.Add(new Vector3(b.x + side.x, y, b.y + side.y)); v.Add(new Vector3(b.x - side.x, y, b.y - side.y));
                for (int k = 0; k < 4; k++) n.Add(Vector3.up);
                tri.Add(s); tri.Add(s + 1); tri.Add(s + 2);
                tri.Add(s); tri.Add(s + 2); tri.Add(s + 3);
            }
            var mesh = new Mesh { name = "Strip" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// The facade of photo windows on a footprint's walls from y0 to y1, pushed out by <paramref name="outset"/>:
        /// whole window columns on each wall (the tile stretched a little to fit) and each floor starting at a floor
        /// line, like <see cref="Shapes.FacadeMesh"/> does for a box. Walls shorter than a window are left bare.
        /// </summary>
        public static Mesh Facade(List<Vector2> p, float y0, float y1, Palette.FacadeLayout l, float outset = 0.03f)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<Vector4>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            float tileH = l.FloorHeight * l.Floors;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a2 = p[i], b2 = p[(i + 1) % p.Count];
                Vector2 d2 = b2 - a2;
                float len = d2.magnitude;
                if (len < l.ColumnWidth * 0.75f) continue;
                Vector3 dir = new Vector3(d2.x, 0f, d2.y) / len;
                Vector3 normal = new Vector3(dir.z, 0f, -dir.x);
                Vector3 a = new Vector3(a2.x, 0f, a2.y) + normal * outset, b = new Vector3(b2.x, 0f, b2.y) + normal * outset;
                int cols = Mathf.Max(1, Mathf.RoundToInt(len / l.ColumnWidth));
                float u1 = l.U0 + cols / (float)l.Columns;
                float v0 = l.V0, v1 = l.V0 + (y1 - y0) / tileH;
                int s = v.Count;
                v.Add(new Vector3(a.x, y0, a.z)); uv.Add(new Vector2(l.U0, v0));
                v.Add(new Vector3(b.x, y0, b.z)); uv.Add(new Vector2(u1, v0));
                v.Add(new Vector3(b.x, y1, b.z)); uv.Add(new Vector2(u1, v1));
                v.Add(new Vector3(a.x, y1, a.z)); uv.Add(new Vector2(l.U0, v1));
                for (int k = 0; k < 4; k++)
                {
                    n.Add(normal);
                    t.Add(new Vector4(dir.x, dir.y, dir.z, 1f));
                }
                tri.Add(s); tri.Add(s + 2); tri.Add(s + 1);
                tri.Add(s); tri.Add(s + 3); tri.Add(s + 2);
            }
            var mesh = new Mesh { name = "Facade" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTangents(t);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
