using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlickCity
{
    /// <summary>
    /// Builds visible (and usually solid) shapes from code: boxes, bars,
    /// banks and curved quarter pipes. All positions are in the parent's space.
    /// </summary>
    public static class Shapes
    {
        static Mesh cube, cylinder, sphere, capsule;

        public static Mesh Cube => cube != null ? cube : (cube = Grab(PrimitiveType.Cube));
        public static Mesh Cylinder => cylinder != null ? cylinder : (cylinder = Grab(PrimitiveType.Cylinder));
        public static Mesh Sphere => sphere != null ? sphere : (sphere = Grab(PrimitiveType.Sphere));
        public static Mesh Capsule => capsule != null ? capsule : (capsule = Grab(PrimitiveType.Capsule));

        static Mesh Grab(PrimitiveType type)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.SetActive(false);
            Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            return mesh;
        }

        public static GameObject Visual(Transform parent, string name, Mesh mesh, Color color, Vector3 localPos,
            Quaternion localRot, Vector3 localScale, float gloss = 0.1f, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Palette.Get(color, gloss);
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A box from its centre and size, turned by <paramref name="yaw"/> degrees.</summary>
        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Color color,
            float yaw = 0f, bool solid = true, float gloss = 0.1f)
        {
            return BoxR(parent, name, center, size, Quaternion.Euler(0f, yaw, 0f), color, solid, gloss);
        }

        public static GameObject BoxR(Transform parent, string name, Vector3 center, Vector3 size, Quaternion rot,
            Color color, bool solid = true, float gloss = 0.1f)
        {
            var go = Visual(parent, name, Cube, color, center, rot, size, gloss, solid);
            if (solid) go.AddComponent<BoxCollider>();
            return go;
        }

        /// <summary>A box standing on <paramref name="baseY"/>, given its footprint centre and size.</summary>
        public static GameObject Block(Transform parent, string name, float x, float z, float sizeX, float sizeZ,
            float baseY, float height, Color color, bool solid = true)
        {
            return Box(parent, name, new Vector3(x, baseY + height * 0.5f, z), new Vector3(sizeX, height, sizeZ),
                color, 0f, solid);
        }

        /// <summary>A flat painted strip (no collider, no shadow) lying at height y.</summary>
        public static GameObject Paint(Transform parent, string name, Vector3 center, float sizeX, float sizeZ,
            Color color, float yaw = 0f)
        {
            return Visual(parent, name, Cube, color, center, Quaternion.Euler(0f, yaw, 0f),
                new Vector3(sizeX, 0.004f, sizeZ), 0.05f, false);
        }

        /// <summary>A round bar from a to b (rails, posts, poles).</summary>
        public static GameObject Bar(Transform parent, string name, Vector3 a, Vector3 b, float diameter, Color color,
            bool solid = true)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, d / len);
            var go = Visual(parent, name, Cylinder, color, (a + b) * 0.5f, rot,
                new Vector3(diameter, len * 0.5f, diameter), 0.55f);
            if (solid)
            {
                var c = go.AddComponent<CapsuleCollider>();
                c.direction = 1;
                c.radius = 0.5f;
                c.height = 2f;
                c.center = Vector3.zero;
            }
            return go;
        }

        /// <summary>A box whose top face runs along the line a→b and hangs <paramref name="height"/> below it.</summary>
        public static GameObject SlopedBox(Transform parent, string name, Vector3 a, Vector3 b, float width,
            float height, Color color)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            Quaternion rot = Quaternion.LookRotation(d / len, Vector3.up);
            Vector3 center = (a + b) * 0.5f - rot * Vector3.up * (height * 0.5f);
            return BoxR(parent, name, center, new Vector3(width, height, len), rot, color);
        }

        /// <summary>A flat bank (wedge) that rises toward local +Z: front edge at pos, top edge `length` further on.</summary>
        public static GameObject Wedge(Transform parent, string name, Vector3 pos, float yaw, float width,
            float length, float height, Color color)
        {
            return MeshObject(parent, name, WedgeMesh(width, length, height), color, pos, Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>
        /// A curved quarter pipe that rises toward local +Z from its bottom edge at pos.
        /// Small angles (25-35°) make smooth kickers. Returns the root; the lip is at (0, topY, topZ).
        /// </summary>
        public static GameObject QuarterPipe(Transform parent, string name, Vector3 pos, float yaw, float width,
            float radius, float angle, float deckDepth, Color rampColor, Color deckColor, bool coping = true)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            int segments = Mathf.Max(6, Mathf.CeilToInt(angle / 5f));
            MeshObject(root.transform, "Surface", QuarterPipeMesh(width, radius, angle, segments), rampColor,
                Vector3.zero, Quaternion.identity);

            QuarterPipeSize(radius, angle, out float topZ, out float topY);
            if (deckDepth > 0f)
                Box(root.transform, "Deck", new Vector3(0f, topY * 0.5f, topZ + deckDepth * 0.5f),
                    new Vector3(width, topY, deckDepth), deckColor);
            if (coping)
                Bar(root.transform, "Coping", new Vector3(-width * 0.5f, topY, topZ),
                    new Vector3(width * 0.5f, topY, topZ), 0.07f, Palette.Metal, false);
            return root;
        }

        public static void QuarterPipeSize(float radius, float angle, out float topZ, out float topY)
        {
            float a = angle * Mathf.Deg2Rad;
            topZ = radius * Mathf.Sin(a);
            topY = radius * (1f - Mathf.Cos(a));
        }

        public static GameObject MeshObject(Transform parent, string name, Mesh mesh, Color color, Vector3 pos,
            Quaternion rot, bool solid = true)
        {
            var go = Visual(parent, name, mesh, color, pos, rot, Vector3.one);
            if (solid)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
            }
            return go;
        }

        // Unity front faces wind clockwise: Cross(b - a, c - a) points out of the face.
        public static Mesh WedgeMesh(float width, float length, float height)
        {
            float hw = width * 0.5f;
            Vector3 fl = new Vector3(-hw, 0f, 0f), fr = new Vector3(hw, 0f, 0f);
            Vector3 bl = new Vector3(-hw, 0f, length), br = new Vector3(hw, 0f, length);
            Vector3 tl = new Vector3(-hw, height, length), tr = new Vector3(hw, height, length);

            var b = new MeshBuilder();
            b.Quad(fl, tl, tr, fr);   // slope
            b.Quad(bl, br, tr, tl);   // back
            b.Tri(fr, tr, br);        // right side
            b.Tri(fl, bl, tl);        // left side
            return b.ToMesh("Wedge");
        }

        /// <summary>
        /// Part of a flat ring round the origin, between two radii, from one angle to another (degrees, 0 = +Z,
        /// clockwise from above, like a yaw); its top at y = 0 and its bottom <paramref name="height"/> below. A curved
        /// deck (a footbridge) or, tall and thin, a curved wall.
        /// </summary>
        public static Mesh RingMesh(float inner, float outer, float height, float fromDeg, float toDeg, int segments)
        {
            var b = new MeshBuilder();
            Vector3 P(float deg, float r, float y) =>
                new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.Lerp(fromDeg, toDeg, i / (float)segments), a1 = Mathf.Lerp(fromDeg, toDeg, (i + 1) / (float)segments);
                Vector3 i0 = P(a0, inner, 0f), o0 = P(a0, outer, 0f), i1 = P(a1, inner, 0f), o1 = P(a1, outer, 0f);
                Vector3 i0b = P(a0, inner, -height), o0b = P(a0, outer, -height), i1b = P(a1, inner, -height), o1b = P(a1, outer, -height);
                b.Quad(i0, o0, o1, i1);        // top
                b.Quad(i1b, o1b, o0b, i0b);    // bottom
                b.Quad(o1b, o1, o0, o0b);      // outside
                b.Quad(i0b, i0, i1, i1b);      // inside
                if (i == 0) b.Quad(i0b, o0b, o0, i0);                  // the open ends
                if (i == segments - 1) b.Quad(o1b, i1b, i1, o1);
            }
            return b.ToMesh("Ring");
        }

        public static Mesh QuarterPipeMesh(float width, float radius, float angle, int segments)
        {
            float hw = width * 0.5f;
            float maxA = angle * Mathf.Deg2Rad;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Curved riding surface with smooth normals.
            for (int i = 0; i <= segments; i++)
            {
                float a = maxA * i / segments;
                float z = radius * Mathf.Sin(a), y = radius * (1f - Mathf.Cos(a));
                Vector3 n = new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a));
                verts.Add(new Vector3(-hw, y, z)); norms.Add(n); uvs.Add(new Vector2(0f, a * radius));
                verts.Add(new Vector3(hw, y, z)); norms.Add(n); uvs.Add(new Vector2(width, a * radius));
            }
            for (int i = 0; i < segments; i++)
            {
                int a0 = i * 2, a1 = i * 2 + 1, b0 = (i + 1) * 2, b1 = (i + 1) * 2 + 1;
                tris.Add(a0); tris.Add(b0); tris.Add(b1);
                tris.Add(a0); tris.Add(b1); tris.Add(a1);
            }

            // Sides: a fan from the bottom-back corner (the shape is star-shaped from there).
            float topZ = radius * Mathf.Sin(maxA), topY = radius * (1f - Mathf.Cos(maxA));
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -hw : hw;
                Vector3 n = new Vector3(side == 0 ? -1f : 1f, 0f, 0f);
                int start = verts.Count;
                verts.Add(new Vector3(x, 0f, topZ)); norms.Add(n); uvs.Add(new Vector2(topZ, 0f));
                for (int i = 0; i <= segments; i++)
                {
                    float a = maxA * i / segments;
                    float z = radius * Mathf.Sin(a), y = radius * (1f - Mathf.Cos(a));
                    verts.Add(new Vector3(x, y, z)); norms.Add(n); uvs.Add(new Vector2(z, y));
                }
                for (int i = 0; i < segments; i++)
                {
                    int p = start, ai = start + 1 + i, aj = start + 2 + i;
                    if (side == 1) { tris.Add(p); tris.Add(ai); tris.Add(aj); }
                    else { tris.Add(p); tris.Add(aj); tris.Add(ai); }
                }
            }

            // Back face (facing +Z), hidden behind the deck when there is one.
            int bs = verts.Count;
            Vector3 bn = Vector3.forward;
            verts.Add(new Vector3(-hw, 0f, topZ)); norms.Add(bn); uvs.Add(Vector2.zero);
            verts.Add(new Vector3(hw, 0f, topZ)); norms.Add(bn); uvs.Add(new Vector2(width, 0f));
            verts.Add(new Vector3(hw, topY, topZ)); norms.Add(bn); uvs.Add(new Vector2(width, topY));
            verts.Add(new Vector3(-hw, topY, topZ)); norms.Add(bn); uvs.Add(new Vector2(0f, topY));
            tris.Add(bs); tris.Add(bs + 2); tris.Add(bs + 3);
            tris.Add(bs); tris.Add(bs + 1); tris.Add(bs + 2);

            var mesh = new Mesh { name = "QuarterPipe" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A quarter pipe bent round a centre: <see cref="QuarterPipeMesh"/>'s profile swept round the origin from one
        /// angle to another (degrees, 0 = +Z, clockwise from above, like a yaw, as <see cref="RingMesh"/>), its bottom
        /// edge <paramref name="baseRadius"/> from the centre and rising away from it, so the ramp faces the middle (a
        /// bowl's corner, or a round end). Its coping is at baseRadius + topZ, at topY. The ends are closed; the back
        /// is left open for a deck to cover.
        /// </summary>
        public static Mesh QuarterArcMesh(float baseRadius, float radius, float angle, float fromDeg, float toDeg,
            int segments, int arcSegments)
        {
            float maxA = angle * Mathf.Deg2Rad;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3 Out(float deg) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), 0f, Mathf.Cos(deg * Mathf.Deg2Rad));
            // a triangle wound so it faces the way it should (Unity's front faces wind clockwise)
            void Tri(int a, int b, int c, Vector3 facing)
            {
                bool ok = Vector3.Dot(Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]), facing) >= 0f;
                tris.Add(a);
                tris.Add(ok ? b : c);
                tris.Add(ok ? c : b);
            }

            // the riding surface, with smooth normals: rows round the arc, columns up the profile
            int cols = segments + 1;
            for (int j = 0; j <= arcSegments; j++)
            {
                float deg = Mathf.Lerp(fromDeg, toDeg, j / (float)arcSegments);
                Vector3 o = Out(deg);
                for (int i = 0; i <= segments; i++)
                {
                    float a = maxA * i / segments;
                    float rho = baseRadius + radius * Mathf.Sin(a), y = radius * (1f - Mathf.Cos(a));
                    verts.Add(o * rho + Vector3.up * y);
                    norms.Add((Vector3.up * Mathf.Cos(a) - o * Mathf.Sin(a)).normalized);
                    uvs.Add(new Vector2(rho * (deg - fromDeg) * Mathf.Deg2Rad, a * radius));
                }
            }
            for (int j = 0; j < arcSegments; j++)
                for (int i = 0; i < segments; i++)
                {
                    int p00 = j * cols + i, p01 = p00 + 1, p10 = p00 + cols, p11 = p10 + 1;
                    Vector3 n = norms[p00] + norms[p11];
                    Tri(p00, p01, p11, n);
                    Tri(p00, p11, p10, n);
                }

            // the two ends: a fan from the bottom-back corner over the profile
            float topZ = radius * Mathf.Sin(maxA);
            for (int e = 0; e < 2; e++)
            {
                float deg = e == 0 ? fromDeg : toDeg;
                Vector3 o = Out(deg);
                Vector3 n = Vector3.Cross(Vector3.up, o) * (e == 0 ? -1f : 1f);   // away from the piece
                if (toDeg < fromDeg) n = -n;
                int start = verts.Count;
                verts.Add(o * (baseRadius + topZ)); norms.Add(n); uvs.Add(new Vector2(baseRadius + topZ, 0f));
                for (int i = 0; i <= segments; i++)
                {
                    float a = maxA * i / segments;
                    float rho = baseRadius + radius * Mathf.Sin(a), y = radius * (1f - Mathf.Cos(a));
                    verts.Add(o * rho + Vector3.up * y); norms.Add(n); uvs.Add(new Vector2(rho, y));
                }
                for (int i = 0; i < segments; i++) Tri(start, start + 1 + i, start + 2 + i, n);
            }

            var mesh = new Mesh { name = "QuarterArc" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Collects lots of small decorative pieces (window frames, signs, car parts, rooftop boxes) and merges them
        /// into one mesh per material, so a block's details are a handful of objects instead of thousands.
        /// Positions are in the space of the transform passed to <see cref="Flush"/>. Nothing here is solid.
        /// </summary>
        public class MeshBatch
        {
            readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();
            readonly Dictionary<Material, int> verts = new Dictionary<Material, int>();

            public void Add(Mesh mesh, Matrix4x4 m, Material mat)
            {
                if (!parts.TryGetValue(mat, out var list)) parts[mat] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, transform = m });
                verts[mat] = (verts.TryGetValue(mat, out int n) ? n : 0) + mesh.vertexCount;
            }

            public void Add(Mesh mesh, Matrix4x4 m, Color color, float gloss = 0.1f, float metallic = 0f) =>
                Add(mesh, m, Palette.Get(color, gloss, metallic));

            public void Box(Vector3 center, Vector3 size, Quaternion rot, Color color, float gloss = 0.1f, float metallic = 0f) =>
                Add(Cube, Matrix4x4.TRS(center, rot, size), color, gloss, metallic);

            public void Box(Vector3 center, Vector3 size, float yaw, Color color, float gloss = 0.1f) =>
                Box(center, size, Quaternion.Euler(0f, yaw, 0f), color, gloss);

            public void Cyl(Vector3 a, Vector3 b, float diameter, Color color, float gloss = 0.3f, float metallic = 0f)
            {
                Vector3 d = b - a;
                float len = d.magnitude;
                if (len < 1e-4f) return;
                Add(Cylinder, Matrix4x4.TRS((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d / len),
                    new Vector3(diameter, len * 0.5f, diameter)), color, gloss, metallic);
            }

            public bool Empty => parts.Count == 0;

            public void Flush(Transform parent, string name, bool castShadows = true)
            {
                foreach (var kv in parts)
                {
                    var all = kv.Value;
                    for (int start = 0; start < all.Count;)
                    {
                        // keep each mesh under the 32-bit-index-free limit where we can; very big ones use 32-bit indices
                        int count = 0, v = 0;
                        while (start + count < all.Count && (v + all[start + count].mesh.vertexCount <= 60000 || count == 0))
                        {
                            v += all[start + count].mesh.vertexCount;
                            count++;
                        }
                        var mesh = new Mesh { name = name };
                        if (v > 65000) mesh.indexFormat = IndexFormat.UInt32;
                        mesh.CombineMeshes(all.GetRange(start, count).ToArray(), true, true);
                        var go = new GameObject(name);
                        go.transform.SetParent(parent, false);
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var mr = go.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = kv.Key;
                        mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                        start += count;
                    }
                }
                parts.Clear();
                verts.Clear();
            }
        }

        /// <summary>
        /// A building's facade above its ground floor: the four walls of the footprint (centre x, z; size sx × sz)
        /// from y0 to y1, pushed out by <paramref name="outset"/>, with UVs in facade tiles so whole windows meet at
        /// each corner and each floor starts at a floor line, and tangents along the walls for the normal map.
        /// </summary>
        public static Mesh FacadeMesh(float x, float z, float sx, float sz, float y0, float y1, Palette.FacadeLayout l, float outset = 0.02f)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<Vector4>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            float hx = sx * 0.5f + outset, hz = sz * 0.5f + outset;
            float tileH = l.FloorHeight * l.Floors;
            // the four walls, counter-clockwise seen from above, each from its left end to its right end seen from outside
            Vector3[] a = { new Vector3(x - hx, 0f, z - hz), new Vector3(x + hx, 0f, z - hz), new Vector3(x + hx, 0f, z + hz), new Vector3(x - hx, 0f, z + hz) };
            for (int w = 0; w < 4; w++)
            {
                Vector3 p0 = a[w], p1 = a[(w + 1) % 4];
                Vector3 along = p1 - p0;
                float len = along.magnitude;
                Vector3 dir = along / len;
                Vector3 normal = new Vector3(dir.z, 0f, -dir.x);   // outward
                // whole window columns along the wall: stretch the tile a little so they fit
                int cols = Mathf.Max(1, Mathf.RoundToInt(len / l.ColumnWidth));
                float u1 = l.U0 + cols / (float)l.Columns;
                float v0 = l.V0, v1 = l.V0 + (y1 - y0) / tileH;
                int s = v.Count;
                v.Add(new Vector3(p0.x, y0, p0.z)); uv.Add(new Vector2(l.U0, v0));
                v.Add(new Vector3(p1.x, y0, p1.z)); uv.Add(new Vector2(u1, v0));
                v.Add(new Vector3(p1.x, y1, p1.z)); uv.Add(new Vector2(u1, v1));
                v.Add(new Vector3(p0.x, y1, p0.z)); uv.Add(new Vector2(l.U0, v1));
                for (int k = 0; k < 4; k++)
                {
                    n.Add(normal);
                    t.Add(new Vector4(dir.x, dir.y, dir.z, 1f));
                }
                // front faces wind clockwise seen from outside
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

        /// <summary>Small helper for flat-shaded meshes.</summary>
        class MeshBuilder
        {
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<Vector3> norms = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> tris = new List<int>();

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int s = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(new Vector2(a.x + a.z, a.y)); uvs.Add(new Vector2(b.x + b.z, b.y)); uvs.Add(new Vector2(c.x + c.z, c.y));
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Tri(a, b, c);
                Tri(a, c, d);
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(verts);
                m.SetNormals(norms);
                m.SetUVs(0, uvs);
                m.SetTriangles(tris, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
