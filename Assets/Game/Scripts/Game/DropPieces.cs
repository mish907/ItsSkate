using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The DROP button (free ride): a park piece a few metres ahead of the rider, along the way they're rolling, to
    /// skate right there. Tapping it again within a few seconds changes that piece for the next kind (a kicker, a flat
    /// rail, a ledge, a manual pad, a big kicker), and after the last one takes it away. Up to four stay out (a fifth
    /// takes the oldest's place); they're cleared with a new spot or map, a lesson or a challenge. They stand under
    /// the map's root, so they go with it.
    /// </summary>
    public class DropPieces
    {
        static readonly PieceKind[] Cycle = { PieceKind.Kicker, PieceKind.FlatRail, PieceKind.Ledge, PieceKind.ManualPad, PieceKind.BigKicker };
        const int MaxPieces = 4;
        const float ChangeFor = 4f;   // seconds after a drop in which DROP changes that piece instead of adding one
        const int SolidMask = ~(1 << 2);   // everything but the skater ("Ignore Raycast")

        readonly List<ParkPiece> pieces = new List<ParkPiece>();
        static readonly Dictionary<PieceKind, Bounds> sizes = new Dictionary<PieceKind, Bounds>();
        Transform root;
        int kind;                  // which of Cycle the next drop is (the last one dropped)
        float droppedAt = -99f;
        Vector3 anchor, dir;       // where the last drop was measured from, and which way
        float ahead;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => sizes.Clear();

        public int Count
        {
            get
            {
                pieces.RemoveAll(p => p == null);
                return pieces.Count;
            }
        }

        public void Drop(Transform mapRoot, Skater s, Hud hud)
        {
            pieces.RemoveAll(p => p == null);
            if (root == null)
            {
                root = new GameObject("Dropped pieces").transform;
                root.SetParent(mapRoot, false);
            }

            // a second tap soon after: the next kind in the last one's place (after the last kind: gone)
            if (pieces.Count > 0 && Time.unscaledTime - droppedAt < ChangeFor)
            {
                Remove(pieces[pieces.Count - 1]);
                kind++;
                if (kind >= Cycle.Length)
                {
                    kind = 0;
                    droppedAt = -99f;
                    hud.Flash(Loc.T("Removed"), "", Color.white);
                    return;
                }
                if (Put(Cycle[kind])) Said(hud);
                else
                {
                    droppedAt = -99f;
                    hud.Flash(Loc.T("No room here"), Loc.T("try somewhere more open"), Color.white);
                }
                return;
            }

            if (s.State != SkaterState.Ground)
            {
                hud.Flash(Loc.T("Land first"), Loc.T("then drop a piece"), Color.white);
                return;
            }
            // along the way you're rolling (standing still: the way you face), far enough ahead to set up for it
            Vector3 d = s.Speed > 0.5f ? s.TravelDirection : s.transform.forward;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = Vector3.forward;
            dir = d.normalized;
            anchor = s.transform.position;
            ahead = Mathf.Clamp(4f + s.Speed * 1.1f, 4f, 12f);
            if (!Put(Cycle[kind]))
            {
                hud.Flash(Loc.T("No room here"), Loc.T("try somewhere more open"), Color.white);
                return;
            }
            if (pieces.Count > MaxPieces) Remove(pieces[0]);
            Said(hud);
        }

        public void Clear()
        {
            foreach (ParkPiece p in pieces) if (p != null) Remove(p, false);
            pieces.Clear();
            droppedAt = -99f;
        }

        void Said(Hud hud)
        {
            droppedAt = Time.unscaledTime;
            hud.Flash(Loc.T(ParkKit.Catalogue[(int)Cycle[kind]].Name), Loc.T("DROP again to change it"), Ui.Accent);
        }

        void Remove(ParkPiece p, bool fromList = true)
        {
            if (fromList) pieces.Remove(p);
            if (p == null) return;
            p.gameObject.SetActive(false);   // its colliders and grind lines go now, the object at the end of the frame
            Object.Destroy(p.gameObject);
        }

        // Its near end `ahead` metres from the anchor (or a little further, or nearer), on flat open ground.
        bool Put(PieceKind k)
        {
            Bounds size = Size(k);
            Quaternion q = Quaternion.LookRotation(dir, Vector3.up);
            foreach (float extra in new[] { 0f, 2f, 4f, -1.5f, 6f })
            {
                float d = Mathf.Max(3f, ahead + extra);
                Vector3 origin = anchor + dir * d - q * new Vector3(size.center.x, 0f, size.min.z);
                if (!Ground(origin, q, size, anchor.y, out float y)) continue;
                origin.y = y;
                if (Blocked(origin, q, size)) continue;
                ParkPiece p = ParkKit.Build(root, k);
                p.transform.SetPositionAndRotation(origin, q);
                p.SyncRails();
                Physics.SyncTransforms();
                pieces.Add(p);
                return true;
            }
            return false;
        }

        // the ground under its middle and corners: found, flat, and level to within 12 cm, near the rider's height
        static bool Ground(Vector3 origin, Quaternion q, Bounds size, float level, out float y)
        {
            y = float.MinValue;
            float lo = float.MaxValue;
            for (int i = 0; i < 5; i++)
            {
                float x = i == 0 ? size.center.x : (i % 2 == 0 ? size.max.x : size.min.x);
                float z = i == 0 ? size.center.z : (i < 3 ? size.max.z : size.min.z);
                Vector3 p = origin + q * new Vector3(x, 0f, z);
                if (!Physics.Raycast(new Vector3(p.x, level + 2.5f, p.z), Vector3.down, out RaycastHit hit, 6f, SolidMask, QueryTriggerInteraction.Ignore))
                    return false;
                if (hit.normal.y < 0.97f) return false;
                y = Mathf.Max(y, hit.point.y);
                lo = Mathf.Min(lo, hit.point.y);
            }
            return y - lo < 0.12f && Mathf.Abs(y - level) < 1f;
        }

        // anything solid where it would stand (from just above the ground up), or a roof right over it
        static bool Blocked(Vector3 origin, Quaternion q, Bounds size)
        {
            Vector3 half = new Vector3(size.extents.x + 0.15f, Mathf.Max(0.3f, size.extents.y), size.extents.z + 0.15f);
            Vector3 mid = origin + q * new Vector3(size.center.x, 0f, size.center.z) + Vector3.up * (0.12f + half.y);
            if (Physics.CheckBox(mid, half, q, SolidMask, QueryTriggerInteraction.Ignore)) return true;
            return Physics.Raycast(origin + Vector3.up * 0.3f, Vector3.up, 4f, SolidMask, QueryTriggerInteraction.Ignore);
        }

        // a piece's size round its own origin, turned to face +Z (built once and measured)
        static Bounds Size(PieceKind k)
        {
            if (sizes.TryGetValue(k, out Bounds b)) return b;
            var tmp = new GameObject("size");
            tmp.transform.position = new Vector3(0f, -500f, 0f);
            ParkPiece p = ParkKit.Build(tmp.transform, k);
            b = new Bounds(Vector3.zero, Vector3.one);
            bool first = true;
            foreach (Renderer r in p.GetComponentsInChildren<Renderer>())
            {
                if (first) b = r.bounds;
                else b.Encapsulate(r.bounds);
                first = false;
            }
            b.center -= tmp.transform.position;
            tmp.SetActive(false);
            Object.Destroy(tmp);
            sizes[k] = b;
            return b;
        }
    }
}
