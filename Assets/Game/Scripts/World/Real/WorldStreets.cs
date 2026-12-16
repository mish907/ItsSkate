using System.Collections.Generic;
using UnityEngine;
using static FlickCity.CityBuilder;

namespace FlickCity
{
    /// <summary>
    /// The fifth map: famous street spots from around the world, each at real size among its own real streets, north up,
    /// side by side in walled blocks from west to east: the Place de la République in Paris, Dizengoff Square in Tel
    /// Aviv, Sankaku Koen (Triangle Park) in Osaka's Amerikamura, Freedom Plaza ("Pulaski") in Washington DC, the
    /// Southbank Undercroft in London and the Brooklyn Banks in New York; behind them, a second row: the Kulturforum's
    /// Piazzetta in Berlin, "Stalin" (Letná) in Prague and the Plaza de la República in Mexico City.
    /// The streets, squares, lawns, water, trees and every building's outline and height come from OpenStreetMap
    /// (<see cref="StreetsData"/>, made by Tools/osm2streets.py); so do the outlines the obstacles stand on (the
    /// monument's ring of water, the steps' outline, the fountain, the park, the raised plaza). Heights the map doesn't
    /// give were read off photos with people in them, so they're close but not measured.
    /// Map data (c) OpenStreetMap contributors, ODbL.
    /// </summary>
    public static class WorldStreets
    {
        enum Look { Paris, TelAviv, Osaka, Washington, London, NewYork, Berlin, Prague, Mexico }

        // where each place's own frame sits on the map; the blocks touch, west to east
        static readonly Vector3 RepubliqueAt = new Vector3(-360f, 0f, 0f);
        static readonly Vector3 DizengoffAt = new Vector3(-125f, 0f, 0f);
        static readonly Vector3 TriangleAt = new Vector3(30f, 0f, 0f);
        static readonly Vector3 PulaskiAt = new Vector3(230f, 0f, 0f);
        static readonly Vector3 SouthbankAt = new Vector3(460f, 0f, 0f);
        static readonly Vector3 BrooklynAt = new Vector3(660f, 0f, 0f);
        // the second row, to the north
        static readonly Vector3 KulturforumAt = new Vector3(-250f, 0f, 205f);
        static readonly Vector3 LetnaAt = new Vector3(-20f, 0f, 205f);
        static readonly Vector3 RevolucionAt = new Vector3(255f, 0f, 205f);

        static Transform root;
        /// <summary>Flat skate areas of the place being built, kept clear of bridge columns (they may stand on banks).</summary>
        static readonly List<List<Vector2>> keepClear = new List<List<Vector2>>();

        public static City Build()
        {
            Seed(9104);
            SpotExtras.ClearStreets();
            var city = new City();
            root = new GameObject("World Streets").transform;
            city.Root = root;

            Place("Place de la République", StreetsData.Republique, RepubliqueAt, Look.Paris, city, Republique);
            Place("Dizengoff Square", StreetsData.Dizengoff, DizengoffAt, Look.TelAviv, city, Dizengoff);
            Place("Sankaku Koen", StreetsData.Triangle, TriangleAt, Look.Osaka, city, Triangle);
            Place("Freedom Plaza", StreetsData.Pulaski, PulaskiAt, Look.Washington, city, Pulaski);
            Place("Southbank", StreetsData.Southbank, SouthbankAt, Look.London, city, Southbank);
            Place("Brooklyn Banks", StreetsData.Brooklyn, BrooklynAt, Look.NewYork, city, Brooklyn);
            Place("Kulturforum", StreetsData.Kulturforum, KulturforumAt, Look.Berlin, city, Kulturforum);
            Place("Letná", StreetsData.Letna, LetnaAt, Look.Prague, city, Letna);
            Place("Plaza de la República", StreetsData.Revolucion, RevolucionAt, Look.Mexico, city, Revolucion);

            FlushDetail(root);
            GrindRail.TrimBuried(root);
            StaticBatchingUtility.Combine(root.gameObject);
            return city;
        }

        // ------------------------------------------------------------------ a place and its streets

        delegate void SpotBuilder(Transform t, RealPlace d, City city);

        static void Place(string name, RealPlace d, Vector3 at, Look look, City city, SpotBuilder spot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = at;
            Matrix4x4 m = Matrix4x4.Translate(at);

            Shapes.Box(t, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(d.HalfX * 2f, 1f, d.HalfZ * 2f), Palette.Sidewalk, 0f, true, 0.06f);
            foreach (float[] s in d.Streets)
            {
                var line = new List<Vector2>();
                for (int i = 1; i + 1 < s.Length; i += 2) line.Add(new Vector2(s[i], s[i + 1]));
                foreach (List<Vector2> piece in ClipLine(line, d.HalfX, d.HalfZ))
                {
                    Detail.Add(Footprints.Strip(piece, s[0], 0.012f), m, Palette.Asphalt, 0.05f);
                    SpotExtras.Street(piece, s[0], m);
                }
            }
            Color paving = look == Look.Paris ? Palette.LightGranite : look == Look.Osaka || look == Look.London ? Palette.ParkConcrete
                : look == Look.NewYork ? Palette.BrickPaving : look == Look.Berlin || look == Look.Prague ? Palette.Granite
                : look == Look.Mexico ? Palette.LightGranite : Palette.Marble;
            foreach (float[] p in d.Squares) Flat(m, p, 0.006f, paving, 0.12f);
            foreach (float[] p in d.Green) Flat(m, p, 0.01f, Palette.Grass, 0.05f);
            foreach (float[] p in d.Water) Flat(m, p, 0.014f, Palette.Water, 0.85f);
            Buildings(t, d, look);

            float e = d.HalfX + 0.5f, n = d.HalfZ + 0.5f, h = 4f;
            Shapes.Box(t, "Wall W", new Vector3(-e, h * 0.5f, 0f), new Vector3(1f, h, n * 2f), Palette.Concrete);
            Shapes.Box(t, "Wall E", new Vector3(e, h * 0.5f, 0f), new Vector3(1f, h, n * 2f), Palette.Concrete);
            Shapes.Box(t, "Wall S", new Vector3(0f, h * 0.5f, -n), new Vector3(e * 2f, h, 1f), Palette.Concrete);
            Shapes.Box(t, "Wall N", new Vector3(0f, h * 0.5f, n), new Vector3(e * 2f, h, 1f), Palette.Concrete);

            keepClear.Clear();
            int spotsBefore = city.Spots.Count;
            spot(t, d, city);
            Decks(t, d);

            // the trees stand on whatever is under them: the street, a terrace, a raised plaza
            Physics.SyncTransforms();
            foreach (Vector2 p in Footprints.Ring(d.Trees))
            {
                if (!GroundAt(t, p, out float y, out Collider c) || c.name == "Building") continue;
                Tree(t, new Vector3(p.x, y, p.y), Range(0.85f, 1.15f));
            }

            // parked cars, the pavements' clutter and the wear of the streets and round the spots
            var life = new StreetLife.Place
            {
                T = t, HalfX = d.HalfX, HalfZ = d.HalfZ, Streets = d.Streets, Buildings = d.Buildings, Squares = d.Squares,
                Green = d.Green, Water = d.Water, DriveLeft = look == Look.London || look == Look.Osaka,
                Seed = 7100 + (int)look, Dumpsters = look == Look.Paris || look == Look.Prague ? 3 : 1,
            };
            for (int i = spotsBefore; i < city.Spots.Count; i++) life.Spots.Add(city.Spots[i].Position);
            StreetLife.Build(life);
        }

        static void Flat(Matrix4x4 m, float[] ring, float y, Color c, float gloss)
        {
            List<Vector2> p = Footprints.Ring(ring);
            if (p.Count >= 3) Detail.Add(Footprints.Flat(p, y), m, c, gloss);
        }

        static void Buildings(Transform t, RealPlace d, Look look)
        {
            var solids = new Shapes.MeshBatch();
            Palette.FacadeKind[] kinds = look == Look.Osaka
                ? new[] { Palette.FacadeKind.ConcreteGrid, Palette.FacadeKind.ConcreteGrid, Palette.FacadeKind.GlassTower, Palette.FacadeKind.BrickGrid }
                : look == Look.TelAviv ? new[] { Palette.FacadeKind.ConcreteGrid }
                : new[] { Palette.FacadeKind.BrickPiers, Palette.FacadeKind.ConcreteGrid };
            Color[] white = { Palette.MuseumWhite, new Color(0.90f, 0.88f, 0.82f), new Color(0.86f, 0.84f, 0.78f), new Color(0.80f, 0.79f, 0.74f) };
            Color[] stone = { Palette.ParisStone, new Color(0.80f, 0.75f, 0.64f), new Color(0.88f, 0.83f, 0.72f) };
            Color[] federal = { Palette.ParisStone, Palette.JerusalemStone, new Color(0.76f, 0.74f, 0.69f) };
            Color[] concrete = { new Color(0.66f, 0.64f, 0.60f), new Color(0.58f, 0.57f, 0.54f), new Color(0.72f, 0.70f, 0.66f) };
            Color[] mexico = { new Color(0.86f, 0.74f, 0.58f), new Color(0.80f, 0.62f, 0.52f), new Color(0.90f, 0.85f, 0.74f), new Color(0.72f, 0.70f, 0.66f) };
            Color[] prague = { new Color(0.88f, 0.82f, 0.66f), new Color(0.84f, 0.78f, 0.70f), Palette.ParisStone };
            if (look == Look.London) kinds = new[] { Palette.FacadeKind.ConcreteGrid };
            // the Monumento a la Revolución is mapped piece by piece (piers, the block over the arches, the dome): stone, no windows
            List<Vector2> monument = look == Look.Mexico ? Footprints.Ring(d.Shapes["Monument"]) : null;
            // at Southbank the hall stands on the Undercroft: it starts at the ceiling, walled in round the skate space
            List<Vector2> under = look == Look.London ? Footprints.Ring(d.Shapes["Undercroft"]) : null;
            foreach (float[] b in d.Buildings)
            {
                List<Vector2> p = Footprints.Ring(b, 3);
                if (p.Count < 3) continue;
                bool old = b[0] > 1.5f;
                float h = b[1], y0 = b[2];
                Color wall = look == Look.Paris ? Pick(stone) : look == Look.TelAviv ? Pick(white)
                    : look == Look.Washington ? Pick(federal) : look == Look.London ? Pick(concrete)
                    : look == Look.Mexico ? Pick(mexico) : look == Look.Prague ? Pick(prague)
                    : old ? Palette.Brick : Pick(Palette.Buildings);
                bool monumental = monument != null && Footprints.Inside(Footprints.Centre(p), monument);
                if (monumental) wall = h > 63f ? Palette.Bronze : y0 > 51f ? new Color(0.33f, 0.36f, 0.33f) : new Color(0.62f, 0.57f, 0.50f);
                if (under != null && y0 < 0.01f && Footprints.Inside(Footprints.Centre(under), p))
                {
                    y0 = UnderY;
                    GroundWalls(t, p, under, wall);
                }
                Mesh solid = Footprints.Prism(p, y0, h);
                solids.Add(solid, Matrix4x4.Translate(t.localPosition), wall, 0.1f);
                var col = new GameObject("Building");
                col.transform.SetParent(t, false);
                col.AddComponent<MeshCollider>().sharedMesh = solid;
                if (h - y0 < 6f || monumental) continue;
                // photo windows above a plain ground floor, and a cornice along the top
                Palette.FacadeKind kind = Pick(kinds);
                float from = y0 > 0.01f ? y0 : 4.2f;
                Matrix4x4 m = Matrix4x4.Translate(t.localPosition);
                Detail.Add(Footprints.Facade(p, from, h - 0.5f, Palette.Layout(kind)), m, Palette.Facade(kind, wall));
                Detail.Add(Footprints.Facade(p, h - 0.5f, h, Palette.Layout(kind), 0.12f), m, Palette.RoofEdge, 0.1f);
            }
            solids.Flush(root, "Buildings");
        }

