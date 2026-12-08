using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>The pieces the park editor can place. Saved parks store these numbers, so new kinds go on the end.</summary>
    public enum PieceKind
    {
        Kicker, BigKicker, QuarterPipe, BigQuarter, Spine, Bank, Funbox, Ledge, TallLedge, Bench, ManualPad,
        FlatRail, LongRail, StairsRail, StairsHubba, Wall, QuarterCorner, QuarterRound,
    }

    /// <summary>
    /// Builds the park editor's pieces from code, the same way the city's own obstacles are built (Shapes and the
    /// CityBuilder helpers), at real sizes. Each piece stands on its own origin (y = 0 is its base) with ramps rising
    /// toward its local +Z, so a rider going +Z rides up them. Meshes are shared between copies of a piece.
    /// </summary>
    public static class ParkKit
    {
        public struct Info
        {
            public string Name, About;
        }

        public static readonly Info[] Catalogue =
        {
            new Info { Name = "Kicker", About = "0.4 m launch ramp" },
            new Info { Name = "Big kicker", About = "0.85 m launch ramp" },
            new Info { Name = "Quarter pipe", About = "1.4 m, with a deck" },
            new Info { Name = "Big quarter", About = "2.7 m, nearly vert" },
            new Info { Name = "Spine", About = "two quarters back to back" },
            new Info { Name = "Bank", About = "0.8 m bank and deck" },
            new Info { Name = "Funbox", About = "banks both ends, ledges" },
            new Info { Name = "Ledge", About = "4 m, 0.45 m high" },
            new Info { Name = "Tall ledge", About = "4 m, 0.8 m high" },
            new Info { Name = "Bench", About = "wooden, 2.4 m" },
            new Info { Name = "Manual pad", About = "4.5 m, grindable edges" },
            new Info { Name = "Flat rail", About = "4 m, 0.4 m high" },
            new Info { Name = "Long rail", About = "8 m, 0.38 m high" },
            new Info { Name = "Stairs + rail", About = "bank up, four stair, handrail" },
            new Info { Name = "Stairs + hubba", About = "bank up, four stair, hubba" },
            new Info { Name = "Wall", About = "6 m, for wall rides" },
            new Info { Name = "90° quarter", About = "1.4 m, turns a corner" },
            new Info { Name = "180° quarter", About = "1.4 m, a round end" },
        };

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => meshes.Clear();

        /// <summary>A new piece of the given kind under parent, at the parent's origin.</summary>
        public static ParkPiece Build(Transform parent, PieceKind kind)
        {
            var go = new GameObject(Catalogue[(int)kind].Name);
            go.transform.SetParent(parent, false);
            Transform t = go.transform;
            switch (kind)
            {
                case PieceKind.Kicker: Kicker(t, 2.2f, 3.0f, 30f); break;
                case PieceKind.BigKicker: Kicker(t, 2.6f, 4.0f, 38f); break;
                case PieceKind.QuarterPipe: Quarter(t, 4f, 2.0f, 72f, 1.5f); break;
                case PieceKind.BigQuarter: Quarter(t, 6f, 3.0f, 85f, 2.0f); break;
                case PieceKind.Spine: Spine(t); break;
                case PieceKind.Bank: Bank(t); break;
                case PieceKind.Funbox: Funbox(t); break;
                case PieceKind.Ledge: CityBuilder.Ledge(t, Vector3.zero, 0f, 4f, 0.5f, 0.45f, Palette.Concrete); break;
                case PieceKind.TallLedge: CityBuilder.Ledge(t, Vector3.zero, 0f, 4f, 0.6f, 0.8f, Palette.LightGranite); break;
                case PieceKind.Bench: CityBuilder.Bench(t, Vector3.zero, 0f); break;
                case PieceKind.ManualPad: ManualPad(t); break;
                case PieceKind.FlatRail: CityBuilder.FlatRail(t, new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 2f), 0.4f); break;
                case PieceKind.LongRail: CityBuilder.FlatRail(t, new Vector3(0f, 0f, -4f), new Vector3(0f, 0f, 4f), 0.38f); break;
                case PieceKind.StairsRail: Stairs(t, false); break;
                case PieceKind.StairsHubba: Stairs(t, true); break;
                case PieceKind.Wall: Shapes.Box(t, "Wall", new Vector3(0f, 1.2f, 0f), new Vector3(0.3f, 2.4f, 6f), Palette.Concrete); break;
                case PieceKind.QuarterCorner: ArcQuarter(t, 90f, 1.2f); break;
                case PieceKind.QuarterRound: ArcQuarter(t, 180f, 2.2f); break;
            }
            var piece = go.AddComponent<ParkPiece>();
            piece.Kind = kind;
            piece.Capture();
            return piece;
        }

        // ------------------------------------------------------------------ the pieces

        static Mesh QuarterMesh(float width, float radius, float angle)
        {
            string key = "qp " + width + " " + radius + " " + angle;
            if (meshes.TryGetValue(key, out Mesh m) && m != null) return m;
            m = Shapes.QuarterPipeMesh(width, radius, angle, Mathf.Max(6, Mathf.CeilToInt(angle / 5f)));
            meshes[key] = m;
            return m;
        }

        static Mesh WedgeMesh(float width, float length, float height)
        {
            string key = "wedge " + width + " " + length + " " + height;
            if (meshes.TryGetValue(key, out Mesh m) && m != null) return m;
            m = Shapes.WedgeMesh(width, length, height);
            meshes[key] = m;
            return m;
        }

        // A curved ramp rising toward local +Z from its bottom edge at pos (Shapes.QuarterPipe with a shared mesh).
        static void Curve(Transform t, Vector3 pos, float yaw, float width, float radius, float angle, float deck, bool coping)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Shapes.MeshObject(t, "Ramp", QuarterMesh(width, radius, angle), Palette.Ramp, pos, q);
            Shapes.QuarterPipeSize(radius, angle, out float topZ, out float topY);
            if (deck > 0f)
                Shapes.Box(t, "Deck", pos + q * new Vector3(0f, topY * 0.5f, topZ + deck * 0.5f), new Vector3(width, topY, deck), Palette.RampDeck, yaw);
            if (coping)
            {
                Vector3 a = pos + q * new Vector3(-width * 0.5f + 0.1f, topY, topZ), b = pos + q * new Vector3(width * 0.5f - 0.1f, topY, topZ);
                Shapes.Bar(t, "Coping", pos + q * new Vector3(-width * 0.5f, topY, topZ), pos + q * new Vector3(width * 0.5f, topY, topZ), 0.07f, Palette.Metal, false);
                GrindRail.Add(t, a + Vector3.up * 0.03f, b + Vector3.up * 0.03f, "Ledge");
            }
        }

        static void Kicker(Transform t, float width, float radius, float angle)
        {
            Shapes.QuarterPipeSize(radius, angle, out float topZ, out _);
            Curve(t, new Vector3(0f, 0f, -topZ * 0.5f), 0f, width, radius, angle, 0f, false);
        }

        static void Quarter(Transform t, float width, float radius, float angle, float deck)
        {
            Shapes.QuarterPipeSize(radius, angle, out float topZ, out _);
            Curve(t, new Vector3(0f, 0f, -(topZ + deck) * 0.5f), 0f, width, radius, angle, deck, true);
        }

        // The quarter pipe's own profile (so their ends meet it) bent round a centre through `turn` degrees, facing
        // the middle, with a curved deck behind and a coping of short grind lines that the grind carries on along. It
        // faces -Z like the other ramps (ridden toward +Z it's the middle of the curve you meet), and sits on its own
        // middle so it turns round that.
        static void ArcQuarter(Transform t, float turn, float baseRadius)
        {
            const float radius = 2.0f, angle = 72f, deck = 1.5f;
            Shapes.QuarterPipeSize(radius, angle, out float topZ, out float topY);
            float from = -turn * 0.5f, to = turn * 0.5f;
            float rc = baseRadius + topZ, ro = rc + deck;
            int arcSegs = Mathf.CeilToInt(turn / 5f);
            // the plan's extent: the arc's ends and its middle, inner and outer
            float minZ = Mathf.Min(baseRadius, baseRadius * Mathf.Cos(to * Mathf.Deg2Rad));
            Vector3 pos = new Vector3(0f, 0f, -(minZ + ro) * 0.5f);

            string key = "arc " + turn + " " + baseRadius;
            if (!meshes.TryGetValue(key, out Mesh ramp) || ramp == null)
                meshes[key] = ramp = Shapes.QuarterArcMesh(baseRadius, radius, angle, from, to, Mathf.Max(6, Mathf.CeilToInt(angle / 5f)), arcSegs);
            Shapes.MeshObject(t, "Ramp", ramp, Palette.Ramp, pos, Quaternion.identity);
            key = "arcdeck " + turn + " " + baseRadius;
            if (!meshes.TryGetValue(key, out Mesh top) || top == null)
                meshes[key] = top = Shapes.RingMesh(rc, ro, topY, from, to, arcSegs);
            Shapes.MeshObject(t, "Deck", top, Palette.RampDeck, pos + Vector3.up * topY, Quaternion.identity);

            int copings = Mathf.CeilToInt(turn / 15f);
            for (int i = 0; i < copings; i++)
            {
                float d0 = Mathf.Lerp(from, to, i / (float)copings), d1 = Mathf.Lerp(from, to, (i + 1) / (float)copings);
                Vector3 a = pos + Out(d0) * rc + Vector3.up * topY, b = pos + Out(d1) * rc + Vector3.up * topY;
                Shapes.Bar(t, "Coping", a, b, 0.07f, Palette.Metal, false);
                GrindRail.Add(t, a + Vector3.up * 0.03f, b + Vector3.up * 0.03f, "Ledge");
            }
        }

        static Vector3 Out(float deg) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), 0f, Mathf.Cos(deg * Mathf.Deg2Rad));

        static void Spine(Transform t)
        {
            const float width = 4f, radius = 1.8f, angle = 75f;
            Shapes.QuarterPipeSize(radius, angle, out float topZ, out float topY);
            Curve(t, new Vector3(0f, 0f, -topZ), 0f, width, radius, angle, 0f, false);
            Curve(t, new Vector3(0f, 0f, topZ), 180f, width, radius, angle, 0f, false);
            Shapes.Bar(t, "Coping", new Vector3(-width * 0.5f, topY, 0f), new Vector3(width * 0.5f, topY, 0f), 0.08f, Palette.Metal, false);
            GrindRail.Add(t, new Vector3(-width * 0.5f + 0.1f, topY + 0.04f, 0f), new Vector3(width * 0.5f - 0.1f, topY + 0.04f, 0f), "Ledge");
        }

        static void Bank(Transform t)
        {
            const float w = 3f, len = 2.4f, h = 0.8f, deck = 1.2f;
            float z0 = -(len + deck) * 0.5f;
            Shapes.MeshObject(t, "Bank", WedgeMesh(w, len, h), Palette.Ramp, new Vector3(0f, 0f, z0), Quaternion.identity);
            Shapes.Box(t, "Deck", new Vector3(0f, h * 0.5f, z0 + len + deck * 0.5f), new Vector3(w, h, deck), Palette.RampDeck);
            Vector3 a = new Vector3(-w * 0.5f + 0.1f, h, z0 + len + 0.04f), b = new Vector3(w * 0.5f - 0.1f, h, z0 + len + 0.04f);
            GrindRail.Add(t, a, b, "Ledge");
        }

        static void Funbox(Transform t)
        {
            const float w = 3f, h = 0.6f, top = 3f, bank = 2.2f;
            Shapes.Block(t, "Funbox", 0f, 0f, w, top, 0f, h, Palette.Ramp);
            Shapes.MeshObject(t, "Bank", WedgeMesh(w, bank, h), Palette.Ramp, new Vector3(0f, 0f, -top * 0.5f - bank), Quaternion.identity);
            Shapes.MeshObject(t, "Bank", WedgeMesh(w, bank, h), Palette.Ramp, new Vector3(0f, 0f, top * 0.5f + bank), Quaternion.Euler(0f, 180f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (w * 0.5f - 0.05f);
                GrindRail.Add(t, new Vector3(x, h, -top * 0.5f + 0.1f), new Vector3(x, h, top * 0.5f - 0.1f), "Ledge");
                Shapes.Box(t, "Edge", new Vector3(s * (w * 0.5f - 0.02f), h, 0f), new Vector3(0.06f, 0.06f, top), Palette.Metal, 0f, false, 0.6f);
            }
        }

        static void ManualPad(Transform t)
        {
            const float w = 2.2f, h = 0.22f, len = 4.5f;
            Shapes.Block(t, "Manual pad", 0f, 0f, w, len, 0f, h, Palette.Ramp);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (w * 0.5f - 0.08f);
                GrindRail.Add(t, new Vector3(x, h, -len * 0.5f + 0.1f), new Vector3(x, h, len * 0.5f - 0.1f), "Ledge");
                Shapes.Box(t, "Edge", new Vector3(s * (w * 0.5f - 0.02f), h, 0f), new Vector3(0.05f, 0.05f, len), Palette.Metal, 0f, false, 0.6f);
            }
        }

        // A bank up the back (+Z) to a platform, then four risers down toward -Z, with a handrail or a hubba ledge
        // down the right side. Ridden toward -Z: up the bank, across the top and down the set.
        static void Stairs(Transform t, bool hubba)
        {
            const float w = 3f, rise = 0.17f, run = 0.32f, h = rise * 4f, bank = 2.2f, top = 2f;
            const float shift = -0.9f;   // so the piece turns round about its middle
            float edge = -0.6f + shift;   // where the stairs start, at the top
            float topFar = edge + top;
            Shapes.MeshObject(t, "Bank", WedgeMesh(w, bank, h), Palette.Ramp, new Vector3(0f, 0f, topFar + bank), Quaternion.Euler(0f, 180f, 0f));
            Shapes.Box(t, "Platform", new Vector3(0f, h * 0.5f, edge + top * 0.5f), new Vector3(w, h, top), Palette.RampDeck);
            CityBuilder.Stairs(t, new Vector3(0f, h, edge), 0f, w, rise, run, 0f, Palette.Concrete);
            // the line through the nosings (the platform's edge, then each step's), down to where it meets the ground
            float slope = rise / run;
            float bottomZ = edge - run * 4f;
            if (!hubba)
            {
                Vector3 a = new Vector3(w * 0.5f + 0.15f, h + 0.7f + slope * 0.1f, edge + 0.1f);
                Vector3 b = new Vector3(w * 0.5f + 0.15f, 0.7f - slope * 0.2f, bottomZ - 0.2f);
                CityBuilder.Handrail(t, a, b, 0.7f);
            }
            else
            {
                const float hw = 0.5f, lh = 0.45f;
                float x = w * 0.5f + hw * 0.5f;
                // the flat part beside the platform, then the sloped part down beside the stairs
                Shapes.Box(t, "Hubba top", new Vector3(x, (h + lh) * 0.5f, edge + top * 0.5f), new Vector3(hw, h + lh, top), Palette.LightGranite);
                Vector3 a = new Vector3(x, h + lh, edge), b = new Vector3(x, lh - slope * 0.2f, bottomZ - 0.2f);
                Shapes.SlopedBox(t, "Hubba", a, b, hw, 1.4f, Palette.LightGranite);
                GrindRail.Add(t, new Vector3(x, h + lh, topFar - 0.1f), a, "Ledge");
                GrindRail.Add(t, a, b + (a - b).normalized * 0.1f, "Ledge");
            }
        }
    }

    /// <summary>One placed piece: what it is, how far it's been raised, and its grind lines in its own space (so they
    /// follow it when it moves or turns).</summary>
    public class ParkPiece : MonoBehaviour
    {
        public PieceKind Kind;
        public float Lift;
        GrindRail[] rails;
        Vector3[] localA, localB;

        public void Capture()
        {
            rails = GetComponentsInChildren<GrindRail>(true);
            localA = new Vector3[rails.Length];
            localB = new Vector3[rails.Length];
            for (int i = 0; i < rails.Length; i++)
            {
                localA[i] = transform.InverseTransformPoint(rails[i].A);
                localB[i] = transform.InverseTransformPoint(rails[i].B);
            }
        }

        /// <summary>Puts the grind lines back on the piece after it moved.</summary>
        public void SyncRails()
        {
            if (rails == null) return;
            for (int i = 0; i < rails.Length; i++)
            {
                if (rails[i] == null) continue;
                rails[i].A = transform.TransformPoint(localA[i]);
                rails[i].B = transform.TransformPoint(localB[i]);
            }
        }

        public int RailCount => rails != null ? rails.Length : 0;

        /// <summary>Everything the piece draws, in world space.</summary>
        public Bounds WorldBounds()
        {
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        public void SetLayer(int layer)
        {
            foreach (Transform c in GetComponentsInChildren<Transform>(true)) c.gameObject.layer = layer;
        }
    }
}
