using System.Collections.Generic;
using UnityEngine;
using static FlickCity.CityBuilder;

namespace FlickCity
{
    /// <summary>
    /// The fourth map: three famous concrete parks by the sea, each at real size, with north up, on one promenade:
    /// Venice Beach in Los Angeles (its 9-foot clover bowl and the snake run), Bondi in Sydney (the tiled pool, deep
    /// end 3 m, and the street bowl beside it) and the Bowl du Prado in Marseille (the clover of three bowls, the two
    /// half pipes either side of a spine, and the east bowls), painted pool blue as it has been since 2017.
    /// Each park's paving is its OpenStreetMap outline. The bowls aren't in OpenStreetMap: their coping lines were traced
    /// off aerial photos (about a hand's width a pixel) and their depths come from what the parks publish and skaters
    /// report, so the shapes are close but the curves inside are the generator's, not the builders'.
    /// Map data (c) OpenStreetMap contributors, ODbL.
    /// </summary>
    public static class WorldParks
    {
        // where each park's own frame sits on the map
        static readonly Vector3 VeniceAt = new Vector3(-95f, 0f, 0f), BondiAt = new Vector3(-22f, 0f, 2f), PradoAt = new Vector3(68f, 0f, 0f);
        const float West = -158f, East = 112f, North = 46f, Shore = -58f;
        const float PromenadeZ = -44f;

        // ------------------------------------------------------------------ the parks, in their own frames (metres east, north)

        // Venice Beach Skatepark, from (33.98708 N, 118.47527 W)
        static readonly float[] VeniceOutline =
        {
            -43.5f, -6.2f, -44.5f, -5.9f, -45.3f, -5.0f, -45.5f, -3.6f, -44.7f, -2.3f, -43.9f, -1.9f, -44.1f, 1.2f, -45.6f, 1.8f,
            -46.4f, 3.1f, -46.2f, 4.6f, -45.2f, 5.8f, -44.6f, 6.1f, -44.7f, 7.8f, -45.9f, 8.2f, -46.6f, 9.6f, -46.4f, 10.6f,
            -45.6f, 11.3f, -45.1f, 11.4f, -45.2f, 12.9f, -46.2f, 13.5f, -46.3f, 14.6f, -45.6f, 15.3f, -45.6f, 16.0f, -46.9f, 17.2f,
            -47.3f, 18.7f, -47.1f, 20.4f, -46.6f, 22.2f, -45.7f, 23.6f, -44.2f, 25.4f, -41.7f, 27.0f, -38.5f, 27.0f, -36.3f, 26.3f,
            -33.5f, 26.7f, -30.2f, 27.9f, -29.2f, 26.5f, -27.7f, 28.3f, -25.8f, 29.8f, -24.0f, 30.8f, -21.8f, 31.4f, -19.5f, 31.5f,
            -16.9f, 31.1f, -14.5f, 30.4f, -11.6f, 29.3f, -9.0f, 27.7f, -7.4f, 26.3f, -6.1f, 23.8f, -5.5f, 22.0f, -5.1f, 19.7f,
            -5.5f, 17.6f, -6.3f, 15.7f, -6.7f, 13.5f, -6.0f, 11.0f, -5.0f, 9.4f, -2.6f, 7.8f, -1.4f, 7.1f, -0.1f, 5.9f,
            1.2f, 3.8f, 2.3f, 1.5f, 3.0f, -1.2f, 3.1f, -3.5f, 2.7f, -5.3f, 2.3f, -7.2f, 1.3f, -9.2f, 0.1f, -11.0f,
            -1.9f, -13.2f, -9.6f, -19.7f, -8.4f, -21.5f, -7.8f, -22.6f, -7.5f, -24.0f, -7.7f, -25.6f, -8.0f, -27.2f, -8.6f, -28.6f,
            -9.5f, -29.8f, -10.5f, -30.8f, -11.8f, -31.6f, -13.1f, -32.1f, -14.6f, -32.4f, -16.0f, -32.3f, -17.5f, -32.1f, -18.8f, -31.5f,
            -20.0f, -30.7f, -21.1f, -29.6f, -21.9f, -28.4f, -22.5f, -27.1f, -22.8f, -25.6f, -22.8f, -24.2f, -22.5f, -22.7f, -22.0f, -21.3f,
            -24.9f, -19.2f, -26.8f, -18.4f, -28.5f, -18.0f, -31.9f, -17.9f, -34.6f, -18.2f, -36.4f, -18.3f, -38.3f, -17.8f, -39.9f, -16.9f,
            -41.1f, -15.8f, -42.0f, -14.1f, -42.9f, -11.7f,
        };

