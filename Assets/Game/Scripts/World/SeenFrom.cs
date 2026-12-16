using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// A far landmark that's only seen from its own city's corner of a map that mixes cities: in World Spots,
    /// Shanghai's far bank (its TV tower and towers across the water) isn't seen from Rio, Paris or anywhere else. It
    /// switches only while it's out of the camera's view, or when the camera jumps (a new spot, a replay's cut), so it
    /// never pops in or out in front of you.
    /// </summary>
    [DefaultExecutionOrder(1000)]   // after the camera has moved
    public class SeenFrom : MonoBehaviour
    {
        const float Jump = 15f;   // a camera move this far in one frame is a cut

        Rect area;   // x and z
        Renderer[] parts;
        Bounds bounds;
        bool shown = true, started;
        Vector3 lastCam;
        Camera cam;
        readonly Plane[] planes = new Plane[6];

        /// <summary>Shows everything under go only while the camera is in the area (x and z, in world space).</summary>
        public static SeenFrom Add(GameObject go, Rect area)
        {
            var s = go.AddComponent<SeenFrom>();
            s.area = area;
            return s;
        }

        /// <summary>Whether it's showing now (for tests).</summary>
        public bool Shown => shown;

        void Collect()
        {
            // after the map's static batching, which keeps the renderers (and their bounds) as they were
            parts = GetComponentsInChildren<Renderer>(true);
            bounds = new Bounds(transform.position, Vector3.zero);
            for (int i = 0; i < parts.Length; i++)
                if (i == 0) bounds = parts[i].bounds;
                else bounds.Encapsulate(parts[i].bounds);
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            if (parts == null) Collect();
            Vector3 p = cam.transform.position;
            bool want = area.Contains(new Vector2(p.x, p.z));
            bool jumped = !started || (p - lastCam).sqrMagnitude > Jump * Jump;
            started = true;
            lastCam = p;
            if (want == shown) return;
            if (!jumped)
            {
                GeometryUtility.CalculateFrustumPlanes(cam, planes);
                if (GeometryUtility.TestPlanesAABB(planes, bounds)) return;   // in view: wait until it isn't
            }
            shown = want;
            foreach (Renderer r in parts)
                if (r != null) r.enabled = want;
        }
    }
}
