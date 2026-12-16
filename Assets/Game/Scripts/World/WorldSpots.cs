using UnityEngine;
using static FlickCity.CityBuilder;

namespace FlickCity
{
    /// <summary>
    /// The second map: famous street spots from around the world, one on each block of a street grid like Flick
    /// City's but a column of blocks wider on each side (6×4), with the waterfront along the north edge. They're built
    /// from memory of how the real places are laid out (the stair counts, gaps and ledges skaters know them for), not
    /// measured, and without their artworks.
    /// West column, south to north: Paris's Palais de Tokyo, then Rio: Praça XV, Praça Mauá, the Copacabana promenade.
    /// South row: LA (Hollywood High 16, El Toro 20, the Carlsbad gap) and Tel Aviv's Hayarkon skatepark.
    /// Second row: Barcelona's MACBA, London's Southbank undercroft, Philadelphia's Love Park, the Brooklyn Banks.
    /// Third row: San Francisco's Hubba Hideout and Wallenberg 4, the Tel Aviv Museum of Art, Jerusalem's Safra Square.
    /// North row, on the water: SF's Pier 7 and EMB, the Tel Aviv Port boardwalk, Rabin Square.
    /// East column, south to north: Paris's Place de la République and Trocadéro, then Shanghai: the Lujiazui ring
    /// footbridge and the Bund, with the far bank's towers across the water from it.
    /// </summary>
    public static class WorldSpots
    {
        const float B = CurbH;   // the top of a block's paving
        const float QuayZ = 127f;
        const int West = -1, East = 4;   // the outer columns

        delegate void Spot(Transform b, City city);

