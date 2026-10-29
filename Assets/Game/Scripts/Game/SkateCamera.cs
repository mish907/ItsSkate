using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Follow camera. "Low" is the console-style view: close to the board, low and wide.
    /// "High" is a classic chase camera. It swings round behind the travel direction,
    /// keeps clear of walls, and follows the ragdoll during bails.
    /// </summary>
    public class SkateCamera : MonoBehaviour
    {
        struct View
        {
            public float Height, Distance, LookHeight, LookAhead, Fov;
        }

        static readonly View Low = new View { Height = 0.85f, Distance = 2.7f, LookHeight = 0.75f, LookAhead = 2.5f, Fov = 76f };
        static readonly View High = new View { Height = 2.4f, Distance = 5.2f, LookHeight = 1.0f, LookAhead = 1.5f, Fov = 60f };
        const int WorldMask = ~(1 << 2);

        public Skater target;
        public bool lowMode = true;

        [Header("Customising")]
        public bool showroom;
        public int showFocus;          // a SkaterRig.FocusPoint
        public float orbit = 28f;      // degrees round from straight in front of the rider (dragged by the player)
        public float screenShift = 0.3f;   // pushes the rider toward the right of the screen, clear of the menu

        // how far back the camera sits for each focus: whole body, head, top, legs, shoes, board
        static readonly float[] ShowDistance = { 2.7f, 0.85f, 1.5f, 1.7f, 1.05f, 1.35f };
        static readonly float[] ShowHeight = { 0.15f, 0.02f, 0.05f, 0.1f, 0.22f, 0.15f };

        Camera cam;
        float yaw, yawVel, focusY, focusYVel;
        bool snapped;
        Vector3 showPoint, showPointVel;
        float showDist, showDistVel;
        bool showSnapped;

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        public void Snap()
        {
            snapped = false;
            showSnapped = false;
        }

        void LateUpdate()
        {
            if (target == null) return;
            if (showroom && target.Rig != null)
            {
                Showroom();
                return;
            }
            float dt = Time.deltaTime;
            Vector3 tp = target.FocusPoint;
            Vector3 travel = target.TravelDirection;
            travel.y = 0f;
            View v = lowMode ? Low : High;

            if (!snapped)
            {
                yaw = travel.sqrMagnitude > 0.01f ? Mathf.Atan2(travel.x, travel.z) * Mathf.Rad2Deg : 0f;
                focusY = tp.y;
                yawVel = focusYVel = 0f;
                snapped = true;
            }
            else if (target.State != SkaterState.Bail && travel.sqrMagnitude > 0.01f)
            {
                float want = Mathf.Atan2(travel.x, travel.z) * Mathf.Rad2Deg;
                float diff = Mathf.Abs(Mathf.DeltaAngle(yaw, want));
                float smooth = target.State == SkaterState.Air ? 0.5f : diff > 120f ? 0.6f : 0.22f;
                yaw = Mathf.SmoothDampAngle(yaw, want, ref yawVel, smooth);
            }
            float ySmooth = target.State == SkaterState.Air ? 0.25f : target.State == SkaterState.Bail ? 0.3f : 0.08f;
            focusY = Mathf.SmoothDamp(focusY, tp.y, ref focusYVel, ySmooth);

            Vector3 focus = new Vector3(tp.x, focusY, tp.z);
            Quaternion yr = Quaternion.Euler(0f, yaw, 0f);
            float dist = target.State == SkaterState.Bail ? v.Distance + 1.5f : v.Distance;
            Vector3 pivot = focus + Vector3.up * 1f;
            Vector3 desired = focus + yr * Vector3.back * dist + Vector3.up * v.Height;

            // don't go through walls
            Vector3 toCam = desired - pivot;
            float len = toCam.magnitude;
            if (len > 0.01f && Physics.SphereCast(pivot, 0.2f, toCam / len, out RaycastHit hit, len, WorldMask,
                    QueryTriggerInteraction.Ignore))
                desired = pivot + toCam / len * Mathf.Max(0.3f, hit.distance - 0.05f);

            transform.position = desired;
            Vector3 look = focus + Vector3.up * v.LookHeight + yr * Vector3.forward * v.LookAhead;
            if ((look - desired).sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(look - desired, Vector3.up);
            if (cam != null)
            {
                float fov = v.Fov + Mathf.Clamp(target.Speed - 6f, 0f, 12f) * 0.5f;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, Mathf.Clamp01(dt * 3f));
            }
        }

        // Customising: the game is paused, so this runs on real time. The camera circles the rider at the
        // height of whatever is being changed, and frames it right of centre.
        void Showroom()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            SkaterRig rig = target.Rig;
            int f = Mathf.Clamp(showFocus, 0, ShowDistance.Length - 1);
            Vector3 point = rig.FocusPoint(f);
            float dist = ShowDistance[f];
            if (!showSnapped)
            {
                showPoint = point;
                showDist = dist;
                showPointVel = Vector3.zero;
                showDistVel = 0f;
                showSnapped = true;
                snapped = false;
            }
            showPoint = Vector3.SmoothDamp(showPoint, point, ref showPointVel, 0.25f, Mathf.Infinity, dt);
            showDist = Mathf.SmoothDamp(showDist, dist, ref showDistVel, 0.25f, Mathf.Infinity, dt);

            Vector3 facing = rig.Facing;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.01f) facing = Vector3.forward;
            // a goofy rider is the mirror image, so the view round them mirrors too
            Vector3 dir = Quaternion.Euler(0f, rig.Goofy ? -orbit : orbit, 0f) * facing.normalized;
            Vector3 desired = showPoint + dir * showDist + Vector3.up * (ShowHeight[f] * showDist);

            // don't go through walls
            Vector3 toCam = desired - showPoint;
            float len = toCam.magnitude;
            if (len > 0.01f && Physics.SphereCast(showPoint, 0.12f, toCam / len, out RaycastHit hit, len, WorldMask,
                    QueryTriggerInteraction.Ignore))
                desired = showPoint + toCam / len * Mathf.Max(0.35f, hit.distance - 0.05f);

            transform.position = desired;
            Vector3 fwd = (showPoint - desired).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 look = showPoint - right * (Vector3.Distance(showPoint, desired) * screenShift);
            transform.rotation = Quaternion.LookRotation(look - desired, Vector3.up);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 42f, Mathf.Clamp01(dt * 6f));
        }
    }
}