        static readonly Bowl VeniceClover = new Bowl
        {
            Name = "Venice clover bowl", Radius = 2.4f, Pool = true, Tiles = true, Tile = Palette.PoolTile,
            Outline = new[] { -29.8f, 20.5f, -29.3f, 23.0f, -27.5f, 23.9f, -24.5f, 23.4f, -21.5f, 23.9f, -17f, 23.8f, -14.2f, 22.6f, -12.8f, 20f,
                              -13f, 16.8f, -14.6f, 14.5f, -17.5f, 13.6f, -21f, 14.0f, -23.8f, 15.0f, -26f, 13.8f, -28.6f, 14.2f, -29.9f, 16.5f },
            Depths = new[] { -26.5f, 19f, 2.75f, -17f, 19.5f, 2.45f },
        };

        // The snake run: from a 3-foot square basin (south-west), east along the bottom, round the hump at the east end
        // and back west, deepening into the 7-foot kidney at its north-west end.
        static readonly Bowl VeniceSnake = new Bowl
        {
            Name = "Venice snake run", Radius = 1.9f, Pool = true,
            Outline = new[] { -27.5f, 10.8f, -26f, 11.6f, -21.7f, 11.8f, -16.7f, 11.2f, -12.5f, 10.8f, -10.6f, 9f, -10.0f, 6f, -9.8f, 2.5f,
                              -10.2f, -1.5f, -11.2f, -4.6f, -14f, -5.8f, -19f, -5.9f, -24.8f, -5.6f, -27f, -4f, -27.4f, -1f, -26.5f, 1.8f,
                              -24f, 2.6f, -19f, 2.5f, -16.5f, 3.0f, -15.8f, 3.8f, -16.5f, 4.6f, -19f, 4.8f, -24f, 4.9f, -26.5f, 5.0f,
                              -27.8f, 6.5f, -28.2f, 9f },
            Depths = new[] { -25f, -1.5f, 0.9f, -19f, -2f, 1.2f, -13f, 1f, 1.5f, -19f, 8f, 1.8f, -25.5f, 8.5f, 2.15f },
        };

        // Bondi Skatepark, from (33.89218 S, 151.27421 E)
        static readonly float[] BondiOutline =
        {
            29.2f, 2.4f, 25.5f, 11.3f, 17.4f, 14.7f, 3.8f, 12.2f, -14.0f, 5.6f, -16.1f, -3.9f, -14.6f, -5.9f, -12.7f, -8.0f,
            -3.5f, -11.3f, 0.2f, -17.2f, 2.5f, -26.1f, 12.6f, -13.8f, 14.2f, -15.6f,
        };

        static readonly Bowl BondiPool = new Bowl
        {
            Name = "Bondi bowl", Radius = 2.3f, Pool = true, Tiles = true, Wall = Palette.PoolPaint, Tile = Palette.PoolTile,
            Outline = new[] { -12.5f, 4.4f, -7.9f, 4.9f, -3.0f, 4.9f, -1.3f, 3.7f, -0.6f, 0.9f, -0.6f, -3.1f, -1.6f, -5.9f, -4.5f, -6.5f,
                              -7.3f, -5.9f, -8.8f, -4.6f, -10.7f, -5.4f, -12.8f, -4.9f, -14.4f, -3.1f, -14.7f, -0.3f, -14.1f, 2.5f },
            Depths = new[] { -3.8f, -1f, 3.0f, -12f, 0f, 1.5f },
        };

