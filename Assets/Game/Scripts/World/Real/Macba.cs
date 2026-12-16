using System.Collections.Generic;
using UnityEngine;
using static FlickCity.CityBuilder;

namespace FlickCity
{
    /// <summary>
    /// The third map: MACBA and the Plaça dels Àngels in Barcelona's Raval, at real size and in its real place among
    /// the real streets. The streets, squares, trees and every building's outline and height come from OpenStreetMap
    /// (<see cref="MacbaData"/>, made by Tools/osm2map.py); the museum's forecourt, the long ledge and the big three
    /// are placed on OpenStreetMap's outline of the forecourt, their heights read from photos of the plaza.
    /// The square is shown as skaters know it, before the museum's extension works fenced off its east side in 2025.
    /// Map data (c) OpenStreetMap contributors, ODbL.
    /// </summary>
    public static class Macba
    {
        // The forecourt runs along the museum's front 36.8° north of east. Its own frame: z along the front from the
        // south-west end to the north-east one (u), x out from the museum toward the square (v).
        const float Yaw = 53.2f;
        const float FrontV = -4.75f;               // the museum's glass front
        const float LedgeV = 3.0f;                 // the long ledge: the forecourt's edge on the square side
        const float SouthU = -25.7f, NorthU = 26.2f;
        const float SouthH = 0.6f, NorthH = 1.0f;  // the square falls away toward the north-east end
        const float NotchV = -1.8f;                // the entrance block takes the south-west end's back corner
        const float Rise = SouthH / 3f, Run = 0.9f;
        const float HalfX = 150f, HalfZ = 140f;

        public static City Build()
        {
            Seed(8001);
            SpotExtras.ClearStreets();
            var city = new City();
            var root = new GameObject("MACBA Barcelona").transform;
            city.Root = root;

            Ground(root);
            Buildings(root);
            Museum(root);
            Transform f = Forecourt(root, city);
            Square(root);
            foreach (Vector2 t in Footprints.Ring(MacbaData.Trees))
                Tree(root, new Vector3(t.x, 0f, t.y), Range(0.8f, 1.05f));

            // where you start
            city.AddSpot("MACBA · long ledge", W(f, 9f, 0.05f, -20f), Yaw);
            city.AddSpot("MACBA · big three", W(f, 0.6f, SouthH + 0.05f, -19f), Yaw + 180f);
            city.AddSpot("Plaça dels Àngels", W(f, 24f, 0.05f, 2f), Yaw - 90f);
            city.Battle = new City.Spot { Name = "Plaça dels Àngels", Position = W(f, 20f, 0.05f, -16f), Yaw = Yaw };

            // parked cars and the big street containers, the pavements' clutter, and years of wear on the square
            var life = new StreetLife.Place
            {
                T = root, HalfX = HalfX, HalfZ = HalfZ, Streets = MacbaData.Streets, Buildings = MacbaData.Buildings,
                Squares = MacbaData.Squares, Seed = 8002, Dumpsters = 12, WearRadius = 40f,
            };
            foreach (City.Spot s in city.Spots) life.Spots.Add(s.Position);
            StreetLife.Build(life);

            Goals(root, f, city);
            FlushDetail(root);
            GrindRail.TrimBuried(root);
            StaticBatchingUtility.Combine(root.gameObject);
            return city;
        }

        /// <summary>A point in the forecourt's frame (x out to the square, z along the front) as a world point.</summary>
        static Vector3 W(Transform f, float v, float y, float u) => f.TransformPoint(new Vector3(v, y, u));

        static float TopAt(float u) => Mathf.Lerp(SouthH, NorthH, Mathf.InverseLerp(SouthU, NorthU, u));

        // ------------------------------------------------------------------ the city around it

        static void Ground(Transform root)
        {
            Shapes.Box(root, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(HalfX * 2f + 20f, 1f, HalfZ * 2f + 20f), Palette.Sidewalk, 0f, true, 0.06f);
            foreach (float[] s in MacbaData.Streets)
            {
                var line = new List<Vector2>();
                for (int i = 1; i + 1 < s.Length; i += 2) line.Add(new Vector2(s[i], s[i + 1]));
                Detail.Add(Footprints.Strip(line, s[0], 0.012f), Matrix4x4.identity, Palette.Asphalt, 0.05f);
                SpotExtras.Street(line, s[0], Matrix4x4.identity);
            }
            float e = HalfX + 1f, n = HalfZ + 1f, h = 4f;
            Shapes.Box(root, "Wall W", new Vector3(-e, h * 0.5f, 0f), new Vector3(1f, h, n * 2f), Palette.Concrete);
            Shapes.Box(root, "Wall E", new Vector3(e, h * 0.5f, 0f), new Vector3(1f, h, n * 2f), Palette.Concrete);
            Shapes.Box(root, "Wall S", new Vector3(0f, h * 0.5f, -n), new Vector3(e * 2f, h, 1f), Palette.Concrete);
            Shapes.Box(root, "Wall N", new Vector3(0f, h * 0.5f, n), new Vector3(e * 2f, h, 1f), Palette.Concrete);
        }