        public static City Build()
        {
            Seed(4321);
            var city = new City();
            var root = new GameObject("World Spots").transform;
            city.Root = root;

            // ground, streets, walls on three sides and the water on the fourth
            Shapes.Box(root, "Ground", new Vector3(0f, -0.5f, -4f), new Vector3(390f, 1f, 262f), Palette.Asphalt, 0f, true, 0.05f);
            RoadMarkings(root, West, East + 1);
            RoadWear(root, West, East + 1, 4322);
            float e = 193f, s = 133f, h = 4f;
            Shapes.Box(root, "Wall W", new Vector3(-e, h * 0.5f, -3f), new Vector3(1f, h, 260f), Palette.Concrete);
            Shapes.Box(root, "Wall E", new Vector3(e, h * 0.5f, -3f), new Vector3(1f, h, 260f), Palette.Concrete);
            Shapes.Box(root, "Wall S", new Vector3(0f, h * 0.5f, -s), new Vector3(e * 2f + 1f, h, 1f), Palette.Concrete);
            Shapes.Box(root, "Quay wall", new Vector3(0f, 0.45f, QuayZ + 0.3f), new Vector3(e * 2f, 0.9f, 0.6f), Palette.LightGranite);
            GrindRail.Add(root, new Vector3(-e + 2f, 0.9f, QuayZ + 0.3f), new Vector3(e - 2f, 0.9f, QuayZ + 0.3f), "Ledge");
            Shapes.Box(root, "Sea", new Vector3(0f, -1.2f, QuayZ + 150f), new Vector3(1200f, 0.1f, 300f), Palette.Water, 0f, false, 0.85f);

            Spot[,] layout =
            {
                { HollywoodHigh, ElToro, CarlsbadGap, Hayarkon },
                { Macba, Southbank, LovePark, BrooklynBanks },
                { HubbaHideout, Wallenberg, TelAvivMuseum, SafraSquare },
                { PierSeven, Embarcadero, TelAvivPort, RabinSquare },
            };
            Spot[] west = { PalaisDeTokyo, PracaXV, PracaMaua, Copacabana };   // rows 0..3
            Spot[] east = { Republique, Trocadero, Lujiazui, TheBund };
            // The spot list runs city by city: SF, LA, Barcelona, London, the East Coast, Israel, then the ones added
            // later on the end (so a saved spot number still means the same spot): Paris, Rio, Shanghai.
            (int col, int row)[] order =
            {
                (1, 3), (0, 3), (0, 2), (1, 2), (0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1), (3, 1),
                (2, 2), (3, 3), (2, 3), (3, 2), (3, 0),
                (East, 0), (East, 1), (West, 0),
                (West, 1), (West, 2), (West, 3),
                (East, 3), (East, 2),
            };
            var wear = new System.Random(4323);
            foreach ((int col, int row) in order)
            {
                Spot build = col == West ? west[row] : col == East ? east[row] : layout[row, col];
                var b = new GameObject("Block " + build.Method.Name).transform;
                b.SetParent(root, false);
                b.localPosition = BlockCenter(col, row);
                build(b, city);
                Corners(b);
                // worn by years of skating: scuffs, cracks, gum and dirt on every level top of the block
                WearOnGround(Wear, b, wear, new Vector3(-Half, B, -Half), new Vector3(Half, B, Half), 5f, 34, 9, 16, 12,
                    Skateable, OffPaint(b));
                FlushDetail(b);
            }
            FarBank(root);
            FlushDetail(root);

            GrindRail.TrimBuried(root);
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

        // MACBA: the white museum and, across the plaza in front of it, the long granite ledge; the five stair and the
        // big three (three tall tiers, once four) off the raised terrace; slanted granite banks; a bump to bar; lots of
        // flat ground.
        static void Macba(Transform b, City city)
        {
            Sidewalk(b, Palette.Marble);
            const string spot = "MACBA · Barcelona";
            Shapes.Block(b, "Museum", 0f, 18.5f, 44f, 9f, B, 14f, Palette.MuseumWhite);
            Shapes.Box(b, "Museum glass", new Vector3(4f, B + 7.5f, 13.95f), new Vector3(30f, 11f, 0.1f), Palette.Window, 0f, false, 0.8f);
            Shapes.Block(b, "Ramp tower", -16f, 11f, 8f, 4f, B, 12f, Palette.MuseumWhite);
            Level(b, "Long ledge", 4f, 11f, 32f, 5f, 0.5f, Palette.Granite, south: true, east: true);
            // the terrace: the five stair down its east side, the big three down its south side
            const float h = 5 * 0.17f;
            Level(b, "Terrace", -15f, -7f, 14f, 12f, h, Palette.Granite, north: true, west: true);
            Stairs(b, new Vector3(-8f, B + h, -4f), -90f, 6f, 0.17f, 0.32f, B, Palette.Granite);
            GrindRail.Add(b, new Vector3(-8.08f, B + h, -12.7f), new Vector3(-8.08f, B + h, -7.3f), "Ledge");
            Stairs(b, new Vector3(-15f, B + h, -13f), 0f, 8f, h / 3f, 0.8f, B, Palette.Granite);
            // slanted granite banks, a bump to bar, low ledges
            Shapes.Wedge(b, "Bank", new Vector3(16f, B, -16f), -90f, 5f, 3f, 0.6f, Palette.Granite);
            Shapes.Wedge(b, "Bank", new Vector3(-2f, B, -19f), 0f, 6f, 2.5f, 0.5f, Palette.Granite);
            Shapes.Wedge(b, "Bump", new Vector3(10f, B, -10f), 0f, 3f, 2f, 0.45f, Palette.Granite);
            FlatRail(b, new Vector3(8.6f, B, -7.8f), new Vector3(11.4f, B, -7.8f), 0.8f);
            Ledge(b, new Vector3(2f, B, -2f), 90f, 5f, 0.6f, 0.45f, Palette.Granite);
            Ledge(b, new Vector3(16f, B, 2f), 90f, 5f, 0.6f, 0.45f, Palette.Granite);
            Add(city, b, spot, new Vector3(4f, B + 0.05f, -20f), 0f);
            city.GrindGoal(b, spot, "Grind 6 m of the long granite ledge", null, new Vector3(-12.5f, B + 0.2f, 7.8f), new Vector3(20.5f, B + 1.2f, 9.4f), 6f);
            city.TrickGoal(b, spot, "Kickflip the MACBA 5", TrickId.Kickflip, new Vector3(-13f, B + h - 0.4f, -7.5f), new Vector3(-7.8f, B + h + 2f, -0.5f),
                new Vector3(-6.3f, -0.5f, -9f), new Vector3(2f, B + 0.5f, 1f), 0.6f);
            city.TrickGoal(b, spot, "Ollie the big three", null, new Vector3(-19.2f, B + h - 0.4f, -12f), new Vector3(-10.8f, B + h + 2f, -8f),
                new Vector3(-20f, -0.5f, -23.5f), new Vector3(-10f, B + 0.5f, -14.8f), 0.6f);
        }

        // Southbank: the undercroft under the Queen Elizabeth Hall: flat ground between the mushroom-headed concrete
        // columns, the little banks, the bigger banks up against the back wall, the wooden ledge, every surface sprayed.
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
                    Shapes.Block(b, "Pillar", p.x, p.z, 0.7f, 0.7f, B, roof - 0.7f, Palette.Concrete);
                    // the mushroom head flaring out under the roof
                    Shapes.Block(b, "Pillar head", p.x, p.z, 1.3f, 1.3f, B + roof - 0.7f, 0.35f, Palette.Concrete);
                    Shapes.Block(b, "Pillar head", p.x, p.z, 2.2f, 2.2f, B + roof - 0.35f, 0.35f, Palette.Concrete);
                    Graffiti(b, p + new Vector3(0f, 1.2f, -0.36f), 0.7f, 2f, 0f);
                }
            // banks up against the back wall
            foreach (float x in new[] { -13f, 13f })
            {
                Shapes.Wedge(b, "Bank", new Vector3(x, B, 9.5f), 0f, 6f, 3.5f, 1.3f, Palette.Concrete);
                Shapes.Block(b, "Bank top", x, 13.8f, 6f, 1.6f, B, 1.3f, Palette.Concrete);
            }
            // the little banks: low and short, in a row, to hit from the flat
            foreach (float x in new[] { -6f, -2f, 2f, 6f })
                Shapes.Wedge(b, "Little bank", new Vector3(x, B, 3f), 0f, 3.2f, 1.6f, 0.45f, Palette.Concrete);
            Ledge(b, new Vector3(0f, B, -8f), 90f, 7f, 0.6f, 0.4f, Palette.Wood);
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

        // Hubba Hideout (demolished in 2011): two oversized sets of six stairs side by side, each with a tall concrete
        // ledge, the hubba, down both sides.
        static void HubbaHideout(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            const float rise = 0.17f, run = 0.33f, h = 6 * rise, set = 4f;
            Level(b, "Upper level", 0f, 13f, 44f, 20f, h, Palette.Granite, east: true, west: true);
            float[] sets = { -4.6f, 4.6f };
            EdgeBesideStairs(b, 0f, 44f, 0f, 2f * 4.6f + set + 2.4f, 3f, B + h);
            foreach (float x in sets)
            {
                Stairs(b, new Vector3(x, B + h, 3f), 0f, set, rise, run, B, Palette.Concrete);
                for (int s = -1; s <= 1; s += 2)
                {
                    float hx = x + s * (set * 0.5f + 0.5f);
                    Vector3 top = new Vector3(hx, B + h + 0.55f, 3.1f), bottom = new Vector3(hx, B + 0.55f, 3f - 5 * run - 0.2f);
                    Shapes.SlopedBox(b, "Hubba", top, bottom, 1f, 1.3f, Palette.Concrete);
                    GrindRail.Add(b, top, bottom, "Ledge");
                }
            }
            Building(b, 0f, 19f, 40f, 8f, B + h, 12f, Palette.Buildings[6]);
            Bench(b, new Vector3(-10f, B, -10f), 90f);
            Add(city, b, "Hubba Hideout · SF", new Vector3(0f, B + h + 0.05f, 12f), 180f);
            city.GrindGoal(b, "Hubba Hideout · SF", "Boardslide the Hubba", "slide", new Vector3(-8.2f, B, -0.6f), new Vector3(8.2f, B + h + 1.6f, 3.6f), 1.5f);
        }