        // ------------------------------------------------------------------ Paris: Place de la République

        // The square as rebuilt in 2013: one flat stone floor from the Monument à la République to the trees at the
        // south-east end, where the ground has risen about a metre by the time it meets the street; seven steps take it
        // down to the pavement there (OpenStreetMap's outline of the steps: they run full height along the north-east
        // side and die away at both ends, where the square slopes up to meet them).
        static readonly Vector2 StepsF = new Vector2(44.77f, -13.77f), StepsG = new Vector2(55.98f, -1.3f);
        static readonly Vector2 StepsH = new Vector2(94.69f, -36.12f), StepsI = new Vector2(82.42f, -49.49f);
        const float StepsTop = 1.05f, StepRise = 0.15f, StepRun = 0.48f;

        static void Republique(Transform t, RealPlace d, City city)
        {
            // the monument, centred on the ring of water round its foot
            Fit(Footprints.Ring(Nearest(d.Water, Vector2.zero)), out Vector2 c, out float r);
            Monument(t, c, r);

            // the terrace among the trees at the south-east end, and its steps
            var quad = new List<Vector2> { StepsF, StepsI, StepsH, StepsG };   // counter-clockwise from above
            Mesh slab = Slab(quad, new[] { 0f, 0f, StepsTop, StepsTop }, -0.3f);
            Shapes.MeshObject(t, "Terrace", slab, Palette.LightGranite, Vector3.zero, Quaternion.identity);
            // each edge taken the way the outline runs, so its outside is on the right
            StepsAlong(t, StepsH, StepsG, StepsTop, StepsTop, true, true);
            StepsAlong(t, StepsG, StepsF, StepsTop, 0f, true, false);
            StepsAlong(t, StepsI, StepsH, 0f, StepsTop, false, true);

            // the run-up to the steps: 30% of the way along them the trees leave a lane 7 m wide
            Vector2 inward = new Vector2(-0.6687f, -0.7434f), lane = Vector2.Lerp(StepsG, StepsH, 0.3f);

            // wooden benches among the trees, along the square (none in the lane)
            List<Vector2> square = Footprints.Ring(d.Shapes["Square"]);
            List<Vector2> trees = Footprints.Ring(d.Trees);
            Physics.SyncTransforms();
            for (int i = 0; i < trees.Count; i += 7)
            {
                Vector2 p = trees[i] + new Vector2(0.82f, 1.62f);   // 1.8 m off the tree, across the square's long axis
                if (!Footprints.Inside(p, square) || (p - c).magnitude < r + 3f) continue;
                Vector2 q = p - lane;
                float along = Vector2.Dot(q, inward), across = Mathf.Abs(Vector2.Dot(q, new Vector2(inward.y, -inward.x)));
                if (along > -1f && along < 14f && across < 3.2f) continue;
                if (GroundAt(t, p, out float y, out Collider hit) && hit.name != "Building")
                    Bench(t, new Vector3(p.x, y, p.y), 117f, 2.2f);
            }

            // lamps along the square
            foreach (Vector2 p in new[] { new Vector2(-30f, 10f), new Vector2(-10f, -18f), new Vector2(25f, 12f), new Vector2(30f, -40f), new Vector2(-55f, 40f) })
                Props.StreetLamp(root, Detail, t.TransformPoint(new Vector3(p.x, 0f, p.y)), new Vector3(0.45f, 0f, 0.89f));

            const string monument = "République · monument", steps = "République · seven steps", flat = "Place de la République";
            city.AddSpot(monument, Spot(t, c + new Vector2(-11.3f, -10.5f)), 47f);
            city.AddSpot(steps, Spot(t, lane + inward * 8f), 42f);
            city.AddSpot(flat, Spot(t, new Vector2(-40f, 22f)), 117f);
            city.Battle = new City.Spot { Name = flat, Position = Spot(t, new Vector2(-34f, 16f)), Yaw = 117f };

            city.GrindGoal(t, monument, "Grind 8 m round the fountain's rim", null,
                new Vector3(c.x - r - 1f, -0.3f, c.y - r - 1f), new Vector3(c.x + r + 1f, 1.3f, c.y + r + 1f), 8f);
            Vector2 a = Vector2.Lerp(StepsG, StepsH, 0.3f), b = Vector2.Lerp(StepsG, StepsH, 0.7f), outward = -inward;
            Bounds(t, new[] { a, b, a + inward * 2.5f, b + inward * 2.5f }, 0.7f, 3.5f, out Vector3 f0, out Vector3 f1);
            Bounds(t, new[] { a + outward * 3.8f, b + outward * 3.8f, a + outward * 9f, b + outward * 9f }, -0.3f, 0.35f, out Vector3 l0, out Vector3 l1);
            city.TrickGoal(t, steps, "Ollie down the seven steps", null, f0, f1, l0, l1, 0.6f);
            city.ComboGoal(t, flat, "Bank a 4,000 point combo on the square", new Vector3(-90f, -1f, -60f), new Vector3(60f, 6f, 100f), 4000f);
        }

        // The Monument à la République (1883): a ring of shallow water with a low stone rim, the round base, the drum
        // with its bronze reliefs, the pedestal with Liberty, Equality and Fraternity, and Marianne, 9.5 m of bronze,
        // 25 m up at the top of her olive branch.
        static void Monument(Transform t, Vector2 c, float r)
        {
            float rimIn = r - 0.4f, rimTop = 0.34f;
            Cyl(t, "Basin", c, rimIn, -0.2f, 0.18f, Palette.Granite);
            Shapes.MeshObject(t, "Basin rim", Shapes.RingMesh(rimIn, r, rimTop + 0.1f, 0f, 360f, 64), Palette.LightGranite,
                new Vector3(c.x, rimTop, c.y), Quaternion.identity);
            Shapes.Visual(t, "Water", Shapes.RingMesh(6.6f, rimIn, 0.02f, 0f, 360f, 64), Palette.Water,
                new Vector3(c.x, 0.26f, c.y), Quaternion.identity, Vector3.one, 0.85f, false);
            RingRails(t, c, r - 0.2f, rimTop, 56);

            Cyl(t, "Base", c, 6.6f, 0f, 0.5f, Palette.LightGranite);
            Cyl(t, "Base step", c, 6.1f, 0.5f, 1.0f, Palette.Marble);
            Cyl(t, "Drum", c, 5.0f, 1.0f, 4.4f, Palette.Marble);
            Cyl(t, "Reliefs", c, 5.04f, 2.0f, 3.3f, Palette.Bronze, false);
            Cyl(t, "Pedestal", c, 3.0f, 4.4f, 15.3f, Palette.Marble);
            Cyl(t, "Cornice", c, 3.4f, 15.3f, 15.8f, Palette.Marble);
            for (int k = 0; k < 3; k++)
            {
                float yaw = 40f + 120f * k;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Shapes.Box(t, "Figure", new Vector3(c.x, 5.7f, c.y) + dir * 3.6f, new Vector3(1.7f, 2.6f, 1.5f), Palette.Marble, yaw);
            }
            // a bronze lion on the base, looking down the Boulevard du Temple
            Vector3 lion = Quaternion.Euler(0f, 220f, 0f) * Vector3.forward;
            Shapes.Box(t, "Lion", new Vector3(c.x, 0.5f + 0.75f, c.y) + lion * 5.9f, new Vector3(2.8f, 1.5f, 1.1f), Palette.Bronze, 220f + 90f);
            // Marianne
            Cyl(t, "Marianne", c, 1.2f, 15.8f, 21.2f, Palette.Bronze, false);
            Cyl(t, "Marianne", c, 0.75f, 21.2f, 23.4f, Palette.Bronze, false);
            Shapes.Visual(t, "Marianne", Shapes.Sphere, Palette.Bronze, new Vector3(c.x, 23.9f, c.y), Quaternion.identity, Vector3.one * 0.9f);
            Shapes.Bar(t, "Arm", new Vector3(c.x + 0.6f, 23f, c.y), new Vector3(c.x + 1.0f, 25.2f, c.y - 0.3f), 0.35f, Palette.Bronze, false);
        }

        // Seven steps of 15 cm down from a terrace edge a→b (its heights ha, hb at the ends) to the pavement outside it.
        // Where the edge is lower the lower steps run on and the upper ones end, so the flight dies away into the ground;
        // at a full-height end the steps run on round the corner (they overlap the next flight's, the higher one shows).
        static void StepsAlong(Transform t, Vector2 a, Vector2 b, float ha, float hb, bool turnA, bool turnB)
        {
            Vector2 u = (b - a).normalized, n = new Vector2(u.y, -u.x);   // n: outward (to the right of a counter-clockwise edge)
            float len = (b - a).magnitude;
            for (int i = 0; i < 6; i++)
            {
                float drop = StepRise * (i + 1);
                // where along the edge the terrace stands higher than this step's top
                float s0 = 0f, s1 = len;
                if (ha < drop + 0.01f) s0 = len * (drop - ha) / (hb - ha);
                if (hb < drop + 0.01f) s1 = len * (ha - drop) / (ha - hb);
                if (s1 - s0 < 0.3f) continue;
                float ext0 = ha >= StepsTop - 0.01f && turnA ? StepRun * (i + 1) : 0f;
                float ext1 = hb >= StepsTop - 0.01f && turnB ? StepRun * (i + 1) : 0f;
                Vector2 off = n * (StepRun * (i + 0.5f));
                Vector2 p0 = a + u * (s0 - ext0) + off, p1 = a + u * (s1 + ext1) + off;
                float y0 = Mathf.Lerp(ha, hb, s0 / len) - drop, y1 = Mathf.Lerp(ha, hb, s1 / len) - drop;
                Shapes.SlopedBox(t, "Step", new Vector3(p0.x, Mathf.Max(0f, y0), p0.y), new Vector3(p1.x, Mathf.Max(0f, y1), p1.y),
                    StepRun + 0.002f, Mathf.Max(y0, y1) + 0.3f, Palette.LightGranite);
            }
            // the nosing of the top step is grindable
            Vector2 g0 = a - n * 0.06f, g1 = b - n * 0.06f;
            if (ha > 0.3f && hb > 0.3f)
                GrindRail.Add(t, new Vector3(g0.x, ha, g0.y), new Vector3(g1.x, hb, g1.y), "Ledge");
        }

