using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The things that make a street look like a real one: lamp posts with arms over the road, traffic signals at
    /// the junctions, hydrants, bins, parking meters, bollards, newspaper boxes, bus shelters, manhole covers and
    /// drains, and parked cars with real car shapes. Their details go into a <see cref="Shapes.MeshBatch"/> (one
    /// mesh per material per block); only what you can ride into gets a collider.
    /// All positions are in b's space; "out" is the direction from the pavement toward the road.
    /// </summary>
    public static class Props
    {
        // ------------------------------------------------------------------ lights

        /// <summary>A street lamp: a tapered post, an arm reaching out over the road and a flat head.</summary>
        public static void StreetLamp(Transform b, Shapes.MeshBatch d, Vector3 pos, Vector3 outDir)
        {
            outDir.y = 0f;
            outDir = outDir.sqrMagnitude > 1e-4f ? outDir.normalized : Vector3.forward;
            float h = 7.2f;
            Solid(b, "Lamp post", pos, h, 0.11f);
            d.Cyl(pos, pos + Vector3.up * 0.6f, 0.3f, Palette.DarkMetal, 0.35f);            // base
            d.Cyl(pos + Vector3.up * 0.6f, pos + Vector3.up * (h - 0.4f), 0.16f, Palette.DarkMetal, 0.35f);
            d.Cyl(pos + Vector3.up * (h - 0.6f), pos + Vector3.up * h, 0.12f, Palette.DarkMetal, 0.35f);
            Vector3 elbow = pos + Vector3.up * h, end = elbow + outDir * 1.9f + Vector3.up * 0.25f;
            d.Cyl(elbow - outDir * 0.05f, end, 0.09f, Palette.DarkMetal, 0.35f);
            Quaternion q = Quaternion.LookRotation(outDir) * Quaternion.Euler(-6f, 0f, 0f);
            d.Box(end + outDir * 0.35f, new Vector3(0.38f, 0.14f, 0.8f), q, Palette.DarkMetal, 0.35f);
            d.Box(end + outDir * 0.35f - Vector3.up * 0.075f, new Vector3(0.3f, 0.02f, 0.64f), q, Palette.Lamp, 0.6f);
        }

        /// <summary>
        /// A traffic signal on a junction corner: a post, signal heads facing both roads, a mast arm with another head
        /// over the road ahead, a street-name sign and a push-button box. <paramref name="outA"/> and <paramref name="outB"/>
        /// point toward the two roads that meet there.
        /// </summary>
        public static void TrafficSignal(Transform b, Shapes.MeshBatch d, Vector3 pos, Vector3 outA, Vector3 outB, string street)
        {
            float h = 5.6f;
            Solid(b, "Signal post", pos, h, 0.1f);
            d.Cyl(pos, pos + Vector3.up * h, 0.18f, Palette.DarkMetal, 0.35f);
            // the mast arm over road A, with a head hanging off its end facing the traffic coming along road A
            // drivers on road A come toward the junction heading +outB, so its heads face -outB (and the other way round)
            Vector3 top = pos + Vector3.up * (h - 0.3f);
            Vector3 armEnd = top + outA * 4.2f;
            d.Cyl(top, armEnd, 0.12f, Palette.DarkMetal, 0.35f);
            SignalHead(d, armEnd - Vector3.up * 0.55f, -outB);
            // heads on the post for both roads
            SignalHead(d, pos + Vector3.up * 3.1f + outA * 0.25f, -outB);
            SignalHead(d, pos + Vector3.up * 3.1f + outB * 0.25f, -outA);
            // a pedestrian button box and a green street-name sign
            d.Box(pos + Vector3.up * 1.1f - (outA + outB).normalized * 0.12f, new Vector3(0.12f, 0.18f, 0.1f),
                Quaternion.LookRotation(-(outA + outB).normalized), Palette.TrafficYellow, 0.4f);
            Vector3 sign = pos + Vector3.up * (h + 0.25f);
            d.Box(sign, new Vector3(1.4f, 0.24f, 0.03f), Quaternion.LookRotation(outB), Palette.SignGreen, 0.5f);
            d.Box(sign + Vector3.up * 0.3f, new Vector3(1.4f, 0.24f, 0.03f), Quaternion.LookRotation(outA), Palette.SignGreen, 0.5f);
            // white lettering suggested by a thin strip (the name itself would be unreadable from the board)
            d.Box(sign + outB * 0.02f, new Vector3(street.Length * 0.07f, 0.06f, 0.01f), Quaternion.LookRotation(outB), Palette.SignWhite, 0.3f);
            d.Box(sign + Vector3.up * 0.3f + outA * 0.02f, new Vector3(0.9f, 0.06f, 0.01f), Quaternion.LookRotation(outA), Palette.SignWhite, 0.3f);
        }

        // A yellow three-light head facing `facing` (the way the drivers who read it are looking from).
        static void SignalHead(Shapes.MeshBatch d, Vector3 c, Vector3 facing)
        {
            Quaternion q = Quaternion.LookRotation(facing);
            d.Box(c, new Vector3(0.34f, 1.0f, 0.26f), q, Palette.TrafficYellow, 0.35f);
            d.Box(c - facing * 0.01f, new Vector3(0.42f, 1.1f, 0.04f), q, Palette.Frame, 0.2f);   // back plate
            for (int i = -1; i <= 1; i++)
            {
                Color lamp = i == 1 ? new Color(0.35f, 0.04f, 0.03f) : i == 0 ? new Color(0.35f, 0.25f, 0.03f) : new Color(0.15f, 0.85f, 0.45f);
                d.Box(c + Vector3.up * (i * 0.3f) + facing * 0.135f, new Vector3(0.2f, 0.2f, 0.02f), q, lamp, 0.8f);
                d.Box(c + Vector3.up * (i * 0.3f + 0.12f) + facing * 0.2f, new Vector3(0.26f, 0.03f, 0.14f), q, Palette.TrafficYellow, 0.3f);   // visor
            }
        }

        // ------------------------------------------------------------------ street furniture

        public static void Hydrant(Transform b, Shapes.MeshBatch d, Vector3 pos)
        {
            Solid(b, "Hydrant", pos, 0.75f, 0.14f);
            d.Cyl(pos, pos + Vector3.up * 0.08f, 0.32f, Palette.HydrantRed, 0.35f);
            d.Cyl(pos, pos + Vector3.up * 0.62f, 0.24f, Palette.HydrantRed, 0.35f);
            d.Cyl(pos + Vector3.up * 0.58f, pos + Vector3.up * 0.72f, 0.28f, Palette.HydrantRed, 0.35f);
            d.Add(Shapes.Sphere, Matrix4x4.TRS(pos + Vector3.up * 0.72f, Quaternion.identity, new Vector3(0.24f, 0.16f, 0.24f)), Palette.HydrantRed, 0.35f);
            d.Cyl(pos + new Vector3(-0.22f, 0.45f, 0f), pos + new Vector3(0.22f, 0.45f, 0f), 0.1f, Palette.HydrantRed, 0.35f);
            d.Cyl(pos + new Vector3(0f, 0.45f, 0f), pos + new Vector3(0f, 0.45f, -0.2f), 0.13f, Palette.HydrantRed, 0.35f);
            d.Cyl(pos + new Vector3(0f, 0.74f, 0f), pos + new Vector3(0f, 0.84f, 0f), 0.05f, Palette.Chrome, 0.6f, 0.7f);
        }

        public static void Bin(Transform b, Shapes.MeshBatch d, Vector3 pos)
        {
            Solid(b, "Bin", pos, 0.95f, 0.28f);
            d.Cyl(pos, pos + Vector3.up * 0.9f, 0.56f, Palette.BinGreen, 0.3f);
            d.Cyl(pos + Vector3.up * 0.88f, pos + Vector3.up * 0.98f, 0.6f, Palette.DarkMetal, 0.35f);
            d.Cyl(pos + Vector3.up * 0.97f, pos + Vector3.up * 1.0f, 0.36f, Palette.Rubber, 0.1f);   // the opening
        }

        public static void ParkingMeter(Transform b, Shapes.MeshBatch d, Vector3 pos, Vector3 outDir)
        {
            Solid(b, "Parking meter", pos, 1.3f, 0.05f);
            d.Cyl(pos, pos + Vector3.up * 1.05f, 0.06f, Palette.DarkMetal, 0.4f);
            Quaternion q = Quaternion.LookRotation(outDir);
            d.Box(pos + Vector3.up * 1.22f, new Vector3(0.2f, 0.34f, 0.14f), q, new Color(0.3f, 0.32f, 0.35f), 0.4f);
            d.Box(pos + Vector3.up * 1.27f + outDir * 0.072f, new Vector3(0.12f, 0.08f, 0.01f), q, Palette.Glass, 0.9f);
        }

        public static void Bollard(Transform b, Shapes.MeshBatch d, Vector3 pos)
        {
            Solid(b, "Bollard", pos, 0.95f, 0.07f);
            d.Cyl(pos, pos + Vector3.up * 0.9f, 0.14f, Palette.DarkMetal, 0.35f);
            d.Add(Shapes.Sphere, Matrix4x4.TRS(pos + Vector3.up * 0.9f, Quaternion.identity, Vector3.one * 0.14f), Palette.DarkMetal, 0.35f);
            d.Cyl(pos + Vector3.up * 0.72f, pos + Vector3.up * 0.78f, 0.15f, Palette.SignWhite, 0.3f);
        }

        public static void NewsBox(Transform b, Shapes.MeshBatch d, Vector3 pos, Vector3 outDir, Color c)
        {
            Quaternion q = Quaternion.LookRotation(outDir);
            SolidBox(b, "News box", pos + Vector3.up * 0.55f, new Vector3(0.45f, 1.1f, 0.4f), q);
            d.Box(pos + Vector3.up * 0.55f, new Vector3(0.45f, 1.1f, 0.4f), q, c, 0.35f);
            d.Box(pos + Vector3.up * 0.82f + outDir * 0.205f, new Vector3(0.34f, 0.3f, 0.01f), q, Palette.Glass, 0.9f);
            d.Box(pos + Vector3.up * 1.12f, new Vector3(0.47f, 0.05f, 0.42f), q, c * 0.8f, 0.35f);
        }

        /// <summary>A bus shelter: glass back and sides on posts, a roof, a bench, an advert panel.</summary>
        public static void BusShelter(Transform b, Shapes.MeshBatch d, Vector3 pos, Vector3 outDir)
        {
            Quaternion q = Quaternion.LookRotation(outDir);
            Vector3 right = q * Vector3.right;
            float w = 3.6f, depth = 1.4f, h = 2.5f;
            Vector3 back = pos - outDir * (depth * 0.5f);
            foreach (float s in new[] { -1f, 1f })
            {
                d.Cyl(back + right * (s * w * 0.5f), back + right * (s * w * 0.5f) + Vector3.up * h, 0.07f, Palette.DarkMetal, 0.4f);
                d.Cyl(back + right * (s * w * 0.5f) + outDir * depth, back + right * (s * w * 0.5f) + outDir * depth + Vector3.up * h, 0.07f, Palette.DarkMetal, 0.4f);
                d.Box(back + right * (s * w * 0.5f) + outDir * (depth * 0.35f) + Vector3.up * 1.3f, new Vector3(0.02f, 2.0f, depth * 0.6f), q, Palette.Glass, 0.92f);
                SolidBox(b, "Shelter side", back + right * (s * w * 0.5f) + outDir * (depth * 0.35f) + Vector3.up * 1.3f,
                    new Vector3(0.05f, 2.0f, depth * 0.6f), q);
            }
            d.Box(back + Vector3.up * 1.3f, new Vector3(w, 2.0f, 0.02f), q, Palette.Glass, 0.92f);
            SolidBox(b, "Shelter back", back + Vector3.up * 1.3f, new Vector3(w, 2.0f, 0.06f), q);
            d.Box(back + outDir * (depth * 0.5f) + Vector3.up * (h + 0.06f), new Vector3(w + 0.3f, 0.12f, depth + 0.3f), q, Palette.DarkMetal, 0.4f);
            d.Box(back + outDir * 0.25f + Vector3.up * 0.46f, new Vector3(w * 0.7f, 0.06f, 0.36f), q, Palette.Metal, 0.5f, 0.6f);
            // the lit advert at one end
            d.Box(back + right * (w * 0.5f - 0.05f) + outDir * (depth * 0.35f) + Vector3.up * 1.3f, new Vector3(0.06f, 1.7f, 1.1f), q,
                new Color(0.92f, 0.88f, 0.75f), 0.8f);
        }

        // ------------------------------------------------------------------ in the road

        public static void Manhole(Shapes.MeshBatch d, Vector3 pos)
        {
            d.Add(Shapes.Cylinder, Matrix4x4.TRS(pos + Vector3.up * 0.004f, Quaternion.identity, new Vector3(0.75f, 0.004f, 0.75f)), Palette.Manhole, 0.35f, 0.4f);
            d.Add(Shapes.Cylinder, Matrix4x4.TRS(pos + Vector3.up * 0.007f, Quaternion.identity, new Vector3(0.6f, 0.002f, 0.6f)), new Color(0.12f, 0.12f, 0.12f), 0.3f, 0.4f);
        }

        /// <summary>A storm drain grate in the gutter against the curb, its long side along the curb.</summary>
        public static void Drain(Shapes.MeshBatch d, Vector3 pos, float yaw)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            d.Box(pos + Vector3.up * 0.003f, new Vector3(0.9f, 0.006f, 0.45f), q, new Color(0.08f, 0.08f, 0.08f), 0.2f);
            for (int i = -3; i <= 3; i++)
                d.Box(pos + Vector3.up * 0.007f + q * new Vector3(i * 0.12f, 0f, 0f), new Vector3(0.04f, 0.006f, 0.42f), q, Palette.Manhole, 0.4f, 0.5f);
        }

        // ------------------------------------------------------------------ cars

        public enum CarKind { Sedan, Hatch, Suv, Van }

        struct Station { public float Z, Bottom, Belt, Roof; }

        // Side profiles, rear (−Z) to front (+Z): sill height, top of the body (belt line, hood, trunk) and the roof
        // (where the roof is above the belt there's glass in between).
        static Station[] Profile(CarKind k)
        {
            switch (k)
            {
                case CarKind.Hatch:
                    return new[]
                    {
                        S(-2.0f, 0.38f, 0.78f, 0.78f), S(-1.95f, 0.30f, 0.95f, 0.95f), S(-1.85f, 0.28f, 0.98f, 1.38f),
                        S(-1.55f, 0.28f, 0.99f, 1.47f), S(0.35f, 0.28f, 0.99f, 1.48f), S(0.95f, 0.28f, 0.95f, 0.95f),
                        S(1.8f, 0.30f, 0.80f, 0.80f), S(2.0f, 0.38f, 0.62f, 0.62f),
                    };
                case CarKind.Suv:
                    return new[]
                    {
                        S(-2.35f, 0.48f, 0.98f, 0.98f), S(-2.3f, 0.40f, 1.12f, 1.12f), S(-2.22f, 0.40f, 1.14f, 1.72f),
                        S(-1.95f, 0.40f, 1.15f, 1.80f), S(0.55f, 0.40f, 1.15f, 1.80f), S(1.15f, 0.40f, 1.12f, 1.12f),
                        S(2.15f, 0.42f, 1.02f, 1.02f), S(2.35f, 0.50f, 0.82f, 0.82f),
                    };
                case CarKind.Van:
                    return new[]
                    {
                        S(-2.5f, 0.45f, 0.95f, 0.95f), S(-2.45f, 0.38f, 1.05f, 2.0f), S(-2.4f, 0.38f, 1.05f, 2.08f),
                        S(1.25f, 0.38f, 1.05f, 2.08f), S(1.85f, 0.38f, 1.05f, 1.2f), S(2.3f, 0.40f, 0.98f, 0.98f),
                        S(2.5f, 0.48f, 0.78f, 0.78f),
                    };
                default:
                    return new[]
                    {
                        S(-2.3f, 0.38f, 0.82f, 0.82f), S(-2.2f, 0.30f, 0.96f, 0.96f), S(-1.45f, 0.28f, 1.0f, 1.0f),
                        S(-1.0f, 0.28f, 1.0f, 1.42f), S(0.35f, 0.28f, 1.0f, 1.44f), S(1.0f, 0.28f, 0.97f, 0.97f),
                        S(2.05f, 0.30f, 0.82f, 0.82f), S(2.3f, 0.38f, 0.64f, 0.64f),
                    };
            }
        }

        static Station S(float z, float bottom, float belt, float roof) => new Station { Z = z, Bottom = bottom, Belt = belt, Roof = roof };

        static readonly Dictionary<CarKind, (Mesh body, Mesh glass)> carMeshes = new Dictionary<CarKind, (Mesh, Mesh)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => carMeshes.Clear();

        static float Width(CarKind k) => k == CarKind.Suv ? 1.9f : k == CarKind.Van ? 1.95f : k == CarKind.Hatch ? 1.75f : 1.82f;

        /// <summary>A parked car: painted body, glass, wheels, lights, mirrors and plates; solid like a big box.</summary>
        public static void Car(Transform b, Shapes.MeshBatch d, Vector3 pos, float yaw, Color paint, CarKind kind)
        {
            if (!carMeshes.TryGetValue(kind, out var meshes)) carMeshes[kind] = meshes = BuildCar(kind);
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Station[] p = Profile(kind);
            float len = p[p.Length - 1].Z - p[0].Z, w = Width(kind);
            float roof = 0f;
            foreach (var s in p) roof = Mathf.Max(roof, s.Roof);

            var col = new GameObject("Car");
            col.transform.SetParent(b, false);
            col.transform.localPosition = pos;
            col.transform.localRotation = q;
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, (roof + 0.25f) * 0.5f, 0f);
            bc.size = new Vector3(w, roof - 0.25f, len);

            Matrix4x4 m = Matrix4x4.TRS(pos, q, Vector3.one);
            d.Add(meshes.body, m, Palette.Get(paint, 0.62f));
            d.Add(meshes.glass, m, Palette.Get(Palette.Glass, 0.9f));

            // wheels: tyres, rims and dark wheel arches
            float wr = kind == CarKind.Suv || kind == CarKind.Van ? 0.37f : 0.32f;
            float axle = len * 0.5f - (kind == CarKind.Van ? 0.75f : 0.8f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 c = new Vector3(sx * (w * 0.5f - 0.13f), wr, sz * axle);
                    Quaternion wq = q * Quaternion.Euler(0f, 0f, 90f);
                    d.Add(Shapes.Cylinder, Matrix4x4.TRS(pos + q * c, wq, new Vector3(wr * 2f, 0.11f, wr * 2f)), Palette.Rubber, 0.15f);
                    d.Add(Shapes.Cylinder, Matrix4x4.TRS(pos + q * (c + new Vector3(sx * 0.03f, 0f, 0f)), wq, new Vector3(wr * 1.25f, 0.09f, wr * 1.25f)),
                        Palette.Chrome, 0.7f, 0.8f);
                    d.Add(Shapes.Cylinder, Matrix4x4.TRS(pos + q * (c + new Vector3(sx * 0.005f, 0.02f, 0f)), wq, new Vector3(wr * 2.35f, 0.1f, wr * 2.35f)),
                        new Color(0.03f, 0.03f, 0.03f), 0.05f);
                }

            // lights, grille, plates and mirrors
            Station front = p[p.Length - 1], rear = p[0];
            float fy = (front.Bottom + front.Belt) * 0.5f + 0.06f, ry = (rear.Bottom + rear.Belt) * 0.5f + 0.1f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                d.Box(pos + q * new Vector3(sx * (w * 0.5f - 0.25f), fy, front.Z - 0.02f), new Vector3(0.36f, 0.12f, 0.06f), q, Palette.HeadLight, 0.9f);
                d.Box(pos + q * new Vector3(sx * (w * 0.5f - 0.2f), ry, rear.Z + 0.02f), new Vector3(0.3f, 0.14f, 0.06f), q, Palette.TailLight, 0.85f);
                float my = p[p.Length / 2].Belt + 0.08f;
                d.Box(pos + q * new Vector3(sx * (w * 0.5f + 0.08f), my, axle * 0.2f + 0.55f), new Vector3(0.16f, 0.12f, 0.08f), q, paint, 0.6f);
            }
            d.Box(pos + q * new Vector3(0f, fy - 0.02f, front.Z - 0.01f), new Vector3(w * 0.38f, 0.14f, 0.04f), q, Palette.Frame, 0.4f);
            d.Box(pos + q * new Vector3(0f, front.Bottom + 0.12f, front.Z + 0.01f), new Vector3(0.52f, 0.12f, 0.02f), q, Palette.SignWhite, 0.4f);
            d.Box(pos + q * new Vector3(0f, rear.Bottom + 0.2f, rear.Z - 0.01f), new Vector3(0.52f, 0.12f, 0.02f), q, Palette.SignWhite, 0.4f);
        }

        // The body as rings of points round each station, joined into a smooth skin; quads that face mostly sideways
        // in the window band, and the sloping ones over the cabin (windscreen, rear window), go to the glass mesh.
        static (Mesh, Mesh) BuildCar(CarKind kind)
        {
            Station[] st = Profile(kind);
            float hw = Width(kind) * 0.5f;
            var rings = new List<Vector3[]>();
            foreach (var s in st)
            {
                bool cabin = s.Roof > s.Belt + 0.02f;
                float roofW = cabin ? hw - 0.2f : hw - 0.05f, top = cabin ? s.Roof : s.Belt + 0.02f;
                // right side bottom → up → over the top → down the left → back under: 12 points
                rings.Add(new[]
                {
                    new Vector3(hw - 0.12f, s.Bottom, s.Z),
                    new Vector3(hw, s.Bottom + 0.14f, s.Z),
                    new Vector3(hw + 0.01f, (s.Bottom + s.Belt) * 0.5f, s.Z),
                    new Vector3(hw - 0.03f, s.Belt, s.Z),
                    new Vector3(roofW, top - 0.04f, s.Z),
                    new Vector3(roofW * 0.6f, top, s.Z),
                    new Vector3(-roofW * 0.6f, top, s.Z),
                    new Vector3(-roofW, top - 0.04f, s.Z),
                    new Vector3(-hw + 0.03f, s.Belt, s.Z),
                    new Vector3(-hw - 0.01f, (s.Bottom + s.Belt) * 0.5f, s.Z),
                    new Vector3(-hw, s.Bottom + 0.14f, s.Z),
                    new Vector3(-hw + 0.12f, s.Bottom, s.Z),
                });
            }
            var bv = new List<Vector3>(); var bt = new List<int>();
            var gv = new List<Vector3>(); var gt = new List<int>();
            var bIdx = new Dictionary<int, int>(); var gIdx = new Dictionary<int, int>();
            int nPts = rings[0].Length;
            // a ring point's index in the body or glass mesh, added the first time it's used there (shared, so the skin is smooth)
            int Vtx(bool glass, int r, int i)
            {
                var v = glass ? gv : bv; var idx = glass ? gIdx : bIdx;
                int key = r * 64 + i;
                if (!idx.TryGetValue(key, out int k)) { k = v.Count; v.Add(rings[r][i]); idx[key] = k; }
                return k;
            }
            for (int r = 0; r + 1 < rings.Count; r++)
            {
                bool cabinA = st[r].Roof > st[r].Belt + 0.02f, cabinC = st[r + 1].Roof > st[r + 1].Belt + 0.02f;
                for (int i = 0; i < nPts; i++)
                {
                    int j = (i + 1) % nPts;
                    // the glass band: from the belt up to the roof edge (points 3-4 and 7-8), and over the top where the roof slopes
                    bool sideGlass = (i == 3 || i == 7) && (cabinA || cabinC);
                    bool slope = (i >= 4 && i <= 6) && Mathf.Abs(st[r + 1].Roof - st[r].Roof) > 0.15f && (cabinA || cabinC);
                    bool glass = sideGlass || slope;
                    var t = glass ? gt : bt;
                    int ai = Vtx(glass, r, i), aj = Vtx(glass, r, j), cj = Vtx(glass, r + 1, j), ci = Vtx(glass, r + 1, i);
                    // wound to face outward
                    t.Add(ai); t.Add(aj); t.Add(cj);
                    t.Add(ai); t.Add(cj); t.Add(ci);
                }
            }
            // end caps
            for (int e = 0; e < 2; e++)
            {
                Vector3[] ring = rings[e == 0 ? 0 : rings.Count - 1];
                Vector3 centre = Vector3.zero;
                foreach (var p in ring) centre += p;
                centre /= ring.Length;
                for (int i = 0; i < nPts; i++)
                {
                    int j = (i + 1) % nPts, s0 = bv.Count;
                    bv.Add(centre); bv.Add(ring[i]); bv.Add(ring[j]);
                    if (e == 0) { bt.Add(s0); bt.Add(s0 + 2); bt.Add(s0 + 1); }
                    else { bt.Add(s0); bt.Add(s0 + 1); bt.Add(s0 + 2); }
                }
            }
            return (Finish("Car body", bv, bt), Finish("Car glass", gv, gt));
        }

        static Mesh Finish(string name, List<Vector3> v, List<int> t)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ helpers

        // An invisible solid box (the details are drawn by the batch).
        static void SolidBox(Transform b, string name, Vector3 center, Vector3 size, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(b, false);
            go.transform.localPosition = center;
            go.transform.localRotation = rot;
            go.AddComponent<BoxCollider>().size = size;
        }

        // An invisible solid post (the details are drawn by the batch).
        static void Solid(Transform b, string name, Vector3 pos, float height, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(b, false);
            go.transform.localPosition = pos + Vector3.up * (height * 0.5f);
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = radius;
            c.height = height;
        }
    }
}