        // Wallenberg: the schoolyard ends in four big tiers of pavement and curbing, about 1.34 m down over about 5 m
        // (the 4-block), with an ordinary stairway beside them and the parking lot below.
        static void Wallenberg(Transform b, City city)
        {
            Sidewalk(b, Palette.Sidewalk);
            const float h = 1.34f, tier = h / 4f, run = 5.03f / 3f;
            Level(b, "Schoolyard", 0f, 12f, 40f, 24f, h, Palette.Concrete, west: true, east: true);
            EdgeBesideStairs(b, 0f, 40f, -0.75f, 12.5f, 0f, B + h);
            Stairs(b, new Vector3(-3f, B + h, 0f), 0f, 8f, tier, run, B, Palette.Concrete);
            // the stairway beside it, with its handrail
            Stairs(b, new Vector3(4f, B + h, 0f), 0f, 3f, h / 8f, 0.3f, B, Palette.Concrete);
            Handrail(b, new Vector3(5.6f, B + h + 0.85f, 0.2f), new Vector3(5.6f, B + 0.85f, -7 * 0.3f - 0.25f), 0.85f);
            Building(b, 0f, 20.5f, 36f, 6f, B + h, 10f, Palette.Brick);
            // the parking lot below
            for (float x = -17f; x <= 17.1f; x += 3f)
                Shapes.Paint(b, "Bay line", new Vector3(x, B + 0.004f, -17.5f), 0.12f, 5f, Palette.WhiteLine);
            Car(b, new Vector3(-11.5f, B, -17.5f), 0f, Pick(Palette.Cars));
            Car(b, new Vector3(9.5f, B, -17.5f), 180f, Pick(Palette.Cars));
            Add(city, b, "Wallenberg 4 · SF", new Vector3(-3f, B + h + 0.05f, 15f), 180f);
            city.TrickGoal(b, "Wallenberg 4 · SF", "Ollie the Wallenberg 4", null, new Vector3(-7.2f, B + h - 0.4f, -0.5f), new Vector3(1.2f, B + h + 2f, 5f),
                new Vector3(-9f, -0.5f, -14f), new Vector3(3f, B + 0.6f, -5.2f), 1f);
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

        // ------------------------------------------------------------------ helpers for Paris, Rio and Shanghai

        // A point round a circle (0° = +Z, clockwise seen from above, like a yaw).
        static Vector3 Polar(float deg, float r) =>
            new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, 0f, Mathf.Cos(deg * Mathf.Deg2Rad) * r);

        /// <summary>A level's north edge (at z) as ledges either side of a stair set going down to the north.</summary>
        static void NorthEdgeBesideStairs(Transform b, float levelX, float levelWidth, float stairX, float stairWidth, float z, float y)
        {
            float l = levelX - levelWidth * 0.5f + 0.3f, r = levelX + levelWidth * 0.5f - 0.3f;
            float sl = stairX - stairWidth * 0.5f - 0.3f, sr = stairX + stairWidth * 0.5f + 0.3f;
            if (sl - l > 0.5f) GrindRail.Add(b, new Vector3(l, y, z - 0.08f), new Vector3(sl, y, z - 0.08f), "Ledge");
            if (r - sr > 0.5f) GrindRail.Add(b, new Vector3(sr, y, z - 0.08f), new Vector3(r, y, z - 0.08f), "Ledge");
        }

        // A figure standing on something, out of reach (so no collider): a body, a head, one arm raised.
        static void Figure(Transform b, Vector3 feet, float scale, Color color)
        {
            Shapes.Visual(b, "Figure", Shapes.Cylinder, color, feet + Vector3.up * (0.9f * scale), Quaternion.identity,
                new Vector3(0.55f, 0.9f, 0.45f) * scale, 0.4f);
            Shapes.Visual(b, "Figure head", Shapes.Sphere, color, feet + Vector3.up * (2.05f * scale), Quaternion.identity,
                Vector3.one * (0.4f * scale), 0.4f);
            Shapes.Bar(b, "Figure arm", feet + new Vector3(0.22f, 1.55f, 0f) * scale, feet + new Vector3(0.45f, 2.7f, 0.15f) * scale,
                0.15f * scale, color, false);
        }

        // ------------------------------------------------------------------ Paris