        // ------------------------------------------------------------------ Tel Aviv: Dizengoff Square

        // Back at street level since 2018: a round paved square inside the traffic circle, eight lawns in a ring, and
        // in the middle Yaacov Agam's Fire and Water fountain: a pool 17.5 m across with a low stone rim you can sit on
        // (and grind), and the stack of steel rings in its centre.
        static void Dizengoff(Transform t, RealPlace d, City city)
        {
            Fit(Footprints.Ring(Nearest(d.Water, Vector2.zero, true)), out Vector2 c, out float r);
            float rimIn = r - 0.35f, rimTop = 0.45f;
            Cyl(t, "Pool floor", c, rimIn, -0.2f, 0.25f, Palette.Granite);
            Shapes.MeshObject(t, "Pool rim", Shapes.RingMesh(rimIn, r, rimTop + 0.1f, 0f, 360f, 64), Palette.Granite,
                new Vector3(c.x, rimTop, c.y), Quaternion.identity);
            Shapes.Visual(t, "Water", Shapes.RingMesh(2.45f, rimIn, 0.02f, 0f, 360f, 64), Palette.Water,
                new Vector3(c.x, 0.34f, c.y), Quaternion.identity, Vector3.one, 0.85f, false);
            RingRails(t, c, r - 0.17f, rimTop, 48);
            // Fire and Water: a column and four steel rings, 6 m up
            Cyl(t, "Inner basin", c, 2.4f, 0f, 0.55f, Palette.Granite);
            Cyl(t, "Column", c, 0.8f, 0.55f, 2.3f, Palette.DarkMetal);
            float[,] rings = { { 2.6f, 2.3f, 2.9f }, { 3.1f, 3.2f, 3.9f }, { 2.7f, 4.2f, 4.8f }, { 1.8f, 5.1f, 5.7f } };
            for (int k = 0; k < 4; k++) Cyl(t, "Ring", c, rings[k, 0], rings[k, 1], rings[k, 2], k % 2 == 0 ? Palette.Metal : Palette.DarkMetal);
            Cyl(t, "Column", c, 0.6f, 2.3f, 5.1f, Palette.DarkMetal);

            // a bench on the inside of each lawn, facing the fountain
            foreach (float[] g in d.Green)
            {
                List<Vector2> p = Footprints.Ring(g);
                Vector2 dir = (Footprints.Centre(p) - c).normalized;
                float inner = float.MaxValue;
                foreach (Vector2 q in p) inner = Mathf.Min(inner, (q - c).magnitude);
                if (inner > 25f) continue;
                Vector2 at = c + dir * (inner - 1.1f);
                Bench(t, new Vector3(at.x, 0f, at.y), Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 90f, 2.4f);
            }
            foreach (float deg in new[] { 0f, 90f, 180f, 270f })
            {
                Vector3 dir = Quaternion.Euler(0f, deg + 45f, 0f) * Vector3.forward;
                Props.StreetLamp(root, Detail, t.TransformPoint(new Vector3(c.x, 0f, c.y) + dir * 30f), -dir);
            }

            const string spot = "Dizengoff Square · fountain";
            city.AddSpot(spot, Spot(t, c + new Vector2(0f, -11.6f)), 0f);
            city.AddSpot("Dizengoff Square", Spot(t, c + new Vector2(-20.5f, -1f)), 90f);
            city.GrindGoal(t, spot, "Grind 6 m of the fountain's rim", null,
                new Vector3(c.x - r - 1f, -0.3f, c.y - r - 1f), new Vector3(c.x + r + 1f, 1.5f, c.y + r + 1f), 6f);
            city.SpeedGoal(t, spot, "Carve round the fountain at 18 km/h",
                new Vector3(c.x - 30f, -0.5f, c.y - 30f), new Vector3(c.x + 30f, 1.5f, c.y + 30f), 18f / 3.6f);
        }

        // ------------------------------------------------------------------ Osaka: Sankaku Koen, Amerikamura

        // The triangle of paving where Amerikamura's skaters meet, with the police box (koban) in its south-east corner:
        // a low stage four steps up all the way round, big trees in round planters on top, the clock.
        static void Triangle(Transform t, RealPlace d, City city)
        {
            List<Vector2> park = Footprints.Ring(d.Shapes["Park"]);
            const float rise = 0.15f, run = 0.35f;
            List<Vector2> top = park;
            for (int i = 0; i < 4; i++)
            {
                top = Inset(park, run * i);
                Mesh m = Footprints.Prism(top, 0f, rise * (i + 1));
                Shapes.MeshObject(t, "Step", m, Palette.ParkConcrete, Vector3.zero, Quaternion.identity);
            }
            float topY = rise * 4f;
            for (int i = 0; i < top.Count; i++)
            {
                Vector2 a = top[i], b = top[(i + 1) % top.Count], u = (b - a).normalized;
                if ((b - a).magnitude < 1.2f) continue;
                Vector2 n = new Vector2(-u.y, u.x) * 0.06f;   // just inside the edge
                GrindRail.Add(t, new Vector3(a.x + u.x * 0.3f + n.x, topY, a.y + u.y * 0.3f + n.y),
                    new Vector3(b.x - u.x * 0.3f + n.x, topY, b.y - u.y * 0.3f + n.y), "Ledge");
            }
            // the big trees, each in a round planter you can sit on
            foreach (Vector2 p in new[] { new Vector2(-6f, 4f), new Vector2(-2.5f, 9.5f), new Vector2(-7.5f, -7f), new Vector2(1.5f, -2f) })
            {
                if (!Footprints.Inside(p, top)) continue;
                Shapes.MeshObject(t, "Planter", Shapes.RingMesh(1.15f, 1.5f, 0.45f, 0f, 360f, 32), Palette.ParkConcrete,
                    new Vector3(p.x, topY + 0.42f, p.y), Quaternion.identity);
                Shapes.Visual(t, "Soil", Shapes.Cylinder, Palette.Trunk, new Vector3(p.x, topY + 0.3f, p.y), Quaternion.identity, new Vector3(2.3f, 0.01f, 2.3f), 0.05f, false);
                RingRails(t, p, 1.32f, topY + 0.42f, 16);
                Tree(t, new Vector3(p.x, topY + 0.3f, p.y), Range(1.15f, 1.35f));
            }
            // the clock on its post at the west edge
            Vector2 clock = Footprints.Centre(top) + new Vector2(-7.4f, 1f);
            if (Footprints.Inside(clock, top))
            {
                Shapes.Bar(t, "Clock post", new Vector3(clock.x, topY, clock.y), new Vector3(clock.x, topY + 3.3f, clock.y), 0.16f, Palette.DarkMetal);
                Shapes.Box(t, "Clock", new Vector3(clock.x, topY + 3.7f, clock.y), new Vector3(0.85f, 0.85f, 0.2f), Palette.MuseumWhite, 90f, false);
            }
            Vector2 mid = Footprints.Centre(park);
            foreach (Vector2 p in new[] { new Vector2(-14.5f, 8f), new Vector2(-14.5f, -10f), new Vector2(9f, 8f) })
                Props.StreetLamp(root, Detail, t.TransformPoint(new Vector3(mid.x + p.x, 0f, mid.y + p.y)), new Vector3(-p.x, 0f, 0f));

            const string spot = "Triangle Park · Osaka";
            Vector2 start = mid + new Vector2(-14.2f, -2f);
            city.AddSpot(spot, Spot(t, start), 90f);
            city.AddSpot("Triangle Park · on the stage", Spot(t, mid + new Vector2(-3f, -10.5f)), 0f);
            Bounds(t, park.ToArray(), topY - 0.05f, topY + 3f, out Vector3 a0, out Vector3 a1);
            Vector3 b0 = a0 - new Vector3(6f, 0f, 6f), b1 = a1 + new Vector3(6f, 0f, 6f);
            b0.y = -0.3f; b1.y = 0.2f;
            city.TrickGoal(t, spot, "Ollie off the stage", null, a0, a1, b0, b1, 0.4f);
            city.GrindGoal(t, spot, "Grind round a tree planter", null, new Vector3(a0.x, topY + 0.2f, a0.z), new Vector3(a1.x, topY + 1.5f, a1.z), 1.5f);
        }

        // ------------------------------------------------------------------ Washington: Freedom Plaza ("Pulaski")

