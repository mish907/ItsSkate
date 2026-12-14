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
            // the small things (fire escapes, air conditioners, signs, rooftop clutter) have their own random numbers,
            // so adding or changing them never moves anything else in the city
            var extra = new System.Random(Mathf.RoundToInt(x * 7.3f + z * 13.1f + height * 3.7f) ^ 0x5bd1);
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
                if (!tower) FacadeExtras(d, x, z, sx, sz, baseY + ground, baseY + height - 0.3f, l, kind != Palette.FacadeKind.ConcreteGrid, extra);
            }
            else WindowGrid(d, x, z, sx, sz, baseY + ground, baseY + height - 0.8f, color, rng);

            for (int w = 0; w < 4; w++)
            {
                Wall(w, x, z, sx, sz, out Vector3 mid, out Vector3 dir, out Vector3 normal, out float len);
                bool street = Vector3.Dot(normal, mid) > 0f;
                mid.y = baseY;
                if (tower) Lobby(d, mid, dir, normal, len, ground);
                else if (street) Shopfronts(d, mid, dir, normal, len, ground, rng, extra);
                else ServiceDoors(d, mid, dir, normal, len, rng);
            }
            d.Box(new Vector3(x, baseY + ground - 0.15f, z), new Vector3(sx + 0.24f, 0.3f, sz + 0.24f), 0f,
                style == Style.Facade ? Palette.LightGranite : Palette.RoofEdge, 0.25f);
            // the cornice or parapet
            d.Box(new Vector3(x, baseY + height - 0.15f, z), new Vector3(sx + 0.36f, 0.3f, sz + 0.36f), 0f, Palette.RoofEdge, 0.2f);
            d.Box(new Vector3(x, baseY + height + 0.35f, z), new Vector3(sx + 0.1f, 0.7f, sz + 0.1f), 0f, Palette.RoofEdge, 0.2f);
            Roof(d, x, z, sx, sz, baseY + height, !tower && rng.NextDouble() < 0.55, rng);
            RoofClutter(d, x, z, sx, sz, baseY + height, tower, extra);
            if (!tower) Drainpipe(d, x, z, sx, sz, baseY, baseY + height, extra);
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

        static void Shopfronts(Shapes.MeshBatch d, Vector3 mid, Vector3 dir, Vector3 normal, float len, float ground, System.Random rng, System.Random extra)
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
                Pane(d, at + dir * winC + Vector3.up * 2.0f, normal, new Vector3(winW - 0.12f, 2.6f), q, Palette.Pane(Palette.RoomKind.Shop, 0.3f, 0.7f, 0.3f, 5.5f));
                Box(d, at + dir * winC + Vector3.up * 0.45f, normal, 0.05f, new Vector3(winW, 0.5f, 0.04f), q, Palette.Frame, 0.3f);
                for (int m = 1; m < Mathf.RoundToInt(winW / 1.8f); m++)
                    Box(d, at + dir * (winC - winW * 0.5f + m * winW / Mathf.Round(winW / 1.8f)) + Vector3.up * 2.0f, normal, 0.09f,
                        new Vector3(0.06f, 2.6f, 0.04f), q, Palette.Frame, 0.4f);
                // the door
                Box(d, at + dir * doorC + Vector3.up * 1.25f, normal, 0.03f, new Vector3(doorW, 2.5f, 0.06f), q, Palette.Frame, 0.4f);
                Pane(d, at + dir * doorC + Vector3.up * 1.2f, normal, new Vector3(doorW - 0.14f, 2.2f), q, Palette.Pane(Palette.RoomKind.Shop, 1.2f, 0.1f, 1.3f, 5.5f));
                Box(d, at + dir * (doorC + 0.3f * (doorLeft ? 1f : -1f)) + Vector3.up * 1.05f, normal, 0.1f, new Vector3(0.03f, 0.4f, 0.04f), q, Palette.Chrome, 0.7f);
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
                // a sign hung out over the pavement on some, at the shop's edge
                if (extra.NextDouble() < 0.35)
                {
                    Vector3 edge = at + dir * ((extra.NextDouble() < 0.5 ? -1f : 1f) * (w * 0.5f + 0.1f)) + Vector3.up * 3.6f;
                    Box(d, edge, normal, 0.35f, new Vector3(0.04f, 0.04f, 0.7f), q, Palette.DarkMetal, 0.4f);
                    Box(d, edge - Vector3.up * 0.5f, normal, 0.45f, new Vector3(0.07f, 0.8f, 0.6f), q, sign, 0.45f);
                    Box(d, edge - Vector3.up * 0.5f, normal, 0.45f, new Vector3(0.09f, 0.22f, 0.4f), q, sign.grayscale > 0.5f ? Palette.Frame : Palette.SignWhite, 0.4f);
                }
            }
        }

        static void Lobby(Shapes.MeshBatch d, Vector3 mid, Vector3 dir, Vector3 normal, float len, float ground)
        {
            Quaternion q = Quaternion.LookRotation(normal);
            Pane(d, mid + Vector3.up * (ground * 0.5f), normal, new Vector3(len - 0.6f, ground - 0.6f), q, Palette.Pane(Palette.RoomKind.Lobby, 0.3f, 0.3f, 0.2f, 9f));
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
                        Pane(d, at, normal, new Vector3(1.24f, 1.74f), q, Palette.Pane(Palette.RoomKind.Home, 0.9f, 0.98f, 0.45f, 4.5f));
                        Box(d, at, normal, 0.08f, new Vector3(0.05f, 1.74f, 0.03f), q, frame, 0.4f);
                        Box(d, at - Vector3.up * 1.0f, normal, 0.08f, new Vector3(1.6f, 0.08f, 0.16f), q, sill, 0.25f);
                        Box(d, at + Vector3.up * 1.05f, normal, 0.04f, new Vector3(1.6f, 0.16f, 0.08f), q, sill, 0.25f);
                        rng.NextDouble();   // (kept so the city's layout stays the same: curtains and blinds are in the rooms now)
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

        // ------------------------------------------------------------------ on the walls and roof

        // Where a facade photo's windows sit in their cells (FacadeLayout): the glass runs across 0.22–0.84 of a
        // column, and from 0.23 of a floor up (0.13 in the concrete photo).
        const float GlassU0 = 0.22f, GlassU1 = 0.84f;

        // Fire escapes on some brick buildings, and window air conditioners, lined up with the photo's windows.
        static void FacadeExtras(Shapes.MeshBatch d, float x, float z, float sx, float sz, float y0, float y1,
            Palette.FacadeLayout l, bool brick, System.Random rr)
        {
            float sillV = brick ? 0.225f : 0.13f;
            int floors = Mathf.FloorToInt((y1 - y0) / l.FloorHeight + 0.02f);
            bool escape = brick && floors >= 2 && rr.NextDouble() < 0.6;
            int escapeWall = rr.Next(4);
            Color ac = new Color(0.74f, 0.72f, 0.67f);
            for (int w = 0; w < 4; w++)
            {
                Wall(w, x, z, sx, sz, out Vector3 mid, out Vector3 dir, out Vector3 normal, out float len);
                Quaternion q = Quaternion.LookRotation(normal);
                int cols = Mathf.Max(1, Mathf.RoundToInt(len / l.ColumnWidth));
                float colW = len / cols;
                Vector3 p0 = mid - dir * (len * 0.5f) + normal * 0.02f;
                int escCol = -1;
                // on the street side where there's room: the first street wall from escapeWall round
                if (escape && cols >= 4 && Vector3.Dot(normal, mid) > 0f && w >= escapeWall)
                {
                    escCol = 1 + rr.Next(cols - 3);
                    FireEscape(d, p0 + dir * ((escCol + GlassU0) * colW - 0.25f), dir, normal, q,
                        colW + (GlassU1 - GlassU0) * colW + 0.5f, y0, sillV, l.FloorHeight, floors);
                    escape = false;
                }
                for (int f = 0; f < floors; f++)
                    for (int c = 0; c < cols; c++)
                    {
                        if (c == escCol || c == escCol + 1 || rr.NextDouble() > (brick ? 0.07 : 0.035)) continue;
                        // a window unit sitting on the sill, half out of the window
                        Vector3 at = p0 + dir * ((c + 0.5f * (GlassU0 + GlassU1)) * colW + Range(rr, -0.2f, 0.2f))
                                     + Vector3.up * (y0 + (f + sillV) * l.FloorHeight + 0.22f);
                        Box(d, at, normal, 0.18f, new Vector3(0.64f, 0.42f, 0.52f), q, ac, 0.3f);
                        Box(d, at, normal, 0.445f, new Vector3(0.52f, 0.3f, 0.01f), q, ac * 0.55f, 0.3f);
                        Box(d, at - Vector3.up * 0.26f, normal, 0.25f, new Vector3(0.5f, 0.04f, 0.4f), q, Palette.DarkMetal, 0.3f);
                    }
            }
        }

        // An iron fire escape: a landing under each floor's windows, railings, stairs zigzagging between them, and
        // a ladder hanging from the lowest. `start` is its left end on the wall at the ground; width along the wall.
        static void FireEscape(Shapes.MeshBatch d, Vector3 start, Vector3 dir, Vector3 normal, Quaternion q,
            float width, float y0, float sillV, float floorH, int floors)
        {
            Color iron = new Color(0.12f, 0.12f, 0.12f);
            const float deep = 1.05f, rail = 0.95f;
            Vector3 mid = start + dir * (width * 0.5f);
            for (int f = 0; f < floors; f++)
            {
                float y = y0 + (f + sillV) * floorH - 0.08f;
                Vector3 c = mid + Vector3.up * y;
                // the grating, its front edge, and the railings round it
                d.Box(c + normal * (deep * 0.5f), new Vector3(width, 0.05f, deep), q, iron, 0.3f, 0.4f);
                d.Box(c + normal * deep + Vector3.up * rail, new Vector3(width, 0.04f, 0.04f), q, iron, 0.3f, 0.4f);
                d.Box(c + normal * deep + Vector3.up * (rail * 0.5f), new Vector3(width, 0.025f, 0.025f), q, iron, 0.3f, 0.4f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 end = c + dir * (s * width * 0.5f);
                    d.Box(end + normal * (deep * 0.5f) + Vector3.up * rail, new Vector3(0.04f, 0.04f, deep), q, iron, 0.3f, 0.4f);
                    d.Box(end + normal * (deep * 0.5f) + Vector3.up * (rail * 0.5f), new Vector3(0.025f, 0.025f, deep), q, iron, 0.3f, 0.4f);
                    d.Box(end + normal * deep + Vector3.up * (rail * 0.5f), new Vector3(0.04f, rail, 0.04f), q, iron, 0.3f, 0.4f);
                }
                // thin bars between the rails along the front
                int bars = Mathf.RoundToInt(width / 0.3f);
                for (int i = 1; i < bars; i++)
                    d.Box(c + dir * (-width * 0.5f + width * i / bars) + normal * deep + Vector3.up * (rail * 0.5f),
                        new Vector3(0.015f, rail, 0.015f), q, iron, 0.3f, 0.4f);
                // a brace under it back to the wall
                d.Box(c + normal * (deep * 0.5f) - Vector3.up * 0.35f, new Vector3(0.04f, 0.04f, deep * 1.2f),
                    q * Quaternion.Euler(-35f, 0f, 0f), iron, 0.3f, 0.4f);
                if (f + 1 < floors)
                {
                    // stairs up to the next landing, left to right then back
                    float sgn = f % 2 == 0 ? 1f : -1f;
                    Vector3 a = c + dir * (-sgn * (width * 0.5f - 0.25f)) + normal * (deep * 0.62f);
                    Vector3 b = c + Vector3.up * floorH + dir * (sgn * (width * 0.5f - 0.6f)) + normal * (deep * 0.62f);
                    Vector3 run = b - a;
                    Quaternion slope = Quaternion.LookRotation(run.normalized, normal);
                    for (int s = -1; s <= 1; s += 2)
                        d.Box((a + b) * 0.5f + normal * (s * 0.3f), new Vector3(0.18f, 0.03f, run.magnitude), slope, iron, 0.3f, 0.4f);
                    int steps = Mathf.RoundToInt(floorH / 0.24f);
                    for (int i = 1; i < steps; i++)
                        d.Box(a + run * (i / (float)steps), new Vector3(0.2f, 0.025f, 0.6f), q, iron, 0.3f, 0.4f);
                }
            }
            // the drop ladder under the lowest landing
            Vector3 top = mid + dir * (width * 0.5f - 0.45f) + normal * (deep * 0.62f) + Vector3.up * (y0 + sillV * floorH - 0.1f);
            for (int s = -1; s <= 1; s += 2)
                d.Box(top + dir * (s * 0.22f) - Vector3.up * 0.9f, new Vector3(0.03f, 1.8f, 0.03f), q, iron, 0.3f, 0.4f);
            for (int i = 1; i < 6; i++)
                d.Box(top - Vector3.up * (i * 0.3f), new Vector3(0.44f, 0.025f, 0.025f), q, iron, 0.3f, 0.4f);
        }

        // A downpipe from the roof's edge to the ground at one corner.
        static void Drainpipe(Shapes.MeshBatch d, float x, float z, float sx, float sz, float baseY, float top, System.Random rr)
        {
            float cx = rr.NextDouble() < 0.5 ? -1f : 1f, cz = rr.NextDouble() < 0.5 ? -1f : 1f;
            Vector3 p = new Vector3(x + cx * (sx * 0.5f + 0.09f), 0f, z + cz * (sz * 0.5f - 0.35f));
            Color pipe = new Color(0.3f, 0.31f, 0.31f);
            d.Cyl(p + Vector3.up * (baseY + 0.05f), p + Vector3.up * (top - 0.1f), 0.11f, pipe, 0.35f, 0.3f);
            for (float y = baseY + 2f; y < top - 1f; y += 2.2f)
                d.Box(p + Vector3.up * y, new Vector3(0.18f, 0.05f, 0.14f), 0f, pipe * 0.8f, 0.3f);
            d.Box(p + Vector3.up * (top - 0.15f), new Vector3(0.22f, 0.3f, 0.22f), 0f, pipe, 0.3f);
        }

        // Vent stacks, a satellite dish and an aerial or two on a roof.
        static void RoofClutter(Shapes.MeshBatch d, float x, float z, float sx, float sz, float top, bool tower, System.Random rr)
        {
            Color metal = new Color(0.6f, 0.61f, 0.62f);
            int vents = 1 + rr.Next(3);
            for (int i = 0; i < vents; i++)
            {
                Vector3 p = new Vector3(x + Range(rr, -0.4f, 0.4f) * sx, top, z + Range(rr, -0.4f, 0.4f) * sz);
                float h = Range(rr, 0.5f, 1.1f);
                d.Cyl(p, p + Vector3.up * h, 0.22f, metal, 0.4f, 0.5f);
                d.Cyl(p + Vector3.up * h, p + Vector3.up * (h + 0.12f), 0.38f, metal * 0.8f, 0.4f, 0.5f);
            }
            if (rr.NextDouble() < 0.55)
            {
                // a dish on a short post, looking up and south
                Vector3 p = new Vector3(x + Range(rr, -0.35f, 0.35f) * sx, top, z - sz * 0.38f);
                d.Cyl(p, p + Vector3.up * 0.9f, 0.06f, metal, 0.4f, 0.5f);
                Quaternion aim = Quaternion.Euler(-55f, 180f + Range(rr, -30f, 30f), 0f);
                d.Add(Shapes.Cylinder, Matrix4x4.TRS(p + Vector3.up * 1.05f, aim * Quaternion.Euler(90f, 0f, 0f), new Vector3(0.85f, 0.03f, 0.85f)),
                    new Color(0.86f, 0.86f, 0.84f), 0.35f);
                d.Cyl(p + Vector3.up * 1.05f, p + Vector3.up * 1.05f + aim * Vector3.forward * 0.45f, 0.025f, metal, 0.4f, 0.5f);
            }
            int aerials = tower ? 2 : rr.Next(2);
            for (int i = 0; i < aerials; i++)
            {
                Vector3 p = new Vector3(x + Range(rr, -0.3f, 0.3f) * sx, top, z + Range(rr, -0.3f, 0.3f) * sz);
                float h = tower ? Range(rr, 5f, 9f) : Range(rr, 2.5f, 4f);
                d.Cyl(p, p + Vector3.up * h, tower ? 0.12f : 0.05f, metal * 0.7f, 0.4f, 0.5f);
                for (int k = 1; k <= 3; k++)
                    d.Box(p + Vector3.up * (h * (0.55f + k * 0.12f)), new Vector3(0.9f - k * 0.2f, 0.03f, 0.03f), Range(rr, 0f, 180f), metal * 0.7f, 0.4f);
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
                        Pane(d, at, normal, new Vector3(0.96f, 1.16f), q, Palette.Pane(Palette.RoomKind.Home, 1.1f, 0.97f, 0.57f, 3.6f));
                        Box(d, at, normal, 0.08f, new Vector3(0.04f, 1.16f, 0.03f), q, frame, 0.4f);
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

        // A pane of glass with a room behind it, just in front of its frame (which stands 6 cm off the wall).
        static void Pane(Shapes.MeshBatch d, Vector3 at, Vector3 normal, Vector2 size, Quaternion q, Material glass) =>
            d.Add(Shapes.Cube, Matrix4x4.TRS(at + normal * 0.06f, q, new Vector3(size.x, size.y, 0.02f)), glass);

        static float Range(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
}