        // Place de la République: a huge open square of pale concrete slabs (the real one is about 280 by 120 m, here
        // squeezed onto a block). At one end the monument, a tall plinth with a bronze figure on a square base three steps
        // up all round, the thin sheet of the water mirror beside it; long low wooden benches down both sides under rows
        // of plane trees, old candelabra lamps; the café's glass pavilion at the other end. Flatground and ledges.
        static void Republique(Transform b, City city)
        {
            Sidewalk(b, Palette.LightGranite);
            const string spot = "Place de la République · Paris";
            float bx = 12f, half = 4.5f, h = 0.6f;
            Level(b, "Monument base", bx, 0f, half * 2f, half * 2f, h, Palette.LightGranite);
            for (int i = 0; i < 4; i++)
                Stairs(b, new Vector3(bx, B + h, 0f) + Polar(i * 90f + 180f, half), i * 90f, half * 2f, 0.2f, 0.4f, B, Palette.LightGranite);
            Shapes.Block(b, "Plinth", bx, 0f, 3f, 3f, B + h, 7f, Palette.LightGranite);
            Shapes.Block(b, "Plinth cap", bx, 0f, 3.6f, 3.6f, B + h + 7f, 0.5f, Palette.LightGranite);
            Figure(b, new Vector3(bx, B + h + 7.5f, 0f), 1.6f, Palette.Bronze);
            Shapes.Paint(b, "Water mirror", new Vector3(1f, B + 0.004f, 0f), 7f, 12f, Palette.Water);
            foreach (float z in new[] { -15f, 15f })
                foreach (float x in new[] { -12f, 3f })
                    Ledge(b, new Vector3(x, B, z), 90f, 11f, 0.6f, 0.42f, Palette.Wood);
            foreach (float z in new[] { -20.5f, 20.5f })
                for (float x = -20f; x <= 20.1f; x += 8f)
                    Tree(b, new Vector3(x, B, z), 1f);
            foreach (float z in new[] { -11f, 11f })
                foreach (float x in new[] { -8f, 6f })
                    LightPole(b, new Vector3(x, B, z));
            Shapes.Box(b, "Café", new Vector3(-17.5f, B + 1.6f, 0f), new Vector3(7f, 3.2f, 10f), Palette.Glass, 0f, true, 0.8f);
            Shapes.Box(b, "Café roof", new Vector3(-17.5f, B + 3.35f, 0f), new Vector3(9f, 0.3f, 12.5f), Palette.Wood);
            Add(city, b, spot, new Vector3(-22f, B + 0.05f, 9.5f), 90f);
            city.GrindGoal(b, spot, "Grind 6 m of a République bench", null, new Vector3(-18f, B + 0.2f, -16f), new Vector3(9f, B + 1.1f, 16f), 6f);
            city.TrickGoal(b, spot, "Kickflip off the monument's steps", TrickId.Kickflip,
                new Vector3(bx - half, B + h - 0.3f, -half), new Vector3(bx + half, B + h + 2f, half),
                new Vector3(bx - half - 6f, -0.5f, -half - 6f), new Vector3(bx + half + 6f, B + 0.5f, half + 6f), 0.4f);
            city.ManualGoal(b, spot, "Manual 8 m across the square", new Vector3(-24f, -0.5f, -12f), new Vector3(6f, B + 0.6f, 12f), 8f);
        }

        // Trocadéro: the long esplanade of big pale stone slabs between the two wings of the palace, smooth for
        // flatground, gilded statues on plinths along its sides, and at its end the wide steps down to the long
        // fountain basin. (Here it's raised above the street with a ramp up to it, so the steps go down to the street.)
        static void Trocadero(Transform b, City city)
        {
            Sidewalk(b, Palette.LightGranite);
            const string spot = "Trocadéro · Paris";
            float h = 2f;
            Level(b, "Esplanade", 0f, -4f, 24f, 22f, h, Palette.Marble, east: true, west: true);   // z -15 .. 7
            Shapes.Wedge(b, "Ramp up", new Vector3(0f, B, -23f), 0f, 10f, 8f, h, Palette.LightGranite);
            Stairs(b, new Vector3(0f, B + h, 7f), 180f, 14f, 0.2f, 0.4f, B, Palette.LightGranite);
            NorthEdgeBesideStairs(b, 0f, 24f, 0f, 14f, 7f, B + h);
            Pond(b, 0f, 19.5f, 20f, 8f, 0.5f);
            for (int i = 0; i < 5; i++)
                Shapes.Visual(b, "Fountain jet", Shapes.Cylinder, Palette.SignWhite, new Vector3(-8f + i * 4f, B + 1.6f, 19.5f),
                    Quaternion.identity, new Vector3(0.25f, 1.2f, 0.25f), 0.6f, false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Building(b, sx * 19f, 0f, 9f, 44f, B, 13f, Palette.ParisStone);
                for (int k = 0; k < 3; k++)
                {
                    float z = -11f + k * 7f;
                    Shapes.Block(b, "Plinth", sx * 10.8f, z, 1.2f, 1.2f, B + h, 1.4f, Palette.ParisStone);
                    Figure(b, new Vector3(sx * 10.8f, B + h + 1.4f, z), 0.9f, Palette.TrafficYellow);
                }
            }
            Add(city, b, spot, new Vector3(-4f, B + h + 0.05f, -13f), 0f);
            city.TrickGoal(b, spot, "Ollie the Trocadéro steps", null, new Vector3(-7.2f, B + h - 0.4f, 0f), new Vector3(7.2f, B + h + 2f, 7.5f),
                new Vector3(-9f, -0.5f, 11.2f), new Vector3(9f, B + 0.6f, 15.4f), 1.6f);
            city.ComboGoal(b, spot, "Bank a 5,000 point combo on the esplanade", new Vector3(-12f, B + h - 0.5f, -15f),
                new Vector3(12f, B + h + 5f, 7f), 5000f);
        }

