using UnityEngine;
using static FlickCity.CityBuilder;

namespace FlickCity
{
    /// <summary>
    /// The second map: famous street spots from around the world, one on each block of the same 4×4 street grid as
    /// Flick City, with the waterfront along the north edge. They're built from memory of how the spots are laid out
    /// (the stair counts, gaps and ledges skaters know them for), not measured, and without their artworks.
    /// South row: LA (Hollywood High 16, El Toro 20, the Carlsbad gap) and Tel Aviv's Hayarkon skatepark.
    /// Second row: Barcelona's MACBA, London's Southbank undercroft, Philadelphia's Love Park, the Brooklyn Banks.
    /// Third row: San Francisco's Hubba Hideout and Wallenberg 4, the Tel Aviv Museum of Art, Jerusalem's Safra Square.
    /// North row, on the water: SF's Pier 7 and EMB, the Tel Aviv Port boardwalk, Rabin Square.
    /// </summary>
    public static class WorldSpots
    {
        const float B = CurbH;   // the top of a block's paving
        const float QuayZ = 127f;

        delegate void Spot(Transform b, City city);

        public static City Build()
        {
            Seed(4321);
            var city = new City();
            var root = new GameObject("World Spots").transform;
            city.Root = root;

            // ground, streets, walls on three sides and the water on the fourth
            Shapes.Box(root, "Ground", new Vector3(0f, -0.5f, -4f), new Vector3(270f, 1f, 262f), Palette.Asphalt, 0f, true, 0.05f);
            RoadMarkings(root);
            float e = 133f, h = 4f;
            Shapes.Box(root, "Wall W", new Vector3(-e, h * 0.5f, -3f), new Vector3(1f, h, 260f), Palette.Concrete);
            Shapes.Box(root, "Wall E", new Vector3(e, h * 0.5f, -3f), new Vector3(1f, h, 260f), Palette.Concrete);
            Shapes.Box(root, "Wall S", new Vector3(0f, h * 0.5f, -e), new Vector3(e * 2f + 1f, h, 1f), Palette.Concrete);
            Shapes.Box(root, "Quay wall", new Vector3(0f, 0.45f, QuayZ + 0.3f), new Vector3(266f, 0.9f, 0.6f), Palette.LightGranite);
            GrindRail.Add(root, new Vector3(-131f, 0.9f, QuayZ + 0.3f), new Vector3(131f, 0.9f, QuayZ + 0.3f), "Ledge");
            Shapes.Box(root, "Sea", new Vector3(0f, -1.2f, QuayZ + 150f), new Vector3(1200f, 0.1f, 300f), Palette.Water, 0f, false, 0.85f);

            Spot[,] layout =
            {
                { HollywoodHigh, ElToro, CarlsbadGap, Hayarkon },
                { Macba, Southbank, LovePark, BrooklynBanks },
                { HubbaHideout, Wallenberg, TelAvivMuseum, SafraSquare },
                { PierSeven, Embarcadero, TelAvivPort, RabinSquare },
            };
            // the spot list runs city by city: SF, LA, Barcelona, London, the East Coast, Israel
            (int col, int row)[] order =
            {
                (1, 3), (0, 3), (0, 2), (1, 2), (0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1), (3, 1),
                (2, 2), (3, 3), (2, 3), (3, 2), (3, 0),
            };
            foreach ((int col, int row) in order)
            {
                Spot build = layout[row, col];
                var b = new GameObject("Block " + build.Method.Name).transform;
                b.SetParent(root, false);
                b.localPosition = BlockCenter(col, row);
                build(b, city);
                Corners(b);
                FlushDetail(b);
            }
            FlushDetail(root);

            StaticBatchingUtility.Combine(root.gameObject);
            return city;
        }

        // ------------------------------------------------------------------ helpers

        static void Corners(Transform b)
        {
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    LightPole(b, new Vector3(i * (Half - 1f), B, j * (Half - 1f)));
        }

        static void Add(City city, Transform b, string name, Vector3 local, float yaw) =>
            city.AddSpot(name, b.TransformPoint(local), yaw);

        /// <summary>A raised level; the listed edges (+Z, -Z, +X, -X) are grindable.</summary>
        static void Level(Transform b, string name, float x, float z, float sx, float sz, float height, Color color,
            bool north = false, bool south = false, bool east = false, bool west = false)
        {
            Shapes.Block(b, name, x, z, sx, sz, B, height, color);
            float y = B + height, hx = sx * 0.5f, hz = sz * 0.5f, i = 0.08f;
            if (north) GrindRail.Add(b, new Vector3(x - hx + 0.3f, y, z + hz - i), new Vector3(x + hx - 0.3f, y, z + hz - i), "Ledge");
            if (south) GrindRail.Add(b, new Vector3(x - hx + 0.3f, y, z - hz + i), new Vector3(x + hx - 0.3f, y, z - hz + i), "Ledge");
            if (east) GrindRail.Add(b, new Vector3(x + hx - i, y, z - hz + 0.3f), new Vector3(x + hx - i, y, z + hz - 0.3f), "Ledge");
            if (west) GrindRail.Add(b, new Vector3(x - hx + i, y, z - hz + 0.3f), new Vector3(x - hx + i, y, z + hz - 0.3f), "Ledge");
        }