        static readonly Bowl BondiStreet = new Bowl
        {
            Name = "Bondi street bowl", Radius = 2.2f,
            Outline = new[] { 0.6f, -11f, 0.6f, -1.5f, 2.5f, 0.5f, 6f, 2f, 8.5f, 4.5f, 10f, 7.5f, 11.5f, 10f, 14.5f, 11f, 17.5f, 10f,
                              20f, 8.5f, 22f, 6.5f, 21.5f, 3.5f, 19.5f, 1.5f, 16f, 1.5f, 14.5f, -1f, 14f, -5f, 14.5f, -9f, 13.5f, -12.5f,
                              8f, -14.2f, 3f, -14f },
            Depths = new[] { 7f, -6f, 1.2f, 16.5f, 6f, 1.4f },
        };

        // Bowl du Prado, Marseille, from (43.25188 N, 5.37462 E)
        static readonly float[] PradoOutline =
        {
            26.5f, 6.5f, 24.0f, 8.3f, 19.0f, 9.4f, -8.1f, 14.0f, -14.9f, 14.3f, -18.6f, 12.9f, -21.5f, 11.6f, -23.5f, 10.1f,
            -25.0f, 8.0f, -26.9f, 5.0f, -28.0f, 2.8f, -29.4f, 0.2f, -29.4f, -3.2f, -28.0f, -5.9f, -23.8f, -8.0f, -16.5f, -9.8f,
            -2.3f, -12.6f, 9.0f, -13.8f, 15.2f, -12.9f, 21.2f, -11.5f, 26.0f, -10.5f, 28.9f, -9.6f, 31.0f, -6.8f, 30.3f, -2.9f,
            28.3f, 0.7f, 27.2f, 3.4f,
        };

        // the clover of three bowls ("le Huit" and the deepest, the "Méga")
        static readonly Bowl PradoClover = new Bowl
        {
            Name = "Prado clover", Radius = 2.0f, Pool = true, Wall = Palette.PoolBlue,
            Outline = new[] { -24.0f, -4.0f, -21.0f, -1.8f, -18.4f, 0.0f, -17.3f, 0.3f, -16.2f, -0.6f, -14.8f, -1.9f, -12.8f, -2.3f,
                              -10.6f, -1.4f, -9.2f, 0.8f, -9.0f, 3.2f, -9.8f, 5.6f, -11.6f, 7.0f, -13.6f, 7.3f, -15.4f, 7.6f, -16.4f, 9.6f,
                              -18.2f, 10.7f, -20.4f, 10.5f, -22.3f, 9.0f, -22.8f, 6.8f, -22.0f, 5.0f, -24.2f, 2.6f, -26.8f, 0.4f,
                              -27.85f, -1.2f, -27.85f, -2.9f, -26.75f, -4.2f, -25.2f, -4.5f },
            Depths = new[] { -23.5f, -1f, 1.8f, -19.2f, 7.2f, 2.2f, -12.8f, 2.5f, 2.7f },
        };

        // two half pipes either side of a spine, joined round its west end
        static readonly Bowl PradoDouble = new Bowl
        {
            Name = "Prado double bowl", Radius = 1.9f, Pool = true, Wall = Palette.PoolBlue,
            Outline = new[] { -5f, 9f, -4f, 11.3f, -1f, 12.2f, 5f, 12.2f, 10f, 11.8f, 11.4f, 9.8f, 11.6f, 7f, 11.2f, 4.2f, 9f, 3.0f,
                              4f, 3.0f, 1.6f, 2.6f, 1.2f, 2.2f, 1.6f, 1.8f, 5f, 1.5f, 10f, 1.5f, 11.0f, 0.5f, 11.3f, -3f, 11.0f, -7f,
                              9.5f, -9f, 3f, -9.4f, -2f, -9.3f, -4.5f, -7.5f, -5.2f, -4f, -5.3f, 2f, -5.2f, 6f },
            Depths = new[] { 5f, 8f, 1.7f, 5f, -4f, 1.7f, -2.5f, 2.2f, 1.5f },
        };