        // Robert Venturi's plaza of 1980: a stone platform 0.6 m high inlaid with L'Enfant's plan of the city in white
        // stone on dark, its edges the ledges skaters made famous; the fountain block at the west end, Pulaski on his horse
        // at the east, planters along both long sides, the flagpoles.
        static void Pulaski(Transform t, RealPlace d, City city)
        {
            const float H = 0.6f;
            // OSM maps the platform's edge, a band a metre wide round three sides of it, not the platform itself:
            // the platform is everything that band goes round
            List<Vector2> platform = Hull(Footprints.Ring(d.Shapes["Platform"]));
            Shapes.MeshObject(t, "Platform", Footprints.Prism(platform, 0f, H), Palette.Granite, Vector3.zero, Quaternion.identity);
            Matrix4x4 m = Matrix4x4.Translate(t.localPosition);
            foreach (float[] line in d.Lines)
            {
                var pts = new List<Vector2>();
                for (int i = 0; i + 1 < line.Length; i += 2) pts.Add(new Vector2(line[i], line[i + 1]));
                Detail.Add(Footprints.Strip(pts, 1.0f, H + 0.006f), m, Palette.Marble, 0.2f);
            }
            EdgeRails(t, platform, H);

            foreach (float[] g in d.Green)
            {
                List<Vector2> p = Footprints.Ring(g);
                if (Footprints.Inside(Footprints.Centre(p), platform))
                {
                    Detail.Add(Footprints.Flat(p, H + 0.01f), m, Palette.Grass, 0.05f);   // the lawns in the plan
                    continue;
                }
                Vector2 lo = p[0], hi = p[0];
                foreach (Vector2 q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
                if (Mathf.Min(hi.x - lo.x, hi.y - lo.y) > 3.5f) continue;
                // a raised planter along the side of the plaza
                Shapes.MeshObject(t, "Planter", Footprints.Prism(p, 0f, 0.45f), Palette.LightGranite, Vector3.zero, Quaternion.identity);
                Detail.Add(Footprints.Flat(p, 0.455f), m, Palette.Grass, 0.05f);
                EdgeRails(t, p, 0.45f);
            }

            // the fountain: a granite block 0.9 m high, the basin full to the brim
            List<Vector2> block = Footprints.Ring(d.Shapes["FountainSurround"]);
            Shapes.MeshObject(t, "Fountain", Footprints.Prism(block, 0f, 0.9f), Palette.LightGranite, Vector3.zero, Quaternion.identity);
            Detail.Add(Footprints.Flat(Footprints.Ring(d.Shapes["Fountain"]), 0.905f), m, Palette.Water, 0.85f);
            EdgeRails(t, block, 0.9f);

            // Pulaski, 1910: a tall granite plinth and the general on his horse, facing west along Pennsylvania Avenue
            List<Vector2> plinth = Footprints.Ring(d.Shapes["Statue"]);
            Shapes.MeshObject(t, "Plinth", Footprints.Prism(plinth, 0f, 4.2f), Palette.LightGranite, Vector3.zero, Quaternion.identity);
            Vector2 s = Footprints.Centre(plinth);
            Shapes.Box(t, "Horse", new Vector3(s.x, 5.9f, s.y), new Vector3(2.9f, 1.2f, 1.0f), Palette.Bronze, 0f, false);
            Shapes.Box(t, "Horse", new Vector3(s.x - 1.6f, 6.7f, s.y), new Vector3(0.9f, 1.3f, 0.6f), Palette.Bronze, 0f, false);
            foreach (Vector2 leg in new[] { new Vector2(-1.1f, -0.35f), new Vector2(-1.1f, 0.35f), new Vector2(1.1f, -0.35f), new Vector2(1.1f, 0.35f) })
                Shapes.Bar(t, "Leg", new Vector3(s.x + leg.x, 4.2f, s.y + leg.y), new Vector3(s.x + leg.x, 5.4f, s.y + leg.y), 0.25f, Palette.Bronze, false);
            Cyl(t, "Rider", s + new Vector2(0.1f, 0f), 0.35f, 6.4f, 7.7f, Palette.Bronze, false);
            Shapes.Visual(t, "Rider", Shapes.Sphere, Palette.Bronze, new Vector3(s.x + 0.1f, 7.95f, s.y), Quaternion.identity, Vector3.one * 0.42f);

            foreach (Vector2 p in new[] { new Vector2(-65.35f, -16.25f), new Vector2(-47.85f, -16.25f) })
                Shapes.Bar(t, "Flagpole", new Vector3(p.x, 0f, p.y), new Vector3(p.x, 18f, p.y), 0.16f, Palette.Metal);
            foreach (float x in new[] { -60f, -25f, 10f, 45f })
            {
                Props.StreetLamp(root, Detail, t.TransformPoint(new Vector3(x, 0f, -17.3f)), Vector3.back);
                Props.StreetLamp(root, Detail, t.TransformPoint(new Vector3(x, 0f, 22.6f)), Vector3.forward);
            }

            const string spot = "Pulaski · ledges";
            city.AddSpot(spot, Spot(t, new Vector2(-8f, -17.4f)), 0f);
            city.AddSpot("Freedom Plaza · L'Enfant's plan", Spot(t, new Vector2(-20f, 3f)), 90f);
            Bounds(t, platform.ToArray(), H - 0.3f, H + 1.3f, out Vector3 a0, out Vector3 a1);
            city.GrindGoal(t, spot, "Grind 6 m of the Pulaski ledge", null, a0 - new Vector3(1.5f, 0f, 1.5f), a1 + new Vector3(1.5f, 0f, 1.5f), 6f);
            Bounds(t, platform.ToArray(), H - 0.2f, H + 1.5f, out a0, out a1);
            city.ManualGoal(t, spot, "Manual 10 m across L'Enfant's plan", a0, a1, 10f);
            Bounds(t, platform.ToArray(), H, H + 3f, out a0, out a1);
            Vector3 l0 = a0 - new Vector3(8f, 0f, 8f), l1 = a1 + new Vector3(8f, 0f, 8f);
            l0.y = -0.3f; l1.y = 0.3f;
            city.TrickGoal(t, spot, "Kickflip off the plaza", TrickId.Kickflip, a0, a1, l0, l1, 0.4f);
        }

        // ------------------------------------------------------------------ London: the Undercroft, Southbank

        // The covered space under the Queen Elizabeth Hall (1967), skated since the 1970s and kept by the Long Live
        // Southbank campaign: a low concrete ceiling on a grid of square pillars, open to the river walk on its north-west
        // side, banks up to the walls along the back, a raised level at the east end with a bank and steps down from it,
        // and low blocks; every surface painted. Its outline is OpenStreetMap's; what stands inside it (where the banks,
        // steps and blocks are, how high) was read off photos, so it is close, not measured.
        const float UnderY = 3.6f;
        static readonly Color[] Paint =
        {
            new Color(0.85f, 0.20f, 0.25f), new Color(0.20f, 0.55f, 0.85f), new Color(0.95f, 0.80f, 0.20f), new Color(0.30f, 0.75f, 0.35f),
            new Color(0.60f, 0.30f, 0.75f), new Color(0.95f, 0.50f, 0.15f), new Color(0.92f, 0.92f, 0.90f), new Color(0.12f, 0.12f, 0.14f),
        };

        static void Southbank(Transform t, RealPlace d, City city)
        {
            List<Vector2> u = Footprints.Ring(d.Shapes["Undercroft"]);
            Vector2 along = new Vector2(0.727f, 0.687f), across = new Vector2(-0.687f, 0.727f);   // the hall's grid
            float gridYaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg;
            Matrix4x4 m = Matrix4x4.Translate(t.localPosition);
            Shapes.MeshObject(t, "Ceiling", Footprints.Prism(u, UnderY - 0.05f, UnderY + 0.8f), Palette.Concrete, Vector3.zero, Quaternion.identity);
            Detail.Add(Footprints.Flat(u, 0.008f), m, Palette.Sidewalk, 0.06f);

            // the sides: open to the river walk, walled (and painted) elsewhere, banks up to the walls along the back
            Vector2 openMid = Vector2.zero, openOut = Vector2.up;
            for (int i = 0; i < u.Count; i++)
            {
                Vector2 a = u[i], b = u[(i + 1) % u.Count], e = b - a, nOut = new Vector2(e.y, -e.x).normalized;
                float len = e.magnitude, yaw = Mathf.Atan2(e.x, e.y) * Mathf.Rad2Deg;
                Vector2 mid = (a + b) * 0.5f;
                if (Vector2.Dot(nOut, across) > 0.8f) { openMid = mid; openOut = nOut; continue; }
                Vector2 wc = mid + nOut * 0.2f;
                Shapes.Box(t, "Wall", new Vector3(wc.x, UnderY * 0.5f, wc.y), new Vector3(0.4f, UnderY, len + 0.4f), Palette.Concrete, yaw);
                bool banked = mid.x < 4.5f && len > 4f;
                for (float s = 1.5f; s < len - 1.5f; s += Range(2.5f, 4.5f))
                {
                    Vector2 c = a + e.normalized * s - nOut * 0.02f;
                    float w = Range(1.6f, 3.2f), h = Range(0.8f, 1.6f), y = banked ? Range(1.5f, 3.4f - h * 0.5f) : Range(0.5f + h * 0.5f, 3.3f - h * 0.5f);
                    Detail.Box(t.TransformPoint(new Vector3(c.x, y, c.y)), new Vector3(0.03f, h, w), yaw, Pick(Paint), 0.25f);
                }
                if (!banked) continue;
                const float run = 2.6f, H = 1.3f;
                Vector2 ins = -nOut * run;
                var quad = new List<Vector2> { a, b, b + ins, a + ins };
                Shapes.MeshObject(t, "Bank", Slab(quad, new[] { H, H, 0f, 0f }, -0.3f), Palette.Concrete, Vector3.zero, Quaternion.identity);
            }

            // the raised level at the east end: a bank down from its south half, three steps from its north half
            List<Vector2> plat = ClipPoly(u, Vector2.right, 12f);
            Shapes.MeshObject(t, "Platform", Footprints.Prism(plat, 0f, 0.9f), Palette.Concrete, Vector3.zero, Quaternion.identity);
            List<Vector2> bank = ClipPoly(ClipPoly(ClipPoly(u, Vector2.right, 8.6f), Vector2.left, -12f), Vector2.down, -6f);
            var bh = new float[bank.Count];
            for (int i = 0; i < bank.Count; i++) bh[i] = (bank[i].x - 8.6f) / 3.4f * 0.9f;
            Shapes.MeshObject(t, "Bank", Slab(bank, bh, -0.3f), Palette.Concrete, Vector3.zero, Quaternion.identity);
            Stairs(t, new Vector3(12f, 0.9f, 11.6f), 90f, 11.2f, 0.3f, 0.45f, 0f, Palette.Concrete);
            GrindRail.Add(t, new Vector3(11.95f, 0.9f, 6.3f), new Vector3(11.95f, 0.9f, 16.9f), "Ledge");

            // the pillars, on the hall's grid, a band of paint on each, a strip light beside each
            for (int i = -6; i <= 6; i++)
                for (int j = -6; j <= 6; j++)
                {
                    Vector2 p = along * (i * 7.5f) + across * (j * 7.5f);
                    if (!Footprints.Inside(p, u) || EdgeDistance(p, u) < 3.4f || (p.x > 7.6f && p.x < 13.5f)) continue;
                    Shapes.Box(t, "Pillar", new Vector3(p.x, UnderY * 0.5f, p.y), new Vector3(0.9f, UnderY, 0.9f), Palette.Concrete, gridYaw);
                    Detail.Box(t.TransformPoint(new Vector3(p.x, 1.2f, p.y)), new Vector3(0.94f, Range(1.2f, 2f), 0.94f), gridYaw, Pick(Paint), 0.25f);
                    Vector2 l = p + along * 3.75f;
                    if (Footprints.Inside(l, u))
                        Detail.Box(t.TransformPoint(new Vector3(l.x, UnderY - 0.1f, l.y)), new Vector3(0.14f, 0.06f, 1.5f), gridYaw + 90f, Palette.Lamp, 0.9f);
                }

            // the blocks, between the pillars
            int blocks = 0;
            for (int j = -3; j <= 3 && blocks < 5; j++)
                for (int i = -3; i <= 3 && blocks < 5; i++)
                {
                    Vector2 p = along * ((i + 0.5f) * 7.5f) + across * ((j + 0.5f) * 7.5f);
                    if (!Footprints.Inside(p, u) || EdgeDistance(p, u) < 4.2f || p.x > 6.5f) continue;
                    Ledge(t, new Vector3(p.x, 0f, p.y), blocks % 2 == 0 ? gridYaw : gridYaw + 90f, 2.6f, 0.7f, blocks % 3 == 1 ? 0.55f : 0.45f, Pick(Paint));
                    blocks++;
                }

            // the river: the Queen's Walk (OSM way 4338129) runs along the hall, the Thames beyond its wall
            Vector2[] walk = { new Vector2(-97.1f, -77.5f), new Vector2(-79.6f, -59.3f), new Vector2(-62.9f, -33.4f), new Vector2(-54.5f, -20.5f),
                new Vector2(-46.4f, -10.8f), new Vector2(-38.2f, -1.9f), new Vector2(-30.6f, 5.6f), new Vector2(4.4f, 39.6f), new Vector2(35.8f, 62.8f),
                new Vector2(74.7f, 87.8f), new Vector2(97.1f, 100.4f) };
            var shore = new List<Vector2>();
            for (int i = 0; i < walk.Length; i++)
            {
                Vector2 dir = (walk[Mathf.Min(i + 1, walk.Length - 1)] - walk[Mathf.Max(i - 1, 0)]).normalized;
                shore.Add(walk[i] + new Vector2(-dir.y, dir.x) * 12f);   // 12 m to the river side
            }
            for (int i = 0; i + 1 < shore.Count; i++)
            {
                Vector2 a = shore[i], b = shore[i + 1], e = b - a;
                Shapes.Box(t, "River wall", new Vector3((a.x + b.x) * 0.5f, 0.55f, (a.y + b.y) * 0.5f), new Vector3(0.45f, 1.1f, e.magnitude + 0.3f),
                    Palette.Granite, Mathf.Atan2(e.x, e.y) * Mathf.Rad2Deg);
            }
            var river = new List<Vector2>(shore) { new Vector2(-300f, 300f) };
            river = ClipPoly(ClipPoly(ClipPoly(ClipPoly(river, Vector2.right, -d.HalfX), Vector2.left, -d.HalfX), Vector2.up, -d.HalfZ), Vector2.down, -d.HalfZ);
            if (river.Count >= 3) Detail.Add(Footprints.Flat(river, 0.02f), m, Palette.Water, 0.85f);

            const string spot = "Southbank · Undercroft";
            Vector2 start = openMid - openOut * 3.5f;
            city.AddSpot(spot, Spot(t, start, UnderY - 0.5f), Mathf.Atan2(-openOut.x, -openOut.y) * Mathf.Rad2Deg);
            Bounds(t, u.ToArray(), -0.3f, 1.6f, out Vector3 a0, out Vector3 a1);
            city.GrindGoal(t, spot, "Grind a block under the Southbank", null, a0, a1, 2f);
            city.TrickGoal(t, spot, "Ollie off the Southbank platform", null, new Vector3(12f, 0.6f, -8f), new Vector3(26f, 3f, 18f),
                new Vector3(4f, -0.3f, -8f), new Vector3(12f, 0.35f, 18f), 0.5f);
            Bounds(t, u.ToArray(), -1f, 4f, out a0, out a1);
            city.ComboGoal(t, spot, "Bank a 3,000 point combo in the Undercroft", a0, a1, 3000f);
        }

        // ------------------------------------------------------------------ Berlin: the Kulturforum's Piazzetta

        // The Piazzetta is a granite plane over a car park, mapped as a roof falling toward 109 degrees (east-south-east):
        // highest along the museums' foyer on its west side, lowest on the east, where a lower terrace (mapped as a 2 m
        // part beside it) runs along Herbert-von-Karajan-Straße with steps down to the street. The map's heights count
        // from the car park's floor; these are brought down to what stands above the street.
        const float PiazzaLow = 2.3f, PiazzaHigh = 4.3f, TerraceY = 1.2f;

        static void Kulturforum(Transform t, RealPlace d, City city)
        {
            List<Vector2> pz = Footprints.Ring(d.Shapes["Piazzetta"]);
            List<Vector2> terrace = Footprints.Ring(d.Shapes["Edge"]);
            Vector2 up = new Vector2(-Mathf.Sin(109.2f * Mathf.Deg2Rad), -Mathf.Cos(109.2f * Mathf.Deg2Rad));
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (Vector2 q in pz) { lo = Mathf.Min(lo, Vector2.Dot(q, up)); hi = Mathf.Max(hi, Vector2.Dot(q, up)); }
            float H(Vector2 q) => Mathf.Lerp(PiazzaLow, PiazzaHigh, (Vector2.Dot(q, up) - lo) / (hi - lo));
            Shapes.MeshObject(t, "Piazzetta", Slope(pz, H, 0f), Palette.Granite, Vector3.zero, Quaternion.identity);
            Shapes.MeshObject(t, "Terrace", Footprints.Prism(terrace, 0f, TerraceY), Palette.Granite, Vector3.zero, Quaternion.identity);
            // the forecourt at the top, in front of the museums' doors, level with the top of the slope
            List<Vector2> fore = Footprints.Ring(d.Shapes["Forecourt"]);
            Shapes.MeshObject(t, "Forecourt", Footprints.Prism(fore, 0f, PiazzaHigh), Palette.Granite, Vector3.zero, Quaternion.identity);

            // the east side of the Piazzetta: a bank down to the terrace, a granite edge along its top
            Vector2 east = -up;
            Vector2 bankA = Vector2.zero, bankB = Vector2.zero;
            for (int i = 0; i < pz.Count; i++)
            {
                Vector2 a = pz[i], b = pz[(i + 1) % pz.Count], e = b - a, nOut = new Vector2(e.y, -e.x).normalized;
                if (e.magnitude < 20f || Vector2.Dot(nOut, east) < 0.9f) continue;
                const float run = 2.2f;
                Vector2 o = nOut * run;
                var quad = new List<Vector2> { a, a + o, b + o, b };
                Shapes.MeshObject(t, "Bank", Slab(quad, new[] { H(a), TerraceY, TerraceY, H(b) }, 0f), Palette.Granite, Vector3.zero, Quaternion.identity);
                Vector2 u = e.normalized, inn = -nOut * 0.06f;
                GrindRail.Add(t, new Vector3(a.x + u.x * 0.5f + inn.x, H(a), a.y + u.y * 0.5f + inn.y),
                    new Vector3(b.x - u.x * 0.5f + inn.x, H(b), b.y - u.y * 0.5f + inn.y), "Ledge");
                bankA = a; bankB = b;
            }

            // steps from the terrace down to the street where the map has them, a handrail down the middle of one
            Vector2[] steps = { new Vector2(31.4f, -17.5f), new Vector2(26.2f, -35.7f), new Vector2(35.4f, -5.2f), new Vector2(39.8f, 7.8f) };
            Vector3 railTop = Vector3.zero, railFoot = Vector3.zero;
            for (int k = 0; k < steps.Length; k++)
            {
                if (!NearestEdge(terrace, steps[k], out Vector2 at, out Vector2 nOut) || Vector2.Dot(nOut, east) < 0.5f) continue;
                float yaw = Mathf.Atan2(-nOut.x, -nOut.y) * Mathf.Rad2Deg;
                Stairs(t, new Vector3(at.x, TerraceY, at.y), yaw, 3.6f, 0.17f, 0.34f, 0f, Palette.Granite);
                if (k != 0) continue;
                Vector2 tip = at + nOut * (0.34f * 7f);
                railTop = new Vector3(at.x - nOut.x * 0.6f, TerraceY + 0.85f, at.y - nOut.y * 0.6f);
                railFoot = new Vector3(tip.x, 0.85f, tip.y);
                Handrail(t, railTop, railFoot, 0.85f);
            }

            const string spot = "Kulturforum · Piazzetta";
            Vector2 c = Footprints.Centre(pz);
            city.AddSpot(spot, Spot(t, c + up * 12f), Mathf.Atan2(east.x, east.y) * Mathf.Rad2Deg);
            Bounds(t, pz.ToArray(), PiazzaLow - 0.5f, PiazzaHigh + 2f, out Vector3 a0, out Vector3 a1);
            city.SpeedGoal(t, spot, "Bomb the Piazzetta at 20 km/h", a0, a1, 20f / 3.6f);
            Bounds(t, new[] { bankA - east * 5f, bankB - east * 5f, bankA, bankB }, PiazzaLow - 0.3f, PiazzaHigh, out a0, out a1);
            Bounds(t, terrace.ToArray(), TerraceY - 0.3f, TerraceY + 0.4f, out Vector3 b0, out Vector3 b1);
            city.TrickGoal(t, spot, "Ollie off the Piazzetta bank", null, a0, a1, b0, b1, 0.6f);
            if (railTop != Vector3.zero)
                city.GrindGoal(t, spot, "Grind the Kulturforum handrail", null, Vector3.Min(railTop, railFoot) - new Vector3(1.5f, 1.2f, 1.5f),
                    Vector3.Max(railTop, railFoot) + new Vector3(1.5f, 1.5f, 1.5f), 1.2f);
        }

        /// <summary>The point of an outline's nearest edge to p, and that edge's outward normal (counter-clockwise outline).</summary>
        static bool NearestEdge(List<Vector2> poly, Vector2 p, out Vector2 at, out Vector2 nOut)
        {
            float best = float.MaxValue;
            at = p; nOut = Vector2.zero;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count], e = b - a;
                if (e.magnitude < 4f) continue;
                float s = Mathf.Clamp(Vector2.Dot(p - a, e) / e.sqrMagnitude, 2f / e.magnitude, 1f - 2f / e.magnitude);
                Vector2 q = a + e * s;
                if ((q - p).magnitude >= best) continue;
                best = (q - p).magnitude;
                at = q;
                nOut = new Vector2(e.y, -e.x).normalized;
            }
            return best < 6f;
        }