        /// <summary>A level's south edge (at z) as two ledges either side of a stair set of the given width.</summary>
        static void EdgeBesideStairs(Transform b, float levelX, float levelWidth, float stairX, float stairWidth, float z, float y)
        {
            float l = levelX - levelWidth * 0.5f + 0.3f, r = levelX + levelWidth * 0.5f - 0.3f;
            float sl = stairX - stairWidth * 0.5f - 0.3f, sr = stairX + stairWidth * 0.5f + 0.3f;
            if (sl - l > 0.5f) GrindRail.Add(b, new Vector3(l, y, z + 0.08f), new Vector3(sl, y, z + 0.08f), "Ledge");
            if (r - sr > 0.5f) GrindRail.Add(b, new Vector3(sr, y, z + 0.08f), new Vector3(r, y, z + 0.08f), "Ledge");
        }

        static void PalmTree(Transform b, Vector3 basePos, float height) => Trees.Palm(b, basePos, height, Rng);

        static void Pond(Transform b, float x, float z, float sx, float sz, float rim)
        {
            Ledge(b, new Vector3(x, B, z - sz * 0.5f), 90f, sx, 0.4f, rim, Palette.LightGranite);
            Ledge(b, new Vector3(x, B, z + sz * 0.5f), 90f, sx, 0.4f, rim, Palette.LightGranite);
            Ledge(b, new Vector3(x - sx * 0.5f + 0.2f, B, z), 0f, sz - 0.4f, 0.4f, rim, Palette.LightGranite);
            Ledge(b, new Vector3(x + sx * 0.5f - 0.2f, B, z), 0f, sz - 0.4f, 0.4f, rim, Palette.LightGranite);
            Shapes.Paint(b, "Water", new Vector3(x, B + rim - 0.12f, z), sx - 0.8f, sz - 0.8f, Palette.Water);
        }

        // A roller in the deck: up a gentle bank, along a flat crest, down the other side.
        static void Roller(Transform b, Vector3 center, float yaw, float width, float len, float height, float crest, Color color)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 f = q * Vector3.forward;
            Shapes.Wedge(b, "Roller up", center - f * (crest * 0.5f + len), yaw, width, len, height, color);
            Shapes.Wedge(b, "Roller down", center + f * (crest * 0.5f + len), yaw + 180f, width, len, height, color);
            if (crest > 0.01f)
                Shapes.Box(b, "Roller top", center + Vector3.up * (height * 0.5f), new Vector3(width, height, crest), color, yaw);
        }

        static readonly Color[] Spray =
        {
            new Color(0.85f, 0.2f, 0.25f), new Color(0.2f, 0.55f, 0.85f), new Color(0.95f, 0.75f, 0.15f),
            new Color(0.3f, 0.75f, 0.35f), new Color(0.7f, 0.3f, 0.8f), new Color(0.95f, 0.45f, 0.15f),
            new Color(0.1f, 0.1f, 0.12f), new Color(0.9f, 0.9f, 0.9f),
        };

