using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The lived-in layer for the maps built from real map data (MACBA and World Streets), like Flick City has: wear down
    /// the streets (oil, cracks, sand in the gutters, worn wheel tracks), cars parked along the curbs, the clutter of a
    /// real street on the pavements (utility cabinets, sign posts, mailboxes, bike racks, bins and bags), and scuffs,
    /// cracks, gum and dirt over the ground round every spot.
    /// Everything is placed by its own random numbers (so the map's layout doesn't change), and only where the map data
    /// and the colliders leave room: no car on a junction, a square or a lawn, nothing inside a building, nothing where
    /// something solid already stands, and nothing within reach of a spot's lines.
    /// </summary>
    public static class StreetLife
    {
        // how thick the flat layers are drawn over the ground (WorldStreets.Place, Macba.Ground and Square)
        const float StreetSkin = 0.012f, SquareSkin = 0.006f;

        /// <summary>A place's map data, in its own frame (T).</summary>
        public sealed class Place
        {
            public Transform T;
            public float HalfX, HalfZ;
            public float[][] Streets, Buildings;
            public float[][] Squares = new float[0][], Green = new float[0][], Water = new float[0][];
            /// <summary>Traffic keeps left (London, Osaka): cars park facing the other way.</summary>
            public bool DriveLeft;
            /// <summary>Where the spots are, in map space: the ground round them gets worn, and no car or clutter goes near.</summary>
            public List<Vector3> Spots = new List<Vector3>();
            public int Seed;
            /// <summary>How far round a spot the ground is worn.</summary>
            public float WearRadius = 28f;
            /// <summary>The odd dumpster parked in the street (Barcelona's big containers), out of every hundred places.</summary>
            public int Dumpsters = 4;
        }

        struct Street
        {
            public List<Vector2> Line;
            public float Width;
        }

        static Place p;
        static System.Random r;
        static readonly List<Street> streets = new List<Street>();
        static readonly List<List<Vector2>> squares = new List<List<Vector2>>(), green = new List<List<Vector2>>(),
            water = new List<List<Vector2>>(), buildings = new List<List<Vector2>>();
        static readonly List<Vector2> spots = new List<Vector2>();

        public static void Build(Place place)
        {
            p = place;
            r = new System.Random(place.Seed);
            streets.Clear();
            foreach (float[] s in place.Streets)
            {
                var line = Footprints.Ring(s, 1);
                if (line.Count >= 2) streets.Add(new Street { Line = line, Width = s[0] });
            }
            Rings(place.Squares, squares, 0);
            Rings(place.Green, green, 0);
            Rings(place.Water, water, 0);
            Rings(place.Buildings, buildings, 3);
            spots.Clear();
            foreach (Vector3 s in place.Spots)
            {
                Vector3 l = place.T.InverseTransformPoint(s);
                spots.Add(new Vector2(l.x, l.z));
            }

            Physics.SyncTransforms();
            var wear = new Grime.Batch();
            var d = new Shapes.MeshBatch();
            RoadWear(wear);
            ParkedCars(d, wear);
            Pavements(d, wear);
            // round each spot, from a little under where it starts (it may be up on a plinth or down in an undercroft)
            foreach (Vector3 s in place.Spots)
            {
                Vector3 l = place.T.InverseTransformPoint(s);
                // looking down from head height over the spot, so an undercroft's floor gets it, not the roof over it
                CityBuilder.WearOnGround(wear, p.T, r, new Vector3(l.x - p.WearRadius, l.y - 1.5f, l.z - p.WearRadius),
                    new Vector3(l.x + p.WearRadius, l.y - 1.5f, l.z + p.WearRadius), 4f, 45, 10, 26, 20, CityBuilder.Skateable, SkinAt, AsphaltAt);
            }
            d.Flush(p.T, "Street life");
            wear.Flush(p.T, "Wear");
            p = null;
        }

        static void Rings(float[][] src, List<List<Vector2>> into, int start)
        {
            into.Clear();
            foreach (float[] a in src)
            {
                List<Vector2> ring = Footprints.Ring(a, start);
                if (ring.Count >= 3) into.Add(ring);
            }
        }

        // ------------------------------------------------------------------ the streets

        // Down every street: oil where cars stand and drip, cracks, sand and dust in the gutters, the odd patch, and
        // the tyres' paler tracks down each lane.
        static void RoadWear(Grime.Batch w)
        {
            foreach (Street st in streets)
            {
                float half = st.Width * 0.5f;
                bool lanes = st.Width >= 6f;
                Walk(st, 2.5f, 6f, (pos, dir, along) =>
                {
                    Vector2 n = new Vector2(-dir.y, dir.x);
                    float yaw = Yaw(dir);
                    bool junction = NearOther(st, pos, 1.5f);
                    void Card(float across, float yawAdd, float sx, float sz, Grime.Kind kind, float strength)
                    {
                        Vector2 c = pos + n * across;
                        if (!Inside(c, 1.5f) || Covered(c) || InAny(c, green) || InAny(c, water)) return;
                        w.Add(new Vector3(c.x, StreetSkin, c.y), yaw + yawAdd, sx, sz, kind, strength);
                    }
                    if (lanes && !junction && r.NextDouble() < 0.4)
                        Card((r.NextDouble() < 0.5 ? -1f : 1f) * st.Width * 0.25f + R(-0.4f, 0.4f), R(-15f, 15f), R(0.6f, 1.1f), R(0.9f, 2.2f),
                            Pick(Grime.Oils), R(0.5f, 0.9f));
                    if (r.NextDouble() < 0.3)
                    {
                        float size = Mathf.Min(R(1.6f, 3.2f), st.Width);
                        Card(R(-half + size * 0.4f, half - size * 0.4f), R(0f, 360f), size, size, Pick(Grime.Cracks), R(0.5f, 0.85f));
                    }
                    if (r.NextDouble() < 0.5)
                        Card((r.NextDouble() < 0.5 ? -1f : 1f) * (half - 0.45f), 0f, R(0.7f, 1.1f), R(3f, 6f), Grime.Kind.Sand, R(0.25f, 0.5f));
                    if (r.NextDouble() < 0.2)
                    {
                        float size = Mathf.Min(R(3f, 6f), st.Width + 1f);
                        Card(R(-half * 0.6f, half * 0.6f), R(0f, 360f), size, size, Grime.Kind.Dust, R(0.5f, 0.85f));
                    }
                    if (!junction && r.NextDouble() < 0.04)
                        Card(R(-half * 0.5f, half * 0.5f), r.NextDouble() < 0.5 ? 0f : 90f, R(1.6f, 2.8f), R(1.6f, 3.2f), Grime.Kind.Patch, R(0.6f, 0.9f));
                });
                if (!lanes) continue;
                Walk(st, 7f, 11f, (pos, dir, along) =>
                {
                    Vector2 n = new Vector2(-dir.y, dir.x);
                    for (int lane = -1; lane <= 1; lane += 2)
                        for (int wheel = -1; wheel <= 1; wheel += 2)
                        {
                            if (r.NextDouble() > 0.7) continue;
                            Vector2 c = pos + n * (lane * st.Width * 0.25f + wheel * 0.85f + R(-0.1f, 0.1f));
                            if (!Inside(c, 3f) || Covered(c)) continue;
                            w.Add(new Vector3(c.x, StreetSkin, c.y), Yaw(dir) + R(-1f, 1f), R(0.7f, 0.9f), R(6f, 10f), Grime.Kind.WornTrack, R(0.4f, 0.65f));
                        }
                });
            }
        }

        // Cars along the curbs of the wider streets (one side from 6.4 m, both from 12 m), nose to tail with gaps,
        // and now and then a dumpster in the parking lane.
        static void ParkedCars(Shapes.MeshBatch d, Grime.Batch w)
        {
            foreach (Street st in streets)
            {
                if (st.Width < 6.4f) continue;
                int first = st.Width >= 12f ? -1 : (r.NextDouble() < 0.5 ? -1 : 1), last = st.Width >= 12f ? 1 : first;
                for (int side = first; side <= last; side += 2)
                    for (int i = 0; i + 1 < st.Line.Count; i++)
                    {
                        Vector2 a = st.Line[i], b = st.Line[i + 1];
                        float len = (b - a).magnitude;
                        if (len < 10f) continue;
                        Vector2 dir = (b - a) / len, n = new Vector2(-dir.y, dir.x);
                        for (float t = R(3f, 6f); ; )
                        {
                            if (r.NextDouble() < 0.4) { t += R(4f, 14f); if (t > len - 4f) break; continue; }
                            bool dumpster = r.Next(100) < p.Dumpsters;
                            double k = r.NextDouble();
                            Props.CarKind kind = k < 0.45 ? Props.CarKind.Sedan : k < 0.72 ? Props.CarKind.Hatch : k < 0.93 ? Props.CarKind.Suv : Props.CarKind.Van;
                            Vector2 size = dumpster ? new Vector2(1.6f, 2.1f) : Props.CarSize(kind);
                            if (t + size.y > len - 3f) break;
                            Vector2 c = a + dir * (t + size.y * 0.5f) + n * side * (st.Width * 0.5f - size.x * 0.5f - 0.2f);
                            float yaw = Yaw(dir) + ((side < 0) != p.DriveLeft ? 0f : 180f);
                            Color paint = Palette.Cars[r.Next(Palette.Cars.Length)];
                            t += size.y + R(0.9f, 2.6f);
                            if (!Room(c, yaw, size, st)) continue;
                            var pos = new Vector3(c.x, StreetSkin, c.y);
                            if (dumpster)
                                Clutter.Dumpster(p.T, d, pos, Quaternion.LookRotation(new Vector3(n.x * side, 0f, n.y * side)),
                                    r.NextDouble() < 0.6 ? Clutter.DumpsterGreen : Clutter.DumpsterBlue, 2.0f);
                            else
                            {
                                Props.Car(p.T, d, pos, yaw, paint, kind);
                                w.Add(pos, yaw, size.x + 0.3f, size.y + 0.4f, Grime.Kind.CarShadow, 0.9f);
                            }
                            Physics.SyncTransforms();
                        }
                    }
            }
        }

        // Is there room for a car (size: width, length) at c, turned to yaw, at the side of street st?
        static bool Room(Vector2 c, float yaw, Vector2 size, Street st)
        {
            if (!Inside(c, size.y * 0.5f + 2f) || Near(c, 16f)) return false;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            for (int k = 0; k < 5; k++)
            {
                Vector3 o = k == 0 ? Vector3.zero : q * new Vector3(k % 2 == 0 ? -size.x * 0.5f : size.x * 0.5f, 0f, k < 3 ? -size.y * 0.5f : size.y * 0.5f);
                Vector2 e = c + new Vector2(o.x, o.z);
                // on this street, clear of the others' crossings, off the squares, lawns and water
                if (Dist(e, st.Line) > st.Width * 0.5f + 0.05f || NearOther(st, e, 4f)) return false;
                if (InAny(e, squares) || InAny(e, green) || InAny(e, water) || InAny(e, buildings) || Covered(e)) return false;
            }
            Vector3 world = p.T.TransformPoint(new Vector3(c.x, StreetSkin + 0.95f, c.y));
            return !Physics.CheckBox(world, new Vector3(size.x * 0.5f + 0.3f, 0.75f, size.y * 0.5f + 0.5f), p.T.rotation * q, ~0, QueryTriggerInteraction.Ignore);
        }

        // ------------------------------------------------------------------ the pavements

        // Along both sides of every street, on the pavement just off the curb: now and then a utility cabinet, a sign
        // post, a mailbox, a bike rack, bins or bags; and all along, gum, cracks, the odd stain and dirt.
        static void Pavements(Shapes.MeshBatch d, Grime.Batch w)
        {
            foreach (Street st in streets)
            {
                if (st.Width < 4f) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    Walk(st, 22f, 45f, (pos, dir, along) =>
                    {
                        Vector2 n = new Vector2(-dir.y, dir.x) * side;
                        Vector2 c = pos + n * (st.Width * 0.5f + R(0.9f, 1.5f));
                        if (!Pavement(c, 0.9f) || Near(c, 12f)) return;
                        // the thing's front (-z) to the street
                        Quaternion q = Quaternion.LookRotation(new Vector3(n.x, 0f, n.y));
                        var at = new Vector3(c.x, 0f, c.y);
                        Vector3 world = p.T.TransformPoint(at + Vector3.up * 0.9f);
                        if (Physics.CheckBox(world, new Vector3(1.2f, 0.7f, 1.2f), p.T.rotation * q, ~0, QueryTriggerInteraction.Ignore)) return;
                        double k = r.NextDouble();
                        if (k < 0.2) Clutter.UtilityBox(p.T, d, at, q);
                        else if (k < 0.38) Clutter.SignPost(p.T, d, at, q * Quaternion.Euler(0f, r.NextDouble() < 0.5 ? 90f : -90f, 0f));
                        else if (k < 0.5) Clutter.Mailbox(p.T, d, at, q);
                        else if (k < 0.64) Clutter.BikeRack(p.T, d, at, q, 2 + r.Next(3));
                        else if (k < 0.8)
                        {
                            int bins = 1 + r.Next(2);
                            for (int i = 0; i < bins; i++)
                                Clutter.WheelieBin(p.T, d, at + q * new Vector3(i * 0.66f - (bins - 1) * 0.33f, 0f, 0f), q * Quaternion.Euler(0f, R(-6f, 6f), 0f),
                                    Clutter.BinLids[r.Next(Clutter.BinLids.Length)]);
                        }
                        else
                        {
                            Clutter.TrashBags(d, at, r, 2 + r.Next(4));
                            if (r.NextDouble() < 0.4) Clutter.Cardboard(d, at + q * new Vector3(1.1f, 0f, 0f), q, r);
                        }
                        Physics.SyncTransforms();
                    });
                    Walk(st, 3f, 7f, (pos, dir, along) =>
                    {
                        Vector2 n = new Vector2(-dir.y, dir.x) * side;
                        Vector2 c = pos + n * (st.Width * 0.5f + R(0.5f, 4f));
                        float size = R(1.2f, 2.4f);
                        if (!Pavement(c, size * 0.5f)) return;
                        double k = r.NextDouble();
                        Grime.Kind kind = k < 0.3 ? Pick(Grime.Cracks) : k < 0.62 ? Grime.Kind.Gum : k < 0.75 ? Grime.Kind.Puddle
                            : k < 0.85 ? Grime.Kind.OilFaint : Grime.Kind.Dirt;
                        w.Add(new Vector3(c.x, 0f, c.y), R(0f, 360f), size, size, kind, R(0.5f, 0.85f));
                    });
                }
            }
        }

        // Is c open pavement (the bare ground: off every street, square, lawn and water, outside the buildings, with
        // nothing raised over it), with room round it?
        static bool Pavement(Vector2 c, float room)
        {
            if (!Inside(c, 2f) || Covered(c)) return false;
            foreach (Street o in streets)
                if (Dist(c, o.Line) < o.Width * 0.5f + room) return false;
            for (int k = 0; k < 4; k++)
            {
                Vector2 e = c + new Vector2(k % 2 == 0 ? -room : room, k < 2 ? -room : room);
                if (InAny(e, squares) || InAny(e, green) || InAny(e, water) || InAny(e, buildings)) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ helpers


        // For WearOnGround: the painted layer's thickness at a world point, or -1 on grass and water.
        static float SkinAt(Vector3 world)
        {
            Vector3 l = p.T.InverseTransformPoint(world);
            if (l.y > 0.05f) return 0f;   // the top of something built: no layer drawn over it
            var c = new Vector2(l.x, l.z);
            if (InAny(c, green) || InAny(c, water)) return -1f;
            foreach (Street st in streets)
                if (Dist(c, st.Line) < st.Width * 0.5f) return StreetSkin;
            return InAny(c, squares) ? SquareSkin : 0f;
        }

        static bool AsphaltAt(Vector3 world)
        {
            Vector3 l = p.T.InverseTransformPoint(world);
            if (l.y > 0.05f) return false;
            var c = new Vector2(l.x, l.z);
            foreach (Street st in streets)
                if (Dist(c, st.Line) < st.Width * 0.5f) return true;
            return false;
        }

        // Something solid over the ground at c (a raised plaza, a deck, steps): looking down from 8 m, the first thing hit.
        static bool Covered(Vector2 c)
        {
            Vector3 from = p.T.TransformPoint(new Vector3(c.x, 8f, c.y));
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, 9f, ~0, QueryTriggerInteraction.Ignore)
                && p.T.InverseTransformPoint(hit.point).y > 0.05f;
        }

        // Calls at(position, direction, distance along) every few metres (from..to apart) down a street's centre line.
        static void Walk(Street st, float from, float to, System.Action<Vector2, Vector2, float> at)
        {
            float along = 0f, next = R(0f, from);
            for (int i = 0; i + 1 < st.Line.Count; i++)
            {
                Vector2 a = st.Line[i], b = st.Line[i + 1];
                float len = (b - a).magnitude;
                if (len < 0.01f) continue;
                Vector2 dir = (b - a) / len;
                while (next < along + len)
                {
                    at(a + dir * (next - along), dir, next);
                    next += R(from, to);
                }
                along += len;
            }
        }

        // Near another street's centre line (within its half width and the margin)?
        static bool NearOther(Street st, Vector2 c, float margin)
        {
            foreach (Street o in streets)
                if (o.Line != st.Line && Dist(c, o.Line) < o.Width * 0.5f + margin) return true;
            return false;
        }

        static bool Near(Vector2 c, float d)
        {
            foreach (Vector2 s in spots)
                if ((s - c).sqrMagnitude < d * d) return true;
            return false;
        }

        static bool Inside(Vector2 c, float margin) => Mathf.Abs(c.x) < p.HalfX - margin && Mathf.Abs(c.y) < p.HalfZ - margin;

        static bool InAny(Vector2 c, List<List<Vector2>> polys)
        {
            foreach (List<Vector2> poly in polys)
                if (Footprints.Inside(c, poly)) return true;
            return false;
        }

        static float Dist(Vector2 c, List<Vector2> line)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector2 a = line[i], ab = line[i + 1] - a;
                float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(c - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, (a + ab * t - c).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        static float Yaw(Vector2 dir) => Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        static float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        static T Pick<T>(T[] items) => items[r.Next(items.Length)];
    }
}
