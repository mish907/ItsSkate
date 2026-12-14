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

        /// <summary>A kind of car's length (y) and width (x), for what's laid round it.</summary>
        public static Vector2 CarSize(CarKind kind)
        {
            var m = CarModels.Get(kind);
            return new Vector2(m.Width, m.Length);
        }

        /// <summary>A parked car (CarModels): painted body, glass, trim, lamps, plates, tyres and rims; solid like a big box.</summary>
        public static void Car(Transform b, Shapes.MeshBatch d, Vector3 pos, float yaw, Color paint, CarKind kind)
        {
            CarModels.Model model = CarModels.Get(kind);
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);

            var col = new GameObject("Car");
            col.transform.SetParent(b, false);
            col.transform.localPosition = pos;
            col.transform.localRotation = q;
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, (model.Height + 0.25f) * 0.5f, 0f);
            bc.size = new Vector3(model.Width, model.Height - 0.25f, model.Length);

            Matrix4x4 m = Matrix4x4.TRS(pos, q, Vector3.one);
            // a car's paint is glossy (clear coat); the greys and silvers are metallic
            float metal = Mathf.Abs(paint.r - paint.b) < 0.04f && paint.r > 0.25f && paint.r < 0.75f ? 0.45f : 0f;
            d.Add(model.Paint, m, Palette.Get(paint, 0.8f, metal));
            d.Add(model.Glass, m, Palette.Get(Palette.Glass, 0.93f));
            d.Add(model.Trim, m, Palette.Get(Palette.CarTrim, 0.3f));
            d.Add(model.HeadLights, m, Palette.Get(Palette.HeadLens, 0.95f, 0.6f));
            d.Add(model.TailLights, m, Palette.Get(Palette.TailLight, 0.85f));
            d.Add(model.Plates, m, Palette.Get(Palette.SignWhite, 0.4f));
            d.Add(model.Tyres, m, Palette.Get(Palette.Rubber, 0.15f));
            d.Add(model.Rims, m, Palette.Get(Palette.Alloy, 0.65f, 0.9f));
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