        // Le Dôme: the esplanade between the Palais de Tokyo and the Musée d'Art Moderne, its two colonnaded wings either
        // side. From the upper esplanade the big sixteen stair goes down with a hubba each side to a wide flat area; to
        // the east, a side terrace steps down by a double set of three, three stairs, a landing and three more. Manual
        // pads on the flat, Bourdelle's big statue at the foot of the stairs, the reflecting basin beyond. A ramp up the
        // west side reaches the esplanade.
        static void PalaisDeTokyo(Transform b, City city)
        {
            Sidewalk(b, Palette.LightGranite);
            const string spot = "Palais de Tokyo · Paris";
            const float rise = 0.1625f, run = 0.32f, upper = 16 * rise, side = 6 * 0.17f, landing = 3 * 0.17f;
            // (the levels' smooth pale paving, the stairs and ledges a darker stone so each level shows)
            Level(b, "Upper esplanade", 0f, -14f, 30f, 12f, upper, Palette.Marble, south: true);   // z -20 .. -8
            Shapes.Wedge(b, "Ramp up", new Vector3(-23.8f, B, -14f), 90f, 8f, 8.8f, upper, Palette.LightGranite);
            // the sixteen, with its hubbas
            const float sx16 = -3f, w16 = 10f;
            Stairs(b, new Vector3(sx16, B + upper, -8f), 180f, w16, rise, run, B, Palette.Granite);
            float foot = -8f + 15 * run;   // where the last step meets the flat
            for (int s = -1; s <= 1; s += 2)
            {
                float hx = sx16 + s * (w16 * 0.5f + 0.6f);
                Vector3 top = new Vector3(hx, B + upper + 0.5f, -8.1f), bottom = new Vector3(hx, B + 0.5f, foot + 0.2f);
                Shapes.SlopedBox(b, "Hubba", top, bottom, 1.1f, 1.4f, Palette.Granite);
                GrindRail.Add(b, top, bottom, "Ledge");
            }
            GrindRail.Add(b, new Vector3(-14.7f, B + upper, -8.08f), new Vector3(-9.2f, B + upper, -8.08f), "Ledge");
            // the side terrace and its double set of three
            Level(b, "Side terrace", 9.5f, -3f, 11f, 10f, side, Palette.LightGranite, east: true);   // x 4 .. 15, z -8 .. 2
            Level(b, "Landing", 9.5f, 4.5f, 8f, 5f, landing, Palette.LightGranite, east: true, west: true);   // z 2 .. 7
            Stairs(b, new Vector3(9.5f, B + side, 2f), 180f, 6f, 0.17f, run, B + landing, Palette.Granite);
            Stairs(b, new Vector3(9.5f, B + landing, 7f), 180f, 6f, 0.17f, run, B, Palette.Granite);
            NorthEdgeBesideStairs(b, 9.5f, 11f, 9.5f, 8f, 2f, B + side);
            // the flat below: manual pads, the statue
            Ledge(b, new Vector3(-11f, B, 3f), 0f, 4f, 2f, 0.25f, Palette.LightGranite);
            Ledge(b, new Vector3(-1f, B, 7f), 90f, 4f, 2f, 0.25f, Palette.LightGranite);
            Shapes.Block(b, "Statue plinth", -11f, 10f, 2.6f, 2.6f, B, 2.4f, Palette.ParisStone);
            Figure(b, new Vector3(-11f, B + 2.4f, 10f), 1.7f, Palette.Bronze);
            Pond(b, 0f, 18f, 24f, 7f, 0.45f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Building(b, sx * 20f, 9f, 8f, 30f, B, 12f, Palette.ParisStone);
                for (float z = -4f; z <= 22.1f; z += 3.25f)
                    Shapes.Block(b, "Column", sx * 15.6f, z, 0.7f, 0.7f, B, 10f, Palette.ParisStone);
                Shapes.Box(b, "Entablature", new Vector3(sx * 15.8f, B + 10.4f, 9f), new Vector3(1.4f, 0.8f, 30f), Palette.ParisStone);
            }
            Add(city, b, spot, new Vector3(-6f, B + upper + 0.05f, -17f), 0f);
            city.TrickGoal(b, spot, "Ollie the Dôme sixteen", null, new Vector3(-8f, B + upper - 0.4f, -12f),
                new Vector3(2f, B + upper + 2f, -7.6f), new Vector3(-10f, -0.5f, foot + 0.3f), new Vector3(4f, B + 0.6f, 13f), 2f);
            city.GrindGoal(b, spot, "Grind a Dôme hubba", null, new Vector3(-9.4f, B, -8.6f), new Vector3(3.4f, B + upper + 1.6f, foot + 0.6f), 2f);
            city.TrickGoal(b, spot, "Kickflip the double set", TrickId.Kickflip, new Vector3(6.4f, B + side - 0.3f, -3f),
                new Vector3(12.6f, B + side + 2f, 2.3f), new Vector3(5f, -0.5f, 7.7f), new Vector3(14f, B + 0.6f, 14f), 0.8f);
        }

        // ------------------------------------------------------------------ Rio de Janeiro

        // Praça XV: the old imperial square by the ferries. Wide granite paving, the white colonial palace down one
        // side, the stone fountain pavilion toward the bay, royal palms, long stone benches, and a low terrace with
        // three steps down and ledges along it.
        static void PracaXV(Transform b, City city)
        {
            Sidewalk(b, Palette.LightGranite);
            const string spot = "Praça XV · Rio";
            Building(b, -18.5f, -2f, 11f, 40f, B, 9f, Palette.MuseumWhite);
            Shapes.Block(b, "Fountain pavilion", 13f, 15f, 4f, 4f, B, 5f, Palette.Granite);
            Shapes.Block(b, "Pavilion top", 13f, 15f, 3f, 3f, B + 5f, 1.2f, Palette.Granite);
            Shapes.Block(b, "Pavilion finial", 13f, 15f, 1f, 1f, B + 6.2f, 1.5f, Palette.Granite);
            Level(b, "Terrace", 4f, -12f, 22f, 9f, 0.6f, Palette.Granite, east: true, west: true, south: true);   // z -16.5 .. -7.5
            Stairs(b, new Vector3(4f, B + 0.6f, -7.5f), 180f, 10f, 0.2f, 0.4f, B, Palette.Granite);
            NorthEdgeBesideStairs(b, 4f, 22f, 4f, 10f, -7.5f, B + 0.6f);
            foreach (float x in new[] { -4f, 8f })
                Ledge(b, new Vector3(x, B, 6f), 0f, 7f, 0.6f, 0.45f, Palette.Granite);
            Ledge(b, new Vector3(2f, B, 14f), 90f, 9f, 0.6f, 0.45f, Palette.Granite);
            foreach (Vector3 p in new[] { new Vector3(-9f, B, 10f), new Vector3(-9f, B, 20f), new Vector3(20f, B, -2f), new Vector3(20f, B, 6f), new Vector3(4f, B, 20f) })
                PalmTree(b, p, Range(9f, 12f));
            Add(city, b, spot, new Vector3(4f, B + 0.65f, -14f), 0f);
            city.TrickGoal(b, spot, "Kickflip the Praça XV three", TrickId.Kickflip, new Vector3(-1.2f, B + 0.3f, -12f), new Vector3(9.2f, B + 2f, -7.2f),
                new Vector3(-3f, -0.5f, -5.6f), new Vector3(11f, B + 0.5f, 2f), 0.4f);
            city.GrindGoal(b, spot, "Grind 4 m of a Praça XV bench", null, new Vector3(-6f, B + 0.2f, 1f), new Vector3(10f, B + 1.1f, 15f), 4f);
        }

