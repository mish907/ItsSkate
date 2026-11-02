using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    public class City
    {
        public struct Spot
        {
            public string Name;
            public Vector3 Position;
            public float Yaw;
        }

        public readonly List<Spot> Spots = new List<Spot>();
        public Transform Root;

        public void AddSpot(string name, Vector3 pos, float yaw)
        {
            Spots.Add(new Spot { Name = name, Position = pos, Yaw = yaw });
        }
    }

    /// <summary>
    /// Builds the whole open city from code: a 4×4 grid of 48 m blocks with 12 m streets,
    /// and a long hill road up to a rooftop-style plaza north of town.
    /// Every block is something to skate: curbs, benches, stairs and rails, a skatepark,
    /// a plaza, a school, a ditch, a parking lot, a warehouse dock and a park.
    /// </summary>
    public static class CityBuilder
    {
        internal const float BlockSize = 48f, Half = 24f, Pitch = 60f, CurbH = 0.15f;

        // [row, col]; row 0 is the south edge, col 0 the west edge
        static readonly string[,] Layout =
        {
            { "parking", "offices", "school", "houses" },
            { "houses", "plaza", "skatepark", "warehouse" },
            { "ditch", "park", "offices", "houses" },
            { "offices", "towers", "offices", "houses" },
        };

        static System.Random rng;

        /// <summary>Restarts the random choices (tree shapes, benches ...), so a map comes out the same every time.</summary>
        internal static void Seed(int seed) => rng = new System.Random(seed);

        internal static Vector3 BlockCenter(int col, int row) => new Vector3(-90f + Pitch * col, 0f, -90f + Pitch * row);

        internal static T Pick<T>(T[] items) => items[rng.Next(items.Length)];
        internal static float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public static City Build()
        {
            rng = new System.Random(1234);
            var city = new City();
            var root = new GameObject("City").transform;
            city.Root = root;

            Ground(root);
            RoadMarkings(root);
            Perimeter(root);

            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 4; col++)
                {
                    var b = new GameObject("Block " + Layout[row, col] + " " + col + "," + row).transform;
                    b.SetParent(root, false);
                    b.localPosition = BlockCenter(col, row);
                    switch (Layout[row, col])
                    {
                        case "parking": Parking(b, city); break;
                        case "school": School(b, city); break;
                        case "plaza": Plaza(b, city); break;
                        case "skatepark": Skatepark(b, city); break;
                        case "warehouse": Warehouse(b, city); break;
                        case "ditch": Ditch(b, city); break;
                        case "park": Park(b); break;
                        case "towers": Offices(b, true); break;
                        case "houses": Houses(b); break;
                        default: Offices(b, false); break;
                    }
                }
            Hill(root, city);

            StaticBatchingUtility.Combine(root.gameObject);
            return city;
        }

        // ------------------------------------------------------------------ streets

        static void Ground(Transform root)
        {
            Shapes.Box(root, "Ground", new Vector3(0f, -0.5f, 20f), new Vector3(420f, 1f, 460f), Palette.Asphalt, 0f, true, 0.05f);
        }

        static bool NearCrossing(float v)
        {
            for (int k = 0; k < 5; k++)
                if (Mathf.Abs(v - (-120f + Pitch * k)) < 7.5f) return true;
            return false;
        }

        internal static void RoadMarkings(Transform root)
        {
            var t = new GameObject("Road markings").transform;
            t.SetParent(root, false);
            for (int k = 0; k < 5; k++)
            {
                float c = -120f + Pitch * k;
                for (float s = -126f; s < 126f; s += 6f)
                {
                    float mid = s + 1.5f;
                    if (NearCrossing(mid)) continue;
                    Shapes.Paint(t, "Dash", new Vector3(c, 0.003f, mid), 0.15f, 3f, Palette.YellowLine);
                    Shapes.Paint(t, "Dash", new Vector3(mid, 0.003f, c), 3f, 0.15f, Palette.YellowLine);
                }
            }

            // zebra crossings on every side of every junction
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 5; j++)
                {
                    float cx = -120f + Pitch * i, cz = -120f + Pitch * j;
                    for (int side = -1; side <= 1; side += 2)
                        for (float o = -4.5f; o <= 4.6f; o += 1.5f)
                        {
                            Shapes.Paint(t, "Crossing", new Vector3(cx + o, 0.003f, cz + side * 8.2f), 0.6f, 2.6f, Palette.WhiteLine);
                            Shapes.Paint(t, "Crossing", new Vector3(cx + side * 8.2f, 0.003f, cz + o), 2.6f, 0.6f, Palette.WhiteLine);
                        }
                }
        }

        static void Perimeter(Transform root)
        {
            var t = new GameObject("City wall").transform;
            t.SetParent(root, false);
            float e = 133f, h = 4f, gap = 7f, seg = e - gap;
            Shapes.Box(t, "Wall W", new Vector3(-e, h * 0.5f, 0f), new Vector3(1f, h, e * 2f + 1f), Palette.Concrete);
            Shapes.Box(t, "Wall E", new Vector3(e, h * 0.5f, 0f), new Vector3(1f, h, e * 2f + 1f), Palette.Concrete);
            Shapes.Box(t, "Wall S", new Vector3(0f, h * 0.5f, -e), new Vector3(e * 2f + 1f, h, 1f), Palette.Concrete);
            // the north wall has a gap where the hill road leaves town
            Shapes.Box(t, "Wall N1", new Vector3(-(gap + seg * 0.5f), h * 0.5f, e), new Vector3(seg, h, 1f), Palette.Concrete);
            Shapes.Box(t, "Wall N2", new Vector3(gap + seg * 0.5f, h * 0.5f, e), new Vector3(seg, h, 1f), Palette.Concrete);
        }

        // ------------------------------------------------------------------ street furniture

        internal static void Sidewalk(Transform b, Color color)
        {
            Shapes.Box(b, "Sidewalk", new Vector3(0f, CurbH * 0.5f, 0f), new Vector3(BlockSize, CurbH, BlockSize), color, 0f, true, 0.08f);
            float e = Half - 0.12f, a = Half - 0.6f;
            GrindRail.Add(b, new Vector3(-a, CurbH, -e), new Vector3(a, CurbH, -e), "Curb");
            GrindRail.Add(b, new Vector3(-a, CurbH, e), new Vector3(a, CurbH, e), "Curb");
            GrindRail.Add(b, new Vector3(-e, CurbH, -a), new Vector3(-e, CurbH, a), "Curb");
            GrindRail.Add(b, new Vector3(e, CurbH, -a), new Vector3(e, CurbH, a), "Curb");
            // a darker band along the curb
            Shapes.Paint(b, "Curb band", new Vector3(0f, CurbH + 0.003f, -Half + 0.2f), BlockSize, 0.4f, Palette.CurbEdge);
            Shapes.Paint(b, "Curb band", new Vector3(0f, CurbH + 0.003f, Half - 0.2f), BlockSize, 0.4f, Palette.CurbEdge);
            Shapes.Paint(b, "Curb band", new Vector3(-Half + 0.2f, CurbH + 0.003f, 0f), 0.4f, BlockSize, Palette.CurbEdge);
            Shapes.Paint(b, "Curb band", new Vector3(Half - 0.2f, CurbH + 0.003f, 0f), 0.4f, BlockSize, Palette.CurbEdge);
        }

        internal static void Building(Transform b, float x, float z, float sx, float sz, float baseY, float height, Color color)
        {
            Shapes.Block(b, "Building", x, z, sx, sz, baseY, height, color);
            // a stone plinth along the street
            Shapes.Box(b, "Plinth", new Vector3(x, baseY + 0.4f, z), new Vector3(sx + 0.08f, 0.8f, sz + 0.08f), Palette.Granite, 0f, false, 0.3f);
            if (height > 24f)
            {
                // a downtown glass tower: windows nearly floor to floor, thin bands of wall between, a glass lobby
                for (float y = baseY + 1f; y + 2.5f < baseY + height - 0.6f; y += 3.5f)
                    Shapes.Box(b, "Windows", new Vector3(x, y + 1.25f, z), new Vector3(sx + 0.1f, 2.5f, sz + 0.1f), Palette.Window, 0f, false, 0.7f);
            }
            else
            {
                for (float y = baseY + 2.6f; y < baseY + height - 1.2f; y += 3.5f)
                    Shapes.Box(b, "Windows", new Vector3(x, y + 0.65f, z), new Vector3(sx + 0.1f, 1.3f, sz + 0.1f), Palette.Window, 0f, false, 0.7f);
            }
            Shapes.Box(b, "Roof edge", new Vector3(x, baseY + height + 0.2f, z), new Vector3(sx + 0.3f, 0.4f, sz + 0.3f), Palette.Roof, 0f, false);
        }

        /// <summary>A grindable box (bench, ledge, curb block) standing on pos.</summary>
        internal static void Ledge(Transform b, Vector3 pos, float yaw, float length, float width, float height, Color color)
        {
            Shapes.Box(b, "Ledge", pos + Vector3.up * (height * 0.5f), new Vector3(width, height, length), color, yaw);
            Vector3 d = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (length * 0.5f - 0.1f);
            Vector3 top = pos + Vector3.up * height;
            GrindRail.Add(b, top - d, top + d, "Ledge");
            Shapes.Box(b, "Ledge edge", top + Vector3.up * 0.004f, new Vector3(width + 0.02f, 0.01f, length), Palette.Metal, yaw, false, 0.6f);
        }

        internal static void Bench(Transform b, Vector3 pos, float yaw, float length = 2.4f)
        {
            Ledge(b, pos, yaw, length, 0.55f, 0.45f, Palette.Wood);
        }

        internal static void FlatRail(Transform b, Vector3 a, Vector3 c, float height)
        {
            Vector3 up = Vector3.up * height;
            Shapes.Bar(b, "Rail", a + up, c + up, 0.06f, Palette.Metal);
            int posts = Mathf.Max(2, Mathf.CeilToInt((c - a).magnitude / 3.5f) + 1);
            for (int i = 0; i < posts; i++)
            {
                Vector3 p = Vector3.Lerp(a, c, i / (float)(posts - 1));
                Shapes.Bar(b, "Post", p, p + up, 0.05f, Palette.DarkMetal);
            }
            GrindRail.Add(b, a + up + Vector3.up * 0.03f, c + up + Vector3.up * 0.03f, "Rail");
        }

        /// <summary>A sloped rail; posts drop <paramref name="postHeight"/> below it (to the steps).</summary>
        internal static void Handrail(Transform b, Vector3 top, Vector3 bottom, float postHeight)
        {
            Shapes.Bar(b, "Handrail", top, bottom, 0.06f, Palette.Metal);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = Vector3.Lerp(top, bottom, i / 2f);
                Shapes.Bar(b, "Post", p - Vector3.up * postHeight, p, 0.05f, Palette.DarkMetal);
            }
            GrindRail.Add(b, top + Vector3.up * 0.03f, bottom + Vector3.up * 0.03f, "Rail");
        }

        /// <summary>Steps going down from topEdge (its centre, at the top height) toward local -Z.</summary>
        internal static void Stairs(Transform b, Vector3 topEdge, float yaw, float width, float rise, float run, float baseY, Color color)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 20; i++)
            {
                float top = topEdge.y - rise * (i + 1);
                if (top <= baseY + 0.01f) break;
                Vector3 c = topEdge + q * new Vector3(0f, 0f, -run * (i + 0.5f));
                c.y = baseY + (top - baseY) * 0.5f;
                Shapes.Box(b, "Step", c, new Vector3(width, top - baseY, run), color, yaw);
            }
        }

        internal static void Planter(Transform b, Vector3 pos, float size, float height, bool tree)
        {
            Shapes.Box(b, "Planter", pos + Vector3.up * (height * 0.5f), new Vector3(size, height, size), Palette.LightGranite);
            Shapes.Box(b, "Soil", pos + Vector3.up * (height + 0.005f), new Vector3(size - 0.4f, 0.02f, size - 0.4f), Palette.Grass, 0f, false);
            float e = size * 0.5f - 0.12f, a = size * 0.5f - 0.25f, y = height;
            GrindRail.Add(b, pos + new Vector3(-a, y, -e), pos + new Vector3(a, y, -e), "Ledge");
            GrindRail.Add(b, pos + new Vector3(-a, y, e), pos + new Vector3(a, y, e), "Ledge");
            GrindRail.Add(b, pos + new Vector3(-e, y, -a), pos + new Vector3(-e, y, a), "Ledge");
            GrindRail.Add(b, pos + new Vector3(e, y, -a), pos + new Vector3(e, y, a), "Ledge");
            if (tree) Tree(b, pos + Vector3.up * height, 0.8f);
        }

        internal static void Tree(Transform b, Vector3 basePos, float scale)
        {
            Shapes.Bar(b, "Trunk", basePos, basePos + Vector3.up * (2.4f * scale), 0.3f * scale, Palette.Trunk);
            // a crown of a few overlapping clumps, so it isn't a perfect ball
            Shapes.Visual(b, "Leaves", Shapes.Sphere, Palette.Leaves, basePos + Vector3.up * (3.3f * scale),
                Quaternion.identity, new Vector3(2.6f, 2.3f, 2.6f) * scale, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + Range(-25f, 25f);
                Vector3 off = Quaternion.Euler(0f, a, 0f) * new Vector3(0.85f, Range(0.1f, 0.7f), 0f) * scale;
                Shapes.Visual(b, "Leaves", Shapes.Sphere, i % 2 == 0 ? Palette.LeavesLight : Palette.Leaves,
                    basePos + Vector3.up * (3.3f * scale) + off, Quaternion.identity, Vector3.one * (Range(1.4f, 1.9f) * scale), 0.05f);
            }
        }

        internal static void LightPole(Transform b, Vector3 pos)
        {
            Shapes.Bar(b, "Pole", pos, pos + Vector3.up * 5.5f, 0.16f, Palette.DarkMetal);
            Shapes.Box(b, "Lamp", pos + new Vector3(0f, 5.6f, 0f), new Vector3(0.5f, 0.2f, 0.5f), Palette.Lamp, 0f, false);
        }

        internal static void Car(Transform b, Vector3 pos, float yaw, Color color)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Shapes.Box(b, "Car", pos + Vector3.up * 0.6f, new Vector3(1.8f, 0.8f, 4.3f), color, yaw, true, 0.6f);
            Shapes.Box(b, "Car cabin", pos + Vector3.up * 1.3f + q * new Vector3(0f, 0f, -0.2f), new Vector3(1.6f, 0.6f, 2.2f), Palette.Window, yaw, true, 0.7f);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Shapes.Visual(b, "Wheel", Shapes.Cylinder, Palette.DarkMetal, pos + q * new Vector3(0.85f * i, 0.33f, 1.35f * j),
                        q * Quaternion.Euler(0f, 0f, 90f), new Vector3(0.66f, 0.12f, 0.66f));
        }

        internal static void PicnicTable(Transform b, Vector3 pos)
        {
            Ledge(b, pos + Vector3.up * 0.67f, 90f, 2.0f, 0.9f, 0.08f, Palette.Wood);
            Shapes.Box(b, "Table legs", pos + Vector3.up * 0.335f, new Vector3(1.6f, 0.67f, 0.12f), Palette.DarkMetal);
            Shapes.Box(b, "Seat", pos + new Vector3(0f, 0.43f, 0.65f), new Vector3(2.0f, 0.06f, 0.3f), Palette.Wood);
            Shapes.Box(b, "Seat", pos + new Vector3(0f, 0.43f, -0.65f), new Vector3(2.0f, 0.06f, 0.3f), Palette.Wood);
        }

        internal static void Fountain(Transform b, Vector3 pos)
        {
            var basin = Shapes.Visual(b, "Fountain", Shapes.Cylinder, Palette.LightGranite, pos + Vector3.up * 0.25f,
                Quaternion.identity, new Vector3(5f, 0.25f, 5f));
            basin.AddComponent<MeshCollider>().sharedMesh = Shapes.Cylinder;
            Shapes.Visual(b, "Water", Shapes.Cylinder, Palette.Water, pos + Vector3.up * 0.46f, Quaternion.identity,
                new Vector3(4.4f, 0.03f, 4.4f), 0.8f, false);
        }

        internal static void StreetFurniture(Transform b)
        {
            for (int side = 0; side < 4; side++)
            {
                float yaw = side * 90f;
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                LightPole(b, q * new Vector3(-12f, CurbH, -Half + 1.0f));
                LightPole(b, q * new Vector3(12f, CurbH, -Half + 1.0f));
                if (rng.NextDouble() < 0.85) Bench(b, q * new Vector3(Range(-9f, 9f), CurbH, -Half + 2.7f), yaw + 90f);
                if (rng.NextDouble() < 0.35)
                    Planter(b, q * new Vector3(rng.NextDouble() < 0.5 ? -17f : 17f, CurbH, -Half + 3.0f), 1.6f, 0.5f, false);
            }
        }

        // ------------------------------------------------------------------ ordinary blocks

        static void Offices(Transform b, bool tall)
        {
            Sidewalk(b, Palette.Sidewalk);
            for (int qx = -1; qx <= 1; qx += 2)
                for (int qz = -1; qz <= 1; qz += 2)
                {
                    float h = tall ? 30f + rng.Next(0, 8) * 5f : 9f + rng.Next(0, 7) * 3.5f;
                    Building(b, qx * 11.2f, qz * 11.2f, 16.5f, 16.5f, CurbH, h, Pick(Palette.Buildings));
                }
            StreetFurniture(b);
            Entrance(b, rng.NextDouble() < 0.5 ? -11.2f : 11.2f, -19.45f);
        }

        // Steps with a handrail in front of a building's south face.
        static void Entrance(Transform b, float x, float faceZ)
        {
            float top = CurbH + 0.6f;
            Shapes.Block(b, "Entrance", x, faceZ - 0.75f, 6f, 1.5f, CurbH, 0.6f, Palette.LightGranite);
            Stairs(b, new Vector3(x, top, faceZ - 1.5f), 0f, 6f, 0.2f, 0.4f, CurbH, Palette.LightGranite);
            Handrail(b, new Vector3(x, top + 0.85f, faceZ - 1.3f), new Vector3(x, CurbH + 0.85f, faceZ - 2.5f), 0.85f);
        }

        static void Houses(Transform b)
        {
            Sidewalk(b, Palette.Sidewalk);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 2; j++)
                {
                    float x = -14f + i * 14f, z = j == 0 ? -10f : 10f;
                    float w = Range(8.5f, 10.5f), d = 8f, h = 4.5f + rng.Next(0, 3) * 2.5f;
                    Shapes.Block(b, "House", x, z, w, d, CurbH, h, Pick(Palette.Houses));
                    float s = d / Mathf.Sqrt(2f);
                    Shapes.BoxR(b, "Roof", new Vector3(x, CurbH + h, z), new Vector3(w + 0.5f, s, s), Quaternion.Euler(45f, 0f, 0f),
                        Palette.Roof, false);
                    // a little driveway bank in front of some houses
                    if (rng.NextDouble() < 0.4)
                    {
                        float fz = j == 0 ? z - d * 0.5f - 2.2f : z + d * 0.5f + 2.2f;
                        Shapes.Wedge(b, "Driveway bank", new Vector3(x + 2.5f, CurbH, fz), j == 0 ? 0f : 180f, 3f, 2.2f, 0.5f, Palette.Concrete);
                    }
                }
            StreetFurniture(b);
        }

        // ------------------------------------------------------------------ special blocks

        static void Skatepark(Transform b, City city)
        {
            float g = 0.02f;
            Shapes.Box(b, "Park slab", new Vector3(0f, g * 0.5f, 0f), new Vector3(BlockSize, g, BlockSize), Palette.ParkConcrete, 0f, true, 0.12f);

            // a big quarter pipe along the north side, smaller ones east and west
            Shapes.QuarterPipe(b, "Vert ramp", new Vector3(0f, g, 13.5f), 0f, 16f, 3.2f, 88f, 3.5f, Palette.Ramp, Palette.RampDeck);
            Shapes.QuarterPipe(b, "Quarter pipe W", new Vector3(-13.5f, g, 2f), -90f, 12f, 2.8f, 72f, 2.5f, Palette.Ramp, Palette.RampDeck);
            Shapes.QuarterPipe(b, "Quarter pipe E", new Vector3(13.5f, g, 2f), 90f, 12f, 2.8f, 72f, 2.5f, Palette.Ramp, Palette.RampDeck);

            // funbox: banks both ends, grindable edges, and a rail down one side
            float ft = g + 0.8f;
            Shapes.Block(b, "Funbox", 0f, -2f, 4f, 5f, g, 0.8f, Palette.Ramp);
            Shapes.Wedge(b, "Funbox bank N", new Vector3(0f, g, 3.5f), 180f, 4f, 3f, 0.8f, Palette.Ramp);
            Shapes.Wedge(b, "Funbox bank S", new Vector3(0f, g, -7.5f), 0f, 4f, 3f, 0.8f, Palette.Ramp);
            GrindRail.Add(b, new Vector3(-1.95f, ft, -4.3f), new Vector3(-1.95f, ft, 0.3f), "Ledge");
            GrindRail.Add(b, new Vector3(1.95f, ft, -4.3f), new Vector3(1.95f, ft, 0.3f), "Ledge");
            Shapes.Box(b, "Funbox edge", new Vector3(-1.98f, ft, -2f), new Vector3(0.06f, 0.06f, 5f), Palette.Metal, 0f, false, 0.6f);
            Shapes.Box(b, "Funbox edge", new Vector3(1.98f, ft, -2f), new Vector3(0.06f, 0.06f, 5f), Palette.Metal, 0f, false, 0.6f);
            Vector3 hrTop = new Vector3(3.2f, ft + 0.4f, 0.4f), hrBottom = new Vector3(3.2f, g + 0.4f, 3.6f);
            Shapes.Bar(b, "Hubba rail", hrTop, hrBottom, 0.06f, Palette.Metal);
            Shapes.Bar(b, "Post", new Vector3(3.2f, g, 0.4f), hrTop, 0.05f, Palette.DarkMetal);
            Shapes.Bar(b, "Post", new Vector3(3.2f, g, 3.6f), hrBottom, 0.05f, Palette.DarkMetal);
            GrindRail.Add(b, hrTop + Vector3.up * 0.03f, hrBottom + Vector3.up * 0.03f, "Rail");

            FlatRail(b, new Vector3(-8f, g, -11.5f), new Vector3(-8f, g, -4.5f), 0.42f);
            Ledge(b, new Vector3(8f, g, -8f), 0f, 7f, 0.8f, 0.42f, Palette.Ramp);
            Shapes.Block(b, "Manual pad", -8f, 7f, 2.5f, 5f, g, 0.25f, Palette.Ramp);
            Shapes.QuarterPipe(b, "Kicker", new Vector3(0f, g, -15f), 0f, 2.8f, 3.4f, 30f, 0f, Palette.Ramp, Palette.RampDeck, false);
            Shapes.QuarterPipe(b, "Kicker E", new Vector3(5f, g, 6f), 90f, 2.6f, 3.2f, 28f, 0f, Palette.Ramp, Palette.RampDeck, false);

            // the skatepark is where you start
            city.Spots.Insert(0, new City.Spot { Name = "Skatepark", Position = b.TransformPoint(new Vector3(-4f, 0.08f, -21f)), Yaw = 0f });
        }

        static void Plaza(Transform b, City city)
        {
            Sidewalk(b, Palette.LightGranite);
            float top = CurbH + 1.4f;
            // upper plaza with a tower behind it
            Shapes.Block(b, "Upper plaza", 0f, 12f, 40f, 16f, CurbH, 1.4f, Palette.Granite);
            Building(b, 0f, 17f, 32f, 6f, top, 26f, Palette.Buildings[1]);

            // the big stair set: seven steps, two handrails and a hubba ledge
            Stairs(b, new Vector3(1f, top, 4f), 0f, 12f, 0.2f, 0.42f, CurbH, Palette.LightGranite);
            float bottomZ = 4f - 0.42f * 6f - 0.3f;
            Handrail(b, new Vector3(-4.6f, top + 0.85f, 4.25f), new Vector3(-4.6f, CurbH + 0.85f, bottomZ), 0.85f);
            Handrail(b, new Vector3(1f, top + 0.85f, 4.25f), new Vector3(1f, CurbH + 0.85f, bottomZ), 0.85f);
            Vector3 ha = new Vector3(6.5f, top + 0.5f, 4.3f), hb = new Vector3(6.5f, CurbH + 0.5f, bottomZ);
            Shapes.SlopedBox(b, "Hubba", ha, hb, 1.0f, 0.6f, Palette.LightGranite);
            GrindRail.Add(b, ha, hb, "Ledge");

            // the edge of the upper plaza is a ledge with a drop; a bank leads up to it
            GrindRail.Add(b, new Vector3(-10.6f, top, 4.08f), new Vector3(-5.6f, top, 4.08f), "Ledge");
            GrindRail.Add(b, new Vector3(7.6f, top, 4.08f), new Vector3(19.5f, top, 4.08f), "Ledge");
            Shapes.Box(b, "Plaza edge", new Vector3(4.5f, top, 4.02f), new Vector3(30f, 0.05f, 0.05f), Palette.Metal, 0f, false, 0.6f);
            Shapes.Wedge(b, "Plaza bank", new Vector3(-15f, CurbH, -3f), 0f, 8f, 7f, 1.4f, Palette.Granite);

            // lower plaza
            Ledge(b, new Vector3(-12f, CurbH, -8f), 0f, 8f, 1.0f, 0.5f, Palette.LightGranite);
            Ledge(b, new Vector3(13f, CurbH, -8f), 0f, 8f, 1.0f, 0.5f, Palette.LightGranite);
            Shapes.Block(b, "Manual pad", 0f, -12f, 6f, 2.6f, CurbH, 0.3f, Palette.LightGranite);
            GrindRail.Add(b, new Vector3(-2.8f, CurbH + 0.3f, -13.2f), new Vector3(2.8f, CurbH + 0.3f, -13.2f), "Ledge");
            GrindRail.Add(b, new Vector3(-2.8f, CurbH + 0.3f, -10.8f), new Vector3(2.8f, CurbH + 0.3f, -10.8f), "Ledge");
            Planter(b, new Vector3(13f, CurbH, -18f), 3.2f, 0.6f, true);
            Fountain(b, new Vector3(-12f, CurbH, -18f));
            LightPole(b, new Vector3(-20f, CurbH, -21f));
            LightPole(b, new Vector3(20f, CurbH, -21f));

            city.AddSpot("Plaza", b.TransformPoint(new Vector3(1f, top + 0.05f, 10f)), 180f);
        }

        static void School(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            Building(b, 0f, 15f, 40f, 14f, CurbH, 11f, Palette.Brick);
            float top = CurbH + 1.0f;
            Shapes.Block(b, "Entrance", 0f, 5f, 24f, 6f, CurbH, 1.0f, Palette.LightGranite);
            Stairs(b, new Vector3(0f, top, 2f), 0f, 8f, 0.2f, 0.42f, CurbH, Palette.LightGranite);
            Handrail(b, new Vector3(0f, top + 0.85f, 2.25f), new Vector3(0f, CurbH + 0.85f, 2f - 0.42f * 4f - 0.25f), 0.85f);
            GrindRail.Add(b, new Vector3(-11.6f, top, 2.08f), new Vector3(-4.4f, top, 2.08f), "Ledge");
            GrindRail.Add(b, new Vector3(4.4f, top, 2.08f), new Vector3(11.6f, top, 2.08f), "Ledge");
            Shapes.Wedge(b, "Entrance bank", new Vector3(18f, CurbH, 5f), -90f, 6f, 6f, 1.0f, Palette.Concrete);

            Bench(b, new Vector3(-10f, CurbH, -8f), 90f, 3f);
            Bench(b, new Vector3(10f, CurbH, -8f), 90f, 3f);
            Planter(b, new Vector3(-15f, CurbH, -15f), 3f, 0.7f, true);
            Planter(b, new Vector3(-9f, CurbH, -15f), 3f, 0.7f, true);   // a gap to ollie between the planters
            PicnicTable(b, new Vector3(10f, CurbH, -15f));
            PicnicTable(b, new Vector3(15f, CurbH, -15f));
            LightPole(b, new Vector3(-20f, CurbH, -21f));
            LightPole(b, new Vector3(20f, CurbH, -21f));

            // far enough from the building that the low camera fits behind the rider
            city.AddSpot("School", b.TransformPoint(new Vector3(0f, top + 0.05f, 5f)), 180f);
        }

        static void Parking(Transform b, City city)
        {
            for (int i = -1; i <= 1; i++)
            {
                float z = i * 14f;
                Shapes.Block(b, "Island", -4f, z, 24f, 1.4f, 0f, 0.3f, Palette.Sidewalk);
                Shapes.Box(b, "Island grass", new Vector3(-4f, 0.305f, z), new Vector3(23.4f, 0.01f, 0.9f), Palette.Grass, 0f, false);
                GrindRail.Add(b, new Vector3(-15.6f, 0.3f, z - 0.62f), new Vector3(7.6f, 0.3f, z - 0.62f), "Curb");
                GrindRail.Add(b, new Vector3(-15.6f, 0.3f, z + 0.62f), new Vector3(7.6f, 0.3f, z + 0.62f), "Curb");
                LightPole(b, new Vector3(-15f, 0.3f, z));
                LightPole(b, new Vector3(7f, 0.3f, z));
                for (int k = 0; k < 8; k++)
                {
                    float x = -16f + k * 3f;
                    Shapes.Paint(b, "Parking line", new Vector3(x, 0.003f, z - 3.4f), 0.12f, 5f, Palette.WhiteLine);
                    Shapes.Paint(b, "Parking line", new Vector3(x, 0.003f, z + 3.4f), 0.12f, 5f, Palette.WhiteLine);
                }
            }
            Car(b, new Vector3(-11.5f, 0f, -10.4f), 0f, Palette.Cars[0]);
            Car(b, new Vector3(-2.5f, 0f, -10.4f), 0f, Palette.Cars[1]);
            Car(b, new Vector3(3.5f, 0f, 3.6f), 0f, Palette.Cars[2]);
            Car(b, new Vector3(-8.5f, 0f, 10.4f), 0f, Palette.Cars[3]);
            Car(b, new Vector3(-14.5f, 0f, -3.6f), 0f, Palette.Cars[4]);

            // loading dock: a long ledge with a drop, and a bank up to it
            Building(b, -6f, 19.5f, 32f, 7f, 0f, 9f, Palette.Buildings[6]);
            Shapes.Block(b, "Dock", -6f, 14f, 32f, 4f, 0f, 1.1f, Palette.Concrete);
            Shapes.Box(b, "Dock edge", new Vector3(-6f, 1.1f, 12.02f), new Vector3(32f, 0.06f, 0.06f), Palette.Metal, 0f, false, 0.6f);
            GrindRail.Add(b, new Vector3(-21.5f, 1.1f, 12.08f), new Vector3(9.5f, 1.1f, 12.08f), "Ledge");
            Shapes.Wedge(b, "Dock bank", new Vector3(16f, 0f, 14f), -90f, 4f, 6f, 1.1f, Palette.Concrete);

            city.AddSpot("Parking lot", b.TransformPoint(new Vector3(0f, 0.05f, -21f)), 0f);
        }

        static void Warehouse(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            Building(b, 0f, 12f, 36f, 16f, CurbH, 12f, Palette.WarehouseWall);
            float top = CurbH + 1.1f;
            Shapes.Block(b, "Dock", 0f, 2f, 36f, 4f, CurbH, 1.1f, Palette.Concrete);
            Shapes.Box(b, "Dock edge", new Vector3(0f, top, 0.02f), new Vector3(36f, 0.06f, 0.06f), Palette.Metal, 0f, false, 0.6f);
            GrindRail.Add(b, new Vector3(-17.6f, top, 0.08f), new Vector3(17.6f, top, 0.08f), "Ledge");
            Shapes.Wedge(b, "Dock bank", new Vector3(-23f, CurbH, 2f), 90f, 4f, 5f, 1.1f, Palette.Concrete);

            FlatRail(b, new Vector3(-16f, CurbH, -10f), new Vector3(16f, CurbH, -10f), 0.5f);
            Shapes.QuarterPipe(b, "Kicker", new Vector3(-14f, CurbH, -17f), 90f, 2.6f, 3f, 30f, 0f, Palette.Ramp, Palette.RampDeck, false);
            Shapes.Block(b, "Dumpster", -7.5f, -17f, 1.4f, 2.2f, CurbH, 1.1f, new Color(0.2f, 0.35f, 0.25f));
            for (int i = 0; i < 4; i++)
                Shapes.Block(b, "Crate", 10f + (i % 2) * 1.3f, -17f + (i / 2) * 1.3f, 1.2f, 1.2f, CurbH, 1.2f, Palette.Wood);

            city.AddSpot("Warehouse dock", b.TransformPoint(new Vector3(-12f, top + 0.05f, 2f)), 90f);
        }

        static void Ditch(Transform b, City city)
        {
            float r = 6f, ang = 40f;
            Shapes.QuarterPipeSize(r, ang, out float lz, out float ly);
            Shapes.QuarterPipe(b, "Ditch bank W", new Vector3(-2.5f, 0f, 0f), -90f, BlockSize, r, ang, 0f, Palette.Concrete, Palette.Concrete, false);
            Shapes.QuarterPipe(b, "Ditch bank E", new Vector3(2.5f, 0f, 0f), 90f, BlockSize, r, ang, 0f, Palette.Concrete, Palette.Concrete, false);
            float inner = 2.5f + lz, w = Half - inner;
            Shapes.Block(b, "Ditch top W", -(inner + w * 0.5f), 0f, w, BlockSize, 0f, ly, Palette.Sidewalk);
            Shapes.Block(b, "Ditch top E", inner + w * 0.5f, 0f, w, BlockSize, 0f, ly, Palette.Sidewalk);
            GrindRail.Add(b, new Vector3(-inner - 0.08f, ly, -Half + 0.5f), new Vector3(-inner - 0.08f, ly, Half - 0.5f), "Ledge");
            GrindRail.Add(b, new Vector3(inner + 0.08f, ly, -Half + 0.5f), new Vector3(inner + 0.08f, ly, Half - 0.5f), "Ledge");
            Shapes.Paint(b, "Water stain", new Vector3(0f, 0.004f, 0f), 2.4f, BlockSize, new Color(0.3f, 0.36f, 0.36f));

            // banks up from the streets on both sides
            Shapes.Wedge(b, "Street bank W", new Vector3(-Half - 4.5f, 0f, 0f), 90f, 10f, 4.5f, ly, Palette.Concrete);
            Shapes.Wedge(b, "Street bank E", new Vector3(Half + 4.5f, 0f, 0f), -90f, 10f, 4.5f, ly, Palette.Concrete);

            Ledge(b, new Vector3(-15f, ly, 8f), 0f, 8f, 0.9f, 0.45f, Palette.LightGranite);
            FlatRail(b, new Vector3(15f, ly, -12f), new Vector3(15f, ly, -2f), 0.45f);
            Bench(b, new Vector3(-15f, ly, -10f), 0f);
            Tree(b, new Vector3(18f, ly, 12f), 1f);
            Tree(b, new Vector3(-19f, ly, -18f), 1.1f);

            city.AddSpot("Ditch", b.TransformPoint(new Vector3(0f, 0.05f, -28f)), 0f);
        }

        static void Park(Transform b)
        {
            Sidewalk(b, Palette.Grass);
            Shapes.Paint(b, "Path", new Vector3(0f, CurbH + 0.003f, 0f), 5f, BlockSize - 1f, Palette.ParkConcrete);
            Shapes.Paint(b, "Path", new Vector3(0f, CurbH + 0.003f, 0f), BlockSize - 1f, 5f, Palette.ParkConcrete);

            for (int i = 0, tries = 0; i < 14 && tries < 200; tries++)
            {
                float x = Range(-21f, 21f), z = Range(-21f, 21f);
                if (Mathf.Abs(x) < 4.5f || Mathf.Abs(z) < 4.5f) continue;   // keep the paths clear
                if (x > 1f && z > 5f) continue;                             // the terrace and its bank
                Tree(b, new Vector3(x, CurbH, z), Range(0.8f, 1.2f));
                i++;
            }

            FlatRail(b, new Vector3(-18f, CurbH, 3.2f), new Vector3(-4f, CurbH, 3.2f), 0.5f);
            Bench(b, new Vector3(-10f, CurbH, -3.4f), 90f);
            Bench(b, new Vector3(3.4f, CurbH, -12f), 0f);

            // a terrace with three steps and a handrail
            float top = CurbH + 0.6f;
            Shapes.Block(b, "Terrace", 15f, 14f, 14f, 12f, CurbH, 0.6f, Palette.LightGranite);
            Stairs(b, new Vector3(15f, top, 8f), 0f, 6f, 0.2f, 0.4f, CurbH, Palette.LightGranite);
            Handrail(b, new Vector3(15f, top + 0.85f, 8.25f), new Vector3(15f, CurbH + 0.85f, 8f - 0.8f - 0.25f), 0.85f);
            GrindRail.Add(b, new Vector3(8.4f, top, 7.92f), new Vector3(11.6f, top, 7.92f), "Ledge");
            GrindRail.Add(b, new Vector3(18.4f, top, 7.92f), new Vector3(21.6f, top, 7.92f), "Ledge");
            Shapes.Wedge(b, "Terrace bank", new Vector3(3f, CurbH, 14f), 90f, 6f, 5f, 0.6f, Palette.LightGranite);
        }

        // ------------------------------------------------------------------ the hill

        static void Hill(Transform root, City city)
        {
            var t = new GameObject("Hill").transform;
            t.SetParent(root, false);
            float z0 = 126f, len = 80f, h = 12f;
            float slope = Mathf.Atan2(h, len) * Mathf.Rad2Deg;

            Shapes.Wedge(t, "Hill road", new Vector3(0f, 0f, z0), 0f, 12f, len, h, Palette.Asphalt);
            for (float s = 3f; s < len - 3f; s += 6f)
                Shapes.Visual(t, "Dash", Shapes.Cube, Palette.YellowLine, new Vector3(0f, h * s / len + 0.004f, z0 + s),
                    Quaternion.Euler(-slope, 0f, 0f), new Vector3(0.15f, 0.004f, 3f), 0.05f, false);

            // barriers along both sides; their tops are long downhill ledges
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = new Vector3(side * 5.8f, 0.6f, z0), c = new Vector3(side * 5.8f, h + 0.6f, z0 + len);
                Shapes.SlopedBox(t, "Barrier", a, c, 0.4f, 0.6f, Palette.Concrete);
                Vector3 d = (c - a).normalized * 0.6f;
                GrindRail.Add(t, a + d, c - d, "Ledge");
            }

            // the hilltop: a big open deck with low walls, a ledge, a rail and a quarter pipe
            float zt = z0 + len;
            Shapes.Block(t, "Hilltop", 0f, zt + 22f, 60f, 44f, 0f, h, Palette.Concrete);
            float wall = 1.0f, wy = h + wall;
            Shapes.Block(t, "Wall N", 0f, zt + 43.75f, 60f, 0.5f, h, wall, Palette.LightGranite);
            Shapes.Block(t, "Wall W", -29.75f, zt + 22f, 0.5f, 44f, h, wall, Palette.LightGranite);
            Shapes.Block(t, "Wall E", 29.75f, zt + 22f, 0.5f, 44f, h, wall, Palette.LightGranite);
            Shapes.Block(t, "Wall S1", -18.25f, zt + 0.25f, 23.5f, 0.5f, h, wall, Palette.LightGranite);
            Shapes.Block(t, "Wall S2", 18.25f, zt + 0.25f, 23.5f, 0.5f, h, wall, Palette.LightGranite);
            GrindRail.Add(t, new Vector3(-29f, wy, zt + 43.75f), new Vector3(29f, wy, zt + 43.75f), "Ledge");
            GrindRail.Add(t, new Vector3(-29.75f, wy, zt + 1f), new Vector3(-29.75f, wy, zt + 43f), "Ledge");
            GrindRail.Add(t, new Vector3(29.75f, wy, zt + 1f), new Vector3(29.75f, wy, zt + 43f), "Ledge");
            GrindRail.Add(t, new Vector3(-29.5f, wy, zt + 0.25f), new Vector3(-7f, wy, zt + 0.25f), "Ledge");
            GrindRail.Add(t, new Vector3(7f, wy, zt + 0.25f), new Vector3(29.5f, wy, zt + 0.25f), "Ledge");

            Ledge(t, new Vector3(-14f, h, zt + 18f), 0f, 8f, 0.9f, 0.5f, Palette.LightGranite);
            FlatRail(t, new Vector3(14f, h, zt + 14f), new Vector3(14f, h, zt + 22f), 0.45f);
            Shapes.Block(t, "Manual pad", 0f, zt + 30f, 6f, 3f, h, 0.25f, Palette.LightGranite);
            Shapes.QuarterPipe(t, "Hilltop quarter pipe", new Vector3(0f, h, zt + 38f), 0f, 10f, 2.4f, 65f, 3f, Palette.Ramp, Palette.RampDeck);
            Bench(t, new Vector3(-22f, h, zt + 30f), 0f);
            Bench(t, new Vector3(22f, h, zt + 30f), 0f);

            city.AddSpot("Hilltop", new Vector3(0f, h + 0.05f, zt + 8f), 180f);
        }
    }
}
