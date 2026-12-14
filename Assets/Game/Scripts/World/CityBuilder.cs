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
        public readonly List<Goal> Goals = new List<Goal>();
        public Transform Root;

        /// <summary>
        /// Where the challenges (S.K.A.T.E., 1-Up) are played: flat, smooth and clear for 40 m ahead, wide enough for
        /// the one waiting to stand to the side.
        /// </summary>
        public Spot Battle = new Spot { Name = "Main Street flatground", Position = new Vector3(-1.5f, 0.05f, -104f), Yaw = 0f };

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

        // the plants and the wear on the ground have their own random numbers, so adding them left everything else
        // (building heights, benches, cars ...) where it was
        static System.Random deco = new System.Random(5678);

        /// <summary>The current block's small details (windows, signs, lamps, cars ...), merged when the block is done.</summary>
        internal static Shapes.MeshBatch Detail = new Shapes.MeshBatch();

        /// <summary>The current block's wear on the ground (stains, cracks, gum, scuffs ...), merged when the block is done.</summary>
        internal static Grime.Batch Wear = new Grime.Batch();

        /// <summary>Merges the details and wear collected so far into a few meshes under t.</summary>
        internal static void FlushDetail(Transform t)
        {
            Detail.Flush(t, "Details");
            Wear.Flush(t);
        }

        /// <summary>Restarts the random choices (tree shapes, benches ...), so a map comes out the same every time.</summary>
        internal static void Seed(int seed) => rng = new System.Random(seed);

        internal static Vector3 BlockCenter(int col, int row) => new Vector3(-90f + Pitch * col, 0f, -90f + Pitch * row);

        internal static System.Random Rng => rng;

        internal static T Pick<T>(T[] items) => items[rng.Next(items.Length)];
        internal static float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public static City Build()
        {
            rng = new System.Random(1234);
            deco = new System.Random(5678);
            Wear.Clear();
            var city = new City();
            var root = new GameObject("City").transform;
            city.Root = root;

            Ground(root);
            RoadMarkings(root);
            RoadWear(root);
            Perimeter(root);
            // wooded hills all round, and woods behind the wall (not by the hill road and the hilltop)
            Landscape.Hills(root, new Rect(-210f, -210f, 420f, 460f), 133f, new[] { new Rect(-48f, 112f, 96f, 150f) }, 77);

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
                    FlushDetail(b);
                }
            Hill(root, city);
            FlushDetail(root);

            GrindRail.TrimBuried(root);
            StaticBatchingUtility.Combine(root.gameObject);
            return city;
        }

        // ------------------------------------------------------------------ streets

        static void Ground(Transform root)
        {
            Shapes.Box(root, "Ground", new Vector3(0f, -0.5f, 20f), new Vector3(420f, 1f, 460f), Palette.Asphalt, 0f, true, 0.05f);
        }

        static bool NearCrossing(float v) => NearLine(v, 0, 4);

        // near one of the streets at -120 + 60k, k = from..to
        static bool NearLine(float v, int from, int to)
        {
            for (int k = from; k <= to; k++)
                if (Mathf.Abs(v - (-120f + Pitch * k)) < 7.5f) return true;
            return false;
        }

        /// <summary>
        /// Centre lines, crossings, manholes and drains. The east-west streets are at z = -120 + 60k (k 0..4); the
        /// north-south ones at x = -120 + 60k for k = <paramref name="xFrom"/>..<paramref name="xTo"/> (Flick City
        /// 0..4; World Spots, a column of blocks wider on each side, -1..5).
        /// </summary>
        internal static void RoadMarkings(Transform root, int xFrom = 0, int xTo = 4)
        {
            var t = new GameObject("Road markings").transform;
            t.SetParent(root, false);
            float x0 = -120f + Pitch * xFrom, x1 = -120f + Pitch * xTo;
            for (int k = Mathf.Min(0, xFrom); k <= Mathf.Max(4, xTo); k++)
            {
                float c = -120f + Pitch * k;
                if (k >= xFrom && k <= xTo)
                    for (float s = -126f; s < 126f; s += 6f)
                    {
                        float mid = s + 1.5f;
                        if (NearCrossing(mid)) continue;
                        Shapes.Paint(t, "Dash", new Vector3(c, 0.003f, mid), 0.15f, 3f, Palette.YellowLine);
                    }
                if (k >= 0 && k <= 4)
                    for (float s = x0 - 6f; s < x1 + 6f; s += 6f)
                    {
                        float mid = s + 1.5f;
                        if (NearLine(mid, xFrom, xTo)) continue;
                        Shapes.Paint(t, "Dash", new Vector3(mid, 0.003f, c), 3f, 0.15f, Palette.YellowLine);
                    }
            }

            // zebra crossings on every side of every junction, and the stop lines before them
            for (int i = xFrom; i <= xTo; i++)
                for (int j = 0; j < 5; j++)
                {
                    float cx = -120f + Pitch * i, cz = -120f + Pitch * j;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (float o = -4.5f; o <= 4.6f; o += 1.5f)
                        {
                            Shapes.Paint(t, "Crossing", new Vector3(cx + o, 0.003f, cz + side * 8.2f), 0.6f, 2.6f, Palette.WhiteLine);
                            Shapes.Paint(t, "Crossing", new Vector3(cx + side * 8.2f, 0.003f, cz + o), 2.6f, 0.6f, Palette.WhiteLine);
                        }
                        // traffic keeps right: the stop line is across the right-hand lane coming in
                        Shapes.Paint(t, "Stop line", new Vector3(cx - side * 3f, 0.003f, cz + side * 10f), 5.6f, 0.4f, Palette.WhiteLine);
                        Shapes.Paint(t, "Stop line", new Vector3(cx + side * 10f, 0.003f, cz + side * 3f), 0.4f, 5.6f, Palette.WhiteLine);
                    }
                }

            // manhole covers in the lanes and drains in the gutters
            var d = Detail;
            var r = new System.Random(99);
            for (int k = 0; k < 5; k++)
            {
                float c = -120f + Pitch * k;
                for (float s = -110f; s < 110f; s += 22f + (float)r.NextDouble() * 14f)
                {
                    if (NearCrossing(s)) continue;
                    float lane = r.NextDouble() < 0.5 ? -3f : 3f;
                    Props.Manhole(d, new Vector3(c + lane, 0f, s));
                    Props.Manhole(d, new Vector3(s + 3f, 0f, c - lane));
                }
                for (int j = 0; j < 4; j++)
                {
                    float m = -90f + Pitch * j;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Props.Drain(d, new Vector3(c + side * 5.75f, 0f, m + 15f), 90f);
                        Props.Drain(d, new Vector3(m - 15f, 0f, c + side * 5.75f), 0f);
                    }
                }
            }
            // a wider map's extra north-south streets, and the drains along the east-west ones beside its extra blocks
            for (int k = xFrom; k <= xTo; k++)
            {
                if (k >= 0 && k <= 4) continue;
                float c = -120f + Pitch * k;
                for (float s = -110f; s < 110f; s += 22f + (float)r.NextDouble() * 14f)
                    if (!NearCrossing(s)) Props.Manhole(d, new Vector3(c + (r.NextDouble() < 0.5 ? -3f : 3f), 0f, s));
                for (int j = 0; j < 4; j++)
                    for (int side = -1; side <= 1; side += 2)
                        Props.Drain(d, new Vector3(c + side * 5.75f, 0f, -90f + Pitch * j + 15f), 90f);
            }
            for (int col = xFrom; col < xTo; col++)
            {
                if (col >= 0 && col <= 3) continue;
                float m = -90f + Pitch * col;
                for (int k = 0; k < 5; k++)
                    for (int side = -1; side <= 1; side += 2)
                        Props.Drain(d, new Vector3(m - 15f, 0f, -120f + Pitch * k + side * 5.75f), 0f);
            }
            d.Flush(t, "Road details", false);
        }

        /// <summary>
        /// The streets' wear: oil down the middle of the lanes, cracks, dirt along the gutters, patched asphalt, and tyre
        /// marks in the lanes coming up to every stop line. One mesh per street.
        /// </summary>
        /// <summary>
        /// Wear down the streets of a grid of blocks like Flick City's: the north-south streets at -120 + 60k for k from
        /// xFrom to xTo, the east-west ones at -120 + 60k for k from 0 to 4 (as <see cref="RoadMarkings"/> draws them).
        /// </summary>
        internal static void RoadWear(Transform root, int xFrom = 0, int xTo = 4, int seed = 4321)
        {
            var t = new GameObject("Road wear").transform;
            t.SetParent(root, false);
            var r = new System.Random(seed);
            float x0 = -120f + Pitch * xFrom, x1 = -120f + Pitch * xTo;
            var w = new Grime.Batch();
            var works = new System.Random(8765);
            var cones = new Shapes.MeshBatch();
            for (int k = Mathf.Min(0, xFrom); k <= Mathf.Max(4, xTo); k++)
            {
                float c = -120f + Pitch * k;
                for (int dir = 0; dir < 2; dir++)
                {
                    // dir 0: the north-south street at x = c; dir 1: the east-west one at z = c
                    if (dir == 0 ? k < xFrom || k > xTo : k < 0 || k > 4) continue;
                    Vector3 P(float across, float along) => dir == 0 ? new Vector3(c + across, 0f, along) : new Vector3(along, 0f, c + across);
                    float yaw = dir == 0 ? 0f : 90f;
                    // along the street: z for a north-south one, x for an east-west one; the crossings on it
                    float from = dir == 0 ? -120f : x0, to = dir == 0 ? 120f : x1;
                    int cFrom = dir == 0 ? 0 : xFrom, cTo = dir == 0 ? 4 : xTo;
                    for (float s = from - 5f; s < to + 5f; s += R(r, 2.5f, 6f))
                    {
                        bool junction = NearLine(s, cFrom, cTo);
                        if (!junction && r.NextDouble() < 0.5)
                            w.Add(P((r.NextDouble() < 0.5 ? -3f : 3f) + R(r, -0.5f, 0.5f), s), yaw + R(r, -15f, 15f),
                                R(r, 0.6f, 1.2f), R(r, 0.9f, 2.4f), Pick(r, Grime.Oils), R(r, 0.5f, 0.95f));
                        if (r.NextDouble() < 0.35)
                        {
                            float size = R(r, 1.6f, 3.6f);
                            w.Add(P(R(r, -5f, 5f), s), R(r, 0f, 360f), size, size, Pick(r, Grime.Cracks), R(r, 0.5f, 0.9f));
                        }
                        // sand and dust washed into the gutters, and where puddles dried by the curb
                        if (r.NextDouble() < 0.75)
                            w.Add(P((r.NextDouble() < 0.5 ? -1f : 1f) * R(r, 5f, 5.5f), s), yaw, R(r, 0.8f, 1.3f), R(r, 3f, 7f),
                                Grime.Kind.Sand, R(r, 0.65f, 1f));
                        if (r.NextDouble() < 0.06)
                            w.Add(P((r.NextDouble() < 0.5 ? -1f : 1f) * R(r, 4f, 5f), s), R(r, 0f, 360f), R(r, 1.5f, 2.6f), R(r, 1.2f, 2f),
                                Grime.Kind.DustRing, R(r, 0.5f, 0.9f));
                        if (!junction && r.NextDouble() < 0.05)
                            w.Add(P(R(r, -3.5f, 3.5f), s), yaw + (r.NextDouble() < 0.5 ? 0f : 90f), R(r, 1.6f, 3f), R(r, 1.6f, 3.4f),
                                Grime.Kind.Patch, R(r, 0.6f, 0.9f));
                        if (r.NextDouble() < 0.3)
                        {
                            float size = R(r, 4f, 8f);
                            w.Add(P(R(r, -4f, 4f), s), R(r, 0f, 360f), size, size, Grime.Kind.Dust, R(r, 0.5f, 0.9f));
                        }
                    }
                    // the tyres wear two paler bands down each lane
                    for (float s = from - 2f; s < to + 2f; s += R(r, 7f, 11f))
                        for (int lane = -1; lane <= 1; lane += 2)
                            for (int wheel = -1; wheel <= 1; wheel += 2)
                                if (r.NextDouble() < 0.7)
                                    w.Add(P(lane * 3f + wheel * 0.85f + R(r, -0.1f, 0.1f), s), yaw + R(r, -1f, 1f), R(r, 0.7f, 0.9f), R(r, 7f, 12f),
                                        Grime.Kind.WornTrack, R(r, 0.4f, 0.7f));
                    // tyre marks before the stop lines: traffic keeps right, so the lane coming in from side +1 is at
                    // -3 across a north-south street and +3 across an east-west one
                    for (int j = cFrom; j <= cTo; j++)
                    {
                        float m = -120f + Pitch * j;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            if (r.NextDouble() > 0.55) continue;
                            float len = R(r, 4f, 9f);
                            float across = (dir == 0 ? -side : side) * 3f + R(r, -0.3f, 0.3f);
                            float heading = dir == 0 ? (side > 0 ? 180f : 0f) : (side > 0 ? 270f : 90f);
                            w.Add(P(across, m + side * (10.3f + len * 0.5f)), heading + R(r, -3f, 3f), 3.4f, len, Pick(r, Grime.Skids), R(r, 0.45f, 0.85f));
                        }
                    }
                    w.Flush(t, "Road wear");
                    // now and then road works in a lane: a patch dug up and filled, ringed with cones
                    if (works.NextDouble() < 0.3)
                    {
                        float s = -120f + Pitch * cFrom + 30f + Pitch * works.Next(cTo - cFrom) + R(works, -12f, 12f), across = (works.NextDouble() < 0.5 ? -1f : 1f) * 2.3f;
                        Vector3 mid = P(across, s);
                        w.Add(mid, yaw, 2.4f, 3.6f, Grime.Kind.Patch, 0.95f);
                        w.Add(mid, yaw + 90f, 3.5f, 3.5f, Grime.Kind.Dust, 0.8f);
                        for (int i = 0; i < 6; i++)
                        {
                            float u = i < 2 ? (i == 0 ? -1.3f : 1.3f) : (i % 2 == 0 ? -1.1f : 1.1f), v = i < 2 ? 0f : (i < 4 ? -2.6f : 2.6f);
                            Clutter.Cone(cones, P(across + u + R(works, -0.1f, 0.1f), s + v + R(works, -0.1f, 0.1f)), R(works, 0f, 90f));
                        }
                        w.Flush(t, "Road works");
                        cones.Flush(t, "Cones");
                    }
                }
            }
        }

        static T Pick<T>(System.Random r, T[] items) => items[r.Next(items.Length)];
        static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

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

        /// <summary>A building on the footprint (centre x, z; size sx × sz): shopfronts, facade or windows, roof (Buildings.cs).</summary>
        internal static void Building(Transform b, float x, float z, float sx, float sz, float baseY, float height, Color color)
        {
            Buildings.Building(b, Detail, x, z, sx, sz, baseY, height, color, rng);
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
            else
            {
                // shrubs, kept inside the soil so the ledges stay clear
                float inner = size * 0.5f - 0.35f;
                int n = size > 2.2f ? 3 : 1 + deco.Next(2);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = n == 1 ? Vector3.zero : new Vector3(R(deco, -1f, 1f), 0f, R(deco, -1f, 1f)) * (inner * 0.45f);
                    Trees.Bush(b, pos + p + Vector3.up * height, Mathf.Min(inner, R(deco, 0.45f, 0.65f)), R(deco, 0.7f, 1.1f), deco, false);
                }
            }
        }

        internal static void Tree(Transform b, Vector3 basePos, float scale) => Trees.Tree(b, basePos, scale, rng);

        /// <summary>A street lamp whose arm reaches toward the nearest edge of the block (the road).</summary>
        internal static void LightPole(Transform b, Vector3 pos)
        {
            Vector3 outDir = Mathf.Abs(pos.x) > Mathf.Abs(pos.z) ? new Vector3(Mathf.Sign(pos.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(pos.z));
            Props.StreetLamp(b, Detail, pos, outDir);
        }

        internal static void Car(Transform b, Vector3 pos, float yaw, Color color)
        {
            double r = rng.NextDouble();
            Props.CarKind kind = r < 0.45 ? Props.CarKind.Sedan : r < 0.7 ? Props.CarKind.Hatch : r < 0.92 ? Props.CarKind.Suv : Props.CarKind.Van;
            Props.Car(b, Detail, pos, yaw, color, kind);
            // the dark under it
            Vector2 size = Props.CarSize(kind);
            Wear.Add(pos, yaw, size.x + 0.3f, size.y + 0.4f, Grime.Kind.CarShadow, 0.9f);
        }

        static readonly string[] StreetNames = { "Market St", "5th Ave", "Mission St", "Ocean Blvd", "Harbor Way", "Elm St", "Grand Ave", "Pine St" };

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

        /// <param name="streetTrees">Trees in pits along each side: 0, 1 (at one end) or 2 (both ends).</param>
        /// <param name="shops">Shopfronts along the pavement: their trash bags and sidewalk signs.</param>
        internal static void StreetFurniture(Transform b, bool parkedCars = true, int streetTrees = 0, bool shops = false)
        {
            var d = Detail;
            for (int side = 0; side < 4; side++)
            {
                float yaw = side * 90f;
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 outDir = q * Vector3.back;
                SidewalkWear(q, streetTrees > 0);
                for (int i = 0; i < streetTrees; i++)
                {
                    float x = streetTrees == 1 ? (deco.NextDouble() < 0.5 ? -18f : 18f) : (i == 0 ? -18f : 18f);
                    StreetTree(b, q * new Vector3(x, CurbH, -Half + 1.35f));
                }
                LightPole(b, q * new Vector3(-12f, CurbH, -Half + 1.0f));
                LightPole(b, q * new Vector3(12f, CurbH, -Half + 1.0f));
                float benchX = Range(-9f, 9f);
                bool bench = rng.NextDouble() < 0.85;
                if (bench)
                {
                    Bench(b, q * new Vector3(benchX, CurbH, -Half + 2.7f), yaw + 90f);
                    Props.Bin(b, d, q * new Vector3(benchX + (benchX > 0f ? -1.9f : 1.9f), CurbH, -Half + 2.6f));
                }
                if (rng.NextDouble() < 0.35)
                    Planter(b, q * new Vector3(rng.NextDouble() < 0.5 ? -17f : 17f, CurbH, -Half + 3.0f), 1.6f, 0.5f, false);
                // the corner on this side's right: a traffic signal (both roads meet there)
                Vector3 corner = q * new Vector3(Half - 1.2f, CurbH, -Half + 1.2f);
                Props.TrafficSignal(b, d, corner, outDir, q * Vector3.right, StreetNames[rng.Next(StreetNames.Length)]);
                // a hydrant, parking meters, a newspaper box, now and then a bus stop
                Props.Hydrant(b, d, q * new Vector3(Range(-19f, -14f), CurbH, -Half + 0.55f));
                if (rng.NextDouble() < 0.5)
                    for (int m = 0; m < 3; m++)
                        Props.ParkingMeter(b, d, q * new Vector3(4f + m * 3.2f, CurbH, -Half + 0.45f), outDir);
                if (rng.NextDouble() < 0.3)
                    Props.NewsBox(b, d, q * new Vector3(-7f, CurbH, -Half + 0.9f), outDir, Pick(Palette.ShopColours));
                if (rng.NextDouble() < 0.2 && !bench)
                    Props.BusShelter(b, d, q * new Vector3(0f, CurbH, -Half + 1.8f), outDir);
                SidewalkClutter(b, d, q, shops);
                // cars parked along the curb, nose the way traffic goes on this side (it keeps right)
                if (parkedCars)
                    for (float x = -18f; x <= 18f; x += 6.5f)
                        if (rng.NextDouble() < 0.4)
                            Car(b, q * new Vector3(x + Range(-0.6f, 0.6f), 0f, -Half - 1.25f), yaw - 90f + (rng.NextDouble() < 0.1 ? 4f : 0f), Pick(Palette.Cars));
            }
        }

        // The small things along one side's pavement (q turns the south side to it): a utility cabinet, a bike rack or a
        // shop's A-frame, a sign post at the corner, now and then a mailbox, and at shops their trash bags and boxes.
        static void SidewalkClutter(Transform b, Shapes.MeshBatch d, Quaternion q, bool shops)
        {
            if (deco.NextDouble() < 0.4)
                Clutter.UtilityBox(b, d, q * new Vector3(R(deco, -5.2f, -3.6f), CurbH, -Half + 3.55f), q);
            if (deco.NextDouble() < 0.35)
                Clutter.BikeRack(b, d, q * new Vector3(R(deco, 5.5f, 8.5f), CurbH, -Half + 3.45f), q, 2 + deco.Next(3));
            else if (shops && deco.NextDouble() < 0.45)
                Clutter.AFrame(d, q * new Vector3(R(deco, 5f, 9f), CurbH, -Half + 3.3f), q * Quaternion.Euler(0f, 90f, 0f));
            if (deco.NextDouble() < 0.5)
                Clutter.SignPost(b, d, q * new Vector3(-21f, CurbH, -Half + 0.4f), q * Quaternion.Euler(0f, deco.NextDouble() < 0.5 ? 90f : -90f, 0f));
            if (deco.NextDouble() < 0.2)
                Clutter.Mailbox(b, d, q * new Vector3(R(deco, 2.2f, 3.2f), CurbH, -Half + 0.75f), q);
            if (shops && deco.NextDouble() < 0.5)
            {
                float x = R(deco, -17.2f, -15.4f);
                Clutter.TrashBags(d, q * new Vector3(x, CurbH, -Half + 4.1f), deco, 2 + deco.Next(4));
                if (deco.NextDouble() < 0.4) Clutter.Cardboard(d, q * new Vector3(x + 1.1f, CurbH, -Half + 4.05f), q, deco);
            }
        }

        /// <summary>A tree in a square of bare earth in the pavement, with its fallen leaves round it.</summary>
        static void StreetTree(Transform b, Vector3 pos)
        {
            Shapes.Paint(b, "Tree pit", pos + Vector3.up * 0.004f, 1.3f, 1.3f, Palette.Soil);
            Trees.Tree(b, pos, R(deco, 0.8f, 0.95f), deco);
            for (int i = 0; i < 2; i++)
                Wear.Add(pos + new Vector3(R(deco, -1.6f, 1.6f), 0f, R(deco, -1.6f, 1.6f)), R(deco, 0f, 360f), R(deco, 1.2f, 2f),
                    R(deco, 1.2f, 2f), Grime.Kind.Leaves, R(deco, 0.6f, 0.9f));
        }

        // One side of a block's pavement (q turns the south side to it): cracks, gum, the odd stain and dirt.
        static void SidewalkWear(Quaternion q, bool leaves)
        {
            float y = CurbH;
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = q * new Vector3(R(deco, -22f, 22f), y, -Half + R(deco, 0.6f, 4f));
                double k = deco.NextDouble();
                float size = R(deco, 1.2f, 2.6f);
                Grime.Kind kind = k < 0.3 ? Pick(deco, Grime.Cracks) : k < 0.6 ? Grime.Kind.Gum : k < 0.75 ? Grime.Kind.Puddle
                    : k < 0.85 ? Grime.Kind.OilFaint : leaves ? Grime.Kind.Leaves : Grime.Kind.Dirt;
                Wear.Add(p, R(deco, 0f, 360f), size, size, kind, R(deco, 0.5f, 0.9f));
            }
        }

        // Scuffs, cracks, gum and dirt over a skate spot's flat ground (lo..hi, at lo's height); on asphalt the dirt is
        // pale dust, on concrete darker grime.
        static void SpotWear(Vector3 lo, Vector3 hi, int scuffs, int cracks, int gum, int dirt, bool asphalt = false)
        {
            Wear.Scatter(deco, lo, hi, scuffs, Grime.Scuffs, 1.5f, 3f, 0.55f, 0.9f);
            Wear.Scatter(deco, lo, hi, cracks, Grime.Cracks, 1.6f, 3.4f, 0.5f, 0.85f);
            Wear.Scatter(deco, lo, hi, gum, new[] { Grime.Kind.Gum }, 1.4f, 2.4f, 0.5f, 0.9f);
            Wear.Scatter(deco, lo, hi, dirt, asphalt ? Grime.Dusts : Grime.Dirts, 2.5f, 6f, 0.5f, 0.85f);
        }

        /// <summary>
        /// Scuffs, cracks, gum and dirt over whatever flat ground lies in lo..hi, for maps whose ground isn't laid out
        /// in Flick City's blocks. lo, hi and the cards are in <paramref name="space"/>'s frame (the batch is flushed
        /// under it); each card lies on the solid top found looking down from lo.y + reach, and only where that top
        /// is one plane under the whole card, flat or a gentle slope (none hangs off a ledge or bends over a step), nothing with a rigidbody (the
        /// skater) is in the way, <paramref name="accept"/> takes the collider, and <paramref name="skin"/> (given a
        /// world point) says how thick a painted layer is drawn over the solid there (a street strip, a square), or
        /// returns a negative number where no wear goes (grass, water). <paramref name="asphalt"/> says where the dirt
        /// should be pale dust instead.
        /// </summary>
        internal static int WearOnGround(Grime.Batch into, Transform space, System.Random r, Vector3 lo, Vector3 hi, float reach,
            int scuffs, int cracks, int gum, int dirt, System.Func<Collider, bool> accept = null,
            System.Func<Vector3, float> skin = null, System.Func<Vector3, bool> asphalt = null)
        {
            Physics.SyncTransforms();
            int placed = 0;
            var heights = new float[9];
            var corners = new Vector3[4];
            void Scatter(int count, Grime.Kind[] kinds, Grime.Kind[] onAsphalt, float sizeMin, float sizeMax, float sMin, float sMax)
            {
                for (int i = 0, tries = 0; i < count && tries < count * 8; tries++)
                {
                    var c = new Vector3(R(r, lo.x, hi.x), lo.y, R(r, lo.z, hi.z));
                    float size = R(r, sizeMin, sizeMax), aspect = R(r, 0.8f, 1.25f), yaw = R(r, 0f, 360f);
                    float sx = size * aspect, sz = size / aspect, strength = R(r, sMin, sMax), shade = R(r, 0.92f, 1f);
                    int pick = r.Next(1000);
                    if (!Fit(c, yaw, sx * 0.5f, sz * 0.5f, corners, out bool onRoad)) continue;
                    Grime.Kind[] ks = onRoad && onAsphalt != null ? onAsphalt : kinds;
                    into.Add(corners[0], corners[1], corners[2], corners[3], ks[pick % ks.Length], strength, shade);
                    i++;
                    placed++;
                }
            }
            // The surface under a card, in space's frame: its corners' heights, sampled with the middle and the middle
            // of each edge too; it has to be one plane (flat or a gentle slope) under all nine, so no card bends over
            // a step or hangs off a ledge.
            bool Fit(Vector3 c, float yaw, float hx, float hz, Vector3[] corners, out bool onRoad)
            {
                onRoad = false;
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                float layer = 0f;
                for (int k = 0; k < 9; k++)
                {
                    float u = Us[k], v = Vs[k];
                    Vector3 o = q * new Vector3(u * hx, 0f, v * hz);
                    Vector3 from = space.TransformPoint(new Vector3(c.x + o.x, lo.y + reach, c.z + o.z));
                    if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, reach + 3f, ~0, QueryTriggerInteraction.Ignore)) return false;
                    if (hit.normal.y < 0.96f || hit.collider.attachedRigidbody != null) return false;
                    if (accept != null && !accept(hit.collider)) return false;
                    float extra = skin != null ? skin(hit.point) : 0f;
                    if (extra < 0f) return false;
                    layer = Mathf.Max(layer, extra);
                    heights[k] = space.InverseTransformPoint(hit.point).y;
                    if (k == 0 && asphalt != null) onRoad = asphalt(hit.point);
                }
                // corners 1..4 (-x-z, +x-z, +x+z, -x+z) must lie on a plane, and the middle and edge middles on it too
                if (Mathf.Abs(heights[1] + heights[3] - heights[2] - heights[4]) > 0.03f) return false;
                for (int k = 0; k < 9; k++)
                {
                    if (k >= 1 && k <= 4) continue;
                    float u = (Us[k] + 1f) * 0.5f, v = (Vs[k] + 1f) * 0.5f;
                    float plane = Mathf.Lerp(Mathf.Lerp(heights[1], heights[2], u), Mathf.Lerp(heights[4], heights[3], u), v);
                    if (Mathf.Abs(heights[k] - plane) > 0.02f) return false;
                }
                for (int k = 1; k <= 4; k++)
                {
                    Vector3 o = q * new Vector3(Us[k] * hx, 0f, Vs[k] * hz);
                    corners[k - 1] = new Vector3(c.x + o.x, heights[k] + layer, c.z + o.z);
                }
                return true;
            }
            // fainter and smaller than Flick City's own spots: years of wear, not fresh marks
            Scatter(scuffs, Grime.Scuffs, null, 0.9f, 1.7f, 0.25f, 0.5f);
            // small and faint: a crack's dusty band reads as a shadow on pale concrete when it's big
            Scatter(cracks, Grime.Cracks, null, 0.9f, 1.7f, 0.25f, 0.45f);
            Scatter(gum, new[] { Grime.Kind.Gum }, null, 1.2f, 2f, 0.4f, 0.7f);
            Scatter(dirt, Grime.Dirts, Grime.Dusts, 2.5f, 6f, 0.45f, 0.8f);
            return placed;
        }

        /// <summary>
        /// For <see cref="WearOnGround"/>: none on what isn't ground you'd skate on (grass, sand, water, roofs, buildings,
        /// walls, monuments, glass ...), going by the names things are given.
        /// </summary>
        // WearOnGround's nine samples under a card: the middle, the corners (-x-z, +x-z, +x+z, -x+z), the edge middles
        static readonly float[] Us = { 0f, -1f, 1f, 1f, -1f, 0f, 1f, 0f, -1f }, Vs = { 0f, -1f, -1f, 1f, 1f, -1f, 0f, 1f, 0f };

        internal static bool Skateable(Collider c)
        {
            string n = c.name;
            foreach (string no in NotGround)
                if (n.IndexOf(no, System.StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return true;
        }

        static readonly string[] NotGround =
        {
            "Grass", "Lawn", "Sand", "Beach", "Water", "Sea", "Soil", "Hedge", "Roof", "Canopy", "Kiosk", "Hut", "Café", "Hall",
            "Hangar", "Museum", "Clock", "Figure", "Statue", "Pavilion", "Entablature", "Parapet", "Glass", "Column",
            "Pillar", "Building", "Car", "Wall", "Fountain", "Bench", "Shelter", "Dumpster", "Bin",
        };

        /// <summary>
        /// For <see cref="WearOnGround"/>: the big flat paints under t (grass, water, sand, mosaics drawn as a thin card
        /// with no collider) as a skin that keeps the wear off them.
        /// </summary>
        internal static System.Func<Vector3, float> OffPaint(Transform t)
        {
            var paints = new List<Transform>();
            foreach (var mr in t.GetComponentsInChildren<MeshRenderer>())
            {
                Vector3 s = mr.transform.lossyScale;
                if (s.y < 0.01f && Mathf.Min(s.x, s.z) >= 1.5f && s.x * s.z >= 4f) paints.Add(mr.transform);
            }
            return p =>
            {
                foreach (Transform paint in paints)
                {
                    Vector3 l = paint.InverseTransformPoint(p);
                    if (Mathf.Abs(l.x) <= 0.5f && Mathf.Abs(l.z) <= 0.5f && paint.position.y > p.y - 0.01f) return -1f;
                }
                return 0f;
            };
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
            StreetFurniture(b, true, 1, true);
            Entrance(b, rng.NextDouble() < 0.5 ? -11.2f : 11.2f, -19.45f);
            // the alleys between the buildings: a dumpster against a wall, trash bags, boxes, now and then pallets
            for (int side = 0; side < 4; side++)
            {
                if (deco.NextDouble() > 0.6) continue;
                Quaternion q = Quaternion.Euler(0f, side * 90f, 0f);
                float sx = deco.NextDouble() < 0.5 ? -1f : 1f, z = -Half + R(deco, 7.5f, 10.5f);
                Clutter.Dumpster(b, Detail, q * new Vector3(sx * 2.33f, CurbH, z), q * Quaternion.Euler(0f, sx * 90f, 0f),
                    deco.NextDouble() < 0.7 ? Clutter.DumpsterGreen : Clutter.DumpsterBlue);
                Clutter.TrashBags(Detail, q * new Vector3(sx * 2.4f, CurbH, z - 1.6f), deco, 2 + deco.Next(4));
                if (deco.NextDouble() < 0.6) Clutter.Cardboard(Detail, q * new Vector3(sx * 2.4f, CurbH, z + 1.7f), q * Quaternion.Euler(0f, sx * 90f, 0f), deco);
                if (deco.NextDouble() < 0.3) Clutter.Pallets(Detail, q * new Vector3(-sx * 2.1f, CurbH, z + R(deco, -1f, 1f)), q * Quaternion.Euler(0f, 90f, 0f), 1 + deco.Next(3));
                Wear.Add(q * new Vector3(sx * 2.0f, CurbH, z), R(deco, 0f, 360f), 3f, 3f, Grime.Kind.Dirt, R(deco, 0.6f, 0.9f));
            }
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
                    Buildings.HouseDetails(Detail, x, z, w, d, CurbH, h, j == 0, rng);
                    float s = d / Mathf.Sqrt(2f);
                    Shapes.BoxR(b, "Roof", new Vector3(x, CurbH + h, z), new Vector3(w + 0.5f, s, s), Quaternion.Euler(45f, 0f, 0f),
                        Palette.Roof, false);
                    // a little driveway bank in front of some houses
                    if (rng.NextDouble() < 0.4)
                    {
                        float fz = j == 0 ? z - d * 0.5f - 2.2f : z + d * 0.5f + 2.2f;
                        Shapes.Wedge(b, "Driveway bank", new Vector3(x + 2.5f, CurbH, fz), j == 0 ? 0f : 180f, 3f, 2.2f, 0.5f, Palette.Concrete);
                    }
                    FrontGarden(b, x, z, w, d, j == 0);
                }
            // back gardens between the two rows: one long lawn, a few bushes and trees
            Shapes.Paint(b, "Back gardens", new Vector3(0f, CurbH + 0.004f, 0f), 42f, 11.8f, Palette.Grass);
            for (int i = 0; i < 3; i++)
                Trees.Tree(b, new Vector3(-14f + i * 14f + R(deco, -4f, 4f), CurbH, R(deco, -2.5f, 2.5f)), R(deco, 0.75f, 1f), deco);
            for (int i = 0; i < 5; i++)
                Trees.Bush(b, new Vector3(R(deco, -20f, 20f), CurbH, R(deco, -4.5f, 4.5f)), R(deco, 0.6f, 1f), R(deco, 0.9f, 1.5f), deco);
            StreetFurniture(b, true, 2);
        }

        // A house's front garden, from its front wall out to a hedge 4.3 m from the curb: a lawn, a concrete
        // driveway (where the bank is on some), a path to the door, and shrubs at the corners of the house.
        static void FrontGarden(Transform b, float x, float z, float w, float depth, bool facesSouth)
        {
            float s = facesSouth ? -1f : 1f;
            float front = z + s * depth * 0.5f, hedge = s * (Half - 4.3f);
            float mid = (front + hedge) * 0.5f, deep = Mathf.Abs(hedge - front);
            // the door is in the middle window column of the front wall (Buildings.HouseDetails)
            int cols = Mathf.Max(1, Mathf.FloorToInt(w / 3.2f));
            float u = -w * 0.5f + w * (cols / 2 + 0.5f) / cols;
            float door = facesSouth ? x + u : x - u;
            Shapes.Paint(b, "Lawn", new Vector3(x, CurbH + 0.004f, mid), 14f, deep + 0.4f, Palette.Grass);
            Shapes.Paint(b, "Driveway", new Vector3(x + 2.5f, CurbH + 0.012f, mid), 3f, deep + 0.4f, Palette.Concrete);
            Shapes.Paint(b, "Path", new Vector3(door, CurbH + 0.012f, mid), 1.2f, deep + 0.4f, Palette.Concrete);
            // the hedge, with gaps for the driveway and the path
            var gaps = new List<Vector2> { new Vector2(x + 0.8f, x + 4.2f), new Vector2(door - 0.8f, door + 0.8f) };
            float from = x - 7f;
            gaps.Sort((p, q) => p.x.CompareTo(q.x));
            foreach (Vector2 g in gaps)
            {
                if (g.x - from > 0.6f) Trees.Hedge(b, new Vector3(from, CurbH, hedge), new Vector3(g.x, CurbH, hedge), R(deco, 0.8f, 1f), 0.6f, deco);
                from = Mathf.Max(from, g.y);
            }
            if (x + 7f - from > 0.6f) Trees.Hedge(b, new Vector3(from, CurbH, hedge), new Vector3(x + 7f, CurbH, hedge), R(deco, 0.8f, 1f), 0.6f, deco);
            // the bins, out by the end of the driveway
            if (deco.NextDouble() < 0.65)
            {
                Quaternion bq = Quaternion.Euler(0f, facesSouth ? 0f : 180f, 0f);
                int n = 1 + deco.Next(2);
                for (int i = 0; i < n; i++)
                    Clutter.WheelieBin(b, Detail, new Vector3(x + 3.55f - i * 0.66f, CurbH, hedge - s * 0.95f), bq * Quaternion.Euler(0f, R(deco, -6f, 6f), 0f),
                        Pick(deco, Clutter.BinLids));
            }
            // shrubs at the front corners, where they're clear of the door and the driveway
            for (int c = -1; c <= 1; c += 2)
            {
                float bx = x + c * (w * 0.5f - 0.7f);
                if (Mathf.Abs(bx - door) < 1.4f || (bx > x + 0.6f && bx < x + 4.4f)) continue;
                Trees.Bush(b, new Vector3(bx, CurbH, front + s * 0.8f), R(deco, 0.55f, 0.75f), R(deco, 0.9f, 1.3f), deco);
            }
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

            SpotWear(new Vector3(-23f, g, -23f), new Vector3(23f, g, 23f), 40, 10, 0, 8);

            // the skatepark is where you start
            city.Spots.Insert(0, new City.Spot { Name = "Skatepark", Position = b.TransformPoint(new Vector3(-4f, 0.08f, -21f)), Yaw = 0f });
            const string park = "Skatepark";
            city.AirGoal(b, park, "Air a metre out of the vert ramp", new Vector3(-8.5f, 1.5f, 13.5f), new Vector3(8.5f, 4.5f, 18f), 1f);
            city.GrindGoal(b, park, "50-50 the funbox edge", "50-50", new Vector3(-2.6f, 0.4f, -5f), new Vector3(2.6f, 1.6f, 1f), 2f);
            city.TrickOffGoal(b, park, "Kickflip off the kicker", TrickId.Kickflip, new Vector3(-1.6f, -0.2f, -15.5f), new Vector3(1.6f, 1.2f, -12.8f));
            city.ManualGoal(b, park, "Manual the whole manual pad", new Vector3(-9.6f, 0.1f, 4f), new Vector3(-6.4f, 1f, 10f), 3.6f);
            city.ComboGoal(b, park, "Bank a 10,000 point combo here", new Vector3(-24f, -1f, -24f), new Vector3(24f, 10f, 24f), 10000f);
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
            SpotWear(new Vector3(-23f, CurbH, -23f), new Vector3(23f, CurbH, 3.5f), 26, 8, 12, 5);
            SpotWear(new Vector3(-19.5f, top, 4.5f), new Vector3(19.5f, top, 13.5f), 10, 3, 6, 2);
            for (int side = -1; side <= 1; side += 2)
            {
                Trees.Bush(b, new Vector3(side * 18f, top, 16.8f), 1.1f, 1.5f, deco);
                Trees.Bush(b, new Vector3(side * 18.6f, top, 12.6f), 0.8f, 1.1f, deco);
            }

            city.AddSpot("Plaza", b.TransformPoint(new Vector3(3.8f, top + 0.05f, 10f)), 180f);   // between the rails, clear of both
            city.TrickGoal(b, "Plaza", "Kickflip down the 7-stair", TrickId.Kickflip, new Vector3(-5f, top - 0.3f, 3.2f), new Vector3(7.4f, top + 1.5f, 9f),
                new Vector3(-6f, -0.5f, -9f), new Vector3(8f, 0.9f, 2f), 1f);
            city.GrindGoal(b, "Plaza", "Grind the hubba ledge", null, new Vector3(5.4f, 0f, 0f), new Vector3(7.6f, 3.2f, 5f), 1.5f);
            city.GrindGoal(b, "Plaza", "Boardslide a handrail", "Boardslide", new Vector3(-5.6f, 0.6f, 0f), new Vector3(2f, 3.2f, 4.8f), 1.5f);
            city.ManualGoal(b, "Plaza", "Manual across the manual pad", new Vector3(-3.4f, 0.2f, -13.6f), new Vector3(3.4f, 1.2f, -10.4f), 4.5f);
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
            SpotWear(new Vector3(-23f, CurbH, -23f), new Vector3(23f, CurbH, 1.5f), 14, 6, 12, 4);
            // a hedge along the front of the school either side of the entrance (the bank is east of it)
            Trees.Hedge(b, new Vector3(-20f, CurbH, 7.4f), new Vector3(-12.4f, CurbH, 7.4f), 1f, 0.6f, deco);
            Trees.Hedge(b, new Vector3(12.4f, CurbH, 7.4f), new Vector3(14.6f, CurbH, 7.4f), 1f, 0.6f, deco);

            // far enough from the building that the low camera fits behind the rider
            // to one side of the handrail, so rolling straight on goes down the stairs, not into its post
            city.AddSpot("School", b.TransformPoint(new Vector3(-2f, top + 0.05f, 5f)), 180f);
            city.GapGoal(b, "School", "Ollie the planter gap", new Vector3(-16.7f, 0.6f, -16.7f), new Vector3(-13.3f, 2.2f, -13.3f),
                new Vector3(-10.7f, 0.6f, -16.7f), new Vector3(-7.3f, 2.2f, -13.3f));
            city.TrickGoal(b, "School", "Kickflip the school stairs", TrickId.Kickflip, new Vector3(-4.2f, top - 0.3f, 1.5f), new Vector3(4.2f, top + 1.5f, 7f),
                new Vector3(-5f, -0.5f, -7f), new Vector3(5f, 0.6f, 0.4f), 0.6f);
            city.GrindGoal(b, "School", "Smith grind the school handrail", "Smith", new Vector3(-0.9f, 0.5f, -0.6f), new Vector3(0.9f, 2.6f, 2.8f), 1f);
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
            // oil where cars stand in the bays, and the lot's cracks and patches
            for (int i = -1; i <= 1; i++)
                for (int k = 0; k < 7; k++)
                    for (int e = -1; e <= 1; e += 2)
                        if (deco.NextDouble() < 0.6)
                            Wear.Add(new Vector3(-14.5f + k * 3f + R(deco, -0.3f, 0.3f), 0f, i * 14f + e * 3.4f + R(deco, -0.8f, 0.8f)),
                                R(deco, -20f, 20f), R(deco, 0.7f, 1.2f), R(deco, 0.9f, 1.6f), Pick(deco, Grime.Oils), R(deco, 0.5f, 0.9f));
            SpotWear(new Vector3(-23f, 0f, -23f), new Vector3(23f, 0f, 11f), 4, 10, 0, 10, true);
            Wear.Scatter(deco, new Vector3(-20f, 0f, -22f), new Vector3(20f, 0f, 10f), 3, new[] { Grime.Kind.Patch }, 1.8f, 3f, 0.6f, 0.9f);

            // loading dock: a long ledge with a drop, and a bank up to it
            Building(b, -6f, 19.5f, 32f, 7f, 0f, 9f, Palette.Buildings[6]);
            Shapes.Block(b, "Dock", -6f, 14f, 32f, 4f, 0f, 1.1f, Palette.Concrete);
            Shapes.Box(b, "Dock edge", new Vector3(-6f, 1.1f, 12.02f), new Vector3(32f, 0.06f, 0.06f), Palette.Metal, 0f, false, 0.6f);
            GrindRail.Add(b, new Vector3(-21.5f, 1.1f, 12.08f), new Vector3(9.5f, 1.1f, 12.08f), "Ledge");
            Shapes.Wedge(b, "Dock bank", new Vector3(16f, 0f, 14f), -90f, 4f, 6f, 1.1f, Palette.Concrete);

            city.AddSpot("Parking lot", b.TransformPoint(new Vector3(0f, 0.05f, -21f)), 0f);
            city.GrindGoal(b, "Parking lot", "Grind 5 m of the loading dock", null, new Vector3(-22f, 0.7f, 11.4f), new Vector3(10f, 1.7f, 12.8f), 5f);
            city.GrindGoal(b, "Parking lot", "Grind 3 m of a parking curb", null, new Vector3(-16.5f, 0f, -15.5f), new Vector3(8.5f, 0.7f, 15.5f), 3f);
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
            Clutter.Dumpster(b, Detail, new Vector3(-7.5f, CurbH, -17f), Quaternion.Euler(0f, 90f, 0f), Clutter.DumpsterGreen, 2.1f);
            Clutter.TrashBags(Detail, new Vector3(-6.2f, CurbH, -18.4f), deco, 4);
            Clutter.Pallets(Detail, new Vector3(13.4f, CurbH, -17.6f), Quaternion.Euler(0f, 8f, 0f), 3);
            Clutter.Cardboard(Detail, new Vector3(8.4f, CurbH, -18.6f), Quaternion.identity, deco);
            for (int i = 0; i < 4; i++)
                Shapes.Block(b, "Crate", 10f + (i % 2) * 1.3f, -17f + (i / 2) * 1.3f, 1.2f, 1.2f, CurbH, 1.2f, Palette.Wood);
            SpotWear(new Vector3(-23f, CurbH, -23f), new Vector3(23f, CurbH, -0.5f), 18, 8, 0, 6);
            Wear.Scatter(deco, new Vector3(-17f, CurbH, -3f), new Vector3(17f, CurbH, -0.5f), 5, Grime.Oils, 0.8f, 1.6f);
            Wear.Scatter(deco, new Vector3(-17f, top, 0.4f), new Vector3(17f, top, 1.2f), 8, Grime.Scuffs, 1f, 2f, 0.5f, 0.85f);

            city.AddSpot("Warehouse dock", b.TransformPoint(new Vector3(-12f, top + 0.05f, 2f)), 90f);
            city.GrindGoal(b, "Warehouse dock", "Boardslide 3 m of the flat rail", "Boardslide", new Vector3(-16.5f, 0.3f, -10.7f), new Vector3(16.5f, 1.4f, -9.3f), 3f);
            city.TrickGoal(b, "Warehouse dock", "Heelflip off the dock", TrickId.Heelflip, new Vector3(-18f, top - 0.3f, -0.2f), new Vector3(18f, top + 1.5f, 4.2f),
                new Vector3(-24f, -0.5f, -9f), new Vector3(24f, 0.7f, -0.2f), 0.8f);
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
            // water has run down the bottom; the tops are worn; shrubs along the outer edges, clear of the street banks
            Wear.Scatter(deco, new Vector3(-2.3f, 0.006f, -23f), new Vector3(2.3f, 0.006f, 23f), 12,
                new[] { Grime.Kind.Sand, Grime.Kind.DustRing, Grime.Kind.Leaves }, 1.5f, 4f, 0.5f, 0.9f);
            for (int side = -1; side <= 1; side += 2)
            {
                SpotWear(new Vector3(side < 0 ? -23f : inner + 0.4f, ly, -23f), new Vector3(side < 0 ? -inner - 0.4f : 23f, ly, 23f), 6, 5, 0, 3);
                foreach (float bz in side < 0 ? new[] { -12f, 14f, 21f } : new[] { -20f, -12f, 21f })
                    Trees.Bush(b, new Vector3(side * 22.4f, ly, bz), R(deco, 0.7f, 0.95f), R(deco, 1f, 1.4f), deco);
            }

            city.AddSpot("Ditch", b.TransformPoint(new Vector3(0f, 0.05f, -28f)), 0f);
            city.GrindGoal(b, "Ditch", "Grind 4 m of the ditch's lip", null, new Vector3(-7.2f, ly - 0.4f, -24f), new Vector3(7.2f, ly + 0.8f, 24f), 4f);
            city.ComboGoal(b, "Ditch", "Bank an 8,000 point combo in the ditch", new Vector3(-24f, -1f, -24f), new Vector3(24f, 8f, 24f), 8000f);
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

            for (int i = 0, tries = 0; i < 12 && tries < 200; tries++)
            {
                float x = R(deco, -22f, 22f), z = R(deco, -22f, 22f);
                if (Mathf.Abs(x) < 5.5f || Mathf.Abs(z) < 5.5f) continue;   // the paths, the rail and the benches
                if (x > 0f && z > 4f) continue;                             // the terrace and its bank
                Trees.Bush(b, new Vector3(x, CurbH, z), R(deco, 0.6f, 1.1f), R(deco, 0.9f, 1.6f), deco);
                i++;
            }
            // leaves and cracks on the paths
            Grime.Kind[] pathWear = { Grime.Kind.Leaves, Grime.Kind.Leaves, Grime.Kind.Crack, Grime.Kind.Puddle };
            Wear.Scatter(deco, new Vector3(-23.5f, CurbH + 0.006f, -2.3f), new Vector3(23.5f, CurbH + 0.006f, 2.3f), 12, pathWear, 1.2f, 2.4f);
            Wear.Scatter(deco, new Vector3(-2.3f, CurbH + 0.006f, -23.5f), new Vector3(2.3f, CurbH + 0.006f, 23.5f), 12, pathWear, 1.2f, 2.4f);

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
            SpotWear(new Vector3(-29f, h, zt + 0.6f), new Vector3(29f, h, zt + 43f), 20, 10, 4, 8);

            city.AddSpot("Hilltop", new Vector3(0f, h + 0.05f, zt + 8f), 180f);
            city.SpeedGoal(t, "Hilltop", "Bomb the hill at 40 km/h", new Vector3(-6.5f, -1f, z0 - 30f), new Vector3(6.5f, h + 3f, zt), 40f / 3.6f);
            city.GrindGoal(t, "Hilltop", "Grind 10 m along the hilltop wall", null, new Vector3(-30.5f, h + 0.5f, zt - 0.5f), new Vector3(30.5f, h + 1.6f, zt + 44.5f), 10f);
            city.AirGoal(t, "Hilltop", "Air out of the hilltop quarter pipe", new Vector3(-5.5f, h + 0.5f, zt + 38.5f), new Vector3(5.5f, h + 3f, zt + 42f), 0.6f);
        }
    }
}
