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
