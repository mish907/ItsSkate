using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlickCity
{
    /// <summary>
    /// The country round a city, so the town sits in a valley instead of floating on the haze: grass from the map's
    /// edge out, rising into wooded hills all round (Skate's Port Carverton has its hills), and woods just behind the
    /// city wall. All of it is scenery: no colliders, no shadows, beyond where you can skate.
    /// </summary>
    public static class Landscape
    {
        const float Cell = 15f;

        /// <param name="ground">The map's own ground (x, z): the hills start beyond it, and nothing is put on it.</param>
        /// <param name="clear">Keep trees out of these (x, z) rectangles: the parts of the map outside the wall that you can reach.</param>
        public static void Hills(Transform root, Rect ground, float wall, Rect[] clear, int seed)
        {
            var t = new GameObject("Landscape").transform;
            t.SetParent(root, false);
            var rng = new System.Random(seed);
            float ox = R(rng, 0f, 100f), oz = R(rng, 0f, 100f);

            // ------------------------------------------------------------------ the hills
            float reach = 620f;
            float x0 = ground.xMin - reach, x1 = ground.xMax + reach, z0 = ground.yMin - reach, z1 = ground.yMax + reach;
            int nx = Mathf.CeilToInt((x1 - x0) / Cell), nz = Mathf.CeilToInt((z1 - z0) / Cell);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = x0 + i * Cell, z = z0 + j * Cell;
                    verts.Add(new Vector3(x, Height(ground, x, z, ox, oz), z));
                    float e = 2f;
                    float hx = Height(ground, x + e, z, ox, oz) - Height(ground, x - e, z, ox, oz);
                    float hz = Height(ground, x, z + e, ox, oz) - Height(ground, x, z - e, ox, oz);
                    norms.Add(new Vector3(-hx, 2f * e, -hz).normalized);
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float xa = x0 + i * Cell, za = z0 + j * Cell;
                    // under the map's own ground: nothing to draw
                    if (xa >= ground.xMin && xa + Cell <= ground.xMax && za >= ground.yMin && za + Cell <= ground.yMax) continue;
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(b);
                }
            var mesh = new Mesh { name = "Hills", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var hills = new GameObject("Hills");
            hills.transform.SetParent(t, false);
            hills.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = hills.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Palette.Get(Palette.Hillside);
            mr.shadowCastingMode = ShadowCastingMode.Off;

            // grass between the city wall and the edge of the map's ground
            float w = wall + 0.6f;
            Shapes.Paint(t, "Grass", new Vector3((ground.xMin - w) * 0.5f, 0.003f, ground.center.y), -w - ground.xMin, ground.height, Palette.Grass);
            Shapes.Paint(t, "Grass", new Vector3((ground.xMax + w) * 0.5f, 0.003f, ground.center.y), ground.xMax - w, ground.height, Palette.Grass);
            Shapes.Paint(t, "Grass", new Vector3(0f, 0.003f, (ground.yMin - w) * 0.5f), w * 2f, -w - ground.yMin, Palette.Grass);
            Shapes.Paint(t, "Grass", new Vector3(0f, 0.003f, (ground.yMax + w) * 0.5f), w * 2f, ground.yMax - w, Palette.Grass);

            // ------------------------------------------------------------------ the woods
            var trees = new List<Vector3>();
            var sizes = new List<float>();
            float step = 11f;
            for (float z = z0 + 200f; z < z1 - 200f; z += step)
                for (float x = x0 + 200f; x < x1 - 200f; x += step)
                {
                    float px = x + R(rng, -0.45f, 0.45f) * step, pz = z + R(rng, -0.45f, 0.45f) * step;
                    float d = Outside(ground, px, pz);
                    // behind the wall, on the ground: from 25 m past it to the map's edge
                    bool behindWall = d <= 0f && (Mathf.Abs(px) > wall + 25f || Mathf.Abs(pz - 0f) > wall + 25f);
                    if (!behindWall && (d <= 0f || d > 330f)) continue;
                    bool blocked = false;
                    foreach (Rect r in clear) if (r.Contains(new Vector2(px, pz))) { blocked = true; break; }
                    if (blocked) continue;
                    // in woods and clearings, thinning out as the hills get higher and further
                    float wood = Grime.Fbm(px * 0.012f + ox, pz * 0.012f + oz, 3);
                    float keep = Mathf.Clamp01((wood - 0.4f) * 4f) * (d > 200f ? 0.5f : 1f);
                    if (rng.NextDouble() > keep) continue;
                    trees.Add(new Vector3(px, Height(ground, px, pz, ox, oz) - 0.3f, pz));
                    sizes.Add(R(rng, 3.2f, 4.8f));
                }
            Trees.Forest(t, trees, sizes, rng);
        }

        // How far (x, z) is outside the ground rectangle; 0 or less on it.
        static float Outside(Rect g, float x, float z)
        {
            float dx = Mathf.Max(g.xMin - x, x - g.xMax), dz = Mathf.Max(g.yMin - z, z - g.yMax);
            if (dx <= 0f && dz <= 0f) return Mathf.Max(dx, dz);
            return new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dz, 0f)).magnitude;
        }

        // Flat (just under the map's ground) for 30 m past its edge, then hills 25-80 m high, higher further out.
        static float Height(Rect g, float x, float z, float ox, float oz)
        {
            float d = Outside(g, x, z);
            if (d <= 0f) return -0.05f;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 170f, d));
            float n = Grime.Fbm(x * 0.0055f + ox, z * 0.0055f + oz, 4);
            float ridge = 1f - Mathf.Abs(Grime.Fbm(x * 0.011f + oz, z * 0.011f + ox, 2) * 2f - 1f);
            float h = (18f + 62f * n + 14f * ridge) * (1f + 0.7f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(160f, 450f, d)));
            return -0.05f + rise * h;
        }

        static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
}
