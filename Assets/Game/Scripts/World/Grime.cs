using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlickCity
{
    /// <summary>
    /// Wear on the ground, the way a real street is never clean: oil drips down the middle of the lanes, cracks,
    /// tyre marks before the stop lines, patched asphalt, chewing gum by the benches, black scuffs where people skate,
    /// dried puddles, dirt in the gutters and leaves under the trees. Each is a flat card lying just above the
    /// surface, cut out of a texture drawn here in code (4 × 5 cells), and drawn by FlickCity/Decal: its own colour,
    /// lit like the ground and blended over it, so dark marks show on light concrete and dust and sand on dark asphalt.
    /// A <see cref="Batch"/> collects a block's cards into one mesh.
    /// </summary>
    public static class Grime
    {
        public enum Kind
        {
            Oil, OilDrips, OilFaint, Crack, CrackLong, CrackWeb, Skid, SkidCurve,
            Gum, Patch, Scuff, ScuffLine, Puddle, Dirt, DirtStreak, Leaves,
            // lighter than what they're on: for asphalt
            Dust, Sand, DustRing, WornTrack,
            // the soft dark under a parked car, where the sky's light can't reach
            CarShadow,
        }

        public static readonly Kind[] Oils = { Kind.Oil, Kind.OilDrips, Kind.OilFaint };
        public static readonly Kind[] Cracks = { Kind.Crack, Kind.CrackLong, Kind.CrackWeb };
        public static readonly Kind[] Skids = { Kind.Skid, Kind.SkidCurve };
        public static readonly Kind[] Scuffs = { Kind.Scuff, Kind.ScuffLine };
        /// <summary>Darker grime, for concrete and paving.</summary>
        public static readonly Kind[] Dirts = { Kind.Dirt, Kind.DirtStreak, Kind.Puddle };
        /// <summary>Lighter dust and sand, for asphalt.</summary>
        public static readonly Kind[] Dusts = { Kind.Dust, Kind.Sand, Kind.DustRing };

        const int Cell = 128, Cells = 4, Rows = 6, SizeX = Cell * Cells, SizeY = Cell * Rows;
        const float Lift = 0.006f;   // how far above the surface a card lies

        static Texture2D atlas;
        static Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            atlas = null;
            material = null;
        }

        public static Material Material()
        {
            if (material != null) return material;
            var template = Resources.Load<Material>("FlickCity_Decal");
            Shader sh = Shader.Find("FlickCity/Decal");
            if (template == null && sh == null) return null;
            material = template != null ? new Material(template) : new Material(sh);
            material.name = "Wear";
            material.SetTexture("_BaseMap", Atlas());
            return material;
        }

        // ------------------------------------------------------------------ the cards

        /// <summary>Wear cards for one block (or street), in the space of the transform they're flushed under.</summary>
        public class Batch
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color> col = new List<Color>();
            readonly List<int> tri = new List<int>();

            public bool Empty => v.Count == 0;

            public void Clear()
            {
                v.Clear(); uv.Clear(); col.Clear(); tri.Clear();
            }

            /// <summary>A card centred on <paramref name="centre"/> (on the surface), sizeX across and sizeZ along yaw.</summary>
            public void Add(Vector3 centre, float yaw, float sizeX, float sizeZ, Kind kind, float strength = 1f, float shade = 1f)
            {
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 x = q * Vector3.right * (sizeX * 0.5f), z = q * Vector3.forward * (sizeZ * 0.5f);
                Add(centre - x - z, centre + x - z, centre + x + z, centre - x + z, kind, strength, shade);
            }

            /// <summary>A card given by its corners on the surface (-x-z, +x-z, +x+z, -x+z), for ground that slopes.</summary>
            public void Add(Vector3 c00, Vector3 c10, Vector3 c11, Vector3 c01, Kind kind, float strength = 1f, float shade = 1f)
            {
                Vector3 up = Vector3.up * Lift;
                int k = (int)kind, cx = k % Cells, cy = k / Cells;
                float u0 = (cx * Cell + 1f) / SizeX, u1 = ((cx + 1) * Cell - 1f) / SizeX;
                float v0 = (cy * Cell + 1f) / SizeY, v1 = ((cy + 1) * Cell - 1f) / SizeY;
                int s = v.Count;
                v.Add(c00 + up); v.Add(c10 + up); v.Add(c11 + up); v.Add(c01 + up);
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u1, v0)); uv.Add(new Vector2(u1, v1)); uv.Add(new Vector2(u0, v1));
                var tint = new Color(shade, shade, shade, Mathf.Clamp01(strength));
                col.Add(tint); col.Add(tint); col.Add(tint); col.Add(tint);
                tri.Add(s); tri.Add(s + 2); tri.Add(s + 1);
                tri.Add(s); tri.Add(s + 3); tri.Add(s + 2);
            }

            /// <summary>
            /// <paramref name="count"/> cards of the given kinds, anywhere in the box from min to max (at min's
            /// height), turned any way, sized between the two sizes, unless <paramref name="keepOut"/> says no.
            /// </summary>
            public void Scatter(System.Random rng, Vector3 min, Vector3 max, int count, Kind[] kinds, float sizeMin, float sizeMax,
                float strengthMin = 0.6f, float strengthMax = 1f, System.Func<Vector3, bool> keepOut = null)
            {
                for (int i = 0, tries = 0; i < count && tries < count * 6; tries++)
                {
                    var p = new Vector3(R(rng, min.x, max.x), min.y, R(rng, min.z, max.z));
                    if (keepOut != null && keepOut(p)) continue;
                    float size = R(rng, sizeMin, sizeMax);
                    float aspect = R(rng, 0.8f, 1.25f);
                    Add(p, R(rng, 0f, 360f), size * aspect, size / aspect, kinds[rng.Next(kinds.Length)],
                        R(rng, strengthMin, strengthMax), R(rng, 0.92f, 1f));
                    i++;
                }
            }

            public void Flush(Transform parent, string name = "Wear")
            {
                if (v.Count == 0) return;
                Material m = Material();
                if (m == null) { Clear(); return; }
                var mesh = new Mesh { name = name };
                if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.SetColors(col);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                Clear();
            }
        }

        // ------------------------------------------------------------------ the texture

        // Each cell is drawn as a colour (rgb) and coverage (a). The see-through part keeps the cell's own colour, so
        // mipmaps fade a stain out instead of greying its edge.
        static Texture2D Atlas()
        {
            if (atlas != null) return atlas;
            var px = new Color[SizeX * SizeY];
            var rng = new System.Random(4242);
            for (int k = 0; k < Cells * Rows; k++)
            {
                var c = new Canvas((Kind)k);
                Draw(c, (Kind)k, rng);
                int ox = (k % Cells) * Cell, oy = (k / Cells) * Cell;
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                    {
                        int i = y * Cell + x;
                        // nothing in the outer pixels, so neighbouring cells never bleed into each other
                        float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(x, Cell - 1 - x), Mathf.Min(y, Cell - 1 - y)) / 3f);
                        Color col = c.Rgb[i];
                        col.a = Mathf.Clamp01(c.A[i]) * edge;
                        px[(oy + y) * SizeX + ox + x] = col;
                    }
            }
            atlas = new Texture2D(SizeX, SizeY, TextureFormat.RGBA32, true, false)
            {
                name = "Wear atlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            atlas.SetPixels(px);
            atlas.Apply(true, true);
            return atlas;
        }

        class Canvas
        {
            public readonly float[] A = new float[Cell * Cell];
            public readonly Color[] Rgb = new Color[Cell * Cell];
            public Color Base;

            public Canvas(Kind k)
            {
                Base = BaseColour(k);
                for (int i = 0; i < Rgb.Length; i++) Rgb[i] = Base;
            }

            /// <summary>Lays colour c over the pixel with coverage a (the stronger mark wins its colour).</summary>
            public void Put(int x, int y, float a, Color c)
            {
                if (x < 0 || y < 0 || x >= Cell || y >= Cell || a <= 0f) return;
                int i = y * Cell + x;
                float old = A[i], sum = old + a * (1f - old);
                if (sum <= 0f) return;
                Rgb[i] = Color.Lerp(Rgb[i], c, a / sum);
                A[i] = sum;
            }

            /// <summary>A soft round dab: full in the middle out to r, fading to nothing at r + soft.</summary>
            public void Dab(float cx, float cy, float r, float soft, float a, Color c)
            {
                int e = Mathf.CeilToInt(r + soft + 1f);
                for (int y = -e; y <= e; y++)
                    for (int x = -e; x <= e; x++)
                    {
                        int px = Mathf.RoundToInt(cx) + x, py = Mathf.RoundToInt(cy) + y;
                        float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                        float k = d <= r ? 1f : 1f - (d - r) / Mathf.Max(soft, 0.01f);
                        if (k > 0f) Put(px, py, a * k, c);
                    }
            }
        }

        static Color BaseColour(Kind k)
        {
            switch (k)
            {
                // the colours are what they are, whatever they lie on (sRGB)
                case Kind.Oil: case Kind.OilDrips: case Kind.OilFaint: return new Color(0.1f, 0.095f, 0.09f);
                case Kind.Crack: case Kind.CrackLong: case Kind.CrackWeb: return new Color(0.07f, 0.07f, 0.07f);
                case Kind.Skid: case Kind.SkidCurve: return new Color(0.055f, 0.055f, 0.06f);
                case Kind.Gum: return new Color(0.16f, 0.16f, 0.15f);
                case Kind.Patch: return new Color(0.3f, 0.3f, 0.3f);
                case Kind.Scuff: case Kind.ScuffLine: return new Color(0.08f, 0.08f, 0.08f);
                case Kind.Puddle: return new Color(0.42f, 0.41f, 0.38f);
                case Kind.Dirt: case Kind.DirtStreak: return new Color(0.36f, 0.32f, 0.26f);
                case Kind.Dust: return new Color(0.4f, 0.38f, 0.34f);
                case Kind.Sand: return new Color(0.52f, 0.48f, 0.4f);
                case Kind.DustRing: return new Color(0.38f, 0.37f, 0.34f);
                case Kind.WornTrack: return new Color(0.34f, 0.34f, 0.335f);
                case Kind.CarShadow: return new Color(0.02f, 0.02f, 0.022f);
                default: return new Color(0.4f, 0.29f, 0.15f);
            }
        }

        static void Draw(Canvas c, Kind k, System.Random rng)
        {
            float mid = Cell * 0.5f;
            int seed = rng.Next(10000);
            switch (k)
            {
                case Kind.Oil:
                case Kind.OilFaint:
                {
                    // a puddle-shaped stain, darkest where it pooled, with a darker rim where it dried
                    float strength = k == Kind.Oil ? 0.85f : 0.45f, radius = k == Kind.Oil ? 38f : 52f;
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            float dx = x - mid, dy = y - mid;
                            float ang = Mathf.Atan2(dy, dx);
                            float rr = radius * (0.75f + 0.45f * Fbm(Mathf.Cos(ang) * 1.6f + seed, Mathf.Sin(ang) * 1.6f, 3));
                            float d = Mathf.Sqrt(dx * dx + dy * dy) / rr;
                            if (d >= 1.1f) continue;
                            float body = Mathf.Clamp01((1.05f - d) * 4f) * (0.55f + 0.45f * Fbm(x * 0.07f + seed, y * 0.07f, 3));
                            float rim = Mathf.Exp(-Mathf.Pow((d - 0.95f) * 9f, 2f)) * 0.35f;
                            c.Put(x, y, (body * (1f - 0.35f * d) + rim) * strength, c.Base);
                        }
                    break;
                }
                case Kind.OilDrips:
                {
                    // drips down a lane: a line of small spots, some run together
                    for (int i = 0; i < 18; i++)
                    {
                        float t = i / 17f;
                        float cy = 10f + t * (Cell - 20f) + R(rng, -3f, 3f);
                        float cx = mid + Mathf.Sin(t * 5f + seed) * 6f + R(rng, -5f, 5f);
                        c.Dab(cx, cy, R(rng, 1.5f, 4.5f), R(rng, 2f, 5f), R(rng, 0.35f, 0.7f), c.Base);
                    }
                    break;
                }
                case Kind.Crack:
                case Kind.CrackLong:
                case Kind.CrackWeb:
                {
                    int main = k == Kind.CrackWeb ? 4 : 1;
                    for (int m = 0; m < main; m++)
                    {
                        Vector2 p, dir;
                        if (k == Kind.CrackWeb)
                        {
                            p = new Vector2(mid, mid) + new Vector2(R(rng, -6f, 6f), R(rng, -6f, 6f));
                            float a = (m + R(rng, -0.3f, 0.3f)) / main * Mathf.PI * 2f;
                            dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        }
                        else
                        {
                            p = new Vector2(R(rng, 20f, Cell - 20f), 6f);
                            dir = new Vector2(R(rng, -0.3f, 0.3f), 1f).normalized;
                        }
                        Crack(c, rng, p, dir, k == Kind.CrackLong ? 125f : k == Kind.CrackWeb ? 55f : 95f, 1.8f, 2);
                    }
                    break;
                }
                case Kind.Skid:
                case Kind.SkidCurve:
                {
                    // two tyre marks side by side, darkest where the car stopped, fading where it started braking
                    float bend = k == Kind.SkidCurve ? 22f : 3f;
                    for (int side = -1; side <= 1; side += 2)
                        for (int y = 4; y < Cell - 4; y++)
                        {
                            float t = (y - 4f) / (Cell - 8f);
                            float cx = mid + side * 30f + bend * t * t + Mathf.Sin(t * 9f + side) * 1.2f;
                            float a = Mathf.SmoothStep(0f, 1f, t * 1.6f) * Mathf.Clamp01((1f - t) * 8f);
                            for (int x = -9; x <= 9; x++)
                            {
                                float across = 1f - Mathf.Abs(x) / 9f;
                                float streak = 0.6f + 0.4f * Noise((cx + x) * 0.6f + seed, y * 0.05f);
                                c.Put(Mathf.RoundToInt(cx + x), y, a * Mathf.Clamp01(across * 2.2f) * streak * 0.85f, c.Base);
                            }
                        }
                    break;
                }
                case Kind.Gum:
                {
                    // flattened gum: small dark dots, more of them toward the middle
                    for (int i = 0; i < 70; i++)
                    {
                        float r = Mathf.Sqrt((float)rng.NextDouble()) * 58f, a = R(rng, 0f, Mathf.PI * 2f);
                        float shade = R(rng, 0.75f, 1.15f);
                        c.Dab(mid + Mathf.Cos(a) * r, mid + Mathf.Sin(a) * r, R(rng, 0.6f, 2.2f), 1f, R(rng, 0.6f, 0.95f), c.Base * shade);
                    }
                    break;
                }
                case Kind.Patch:
                {
                    // an old patch cut square, faded lighter than the road, with a tar seam round it
                    float hx = R(rng, 40f, 52f), hy = R(rng, 34f, 50f);
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            float wob = (Fbm(x * 0.05f + seed, y * 0.05f, 2) - 0.5f) * 6f;
                            float ex = hx + wob - Mathf.Abs(x - mid), ey = hy + wob - Mathf.Abs(y - mid);
                            float inside = Mathf.Min(ex, ey);
                            if (inside < -2.5f) continue;
                            if (inside < 2.5f) c.Put(x, y, (1f - Mathf.Abs(inside) / 2.5f) * 0.85f, new Color(0.06f, 0.06f, 0.065f));
                            else c.Put(x, y, 0.75f * (0.8f + 0.2f * Fbm(x * 0.12f, y * 0.12f + seed, 2)), c.Base);
                        }
                    break;
                }
                case Kind.Scuff:
                case Kind.ScuffLine:
                {
                    // black marks from boards and wheels: short thin arcs, mostly one way
                    int n = k == Kind.Scuff ? 44 : 28;
                    float spread = k == Kind.Scuff ? 46f : 14f;
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = new Vector2(mid + R(rng, -spread, spread), R(rng, 14f, Cell - 14f));
                        float ang = R(rng, -0.35f, 0.35f) + (rng.NextDouble() < 0.2 ? Mathf.PI * 0.5f : 0f);
                        float len = R(rng, 12f, k == Kind.Scuff ? 40f : 60f), curve = R(rng, -0.012f, 0.012f), w = R(rng, 1.2f, 2.6f);
                        float a = R(rng, 0.55f, 0.9f);
                        for (float s = -len * 0.5f; s < len * 0.5f; s += 0.5f)
                        {
                            float th = ang + curve * s;
                            float fade = 1f - Mathf.Abs(s) / (len * 0.5f);
                            c.Dab(p.x + Mathf.Sin(th) * s, p.y + Mathf.Cos(th) * s, w * 0.5f, 0.8f, a * Mathf.Clamp01(fade * 3f), c.Base);
                        }
                    }
                    break;
                }
                case Kind.Puddle:
                {
                    // where a puddle dried: a faint fill and a darker tide mark
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            float d = Mathf.Sqrt((x - mid) * (x - mid) * 0.8f + (y - mid) * (y - mid) * 1.3f);
                            float rr = 48f * (0.7f + 0.5f * Fbm(x * 0.03f + seed, y * 0.03f, 3));
                            float f = d / rr;
                            if (f > 1.1f) continue;
                            float fill = Mathf.Clamp01((1f - f) * 5f) * 0.4f;
                            float rim = Mathf.Exp(-Mathf.Pow((f - 0.97f) * 14f, 2f)) * 0.55f;
                            c.Put(x, y, fill, c.Base);
                            c.Put(x, y, rim, c.Base * 0.82f);
                        }
                    break;
                }
                case Kind.Dirt:
                case Kind.DirtStreak:
                {
                    float sx = k == Kind.Dirt ? 0.045f : 0.09f, sy = k == Kind.Dirt ? 0.045f : 0.012f;
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            float d = Mathf.Sqrt((x - mid) * (x - mid) + (y - mid) * (y - mid)) / (mid - 4f);
                            float fall = Mathf.Clamp01(1f - d * d);
                            float n = Fbm(x * sx + seed, y * sy, 4);
                            float a = Mathf.Clamp01((n - 0.3f) * 2.2f) * fall * 0.8f;
                            c.Put(x, y, a, c.Base * (0.92f + 0.16f * n));
                        }
                    break;
                }
                case Kind.Dust:
                case Kind.Sand:
                {
                    // dust (a soft blotch) and sand washed into the gutter (a streak along it)
                    bool sand = k == Kind.Sand;
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            float dx = (x - mid) / (mid - 4f), dy = (y - mid) / (mid - 4f);
                            float fall = sand ? Mathf.Clamp01(1f - dx * dx * 1.2f) * Mathf.Clamp01((1f - dy * dy) * 3f)
                                : Mathf.Clamp01(1f - dx * dx - dy * dy);
                            float n = Fbm(x * (sand ? 0.11f : 0.05f) + seed, y * (sand ? 0.02f : 0.05f), 4);
                            float a = Mathf.Clamp01((n - (sand ? 0.27f : 0.3f)) * 2.4f) * fall * (sand ? 0.95f : 0.85f);
                            c.Put(x, y, a, c.Base * (0.94f + 0.12f * n));
                        }
                    break;
                }
                case Kind.DustRing:
                {
                    // a dried puddle on asphalt: the dust it left, thickest in a tide mark at the edge
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            float d = Mathf.Sqrt((x - mid) * (x - mid) * 0.8f + (y - mid) * (y - mid) * 1.3f);
                            float rr = 48f * (0.7f + 0.5f * Fbm(x * 0.03f + seed, y * 0.03f, 3));
                            float f = d / rr;
                            if (f > 1.1f) continue;
                            c.Put(x, y, Mathf.Clamp01((1f - f) * 5f) * 0.45f * (0.7f + 0.3f * Fbm(x * 0.1f, y * 0.1f + seed, 2)), c.Base);
                            c.Put(x, y, Mathf.Exp(-Mathf.Pow((f - 0.96f) * 12f, 2f)) * 0.6f, c.Base * 1.08f);
                        }
                    break;
                }
                case Kind.WornTrack:
                {
                    // where the tyres run: a smoother, paler band along the lane, uneven along its length
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            float across = 1f - Mathf.Abs(x - mid) / (mid - 6f);
                            float ends = Mathf.Clamp01(Mathf.Min(y, Cell - 1 - y) / 24f);
                            float n = Fbm(x * 0.08f + seed, y * 0.025f, 3);
                            c.Put(x, y, Mathf.Clamp01(across * 1.6f) * ends * (0.5f + 0.5f * n), c.Base);
                        }
                    break;
                }
                case Kind.CarShadow:
                {
                    // a rounded rectangle, darkest in the middle and soft all round
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            float nx = Mathf.Abs(x - mid) / (mid - 4f), ny = Mathf.Abs(y - mid) / (mid - 4f);
                            float d = Mathf.Pow(Mathf.Pow(nx, 4f) + Mathf.Pow(ny, 4f), 0.25f);
                            c.Put(x, y, (1f - Mathf.SmoothStep(0.45f, 1f, d)) * 0.92f, c.Base);
                        }
                    break;
                }
                default:
                {
                    // fallen leaves, brown and a few still yellow-green
                    for (int i = 0; i < 46; i++)
                    {
                        float cx = R(rng, 12f, Cell - 12f), cy = R(rng, 12f, Cell - 12f);
                        float len = R(rng, 5f, 9f), wid = len * R(rng, 0.45f, 0.6f), rot = R(rng, 0f, Mathf.PI);
                        Color col = rng.NextDouble() < 0.25 ? new Color(0.52f, 0.47f, 0.2f)
                            : Color.Lerp(new Color(0.34f, 0.23f, 0.12f), new Color(0.48f, 0.33f, 0.16f), (float)rng.NextDouble());
                        float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
                        int e = Mathf.CeilToInt(len);
                        for (int y = -e; y <= e; y++)
                            for (int x = -e; x <= e; x++)
                            {
                                float u = (x * cs + y * sn) / len, v = (-x * sn + y * cs) / wid;
                                if (u * u + v * v > 1f) continue;
                                c.Put(Mathf.RoundToInt(cx + x), Mathf.RoundToInt(cy + y), 0.9f, col * (Mathf.Abs(v) < 0.12f ? 0.85f : 1f));
                            }
                    }
                    break;
                }
            }
        }

        static readonly Color Dusty = new Color(0.4f, 0.39f, 0.36f);

        // A crack: a jagged line that wanders and splits, a dark core with dust caught either side.
        static void Crack(Canvas c, System.Random rng, Vector2 p, Vector2 dir, float length, float width, int depth)
        {
            float walked = 0f;
            while (walked < length && p.x > 3f && p.y > 3f && p.x < Cell - 3f && p.y < Cell - 3f)
            {
                float turn = R(rng, -0.5f, 0.5f);
                dir = (Quaternion.Euler(0f, 0f, turn * 40f) * dir).normalized;
                float step = R(rng, 2f, 5f);
                for (float s = 0f; s < step; s += 0.5f)
                {
                    Vector2 q = p + dir * s;
                    c.Dab(q.x, q.y, width * 0.5f + 1.2f, 3f, 0.45f, Dusty);    // dust along it
                    c.Dab(q.x, q.y, width * 0.5f, 0.7f, 0.95f, c.Base);       // the crack itself
                }
                p += dir * step;
                walked += step;
                if (depth > 0 && rng.NextDouble() < 0.06)
                {
                    float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                    Vector2 branch = (Quaternion.Euler(0f, 0f, side * R(rng, 30f, 70f)) * dir).normalized;
                    Crack(c, rng, p, branch, length * R(rng, 0.2f, 0.4f), width * 0.7f, depth - 1);
                }
            }
        }

        // ------------------------------------------------------------------ noise

        static float Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static float Noise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx);
            float b = Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx);
            return Mathf.Lerp(a, b, fy);
        }

        internal static float Fbm(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise(x, y) * amp;
                norm += amp;
                x *= 2.03f; y *= 2.03f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
}
