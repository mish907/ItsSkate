using System.Collections.Generic;
using UnityEngine;
using Ring = FlickCity.MeshKit.Ring;

namespace FlickCity
{
    /// <summary>
    /// Materials for the skater and the board's printed parts (FlickCity/Character: a texture times
    /// vertex colours), plus the shared fabric texture the clothes use.
    /// </summary>
    public static class LookMaterials
    {
        static Material template;
        static Texture2D fabric;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            template = null;
            fabric = null;
        }

        public static Material Make(Texture tex, float gloss, float metallic = 0f, float brightness = 1f)
        {
            var m = new Material(Template()) { name = "Look " + (tex != null ? tex.name : "plain") };
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex != null ? tex : Texture2D.whiteTexture);
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metallic);
            // a raw multiplier, so no colour-space conversion
            if (m.HasProperty("_Color")) m.SetVector("_Color", new Vector4(brightness, brightness, brightness, 1f));
            return m;
        }

        /// <summary>The body: what each part is made of comes with the mesh (MeshKit.Kind), the weaves from <see cref="Fabric"/>.</summary>
        public static Material Body()
        {
            Material m = Make(Fabric, 1f);
            m.SetFloat("_Body", 1f);
            return m;
        }

        // The setup saves a FlickCity/Character material in Resources so the shader ships in the build.
        static Material Template()
        {
            if (template != null) return template;
            template = Resources.Load<Material>("FlickCity_Character");
            if (template == null)
            {
                Shader s = Shader.Find("FlickCity/Character");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
                template = new Material(s);
            }
            return template;
        }

        /// <summary>
        /// The clothes' fabrics as heights round 0.5, which the shader turns into a tone and a bump:
        /// R cotton jersey, G denim twill, B knitted ribs, A big creases (sampled much larger). It all tiles.
        /// </summary>
        public static Texture2D Fabric
        {
            get
            {
                if (fabric != null) return fabric;
                const int n = 128;
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                        float fibre = Hash(x, y) - 0.5f;
                        // jersey: columns of little loops, a heathered tone
                        float jersey = 0.5f + (x % 2 == 0 ? 0.08f : -0.08f) * (y % 2 == 0 ? 0.6f : 1f) + fibre * 0.12f
                                       + (Wrapped(u, v, 8, 8, 3) - 0.5f) * 0.2f;
                        // 3/1 twill: raised diagonals, and slubs in the warp threads running down the leg
                        float twill = (x + y) % 4 < 2 ? 0.7f : 0.36f;
                        float denim = twill + (Wrapped(u, v, 40, 2, 5) - 0.5f) * 0.14f + fibre * 0.08f;
                        // knit: ribs every 6 texels, rows of stitches across them
                        float rib = Mathf.Sin((x % 6 + 0.5f) / 6f * Mathf.PI);
                        float knit = 0.22f + rib * (0.5f + 0.08f * Mathf.Sin(y * Mathf.PI * 0.5f)) + fibre * 0.08f;
                        // creases: thin valleys along the contours of noise stretched across the limb
                        float c = Wrapped(u, v, 3, 7, 11) * 0.7f + Wrapped(u, v, 6, 14, 13) * 0.3f;
                        float crease = MeshKit.Smooth(0.015f, 0.2f, Mathf.Abs(c - 0.5f));
                        px[y * n + x] = new Color32(Byte(jersey), Byte(denim), Byte(knit), Byte(crease));
                    }
                fabric = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
                {
                    name = "Fabric", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2,
                };
                fabric.SetPixels32(px);
                fabric.Apply(true, true);
                return fabric;
            }
        }

        static byte Byte(float f) => (byte)Mathf.Clamp(Mathf.RoundToInt(f * 255f), 0, 255);

        // Value noise on a grid of cx × cy cells that wraps round (u, v in 0..1), so the texture tiles.
        static float Wrapped(float u, float v, int cx, int cy, int seed)
        {
            float x = u * cx, y = v * cy;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = MeshKit.Smooth(0f, 1f, x - x0), fy = MeshKit.Smooth(0f, 1f, y - y0);
            int xa = x0 % cx, xb = (x0 + 1) % cx, ya = y0 % cy, yb = (y0 + 1) % cy;
            return Mathf.Lerp(Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx),
                Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx), fy);
        }

        public static float Hash(int x, int y, int seed = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144269504);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }
    }

    /// <summary>
    /// The skateboard, made for a look: a pressed deck (concave, kicks, ply edge) as wide as chosen, with the
    /// graphic on the bottom and the grip on top, trucks in their finish, bushings, and lathe-turned wheels.
    /// Board space: origin at the deck's centre, nose toward +Z, grip up.
    /// </summary>
    public static class BoardBuilder
    {
        // how high the deck rides (rig space), and its shape
        public const float PivotY = 0.09f, DeckBottom = -0.004f, DeckThick = 0.012f;
        public const float DeckHalfL = 0.40f, KickStart = 0.255f, KickTan = 0.364f, Concave = 0.006f;
        public const float AxleZ = 0.185f;

        static readonly Color Ply = new Color(0.86f, 0.74f, 0.55f);
        static readonly Color Maple = new Color(0.84f, 0.69f, 0.48f);
        static readonly Color Bolt = new Color(0.30f, 0.30f, 0.32f);

        public class Parts
        {
            public Transform TruckF, TruckB;
            public readonly List<Transform> Wheels = new List<Transform>();
            public readonly List<Object> Owned = new List<Object>();   // meshes, textures and materials to free on rebuild
        }

        public static float Kick(float z)
        {
            float k = Mathf.Abs(z) - KickStart;
            if (k <= 0f) return 0f;
            // curves up over the first 3 cm, then straight
            return k < 0.03f ? KickTan * k * k / 0.06f : KickTan * (k - 0.015f);
        }

        /// <summary>Height of the underside of the deck above the ground at z (rig space).</summary>
        public static float UnderY(float z) => PivotY + DeckBottom + Kick(z);

        public static Parts Build(Transform pivot, SkaterLook look)
        {
            var parts = new Parts();
            float halfW = Wardrobe.DeckWidthMetres[look.DeckWidth] * 0.5f;
            float wheelR = Wardrobe.WheelRadius[look.WheelSize];
            Quaternion id = Quaternion.identity;

            // ----- deck -----
            DeckMeshes(halfW, out Mesh top, out Mesh body, out Mesh edge);
            Texture2D graphic = Graphic(look);
            Texture2D grip = GripTexture(look);
            Material graphicMat = LookMaterials.Make(graphic, 0.45f);
            Material gripMat = LookMaterials.Make(grip, 0.1f);
            parts.Owned.AddRange(new Object[] { top, body, edge, graphic, grip, graphicMat, gripMat });
            MeshPart(pivot, "VisDeck", body, graphicMat);
            Shapes.Visual(pivot, "VisDeckEdge", edge, Ply, Vector3.zero, id, Vector3.one, 0.25f);
            MeshPart(pivot, "VisGrip", top, gripMat);

            // ----- trucks -----
            Wardrobe.Swatch finish = Wardrobe.TruckFinishes[look.Trucks];
            Material truckMat = Palette.Plain(finish.Color, finish.Gloss, finish.Metallic);
            Material bushMat = Palette.Plain(Wardrobe.BushingColors[look.Bushings].Color, 0.35f);
            Material boltMat = Palette.Plain(Bolt, 0.45f, 0.6f);
            Mesh hanger = HangerMesh(halfW);
            Mesh wheel = WheelMesh(look, wheelR);
            Material wheelMat = LookMaterials.Make(Texture2D.whiteTexture, 1f);
            parts.Owned.AddRange(new Object[] { hanger, wheel, wheelMat });

            // wheels touch the ground whatever their size (bigger wheels sit the hanger a touch higher)
            float axleY = wheelR - PivotY;
            for (int i = -1; i <= 1; i += 2)
            {
                float z = AxleZ * i;
                Part(pivot, "VisBaseplate", Shapes.Cube, truckMat, new Vector3(0f, -0.010f, z), id, new Vector3(0.064f, 0.011f, 0.09f));
                Part(pivot, "VisRiser", Shapes.Cube, truckMat, new Vector3(0f, -0.019f, z + 0.012f * i), Quaternion.Euler(-28f * i, 0f, 0f),
                    new Vector3(0.03f, 0.02f, 0.03f));
                for (int bx = -1; bx <= 1; bx += 2)
                    for (int bz = -1; bz <= 1; bz += 2)
                        Part(pivot, "VisBolt", Shapes.Cylinder, boltMat, new Vector3(0.021f * bx, DeckBottom + DeckThick + 0.0012f, z + 0.03f * bz),
                            id, new Vector3(0.0075f, 0.0012f, 0.0075f));

                // the hanger and wheels turn on the kingpin when the board leans
                Transform truck = Joint(i < 0 ? "TruckB" : "TruckF", pivot);
                truck.localPosition = new Vector3(0f, axleY + 0.023f, z);
                Part(truck, "VisBushing", Shapes.Cylinder, bushMat, new Vector3(0f, 0.013f, -0.004f * i), Quaternion.Euler(-28f * i, 0f, 0f),
                    new Vector3(0.026f, 0.007f, 0.026f));
                Part(truck, "VisKingpin", Shapes.Cylinder, boltMat, new Vector3(0f, 0.014f, -0.008f * i), Quaternion.Euler(-28f * i, 0f, 0f),
                    new Vector3(0.008f, 0.016f, 0.008f));
                Part(truck, "VisHanger", hanger, truckMat, new Vector3(0f, -0.023f, 0f), id, Vector3.one);
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform hub = Joint("Wheel", truck);
                    hub.localPosition = new Vector3((halfW - 0.0105f) * s, -0.023f, 0f);
                    Part(hub, "VisWheel", wheel, wheelMat, Vector3.zero, id, Vector3.one);
                    parts.Wheels.Add(hub);
                }
                if (i < 0) parts.TruckB = truck;
                else parts.TruckF = truck;
            }
            return parts;
        }

        static Transform Joint(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject MeshPart(Transform parent, string name, Mesh mesh, Material mat) =>
            Part(parent, name, mesh, mat, Vector3.zero, Quaternion.identity, Vector3.one);

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // ------------------------------------------------------------------ deck

        static float DeckLift(float x, float z, float halfW)
        {
            float cx = x / halfW;
            return Kick(z) + Concave * cx * cx;
        }

        static Vector2 CapRow(float end, float t, float l0, float halfW)
        {
            float a = t * Mathf.PI * 0.5f;
            return new Vector2(end * (l0 + halfW * Mathf.Sin(a)), Mathf.Max(halfW * Mathf.Cos(a), 0.004f));
        }

        static void DeckMeshes(float halfW, out Mesh deckTop, out Mesh deckBody, out Mesh deckEdge)
        {
            // rows along the board (z, half-width): round tail, straight middle, round nose
            var rows = new List<Vector2>();
            float l0 = DeckHalfL - halfW;
            const int cap = 10, mid = 18, cols = 12;
            for (int i = cap; i >= 1; i--) rows.Add(CapRow(-1f, i / (float)cap, l0, halfW));
            for (int i = 0; i <= mid; i++) rows.Add(new Vector2(-l0 + 2f * l0 * i / mid, halfW));
            for (int i = 1; i <= cap; i++) rows.Add(CapRow(1f, i / (float)cap, l0, halfW));

            var top = new List<Vector3>();
            var bot = new List<Vector3>();
            var uv = new List<Vector2>();
            foreach (Vector2 r in rows)
                for (int j = 0; j <= cols; j++)
                {
                    float x = Mathf.Lerp(-r.y, r.y, j / (float)cols);
                    float y = DeckLift(x, r.x, halfW);
                    top.Add(new Vector3(x, DeckBottom + DeckThick + y, r.x));
                    bot.Add(new Vector3(x, DeckBottom + y, r.x));
                    uv.Add(new Vector2(x / (2f * halfW) + 0.5f, r.x / (2f * DeckHalfL) + 0.5f));
                }

            var tTop = new List<int>();
            var tBot = new List<int>();
            int w = cols + 1;
            for (int r = 0; r < rows.Count - 1; r++)
                for (int j = 0; j < cols; j++)
                {
                    int v00 = r * w + j, v01 = v00 + 1, v10 = v00 + w, v11 = v10 + 1;
                    tTop.Add(v00); tTop.Add(v10); tTop.Add(v11);
                    tTop.Add(v00); tTop.Add(v11); tTop.Add(v01);
                    tBot.Add(v00); tBot.Add(v11); tBot.Add(v10);
                    tBot.Add(v00); tBot.Add(v01); tBot.Add(v11);
                }
            deckTop = MakeMesh("Grip", top, tTop, uv);
            deckBody = MakeMesh("Deck", bot, tBot, uv);

            // the plywood edge all the way round
            var edge = new List<Vector3>();
            var tEdge = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int j = side == 0 ? cols : 0;
                int start = edge.Count;
                for (int r = 0; r < rows.Count; r++)
                {
                    edge.Add(bot[r * w + j]);
                    edge.Add(top[r * w + j]);
                }
                for (int r = 0; r < rows.Count - 1; r++)
                {
                    int b0 = start + r * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                    if (side == 0) { tEdge.Add(b0); tEdge.Add(t0); tEdge.Add(t1); tEdge.Add(b0); tEdge.Add(t1); tEdge.Add(b1); }
                    else { tEdge.Add(b0); tEdge.Add(t1); tEdge.Add(t0); tEdge.Add(b0); tEdge.Add(b1); tEdge.Add(t1); }
                }
            }
            deckEdge = MakeMesh("Deck edge", edge, tEdge, null);
        }

        static Mesh MakeMesh(string name, List<Vector3> verts, List<int> tris, List<Vector2> uv)
        {
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            if (uv != null) m.SetUVs(0, uv);
            var white = new List<Color>(verts.Count);
            for (int i = 0; i < verts.Count; i++) white.Add(Color.white);
            m.SetColors(white);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ trucks and wheels

        // The hanger: thick over the kingpin, tapering out to the axle, which runs through to the wheels.
        static Mesh HangerMesh(float halfW)
        {
            var kit = new MeshKit();
            float axleEnd = halfW + 0.006f;
            float[,] p =
            {
                // x, height up, height down, half depth
                { -axleEnd, 0.004f, 0.004f, 0.004f },
                { -0.068f, 0.0045f, 0.0045f, 0.0045f },
                { -0.066f, 0.009f, 0.006f, 0.008f },
                { -0.035f, 0.011f, 0.007f, 0.011f },
                { 0.000f, 0.020f, 0.008f, 0.015f },
                { 0.035f, 0.011f, 0.007f, 0.011f },
                { 0.066f, 0.009f, 0.006f, 0.008f },
                { 0.068f, 0.0045f, 0.0045f, 0.0045f },
                { axleEnd, 0.004f, 0.004f, 0.004f },
            };
            var rings = new List<Ring>();
            Color col = Color.white;
            for (int i = 0; i < p.GetLength(0); i++)
                rings.Add(new Ring
                {
                    C = new Vector3(p[i, 0], (p[i, 1] - p[i, 2]) * 0.5f, 0f), F = Vector3.up, S = Vector3.forward,
                    RF = (p[i, 1] + p[i, 2]) * 0.5f, RB = (p[i, 1] + p[i, 2]) * 0.5f, RS = p[i, 3], Sq = i == 0 || i == p.GetLength(0) - 1 ? 2f : 2.8f,
                    Col = col, V = i,
                });
            kit.Tube(rings, 12, (q, t) => MeshKit.W1(0), true, true, 1f, 0.2f);
            return kit.ToMesh("Hanger", false, false);
        }

        // A urethane wheel turned on a lathe: rounded lip, flat faces, a printed ring and the bearing shield.
        static Mesh WheelMesh(SkaterLook look, float r)
        {
            Wardrobe.Swatch ws = Wardrobe.WheelColors[look.Wheels];
            Color wheel = MeshKit.Lin(ws.Color, ws.Gloss);
            float lum = ws.Color.r * 0.3f + ws.Color.g * 0.59f + ws.Color.b * 0.11f;
            Color print = MeshKit.Lin(lum > 0.5f ? new Color(0.12f, 0.12f, 0.14f) : new Color(0.92f, 0.92f, 0.9f), 0.4f);
            Color bearing = MeshKit.Lin(new Color(0.42f, 0.43f, 0.45f), 0.75f);
            const float hw = 0.0165f;
            // x along the axle, radius, colour
            var profile = new List<(float x, float rad, Color c)>
            {
                (-hw, 0.0105f, bearing), (-hw, 0.0118f, bearing), (-hw, 0.0118f, wheel), (-hw, 0.0135f, wheel), (-hw, 0.0135f, print),
                (-hw, 0.0165f, print), (-hw, 0.0165f, wheel), (-hw, r - 0.007f, wheel), (-0.0148f, r - 0.0028f, wheel),
                (-0.0105f, r - 0.0005f, wheel), (-0.004f, r, wheel), (0.004f, r, wheel), (0.0105f, r - 0.0005f, wheel),
                (0.0148f, r - 0.0028f, wheel), (hw, r - 0.007f, wheel), (hw, 0.0165f, wheel), (hw, 0.0165f, print), (hw, 0.0135f, print),
                (hw, 0.0135f, wheel), (hw, 0.0118f, wheel), (hw, 0.0118f, bearing), (hw, 0.0105f, bearing),
            };
            var rings = new List<Ring>();
            for (int i = 0; i < profile.Count; i++)
            {
                var (x, rad, c) = profile[i];
                rings.Add(new Ring { C = new Vector3(x, 0f, 0f), F = Vector3.up, S = Vector3.forward, RF = rad, RB = rad, RS = rad, Col = c, V = i });
            }
            var kit = new MeshKit();
            kit.Tube(rings, 22, (q, t) => MeshKit.W1(0), true, true, 1f, 0f);
            return kit.ToMesh("Wheel", false, false);
        }

        // ------------------------------------------------------------------ textures (u across, v from tail to nose)

        static Texture2D NewTex(string name, Color32[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4,
            };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D Graphic(SkaterLook look)
        {
            const int w = 64, h = 256;
            Color c1 = Wardrobe.Colors[look.DeckColor].Color, c2 = Wardrobe.Colors[look.DeckColor2].Color;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                    float mx = (u - 0.5f) * 0.21f, mz = (v - 0.5f) * 0.8f;   // metres from the centre
                    Color col;
                    switch (look.Graphic)
                    {
                        case 1: col = Color.Lerp(c1, c2, MeshKit.Smooth(0.15f, 0.85f, v)); break;   // fade
                        case 2:   // stripes along the board
                        {
                            float a = Mathf.Abs(u - 0.5f);
                            col = a < 0.06f || (a > 0.2f && a < 0.29f) ? c2 : c1;
                            break;
                        }
                        case 3: col = ((Mathf.FloorToInt(u * 4f) + Mathf.FloorToInt(v * 16f)) & 1) == 0 ? c1 : c2; break;   // checker
                        case 4: col = v + (u - 0.5f) * 0.25f < 0.5f ? c1 : c2; break;   // split
                        case 5:   // a round logo in the middle
                        {
                            float d = new Vector2(mx, mz).magnitude;
                            col = d < 0.028f ? c2 : d < 0.05f ? c1 : d < 0.075f ? c2 : c1;
                            if (Mathf.Abs(mz) > 0.11f && Mathf.Abs(mz) < 0.13f) col = c2;
                            break;
                        }
                        case 6:   // a blank: natural maple with a band across the middle
                        {
                            float grain = Mathf.PerlinNoise(u * 3f, v * 60f) * 0.12f + Mathf.PerlinNoise(u * 20f, v * 4f) * 0.05f;
                            col = Maple * (0.92f + grain);
                            if (Mathf.Abs(mz) < 0.035f) col = c1;
                            if (Mathf.Abs(mz) < 0.01f) col = c2;
                            break;
                        }
                        case 7:   // chevrons pointing at the nose
                        {
                            float k = Mathf.Repeat(v * 9f - Mathf.Abs(u - 0.5f) * 2.4f, 1f);
                            col = k < 0.38f ? c2 : c1;
                            break;
                        }
                        default: col = c1; break;
                    }
                    // the paint is worn through to the wood at the nose and tail
                    float end = Mathf.Min(v, 1f - v);
                    float wear = MeshKit.Smooth(0.07f, 0.02f, end) * (0.55f + 0.6f * Mathf.PerlinNoise(u * 9f, v * 70f));
                    if (wear > 0.5f) col = Maple * (0.85f + 0.15f * LookMaterials.Hash(x, y, 4));
                    px[y * w + x] = col;
                }
            return NewTex("Deck graphic", px, w, h);
        }

        static Texture2D GripTexture(SkaterLook look)
        {
            const int w = 64, h = 256;
            Color black = new Color(0.075f, 0.075f, 0.08f);
            Color clear = Maple * 0.72f;
            Color baseCol = look.Grip == 1 ? clear : look.Grip == 2 ? Wardrobe.Colors[look.GripColor].Color : black;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = (y + 0.5f) / h;
                    Color col = baseCol;
                    if (look.Grip == 3 && Mathf.Abs(v - 0.5f) < 0.035f) col = clear;   // a stripe cut out, showing the wood
                    // sandpaper grit, scuffed lighter under the feet
                    float grit = 0.8f + 0.32f * LookMaterials.Hash(x, y, 9);
                    if (LookMaterials.Hash(x, y, 13) > 0.985f) grit += 0.35f;
                    float scuff = (MeshKit.Smooth(0.2f, 0f, Mathf.Abs(v - 0.74f)) + MeshKit.Smooth(0.16f, 0f, Mathf.Abs(v - 0.25f)))
                                  * 0.12f * Mathf.PerlinNoise(x * 0.2f, y * 0.1f);
                    col = col * grit + new Color(scuff, scuff, scuff);
                    col.a = 1f;
                    px[y * w + x] = col;
                }
            return NewTex("Grip", px, w, h);
        }
    }
}