        // ------------------------------------------------------------------ Prague: "Stalin", Letná

        // The granite plaza on Letná hill where Stalin's monument stood (1955, blown up in 1962), over the river. The
        // mapped plaza has holes: the low granite benches and planters set in it (benches long, planters square, two
        // big planting beds), and along the south edge what is left of the plinth, the Metronome (1991) standing by it.
        const float PlinthY = 1.0f;

        static void Letna(Transform t, RealPlace d, City city)
        {
            List<Vector2> plaza = Footprints.Ring(d.Shapes["Plaza"]);
            List<Vector2> metro = Footprints.Ring(d.Shapes["Metronome"]);
            Vector2 mc = Footprints.Centre(metro);

            // which hole is the plinth: the biggest one next to the Metronome
            var holes = new List<List<Vector2>>();
            for (int k = 1; d.Shapes.ContainsKey("Plaza_" + k); k++) holes.Add(Footprints.Ring(d.Shapes["Plaza_" + k]));
            List<Vector2> plinth = null;
            float bestD = 12f;
            foreach (List<Vector2> h in holes)
            {
                if (Footprints.Inside(mc, h) || Mathf.Abs(Footprints.Area(h)) < 100f) continue;
                float dist = EdgeDistance(mc, h);
                if (dist < bestD) { bestD = dist; plinth = h; }
            }

            int benches = 0;
            foreach (List<Vector2> h in holes)
            {
                if (h == plinth || Footprints.Inside(mc, h)) continue;
                float area = Mathf.Abs(Footprints.Area(h)), perim = 0f;
                for (int i = 0; i < h.Count; i++) perim += (h[(i + 1) % h.Count] - h[i]).magnitude;
                if (area > 150f)
                {
                    // a planting bed in a low granite kerb, trees in it
                    Shapes.MeshObject(t, "Bed", Footprints.Prism(h, 0f, 0.4f), Palette.LightGranite, Vector3.zero, Quaternion.identity);
                    Detail.Add(Footprints.Flat(Inset(h, 0.35f), 0.41f), Matrix4x4.Translate(t.localPosition), Palette.Grass, 0.05f);
                    EdgeRails(t, h, 0.4f);
                    ScatterTrees(t, h, 0.4f, 70f, 12);
                }
                else if (perim * perim / area < 22f)
                {
                    // a square planter, a tree in it
                    Shapes.MeshObject(t, "Planter", Footprints.Prism(h, 0f, 0.5f), Palette.LightGranite, Vector3.zero, Quaternion.identity);
                    Detail.Add(Footprints.Flat(Inset(h, 0.3f), 0.51f), Matrix4x4.Translate(t.localPosition), Palette.Grass, 0.05f);
                    EdgeRails(t, h, 0.5f);
                    Vector2 c = Footprints.Centre(h);
                    Tree(t, new Vector3(c.x, 0.5f, c.y), Range(0.9f, 1.1f));
                }
                else
                {
                    // a granite bench: the Stalin ledges
                    Shapes.MeshObject(t, "Ledge", Footprints.Prism(h, 0f, 0.45f), Palette.LightGranite, Vector3.zero, Quaternion.identity);
                    EdgeRails(t, h, 0.45f);
                    benches++;
                }
            }

            Vector3 p0 = Vector3.zero, p1 = Vector3.zero;
            if (plinth != null)
            {
                Shapes.MeshObject(t, "Plinth", Footprints.Prism(plinth, 0f, PlinthY), Palette.Granite, Vector3.zero, Quaternion.identity);
                EdgeRails(t, plinth, PlinthY);
                Bounds(t, plinth.ToArray(), PlinthY - 0.3f, PlinthY + 0.6f, out p0, out p1);
                // steps up onto it from the plaza, in the middle of its longest north-facing side
                float bestLen = 0f;
                Vector2 sa = Vector2.zero, sn = Vector2.zero;
                for (int i = 0; i < plinth.Count; i++)
                {
                    Vector2 a = plinth[i], b = plinth[(i + 1) % plinth.Count], e = b - a, nOut = new Vector2(e.y, -e.x).normalized;
                    if (nOut.y < 0.5f || e.magnitude <= bestLen) continue;
                    bestLen = e.magnitude; sa = (a + b) * 0.5f; sn = nOut;
                }
                if (bestLen > 6f)
                    Stairs(t, new Vector3(sa.x, PlinthY, sa.y), Mathf.Atan2(-sn.x, -sn.y) * Mathf.Rad2Deg, 4f, 0.2f, 0.36f, 0f, Palette.Granite);
            }

            // the Metronome: a dark stone base, the 23 m arm leaning over, its weight two-thirds up
            Shapes.MeshObject(t, "Metronome base", Footprints.Prism(metro, 0f, 1.8f), new Color(0.30f, 0.30f, 0.30f), Vector3.zero, Quaternion.identity);
            Vector3 pivot = new Vector3(mc.x, 2.2f, mc.y);
            Vector3 tip = pivot + Quaternion.Euler(0f, 0f, 14f) * Vector3.up * 21f;
            Shapes.Bar(t, "Metronome", pivot, tip, 0.45f, Palette.DarkMetal);
            Vector3 w = Vector3.Lerp(pivot, tip, 0.62f);
            Shapes.Box(t, "Metronome weight", w, new Vector3(1.4f, 2.4f, 1.4f), Palette.DarkMetal, 0f, false);

            // the park round it: trees on its lawns
            foreach (float[] g in d.Green)
            {
                List<Vector2> lawn = Footprints.Ring(g);
                if (Mathf.Abs(Footprints.Area(lawn)) > 120f && !Footprints.Inside(Footprints.Centre(lawn), plaza))
                    ScatterTrees(t, lawn, 0f, 110f, 25);
            }

            const string spot = "Letná · Stalin";
            Vector2 start = new Vector2(12f, 0f);
            Vector2 look = mc - start;
            city.AddSpot(spot, Spot(t, start), Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg);
            Bounds(t, plaza.ToArray(), 0.2f, 1.4f, out Vector3 a0, out Vector3 a1);
            city.GrindGoal(t, spot, "Grind a Stalin ledge", null, a0, a1, 2f);
            if (plinth != null)
            {
                Bounds(t, plaza.ToArray(), -0.3f, 0.35f, out Vector3 b0, out Vector3 b1);
                city.TrickGoal(t, spot, "Ollie off the Metronome's plinth", null, p0, p1, b0, b1, 0.6f);
            }
            Bounds(t, plaza.ToArray(), -1f, 3f, out a0, out a1);
            city.ComboGoal(t, spot, "Land a 2,500 point combo at Stalin", a0, a1, 2500f);
        }

