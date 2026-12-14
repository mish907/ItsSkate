using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Shared materials (one per colour) so the whole city batches into a few draw calls.
    /// Each city colour is also a real surface: a photo-scanned material (ambientCG, CC0, in Resources/Surfaces)
    /// drawn in world space by the FlickCity/World shader at its real size, tinted toward the colour.
    /// Colours that aren't city surfaces (the skater, cars, paint, glass) stay plain.
    /// Building facades have their own materials (<see cref="Facade"/>), mapped by the facade meshes' UVs.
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
        // the hills round Flick City: a darker, rougher grass seen from far off; the bare earth of a tree pit
        public static readonly Color Hillside = new Color(0.25f, 0.36f, 0.18f);
        public static readonly Color Soil = new Color(0.22f, 0.17f, 0.12f);
        public static readonly Color Leaves = new Color(0.24f, 0.44f, 0.21f);
        public static readonly Color LeavesLight = new Color(0.30f, 0.50f, 0.22f);
        public static readonly Color Trunk = new Color(0.36f, 0.26f, 0.18f);
        public static readonly Color Window = new Color(0.20f, 0.28f, 0.36f);
        public static readonly Color Roof = new Color(0.33f, 0.30f, 0.29f);
        public static readonly Color RoofEdge = new Color(0.55f, 0.54f, 0.52f);
        public static readonly Color Wood = new Color(0.55f, 0.40f, 0.26f);
        // water: what's under it seen through it (dark), the sky's reflection does the rest (it's always glossy)
        public static readonly Color Water = new Color(0.10f, 0.22f, 0.27f);
        public static readonly Color Lamp = new Color(1.00f, 0.93f, 0.70f);
        public static readonly Color WarehouseWall = new Color(0.45f, 0.48f, 0.50f);
        // the real-world spots
        public static readonly Color BrickPaving = new Color(0.56f, 0.31f, 0.24f);
        public static readonly Color Marble = new Color(0.76f, 0.76f, 0.74f);
        public static readonly Color JerusalemStone = new Color(0.83f, 0.75f, 0.61f);
        public static readonly Color MuseumWhite = new Color(0.84f, 0.84f, 0.82f);
        public static readonly Color PalmLeaves = new Color(0.30f, 0.46f, 0.20f);
        public static readonly Color ParisStone = new Color(0.85f, 0.79f, 0.67f);    // Paris's pale limestone
        public static readonly Color MosaicWhite = new Color(0.86f, 0.85f, 0.81f);   // Rio's Portuguese stone mosaic
        public static readonly Color MosaicBlack = new Color(0.13f, 0.13f, 0.14f);
        public static readonly Color Sand = new Color(0.84f, 0.76f, 0.58f);
        public static readonly Color PoolTile = new Color(0.16f, 0.42f, 0.66f);      // the band of tile under a pool's coping
        public static readonly Color PoolCoping = new Color(0.80f, 0.79f, 0.75f);    // a pool's rounded concrete coping
        public static readonly Color PoolBlue = new Color(0.22f, 0.40f, 0.68f);      // a bowl painted pool blue (Marseille)
        public static readonly Color PoolPaint = new Color(0.45f, 0.70f, 0.86f);     // a pool's pale blue paint (Bondi)
        // plain: bronze statues, beach kiosks, the bike path, the TV tower's balls
        public static readonly Color Bronze = new Color(0.30f, 0.25f, 0.17f);
        public static readonly Color KioskGreen = new Color(0.16f, 0.42f, 0.30f);
        public static readonly Color BikeRed = new Color(0.62f, 0.22f, 0.18f);
        public static readonly Color PearlPink = new Color(0.78f, 0.36f, 0.48f);
        // street details (plain: paint, plastic, glass)
        public static readonly Color Glass = new Color(0.10f, 0.13f, 0.16f);
        public static readonly Color Frame = new Color(0.16f, 0.17f, 0.18f);
        public static readonly Color WhiteFrame = new Color(0.86f, 0.86f, 0.83f);
        public static readonly Color Rubber = new Color(0.06f, 0.06f, 0.065f);
        public static readonly Color Chrome = new Color(0.80f, 0.81f, 0.82f);
        public static readonly Color HeadLight = new Color(0.95f, 0.95f, 0.92f);
        public static readonly Color TailLight = new Color(0.65f, 0.05f, 0.05f);
        public static readonly Color CarTrim = new Color(0.045f, 0.045f, 0.05f);
        public static readonly Color HeadLens = new Color(0.7f, 0.72f, 0.75f);
        public static readonly Color Alloy = new Color(0.62f, 0.63f, 0.65f);
        public static readonly Color HydrantRed = new Color(0.72f, 0.10f, 0.08f);
        public static readonly Color SignGreen = new Color(0.05f, 0.38f, 0.20f);
        public static readonly Color SignWhite = new Color(0.92f, 0.92f, 0.90f);
        public static readonly Color TrafficYellow = new Color(0.85f, 0.65f, 0.08f);
        public static readonly Color BinGreen = new Color(0.12f, 0.25f, 0.18f);
        public static readonly Color Manhole = new Color(0.17f, 0.17f, 0.17f);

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

        // what's parked in a real street: mostly white, black, silver and grey, then dark blues and reds, the odd bright one
        public static readonly Color[] Cars =
        {
            new Color(0.86f, 0.86f, 0.85f), new Color(0.07f, 0.07f, 0.08f), new Color(0.6f, 0.61f, 0.62f), new Color(0.35f, 0.36f, 0.38f),
            new Color(0.12f, 0.18f, 0.32f), new Color(0.45f, 0.07f, 0.08f), new Color(0.9f, 0.9f, 0.89f), new Color(0.06f, 0.065f, 0.07f),
            new Color(0.55f, 0.56f, 0.57f), new Color(0.62f, 0.1f, 0.08f), new Color(0.6f, 0.55f, 0.46f), new Color(0.14f, 0.22f, 0.18f),
            new Color(0.38f, 0.5f, 0.62f), new Color(0.27f, 0.28f, 0.3f),
        };

        // Shop signs and awnings
        public static readonly Color[] ShopColours =
        {
            new Color(0.62f, 0.10f, 0.10f), new Color(0.10f, 0.25f, 0.45f), new Color(0.12f, 0.35f, 0.22f),
            new Color(0.80f, 0.55f, 0.12f), new Color(0.15f, 0.15f, 0.16f), new Color(0.85f, 0.85f, 0.82f),
            new Color(0.45f, 0.18f, 0.40f),
        };

        // ------------------------------------------------------------------ the photo surfaces

        /// <summary>The mean linear colour of each photo set's albedo (measured when it was packed), for tinting.</summary>
        static readonly Dictionary<string, Vector3> Means = new Dictionary<string, Vector3>
        {
            { "Asphalt031", new Vector3(0.1954f, 0.1953f, 0.1952f) },
            { "Concrete024", new Vector3(0.2534f, 0.2404f, 0.2311f) },
            { "Concrete034", new Vector3(0.4819f, 0.4819f, 0.4819f) },
            { "PavingStones136", new Vector3(0.362f, 0.3117f, 0.174f) },
            { "PavingStones122", new Vector3(0.1739f, 0.128f, 0.0885f) },
            { "Bricks101", new Vector3(0.3628f, 0.1774f, 0.1163f) },
            { "Bricks106A", new Vector3(0.293f, 0.1979f, 0.0967f) },
            { "Plaster001", new Vector3(0.6801f, 0.6537f, 0.6306f) },
            { "Granite002A", new Vector3(0.4904f, 0.469f, 0.4437f) },
            { "Marble021", new Vector3(0.901f, 0.89f, 0.8759f) },
            { "Planks033B", new Vector3(0.3392f, 0.1892f, 0.102f) },
            { "Bark014", new Vector3(0.1993f, 0.1389f, 0.0858f) },
            { "Metal009", new Vector3(0.2883f, 0.2989f, 0.3139f) },
            { "CorrugatedSteel009", new Vector3(0.2293f, 0.2275f, 0.2274f) },
            { "Grass004", new Vector3(0.1269f, 0.1613f, 0.0343f) },
            { "RoofingTiles013A", new Vector3(0.0315f, 0.0303f, 0.0364f) },
            { "Facade018A", new Vector3(0.1858f, 0.156f, 0.1481f) },
            { "Facade020A", new Vector3(0.1438f, 0.1349f, 0.1369f) },
            { "Facade019A", new Vector3(0.1272f, 0.1307f, 0.1351f) },
            { "Facade006", new Vector3(0.2496f, 0.2716f, 0.2719f) },
        };

        struct Surface
        {
            public string Photo;
            public float Metres;        // how big one tile of the photo is
            public float Tint;          // 0 the photo's own colour, 1 the palette colour
            public float Smooth, Normal, AO, Macro, AntiTile, Grime, Metallic;
            public float Detail;        // how much of the photo's own detail shows: 1 all of it, 0 its mean colour
        }

        static readonly Dictionary<int, Surface> surfaces = new Dictionary<int, Surface>();
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();
        static readonly Dictionary<string, Texture2D> photos = new Dictionary<string, Texture2D>();
        static Material template;
        static Texture2D macro;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly int PhotoMeanId = Shader.PropertyToID("_PhotoMean");
        static readonly int GlossId = Shader.PropertyToID("_Glossiness");
        static readonly int SmoothScaleId = Shader.PropertyToID("_SmoothScale");
        static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        static readonly int NormTexId = Shader.PropertyToID("_NormTex");
        static readonly int PhotoId = Shader.PropertyToID("_Photo");
        static readonly int ScaleId = Shader.PropertyToID("_Scale");
        static readonly int NormalId = Shader.PropertyToID("_NormalStrength");
        static readonly int AOId = Shader.PropertyToID("_AOStrength");
        static readonly int MacroId = Shader.PropertyToID("_MacroStrength");
        static readonly int AntiTileId = Shader.PropertyToID("_AntiTile");
        static readonly int GrimeId = Shader.PropertyToID("_Grime");
        static readonly int FacadeId = Shader.PropertyToID("_Facade");
        static readonly int MacroTexId = Shader.PropertyToID("_FlickMacro");
        static readonly int RoomId = Shader.PropertyToID("_Room");
        static readonly int RoomKindId = Shader.PropertyToID("_RoomKind");
        static readonly int RoomPadId = Shader.PropertyToID("_RoomPad");
        static readonly int RoomCellId = Shader.PropertyToID("_RoomCell");
        static readonly int RoomGridId = Shader.PropertyToID("_RoomGrid");
        static readonly int RoomLightId = Shader.PropertyToID("_RoomLight");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cache.Clear();
            photos.Clear();
            surfaces.Clear();
            facades.Clear();
            foreach (var p in panes) p.Clear();
            template = null;
            macro = null;
        }

        static void Define(Color c, string photo, float metres, float tint, float smooth = 1f, float normal = 1f,
            float ao = 1f, float macroStrength = 0.12f, float antiTile = 0f, float grime = 0f, float metallic = 0f,
            float detail = 1f)
        {
            surfaces[Key(c)] = new Surface
            {
                Photo = photo, Metres = metres, Tint = tint, Smooth = smooth, Normal = normal, AO = ao,
                Macro = macroStrength, AntiTile = antiTile, Grime = grime, Metallic = metallic, Detail = detail,
            };
        }

        static int Key(Color32 c) => (c.r << 16) | (c.g << 8) | c.b;

        static void DefineSurfaces()
        {
            if (surfaces.Count > 0) return;
            // streets: sun-bleached asphalt with its cracks, the paint on it shows the asphalt's grain
            Define(Asphalt, "Asphalt031", 3f, 0.55f, 0.9f, 1.2f, 1f, 0.25f, 1f);
            Define(YellowLine, "Asphalt031", 3f, 1f, 0.9f, 1f, 1f, 0.15f, 1f);
            Define(WhiteLine, "Asphalt031", 3f, 1f, 0.9f, 1f, 1f, 0.15f, 1f);
            // pavements: square concrete slabs, the curb a band of smooth concrete
            Define(Sidewalk, "PavingStones136", 3.6f, 0.75f, 0.8f, 1.2f, 1f, 0.15f, 0.6f);
            Define(CurbEdge, "Concrete024", 2.5f, 0.7f, 0.8f, 1f, 1f, 0.1f);
            Define(Concrete, "Concrete024", 2.5f, 0.6f, 0.8f, 1f, 1f, 0.18f, 0.6f, 0.5f);
            Define(RoofEdge, "Concrete024", 2.5f, 0.7f, 0.8f, 1f, 1f, 0.15f, 0f, 0.3f);
            // the skatepark's smooth troweled concrete
            Define(ParkConcrete, "Concrete034", 1.6f, 0.5f, 1.2f, 0.8f, 1f, 0.15f, 1f);
            Define(Ramp, "Concrete034", 1.6f, 0.5f, 1.2f, 0.8f, 1f, 0.12f);
            Define(RampDeck, "Concrete024", 2.5f, 0.7f, 0.8f, 1f, 1f, 0.15f);
            // Granite (ledges, steps, plinths) honed, not polished: rough (polished, it shimmered and mirrored the sky),
            // the photo's black and white speckle toned well down, so close up it's stone and from a few metres a
            // grey with a fine grain (at full strength it read as gravel). The light granite that plazas and
            // forecourts are paved with is laid as 60 cm slabs: the paving photo's joints, its moss and stains toned
            // down, the whole tinted the granite's pale grey (no turned second copy: its joints would cross these).
            Define(Granite, "Granite002A", 1.5f, 0.85f, 0.3f, 0.4f, 1f, 0.1f, 0.5f, 0.3f, 0f, 0.4f);
            Define(LightGranite, "PavingStones136", 2.4f, 1f, 0.55f, 0.9f, 1f, 0.12f, 0f, 0.3f, 0f, 0.6f);
            Define(Brick, "Bricks101", 2f, 0.15f, 1f, 1.2f, 1f, 0.1f, 0f, 0.5f);
            Define(Grass, "Grass004", 1.4f, 0.35f, 0.8f, 1f, 1f, 0.3f, 1f);
            Define(Hillside, "Grass004", 5f, 0.75f, 0.6f, 1f, 1f, 0.5f, 1f);
            Define(Leaves, "Grass004", 0.8f, 0.6f, 0.8f, 1f, 1f, 0f);
            Define(LeavesLight, "Grass004", 0.8f, 0.6f, 0.8f, 1f, 1f, 0f);
            Define(PalmLeaves, "Grass004", 0.8f, 0.6f, 0.8f, 1f, 1f, 0f);
            Define(Trunk, "Bark014", 1.2f, 0.3f, 1f, 1.3f);
            Define(Wood, "Planks033B", 1.5f, 0.35f, 1f, 1.1f, 1f, 0.1f, 0.5f);
            Define(Metal, "Metal009", 1f, 0.6f, 1f, 0.6f, 0f, 0f, 0f, 0f, 0.8f);
            Define(DarkMetal, "Metal009", 1f, 0.9f, 0.8f, 0.6f, 0f, 0f, 0f, 0f, 0.3f);
            Define(Roof, "RoofingTiles013A", 2.9f, 0.6f, 1f, 1f, 1f, 0.15f);
            Define(WarehouseWall, "CorrugatedSteel009", 2f, 0.6f, 1f, 1f, 1f, 0.1f, 0f, 0.6f, 0.4f);
            Define(BrickPaving, "PavingStones122", 3f, 0.2f, 1f, 1f, 1f, 0.12f, 0.6f);
            Define(Marble, "Marble021", 2f, 1f, 0.6f, 0.6f, 1f, 0.08f, 0.5f);
            Define(JerusalemStone, "Bricks106A", 2.4f, 0.35f, 1f, 1f, 1f, 0.1f, 0.4f, 0.3f);
            Define(MuseumWhite, "Plaster001", 2f, 0.8f, 0.8f, 0.6f, 1f, 0.06f, 0f, 0.3f);
            // big dressed limestone blocks; the mosaic's small stones (a fine paving photo, small); fine beach sand
            Define(ParisStone, "Bricks106A", 3.2f, 0.55f, 1f, 0.8f, 1f, 0.1f, 0.4f, 0.3f);
            Define(MosaicWhite, "PavingStones136", 0.9f, 0.85f, 0.9f, 1f, 1f, 0.12f, 0.6f);
            Define(MosaicBlack, "PavingStones136", 0.9f, 0.85f, 0.9f, 1f, 1f, 0.05f, 0.6f);
            Define(Sand, "Concrete034", 1.1f, 0.9f, 0.5f, 1.4f, 1f, 0.2f, 1f);
            Define(PoolCoping, "Concrete024", 1.2f, 0.8f, 0.9f, 0.8f, 1f, 0.1f);
            Define(PoolBlue, "Concrete034", 1.6f, 0.85f, 1.3f, 0.8f, 1f, 0.15f, 1f);
            Define(PoolPaint, "Concrete034", 1.6f, 0.85f, 1.3f, 0.8f, 1f, 0.12f, 1f);
            foreach (Color c in Buildings) Define(c, "Plaster001", 2f, 1f, 0.8f, 0.8f, 1f, 0.15f, 0f, 0.5f);
            foreach (Color c in Houses) Define(c, "Plaster001", 2f, 1f, 0.8f, 0.8f, 1f, 0.12f, 0f, 0.4f);
        }

        public static Material Get(Color color, float gloss = 0.1f, float metallic = 0f) => Make(color, gloss, metallic, false);

        /// <summary>A material that never gets a city surface's photo, for things that move (the board's metal parts).</summary>
        public static Material Plain(Color color, float gloss = 0.1f, float metallic = 0f) => Make(color, gloss, metallic, true);

        static Material Make(Color color, float gloss, float metallic, bool plain)
        {
            Color32 c = color;
            if (Key(c) == Key(Water)) gloss = Mathf.Max(gloss, 0.93f);   // even where it's laid down like paint
            long key = ((long)c.r << 32) | ((long)c.g << 24) | ((long)c.b << 16)
                       | ((long)Mathf.RoundToInt(gloss * 100f) << 8) | (long)Mathf.RoundToInt(metallic * 100f)
                       | (plain ? 1L << 40 : 0L);
            if (cache.TryGetValue(key, out Material m) && m != null) return m;

            DefineSurfaces();
            m = new Material(Template()) { name = "Colour " + ColorUtility.ToHtmlStringRGB(color) };
            m.SetColor(ColorId, color);
            m.SetFloat(GlossId, gloss);
            m.SetFloat(MetallicId, metallic);
            m.SetFloat(PhotoId, 0f);
            if (!plain && surfaces.TryGetValue(Key(c), out Surface s) && m.HasProperty(MainTexId))
            {
                Texture2D col = Photo(s.Photo + "_c"), nrm = Photo(s.Photo + "_n");
                if (col != null && nrm != null)
                {
                    m.SetFloat(PhotoId, 1f);
                    m.SetTexture(MainTexId, col);
                    m.SetTexture(NormTexId, nrm);
                    m.SetFloat(ScaleId, 1f / s.Metres);
                    m.SetVector(TintId, Tint(color, s.Photo, s.Tint));
                    Vector3 mean = Means.TryGetValue(s.Photo, out Vector3 mv) ? mv : new Vector3(0.5f, 0.5f, 0.5f);
                    m.SetVector(PhotoMeanId, new Vector4(mean.x, mean.y, mean.z, s.Detail));
                    m.SetFloat(SmoothScaleId, s.Smooth);
                    m.SetFloat(NormalId, s.Normal);
                    m.SetFloat(AOId, s.AO);
                    m.SetFloat(MacroId, s.Macro);
                    m.SetFloat(AntiTileId, s.AntiTile);
                    m.SetFloat(GrimeId, s.Grime);
                    m.SetFloat(MetallicId, Mathf.Max(metallic, s.Metallic));
                }
            }
            cache[key] = m;
            return m;
        }

        // What the photo's colour is multiplied by: 1 keeps the photo, the palette colour over the photo's mean
        // turns it that colour (both linear).
        static Vector4 Tint(Color color, string photo, float amount)
        {
            if (!Means.TryGetValue(photo, out Vector3 mean)) return Vector4.one;
            Color lin = color.linear;
            return new Vector4(
                Mathf.Lerp(1f, Mathf.Clamp(lin.r / Mathf.Max(mean.x, 0.01f), 0.05f, 6f), amount),
                Mathf.Lerp(1f, Mathf.Clamp(lin.g / Mathf.Max(mean.y, 0.01f), 0.05f, 6f), amount),
                Mathf.Lerp(1f, Mathf.Clamp(lin.b / Mathf.Max(mean.z, 0.01f), 0.05f, 6f), amount), 1f);
        }

        static Texture2D Photo(string name)
        {
            if (photos.TryGetValue(name, out Texture2D t) && t != null) return t;
            t = Resources.Load<Texture2D>("Surfaces/" + name);
            if (t == null) Debug.LogWarning("[Flick City] Missing surface texture " + name);
            photos[name] = t;
            return t;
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
            Shader.SetGlobalTexture(MacroTexId, MacroNoise());
            return template;
        }

        // ------------------------------------------------------------------ facades

        public enum FacadeKind { BrickGrid, BrickPiers, ConcreteGrid, GlassTower }

        /// <summary>How a facade photo is laid out: floors and window columns per tile, and where a pier and a floor start.</summary>
        public struct FacadeLayout
        {
            public string Photo;
            public int Floors, Columns;
            public float FloorHeight, U0, V0;
            public float ColumnWidth => FloorHeight * Floors / Columns;
        }

        public static FacadeLayout Layout(FacadeKind k)
        {
            switch (k)
            {
                case FacadeKind.BrickGrid: return new FacadeLayout { Photo = "Facade018A", Floors = 6, Columns = 6, FloorHeight = 3.4f, U0 = 0.078f, V0 = 0.078f };
                case FacadeKind.BrickPiers: return new FacadeLayout { Photo = "Facade020A", Floors = 6, Columns = 6, FloorHeight = 3.4f, U0 = 0.078f, V0 = 0.078f };
                case FacadeKind.ConcreteGrid: return new FacadeLayout { Photo = "Facade019A", Floors = 6, Columns = 6, FloorHeight = 3.5f, U0 = 0.078f, V0 = 0.094f };
                default: return new FacadeLayout { Photo = "Facade006", Floors = 8, Columns = 14, FloorHeight = 3.6f, U0 = 0f, V0 = 0f };
            }
        }

        static readonly Dictionary<long, Material> facades = new Dictionary<long, Material>();

        /// <summary>A facade material, tinted a little toward <paramref name="tint"/> so neighbours differ.</summary>
        public static Material Facade(FacadeKind kind, Color tint)
        {
            Color32 c = tint;
            long key = ((long)kind << 24) | ((long)c.r << 16) | ((long)c.g << 8) | c.b;
            if (facades.TryGetValue(key, out Material m) && m != null) return m;
            FacadeLayout l = Layout(kind);
            m = new Material(Template()) { name = "Facade " + kind };
            m.SetFloat(PhotoId, 1f);
            m.SetFloat(FacadeId, 1f);
            m.SetTexture(MainTexId, Photo(l.Photo + "_c"));
            m.SetTexture(NormTexId, Photo(l.Photo + "_n"));
            m.SetVector(TintId, Tint(tint, l.Photo, kind == FacadeKind.GlassTower ? 0.12f : 0.3f) * 1.25f);
            m.SetFloat(SmoothScaleId, 1.1f);
            m.SetFloat(NormalId, 1f);
            m.SetFloat(AOId, 1f);
            m.SetFloat(MacroId, 0.08f);
            m.SetFloat(GrimeId, 0f);
            m.SetFloat(MetallicId, kind == FacadeKind.GlassTower ? 0.2f : 0f);
            // rooms behind the photo's windows: flats behind brick, offices behind concrete and glass
            bool tower = kind == FacadeKind.GlassTower;
            m.SetFloat(RoomId, 2f);
            m.SetFloat(RoomKindId, kind == FacadeKind.BrickGrid || kind == FacadeKind.BrickPiers ? (float)RoomKind.Home : (float)RoomKind.Office);
            m.SetVector(RoomCellId, new Vector4(l.Columns, l.Floors, l.ColumnWidth, l.FloorHeight));
            m.SetVector(RoomGridId, new Vector4(l.U0, l.V0, tower ? 3f : 1f, tower ? 0.8f : 0.25f));
            m.SetVector(RoomPadId, new Vector4(tower ? 0f : kind == FacadeKind.ConcreteGrid ? 0.13f : 0.225f, 0f, 0f, tower ? 7f : 4.5f));
            m.SetFloat(RoomLightId, tower ? 0.16f : 0.75f);
            facades[key] = m;
            return m;
        }

        // ------------------------------------------------------------------ rooms behind window panes

        public enum RoomKind { Shop, Home, Office, Lobby }

        static readonly Dictionary<Vector4, Material>[] panes = { new Dictionary<Vector4, Material>(), new Dictionary<Vector4, Material>(), new Dictionary<Vector4, Material>(), new Dictionary<Vector4, Material>() };

        /// <summary>
        /// Glass with a room of this kind behind it (FlickInterior.hlsl), for a box whose +Z face is the pane. The room
        /// reaches <paramref name="side"/> m past the pane at each side, <paramref name="below"/> m below it to its floor,
        /// <paramref name="above"/> m above it to its ceiling, and <paramref name="depth"/> m back from it.
        /// </summary>
        public static Material Pane(RoomKind kind, float side, float below, float above, float depth)
        {
            var pad = new Vector4(side, below, above, depth);
            var known = panes[(int)kind];
            if (known.TryGetValue(pad, out Material m) && m != null) return m;
            m = new Material(Template()) { name = "Pane " + kind };
            m.SetColor(ColorId, Glass);
            m.SetFloat(GlossId, 0.95f);
            m.SetFloat(MetallicId, 0f);
            m.SetFloat(PhotoId, 0f);
            m.SetFloat(RoomId, 1f);
            m.SetFloat(RoomKindId, (float)kind);
            m.SetVector(RoomPadId, pad);
            m.SetFloat(RoomLightId, 1f);
            m.SetVector(RoomGridId, new Vector4(0f, 0f, 1f, 0.2f));
            known[pad] = m;
            return m;
        }

        // ------------------------------------------------------------------ the macro noise

        const int MacroSize = 128;

        // R: big blotches (sampled every ~27 m), G: where the ground's second texture copy shows (every ~9 m).
        static Texture2D MacroNoise()
        {
            if (macro != null) return macro;
            var px = new Color32[MacroSize * MacroSize];
            for (int y = 0; y < MacroSize; y++)
                for (int x = 0; x < MacroSize; x++)
                {
                    float u = (x + 0.5f) / MacroSize, v = (y + 0.5f) / MacroSize;
                    float r = Mathf.Clamp01(0.5f + (Fbm(u, v, 4, 4, 0.55f, 71) - 0.5f) * 2.2f);
                    float g = Mathf.Clamp01(0.5f + (Fbm(u, v, 5, 3, 0.5f, 913) - 0.5f) * 2.6f);
                    px[y * MacroSize + x] = new Color32(B(r), B(g), 128, 255);
                }
            macro = new Texture2D(MacroSize, MacroSize, TextureFormat.RGBA32, true, true)
            {
                name = "Macro noise",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
            };
            macro.SetPixels32(px);
            macro.Apply(true, true);
            return macro;
        }

        static byte B(float f) => (byte)Mathf.Clamp(Mathf.RoundToInt(f * 255f), 0, 255);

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
    }
}