        static readonly Bowl PradoSmall = new Bowl
        {
            Name = "Prado small bowl", Radius = 1.6f, Pool = true, Wall = Palette.PoolBlue,
            Outline = new[] { 17.2f, 4.5f, 17.6f, 3.4f, 18.6f, 3.2f, 22f, 3.2f, 23.0f, 3.5f, 23.3f, 5.6f, 23.0f, 7.6f, 21.8f, 8.0f, 18.6f, 8.0f, 17.5f, 7.5f },
            Depths = new[] { 20.2f, 5.6f, 1.4f },
        };

        // the east bowl: a channel down the west side into a wide bowl, with a hump along its middle
        static readonly Bowl PradoEast = new Bowl
        {
            Name = "Prado east bowl", Radius = 1.9f, Pool = true, Wall = Palette.PoolBlue,
            Outline = new[] { 12.7f, 6.0f, 13.2f, 6.9f, 15.6f, 6.9f, 16.2f, 6.0f, 16.4f, 2.6f, 18f, 2.2f, 23f, 2.2f, 24.5f, 2.6f, 25f, 5.5f,
                              26f, 6.5f, 27.4f, 6.0f, 27.8f, 3f, 27.8f, -4f, 27.2f, -8.5f, 25.5f, -9.8f, 17f, -10.0f, 14f, -9.8f,
                              12.9f, -8.5f, 12.7f, -4f, 12.7f, 3f },
            Depths = new[] { 14.5f, 2f, 1.5f, 14.5f, -7f, 1.6f, 23f, -3f, 1.7f, 25.5f, 3.5f, 1.5f, 18.2f, -4f, 0.6f, 18.2f, -8f, 0.7f },
        };

        public static City Build()
        {
            Seed(9002);
            var city = new City();
            var root = new GameObject("World Parks").transform;
            city.Root = root;

            var parks = new List<List<Vector2>>();
            Transform venice = Park(root, "Venice Beach", VeniceAt, VeniceOutline, parks, VeniceClover, VeniceSnake);
            Transform bondi = Park(root, "Bondi", BondiAt, BondiOutline, parks, BondiPool, BondiStreet);
            Transform prado = Park(root, "Bowl du Prado", PradoAt, PradoOutline, parks, PradoClover, PradoDouble, PradoSmall, PradoEast);
            Ground(root, parks);
            VeniceStreet(venice);
            Dressing(root, venice, bondi, prado);
            Worn(root, parks);

            // where you start: on the deck, looking into the bowl
            city.AddSpot("Venice · clover bowl", venice.TransformPoint(new Vector3(-10.6f, 0.05f, 19f)), -90f);
            city.AddSpot("Venice · snake run", venice.TransformPoint(new Vector3(-8.0f, 0.05f, 3f)), -90f);
            city.AddSpot("Venice · street", venice.TransformPoint(new Vector3(-38f, 0.05f, -4f)), 0f);
            city.AddSpot("Bondi · bowl", bondi.TransformPoint(new Vector3(-7.5f, 0.05f, 6.5f)), 180f);
            city.AddSpot("Bondi · street bowl", bondi.TransformPoint(new Vector3(7.5f, 0.05f, -15.6f)), 0f);
            city.AddSpot("Marseille · clover", prado.TransformPoint(new Vector3(-13f, 0.05f, -4.6f)), 0f);
            city.AddSpot("Marseille · double bowl", prado.TransformPoint(new Vector3(3f, 0.05f, -11f)), 0f);
            city.AddSpot("Marseille · east bowl", prado.TransformPoint(new Vector3(20f, 0.05f, -11.6f)), 0f);
            city.Battle = new City.Spot { Name = "Venice · street", Position = venice.TransformPoint(new Vector3(-38f, 0.05f, -8f)), Yaw = 0f };

            Goals(city, venice, bondi, prado);
            FlushDetail(root);
            GrindRail.TrimBuried(root);
            StaticBatchingUtility.Combine(root.gameObject);
            return city;
        }