        // Praça Mauá: the waterfront square as it was redone in 2015: smooth granite, long reflecting pools with low
        // stone rims leading to the white science museum, which sits in a ring of pools under its roof of long white fins
        // reaching out; long benches, the bike path, and the art museum's wavy white canopy up over its building.
        static void PracaMaua(Transform b, City city)
        {
            Sidewalk(b, Palette.LightGranite);
            const string spot = "Praça Mauá · Rio";
            Shapes.Block(b, "Museum", 0f, 18.5f, 30f, 7f, B, 5f, Palette.MuseumWhite);
            Shapes.Box(b, "Museum glass", new Vector3(0f, B + 2.2f, 14.95f), new Vector3(24f, 3.6f, 0.1f), Palette.Window, 0f, false, 0.8f);
            // the pools round the museum: along its front and down both ends
            Pond(b, 0f, 13.2f, 33f, 2.4f, 0.35f);
            Pond(b, -16.6f, 18.5f, 2.2f, 8f, 0.35f);
            Pond(b, 16.6f, 18.5f, 2.2f, 8f, 0.35f);
            Shapes.Paint(b, "Bike path", new Vector3(22.2f, B + 0.004f, -3f), 1.8f, 34f, Palette.BikeRed);
            for (int i = 0; i < 15; i++)
            {
                float x = -18.2f + i * 2.6f, tilt = Mathf.Sin(i * 0.55f) * 22f;
                Shapes.BoxR(b, "Roof fin", new Vector3(x, B + 6.2f, 16.5f), new Vector3(0.35f, 0.25f, 15f),
                    Quaternion.Euler(-8f + tilt * 0.3f, 0f, tilt), Palette.MuseumWhite, false);
            }
            Pond(b, -7f, 0f, 5f, 18f, 0.4f);
            Pond(b, 7f, 0f, 5f, 18f, 0.4f);
            foreach (float x in new[] { -15f, 15f })
                Ledge(b, new Vector3(x, B, 0f), 0f, 12f, 0.6f, 0.45f, Palette.Granite);
            // the art museum and its wavy canopy on slim pillars
            Building(b, -15f, -16f, 14f, 12f, B, 8f, Palette.MuseumWhite);
            for (int k = 0; k < 10; k++)
                Shapes.Box(b, "Canopy", new Vector3(-22.2f + k * 1.6f, B + 10f + Mathf.Sin(k * 0.8f) * 0.5f, -16f), new Vector3(1.7f, 0.3f, 14f),
                    Palette.MuseumWhite, 0f, false);
            foreach (float x in new[] { -22.5f, -7.5f })
                foreach (float z in new[] { -22.5f, -9.5f })
                    Shapes.Bar(b, "Canopy pillar", new Vector3(x, B, z), new Vector3(x, B + 9.8f, z), 0.25f, Palette.MuseumWhite);
            for (float z = -18f; z <= 18.1f; z += 9f) PalmTree(b, new Vector3(20.5f, B, z), Range(8f, 11f));
            Add(city, b, spot, new Vector3(0f, B + 0.05f, -20f), 0f);
            city.GrindGoal(b, spot, "Grind 6 m of a reflecting pool's rim", null, new Vector3(-10f, B + 0.2f, -9.5f), new Vector3(10f, B + 1f, 9.5f), 6f);
            city.ManualGoal(b, spot, "Manual 10 m between the pools", new Vector3(-4.3f, -0.5f, -22f), new Vector3(4.3f, B + 0.6f, 11.6f), 10f);
        }

