using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Shared materials (one per colour) so the whole city batches into a few draw calls.
    /// Each colour is also a kind of surface (concrete, asphalt, brick ...), which gives it a
    /// detail texture made in code at startup and drawn in world space by the FlickCity/World shader.
    /// Colours that aren't city surfaces (the skater, cars) stay plain.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Asphalt = new Color(0.20f, 0.21f, 0.22f);
        public static readonly Color YellowLine = new Color(0.86f, 0.76f, 0.32f);
        public static readonly Color WhiteLine = new Color(0.88f, 0.88f, 0.85f);
        public static readonly Color Sidewalk = new Color(0.60f, 0.59f, 0.56f);
        public static readonly Color CurbEdge = new Color(0.52f, 0.51f, 0.49f);
        public static readonly Color Concrete = new Color(0.64f, 0.63f, 0.60f);
        public static readonly Color ParkConcrete = new Color(0.69f, 0.68f, 0.65f);
        public static readonly Color Ramp = new Color(0.60f, 0.58f, 0.55f);
        public static readonly Color RampDeck = new Color(0.45f, 0.44f, 0.42f);
        public static readonly Color Metal = new Color(0.72f, 0.74f, 0.77f);
        public static readonly Color DarkMetal = new Color(0.26f, 0.28f, 0.31f);
        public static readonly Color Granite = new Color(0.47f, 0.47f, 0.50f);
        public static readonly Color LightGranite = new Color(0.62f, 0.61f, 0.62f);
        public static readonly Color Brick = new Color(0.58f, 0.32f, 0.26f);
        public static readonly Color Grass = new Color(0.33f, 0.52f, 0.25f);
        public static readonly Color Leaves = new Color(0.24f, 0.44f, 0.21f);
        public static readonly Color LeavesLight = new Color(0.30f, 0.50f, 0.22f);
        public static readonly Color Trunk = new Color(0.36f, 0.26f, 0.18f);
        public static readonly Color Window = new Color(0.20f, 0.28f, 0.36f);
        public static readonly Color Roof = new Color(0.33f, 0.30f, 0.29f);
        public static readonly Color Wood = new Color(0.55f, 0.40f, 0.26f);
        public static readonly Color Water = new Color(0.27f, 0.47f, 0.62f);
        public static readonly Color Lamp = new Color(1.00f, 0.93f, 0.70f);
        public static readonly Color WarehouseWall = new Color(0.45f, 0.48f, 0.50f);
        // the real-world spots
        public static readonly Color BrickPaving = new Color(0.56f, 0.31f, 0.24f);
        public static readonly Color Marble = new Color(0.86f, 0.86f, 0.84f);
        public static readonly Color JerusalemStone = new Color(0.83f, 0.75f, 0.61f);
        public static readonly Color MuseumWhite = new Color(0.90f, 0.90f, 0.88f);
        public static readonly Color PalmLeaves = new Color(0.30f, 0.46f, 0.20f);

        public static readonly Color[] Buildings =
        {
            new Color(0.78f, 0.70f, 0.58f), new Color(0.62f, 0.68f, 0.74f), new Color(0.84f, 0.81f, 0.74f),
            new Color(0.66f, 0.56f, 0.53f), new Color(0.56f, 0.64f, 0.58f), new Color(0.74f, 0.62f, 0.48f),
            new Color(0.52f, 0.54f, 0.60f), new Color(0.80f, 0.75f, 0.68f),
        };

        public static readonly Color[] Houses =
        {
            new Color(0.86f, 0.80f, 0.66f), new Color(0.70f, 0.78f, 0.82f), new Color(0.88f, 0.72f, 0.62f),
            new Color(0.74f, 0.82f, 0.68f), new Color(0.90f, 0.88f, 0.84f),
        };

        public static readonly Color[] Cars =
        {
            new Color(0.70f, 0.12f, 0.12f), new Color(0.15f, 0.30f, 0.60f), new Color(0.85f, 0.85f, 0.85f),
            new Color(0.12f, 0.12f, 0.13f), new Color(0.85f, 0.65f, 0.15f),
        };

        enum Pattern { Concrete, Slabs, Asphalt, Granite, Brick, Planks, Brushed, Grass, Leaves, Windows, Plaster }

        struct Surface
        {
            public Pattern Pattern;
            public float Scale;           // texture tiles per metre
            public float Tone, Macro, GlossVar, Joints, Grime, Metallic;
        }

        static readonly Dictionary<int, Surface> surfaces = new Dictionary<int, Surface>();
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();
        static readonly Dictionary<Pattern, Texture2D> textures = new Dictionary<Pattern, Texture2D>();
        static readonly Dictionary<Pattern, Texture2D> bumps = new Dictionary<Pattern, Texture2D>();
        static Material template;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int GlossId = Shader.PropertyToID("_Glossiness");
        static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        static readonly int DetailTexId = Shader.PropertyToID("_DetailTex");
        static readonly int DetailScaleId = Shader.PropertyToID("_DetailScale");
        static readonly int DetailStrengthId = Shader.PropertyToID("_DetailStrength");
        static readonly int MacroId = Shader.PropertyToID("_MacroStrength");
        static readonly int GlossVarId = Shader.PropertyToID("_GlossVariation");
        static readonly int JointId = Shader.PropertyToID("_JointStrength");
        static readonly int GrimeId = Shader.PropertyToID("_Grime");
        static readonly int BumpTexId = Shader.PropertyToID("_DetailBump");
        static readonly int BumpId = Shader.PropertyToID("_Bump");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cache.Clear();
            textures.Clear();
            bumps.Clear();
            surfaces.Clear();
            template = null;
        }

        static void Define(Color c, Pattern p, float scale, float tone, float macro = 0f, float glossVar = 0f,
            float joints = 0f, float grime = 0f, float metallic = 0f)
        {
            surfaces[Key(c)] = new Surface
            {
                Pattern = p, Scale = scale, Tone = tone, Macro = macro, GlossVar = glossVar, Joints = joints,
                Grime = grime, Metallic = metallic,
            };
        }

        static int Key(Color32 c) => (c.r << 16) | (c.g << 8) | c.b;

        static void DefineSurfaces()
        {
            if (surfaces.Count > 0) return;
            Define(Asphalt, Pattern.Asphalt, 0.4f, 0.5f, 0.35f, 0.5f);
            Define(YellowLine, Pattern.Concrete, 0.5f, 0.25f, 0.3f);
            Define(WhiteLine, Pattern.Concrete, 0.5f, 0.25f, 0.3f);
            Define(Sidewalk, Pattern.Slabs, 1f / 1.5f, 0.3f, 0.25f, 0.5f, 0.45f);
            Define(CurbEdge, Pattern.Concrete, 0.5f, 0.35f, 0.25f, 0.5f);
            Define(Concrete, Pattern.Concrete, 0.5f, 0.3f, 0.15f, 0.6f, 0f, 0.4f);
            Define(ParkConcrete, Pattern.Concrete, 0.5f, 0.22f, 0.12f, 0.6f);
            Define(Ramp, Pattern.Concrete, 0.5f, 0.25f, 0.12f, 0.6f);
            Define(RampDeck, Pattern.Concrete, 0.5f, 0.35f, 0.25f, 0.5f);
            Define(Granite, Pattern.Granite, 1f / 1.2f, 0.45f, 0.1f, 0.3f, 0.35f, 0.3f);
            Define(LightGranite, Pattern.Granite, 1f / 1.2f, 0.45f, 0.1f, 0.3f, 0.35f, 0.3f);
            Define(Brick, Pattern.Brick, 1f / 0.9f, 0.8f, 0.2f, 0.3f, 0f, 0.6f);
            Define(Grass, Pattern.Grass, 0.5f, 0.7f, 0.4f, 0.2f);
            Define(Leaves, Pattern.Leaves, 1f, 0.6f, 0f, 0.3f);
            Define(LeavesLight, Pattern.Leaves, 1f, 0.6f, 0f, 0.3f);
            Define(Trunk, Pattern.Planks, 2f, 0.5f);
            Define(Wood, Pattern.Planks, 1f / 0.6f, 0.6f, 0.1f, 0.4f, 0.6f);
            Define(Metal, Pattern.Brushed, 1f, 0.25f, 0f, 0.4f, 0f, 0f, 0.8f);
            Define(DarkMetal, Pattern.Brushed, 1f, 0.25f, 0f, 0.4f, 0f, 0f, 0.6f);
            Define(Window, Pattern.Windows, 1f / 6.4f, 0.75f, 0f, 0.6f);
            Define(Roof, Pattern.Concrete, 0.5f, 0.4f, 0.3f, 0.3f);
            Define(WarehouseWall, Pattern.Plaster, 0.5f, 0.3f, 0.18f, 0.3f, 0f, 0.6f);
            Define(BrickPaving, Pattern.Brick, 1f / 0.6f, 0.7f, 0.2f, 0.3f, 0f, 0.2f);
            Define(Marble, Pattern.Granite, 1f / 1.5f, 0.25f, 0.08f, 0.5f, 0.3f);
            Define(JerusalemStone, Pattern.Slabs, 1f / 1.2f, 0.4f, 0.2f, 0.4f, 0.4f, 0.3f);
            Define(MuseumWhite, Pattern.Plaster, 0.5f, 0.15f, 0.1f, 0.2f, 0f, 0.3f);
            Define(PalmLeaves, Pattern.Leaves, 1f, 0.6f, 0f, 0.3f);
            foreach (Color c in Buildings) Define(c, Pattern.Plaster, 0.5f, 0.25f, 0.16f, 0.3f, 0f, 0.5f);
            foreach (Color c in Houses) Define(c, Pattern.Plaster, 0.5f, 0.25f, 0.16f, 0.3f, 0f, 0.4f);
        }

        public static Material Get(Color color, float gloss = 0.1f, float metallic = 0f) => Make(color, gloss, metallic, false);

        /// <summary>A material that never gets a city surface's detail, for things that move (the board's metal parts).</summary>
        public static Material Plain(Color color, float gloss = 0.1f, float metallic = 0f) => Make(color, gloss, metallic, true);

        static Material Make(Color color, float gloss, float metallic, bool plain)
        {
            Color32 c = color;
            long key = ((long)c.r << 32) | ((long)c.g << 24) | ((long)c.b << 16)
                       | ((long)Mathf.RoundToInt(gloss * 100f) << 8) | (long)Mathf.RoundToInt(metallic * 100f)
                       | (plain ? 1L << 40 : 0L);
            if (cache.TryGetValue(key, out Material m) && m != null) return m;

            DefineSurfaces();
            m = new Material(Template()) { name = "Colour " + ColorUtility.ToHtmlStringRGB(color) };
            m.SetColor(ColorId, color);
            m.SetFloat(GlossId, gloss);
            if (!plain && surfaces.TryGetValue(Key(c), out Surface s) && m.HasProperty(DetailTexId))
            {
                m.SetFloat(MetallicId, Mathf.Max(metallic, s.Metallic));
                m.SetTexture(DetailTexId, Texture(s.Pattern));
                m.SetFloat(DetailScaleId, s.Scale);
                m.SetFloat(DetailStrengthId, s.Tone);
                m.SetFloat(MacroId, s.Macro);
                m.SetFloat(GlossVarId, s.GlossVar);
                m.SetFloat(JointId, s.Joints);
                m.SetFloat(GrimeId, s.Grime);
                m.SetTexture(BumpTexId, Bump(s.Pattern));
                m.SetFloat(BumpId, BumpStrength(s.Pattern));
            }
            else m.SetFloat(MetallicId, metallic);
            cache[key] = m;
            return m;
        }

        // The editor setup saves a FlickCity/World material in Resources so the
        // shader is always included in the Android build.
        static Material Template()
        {
            if (template != null) return template;
            template = Resources.Load<Material>("FlickCity_Base");
            Shader world = Shader.Find("FlickCity/World");
            if (template == null || (world != null && template.shader != world))
            {
                template = new Material(world != null ? world : Shader.Find("Universal Render Pipeline/Lit"));
            }
            return template;
        }

        // ------------------------------------------------------------------ detail textures

        const int Size = 256;

        static Texture2D Texture(Pattern p)
        {
            if (!textures.TryGetValue(p, out Texture2D t) || t == null) Make(p);
            return textures[p];
        }

        static Texture2D Bump(Pattern p)
        {
            if (!bumps.TryGetValue(p, out Texture2D t) || t == null) Make(p);
            return bumps[p];
        }

        // How much each surface's pattern stands out as a bump (the shader's _Bump).
        static float BumpStrength(Pattern p)
        {
            switch (p)
            {
                case Pattern.Brick: return 1f;
                case Pattern.Asphalt: return 0.8f;
                case Pattern.Planks:
                case Pattern.Grass:
                case Pattern.Leaves: return 0.7f;
                case Pattern.Concrete:
                case Pattern.Slabs: return 0.5f;
                case Pattern.Plaster:
                case Pattern.Windows: return 0.4f;
                case Pattern.Granite: return 0.25f;
                default: return 0.15f;
            }
        }

        // The detail texture, and its bump: the slope of a height made from the tone, with joints sunk in.
        static void Make(Pattern p)
        {
            var px = new Color32[Size * Size];
            var height = new float[Size * Size];
            int seed = 17 + (int)p * 101;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size, v = (y + 0.5f) / Size;
                    Vector4 d = Sample(p, u, v, x, y, seed);
                    px[y * Size + x] = new Color32(B(d.x), B(d.y), B(d.z), B(d.w));
                    height[y * Size + x] = d.x - d.w * 0.6f;
                }
            var bp = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int xl = (x + Size - 1) % Size, xr = (x + 1) % Size, yd = (y + Size - 1) % Size, yu = (y + 1) % Size;
                    float sx = (height[y * Size + xl] - height[y * Size + xr]) * 2f;
                    float sy = (height[yd * Size + x] - height[yu * Size + x]) * 2f;
                    bp[y * Size + x] = new Color32(B(0.5f + 0.5f * Mathf.Clamp(sx, -1f, 1f)), B(0.5f + 0.5f * Mathf.Clamp(sy, -1f, 1f)), 255, 255);
                }
            textures[p] = Upload("Detail " + p, px);
            bumps[p] = Upload("Bump " + p, bp);
        }

        static Texture2D Upload(string name, Color32[] px)
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static byte B(float f) => (byte)Mathf.Clamp(Mathf.RoundToInt(f * 255f), 0, 255);

        // R tone, G blotches, B gloss, A joints. Everything tiles.
        static Vector4 Sample(Pattern p, float u, float v, int x, int y, int seed)
        {
            float grain = Hash(x, y, seed) - 0.5f;          // per-pixel speckle
            float blotch = Fbm(u, v, 3, 3, 0.5f, seed + 7);
            switch (p)
            {
                case Pattern.Concrete:
                case Pattern.Slabs:
                {
                    float tone = 0.5f + (Fbm(u, v, 8, 5, 0.55f, seed) - 0.5f) * 0.9f + grain * 0.12f;
                    if (Hash(x, y, seed + 3) < 0.03f) tone -= 0.12f;   // little pits
                    float joint = p == Pattern.Slabs ? Edge(u, v, 1, 1, 2.2f / Size) : 0f;
                    return new Vector4(tone, blotch, 0.5f + (Fbm(u, v, 16, 3, 0.5f, seed + 1) - 0.5f), joint);
                }
                case Pattern.Asphalt:
                {
                    float tone = 0.5f + (Fbm(u, v, 32, 3, 0.5f, seed) - 0.5f) * 0.5f;
                    float stone = Hash(x, y, seed + 5);
                    if (stone < 0.1f) tone += 0.25f;        // pale aggregate
                    else if (stone < 0.2f) tone -= 0.15f;
                    tone += grain * 0.1f;
                    return new Vector4(tone, blotch, 0.5f - (stone < 0.1f ? 0.2f : 0f) + grain * 0.2f, 0f);
                }
                case Pattern.Granite:
                {
                    float tone = 0.5f + (Fbm(u, v, 24, 3, 0.6f, seed) - 0.5f) * 0.4f + grain * 0.5f;
                    return new Vector4(tone, blotch, 0.5f + grain * 0.3f, Edge(u, v, 1, 1, 1.6f / Size));
                }
                case Pattern.Brick:
                {
                    // 12 courses of 7.5 cm, 4 bricks of 22.5 cm, every other course offset
                    int row = Mathf.FloorToInt(v * 12f);
                    float bu = u * 4f + (row % 2 == 1 ? 0.5f : 0f);
                    int brick = Mathf.FloorToInt(bu) % 4;
                    float mortar = Mathf.Max(Edge(bu - Mathf.Floor(bu), 0.5f, 1, 0, 2.5f / 64f),
                        Edge(0.5f, v * 12f - row, 0, 1, 2.5f / (Size / 12f)));
                    float tone = 0.42f + Hash(brick, row, seed) * 0.22f + (Fbm(u, v, 16, 3, 0.5f, seed) - 0.5f) * 0.25f + grain * 0.08f;
                    tone = Mathf.Lerp(tone, 0.22f, mortar);
                    return new Vector4(tone, blotch, 0.5f - mortar * 0.4f, 0f);
                }
                case Pattern.Planks:
                {
                    // grain along u; four planks across v with gaps
                    float g = Fbm2(u, v, 2, 48, 4, seed);
                    float plank = Mathf.Floor(v * 4f);
                    float tone = 0.5f + (g - 0.5f) * 0.7f + (Hash((int)plank, 0, seed) - 0.5f) * 0.2f;
                    float gap = Edge(0.5f, v * 4f - plank, 0, 1, 2.5f / 64f);
                    return new Vector4(Mathf.Lerp(tone, 0.25f, gap), blotch, 0.5f + (g - 0.5f) * 0.5f, gap);
                }
                case Pattern.Brushed:
                {
                    float g = Fbm2(u, v, 1, 96, 3, seed);
                    return new Vector4(0.5f + (g - 0.5f) * 0.35f + grain * 0.05f, blotch, 0.5f + (g - 0.5f) * 0.6f, 0f);
                }
                case Pattern.Grass:
                {
                    float tone = 0.5f + (Fbm(u, v, 16, 4, 0.6f, seed) - 0.5f) * 1.0f + grain * 0.35f;
                    return new Vector4(tone, blotch, 0.5f + grain * 0.4f, 0f);
                }
                case Pattern.Leaves:
                {
                    float tone = 0.5f + (Fbm(u, v, 24, 3, 0.6f, seed) - 0.5f) * 1.1f + grain * 0.3f;
                    return new Vector4(tone, blotch, 0.5f + grain * 0.5f, 0f);
                }
                case Pattern.Windows:
                {
                    // four 1.6 m windows per tile, each a slightly different shade, with pale frames between
                    float wu = u * 4f;
                    int win = Mathf.FloorToInt(wu);
                    float f = wu - win;
                    float frame = Mathf.Clamp01((0.06f - Mathf.Min(f, 1f - f)) / 0.015f);   // crisp mullions
                    float tone = 0.5f + (Hash(win, 1, seed) - 0.5f) * 0.3f + (v - 0.5f) * 0.12f;
                    return new Vector4(Mathf.Lerp(tone, 0.95f, frame), blotch, Mathf.Lerp(0.6f, 0.1f, frame), 0f);
                }
                default: // plaster
                {
                    float tone = 0.5f + (Fbm(u, v, 12, 5, 0.5f, seed) - 0.5f) * 0.5f + grain * 0.06f;
                    return new Vector4(tone, blotch, 0.5f + grain * 0.2f, 0f);
                }
            }
        }

        // 1 on the cell's border lines (in u and/or v, both 0..1), fading out over `w` (same units).
        static float Edge(float u, float v, int inU, int inV, float w)
        {
            float du = inU > 0 ? Mathf.Min(u, 1f - u) : 1f;
            float dv = inV > 0 ? Mathf.Min(v, 1f - v) : 1f;
            return Mathf.Clamp01(1f - Mathf.Min(du, dv) / w);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144269504);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }

        // Value noise on a grid of cx × cy cells that wraps round, so the texture tiles.
        static float Noise(float u, float v, int cx, int cy, int seed)
        {
            float x = u * cx, y = v * cy;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = ((x0 % cx) + cx) % cx, xb = (xa + 1) % cx;
            int ya = ((y0 % cy) + cy) % cy, yb = (ya + 1) % cy;
            float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float u, float v, int cells, int octaves, float gain, int seed)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * Noise(u, v, cells, cells, seed + o * 31);
                norm += amp;
                amp *= gain;
                cells *= 2;
            }
            return sum / norm;
        }

        // Stretched noise for grain and brushed streaks.
        static float Fbm2(float u, float v, int cx, int cy, int octaves, int seed)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * Noise(u, v, cx, cy, seed + o * 31);
                norm += amp;
                amp *= 0.5f;
                cx *= 2;
                cy *= 2;
            }
            return sum / norm;
        }
    }
}