        // A park: its frame on the map, its bowls, and its paving (the outline, grown a little, with the bowls cut out).
        // Years of skating on the decks round the bowls (scuffs, cracks, gum, dirt), and the promenade's own wear.
        static void Worn(Transform root, List<List<Vector2>> parks)
        {
            var r = new System.Random(9003);
            float BikePath(Vector3 p) => Mathf.Abs(p.z - PromenadeZ) < 1.7f ? 0.004f : 0f;
            foreach (List<Vector2> park in parks)
            {
                Vector2 min = park[0], max = park[0];
                foreach (Vector2 p in park) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                WearOnGround(Wear, root, r, new Vector3(min.x, 0f, min.y), new Vector3(max.x, 0f, max.y), 3f, 55, 10, 12, 18,
                    c => c.name == "Deck", BikePath);
            }
            WearOnGround(Wear, root, r, new Vector3(West, 0f, Shore + 1f), new Vector3(East, 0f, North), 3f, 30, 45, 60, 40,
                c => c.name == "Promenade", BikePath);
        }

        static Transform Park(Transform root, string name, Vector3 at, float[] outline, List<List<Vector2>> parks, params Bowl[] bowls)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = at;
            List<Vector2> paving = Grow(Footprints.Ring(outline), 2.5f);
            var holes = new List<List<Vector2>>();
            foreach (Bowl b in bowls)
            {
                List<Vector2> c = Bowls.Build(t, b, 0f);
                holes.Add(c);
                foreach (Vector2 p in c)
                    if (!Footprints.Inside(p, paving)) { Debug.LogWarning("[Flick City] " + b.Name + " runs off " + name + "'s paving"); break; }
            }
            Mesh deck = Footprints.FlatWithHoles(paving, holes, 0f);
            var go = Shapes.Visual(t, "Deck", deck, Palette.ParkConcrete, Vector3.zero, Quaternion.identity, Vector3.one, 0.1f, false);
            go.AddComponent<MeshCollider>().sharedMesh = deck;

            var onMap = new List<Vector2>();
            foreach (Vector2 p in paving) onMap.Add(p + new Vector2(at.x, at.z));
            parks.Add(onMap);
            return t;
        }