        // Copacabana: the beachfront promenade in its black and white wave mosaic, the red bike path along the road,
        // the low wall down to the sand, beach kiosks, palms and a lifeguard post on the beach.
        static void Copacabana(Transform b, City city)
        {
            Sidewalk(b, Palette.MosaicWhite);
            const string spot = "Copacabana · Rio";
            // the waves: black bands curving along the promenade, laid as short straight pieces into one mesh
            var d = Detail;
            for (int j = 0; j < 9; j++)
            {
                float z0 = -17f + j * 2f;
                Vector3 prev = Vector3.zero;
                for (int i = 0; i <= 96; i++)
                {
                    float x = -23.6f + i * 0.49f;
                    var p = new Vector3(x, B + 0.003f, z0 + Mathf.Sin(x * Mathf.PI * 2f / 5.2f) * 0.7f);
                    if (i > 0)
                    {
                        Vector3 dd = p - prev;
                        d.Box((p + prev) * 0.5f, new Vector3(1f, 0.006f, dd.magnitude + 0.06f), Mathf.Atan2(dd.x, dd.z) * Mathf.Rad2Deg,
                            Palette.MosaicBlack, 0.05f);
                    }
                    prev = p;
                }
            }
            Shapes.Paint(b, "Bike path", new Vector3(0f, B + 0.004f, -21f), 48f, 1.8f, Palette.BikeRed);
            Ledge(b, new Vector3(0f, B, 1.2f), 90f, 46f, 0.5f, 0.4f, Palette.MosaicWhite);
            Shapes.Paint(b, "Sand", new Vector3(0f, B + 0.004f, 12.7f), 47.6f, 22.5f, Palette.Sand);
            foreach (float x in new[] { -13f, 11f })
            {
                Shapes.Block(b, "Kiosk", x, 5f, 3f, 3f, B, 2.6f, Palette.KioskGreen);
                Shapes.Box(b, "Kiosk roof", new Vector3(x, B + 2.75f, 5f), new Vector3(4.2f, 0.3f, 4.2f), Palette.SignWhite);
            }
            // the lifeguard post: a hut up on legs
            foreach (float lx in new[] { -0.8f, 0.8f })
                foreach (float lz in new[] { -0.8f, 0.8f })
                    Shapes.Bar(b, "Post leg", new Vector3(2f + lx, B, 16f + lz), new Vector3(2f + lx, B + 2.4f, 16f + lz), 0.12f, Palette.DarkMetal);
            Shapes.Box(b, "Lifeguard hut", new Vector3(2f, B + 3.2f, 16f), new Vector3(2.2f, 1.6f, 2.2f), Palette.SignWhite);
            Shapes.Box(b, "Hut roof", new Vector3(2f, B + 4.1f, 16f), new Vector3(2.6f, 0.2f, 2.6f), Palette.HydrantRed);
            foreach (float x in new[] { -20f, -7f, 6f, 19f }) PalmTree(b, new Vector3(x, B, 3.5f), Range(8f, 11f));
            Add(city, b, spot, new Vector3(-21f, B + 0.05f, -9f), 90f);
            city.GrindGoal(b, spot, "Grind 8 m of the beach wall", null, new Vector3(-23.5f, B + 0.2f, 0.6f), new Vector3(23.5f, B + 1.1f, 1.9f), 8f);
            city.SpeedGoal(b, spot, "Cruise the promenade at 22 km/h", new Vector3(-24f, -0.5f, -22f), new Vector3(24f, B + 1f, 0.5f), 22f / 3.6f);
        }

        // ------------------------------------------------------------------ Shanghai

        // The Bund: the riverside promenade raised about 3 m above the street on the flood embankment: wide granite
        // slabs, a low stone parapet along the river, two stair sets with handrails and a long ramp up from the road, and
        // across the road the old stone banks and the customs house with its clock tower. The far bank's towers are
        // across the water (FarBank).
        static void TheBund(Transform b, City city)
        {
            Sidewalk(b, Palette.Granite);
            const string spot = "The Bund · Shanghai";
            float h = 3f, front = 0.5f;   // the promenade's road-side edge (z)
            Level(b, "Promenade", 0f, 12f, 46f, 23f, h, Palette.LightGranite, east: true, west: true);   // z 0.5 .. 23.5
            Shapes.Block(b, "Parapet", 0f, 23.05f, 46f, 0.7f, B + h, 0.6f, Palette.Granite);
            GrindRail.Add(b, new Vector3(-22.7f, B + h + 0.6f, 23.05f), new Vector3(22.7f, B + h + 0.6f, 23.05f), "Ledge");
            foreach (float x in new[] { -14f, 14f })
            {
                Stairs(b, new Vector3(x, B + h, front), 0f, 6f, 0.2f, 0.32f, B, Palette.LightGranite);
                Handrail(b, new Vector3(x, B + h + 0.85f, front + 0.2f), new Vector3(x, B + 0.85f, front - 14 * 0.32f - 0.25f), 0.85f);
            }
            Shapes.Wedge(b, "Ramp", new Vector3(0f, B, front - 12f), 0f, 8f, 12f, h, Palette.LightGranite);
            foreach (float x0 in new[] { -22.7f, -10.7f, 4.3f, 17.3f })
                GrindRail.Add(b, new Vector3(x0, B + h, front + 0.08f), new Vector3(x0 + 5.4f, B + h, front + 0.08f), "Ledge");
            foreach (float x in new[] { -16f, 0f, 16f }) LightPole(b, new Vector3(x, B + h, 21.5f));
            Building(b, -11f, -19.5f, 24f, 9f, B, 18f, Palette.ParisStone);
            Building(b, 13f, -19.5f, 20f, 9f, B, 16f, Palette.ParisStone);
            Shapes.Block(b, "Clock tower", 13f, -19.5f, 5f, 5f, B + 16f, 8f, Palette.ParisStone);
            for (int i = 0; i < 4; i++)
                Shapes.Visual(b, "Clock", Shapes.Cylinder, Palette.SignWhite, new Vector3(13f, B + 21f, -19.5f) + Polar(i * 90f, 2.53f),
                    Quaternion.FromToRotation(Vector3.up, Polar(i * 90f, 1f)), new Vector3(2.2f, 0.05f, 2.2f), 0.3f, false);
            Shapes.Block(b, "Tower top", 13f, -19.5f, 3f, 3f, B + 24f, 2.5f, Palette.ParisStone);
            Add(city, b, spot, new Vector3(-20f, B + h + 0.05f, 12f), 90f);
            city.TrickGoal(b, spot, "Ollie down the Bund steps", null, new Vector3(-17.2f, B + h - 0.4f, 0f), new Vector3(17.2f, B + h + 2f, 4f),
                new Vector3(-19f, -0.5f, -11f), new Vector3(19f, B + 0.6f, -4.2f), 2.4f);
            city.GrindGoal(b, spot, "Grind 8 m of the river wall", null, new Vector3(-23f, B + h + 0.3f, 22.4f), new Vector3(23f, B + h + 1.6f, 23.7f), 8f);
        }

