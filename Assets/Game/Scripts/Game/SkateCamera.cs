using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Follow camera. "Low" is the console skate games' board cam: down near the board, close behind it, looking
    /// a little up at the rider through a wide lens (PostFX bends it a touch, like a fisheye), and it dips when
    /// you land. "High" is a classic chase camera. Both swing round behind the travel direction, keep clear of
    /// walls, and follow the ragdoll during bails.
    /// </summary>
    public class SkateCamera : MonoBehaviour
    {
        struct View
        {
            public float Height, Distance, LookHeight, LookAhead, Fov;
        }

        static readonly View Low = new View { Height = 0.6f, Distance = 2.3f, LookHeight = 0.85f, LookAhead = 1.4f, Fov = 72f };
        static readonly View High = new View { Height = 2.4f, Distance = 5.2f, LookHeight = 1.0f, LookAhead = 1.5f, Fov = 60f };
        const float MaxHorizontalFov = 112f;   // on wide phones the vertical view narrows so the sides don't stretch
        const int WorldMask = ~(1 << 2);

        public Skater target;
        public bool lowMode = true;

        /// <summary>The menu is up: circle the skater slowly, framed right of the menu, like a game's title screen.</summary>
        public bool attract;
        float attractAngle = 35f;

        /// <summary>The park editor is up and moves the camera itself.</summary>
        public bool editing;

        /// <summary>A replay is showing and moves the camera itself; it says whether its lens is the fisheye.</summary>
        public bool replaying, replayFisheye;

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
        SkaterState lastState;
        float lastY, fallSpeed, dip, dipVel;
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
            if (target == null || replaying) return;
            if (editing)
            {
                snapped = false;
                return;
            }
            if (showroom && target.Rig != null)
            {
                Showroom();
                return;
            }
            if (attract && target.Rig != null)
            {
                Attract();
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
                focusY = lastY = tp.y;
                yawVel = focusYVel = fallSpeed = dip = dipVel = 0f;
                lastState = target.State;
                snapped = true;
            }
            else if (target.State != SkaterState.Bail && travel.sqrMagnitude > 0.01f)
            {
                float want = Mathf.Atan2(travel.x, travel.z) * Mathf.Rad2Deg;
                float diff = Mathf.Abs(Mathf.DeltaAngle(yaw, want));
                float smooth = target.State == SkaterState.Air ? 0.5f : diff > 120f ? 0.6f : 0.22f;
                yaw = Mathf.SmoothDampAngle(yaw, want, ref yawVel, smooth);
            }
            // in the air the camera rises with the rider, so the whole body stays in the frame through a jump
            float ySmooth = target.State == SkaterState.Air ? 0.08f : target.State == SkaterState.Bail ? 0.3f : 0.08f;
            focusY = Mathf.SmoothDamp(focusY, tp.y, ref focusYVel, ySmooth);

            // Landing: the camera dips with the impact and springs back, like a filmer's knees.
            if (dt > 0f)
            {
                if (target.State == SkaterState.Air) fallSpeed = Mathf.Max(0f, (lastY - tp.y) / dt);
                if (lastState == SkaterState.Air && target.State == SkaterState.Ground)
                    dipVel -= Mathf.Min(fallSpeed, 8f) * 0.45f;
                dipVel += (-dip * 160f - dipVel * 16f) * dt;
                dip += dipVel * dt;
                lastState = target.State;
                lastY = tp.y;
            }

            Vector3 focus = new Vector3(tp.x, focusY, tp.z);
            Quaternion yr = Quaternion.Euler(0f, yaw, 0f);
            float dist = target.State == SkaterState.Bail ? v.Distance + 1.5f : v.Distance;
            Vector3 pivot = focus + Vector3.up * 1f;
            Vector3 desired = focus + yr * Vector3.back * dist + Vector3.up * (v.Height + dip);

            // don't go through walls
            Vector3 toCam = desired - pivot;
            float len = toCam.magnitude;
            if (len > 0.01f && Physics.SphereCast(pivot, 0.2f, toCam / len, out RaycastHit hit, len, WorldMask,
                    QueryTriggerInteraction.Ignore))
            {
                float keep = Mathf.Max(0.3f, hit.distance - 0.05f);
                // pushed in close: rise and look down over the rider's shoulder rather than into their back
                desired = pivot + toCam / len * keep + Vector3.up * ((1f - keep / len) * 1.2f);
            }

            transform.position = desired;
            Vector3 look = focus + Vector3.up * (v.LookHeight + dip * 0.5f) + yr * Vector3.forward * v.LookAhead;
            if ((look - desired).sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(look - desired, Vector3.up);
            if (cam != null)
            {
                float fov = Mathf.Min(v.Fov, VerticalFov(MaxHorizontalFov, cam.aspect));
                fov += Mathf.Clamp(target.Speed - 4.5f, 0f, 12f) * 0.6f;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, Mathf.Clamp01(dt * 3f));
            }
        }

        static float VerticalFov(float horizontal, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(horizontal * 0.5f * Mathf.Deg2Rad) / Mathf.Max(aspect, 0.1f)) * Mathf.Rad2Deg;

        // The menu: real time (the game may be paused), a slow circle round the rider at chest height.
        void Attract()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            attractAngle += dt * 7f;
            Vector3 point = target.Rig.FocusPoint(0) + Vector3.up * 0.25f;
            Vector3 facing = target.Rig.Facing;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.01f) facing = Vector3.forward;
            Vector3 dir = Quaternion.Euler(0f, attractAngle, 0f) * facing.normalized;
            Vector3 desired = point + dir * 4.4f + Vector3.up * 0.9f;
            Vector3 toCam = desired - point;
            float len = toCam.magnitude;
            if (Physics.SphereCast(point, 0.2f, toCam / len, out RaycastHit hit, len, WorldMask, QueryTriggerInteraction.Ignore))
                desired = point + toCam / len * Mathf.Max(0.8f, hit.distance - 0.05f);
            transform.position = desired;
            Vector3 fwd = (point - desired).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 look = point - right * (Vector3.Distance(point, desired) * 0.32f);
            transform.rotation = Quaternion.LookRotation(look - desired, Vector3.up);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 48f, Mathf.Clamp01(dt * 4f));
            snapped = false;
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