        static void Buildings(Transform root)
        {
            var solids = new Shapes.MeshBatch();
            Palette.FacadeKind[] kinds = { Palette.FacadeKind.ConcreteGrid, Palette.FacadeKind.ConcreteGrid, Palette.FacadeKind.BrickPiers };
            foreach (float[] b in MacbaData.Buildings)
            {
                List<Vector2> p = Footprints.Ring(b, 3);
                if (p.Count < 3) continue;
                bool stone = b[0] > 1.5f;
                float h = b[1], y0 = b[2];
                Color wall = stone ? Palette.JerusalemStone : Pick(Palette.Buildings);
                Mesh solid = Footprints.Prism(p, y0, h);
                solids.Add(solid, Matrix4x4.identity, wall, 0.1f);
                var col = new GameObject("Building");
                col.transform.SetParent(root, false);
                col.AddComponent<MeshCollider>().sharedMesh = solid;
                if (stone || h - y0 < 6f) continue;
                // photo windows above a plain ground floor
                Palette.FacadeKind kind = Pick(kinds);
                float from = y0 > 0.01f ? y0 : 4.4f;
                Detail.Add(Footprints.Facade(p, from, h - 0.5f, Palette.Layout(kind)), Matrix4x4.identity, Palette.Facade(kind, wall));
                // a cornice along the top
                Detail.Add(Footprints.Facade(p, h - 0.5f, h, Palette.Layout(kind), 0.12f), Matrix4x4.identity, Palette.RoofEdge, 0.1f);
            }
            solids.Flush(root, "Buildings");
        }

        static void Museum(Transform root)
        {
            var solids = new Shapes.MeshBatch();
            void Solid(List<Vector2> p, float h)
            {
                Mesh m = Footprints.Prism(p, 0f, h);
                solids.Add(m, Matrix4x4.identity, Palette.MuseumWhite, 0.15f);
                var col = new GameObject("Museum");
                col.transform.SetParent(root, false);
                col.AddComponent<MeshCollider>().sharedMesh = m;
            }
            Solid(Footprints.Ring(MacbaData.Museum), 17f);
            // the curved white tower at the north-east end of the front rises above the roof
            Solid(Footprints.Ring(MacbaData.MuseumParts[0], 1), 19.5f);
            solids.Flush(root, "Museum");
        }

        /// <summary>The raised forecourt along the museum's front, its long ledge, the big three, and the glass front.</summary>
        static Transform Forecourt(Transform root, City city)
        {
            var f = new GameObject("MACBA forecourt").transform;
            f.SetParent(root, false);
            f.localRotation = Quaternion.Euler(0f, Yaw, 0f);

            // the forecourt: level with the museum's floor, so it stands higher above the square toward the north-east
            float depth = LedgeV - FrontV + 1f, mid = (LedgeV + FrontV - 1f) * 0.5f;
            Shapes.SlopedBox(f, "Forecourt", new Vector3(mid, SouthH, SouthU), new Vector3(mid, NorthH, NorthU), depth, 1.4f, Palette.LightGranite);
            // the long ledge's face and cap: dark stone, the top edge smooth and waxed
            Shapes.SlopedBox(f, "Long ledge", new Vector3(LedgeV - 0.25f, SouthH + 0.004f, SouthU), new Vector3(LedgeV - 0.25f, NorthH + 0.004f, NorthU), 0.5f, 1.4f, Palette.Granite);
            GrindRail.Add(f, new Vector3(LedgeV - 0.08f, SouthH, SouthU + 0.3f), new Vector3(LedgeV - 0.08f, NorthH, NorthU - 0.3f), "Ledge");
            // its north-east end is a ledge too, down to the square beside the tower
            GrindRail.Add(f, new Vector3(LedgeV - 0.3f, NorthH, NorthU - 0.08f), new Vector3(FrontV + 6.2f, NorthH, NorthU - 0.08f), "Ledge");

            // the big three: three tall steps down off the south-west end
            float width = LedgeV - NotchV;
            Stairs(f, new Vector3((LedgeV + NotchV) * 0.5f, SouthH, SouthU), 0f, width, Rise, Run, 0f, Palette.Granite);
            GrindRail.Add(f, new Vector3(LedgeV - 0.08f, SouthH - Rise, SouthU - 0.3f), new Vector3(LedgeV - 0.08f, SouthH - Rise, SouthU - Run + 0.1f), "Ledge");

            // the glass front, with white sun fins across it, between the white ends
            Shapes.Box(f, "Glass front", new Vector3(FrontV - 0.05f, 7.5f, 3.5f), new Vector3(0.1f, 13f, 35f), Palette.Window, 0f, false, 0.85f);
            for (float y = 3.2f; y < 14f; y += 2.2f)
                Detail.Box(f.TransformPoint(new Vector3(FrontV + 0.35f, y, 3.5f)), new Vector3(0.7f, 0.1f, 35f), Yaw, Palette.MuseumWhite, 0.2f);
            for (float u = -14f; u <= 21.1f; u += 5f)
                Detail.Box(f.TransformPoint(new Vector3(FrontV + 0.3f, 7.5f, u)), new Vector3(0.6f, 13f, 0.25f), Yaw, Palette.MuseumWhite, 0.2f);
            return f;
        }