        /// <summary>Trees inside an outline, about one per <paramref name="per"/> square metres, at most max.</summary>
        static void ScatterTrees(Transform t, List<Vector2> p, float y, float per, int max)
        {
            int n = Mathf.Min(max, Mathf.FloorToInt(Mathf.Abs(Footprints.Area(p)) / per));
            Vector2 lo = p[0], hi = p[0];
            foreach (Vector2 q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            for (int i = 0, tries = 0; i < n && tries < n * 12; tries++)
            {
                var q = new Vector2(Range(lo.x, hi.x), Range(lo.y, hi.y));
                if (!Footprints.Inside(q, p) || EdgeDistance(q, p) < 1.5f) continue;
                Tree(t, new Vector3(q.x, y, q.y), Range(0.85f, 1.25f));
                i++;
            }
        }

        // ------------------------------------------------------------------ Mexico City: Plaza de la República

        // The plaza round the Monumento a la Revolución: the monument itself comes from the map piece by piece (its
        // four piers, the block over the arches, the dome; see Buildings), standing on a low granite base with ledges
        // round it. The plaza's holes are its gardens, raised in granite kerbs, and the rows of tree planters along it.
        const float MonumentBase = 0.45f;

        static void Revolucion(Transform t, RealPlace d, City city)
        {
            List<Vector2> plaza = Footprints.Ring(d.Shapes["Plaza"]);
            List<Vector2> mon = Footprints.Ring(d.Shapes["Monument"]);
            Vector2 mc = Footprints.Centre(mon);
            List<Vector2> paved = ClipPoly(ClipPoly(ClipPoly(ClipPoly(plaza, Vector2.right, -d.HalfX), Vector2.left, -d.HalfX), Vector2.up, -d.HalfZ), Vector2.down, -d.HalfZ);
            Matrix4x4 m = Matrix4x4.Translate(t.localPosition);
            if (paved.Count >= 3) Detail.Add(Footprints.Flat(paved, 0.006f), m, Palette.LightGranite, 0.12f);

            for (int k = 1; d.Shapes.ContainsKey("Plaza_" + k); k++)
            {
                List<Vector2> h = Footprints.Ring(d.Shapes["Plaza_" + k]);
                float area = Mathf.Abs(Footprints.Area(h));
                Vector2 c = Footprints.Centre(h);
                if (area < 12f || Footprints.Inside(mc, h) || Mathf.Abs(c.x) > d.HalfX - 2f || Mathf.Abs(c.y) > d.HalfZ - 2f) continue;
                float y = area > 150f ? 0.45f : 0.5f;
                Shapes.MeshObject(t, area > 150f ? "Garden" : "Planter", Footprints.Prism(h, 0f, y), Palette.LightGranite, Vector3.zero, Quaternion.identity);
                Detail.Add(Footprints.Flat(Inset(h, 0.3f), y + 0.01f), m, Palette.Grass, 0.05f);
                EdgeRails(t, h, y);
            }

            // the monument's base
            List<Vector2> pad = Inset(mon, -2.5f);
            Shapes.MeshObject(t, "Monument base", Footprints.Prism(pad, 0f, MonumentBase), Palette.Granite, Vector3.zero, Quaternion.identity);
            EdgeRails(t, pad, MonumentBase);

            const string spot = "Monumento a la Revolución";
            Vector2 start = mc + new Vector2(38f, -5f);
            city.AddSpot(spot, Spot(t, start), -90f);
            Bounds(t, pad.ToArray(), 0.2f, 1.4f, out Vector3 a0, out Vector3 a1);
            city.GrindGoal(t, spot, "Grind the Monumento's base", null, a0 - new Vector3(1f, 0f, 1f), a1 + new Vector3(1f, 0f, 1f), 2f);
            city.SpeedGoal(t, spot, "Push under the Monumento at 20 km/h", new Vector3(mc.x - 9f, 0f, mc.y - 9f), new Vector3(mc.x + 9f, 4f, mc.y + 9f), 20f / 3.6f);
            Bounds(t, paved.ToArray(), -1f, 3f, out a0, out a1);
            city.ComboGoal(t, spot, "Land a 3,000 point combo on the Plaza de la República", a0, a1, 3000f);
        }

        /// <summary>The convex hull of some points, counter-clockwise.</summary>
        static List<Vector2> Hull(List<Vector2> pts)
        {
            var p = new List<Vector2>(pts);
            p.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var h = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++)
            {
                int floor = h.Count;
                foreach (Vector2 q in p)
                {
                    while (h.Count >= floor + 2 && Cross(h[h.Count - 2], h[h.Count - 1], q) <= 0f) h.RemoveAt(h.Count - 1);
                    h.Add(q);
                }
                h.RemoveAt(h.Count - 1);
                p.Reverse();
            }
            return h;
        }