        // An outline pushed out by d (for the paving's edge round the pitch): the small steps in it smoothed away
        // first, then pushed out along its corners' normals, then any little loop that makes cut off.
        static List<Vector2> Grow(List<Vector2> p, float d)
        {
            p = new List<Vector2>(p);
            for (bool changed = true; changed && p.Count > 4;)
            {
                changed = false;
                for (int i = 0; i < p.Count; i++)
                {
                    Vector2 a = p[(i + p.Count - 1) % p.Count], b = p[(i + 1) % p.Count];
                    if (SegmentDistance(p[i], a, b) >= 0.35f) continue;
                    p.RemoveAt(i);
                    changed = true;
                    break;
                }
            }
            var o = new List<Vector2>();
            int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = (p[i] - p[(i + n - 1) % n]).normalized, b = (p[(i + 1) % n] - p[i]).normalized;
                Vector2 na = new Vector2(a.y, -a.x), nb = new Vector2(b.y, -b.x);   // outward for counter-clockwise
                Vector2 m = (na + nb).normalized;
                float cos = Mathf.Max(0.5f, Vector2.Dot(m, na));
                o.Add(p[i] + m * (d / cos));
            }
            while (FirstCrossing(o, out int i, out int j))
            {
                if (j - i <= o.Count / 2) o.RemoveRange(i + 1, j - i);   // the loop between the crossing edges
                else o = o.GetRange(i + 1, j - i);
            }
            return o;
        }

        static float SegmentDistance(Vector2 q, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
            return (a + ab * t - q).magnitude;
        }

        static bool FirstCrossing(List<Vector2> p, out int i, out int j)
        {
            int n = p.Count;
            for (i = 0; i < n; i++)
                for (j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;
                    Vector2 a = p[i], b = p[(i + 1) % n], c = p[j], e = p[(j + 1) % n];
                    if (Side(a, b, c) * Side(a, b, e) < 0f && Side(c, e, a) * Side(c, e, b) < 0f) return true;
                }
            i = j = -1;
            return false;
        }

        static float Side(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);

        // The promenade they all stand on, the beach and the sea.
        static void Ground(Transform root, List<List<Vector2>> parks)
        {
            var outer = new List<Vector2> { new Vector2(West, Shore), new Vector2(East, Shore), new Vector2(East, North), new Vector2(West, North) };
            Mesh ground = Footprints.FlatWithHoles(outer, parks, 0f);
            var go = Shapes.Visual(root, "Promenade", ground, Palette.Sidewalk, Vector3.zero, Quaternion.identity, Vector3.one, 0.1f, false);
            go.AddComponent<MeshCollider>().sharedMesh = ground;
            // the beach a step down from the sea wall, and the sea (falling in puts you back, as anywhere off the map)
            Shapes.Box(root, "Sea wall", new Vector3((West + East) * 0.5f, 0.3f, Shore + 0.3f), new Vector3(East - West, 0.6f, 0.6f), Palette.LightGranite);
            GrindRail.Add(root, new Vector3(West + 2f, 0.6f, Shore + 0.3f), new Vector3(East - 2f, 0.6f, Shore + 0.3f), "Ledge");
            Shapes.Box(root, "Beach", new Vector3((West + East) * 0.5f, -1.6f, Shore - 14f), new Vector3(600f, 2f, 28f), Palette.Sand);
            Shapes.Box(root, "Sea", new Vector3((West + East) * 0.5f, -1.2f, Shore - 220f), new Vector3(1200f, 0.1f, 320f), Palette.Water, 0f, false, 0.85f);
            float h = 3f;
            Shapes.Box(root, "Wall W", new Vector3(West - 0.5f, h * 0.5f, (Shore + North) * 0.5f), new Vector3(1f, h, North - Shore), Palette.Concrete);
            Shapes.Box(root, "Wall E", new Vector3(East + 0.5f, h * 0.5f, (Shore + North) * 0.5f), new Vector3(1f, h, North - Shore), Palette.Concrete);
            Shapes.Box(root, "Wall N", new Vector3((West + East) * 0.5f, h * 0.5f, North + 0.5f), new Vector3(East - West + 2f, h, 1f), Palette.Concrete);
            // the boardwalk's stripe along the front
            var line = new List<Vector2> { new Vector2(West + 1f, PromenadeZ), new Vector2(East - 1f, PromenadeZ) };
            Shapes.Visual(root, "Bike path", Footprints.Strip(line, 3.2f, 0.004f), Palette.Asphalt, Vector3.zero, Quaternion.identity, Vector3.one, 0.1f, false);
        }

        // Venice's street section, west of the bowls: the ledges and the rail where they stand in the aerial photos.
        static void VeniceStreet(Transform v)
        {
            Ledge(v, new Vector3(-39f, 0f, 15.5f), 0f, 6f, 0.5f, 0.45f, Palette.LightGranite);
            Ledge(v, new Vector3(-30.5f, 0f, 1f), 0f, 8f, 0.5f, 0.4f, Palette.LightGranite);
            FlatRail(v, new Vector3(-33.5f, 0f, -8f), new Vector3(-33.5f, 0f, -3f), 0.38f);
            Ledge(v, new Vector3(-38f, 0f, 6f), 90f, 5f, 0.6f, 0.5f, Palette.Concrete);
            Bench(v, new Vector3(-42.5f, 0f, -1f), 0f);
        }

        static void Dressing(Transform root, Transform venice, Transform bondi, Transform prado)
        {
            // palms down the promenade at Venice, Norfolk pines behind Bondi, plane trees round the Prado
            foreach (float x in new[] { -58f, -50f, -42f, 0f, 8f })
                Trees.Palm(venice, new Vector3(x, 0f, -36f), Range(9f, 12f), Rng);
            foreach (Vector3 p in new[] { new Vector3(-20f, 0f, 9f), new Vector3(-8f, 0f, 13f), new Vector3(32f, 0f, 6f) })
                Tree(bondi, p, Range(1.0f, 1.2f));
            foreach (Vector3 p in new[] { new Vector3(-34f, 0f, 2f), new Vector3(-30f, 0f, 14f), new Vector3(36f, 0f, -4f), new Vector3(0f, 0f, 18f), new Vector3(20f, 0f, 14f) })
                Tree(prado, p, Range(0.9f, 1.1f));
            // lights at the parks' corners
            foreach (Vector3 p in new[] { new Vector3(-44f, 0f, -12f), new Vector3(-44f, 0f, 24f), new Vector3(-3f, 0f, 26f), new Vector3(2f, 0f, -8f) })
                LightPole(venice, p);
            foreach (Vector3 p in new[] { new Vector3(-15f, 0f, -7f), new Vector3(27f, 0f, 8f), new Vector3(4f, 0f, 13f) })
                LightPole(bondi, p);
            foreach (Vector3 p in new[] { new Vector3(-30f, 0f, -4f), new Vector3(30f, 0f, -8f), new Vector3(-8f, 0f, 14.5f), new Vector3(16f, 0f, -13f) })
                LightPole(prado, p);
            for (float x = West + 6f; x < East; x += 14f) Bench(root, new Vector3(x, 0f, Shore + 2.5f), 90f);
        }

        static void Goals(City city, Transform venice, Transform bondi, Transform prado)
        {
            const string clover = "Venice · clover bowl", snake = "Venice · snake run";
            city.AirGoal(venice, clover, "Air a metre out of the clover bowl", new Vector3(-30.5f, -3f, 13f), new Vector3(-12f, 0.8f, 24.5f), 1f);
            city.GrindGoal(venice, clover, "Grind 5 m of the clover bowl's coping", null, new Vector3(-31f, -0.5f, 13f), new Vector3(-12f, 0.6f, 25f), 5f);
            city.SpeedGoal(venice, snake, "Pump the snake run to 20 km/h", new Vector3(-29f, -2.5f, -6.5f), new Vector3(-9f, 0.5f, 12.5f), 20f / 3.6f);

            const string pool = "Bondi · bowl", street = "Bondi · street bowl";
            city.GrindGoal(bondi, pool, "Grind 4 m of the pool coping", null, new Vector3(-15.5f, -0.5f, -7f), new Vector3(0f, 0.6f, 5.5f), 4f);
            city.AirGoal(bondi, pool, "Air out of the deep end", new Vector3(-7f, -3.2f, -7f), new Vector3(0f, 0.8f, 5.5f), 0.8f);
            city.ComboGoal(bondi, street, "Bank a 5,000 point combo in the street bowl", new Vector3(0f, -1.5f, -15f), new Vector3(23f, 6f, 12f), 5000f);

            const string cl = "Marseille · clover", dbl = "Marseille · double bowl", east = "Marseille · east bowl";
            city.AirGoal(prado, cl, "Air out of the clover", new Vector3(-28.5f, -3f, -5f), new Vector3(-8.5f, 0.8f, 11.2f), 0.8f);
            city.GrindGoal(prado, dbl, "Grind 3 m of the spine", null, new Vector3(1f, -0.5f, 1.2f), new Vector3(11.5f, 0.6f, 3.4f), 3f);
            city.SpeedGoal(prado, east, "Pump the east bowl to 18 km/h", new Vector3(12.5f, -2f, -10.5f), new Vector3(28.5f, 0.5f, 7.5f), 18f / 3.6f);
        }
    }
}
