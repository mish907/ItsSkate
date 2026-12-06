using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// City buildings as they look from the street: a ground floor of shopfronts (glass, doors, signs, awnings) or a
    /// glass lobby, the floors above as a photo facade (brick or concrete window grids, a glass curtain wall), or
    /// plaster and stone walls with framed windows, a cornice, and rooftop machinery and water tanks. The solid core
    /// is one box (its collider); the rest are details merged by the block's <see cref="Shapes.MeshBatch"/>.
    /// Positions are in b's space; b's origin is the middle of the block, so walls facing away from it face the street.
    /// </summary>
    public static class Buildings
    {
        enum Style { Facade, Windows, Warehouse }

        public static void Building(Transform b, Shapes.MeshBatch d, float x, float z, float sx, float sz, float baseY,
            float height, Color color, System.Random rng)
        {
            bool tower = height > 24f;
            Style style;
            Palette.FacadeKind kind = Palette.FacadeKind.BrickGrid;
            Color wall = color;
            if (color == Palette.WarehouseWall) style = Style.Warehouse;
            else if (color == Palette.JerusalemStone || color == Palette.MuseumWhite || color == Palette.ParisStone) style = Style.Windows;
            else if (color == Palette.Brick)
            {
                style = Style.Facade;
                kind = rng.NextDouble() < 0.5 ? Palette.FacadeKind.BrickGrid : Palette.FacadeKind.BrickPiers;
            }
            else if (tower)
            {
                style = Style.Facade;
                kind = rng.NextDouble() < 0.6 ? Palette.FacadeKind.GlassTower : Palette.FacadeKind.ConcreteGrid;
                wall = Palette.Granite;
            }
            else
            {
                double r = rng.NextDouble();
                if (r < 0.3) { style = Style.Facade; kind = Palette.FacadeKind.BrickGrid; wall = Palette.Brick; }
                else if (r < 0.5) { style = Style.Facade; kind = Palette.FacadeKind.BrickPiers; wall = Palette.Brick; }
                else if (r < 0.65) { style = Style.Facade; kind = Palette.FacadeKind.ConcreteGrid; wall = Palette.Concrete; }
                else style = Style.Windows;
            }

            // the solid core
            Shapes.Block(b, "Building", x, z, sx, sz, baseY, height, style == Style.Facade && wall != color ? wall : color);
            float ground = tower ? 5f : 4.2f;
            if (style == Style.Warehouse) { Warehouse(d, x, z, sx, sz, baseY, height); Roof(d, x, z, sx, sz, baseY + height, false, rng); return; }

            // a low stone plinth, the ground floor and a band of stone over it
            d.Box(new Vector3(x, baseY + 0.18f, z), new Vector3(sx + 0.1f, 0.36f, sz + 0.1f), 0f, Palette.Granite, 0.3f);
            if (style == Style.Facade)
            {
                Palette.FacadeLayout l = Palette.Layout(kind);
                var facade = new GameObject("Facade");
                facade.transform.SetParent(b, false);
                facade.AddComponent<MeshFilter>().sharedMesh = Shapes.FacadeMesh(x, z, sx, sz, baseY + ground, baseY + height - 0.3f, l);
                facade.AddComponent<MeshRenderer>().sharedMaterial = Palette.Facade(kind, color);
            }
            else WindowGrid(d, x, z, sx, sz, baseY + ground, baseY + height - 0.8f, color, rng);

            for (int w = 0; w < 4; w++)
            {
                Wall(w, x, z, sx, sz, out Vector3 mid, out Vector3 dir, out Vector3 normal, out float len);
                bool street = Vector3.Dot(normal, mid) > 0f;
                mid.y = baseY;
                if (tower) Lobby(d, mid, dir, normal, len, ground);
                else if (street) Shopfronts(d, mid, dir, normal, len, ground, rng);
                else ServiceDoors(d, mid, dir, normal, len, rng);
            }
            d.Box(new Vector3(x, baseY + ground - 0.15f, z), new Vector3(sx + 0.24f, 0.3f, sz + 0.24f), 0f,
                style == Style.Facade ? Palette.LightGranite : Palette.RoofEdge, 0.25f);
            // the cornice or parapet
            d.Box(new Vector3(x, baseY + height - 0.15f, z), new Vector3(sx + 0.36f, 0.3f, sz + 0.36f), 0f, Palette.RoofEdge, 0.2f);
            d.Box(new Vector3(x, baseY + height + 0.35f, z), new Vector3(sx + 0.1f, 0.7f, sz + 0.1f), 0f, Palette.RoofEdge, 0.2f);
            Roof(d, x, z, sx, sz, baseY + height, !tower && rng.NextDouble() < 0.55, rng);
        }

        // Wall w of the footprint: 0 south, 1 east, 2 north, 3 west; dir runs left to right seen from outside.
        static void Wall(int w, float x, float z, float sx, float sz, out Vector3 mid, out Vector3 dir, out Vector3 normal, out float len)
        {
            float hx = sx * 0.5f, hz = sz * 0.5f;
            switch (w)
            {
                case 0: mid = new Vector3(x, 0f, z - hz); dir = Vector3.right; normal = Vector3.back; len = sx; break;
                case 1: mid = new Vector3(x + hx, 0f, z); dir = Vector3.forward; normal = Vector3.right; len = sz; break;
                case 2: mid = new Vector3(x, 0f, z + hz); dir = Vector3.left; normal = Vector3.forward; len = sx; break;
                default: mid = new Vector3(x - hx, 0f, z); dir = Vector3.back; normal = Vector3.left; len = sz; break;
            }
        }

        // ------------------------------------------------------------------ ground floors

        static void Shopfronts(Shapes.MeshBatch d, Vector3 mid, Vector3 dir, Vector3 normal, float len, float ground, System.Random rng)
        {
            Quaternion q = Quaternion.LookRotation(normal);
            int shops = Mathf.Max(1, Mathf.RoundToInt((len - 1f) / 6.5f));
            float bay = (len - 1f) / shops;
            for (int s = 0; s < shops; s++)
            {
                float c = -len * 0.5f + 0.5f + bay * (s + 0.5f);
                Vector3 at = mid + dir * c;
                float w = bay - 0.7f;
                Color sign = CityBuilder.Pick(Palette.ShopColours);
                bool doorLeft = rng.NextDouble() < 0.5;
                float doorW = 1.1f, winW = w - doorW - 0.15f;
                float doorC = (doorLeft ? -1f : 1f) * (w * 0.5f - doorW * 0.5f);
                float winC = (doorLeft ? 1f : -1f) * (w * 0.5f - winW * 0.5f);
                // the shop window: a dark frame, the glass, a mullion or two, a low sill panel
                Box(d, at + dir * winC + Vector3.up * 1.9f, normal, 0.03f, new Vector3(winW, 2.9f, 0.06f), q, Palette.Frame, 0.4f);
                Box(d, at + dir * winC + Vector3.up * 2.0f, normal, 0.05f, new Vector3(winW - 0.12f, 2.6f, 0.02f), q, Palette.Glass, 0.92f);
                Box(d, at + dir * winC + Vector3.up * 0.45f, normal, 0.05f, new Vector3(winW, 0.5f, 0.04f), q, Palette.Frame, 0.3f);
                for (int m = 1; m < Mathf.RoundToInt(winW / 1.8f); m++)
                    Box(d, at + dir * (winC - winW * 0.5f + m * winW / Mathf.Round(winW / 1.8f)) + Vector3.up * 2.0f, normal, 0.07f,
                        new Vector3(0.06f, 2.6f, 0.04f), q, Palette.Frame, 0.4f);
                // the door
                Box(d, at + dir * doorC + Vector3.up * 1.25f, normal, 0.03f, new Vector3(doorW, 2.5f, 0.06f), q, Palette.Frame, 0.4f);
                Box(d, at + dir * doorC + Vector3.up * 1.2f, normal, 0.05f, new Vector3(doorW - 0.14f, 2.2f, 0.02f), q, Palette.Glass, 0.92f);
                Box(d, at + dir * (doorC + 0.3f * (doorLeft ? 1f : -1f)) + Vector3.up * 1.05f, normal, 0.08f, new Vector3(0.03f, 0.4f, 0.04f), q, Palette.Chrome, 0.7f);
                // the sign over it, with a pale strip for its lettering
                Box(d, at + Vector3.up * 3.7f, normal, 0.06f, new Vector3(w, 0.6f, 0.1f), q, sign, 0.45f);
                Box(d, at + Vector3.up * 3.7f + dir * Range(rng, -w * 0.15f, w * 0.15f), normal, 0.12f,
                    new Vector3(w * Range(rng, 0.35f, 0.6f), 0.2f, 0.02f), q, sign.grayscale > 0.5f ? Palette.Frame : Palette.SignWhite, 0.4f);
                // an awning on some
                if (rng.NextDouble() < 0.45)
                {
                    Quaternion tilt = q * Quaternion.Euler(-22f, 0f, 0f);
                    d.Box(at + Vector3.up * 3.2f + normal * 0.65f, new Vector3(w - 0.2f, 0.06f, 1.4f), tilt, sign * 0.9f, 0.15f);
                    d.Box(at + Vector3.up * 2.92f + normal * 1.3f, new Vector3(w - 0.2f, 0.25f, 0.04f), q, sign * 0.85f, 0.15f);
                }
                // a light over the door
                Box(d, at + dir * doorC + Vector3.up * 2.75f, normal, 0.1f, new Vector3(0.25f, 0.12f, 0.16f), q, Palette.Lamp, 0.6f);
            }
        }

        static void Lobby(Shapes.MeshBatch d, Vector3 mid, Vector3 dir, Vector3 normal, float len, float ground)
        {
            Quaternion q = Quaternion.LookRotation(normal);
            Box(d, mid + Vector3.up * (ground * 0.5f), normal, 0.04f, new Vector3(len - 0.6f, ground - 0.6f, 0.02f), q, Palette.Glass, 0.95f);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 2.2f));
            for (int i = 0; i <= n; i++)
            {
                float c = -len * 0.5f + 0.3f + (len - 0.6f) * i / n;
                Box(d, mid + dir * c + Vector3.up * (ground * 0.5f), normal, 0.07f, new Vector3(0.1f, ground - 0.6f, 0.08f), q, Palette.Frame, 0.5f);
            }
            Box(d, mid + Vector3.up * 2.6f, normal, 0.07f, new Vector3(len - 0.6f, 0.08f, 0.08f), q, Palette.Frame, 0.5f);
            // revolving door canopy in the middle
            Box(d, mid + Vector3.up * 3.1f, normal, 0.9f, new Vector3(5f, 0.15f, 1.8f), q, Palette.Metal, 0.6f);
        }

        static void ServiceDoors(Shapes.MeshBatch d, Vector3 mid, Vector3 dir, Vector3 normal, float len, System.Random rng)
        {
            Quaternion q = Quaternion.LookRotation(normal);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 9f));
            for (int i = 0; i < n; i++)
            {
                float c = -len * 0.5f + len * (i + 0.5f) / n + Range(rng, -1f, 1f);
                Box(d, mid + dir * c + Vector3.up * 1.1f, normal, 0.03f, new Vector3(1.1f, 2.2f, 0.06f), q, new Color(0.28f, 0.3f, 0.3f), 0.35f);
                Box(d, mid + dir * c + Vector3.up * 2.45f, normal, 0.08f, new Vector3(0.2f, 0.1f, 0.14f), q, Palette.Lamp, 0.6f);
                if (rng.NextDouble() < 0.5)   // a vent and a pipe
                {
                    Box(d, mid + dir * (c + 2f) + Vector3.up * 3f, normal, 0.05f, new Vector3(0.6f, 0.4f, 0.1f), q, Palette.Metal, 0.5f);
                    d.Cyl(mid + dir * (c - 1.5f) + normal * 0.1f, mid + dir * (c - 1.5f) + normal * 0.1f + Vector3.up * 4f, 0.1f, Palette.DarkMetal, 0.4f);
                }
            }
        }

        // ------------------------------------------------------------------ upper floors

        // Framed windows in rows (for plaster and stone buildings): frame, glass, a stone sill, a lintel.
        static void WindowGrid(Shapes.MeshBatch d, float x, float z, float sx, float sz, float y0, float y1, Color wall, System.Random rng)
        {
            float floor = 3.3f;
            Color frame = wall.grayscale > 0.7f ? Palette.Frame : Palette.WhiteFrame;
            Color sill = wall == Palette.JerusalemStone ? new Color(0.88f, 0.82f, 0.70f) : Palette.LightGranite;
            for (int w = 0; w < 4; w++)
            {
                Wall(w, x, z, sx, sz, out Vector3 mid, out Vector3 dir, out Vector3 normal, out float len);
                Quaternion q = Quaternion.LookRotation(normal);
                int cols = Mathf.Max(1, Mathf.FloorToInt((len - 1.2f) / 3.1f));
                float pitch = (len - 1.2f) / cols;
                for (float y = y0; y + floor <= y1 + 0.3f; y += floor)
                    for (int c = 0; c < cols; c++)
                    {
                        Vector3 at = mid + dir * (-len * 0.5f + 0.6f + pitch * (c + 0.5f)) + Vector3.up * (y + 0.95f + 0.9f);
                        Box(d, at, normal, 0.03f, new Vector3(1.4f, 1.9f, 0.06f), q, frame, 0.4f);
                        Box(d, at, normal, 0.05f, new Vector3(1.24f, 1.74f, 0.02f), q, Palette.Glass, 0.92f);
                        Box(d, at, normal, 0.07f, new Vector3(0.05f, 1.74f, 0.03f), q, frame, 0.4f);
                        Box(d, at - Vector3.up * 1.0f, normal, 0.08f, new Vector3(1.6f, 0.08f, 0.16f), q, sill, 0.25f);
                        Box(d, at + Vector3.up * 1.05f, normal, 0.04f, new Vector3(1.6f, 0.16f, 0.08f), q, sill, 0.25f);
                        // a blind half down in some
                        if (rng.NextDouble() < 0.2)
                            Box(d, at + Vector3.up * 0.45f, normal, 0.055f, new Vector3(1.22f, 0.8f, 0.01f), q, new Color(0.85f, 0.83f, 0.78f), 0.1f);
                    }
            }
        }

        static void Warehouse(Shapes.MeshBatch d, float x, float z, float sx, float sz, float baseY, float height)
        {
            for (int w = 0; w < 4; w++)
            {
                Wall(w, x, z, sx, sz, out Vector3 mid, out Vector3 dir, out Vector3 normal, out float len);
                Quaternion q = Quaternion.LookRotation(normal);
                mid.y = baseY;
                // a strip of high windows, and roller doors on the long street sides
                int n = Mathf.Max(1, Mathf.FloorToInt(len / 4f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 at = mid + dir * (-len * 0.5f + len * (i + 0.5f) / n) + Vector3.up * (height - 2.2f);
                    Box(d, at, normal, 0.03f, new Vector3(2.6f, 1.1f, 0.06f), q, Palette.Frame, 0.4f);
                    Box(d, at, normal, 0.05f, new Vector3(2.45f, 0.95f, 0.02f), q, new Color(0.35f, 0.42f, 0.45f), 0.8f);
                }
                if (len > 20f && Vector3.Dot(normal, mid) < 0f) continue;
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 door = mid + dir * (i * len * 0.25f);
                    Box(d, door + Vector3.up * 2.2f, normal, 0.04f, new Vector3(4.2f, 4.4f, 0.06f), q, new Color(0.55f, 0.56f, 0.55f), 0.35f, 0.4f);
                    Box(d, door + Vector3.up * 4.55f, normal, 0.15f, new Vector3(4.6f, 0.4f, 0.3f), q, Palette.DarkMetal, 0.3f);
                    for (int k = 1; k < 9; k++)
                        Box(d, door + Vector3.up * (k * 0.48f), normal, 0.075f, new Vector3(4.2f, 0.025f, 0.02f), q, new Color(0.42f, 0.43f, 0.42f), 0.3f);
                }
            }
            d.Box(new Vector3(x, baseY + height + 0.2f, z), new Vector3(sx + 0.2f, 0.4f, sz + 0.2f), 0f, Palette.DarkMetal, 0.3f);
        }

        // Rooftop: machinery, a stair bulkhead, vents, and on some an old wooden water tank on legs.
        static void Roof(Shapes.MeshBatch d, float x, float z, float sx, float sz, float top, bool tank, System.Random rng)
        {
            int units = 1 + rng.Next(3);
            for (int i = 0; i < units; i++)
            {
                Vector3 p = new Vector3(x + Range(rng, -sx * 0.3f, sx * 0.3f), top, z + Range(rng, -sz * 0.3f, sz * 0.3f));
                float w = Range(rng, 1.4f, 2.6f), h = Range(rng, 0.9f, 1.6f);
                d.Box(p + Vector3.up * (h * 0.5f), new Vector3(w, h, w * 0.8f), Range(rng, 0f, 90f), new Color(0.62f, 0.63f, 0.63f), 0.35f);
                d.Cyl(p + Vector3.up * h, p + Vector3.up * (h + 0.06f), w * 0.5f, Palette.DarkMetal, 0.3f);
            }
            Vector3 stair = new Vector3(x + sx * 0.25f, top, z - sz * 0.2f);
            d.Box(stair + Vector3.up * 1.4f, new Vector3(3f, 2.8f, 2.4f), 0f, Palette.RoofEdge, 0.2f);
            if (tank && sx > 10f)
            {
                Vector3 t = new Vector3(x - sx * 0.22f, top, z + sz * 0.2f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 leg = t + Quaternion.Euler(0f, 45f + i * 90f, 0f) * new Vector3(0f, 0f, 1.1f);
                    d.Cyl(leg, leg + Vector3.up * 2.4f, 0.14f, Palette.DarkMetal, 0.3f);
                }
                d.Box(t + Vector3.up * 2.45f, new Vector3(2.6f, 0.1f, 2.6f), 45f, Palette.DarkMetal, 0.3f);
                d.Cyl(t + Vector3.up * 2.5f, t + Vector3.up * 5.3f, 2.8f, Palette.Wood, 0.15f);
                d.Add(Shapes.Cylinder, Matrix4x4.TRS(t + Vector3.up * 5.75f, Quaternion.identity, new Vector3(2.9f, 0.45f, 2.9f)), Palette.DarkMetal, 0.25f);
                for (int i = 0; i < 3; i++)
                    d.Cyl(t + Vector3.up * (3f + i * 0.9f), t + Vector3.up * (3.05f + i * 0.9f), 2.86f, Palette.DarkMetal, 0.4f, 0.5f);
            }
        }

        // ------------------------------------------------------------------ houses

        /// <summary>Windows, a front door with a step and a porch light, and a chimney for a house box.</summary>
        public static void HouseDetails(Shapes.MeshBatch d, float x, float z, float w, float depth, float baseY, float h, bool facesSouth, System.Random rng)
        {
            Color frame = Palette.WhiteFrame;
            int floors = Mathf.Max(1, Mathf.FloorToInt(h / 2.8f));
            for (int wall = 0; wall < 4; wall++)
            {
                Wall(wall, x, z, w, depth, out Vector3 mid, out Vector3 dir, out Vector3 normal, out float len);
                Quaternion q = Quaternion.LookRotation(normal);
                mid.y = baseY;
                bool front = facesSouth ? wall == 0 : wall == 2;
                int cols = Mathf.Max(1, Mathf.FloorToInt(len / 3.2f));
                for (int f = 0; f < floors; f++)
                    for (int c = 0; c < cols; c++)
                    {
                        float u = -len * 0.5f + len * (c + 0.5f) / cols;
                        if (front && f == 0 && c == cols / 2) continue;   // the door goes here
                        Vector3 at = mid + dir * u + Vector3.up * (f * 2.8f + 1.55f);
                        Box(d, at, normal, 0.03f, new Vector3(1.1f, 1.3f, 0.06f), q, frame, 0.4f);
                        Box(d, at, normal, 0.05f, new Vector3(0.96f, 1.16f, 0.02f), q, Palette.Glass, 0.9f);
                        Box(d, at, normal, 0.065f, new Vector3(0.04f, 1.16f, 0.02f), q, frame, 0.4f);
                        Box(d, at - Vector3.up * 0.7f, normal, 0.06f, new Vector3(1.25f, 0.06f, 0.12f), q, frame, 0.3f);
                        // shutters on some
                        if (rng.NextDouble() < 0.3)
                            for (int s = -1; s <= 1; s += 2)
                                Box(d, at + dir * (s * 0.75f), normal, 0.04f, new Vector3(0.36f, 1.3f, 0.04f), q, new Color(0.22f, 0.3f, 0.26f), 0.3f);
                    }
                if (front)
                {
                    Vector3 door = mid + dir * (-len * 0.5f + len * (cols / 2 + 0.5f) / cols);
                    Box(d, door + Vector3.up * 1.05f, normal, 0.03f, new Vector3(1.1f, 2.15f, 0.06f), q, frame, 0.4f);
                    Box(d, door + Vector3.up * 1.0f, normal, 0.05f, new Vector3(0.92f, 2.0f, 0.04f), q, CityBuilder.Pick(Palette.ShopColours) * 0.8f, 0.4f);
                    Box(d, door + Vector3.up * 0.95f + dir * 0.3f, normal, 0.08f, new Vector3(0.05f, 0.05f, 0.06f), q, Palette.Chrome, 0.7f);
                    Box(d, door + Vector3.up * 2.4f, normal, 0.05f, new Vector3(0.14f, 0.2f, 0.12f), q, Palette.Lamp, 0.6f);
                    Box(d, door + Vector3.up * 0.09f, normal, 0.4f, new Vector3(1.6f, 0.18f, 0.8f), q, Palette.Concrete, 0.2f);
                }
            }
            Vector3 chim = new Vector3(x + w * 0.3f, baseY + h, z + (rng.NextDouble() < 0.5 ? -0.8f : 0.8f));
            d.Box(chim + Vector3.up * 1.6f, new Vector3(0.6f, 3.2f, 0.6f), 0f, Palette.Brick, 0.2f);
        }

        // ------------------------------------------------------------------ helpers

        // A box standing proud of a wall: `at` is on the wall's face, `out` how far its middle sits in front.
        static void Box(Shapes.MeshBatch d, Vector3 at, Vector3 normal, float outBy, Vector3 size, Quaternion q, Color c, float gloss, float metallic = 0f) =>
            d.Box(at + normal * outBy, size, q, c, gloss, metallic);

        static float Range(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
}