        static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);

        /// <summary>A solid over any simple outline (counter-clockwise), its top at height(x, z), its sides down to bottom.</summary>
        static Mesh Slope(List<Vector2> p, System.Func<Vector2, float> height, float bottom)
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            foreach (Vector2 q in p) v.Add(new Vector3(q.x, height(q), q.y));
            List<int> top = Footprints.Triangulate(p);
            for (int i = 0; i + 2 < top.Count; i += 3) { tris.Add(top[i]); tris.Add(top[i + 2]); tris.Add(top[i + 1]); }
            for (int i = 0; i < p.Count; i++)
            {
                int j = (i + 1) % p.Count, s = v.Count;
                v.Add(new Vector3(p[i].x, height(p[i]), p[i].y)); v.Add(new Vector3(p[j].x, height(p[j]), p[j].y));
                v.Add(new Vector3(p[j].x, bottom, p[j].y)); v.Add(new Vector3(p[i].x, bottom, p[i].y));
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
            }
            var m = new Mesh { name = "Slope" };
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Walls round the ground floor of a building that stands over the Undercroft, except where the skate space is.</summary>
        static void GroundWalls(Transform t, List<Vector2> p, List<Vector2> under, Color color)
        {
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count], e = b - a, mid = (a + b) * 0.5f;
                if (e.magnitude < 0.5f || Footprints.Inside(mid, under) || EdgeDistance(mid, under) < 3f) continue;
                Vector2 c = mid + new Vector2(-e.y, e.x).normalized * 0.2f;   // just inside
                Shapes.Box(t, "Wall", new Vector3(c.x, UnderY * 0.5f, c.y), new Vector3(0.4f, UnderY, e.magnitude), color, Mathf.Atan2(e.x, e.y) * Mathf.Rad2Deg);
            }
        }

        // ------------------------------------------------------------------ New York: the Brooklyn Banks

        // The red brick banks under the Manhattan approach of the Brooklyn Bridge (M. Paul Friedberg, 1970s), skated from
        // the mid-1980s, closed for repairs in 2010 and open again since 2023 (the stairs) and 2025 (the big banks). Two
        // OpenStreetMap areas: the strip along the ramp to the bridge, where the big banks rise to the wall under the
        // ramp, and the ground inside the loop ramp, where a stair set with a handrail and banks either side climbs to the
        // upper level (OSM's steps there). Heights and the banks' run were read off photos: close, not measured.
        static void Brooklyn(Transform t, RealPlace d, City city)
        {
            Matrix4x4 m = Matrix4x4.Translate(t.localPosition);
            List<Vector2> strip = Footprints.Ring(d.Shapes["Strip"]);
            Detail.Add(Footprints.Flat(Footprints.Ring(d.Shapes["Loop"]), 0.009f), m, Palette.BrickPaving, 0.08f);
            Detail.Add(Footprints.Flat(strip, 0.009f), m, Palette.BrickPaving, 0.08f);
            keepClear.Add(strip);

            // the big banks: up from the strip's floor to the wall along its north-east side (OSM way 890862757's edge)
            Vector2[] edge = { new Vector2(33f, 5f), new Vector2(43.5f, -13.5f), new Vector2(49.7f, -24.3f), new Vector2(54.7f, -33.5f), new Vector2(65.8f, -52.2f) };
            const float BigH = 2.2f, BigRun = 3.9f;
            for (int i = 0; i + 1 < edge.Length; i++)
            {
                Vector2 a = edge[i], b = edge[i + 1], dir = (b - a).normalized, inward = new Vector2(dir.y, -dir.x);
                var quad = new List<Vector2> { a + inward * BigRun, b + inward * BigRun, b, a };
                Shapes.MeshObject(t, "Bank", Slab(quad, new[] { 0f, 0f, BigH, BigH }, -0.3f), Palette.BrickPaving, Vector3.zero, Quaternion.identity);
                Vector2 wc = (a + b) * 0.5f - inward * 0.35f;
                Shapes.Box(t, "Wall", new Vector3(wc.x, (BigH + 1.1f) * 0.5f, wc.y), new Vector3(0.7f, BigH + 1.1f, (b - a).magnitude + 0.7f),
                    Palette.Concrete, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg);
                for (float s = 1f; s < (b - a).magnitude - 1f; s += Range(2f, 4f))
                {
                    Vector2 c = a + dir * s + inward * 0.02f;
                    float h = Range(0.6f, 1f);
                    Detail.Box(t.TransformPoint(new Vector3(c.x, BigH + h * 0.5f + 0.05f, c.y)), new Vector3(0.03f, h, Range(1.2f, 2.6f)),
                        Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, Pick(Paint), 0.25f);
                }
            }

            // inside the loop: the upper level, the stair set with its handrail, a bank either side of it
            List<Vector2> loop = new List<Vector2>
            {
                new Vector2(-12.9f, -0.6f), new Vector2(-0.4f, 8f), new Vector2(1.1f, 8.8f), new Vector2(9f, 12.4f), new Vector2(11.3f, 13.3f),
                new Vector2(15.1f, 14.8f), new Vector2(14.8f, 15.6f), new Vector2(16.9f, 32.7f), new Vector2(1.1f, 58.7f), new Vector2(-2.9f, 62.5f),
                new Vector2(-7.3f, 64.5f), new Vector2(-12.7f, 65.3f), new Vector2(-18f, 63.8f), new Vector2(-24.5f, 55.5f), new Vector2(-26.8f, 47.1f),
                new Vector2(-25.3f, 36.6f), new Vector2(-24.3f, 34.6f), new Vector2(-21.8f, 29.4f), new Vector2(-18.6f, 23.8f), new Vector2(-8.9f, 7.3f),
            };   // the eastern lobe of OSM way 410301163, the ground the loop ramp goes round
            keepClear.Add(loop);
            const float Up = 1.6f, Foot = 25.9f, Head = 29.4f, StairL = -14f, StairR = -8f;
            List<Vector2> upper = ClipPoly(loop, Vector2.up, Head);
            Shapes.MeshObject(t, "Terrace", Footprints.Prism(upper, 0f, Up), Palette.BrickPaving, Vector3.zero, Quaternion.identity);
            List<Vector2> band = ClipPoly(ClipPoly(loop, Vector2.up, Foot), Vector2.down, -Head);
            foreach (List<Vector2> side in new[] { ClipPoly(band, Vector2.left, -StairL), ClipPoly(band, Vector2.right, StairR) })
            {
                if (side.Count < 3) continue;
                var h = new float[side.Count];
                for (int i = 0; i < side.Count; i++) h[i] = (side[i].y - Foot) / (Head - Foot) * Up;
                Shapes.MeshObject(t, "Bank", Slab(side, h, -0.3f), Palette.BrickPaving, Vector3.zero, Quaternion.identity);
            }
            Stairs(t, new Vector3((StairL + StairR) * 0.5f, Up, Head), 0f, StairR - StairL, 0.16f, 0.35f, 0f, Palette.Granite);
            float rx = (StairL + StairR) * 0.5f;
            Handrail(t, new Vector3(rx, Up + 0.85f, Head - 0.2f), new Vector3(rx, 0.16f + 0.85f, Head - 0.35f * 9f + 0.2f), 0.85f);
            foreach (float x in new[] { -2f, 4f })
                Bench(t, new Vector3(x, 0f, 19f), 90f, 2.4f);

            const string big = "Brooklyn Banks · big banks", stairs = "Brooklyn Banks · stairs";
            Vector2 bankOut = new Vector2(0.867f, 0.497f);
            city.AddSpot(big, Spot(t, edge[2] - bankOut * 12f), Mathf.Atan2(bankOut.x, bankOut.y) * Mathf.Rad2Deg);
            city.AddSpot(stairs, Spot(t, new Vector2(rx, Head + 6f)), 180f);
            Bounds(t, strip.ToArray(), -0.5f, 8f, out Vector3 a0, out Vector3 a1);
            city.AirGoal(t, big, "Air a metre off the big banks", a0, a1, 1f);
            city.SpeedGoal(t, big, "Bomb the big banks at 22 km/h", a0, a1, 22f / 3.6f);
            city.TrickGoal(t, stairs, "Ollie down the Brooklyn Banks stairs", null, new Vector3(StairL - 0.5f, Up - 0.3f, Head - 0.5f),
                new Vector3(StairR + 0.5f, Up + 3f, Head + 4f), new Vector3(StairL - 3f, -0.3f, Foot - 7f), new Vector3(StairR + 3f, 0.4f, Foot + 0.4f), 1f);
            city.GrindGoal(t, stairs, "Grind the Brooklyn Banks handrail", null, new Vector3(rx - 1f, 0.6f, Foot - 0.5f), new Vector3(rx + 1f, Up + 2f, Head + 0.5f), 2f);
        }

        // ------------------------------------------------------------------ roads in the air

        /// <summary>
        /// Bridges and ramps (OSM's raised roads): a deck at a height for its layer, coming down to the ground where it
        /// meets a street, on columns. The decks are only to look at; the columns are solid where they reach the ground.
        /// </summary>
        static void Decks(Transform t, RealPlace d)
        {
            if (d.Decks.Length == 0) return;
            var lines = new List<List<Vector2>>();
            foreach (float[] r in d.Decks)
            {
                var l = new List<Vector2>();
                for (int i = 2; i + 1 < r.Length; i += 2) l.Add(new Vector2(r[i], r[i + 1]));
                lines.Add(l);
            }
            float LayerY(float layer) => 2f + 3.5f * layer;
            float EndY(int k, Vector2 end)
            {
                float sum = LayerY(d.Decks[k][0]);
                int n = 1;
                for (int o = 0; o < lines.Count; o++)
                {
                    if (o == k) continue;
                    List<Vector2> l = lines[o];
                    if ((l[0] - end).sqrMagnitude < 0.25f || (l[l.Count - 1] - end).sqrMagnitude < 0.25f) { sum += LayerY(d.Decks[o][0]); n++; }
                }
                if (n > 1) return sum / n;
                foreach (float[] s in d.Streets)
                    for (int i = 1; i + 1 < s.Length; i += 2)
                        if ((new Vector2(s[i], s[i + 1]) - end).sqrMagnitude < 0.25f) return 0f;
                return sum;
            }
            Color steel = new Color(0.44f, 0.33f, 0.28f);
            Physics.SyncTransforms();
            for (int k = 0; k < lines.Count; k++)
            {
                List<Vector2> l = lines[k];
                float w = d.Decks[k][1], top = LayerY(d.Decks[k][0]);
                float y0 = EndY(k, l[0]), y1 = EndY(k, l[l.Count - 1]);
                float total = 0f;
                for (int i = 0; i + 1 < l.Count; i++) total += (l[i + 1] - l[i]).magnitude;
                // points every 5 m or less along it, each with its height
                var pts = new List<Vector3>();
                float sAt = 0f;
                for (int i = 0; i + 1 < l.Count; i++)
                {
                    float seg = (l[i + 1] - l[i]).magnitude;
                    int n = Mathf.Max(1, Mathf.CeilToInt(seg / 5f));
                    for (int j = (i == 0 ? 0 : 1); j <= n; j++)
                    {
                        float s = sAt + seg * j / n;
                        Vector2 p = Vector2.Lerp(l[i], l[i + 1], j / (float)n);
                        pts.Add(new Vector3(p.x, Mathf.Min(top, y0 + 0.08f * s, y1 + 0.08f * (total - s)), p.y));
                    }
                    sAt += seg;
                }
                float nextColumn = 8f, run = 0f;
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    Vector3 a = pts[i], b = pts[i + 1];
                    bool inA = Mathf.Abs(a.x) < d.HalfX && Mathf.Abs(a.z) < d.HalfZ, inB = Mathf.Abs(b.x) < d.HalfX && Mathf.Abs(b.z) < d.HalfZ;
                    float seg = (b - a).magnitude;
                    run += seg;
                    if (!inA || !inB || a.y < 1.5f || b.y < 1.5f) continue;
                    Quaternion q = Quaternion.LookRotation(b - a);
                    Detail.Box(t.TransformPoint((a + b) * 0.5f), new Vector3(w, 0.9f, seg + 0.2f), q, steel, 0.2f);
                    if (run < nextColumn) continue;
                    nextColumn = run + 16f;
                    Vector3 side = Vector3.Cross(Vector3.up, b - a).normalized;
                    foreach (float off in w > 9f ? new[] { -(w * 0.5f - 1.2f), w * 0.5f - 1.2f } : new[] { 0f })
                    {
                        Vector3 c = b + side * off;
                        if (c.y < 4.5f || !GroundAt(t, new Vector2(c.x, c.z), out float g, out Collider hit)) continue;
                        if (hit.name != "Ground" && hit.name != "Bank") continue;
                        if (hit.name == "Ground" && keepClear.Exists(a2 => Footprints.Inside(new Vector2(c.x, c.z), a2))) continue;
                        Shapes.Box(t, "Column", new Vector3(c.x, (c.y - 0.45f) * 0.5f, c.z), new Vector3(0.8f, c.y - 0.45f, 0.8f), steel,
                            Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>The part of a polygon (counter-clockwise) where Dot(n, p) &gt;= c.</summary>
        static List<Vector2> ClipPoly(List<Vector2> p, Vector2 n, float c)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[(i + p.Count - 1) % p.Count], b = p[i];
                float da = Vector2.Dot(n, a) - c, db = Vector2.Dot(n, b) - c;
                if ((da >= 0f) != (db >= 0f)) o.Add(Vector2.Lerp(a, b, da / (da - db)));
                if (db >= 0f) o.Add(b);
            }
            return o;
        }

        /// <summary>How far a point is from the nearest edge of an outline.</summary>
        static float EdgeDistance(Vector2 p, List<Vector2> poly)
        {
            float best = float.MaxValue;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count], e = b - a;
                float s = Mathf.Clamp01(Vector2.Dot(p - a, e) / Mathf.Max(e.sqrMagnitude, 1e-6f));
                best = Mathf.Min(best, (a + e * s - p).magnitude);
            }
            return best;
        }

        /// <summary>A start point on whatever is under p (in t's frame), as a world point.</summary>
        static Vector3 Spot(Transform t, Vector2 p, float from = 40f)
        {
            Physics.SyncTransforms();
            float y = GroundAt(t, p, out float g, out _, from) ? g : 0f;
            return t.TransformPoint(new Vector3(p.x, y + 0.05f, p.y));
        }

        /// <summary>The height (in t's frame) of the first solid thing under p, from 40 m up (or fromY).</summary>
        static bool GroundAt(Transform t, Vector2 p, out float y, out Collider c, float fromY = 40f)
        {
            Vector3 from = t.TransformPoint(new Vector3(p.x, fromY, p.y));
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 80f))
            {
                y = hit.point.y - t.position.y;
                c = hit.collider;
                return true;
            }
            y = 0f;
            c = null;
            return false;
        }

        /// <summary>The axis-aligned box (in t's frame) round some points, from y0 to y1.</summary>
        static void Bounds(Transform t, Vector2[] pts, float y0, float y1, out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.MaxValue, y0, float.MaxValue);
            max = new Vector3(float.MinValue, y1, float.MinValue);
            foreach (Vector2 p in pts)
            {
                min.x = Mathf.Min(min.x, p.x); min.z = Mathf.Min(min.z, p.y);
                max.x = Mathf.Max(max.x, p.x); max.z = Mathf.Max(max.z, p.y);
            }
        }

        /// <summary>The ring (of several) whose centre is nearest a point; with largest, the largest of those within 3 m.</summary>
        static float[] Nearest(float[][] rings, Vector2 to, bool largest = false)
        {
            float[] best = null;
            float bestD = float.MaxValue, bestA = 0f;
            foreach (float[] r in rings)
            {
                List<Vector2> p = Footprints.Ring(r);
                float dist = (Footprints.Centre(p) - to).magnitude, area = Footprints.Area(p);
                bool better = largest ? dist < 3f && area > bestA : dist < bestD;
                if (best == null || better) { best = r; bestD = dist; bestA = area; }
            }
            return best;
        }

        /// <summary>A circle through a roughly round outline: the middle of its bounds and its mean radius.</summary>
        static void Fit(List<Vector2> p, out Vector2 c, out float r)
        {
            Vector2 lo = p[0], hi = p[0];
            foreach (Vector2 q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            c = (lo + hi) * 0.5f;
            r = 0f;
            foreach (Vector2 q in p) r += (q - c).magnitude;
            r /= p.Count;
        }

        /// <summary>An upright cylinder from y0 to y1 (t's frame), solid unless told otherwise.</summary>
        static GameObject Cyl(Transform t, string name, Vector2 c, float r, float y0, float y1, Color color, bool solid = true)
        {
            var go = Shapes.Visual(t, name, Shapes.Cylinder, color, new Vector3(c.x, (y0 + y1) * 0.5f, c.y), Quaternion.identity,
                new Vector3(r * 2f, (y1 - y0) * 0.5f, r * 2f), 0.15f);
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = Shapes.Cylinder;
            return go;
        }

        /// <summary>Grind lines round a circle at height y, in n pieces (each turns 360/n degrees onto the next).</summary>
        static void RingRails(Transform t, Vector2 c, float r, float y, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                GrindRail.Add(t, new Vector3(c.x + Mathf.Sin(a0) * r, y, c.y + Mathf.Cos(a0) * r),
                    new Vector3(c.x + Mathf.Sin(a1) * r, y, c.y + Mathf.Cos(a1) * r), "Ledge");
            }
        }

        /// <summary>Grind lines along every edge of an outline (counter-clockwise) at height y, a hand inside it.</summary>
        static void EdgeRails(Transform t, List<Vector2> p, float y)
        {
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                float len = (b - a).magnitude;
                if (len < 1f) continue;
                Vector2 u = (b - a) / len, n = new Vector2(-u.y, u.x) * 0.08f;
                GrindRail.Add(t, new Vector3(a.x + u.x * 0.15f + n.x, y, a.y + u.y * 0.15f + n.y),
                    new Vector3(b.x - u.x * 0.15f + n.x, y, b.y - u.y * 0.15f + n.y), "Ledge");
            }
        }

        /// <summary>An outline (counter-clockwise) moved in by d along its corners' normals (out, for a negative d).</summary>
        static List<Vector2> Inset(List<Vector2> p, float d)
        {
            if (d == 0f) return new List<Vector2>(p);
            var o = new List<Vector2>();
            int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = (p[i] - p[(i + n - 1) % n]).normalized, b = (p[(i + 1) % n] - p[i]).normalized;
                Vector2 na = new Vector2(-a.y, a.x), nb = new Vector2(-b.y, b.x);   // inward for counter-clockwise
                Vector2 m = (na + nb).normalized;
                float cos = Mathf.Max(0.3f, Vector2.Dot(m, na));
                o.Add(p[i] + m * (d / cos));
            }
            return o;
        }

        /// <summary>A solid slab over a convex outline (counter-clockwise), its top at each corner's own height, its sides
        /// down to <paramref name="bottom"/>.</summary>
        static Mesh Slab(List<Vector2> p, float[] heights, float bottom)
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int s = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
            }
            Vector3 Top(int i) => new Vector3(p[i].x, heights[i], p[i].y);
            Vector3 Bot(int i) => new Vector3(p[i].x, bottom, p[i].y);
            for (int i = 1; i + 1 < p.Count; i++) Tri(Top(0), Top(i + 1), Top(i));
            for (int i = 0; i < p.Count; i++)
            {
                int j = (i + 1) % p.Count;
                Tri(Top(i), Top(j), Bot(j));
                Tri(Top(i), Bot(j), Bot(i));
            }
            var m = new Mesh { name = "Slab" };
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The pieces of a polyline inside the box |x| &lt;= hx, |z| &lt;= hz.</summary>
        static List<List<Vector2>> ClipLine(List<Vector2> line, float hx, float hz)
        {
            var pieces = new List<List<Vector2>>();
            List<Vector2> cur = null;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector2 a = line[i], b = line[i + 1], d = b - a;
                float t0 = 0f, t1 = 1f;
                bool Clip(float p, float q)
                {
                    if (Mathf.Abs(p) < 1e-7f) return q >= 0f;
                    float r = q / p;
                    if (p < 0f) { if (r > t1) return false; if (r > t0) t0 = r; }
                    else { if (r < t0) return false; if (r < t1) t1 = r; }
                    return true;
                }
                if (!(Clip(-d.x, a.x + hx) && Clip(d.x, hx - a.x) && Clip(-d.y, a.y + hz) && Clip(d.y, hz - a.y)))
                {
                    cur = null;
                    continue;
                }
                Vector2 s = a + d * t0, e = a + d * t1;
                if (cur == null || t0 > 0f)
                {
                    cur = new List<Vector2> { s };
                    pieces.Add(cur);
                }
                cur.Add(e);
                if (t1 < 1f) cur = null;
            }
            pieces.RemoveAll(q => q.Count < 2);
            return pieces;
        }
    }
}
