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

        Camera cam;
        float yaw, yawVel, focusY, focusYVel;
        bool snapped;

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        public void Snap()
        {
            snapped = false;
        }

        void LateUpdate()
        {
            if (target == null) return;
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
    }
}
