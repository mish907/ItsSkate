using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The everyday clutter of a real street, which a city built only of the big things lacks: dumpsters and trash
    /// bags in the alleys, wheelie bins by the driveways, cardboard and pallets, traffic cones round road works,
    /// utility cabinets, bike racks, mailboxes, sign posts and shops' sidewalk signs. Like <see cref="Props"/>, their
    /// details go into a block's <see cref="Shapes.MeshBatch"/>; the solid ones (dumpsters, bins, cabinets, racks,
    /// mailboxes) get a box collider, the soft or small ones (bags, cardboard, cones, signs) none.
    /// Positions are in b's space; q turns a thing so its front (−z) faces the way it should (the street, an alley).
    /// </summary>
    public static class Clutter
    {
        public static readonly Color DumpsterGreen = new Color(0.13f, 0.27f, 0.19f);
        public static readonly Color DumpsterBlue = new Color(0.1f, 0.2f, 0.36f);
        public static readonly Color BagBlack = new Color(0.035f, 0.035f, 0.04f);
        public static readonly Color BagGreen = new Color(0.1f, 0.16f, 0.1f);
        public static readonly Color CardboardBrown = new Color(0.56f, 0.42f, 0.27f);
        public static readonly Color ConeOrange = new Color(0.95f, 0.32f, 0.05f);
        public static readonly Color Cabinet = new Color(0.47f, 0.5f, 0.47f);
        public static readonly Color Galvanised = new Color(0.58f, 0.6f, 0.61f);
        public static readonly Color MailBlue = new Color(0.1f, 0.2f, 0.42f);
        public static readonly Color BoardBlack = new Color(0.07f, 0.075f, 0.075f);
        public static readonly Color[] BinLids = { new Color(0.12f, 0.25f, 0.14f), new Color(0.1f, 0.18f, 0.36f), new Color(0.36f, 0.24f, 0.13f), new Color(0.06f, 0.06f, 0.065f) };

        static Mesh coneMesh, coneBand, hoopMesh;
        static Mesh[] bagMeshes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { coneMesh = coneBand = hoopMesh = null; bagMeshes = null; }

        // ------------------------------------------------------------------ the things

        /// <summary>A big steel dumpster on castors, its lid sloping down to the front.</summary>
        public static void Dumpster(Transform b, Shapes.MeshBatch d, Vector3 pos, Quaternion q, Color colour, float length = 1.9f)
        {
            const float depth = 1.15f, front = 1.0f, back = 1.18f, lift = 0.12f;
            SolidBox(b, "Dumpster", pos + Vector3.up * ((back + 0.06f) * 0.5f), new Vector3(length, back + 0.06f, depth), q);
            Vector3 P(float x, float y, float z) => pos + q * new Vector3(x, y, z);
            d.Box(P(0f, lift + (front - lift) * 0.5f, 0f), new Vector3(length, front - lift, depth), q, colour, 0.35f, 0.3f);
            // the back rises higher than the front, under the lid
            d.Box(P(0f, front + (back - front) * 0.5f, depth * 0.25f), new Vector3(length, back - front, depth * 0.5f), q, colour, 0.35f, 0.3f);
            float slope = Mathf.Atan2(back - front, depth) * Mathf.Rad2Deg;
            for (int s = -1; s <= 1; s += 2)
                d.Box(P(s * length * 0.25f, (front + back) * 0.5f + 0.045f, 0f), new Vector3(length * 0.5f - 0.02f, 0.04f, depth + 0.1f),
                    q * Quaternion.Euler(-slope, 0f, 0f), Palette.CarTrim, 0.45f);
            // a lip round the top, ribs down the front and the lifting pockets on the sides
            d.Box(P(0f, front - 0.03f, -depth * 0.5f - 0.02f), new Vector3(length + 0.04f, 0.06f, 0.05f), q, colour * 0.8f, 0.35f, 0.3f);
            for (int i = -1; i <= 1; i++)
                d.Box(P(i * length * 0.32f, lift + (front - lift) * 0.5f, -depth * 0.5f - 0.015f), new Vector3(0.06f, front - lift - 0.05f, 0.03f), q, colour * 0.85f, 0.35f, 0.3f);
            for (int s = -1; s <= 1; s += 2)
                d.Box(P(s * (length * 0.5f + 0.06f), 0.62f, 0f), new Vector3(0.12f, 0.12f, depth * 0.75f), q, colour * 0.8f, 0.35f, 0.3f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    d.Box(P(sx * (length * 0.5f - 0.15f), 0.07f, sz * (depth * 0.5f - 0.15f)), new Vector3(0.06f, 0.11f, 0.11f), q, Palette.Rubber, 0.2f);
                    d.Box(P(sx * (length * 0.5f - 0.15f), lift - 0.01f, sz * (depth * 0.5f - 0.15f)), new Vector3(0.12f, 0.02f, 0.12f), q, Palette.DarkMetal, 0.3f);
                }
        }

        /// <summary>A wheelie bin: a tapered plastic box with a lid, a handle and two wheels at the back.</summary>
        public static void WheelieBin(Transform b, Shapes.MeshBatch d, Vector3 pos, Quaternion q, Color lid)
        {
            SolidBox(b, "Wheelie bin", pos + Vector3.up * 0.5f, new Vector3(0.6f, 1.0f, 0.74f), q);
            Vector3 P(float x, float y, float z) => pos + q * new Vector3(x, y, z);
            Color body = new Color(0.07f, 0.075f, 0.08f);
            d.Box(P(0f, 0.5f, 0f), new Vector3(0.56f, 0.86f, 0.66f), q * Quaternion.Euler(-2.5f, 0f, 0f), body, 0.3f);
            d.Box(P(0f, 0.96f, -0.01f), new Vector3(0.6f, 0.05f, 0.74f), q, lid, 0.35f);
            d.Box(P(0f, 0.92f, 0.36f), new Vector3(0.5f, 0.04f, 0.06f), q, body, 0.3f);
            for (int s = -1; s <= 1; s += 2)
                d.Box(P(s * 0.27f, 0.1f, 0.3f), new Vector3(0.06f, 0.2f, 0.2f), q, Palette.Rubber, 0.2f);
        }

        /// <summary>A pile of 2-5 knotted trash bags, black or dark green, slumped against each other.</summary>
        public static void TrashBags(Shapes.MeshBatch d, Vector3 pos, System.Random rng, int count)
        {
            Mesh[] bags = Bags();
            Color c = rng.NextDouble() < 0.7 ? BagBlack : BagGreen;
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = i == 0 ? 0f : 0.3f + 0.15f * (float)rng.NextDouble();
                Vector3 p = pos + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                float s = 0.85f + 0.35f * (float)rng.NextDouble();
                var rot = Quaternion.Euler((float)rng.NextDouble() * 14f - 7f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 14f - 7f);
                d.Add(bags[rng.Next(bags.Length)], Matrix4x4.TRS(p, rot, new Vector3(s, s * (0.8f + 0.3f * (float)rng.NextDouble()), s)), c, 0.55f);
            }
        }

        /// <summary>Cardboard boxes, taped, a couple stacked, and a flattened one on the ground.</summary>
        public static void Cardboard(Shapes.MeshBatch d, Vector3 pos, Quaternion q, System.Random rng)
        {
            int n = 1 + rng.Next(3);
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                var size = new Vector3(0.4f + 0.25f * (float)rng.NextDouble(), 0.3f + 0.2f * (float)rng.NextDouble(), 0.35f + 0.2f * (float)rng.NextDouble());
                Quaternion r = q * Quaternion.Euler(0f, (float)rng.NextDouble() * 30f - 15f, 0f);
                Vector3 c = pos + q * new Vector3(i == 1 ? 0.55f : 0f, 0f, 0f) + Vector3.up * (y + size.y * 0.5f);
                d.Box(c, size, r, CardboardBrown, 0.08f);
                d.Box(c + Vector3.up * (size.y * 0.5f + 0.002f), new Vector3(0.06f, 0.004f, size.z + 0.004f), r, new Color(0.66f, 0.55f, 0.38f), 0.5f);
                if (i == 0 && n == 3) y += size.y;
            }
            d.Box(pos + q * new Vector3(-0.7f, 0.008f, 0.1f), new Vector3(0.7f, 0.012f, 1.0f), q * Quaternion.Euler(0f, 20f, 0f), CardboardBrown * 0.9f, 0.08f);
        }

        /// <summary>A wooden pallet (or a short stack of them) lying flat.</summary>
        public static void Pallets(Shapes.MeshBatch d, Vector3 pos, Quaternion q, int stack)
        {
            for (int k = 0; k < stack; k++)
            {
                float y = k * 0.145f;
                for (int i = -1; i <= 1; i++)
                    d.Box(pos + q * new Vector3(0f, y + 0.05f, i * 0.52f), new Vector3(1.2f, 0.1f, 0.1f), q, Palette.Wood, 0.1f);
                for (int i = 0; i < 6; i++)
                    d.Box(pos + q * new Vector3(-0.53f + i * 0.212f, y + 0.12f, 0f), new Vector3(0.14f, 0.022f, 1.15f), q, Palette.Wood, 0.1f);
            }
        }

        /// <summary>A traffic cone: orange with two white bands, on a black square foot.</summary>
        public static void Cone(Shapes.MeshBatch d, Vector3 pos, float yaw)
        {
            if (coneMesh == null) BuildCone();
            var m = Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            d.Add(coneMesh, m, ConeOrange, 0.45f);
            d.Add(coneBand, m, Palette.SignWhite, 0.55f);
            d.Box(pos + Vector3.up * 0.018f, new Vector3(0.38f, 0.036f, 0.38f), yaw, Palette.CarTrim, 0.3f);
        }

        /// <summary>A grey utility cabinet on a concrete plinth, with vents.</summary>
        public static void UtilityBox(Transform b, Shapes.MeshBatch d, Vector3 pos, Quaternion q)
        {
            SolidBox(b, "Cabinet", pos + Vector3.up * 0.65f, new Vector3(0.95f, 1.3f, 0.45f), q);
            Vector3 P(float x, float y, float z) => pos + q * new Vector3(x, y, z);
            d.Box(P(0f, 0.05f, 0f), new Vector3(1.0f, 0.1f, 0.5f), q, Palette.Concrete, 0.1f);
            d.Box(P(0f, 0.66f, 0f), new Vector3(0.9f, 1.12f, 0.4f), q, Cabinet, 0.3f, 0.2f);
            d.Box(P(0f, 1.25f, 0f), new Vector3(0.96f, 0.05f, 0.46f), q, Cabinet * 0.85f, 0.3f, 0.2f);
            d.Box(P(0f, 0.66f, -0.201f), new Vector3(0.006f, 1.0f, 0.006f), q, Palette.CarTrim, 0.2f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                    d.Box(P(s * 0.22f, 0.3f + i * 0.05f, -0.202f), new Vector3(0.24f, 0.015f, 0.006f), q, Palette.CarTrim, 0.2f);
            d.Box(P(0.36f, 0.75f, -0.205f), new Vector3(0.02f, 0.08f, 0.012f), q, Palette.Chrome, 0.6f, 0.8f);
        }

        /// <summary>A row of galvanised hoops to lock bikes to, along the pavement.</summary>
        public static void BikeRack(Transform b, Shapes.MeshBatch d, Vector3 pos, Quaternion q, int hoops = 3)
        {
            if (hoopMesh == null) hoopMesh = BuildHoop();
            float span = (hoops - 1) * 0.85f;
            SolidBox(b, "Bike rack", pos + Vector3.up * 0.45f, new Vector3(span + 0.1f, 0.9f, 0.75f), q);
            for (int i = 0; i < hoops; i++)
                d.Add(hoopMesh, Matrix4x4.TRS(pos + q * new Vector3(-span * 0.5f + i * 0.85f, 0f, 0f), q, Vector3.one), Galvanised, 0.55f, 0.8f);
        }

        /// <summary>A blue mailbox on short legs, its top rounded.</summary>
        public static void Mailbox(Transform b, Shapes.MeshBatch d, Vector3 pos, Quaternion q)
        {
            SolidBox(b, "Mailbox", pos + Vector3.up * 0.65f, new Vector3(0.52f, 1.3f, 0.52f), q);
            Vector3 P(float x, float y, float z) => pos + q * new Vector3(x, y, z);
            d.Box(P(0f, 0.72f, 0f), new Vector3(0.5f, 0.86f, 0.5f), q, MailBlue, 0.4f);
            d.Add(Shapes.Cylinder, Matrix4x4.TRS(P(0f, 1.15f, 0f), q * Quaternion.Euler(0f, 0f, 90f), new Vector3(0.5f, 0.25f, 0.5f)), MailBlue, 0.4f);
            d.Box(P(0f, 0.98f, -0.252f), new Vector3(0.32f, 0.05f, 0.01f), q, Palette.CarTrim, 0.3f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    d.Box(P(sx * 0.2f, 0.15f, sz * 0.2f), new Vector3(0.05f, 0.3f, 0.05f), q, MailBlue * 0.7f, 0.35f);
        }

        /// <summary>A sign on a pole at the curb: a white plate with a red band (no parking, a street cleaning day).</summary>
        public static void SignPost(Transform b, Shapes.MeshBatch d, Vector3 pos, Quaternion q)
        {
            Solid(b, "Sign post", pos, 2.4f, 0.04f);
            d.Cyl(pos, pos + Vector3.up * 2.5f, 0.055f, Palette.DarkMetal, 0.4f, 0.5f);
            Vector3 face = pos + Vector3.up * 2.05f + q * Vector3.back * 0.035f;
            d.Box(face, new Vector3(0.32f, 0.46f, 0.012f), q, Palette.SignWhite, 0.4f);
            d.Box(face + Vector3.up * 0.15f + q * Vector3.back * 0.007f, new Vector3(0.3f, 0.12f, 0.004f), q, new Color(0.7f, 0.08f, 0.07f), 0.4f);
            d.Box(face + Vector3.down * 0.07f + q * Vector3.back * 0.007f, new Vector3(0.22f, 0.025f, 0.004f), q, Palette.CarTrim, 0.4f);
            d.Box(face + Vector3.down * 0.13f + q * Vector3.back * 0.007f, new Vector3(0.18f, 0.025f, 0.004f), q, Palette.CarTrim, 0.4f);
        }

        /// <summary>A shop's A-frame sidewalk sign, a chalk board each side.</summary>
        public static void AFrame(Shapes.MeshBatch d, Vector3 pos, Quaternion q)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Quaternion r = q * Quaternion.Euler(s * 13f, 0f, 0f);
                Vector3 c = pos + Vector3.up * 0.47f + q * new Vector3(0f, 0f, s * 0.11f);
                d.Box(c, new Vector3(0.6f, 0.95f, 0.025f), r, BoardBlack, 0.3f);
                d.Box(c + r * new Vector3(0f, 0.02f, s * 0.014f), new Vector3(0.5f, 0.75f, 0.004f), r, new Color(0.15f, 0.17f, 0.16f), 0.15f);
                d.Box(c + r * new Vector3(0f, 0.2f, s * 0.017f), new Vector3(0.36f, 0.05f, 0.002f), r, Palette.SignWhite * 0.9f, 0.1f);
                d.Box(c + r * new Vector3(0f, 0.05f, s * 0.017f), new Vector3(0.28f, 0.035f, 0.002f), r, Palette.SignWhite * 0.85f, 0.1f);
            }
        }

        // ------------------------------------------------------------------ meshes

        static void BuildCone()
        {
            // the body: a cone from a wide base up to a round top (r, y)
            coneMesh = Lathe("Cone", new[] { new Vector2(0.15f, 0.035f), new Vector2(0.13f, 0.2f), new Vector2(0.075f, 0.52f), new Vector2(0.035f, 0.7f), new Vector2(0.0f, 0.71f) }, 12);
            // two white sleeves just proud of it
            var a = Lathe("Band", new[] { new Vector2(0.115f, 0.28f), new Vector2(0.1f, 0.38f) }, 12, 0.004f);
            var c = Lathe("Band", new[] { new Vector2(0.083f, 0.47f), new Vector2(0.07f, 0.55f) }, 12, 0.004f);
            coneBand = new Mesh { name = "Cone bands" };
            coneBand.CombineMeshes(new[] { new CombineInstance { mesh = a, transform = Matrix4x4.identity }, new CombineInstance { mesh = c, transform = Matrix4x4.identity } }, true, true);
        }

        // A surface turned round the y axis through the origin from (r, y) points, bottom to top, facing out.
        static Mesh Lathe(string name, Vector2[] prof, int segs, float grow = 0f)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int m = 0; m <= segs; m++)
            {
                float th = m * Mathf.PI * 2f / segs;
                foreach (var p in prof) v.Add(new Vector3(Mathf.Cos(th) * (p.x + grow), p.y, Mathf.Sin(th) * (p.x + grow)));
            }
            int n = prof.Length;
            for (int m = 0; m < segs; m++)
                for (int k = 0; k + 1 < n; k++)
                {
                    int a = m * n + k, b = a + 1, c = a + n, e = c + 1;
                    // going up the profile and round the axis, (a, e, c) and (a, b, e) face away from it
                    Vector3 nrm = Vector3.Cross(v[e] - v[a], v[c] - v[a]);
                    Vector3 outDir = new Vector3(v[a].x + v[e].x, 0f, v[a].z + v[e].z);
                    if (Vector3.Dot(nrm, outDir) >= 0f) { t.Add(a); t.Add(e); t.Add(c); t.Add(a); t.Add(b); t.Add(e); }
                    else { t.Add(a); t.Add(c); t.Add(e); t.Add(a); t.Add(e); t.Add(b); }
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        // A bike hoop: a bent tube, an upside-down U 0.85 m high and 0.7 m across, in the y-z plane.
        static Mesh BuildHoop()
        {
            var path = new List<Vector3>();
            const float h = 0.85f, r = 0.3f, legs = h - r;
            path.Add(new Vector3(0f, 0f, -r));
            path.Add(new Vector3(0f, legs, -r));
            for (int i = 1; i < 8; i++)
            {
                float a = Mathf.PI * i / 8f;
                path.Add(new Vector3(0f, legs + Mathf.Sin(a) * r, -Mathf.Cos(a) * r));
            }
            path.Add(new Vector3(0f, legs, r));
            path.Add(new Vector3(0f, 0f, r));
            return Tube("Hoop", path, 0.025f, 6);
        }

        // A tube of the given radius along a path (sides round it), smooth.
        static Mesh Tube(string name, List<Vector3> path, float radius, int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 fwd = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.right, up = Vector3.Cross(fwd, side).normalized;
                side = Vector3.Cross(up, fwd).normalized;
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    v.Add(path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius);
                }
            }
            for (int i = 0; i + 1 < path.Count; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, e = b + sides;
                    Vector3 mid = (path[i] + path[i + 1]) * 0.5f, nrm = Vector3.Cross(v[b] - v[a], v[e] - v[a]);
                    if (Vector3.Dot(nrm, (v[a] + v[e]) * 0.5f - mid) >= 0f) { t.Add(a); t.Add(b); t.Add(e); t.Add(a); t.Add(e); t.Add(c); }
                    else { t.Add(a); t.Add(e); t.Add(b); t.Add(a); t.Add(c); t.Add(e); }
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        // Three lumpy sacks, gathered and tied at the top.
        static Mesh[] Bags()
        {
            if (bagMeshes != null && bagMeshes[0] != null) return bagMeshes;   // (Unity can unload them between maps)
            bagMeshes = new Mesh[3];
            var rng = new System.Random(99);
            var prof = new[] { new Vector2(0.0f, 0.0f), new Vector2(0.2f, 0.01f), new Vector2(0.26f, 0.12f), new Vector2(0.27f, 0.26f), new Vector2(0.21f, 0.4f), new Vector2(0.08f, 0.5f), new Vector2(0.03f, 0.55f), new Vector2(0.05f, 0.62f), new Vector2(0.0f, 0.64f) };
            for (int k = 0; k < 3; k++)
            {
                Mesh m = Lathe("Trash bag", prof, 9);
                var v = new List<Vector3>();
                m.GetVertices(v);
                float sx = 0.9f + 0.25f * (float)rng.NextDouble(), sz = 0.8f + 0.2f * (float)rng.NextDouble(), seed = k * 7.3f;
                for (int i = 0; i < v.Count; i++)
                {
                    Vector3 p = v[i];
                    // lumps where the rubbish inside pushes out, a sag to one side
                    float lump = 1f + 0.16f * (Mathf.PerlinNoise(p.x * 6f + seed, p.y * 6f + p.z * 4f) - 0.5f) * 2f;
                    float y = p.y < 0.45f ? 1f : 0f;
                    v[i] = new Vector3(p.x * sx * Mathf.Lerp(1f, lump, y), p.y, p.z * sz * Mathf.Lerp(1f, lump, y)) + new Vector3(0.05f * p.y, 0f, 0f);
                }
                m.SetVertices(v);
                m.RecalculateNormals();
                m.RecalculateBounds();
                bagMeshes[k] = m;
            }
            return bagMeshes;
        }

        // ------------------------------------------------------------------ helpers

        static void SolidBox(Transform b, string name, Vector3 center, Vector3 size, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(b, false);
            go.transform.localPosition = center;
            go.transform.localRotation = rot;
            go.AddComponent<BoxCollider>().size = size;
        }

        static void Solid(Transform b, string name, Vector3 pos, float height, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(b, false);
            go.transform.localPosition = pos + Vector3.up * (height * 0.5f);
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = radius;
            c.height = height;
        }
    }
}