        static void Square(Transform root)
        {
            // the squares' stone paving over the street paving
            for (int i = 0; i < MacbaData.Squares.Length; i++)
            {
                List<Vector2> p = Footprints.Ring(MacbaData.Squares[i]);
                if (p.Count < 3) continue;
                Detail.Add(Footprints.Flat(p, 0.006f), Matrix4x4.identity, Palette.LightGranite, 0.12f);
            }
            // the same stone runs up to the foot of the long ledge (OpenStreetMap leaves that strip out of the square)
            Transform f = root.Find("MACBA forecourt");
            var band = new List<Vector2>();
            foreach (Vector2 c in new[] { new Vector2(LedgeV - 0.2f, SouthU - 4f), new Vector2(10f, SouthU - 4f), new Vector2(10f, NorthU + 3f), new Vector2(LedgeV - 0.2f, NorthU + 3f) })
            {
                Vector3 w = W(f, c.x, 0f, c.y);
                band.Add(new Vector2(w.x, w.z));
            }
            if (Footprints.Area(band) < 0f) band.Reverse();
            Detail.Add(Footprints.Flat(band, 0.005f), Matrix4x4.identity, Palette.LightGranite, 0.12f);
            // tall lamp posts across the square
            foreach (Vector2 uv in new[] { new Vector2(-18f, 12f), new Vector2(0f, 12f), new Vector2(18f, 12f) })
                Props.StreetLamp(root, Detail, W(f, uv.y, 0f, uv.x), -f.right);
        }

        // ------------------------------------------------------------------ goals

        /// <summary>The world box around a box given in the forecourt's frame (v, y, u ranges).</summary>
        static void Box(Transform f, float v0, float v1, float y0, float y1, float u0, float u1, out Vector3 min, out Vector3 max)
        {
            min = Vector3.positiveInfinity;
            max = Vector3.negativeInfinity;
            foreach (float v in new[] { v0, v1 })
                foreach (float y in new[] { y0, y1 })
                    foreach (float u in new[] { u0, u1 })
                    {
                        Vector3 p = W(f, v, y, u);
                        min = Vector3.Min(min, p);
                        max = Vector3.Max(max, p);
                    }
        }

        static void Goals(Transform root, Transform f, City city)
        {
            const string spot = "MACBA · long ledge";
            Box(f, LedgeV - 0.6f, LedgeV + 0.4f, SouthH - 0.2f, NorthH + 1.2f, SouthU, NorthU, out Vector3 a0, out Vector3 a1);
            city.GrindGoal(root, spot, "Grind 6 m of the long granite ledge", null, a0, a1, 6f);
            Box(f, FrontV, LedgeV, SouthH - 0.3f, NorthH + 2.5f, -8f, NorthU, out a0, out a1);
            Box(f, LedgeV + 0.5f, LedgeV + 8f, -0.5f, 0.5f, -8f, NorthU + 4f, out Vector3 b0, out Vector3 b1);
            city.TrickGoal(root, spot, "Kickflip off the long ledge", TrickId.Kickflip, a0, a1, b0, b1, 0.6f);
            Box(f, NotchV, LedgeV, SouthH - 0.3f, SouthH + 2f, NorthU - 30f, NorthU, out a0, out a1);
            city.ManualGoal(root, spot, "Manual 8 m along the forecourt", a0, a1, 8f);

            const string three = "MACBA · big three";
            Box(f, NotchV, LedgeV, SouthH - 0.3f, SouthH + 2f, SouthU, SouthU + 5f, out a0, out a1);
            Box(f, NotchV - 1f, LedgeV + 3f, -0.5f, 0.3f, SouthU - 8f, SouthU - 3f * Run + 0.1f, out b0, out b1);
            city.TrickGoal(root, three, "Ollie the big three", null, a0, a1, b0, b1, 0.5f);
        }
    }
}
