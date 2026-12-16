using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// More to skate at every spot: after a map is built, two or three of the park editor's pieces (ParkKit) go on
    /// clear, flat ground round each spot (not in the streets). Street maps get street things (ledges, benches, rails, manual pads, a
    /// kicker, a funbox); World Parks gets ramps. A piece only goes where:
    /// - the ground under it and 4 m before and after it (its run-in and roll-away) is flat and at the spot's level;
    /// - nothing solid is within a metre of it, or in its run-in and roll-away;
    /// - it's behind or beside the start, not in the first 12 m ahead of any spot (where the spot itself is), not in
    ///   a spot goal's boxes and not on the challenges' and lessons' stretch (City.Battle).
    /// Each piece is turned so that riding away from the start goes along it (up a ramp, along a ledge). The choice is
    /// seeded by the map and the spot's name, so it's the same every time the map is built.
    /// </summary>
    public static class SpotExtras
    {
        static readonly PieceKind[] StreetKit =
        {
            PieceKind.Ledge, PieceKind.Bench, PieceKind.FlatRail, PieceKind.ManualPad, PieceKind.Kicker,
            PieceKind.TallLedge, PieceKind.LongRail, PieceKind.Funbox,
        };

        static readonly PieceKind[] Park =
        {
            PieceKind.QuarterPipe, PieceKind.Kicker, PieceKind.Funbox, PieceKind.Bank, PieceKind.FlatRail,
            PieceKind.ManualPad, PieceKind.Ledge, PieceKind.Spine,
        };

        const int PerSpot = 3;
        const float RunIn = 4f, Clear = 1f;

        static readonly Dictionary<PieceKind, Bounds> sizes = new Dictionary<PieceKind, Bounds>();
        static Collider road;   // ground no piece stands on (null: none)

        // the streets the real maps draw on their paving (MACBA, World Streets): x, z of each end and half the width
        static readonly List<Vector4> streets = new List<Vector4>();
        static readonly List<float> streetHalf = new List<float>();

        /// <summary>A map about to be built: forget the last one's streets.</summary>
        public static void ClearStreets()
        {
            streets.Clear();
            streetHalf.Clear();
        }

        /// <summary>A street drawn on the ground (a line in the map's own space, m), so no piece goes on it.</summary>
        public static void Street(List<Vector2> line, float width, Matrix4x4 m)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector3 a = m.MultiplyPoint3x4(new Vector3(line[i].x, 0f, line[i].y)), b = m.MultiplyPoint3x4(new Vector3(line[i + 1].x, 0f, line[i + 1].y));
                streets.Add(new Vector4(a.x, a.z, b.x, b.z));
                streetHalf.Add(width * 0.5f + 0.5f);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => sizes.Clear();

        /// <summary>The pieces added to the last map built, for the map checks.</summary>
        public static int LastCount { get; private set; }

        /// <summary>What went where on the last map built ("spot: piece on ground"), for the map checks.</summary>
        public static readonly List<string> LastLog = new List<string>();

        public static void Add(City city, int map)
        {
            LastCount = 0;
            LastLog.Clear();
            if (city == null || city.Root == null) return;
            var root = new GameObject("Spot extras").transform;
            root.SetParent(city.Root, false);
            Physics.SyncTransforms();

            // where nothing may go: the goals' boxes, the first stretch ahead of every spot, the challenges' stretch
            var keepOut = new List<Bounds>();
            foreach (Goal g in city.Goals)
            {
                keepOut.Add(Grown(g.A, 1.5f));
                if (g.HasB) keepOut.Add(Grown(g.B, 1.5f));
            }
            foreach (City.Spot s in city.Spots) keepOut.Add(Ahead(s.Position, s.Yaw, 12f, 2.5f));
            keepOut.Add(Ahead(city.Battle.Position, city.Battle.Yaw, 48f, 7f));

            // Flick City's and World Spots' ground is also their roads (the streets at -120 + 60k each way): pieces go on
            // the blocks (pavements, plazas, yards, lots), not in the street
            Transform ground = map <= 1 ? city.Root.Find("Ground") : null;
            road = ground != null ? ground.GetComponent<Collider>() : null;

            PieceKind[] kinds = map == 3 ? Park : StreetKit;
            var done = new HashSet<string>();
            foreach (City.Spot s in city.Spots)
            {
                if (!done.Add(s.Name)) continue;
                var rng = new System.Random(Seed(map + ":" + s.Name));
                int start = rng.Next(kinds.Length);
                int placed = 0;
                for (int k = 0; k < kinds.Length && placed < PerSpot; k++)
                {
                    PieceKind kind = kinds[(start + k * 3) % kinds.Length];   // a spread of kinds, not three in a row
                    if (Place(root, kind, s, city.Spots, keepOut, rng)) placed++;
                }
                LastCount += placed;
            }
            ClearStreets();
        }

        static bool Place(Transform root, PieceKind kind, City.Spot s, List<City.Spot> spots, List<Bounds> keepOut, System.Random rng)
        {
            Bounds size = Size(root, kind);
            // the rings round the start, in a shuffled order: behind and to the sides, never straight ahead
            var tries = new List<(float r, float a)>();
            foreach (float r in new[] { 6.5f, 9f, 12f, 15f, 18f, 21.5f, 25f })
                for (float a = 40f; a <= 320f; a += 20f) tries.Add((r, a));
            for (int i = tries.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (tries[i], tries[j]) = (tries[j], tries[i]);
            }
            foreach ((float r, float a) in tries)
            {
                float bearing = s.Yaw + a;
                Vector3 at = s.Position + Quaternion.Euler(0f, bearing, 0f) * Vector3.forward * r;
                // ridden away from the start, a little off straight
                float yaw = bearing + (float)(rng.NextDouble() * 30.0 - 15.0);
                if (Blocked(at, yaw, size, spots, keepOut)) continue;   // (cheap: before the ground's looked at)
                if (!Fits(at, yaw, size, s.Position.y, out float ground)) continue;
                Vector3 c = new Vector3(at.x, ground, at.z);
                ParkPiece p = ParkKit.Build(root, kind);
                Physics.Raycast(c + Vector3.up, Vector3.down, out RaycastHit under, 2f, ~0, QueryTriggerInteraction.Ignore);
                LastLog.Add(s.Name + ": " + p.name + " at " + c.ToString("F1") + " on " + (under.collider != null ? Path(under.collider.transform) : "?"));
                p.transform.SetPositionAndRotation(c, Quaternion.Euler(0f, yaw, 0f));
                p.SyncRails();
                Physics.SyncTransforms();
                return true;
            }
            return false;
        }

        // flat ground at the spot's level under the piece and its run-in and roll-away, and nothing solid near
        static bool Fits(Vector3 at, float yaw, Bounds size, float level, out float ground)
        {
            ground = 0f;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = new Vector3(at.x, level, at.z);
            if (!Down(c, level, out float y0, out bool flat, out Collider on) || !flat || InStreet(c, on) || Mathf.Abs(y0 - level) > 1.2f) return false;
            float hx = size.extents.x + 0.3f, hz = size.extents.z + 0.3f;
            // nothing solid round it, nor along its line (one query, so it goes first)
            Vector3 half = new Vector3(hx + Clear, Mathf.Max(1.2f, size.size.y * 0.5f + 0.8f), hz + RunIn);
            Vector3 mid = new Vector3(c.x, y0 + 0.16f + half.y, c.z) + q * new Vector3(0f, 0f, size.center.z);
            if (Physics.CheckBox(mid, half, q, ~0, QueryTriggerInteraction.Ignore)) return false;
            // open sky above (not under a roof or a bridge)
            if (Physics.Raycast(new Vector3(c.x, y0 + 0.3f, c.z), Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore)) return false;
            // under the piece: level to within 4 cm
            for (int ix = -1; ix <= 1; ix++)
                for (int iz = -1; iz <= 1; iz++)
                {
                    Vector3 p = c + q * new Vector3(ix * hx, 0f, iz * hz + size.center.z);
                    if (!Down(p, level, out float y, out bool f, out Collider under) || !f || InStreet(p, under) || Mathf.Abs(y - y0) > 0.04f) return false;
                }
            // the run-in and roll-away: rideable (no step over 12 cm)
            foreach (float z in new[] { -hz - RunIn, -hz - RunIn * 0.5f, hz + RunIn * 0.5f, hz + RunIn })
                foreach (float x in new[] { -hx, 0f, hx })
                {
                    Vector3 p = c + q * new Vector3(x, 0f, z + size.center.z);
                    if (!Down(p, level, out float y, out _, out _) || Mathf.Abs(y - y0) > 0.12f) return false;
                }
            ground = y0;
            return true;
        }

        static bool InStreet(Vector3 p, Collider on)
        {
            var q = new Vector2(p.x, p.z);
            for (int i = 0; i < streets.Count; i++)
            {
                Vector2 a = new Vector2(streets[i].x, streets[i].y), b = new Vector2(streets[i].z, streets[i].w), ab = b - a;
                float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0f;
                if ((a + ab * t - q).sqrMagnitude < streetHalf[i] * streetHalf[i]) return true;
            }
            if (road == null || on != road) return false;
            bool Near(float v)
            {
                float m = Mathf.Repeat(v + 120f, CityBuilder.Pitch);
                return Mathf.Min(m, CityBuilder.Pitch - m) < 6.5f;
            }
            return Near(p.x) || Near(p.z);
        }

        static bool Down(Vector3 p, float level, out float y, out bool flat, out Collider on)
        {
            y = 0f;
            flat = false;
            on = null;
            if (!Physics.Raycast(new Vector3(p.x, level + 2.5f, p.z), Vector3.down, out RaycastHit h, 6f, ~0, QueryTriggerInteraction.Ignore))
                return false;
            y = h.point.y;
            on = h.collider;
            flat = h.normal.y > 0.996f;
            return true;
        }

        // too close to a start (in someone's way) or in a goal's or the challenges' area
        static bool Blocked(Vector3 c, float yaw, Bounds size, List<City.Spot> spots, List<Bounds> keepOut)
        {
            foreach (City.Spot o in spots)
            {
                Vector3 d = o.Position - c;
                d.y = 0f;
                if (d.magnitude < size.extents.magnitude + 4f) return true;
            }
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            var box = new Bounds(c + Vector3.up * 1.5f, Vector3.zero);
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                    box.Encapsulate(c + q * new Vector3(ix * (size.extents.x + 0.5f), 0f, size.center.z + iz * (size.extents.z + 1.5f)));
            box.Encapsulate(box.center + Vector3.up * 2f);
            foreach (Bounds b in keepOut) if (b.Intersects(box)) return true;
            return false;
        }

        // the first stretch ahead of a start, as a box round it
        static Bounds Ahead(Vector3 at, float yaw, float length, float halfWidth)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            var b = new Bounds(at, Vector3.zero);
            foreach (Vector3 corner in new[]
            {
                new Vector3(-halfWidth, -2f, -2f), new Vector3(halfWidth, -2f, -2f),
                new Vector3(-halfWidth, 4f, length), new Vector3(halfWidth, 4f, length),
            })
                b.Encapsulate(at + q * corner);
            return b;
        }

        static Bounds Grown(Bounds b, float by)
        {
            b.Expand(by * 2f);
            return b;
        }

        // a piece's size on its own (built once and measured)
        static Bounds Size(Transform root, PieceKind kind)
        {
            if (sizes.TryGetValue(kind, out Bounds b)) return b;
            ParkPiece p = ParkKit.Build(root, kind);
            b = new Bounds(Vector3.zero, Vector3.one);
            bool first = true;
            foreach (Renderer r in p.GetComponentsInChildren<Renderer>())
            {
                if (first) b = r.bounds;
                else b.Encapsulate(r.bounds);
                first = false;
            }
            b.center -= root.position;
            p.gameObject.SetActive(false);
            if (Application.isPlaying) Object.Destroy(p.gameObject);
            else Object.DestroyImmediate(p.gameObject);
            sizes[kind] = b;
            return b;
        }

        static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;

        // a steady hash (string.GetHashCode can change between runs)
        static int Seed(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char c in s) h = h * 31 + c;
                return h;
            }
        }
    }
}