        // Layers of painted shapes on a wall face: tags and pieces from a distance.
        static void Graffiti(Transform b, Vector3 center, float width, float height, float yaw)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 9; i++)
            {
                float w = Range(0.5f, width * 0.45f), hh = Range(0.25f, height * 0.6f);
                Vector3 p = center + q * new Vector3(Range(-width * 0.5f + w * 0.5f, width * 0.5f - w * 0.5f),
                    Range(-height * 0.5f + hh * 0.5f, height * 0.5f - hh * 0.5f), -0.01f * (i + 1));
                Shapes.Box(b, "Graffiti", p, new Vector3(w, hh, 0.01f), Pick(Spray), yaw, false, 0.25f);
            }
        }

        // ------------------------------------------------------------------ Los Angeles

        // Hollywood High: sixteen stairs off the schoolyard with a rail down the middle.
        static void HollywoodHigh(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            float h = 16 * 0.165f;
            Level(b, "Schoolyard", 0f, 13f, 30f, 22f, h, Palette.Concrete, west: true, east: true);
            EdgeBesideStairs(b, 0f, 30f, 0f, 5f, 2f, B + h);
            Stairs(b, new Vector3(0f, B + h, 2f), 0f, 5f, 0.165f, 0.3f, B, Palette.LightGranite);
            Handrail(b, new Vector3(0f, B + h + 0.85f, 2.2f), new Vector3(0f, B + 0.85f, 2f - 15 * 0.3f - 0.25f), 0.85f);
            Building(b, 0f, 21f, 30f, 6f, B + h, 11f, Palette.Buildings[2]);
            Planter(b, new Vector3(-12f, B + h, 8f), 3f, 0.6f, true);
            Planter(b, new Vector3(12f, B + h, 8f), 3f, 0.6f, true);
            Bench(b, new Vector3(-9f, B, -10f), 90f);
            Bench(b, new Vector3(9f, B, -10f), 90f);
            Add(city, b, "Hollywood High 16 · LA", new Vector3(-1.3f, B + h + 0.05f, 16f), 180f);   // beside the rail, not into it
            const string hh = "Hollywood High 16 · LA";
            city.TrickGoal(b, hh, "Ollie the Hollywood 16", null, new Vector3(-2.6f, B + h - 0.4f, 1f), new Vector3(2.6f, B + h + 2f, 7f),
                new Vector3(-6f, -0.5f, -12f), new Vector3(6f, B + 0.6f, -2.4f), 2.2f);
            city.GrindGoal(b, hh, "Boardslide the Hollywood High rail", "Boardslide", new Vector3(-0.9f, B, -3f), new Vector3(0.9f, B + h + 2f, 2.6f), 2f);
        }

        // El Toro: twenty stairs, the handrail down one side, a long run-up across the yard.
        static void ElToro(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            float h = 20 * 0.16f;
            Level(b, "Yard", 0f, 12f, 28f, 24f, h, Palette.Concrete, west: true);
            EdgeBesideStairs(b, 0f, 28f, -4f, 4.2f, 0f, B + h);
            Stairs(b, new Vector3(-4f, B + h, 0f), 0f, 4.2f, 0.16f, 0.32f, B, Palette.LightGranite);
            Handrail(b, new Vector3(-2.25f, B + h + 0.9f, 0.2f), new Vector3(-2.25f, B + 0.9f, -19 * 0.32f - 0.25f), 0.9f);
            Building(b, 7f, 19f, 18f, 9f, B + h, 9f, Palette.Buildings[0]);
            Add(city, b, "El Toro 20 · LA", new Vector3(-4f, B + h + 0.05f, 14f), 180f);
            city.TrickGoal(b, "El Toro 20 · LA", "Ollie El Toro", null, new Vector3(-6.2f, B + h - 0.4f, -0.5f), new Vector3(-1.8f, B + h + 2f, 5f),
                new Vector3(-9f, -0.5f, -16f), new Vector3(1f, B + 0.6f, -6.2f), 2.8f);
        }

        // Carlsbad: off the end of the raised walkway, over the path, onto a bank going away.
        static void CarlsbadGap(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            Level(b, "Walkway", 0f, 13f, 10f, 22f, 1.2f, Palette.Concrete, west: true, east: true);
            Shapes.Paint(b, "Path", new Vector3(0f, B + 0.003f, 0f), 46f, 3.6f, Palette.ParkConcrete);
            Shapes.Paint(b, "Grass", new Vector3(-15f, B + 0.003f, 12f), 18f, 22f, Palette.Grass);
            Shapes.Paint(b, "Grass", new Vector3(15f, B + 0.003f, 12f), 18f, 22f, Palette.Grass);
            Shapes.Wedge(b, "Landing bank", new Vector3(0f, B, -9f), 0f, 10f, 7f, 0.9f, Palette.Concrete);
            Tree(b, new Vector3(-12f, B, 14f), 1.1f);
            Tree(b, new Vector3(13f, B, 8f), 1f);
            Building(b, 0f, -19f, 34f, 9f, B, 8f, Palette.Buildings[3]);
            Add(city, b, "Carlsbad Gap · LA", new Vector3(0f, B + 1.25f, 20f), 180f);
            city.GapGoal(b, "Carlsbad Gap · LA", "Ollie the Carlsbad gap", new Vector3(-5.2f, B + 0.8f, 1.8f), new Vector3(5.2f, B + 3f, 6f),
                new Vector3(-5.2f, -0.5f, -12f), new Vector3(5.2f, B + 1.2f, -2.2f));
        }

        // ------------------------------------------------------------------ Barcelona and London

        // MACBA: the white museum, the long marble ledge along its front, three stairs, a bump to bar.
        static void Macba(Transform b, City city)
        {
            Sidewalk(b, Palette.Marble);
            Shapes.Block(b, "Museum", 0f, 18.5f, 44f, 9f, B, 14f, Palette.MuseumWhite);
            Shapes.Box(b, "Museum glass", new Vector3(4f, B + 7.5f, 13.95f), new Vector3(30f, 11f, 0.1f), Palette.Window, 0f, false, 0.8f);
            Shapes.Block(b, "Ramp tower", -16f, 11f, 8f, 4f, B, 12f, Palette.MuseumWhite);
            Level(b, "Front ledge", 4f, 11f, 32f, 5f, 0.5f, Palette.Marble, south: true, east: true);
            Level(b, "Terrace", -15f, -7f, 14f, 12f, 0.6f, Palette.Marble, north: true, south: true);
            Stairs(b, new Vector3(-8f, B + 0.6f, -7f), -90f, 12f, 0.2f, 0.4f, B, Palette.Marble);
            Shapes.Wedge(b, "Bump", new Vector3(10f, B, -10f), 0f, 3f, 2f, 0.45f, Palette.Marble);
            FlatRail(b, new Vector3(8.6f, B, -7.8f), new Vector3(11.4f, B, -7.8f), 0.8f);
            Ledge(b, new Vector3(2f, B, -2f), 90f, 5f, 0.6f, 0.45f, Palette.Marble);
            Ledge(b, new Vector3(16f, B, 2f), 90f, 5f, 0.6f, 0.45f, Palette.Marble);
            Ledge(b, new Vector3(-2f, B, -16f), 90f, 6f, 0.6f, 0.45f, Palette.Marble);
            Add(city, b, "MACBA · Barcelona", new Vector3(4f, B + 0.05f, -20f), 0f);
            city.GrindGoal(b, "MACBA · Barcelona", "Grind 6 m of the long marble ledge", null, new Vector3(-12.5f, B + 0.2f, 7.8f), new Vector3(20.5f, B + 1.2f, 9.4f), 6f);
            city.TrickGoal(b, "MACBA · Barcelona", "Kickflip down the MACBA three", TrickId.Kickflip, new Vector3(-22f, B + 0.3f, -13f), new Vector3(-7.8f, B + 2f, -1f),
                new Vector3(-6.8f, -0.5f, -14f), new Vector3(2f, B + 0.5f, 0f), 0.4f);
        }

        // Southbank: banks and pillars under the concrete of the arts centre, every surface sprayed.
        static void Southbank(Transform b, City city)
        {
            Sidewalk(b, Palette.Concrete);
            float roof = 3.4f;
            Shapes.Box(b, "Undercroft roof", new Vector3(0f, B + roof + 0.4f, 4f), new Vector3(40f, 0.8f, 22f), Palette.Concrete);
            Shapes.Block(b, "Hall", 0f, 8f, 40f, 16f, B + roof + 0.8f, 9f, Palette.Concrete);
            Shapes.Box(b, "Back wall", new Vector3(0f, B + roof * 0.5f, 14.8f), new Vector3(40f, roof, 0.4f), Palette.Concrete);
            Graffiti(b, new Vector3(-10f, B + 1.6f, 14.58f), 16f, 2.6f, 0f);
            Graffiti(b, new Vector3(9f, B + 1.6f, 14.58f), 16f, 2.6f, 0f);
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 2; j++)
                {
                    var p = new Vector3(-15f + i * 10f, B, -4f + j * 10f);
                    Shapes.Block(b, "Pillar", p.x, p.z, 0.7f, 0.7f, B, roof, Palette.Concrete);
                    Graffiti(b, p + new Vector3(0f, 1.2f, -0.36f), 0.7f, 2f, 0f);
                }
            // banks up against the back wall, and a bank to bank in the middle
            foreach (float x in new[] { -13f, 0f, 13f })
            {
                Shapes.Wedge(b, "Bank", new Vector3(x, B, 9.5f), 0f, 6f, 3.5f, 1.3f, Palette.Concrete);
                Shapes.Block(b, "Bank top", x, 13.8f, 6f, 1.6f, B, 1.3f, Palette.Concrete);
            }
            // two banks back to back, a ridge to ride over
            Shapes.Wedge(b, "Bank E", new Vector3(3f, B, 1f), -90f, 5f, 3f, 0.9f, Palette.Concrete);
            Shapes.Wedge(b, "Bank W", new Vector3(-3f, B, 1f), 90f, 5f, 3f, 0.9f, Palette.Concrete);
            Ledge(b, new Vector3(0f, B, -8f), 90f, 7f, 0.8f, 0.4f, Palette.Concrete);
            Add(city, b, "Southbank · London", new Vector3(0f, B + 0.05f, -19f), 0f);
            city.ComboGoal(b, "Southbank · London", "Bank an 8,000 point combo under the Southbank", new Vector3(-24f, -1f, -24f), new Vector3(24f, 6f, 24f), 8000f);
        }

        // ------------------------------------------------------------------ the East Coast

        // Love Park: granite everywhere, the fountain up top, the steps down (the gap), ledges in rows.
        static void LovePark(Transform b, City city)
        {
            Sidewalk(b, Palette.Granite);
            Level(b, "Upper plaza", 0f, 13f, 44f, 20f, 1f, Palette.LightGranite, east: true, west: true);
            EdgeBesideStairs(b, 0f, 44f, 0f, 14f, 3f, B + 1f);
            Stairs(b, new Vector3(0f, B + 1f, 3f), 0f, 14f, 0.2f, 0.4f, B, Palette.LightGranite);
            Fountain(b, new Vector3(0f, B + 1f, 15f));
            Planter(b, new Vector3(-16f, B + 1f, 15f), 3f, 0.6f, true);
            Planter(b, new Vector3(16f, B + 1f, 15f), 3f, 0.6f, true);
            foreach (float x in new[] { -11f, 11f })
                foreach (float z in new[] { -5f, -13f })
                    Ledge(b, new Vector3(x, B, z), 0f, 6f, 0.6f, 0.5f, Palette.Granite);
            Ledge(b, new Vector3(0f, B, -18f), 90f, 8f, 0.6f, 0.5f, Palette.Granite);
            Add(city, b, "Love Park · Philadelphia", new Vector3(0f, B + 1.05f, 9.5f), 180f);
            city.TrickGoal(b, "Love Park · Philadelphia", "Kickflip down the Love Park steps", TrickId.Kickflip, new Vector3(-7.5f, B + 0.6f, 2.5f), new Vector3(7.5f, B + 2.5f, 9f),
                new Vector3(-9f, -0.5f, -9f), new Vector3(9f, B + 0.6f, 1.2f), 0.8f);
            city.GrindGoal(b, "Love Park · Philadelphia", "Grind 3 m of a granite ledge", null, new Vector3(-12.5f, B + 0.2f, -17f), new Vector3(12.5f, B + 1.1f, -1.5f), 3f);
        }

        // The Brooklyn Banks: steep red brick banks either side, a wall along the top, the bridge overhead.
        static void BrooklynBanks(Transform b, City city)
        {
            Sidewalk(b, Palette.BrickPaving);
            for (int s = -1; s <= 1; s += 2)
            {
                Shapes.Wedge(b, "Brick bank", new Vector3(s * 8f, B, 0f), s * 90f, 30f, 5f, 2f, Palette.BrickPaving);
                Shapes.Block(b, "Bank top", s * 15f, 0f, 4f, 30f, B, 2f, Palette.BrickPaving);
                Shapes.Block(b, "Top wall", s * 17.25f, 0f, 0.5f, 30f, B + 2f, 0.9f, Palette.Brick);
                GrindRail.Add(b, new Vector3(s * 17.25f, B + 2.9f, -14.7f), new Vector3(s * 17.25f, B + 2.9f, 14.7f), "Ledge");
                Shapes.Block(b, "Bridge pier", s * 21.5f, 0f, 3f, 4f, B, 12f, Palette.Granite);
            }
            Shapes.Box(b, "Bridge deck", new Vector3(0f, B + 12.75f, 0f), new Vector3(52f, 1.5f, 10f), Palette.DarkMetal, 0f, false);
            Ledge(b, new Vector3(0f, B, 2f), 0f, 10f, 0.6f, 0.5f, Palette.BrickPaving);
            Add(city, b, "Brooklyn Banks · NYC", new Vector3(0f, B + 0.05f, -19f), 0f);
            city.GrindGoal(b, "Brooklyn Banks · NYC", "Grind 6 m of the wall on top of the banks", null, new Vector3(-18f, B + 2.4f, -15f), new Vector3(18f, B + 3.8f, 15f), 6f);
        }

        // ------------------------------------------------------------------ San Francisco

        // Hubba Hideout: a stair set down from the upper level with a sloped ledge (the hubba) either side.
        static void HubbaHideout(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            float h = 1.4f;
            Level(b, "Upper level", 0f, 13f, 44f, 20f, h, Palette.Granite, east: true, west: true);
            EdgeBesideStairs(b, 0f, 44f, 0f, 6f, 3f, B + h);
            Stairs(b, new Vector3(0f, B + h, 3f), 0f, 3.6f, 0.2f, 0.4f, B, Palette.LightGranite);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 top = new Vector3(s * 2.3f, B + h + 0.45f, 3.1f), bottom = new Vector3(s * 2.3f, B + 0.45f, 3f - 6 * 0.4f - 0.2f);
                Shapes.SlopedBox(b, "Hubba", top, bottom, 1f, 1.2f, Palette.LightGranite);
                GrindRail.Add(b, top, bottom, "Ledge");
            }
            Building(b, 0f, 19f, 40f, 8f, B + h, 12f, Palette.Buildings[6]);
            Bench(b, new Vector3(-10f, B, -10f), 90f);
            Add(city, b, "Hubba Hideout · SF", new Vector3(0f, B + h + 0.05f, 12f), 180f);
            city.GrindGoal(b, "Hubba Hideout · SF", "Boardslide the Hubba", "slide", new Vector3(-3.4f, B, -0.5f), new Vector3(3.4f, B + h + 1.5f, 3.6f), 1.5f);
        }

        // Wallenberg: the schoolyard ends in four huge steps, the 4-block, over a two metre drop.
        static void Wallenberg(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            float h = 2f;
            Level(b, "Schoolyard", 0f, 12f, 40f, 24f, h, Palette.Concrete, west: true, east: true);
            EdgeBesideStairs(b, 0f, 40f, 0f, 8f, 0f, B + h);
            Stairs(b, new Vector3(0f, B + h, 0f), 0f, 8f, 0.5f, 1f, B, Palette.Concrete);
            Building(b, 0f, 20.5f, 36f, 6f, B + h, 10f, Palette.Brick);
            Add(city, b, "Wallenberg 4 · SF", new Vector3(0f, B + h + 0.05f, 15f), 180f);
            city.TrickGoal(b, "Wallenberg 4 · SF", "Ollie the Wallenberg 4", null, new Vector3(-4.2f, B + h - 0.4f, -0.5f), new Vector3(4.2f, B + h + 2f, 5f),
                new Vector3(-8f, -0.5f, -12f), new Vector3(8f, B + 0.6f, -3.2f), 1.8f);
        }

        // Pier 7: rows of long smooth ledges on the waterfront, benches, and the pier's wooden deck.
        static void PierSeven(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            foreach (float z in new[] { -14f, -6f, 2f, 10f })
            {
                Ledge(b, new Vector3(-7f, B, z), 90f, 12f, 0.55f, 0.45f, Palette.LightGranite);
                Ledge(b, new Vector3(11f, B, z + 2f), 90f, 8f, 0.55f, 0.45f, Palette.LightGranite);
            }
            Shapes.Paint(b, "Pier deck", new Vector3(0f, B + 0.004f, 20f), 47f, 7f, Palette.Wood);
            Bench(b, new Vector3(-16f, B, 17f), 90f);
            Bench(b, new Vector3(4f, B, 17f), 90f);
            Add(city, b, "Pier 7 · SF", new Vector3(-21f, B + 0.05f, -12f), 90f);
            city.GrindGoal(b, "Pier 7 · SF", "Grind 5 m of a Pier 7 ledge", null, new Vector3(-14f, B + 0.2f, -16f), new Vector3(16f, B + 1f, 14f), 5f);
        }

        // EMB (Justin Herman Plaza): red brick, the raised platform and its steps (the Gonz gap), granite ledges, and
        // a fountain of big concrete tubes.
        static void Embarcadero(Transform b, City city)
        {
            Sidewalk(b, Palette.BrickPaving);
            Level(b, "Platform", -4f, 4f, 24f, 14f, 1f, Palette.BrickPaving, east: true, north: true);
            Stairs(b, new Vector3(-4f, B + 1f, -3f), 0f, 24f, 0.2f, 0.4f, B, Palette.BrickPaving);
            Ledge(b, new Vector3(13f, B, -9f), 0f, 10f, 0.5f, 0.45f, Palette.Granite);
            Ledge(b, new Vector3(17f, B, -9f), 0f, 10f, 0.5f, 0.45f, Palette.Granite);
            Pond(b, 14f, 17f, 14f, 9f, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                var q = Quaternion.Euler(Range(-25f, 25f), Range(0f, 180f), Range(-15f, 15f));
                Shapes.BoxR(b, "Fountain tube", new Vector3(14f + Range(-4f, 4f), B + Range(1.5f, 4f), 17f + Range(-2f, 2f)),
                    new Vector3(1.4f, 1.4f, Range(4f, 7f)), q, Palette.Concrete);
            }
            Planter(b, new Vector3(-17f, B, -16f), 3f, 0.6f, true);
            Add(city, b, "EMB · SF", new Vector3(-4f, B + 1.05f, 9f), 180f);
            city.TrickGoal(b, "EMB · SF", "Kickflip down the EMB steps", TrickId.Kickflip, new Vector3(-16f, B + 0.6f, -3.5f), new Vector3(8f, B + 2.5f, 11f),
                new Vector3(-17f, -0.5f, -14f), new Vector3(9f, B + 0.6f, -5.2f), 0.8f);
        }

        // ------------------------------------------------------------------ Israel

        // The Tel Aviv Museum of Art: the white angular building, the wide steps to its terrace, long low ledges.
        static void TelAvivMuseum(Transform b, City city)
        {
            Sidewalk(b, Palette.LightGranite);
            Shapes.Block(b, "Museum", 6f, 17f, 32f, 12f, B, 12f, Palette.MuseumWhite);
            Shapes.BoxR(b, "Museum facet", new Vector3(6f, B + 10f, 11.5f), new Vector3(32f, 7f, 2f), Quaternion.Euler(-30f, 0f, 0f),
                Palette.MuseumWhite, false);
            Shapes.Box(b, "Museum glass", new Vector3(6f, B + 2.5f, 10.95f), new Vector3(20f, 4.4f, 0.1f), Palette.Window, 0f, false, 0.8f);
            Level(b, "Terrace", 6f, 7f, 30f, 6f, 0.8f, Palette.LightGranite, east: true, west: true);
            Stairs(b, new Vector3(6f, B + 0.8f, 4f), 0f, 18f, 0.2f, 0.42f, B, Palette.LightGranite);
            EdgeBesideStairs(b, 6f, 30f, 6f, 18f, 4f, B + 0.8f);
            foreach (float z in new[] { -4f, -10f, -16f })
                Ledge(b, new Vector3(4f, B, z), 90f, 14f, 0.6f, 0.45f, Palette.Granite);
            Planter(b, new Vector3(-15f, B, 6f), 3f, 0.6f, true);
            Planter(b, new Vector3(-15f, B, -8f), 3f, 0.6f, true);
            Add(city, b, "Tel Aviv Museum of Art", new Vector3(-10f, B + 0.05f, -20f), 0f);
            city.GrindGoal(b, "Tel Aviv Museum of Art", "Grind 5 m of a museum ledge", null, new Vector3(-3.5f, B + 0.2f, -16.6f), new Vector3(11.5f, B + 1f, -3.4f), 5f);
        }

        // Safra Square (Jerusalem city hall): Jerusalem stone, palms, a wide stair with a rail down the middle.
        static void SafraSquare(Transform b, City city)
        {
            Sidewalk(b, Palette.JerusalemStone);
            float h = 1.6f;
            Level(b, "Terrace", 0f, 12f, 44f, 22f, h, Palette.JerusalemStone, east: true, west: true);
            EdgeBesideStairs(b, 0f, 44f, 0f, 10f, 1f, B + h);
            Stairs(b, new Vector3(0f, B + h, 1f), 0f, 10f, 0.2f, 0.45f, B, Palette.JerusalemStone);
            Handrail(b, new Vector3(0f, B + h + 0.85f, 1.2f), new Vector3(0f, B + 0.85f, 1f - 7 * 0.45f - 0.25f), 0.85f);
            Building(b, 0f, 19.5f, 40f, 7f, B + h, 13f, Palette.JerusalemStone);
            Fountain(b, new Vector3(0f, B + h, 11f));
            PalmTree(b, new Vector3(-14f, B + h, 7f), 7f);
            PalmTree(b, new Vector3(14f, B + h, 7f), 7.5f);
            foreach (float x in new[] { -16f, -8f, 8f, 16f })
                PalmTree(b, new Vector3(x, B, -12f + Mathf.Abs(x) * 0.25f), Range(6f, 8f));
            Ledge(b, new Vector3(-9f, B, -4f), 90f, 5f, 0.6f, 0.45f, Palette.JerusalemStone);
            Ledge(b, new Vector3(9f, B, -4f), 90f, 5f, 0.6f, 0.45f, Palette.JerusalemStone);
            Add(city, b, "Safra Square · Jerusalem", new Vector3(-2.5f, B + h + 0.05f, 7f), 180f);   // beside the rail
            city.TrickGoal(b, "Safra Square · Jerusalem", "Kickflip the Safra stairs", TrickId.Kickflip, new Vector3(-5.2f, B + h - 0.4f, 0.5f), new Vector3(5.2f, B + h + 2f, 6f),
                new Vector3(-7f, -0.5f, -10f), new Vector3(7f, B + 0.6f, -2.2f), 1.2f);
        }

        // The Tel Aviv Port boardwalk: a wooden deck rolling in dunes, big wooden steps down toward the sea.
        static void TelAvivPort(Transform b, City city)
        {
            Sidewalk(b, Palette.Wood);
            Roller(b, new Vector3(-12f, B, -10f), 0f, 10f, 3.5f, 0.7f, 2f, Palette.Wood);
            Roller(b, new Vector3(4f, B, -14f), 90f, 8f, 3f, 0.5f, 1f, Palette.Wood);
            Roller(b, new Vector3(14f, B, -4f), 30f, 9f, 4f, 0.9f, 2.5f, Palette.Wood);
            Roller(b, new Vector3(-14f, B, 4f), 75f, 7f, 3f, 0.6f, 1f, Palette.Wood);
            // up onto the top deck, and the wide steps off it toward the water
            Shapes.Wedge(b, "Deck ramp", new Vector3(4f, B, -1f), 0f, 16f, 7f, 1.35f, Palette.Wood);
            Level(b, "Top deck", 4f, 10f, 16f, 8f, 1.35f, Palette.Wood, east: true, west: true);
            Stairs(b, new Vector3(4f, B + 1.35f, 14f), 180f, 16f, 0.45f, 0.9f, B, Palette.Wood);
            Shapes.Block(b, "Hangar", -15f, 16f, 14f, 12f, B, 7f, Palette.WarehouseWall);
            Add(city, b, "Tel Aviv Port", new Vector3(10f, B + 0.05f, -20f), 0f);
            city.TrickGoal(b, "Tel Aviv Port", "Ollie down the big wooden steps", null, new Vector3(-4.2f, B + 1f, 9f), new Vector3(12.2f, B + 3f, 14.6f),
                new Vector3(-5f, -0.5f, 15.6f), new Vector3(13f, B + 0.6f, 24f), 1f);
        }

        // Rabin Square: the big open square, the city hall on its columns, three steps up, the pool.
        static void RabinSquare(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            Building(b, 0f, 20.5f, 40f, 5f, B + 5f, 26f, Palette.Buildings[6]);
            for (float x = -18f; x <= 18.1f; x += 6f)
                Shapes.Block(b, "Column", x, 20.5f, 0.8f, 0.8f, B, 5f, Palette.Concrete);
            Level(b, "Terrace", 0f, 15f, 44f, 6f, 0.6f, Palette.Granite, east: true, west: true);
            Stairs(b, new Vector3(0f, B + 0.6f, 12f), 0f, 44f, 0.2f, 0.45f, B, Palette.Granite);
            Handrail(b, new Vector3(-8f, B + 0.6f + 0.85f, 12.2f), new Vector3(-8f, B + 0.85f, 12f - 2 * 0.45f - 0.25f), 0.85f);
            Handrail(b, new Vector3(8f, B + 0.6f + 0.85f, 12.2f), new Vector3(8f, B + 0.85f, 12f - 2 * 0.45f - 0.25f), 0.85f);
            Pond(b, 11f, -6f, 12f, 8f, 0.45f);
            for (float z = -16f; z <= 8.1f; z += 8f) Tree(b, new Vector3(-20f, B, z), 1f);
            Add(city, b, "Rabin Square · Tel Aviv", new Vector3(-6f, B + 0.05f, -19f), 0f);
            city.GrindGoal(b, "Rabin Square · Tel Aviv", "Grind a Rabin Square handrail", null, new Vector3(-9f, B, 10f), new Vector3(9f, B + 2.2f, 12.8f), 1f);
        }

        // Hayarkon Park's skatepark: quarter pipes, a pyramid, a bank to ledge and rails.
        static void Hayarkon(Transform b, City city)
        {
            float g = 0.02f;
            Shapes.Box(b, "Park slab", new Vector3(0f, g * 0.5f, 0f), new Vector3(BlockSize, g, BlockSize), Palette.ParkConcrete, 0f, true, 0.12f);
            Shapes.QuarterPipe(b, "Quarter pipe N", new Vector3(0f, g, 13f), 0f, 22f, 2.6f, 80f, 3f, Palette.Ramp, Palette.RampDeck);
            Shapes.QuarterPipe(b, "Quarter pipe E", new Vector3(14f, g, -2f), 90f, 12f, 2.2f, 70f, 2f, Palette.Ramp, Palette.RampDeck);
            // pyramid: a square top with a bank on each side
            Shapes.Block(b, "Pyramid top", -6f, -2f, 3f, 3f, g, 0.8f, Palette.Ramp);
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f;
                Vector3 front = new Vector3(-6f, g, -2f) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -4.5f);
                Shapes.Wedge(b, "Pyramid bank", front, yaw, 3f, 3f, 0.8f, Palette.Ramp);
            }
            // bank to ledge
            Shapes.Wedge(b, "Bank", new Vector3(-17f, g, -14f), 0f, 4f, 3f, 0.9f, Palette.Ramp);
            Shapes.Block(b, "Bank top", -17f, -10f, 4f, 2f, g, 0.9f, Palette.Ramp);
            Ledge(b, new Vector3(-17f, g + 0.9f, -9.4f), 90f, 4f, 0.5f, 0.35f, Palette.Ramp);
            FlatRail(b, new Vector3(4f, g, -14f), new Vector3(4f, g, -6f), 0.4f);
            Ledge(b, new Vector3(10f, g, -15f), 90f, 6f, 0.7f, 0.4f, Palette.Ramp);
            Add(city, b, "Hayarkon Skatepark · Tel Aviv", new Vector3(-4f, 0.08f, -21f), 0f);
            city.AirGoal(b, "Hayarkon Skatepark · Tel Aviv", "Air out of the big quarter pipe", new Vector3(-11.5f, 1f, 13f), new Vector3(11.5f, 4f, 17f), 0.8f);
        }
    }
}