        // Lujiazui: the great ring of footbridge 5.5 m over the roundabout among the towers (wide enough for about fifteen
        // people abreast), on columns, with glass walls on both sides and stairs down from it toward the four corners;
        // under it granite and a few ledges. The real ring is much bigger round; here it fits a block.
        static void Lujiazui(Transform b, City city)
        {
            Sidewalk(b, Palette.Granite);
            const string spot = "Lujiazui ring · Shanghai";
            float h = 5.5f, r = 12.5f, w = 5.5f, ri = r - w * 0.5f, ro = r + w * 0.5f, wall = 1.1f;
            Shapes.MeshObject(b, "Ring deck", Shapes.RingMesh(ri, ro, 0.6f, 0f, 360f, 48), Palette.Concrete, new Vector3(0f, B + h, 0f),
                Quaternion.identity);
            // glass walls: all the way round inside, and outside between the stairs
            Shapes.MeshObject(b, "Inner glass", Shapes.RingMesh(ri, ri + 0.08f, wall, 0f, 360f, 48), Palette.Glass,
                new Vector3(0f, B + h + wall, 0f), Quaternion.identity);
            float[] stairsAt = { 45f, 135f, 225f, 315f };
            float gap = 9f;   // degrees either side of each stair set left open
            foreach (float a in stairsAt)
            {
                Shapes.MeshObject(b, "Outer glass", Shapes.RingMesh(ro - 0.08f, ro, wall, a + gap, a + 90f - gap, 12), Palette.Glass,
                    new Vector3(0f, B + h + wall, 0f), Quaternion.identity);
                Stairs(b, new Vector3(0f, B + h, 0f) + Polar(a, ro - 0.1f), a + 180f, 4f, 0.275f, 0.32f, B, Palette.Granite);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Polar(22.5f + i * 45f, r);
                Shapes.Block(b, "Column", p.x, p.z, 0.9f, 0.9f, B, h - 0.6f, Palette.Concrete);
            }
            // under the ring: the crossroads' granite, ledges round the middle
            for (int i = 0; i < 4; i++)
                Ledge(b, new Vector3(0f, B, 0f) + Polar(i * 90f, 5f), i * 90f + 90f, 5f, 0.6f, 0.45f, Palette.Granite);
            // the towers round it
            Building(b, 0f, 21f, 14f, 6f, B, 60f, Palette.Buildings[6]);
            Building(b, 21f, 0f, 6f, 14f, B, 75f, Palette.Buildings[1]);
            Building(b, 0f, -21f, 14f, 6f, B, 48f, Palette.Buildings[6]);
            Building(b, -21f, 0f, 6f, 14f, B, 55f, Palette.Buildings[1]);
            Add(city, b, spot, new Vector3(0f, B + h + 0.05f, -r), 90f);
            Vector3 top = Polar(45f, ro), foot = Polar(45f, ro + 19 * 0.32f);
            city.TrickGoal(b, spot, "Ollie down a ring stair set", null, new Vector3(top.x - 2.5f, B + h - 0.6f, top.z - 2.5f),
                new Vector3(top.x + 1f, B + h + 2f, top.z + 1f), new Vector3(foot.x - 0.5f, -0.5f, foot.z - 0.5f),
                new Vector3(Half, B + 0.6f, Half), 3f);
            city.ComboGoal(b, spot, "Bank a 4,000 point combo up on the ring", new Vector3(-ro, B + h - 0.5f, -ro),
                new Vector3(ro, B + h + 5f, ro), 4000f);
        }

        // Across the water from the Bund: the far bank, its TV tower (balls strung on a column between three legs)
        // and glass towers. Shanghai's own: it's only seen from Shanghai's corner of the map (the east column north of
        // Trocadéro), not from Rio, Paris or the rest across the water.
        static readonly Rect ShanghaiCorner = new Rect(-120f + Pitch * East, -120f + Pitch * 2, 100f, 500f);

        static void FarBank(Transform root)
        {
            var t = new GameObject("Far bank").transform;
            t.SetParent(root, false);
            Shapes.Box(t, "Far bank", new Vector3(190f, -0.4f, 345f), new Vector3(300f, 1.2f, 70f), Palette.Concrete, 0f, false);
            var tower = new Vector3(150f, 0.2f, 335f);
            for (int i = 0; i < 3; i++)
                Shapes.Bar(t, "Tower leg", tower + Polar(i * 120f, 14f), tower + Vector3.up * 55f, 4f, Palette.Concrete, false);
            Shapes.Bar(t, "Tower column", tower, tower + Vector3.up * 150f, 6f, Palette.Concrete, false);
            Shapes.Visual(t, "Tower ball", Shapes.Sphere, Palette.PearlPink, tower + Vector3.up * 55f, Quaternion.identity, Vector3.one * 34f, 0.5f);
            Shapes.Visual(t, "Tower ball", Shapes.Sphere, Palette.PearlPink, tower + Vector3.up * 112f, Quaternion.identity, Vector3.one * 20f, 0.5f);
            Shapes.Visual(t, "Tower ball", Shapes.Sphere, Palette.PearlPink, tower + Vector3.up * 140f, Quaternion.identity, Vector3.one * 8f, 0.5f);
            Shapes.Bar(t, "Tower spire", tower + Vector3.up * 150f, tower + Vector3.up * 185f, 1.5f, Palette.Metal, false);
            float[,] towers = { { 190f, 340f, 140f }, { 215f, 350f, 175f }, { 240f, 330f, 120f }, { 115f, 350f, 95f }, { 265f, 355f, 90f }, { 90f, 330f, 70f } };
            for (int i = 0; i < towers.GetLength(0); i++)
                Building(t, towers[i, 0], towers[i, 1], 22f, 22f, 0.2f, towers[i, 2], Palette.Buildings[i % 2 == 0 ? 6 : 1]);
            FlushDetail(t);   // the towers' windows and trim under t too, so they hide with it
            SeenFrom.Add(t.gameObject, ShanghaiCorner);
        }
    }
}
