using UnityEngine;

namespace FlickCity
{
    public enum SkaterState { Ground, Air, Grind, Bail }

    /// <summary>
    /// The skater's physics and state machine: rolling, pushing, carving, popping,
    /// flip tricks, spins, landing checks, quarter-pipe airs, grinds, manuals, grabs and bails.
    /// The body is a frictionless capsule that floats 0.22 m above the board so it only
    /// touches walls; the board follows the ground with two ray casts (front and back trucks).
    /// </summary>
    public class Skater : MonoBehaviour
    {
        [Header("Rolling")]
        public float pushBoost = 2.6f;
        public float maxPushSpeed = 10f;
        public float pushInterval = 0.5f;
        public float rollFriction = 0.18f;
        public float drag = 0.0035f;
        public float brakeDecel = 7f;
        public float turnRateSlow = 140f;
        public float turnRateFast = 70f;
        public float slopeGravity = 12f;
        public float autoCarve = 0.6f;

        [Header("Air")]
        public float airGravity = 20f;
        public float vertGravity = 15f;
        public float popSpeed = 6.3f;
        public float spinSpeed = 400f;

        [Header("Grinds and bails")]
        public float grindFriction = 0.9f;
        public float wallBailSpeed = 7f;
        public float maxLandingImpact = 17f;

        const int SkaterLayer = 2;   // "Ignore Raycast"
        const int WorldMask = ~(1 << SkaterLayer);

        public SkaterState State { get; private set; }
        public Vector3 TravelDirection { get; private set; } = Vector3.forward;
        public bool IsFakie => State == SkaterState.Ground ? speed < -0.05f : takeoffFakie;
        public string LastBailReason { get; private set; }

        public float Speed
        {
            get
            {
                if (State == SkaterState.Ground) return Mathf.Abs(speed);
                if (State == SkaterState.Grind) return grindSpeed;
                return body != null && !body.isKinematic ? body.linearVelocity.magnitude : 0f;
            }
        }

        /// <summary>What the camera should look at (the ragdoll while bailing).</summary>
        public Vector3 FocusPoint => State == SkaterState.Bail && ragdoll != null ? ragdoll.Center : transform.position;

        Rigidbody body;
        CapsuleCollider capsule;
        SkaterRig rig;
        SkateAudio sfx;
        SkateControls controls;
        ScoreKeeper score;
        Game game;
        readonly FlickStick stick = new FlickStick();

        // ground
        Vector3 forward = Vector3.forward, groundNormal = Vector3.up;
        float speed, pushTimer;
        bool pushQueued;
        bool manual, noseManual;
        float manualTime;

        // air
        Vector3 airUp = Vector3.up, airForward = Vector3.forward, takeoffNormal = Vector3.up;
        float airTime, airSpin, autoSpinLeft, autoSpinRate, autoSpinDir, landGrace;
        bool vertLaunch, takeoffFakie, flippedThisAir;

        // flip trick in progress
        TrickDef trick;
        bool trickActive;
        float trickTime;
        float TrickProgress => !trickActive || trick.Duration <= 0f ? 1f : trickTime / trick.Duration;

        // grab
        bool grabbing;
        int grabKind;

        // grind
        GrindRail rail;
        Vector3 railDir;
        float railS, grindSpeed, grindCooldown, grindYaw;
        bool grindSideways, grindFakie;
        string grindName = "";

        // bail
        float bailTimer;
        Ragdoll ragdoll;
        Vector3 safePos;
        float safeYaw, safeTimer;

        public void Init(Game g, SkateControls c, ScoreKeeper s)
        {
            game = g;
            controls = c;
            score = s;
            gameObject.layer = SkaterLayer;

            body = gameObject.AddComponent<Rigidbody>();
            body.mass = 70f;
            body.useGravity = false;
            body.freezeRotation = true;
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = 0.28f;
            capsule.height = 1.45f;
            capsule.center = new Vector3(0f, 0.22f + 0.725f, 0f);
            capsule.sharedMaterial = new PhysicsMaterial("Skater")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };

            rig = SkaterRig.Build(transform);
            sfx = gameObject.AddComponent<SkateAudio>();
        }

        public void Respawn(Vector3 pos, float yaw)
        {
            if (ragdoll != null)
            {
                Destroy(ragdoll.gameObject);
                ragdoll = null;
            }
            rig.gameObject.SetActive(true);
            rig.ResetPose();
            capsule.enabled = true;
            body.isKinematic = false;

            forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            groundNormal = Vector3.up;
            Quaternion rot = Quaternion.LookRotation(forward, Vector3.up);
            transform.SetPositionAndRotation(pos, rot);
            body.position = pos;
            body.rotation = rot;
            body.linearVelocity = Vector3.zero;

            speed = 0f;
            manual = grabbing = trickActive = false;
            rail = null;
            stick.Reset();
            State = SkaterState.Ground;
            TravelDirection = forward;
            safePos = pos;
            safeYaw = yaw;
            score.Clear();
            sfx.GrindStop();
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            float dt = Time.deltaTime;
            ControlFrame f = controls.Current;

            if (State == SkaterState.Bail)
            {
                bailTimer -= dt;
                if (bailTimer <= 0f || (bailTimer < 1.8f && f.AnyPress)) FinishBail();
                return;
            }
            if (f.PushPressed) pushQueued = true;

            bool fired = stick.Update(f.Flick, f.FlickActive, f.FlickReleased, dt, out TrickId id, out bool nollie);
            if (!fired && f.DirectTrick >= 0)
            {
                fired = true;
                id = (TrickId)f.DirectTrick;
                nollie = f.NollieKey;
            }
            if (fired) TryTrick(id, nollie);

            if (trickActive)
            {
                trickTime += dt;
                if (trickTime >= trick.Duration) trickActive = false;
            }
            if (manual) manualTime += dt;

            UpdateHolds(f);
            score.Tick(dt, State == SkaterState.Ground && !manual);
            UpdateRig(f, dt);
            sfx.Tick(dt, State == SkaterState.Ground, Mathf.Abs(speed), State == SkaterState.Grind, grindSpeed);

            if (transform.position.y < -30f) game.RespawnAtSpot();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            grindCooldown -= dt;
            switch (State)
            {
                case SkaterState.Ground: GroundStep(dt); break;
                case SkaterState.Air: AirStep(dt); break;
                case SkaterState.Grind: GrindStep(dt); break;
            }
        }

        // ------------------------------------------------------------------ ground

        bool SampleGround(Vector3 up, Vector3 fwd, float reach, out Vector3 point, out Vector3 normal)
        {
            point = Vector3.zero;
            normal = Vector3.zero;
            int hits = 0;
            Vector3 p = body.position;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 offset = fwd * (0.28f * i);
                if (Physics.Raycast(p + up * 0.5f + offset, -up, out RaycastHit h, 0.5f + reach, WorldMask,
                        QueryTriggerInteraction.Ignore) && Vector3.Dot(h.normal, up) > 0.35f)
                {
                    point += h.point - offset;
                    normal += h.normal;
                    hits++;
                }
            }
            if (hits == 0) return false;
            point /= hits;
            normal.Normalize();
            return true;
        }

        void GroundStep(float dt)
        {
            if (!SampleGround(groundNormal, forward, 0.45f, out Vector3 gp, out Vector3 n))
            {
                EnterAir(false, true);   // rolled off an edge or a ramp's lip
                return;
            }
            groundNormal = Vector3.Slerp(groundNormal, n, Mathf.Clamp01(dt * 25f)).normalized;
            forward = Vector3.ProjectOnPlane(forward, groundNormal).normalized;
            Vector3 right = Vector3.Cross(groundNormal, forward);
            ControlFrame f = controls.Current;
            float sp = Mathf.Abs(speed);
            float dirSign = speed < -0.05f ? -1f : 1f;

            // steering
            float turn = Mathf.Lerp(turnRateSlow, turnRateFast, Mathf.InverseLerp(2f, 12f, sp)) * (manual ? 0.5f : 1f);
            forward = Quaternion.AngleAxis(f.Steer.x * turn * dt, groundNormal) * forward;

            // gravity along the slope, and ramps turning you back downhill like a carve
            Vector3 g = Vector3.down * slopeGravity;
            speed += Vector3.Dot(g, forward) * dt;
            float lateral = Vector3.Dot(g, right);
            forward = (forward + right * (lateral / (Mathf.Max(sp, 1.5f) * dirSign)) * autoCarve * dt).normalized;

            // pushing
            pushTimer -= dt;
            bool wantPush = pushQueued || f.PushHeld;
            pushQueued = false;
            if (wantPush && !manual && pushTimer <= 0f && sp < maxPushSpeed && groundNormal.y > 0.8f)
            {
                speed += dirSign * pushBoost * (1f - 0.5f * sp / maxPushSpeed);
                pushTimer = pushInterval;
                rig.Push();
                sfx.Push();
            }

            // braking and rolling friction
            if (f.Brake) speed = Mathf.MoveTowards(speed, 0f, brakeDecel * dt);
            float loss = (rollFriction + drag * speed * speed + Mathf.Abs(f.Steer.x) * 0.25f) * dt;
            speed = Mathf.Clamp(Mathf.MoveTowards(speed, 0f, loss), -25f, 25f);

            // too slow on a steep wall: you fall off it
            if (groundNormal.y < 0.3f && Mathf.Abs(speed) < 2.5f)
            {
                EnterAir(false, false);
                return;
            }

            float dist = Vector3.Dot(body.position - gp, groundNormal);
            body.linearVelocity = forward * speed - groundNormal * Mathf.Clamp(dist / dt * 0.6f, -12f, 12f);
            body.MoveRotation(Quaternion.LookRotation(forward, groundNormal));
            TravelDirection = speed < -0.05f ? -forward : forward;

            // remember a safe flat spot to come back to after a bail
            if (groundNormal.y > 0.97f && !manual && Mathf.Abs(speed) < 12f)
            {
                safeTimer += dt;
                if (safeTimer > 0.75f)
                {
                    safeTimer = 0f;
                    safePos = body.position + Vector3.up * 0.05f;
                    safeYaw = Mathf.Atan2(TravelDirection.x, TravelDirection.z) * Mathf.Rad2Deg;
                }
            }
            else safeTimer = 0f;
        }

        void OnCollisionEnter(Collision c) => HandleContact(c, true);
        void OnCollisionStay(Collision c) => HandleContact(c, false);

        void HandleContact(Collision c, bool first)
        {
            if (State == SkaterState.Bail || State == SkaterState.Grind || c.contactCount == 0) return;
            ContactPoint cp = c.GetContact(0);
            Vector3 n = cp.normal;
            Vector3 mid = body.position + transform.up * 0.9f;
            if (Vector3.Dot(n, mid - cp.point) < 0f) n = -n;

            if (State == SkaterState.Ground)
            {
                if (Vector3.Dot(n, groundNormal) > 0.6f) return;   // floor-like, the rays handle it
                Vector3 move = forward * speed;
                float into = -Vector3.Dot(move, n);
                if (into <= 0.05f) return;
                if (first && into > wallBailSpeed)
                {
                    Bail("Ran into a wall");
                    return;
                }
                // slide along the wall
                Vector3 slide = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(move, n), groundNormal);
                float s = slide.magnitude * (first ? 0.85f : 0.98f);
                if (s > 0.3f)
                {
                    Vector3 dir = slide.normalized;
                    forward = speed >= 0f ? dir : -dir;
                    speed = Mathf.Sign(speed) * s;
                }
                else speed = 0f;
            }
            else if (State == SkaterState.Air)
            {
                if (n.y > 0.55f)
                {
                    if (landGrace <= 0f && Vector3.Dot(body.linearVelocity, n) < 0.5f) Land(cp.point, n);
                    return;
                }
                if (first && Mathf.Abs(Vector3.Dot(c.relativeVelocity, n)) > wallBailSpeed) Bail("Slammed into a wall");
            }
        }

        // ------------------------------------------------------------------ tricks

        void TryTrick(TrickId id, bool nollie)
        {
            TrickDef def = TrickBook.Get(id);
            switch (State)
            {
                case SkaterState.Ground:
                    PopFromGround(def, nollie);
                    break;
                case SkaterState.Grind:
                    PopFromGrind(def, nollie);
                    break;
                case SkaterState.Air:
                    // late flip: right after rolling off something, if you haven't flipped yet
                    if (!flippedThisAir && !grabbing && id != TrickId.Ollie && airTime < 0.45f) StartTrick(def, nollie);
                    break;
            }
        }

        void PopFromGround(TrickDef def, bool nollie)
        {
            EndManual();
            takeoffFakie = speed < -0.3f;
            body.linearVelocity = forward * speed + groundNormal * (popSpeed * def.Pop);
            EnterAir(true, true);
            StartTrick(def, nollie);
            sfx.Pop();
        }

        void PopFromGrind(TrickDef def, bool nollie)
        {
            Vector3 v = railDir * grindSpeed + Vector3.up * (popSpeed * def.Pop * 0.9f);
            bool fakie = grindFakie;
            EndGrind();
            body.linearVelocity = v;
            groundNormal = Vector3.up;
            takeoffFakie = fakie;
            EnterAir(true, false);
            StraightenAfterGrind(fakie);
            grindCooldown = 0.3f;
            StartTrick(def, nollie);
            sfx.Pop();
        }

        void StartTrick(TrickDef def, bool nollie)
        {
            trick = def;
            trickActive = def.Duration > 0f;
            trickTime = 0f;
            flippedThisAir = true;
            string prefix = nollie ? (takeoffFakie ? "Switch " : "Nollie ") : (takeoffFakie ? "Fakie " : "");
            float bonus = nollie && takeoffFakie ? 1.5f : nollie || takeoffFakie ? 1.25f : 1f;
            score.Add(prefix + def.Name, def.Points * bonus);
            rig.StartFlip(def.Flip, def.Shove, def.Duration, nollie);
        }

        // ------------------------------------------------------------------ air

        void EnterAir(bool popped, bool allowVert)
        {
            EndManual();
            if (!popped && State == SkaterState.Ground) takeoffFakie = speed < -0.3f;
            State = SkaterState.Air;
            airTime = 0f;
            airSpin = 0f;
            autoSpinLeft = 0f;
            flippedThisAir = false;
            landGrace = popped ? 0.08f : 0.05f;
            airUp = transform.up;
            airForward = transform.forward;
            takeoffNormal = groundNormal;

            Vector3 v = body.linearVelocity;
            vertLaunch = allowVert && groundNormal.y < 0.45f && v.y > 1f;
            if (vertLaunch)
            {
                // Off a quarter pipe: go straight up, turn around on the way, come back down the ramp.
                Vector3 nh = new Vector3(groundNormal.x, 0f, groundNormal.z).normalized;   // points back into the park
                Vector3 along = Vector3.Cross(Vector3.up, nh);                              // along the coping
                float tang = Vector3.Dot(v, along);
                float rise = new Vector2(v.y, Vector3.Dot(v, -nh)).magnitude;
                v = Vector3.up * (rise * 0.97f) + along * tang + nh * 0.25f;
                body.linearVelocity = v;
                float steer = controls.Current.Steer.x;
                autoSpinLeft = 180f;
                autoSpinDir = Mathf.Abs(steer) > 0.2f ? Mathf.Sign(steer) : (tang >= 0f ? 1f : -1f);
                autoSpinRate = 180f / Mathf.Max(0.3f, 2f * v.y / vertGravity * 0.7f);
            }
        }

        void AirStep(float dt)
        {
            airTime += dt;
            landGrace -= dt;
            pushQueued = false;
            ControlFrame f = controls.Current;

            Vector3 v = body.linearVelocity + Vector3.down * ((vertLaunch ? vertGravity : airGravity) * dt);
            body.linearVelocity = v;

            // spins: steer in the air (the automatic quarter-pipe 180 doesn't count)
            float spinIn = Mathf.Abs(f.Steer.x) > 0.15f ? f.Steer.x : 0f;
            float yaw = spinIn * spinSpeed * dt;
            airSpin += yaw;
            if (autoSpinLeft > 0f)
            {
                float a = Mathf.Min(autoSpinLeft, autoSpinRate * dt);
                autoSpinLeft -= a;
                yaw += a * autoSpinDir;
            }
            airForward = Quaternion.AngleAxis(yaw, airUp) * airForward;

            // level out, and line up with whatever we're about to land on
            Vector3 targetUp = vertLaunch ? takeoffNormal : Vector3.up;
            float blend = 2.5f;
            Vector3 probe = v.sqrMagnitude > 1f ? v.normalized : Vector3.down;
            if (Physics.SphereCast(body.position + airUp * 0.6f, 0.25f, probe, out RaycastHit hit, 3f, WorldMask,
                    QueryTriggerInteraction.Ignore) && (hit.normal.y > 0.25f || vertLaunch))
            {
                targetUp = hit.normal;
                blend = Mathf.Lerp(10f, 3f, hit.distance / 3f);
            }
            airUp = Vector3.Slerp(airUp, targetUp, Mathf.Clamp01(blend * dt)).normalized;
            Vector3 fw = Vector3.ProjectOnPlane(airForward, airUp);
            if (fw.sqrMagnitude < 1e-4f) fw = Vector3.ProjectOnPlane(transform.forward, airUp);
            airForward = fw.normalized;
            body.MoveRotation(Quaternion.LookRotation(airForward, airUp));

            Vector3 hv = new Vector3(v.x, 0f, v.z);
            if (hv.sqrMagnitude > 4f) TravelDirection = hv.normalized;

            if (grindCooldown <= 0f && TryStartGrind(v)) return;
            if (landGrace <= 0f) TryLand(v, dt);
        }

        void TryLand(Vector3 v, float dt)
        {
            if (vertLaunch && v.y > 0f) return;   // still going up the wall
            float reach = Mathf.Max(0.15f, -Vector3.Dot(v, airUp) * dt * 1.5f);
            if (SampleGround(airUp, airForward, reach, out Vector3 gp, out Vector3 n) && Vector3.Dot(v, n) < 0.5f)
            {
                Land(gp, n);
                return;
            }
            if (v.y < 0f && Physics.Raycast(body.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit h,
                    0.5f + Mathf.Max(0.15f, -v.y * dt * 1.5f), WorldMask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.3f)
                Land(h.point, h.normal);
        }

        void Land(Vector3 gp, Vector3 n)
        {
            Vector3 v = body.linearVelocity;
            float impact = -Vector3.Dot(v, n);
            if (trickActive && TrickProgress < 0.8f) { Bail("Didn't catch the " + trick.Name); return; }
            if (Vector3.Angle(airUp, n) > 55f) { Bail("Landed crooked"); return; }
            if (impact > maxLandingImpact) { Bail("Too big a drop"); return; }

            Vector3 vt = Vector3.ProjectOnPlane(v, n);
            Vector3 fwd = Vector3.ProjectOnPlane(airForward, n).normalized;
            float vm = vt.magnitude;
            if (vm > 1.2f)
            {
                float ang = Vector3.Angle(fwd, vt);
                if (ang <= 50f) { forward = vt / vm; speed = vm; }
                else if (ang >= 130f) { forward = -vt / vm; speed = -vm; }
                else { Bail("Landed sideways"); return; }
            }
            else
            {
                forward = fwd;
                speed = Vector3.Dot(vt, fwd);
            }
            speed *= Mathf.Clamp01(1f - 0.01f * impact);
            groundNormal = n;
            State = SkaterState.Ground;
            trickActive = false;
            rig.EndFlip();
            EndGrab();

            AddSpin();
            if (vertLaunch) score.Add("Air", 100f + 100f * airTime);
            else if (airTime > 1.1f) score.Add("Big Air", 80f * airTime);
            score.Landed();
            rig.Land(impact);
            sfx.Land(impact);

            body.linearVelocity = forward * speed;
            body.MoveRotation(Quaternion.LookRotation(forward, n));
            TravelDirection = speed < -0.05f ? -forward : forward;
        }

        void AddSpin()
        {
            float total = Mathf.Abs(airSpin);
            int k = Mathf.RoundToInt(total / 180f);
            if (k < 1 || Mathf.Abs(total - k * 180f) > 60f) return;
            int deg = k * 180;
            float pts = deg == 180 ? 200f : deg == 360 ? 450f : deg == 540 ? 750f : 1100f;
            // regular stance: turning left (counter-clockwise from above) is frontside
            score.Add((airSpin < 0f ? "FS " : "BS ") + deg, pts);
        }

        // ------------------------------------------------------------------ grinds

        bool TryStartGrind(Vector3 v)
        {
            Vector3 p = body.position;
            GrindRail best = null;
            float bestRank = float.MaxValue, bestS = 0f;
            foreach (GrindRail r in GrindRail.All)
            {
                Vector3 ab = r.B - r.A;
                float len = ab.magnitude;
                if (len < 0.5f) continue;
                Vector3 dir = ab / len;
                float s = Vector3.Dot(p - r.A, dir);
                if (s < 0.15f || s > len - 0.15f) continue;
                Vector3 off = p - (r.A + dir * s);
                float above = off.y;
                Vector3 flat = new Vector3(off.x, 0f, off.z);
                flat -= dir * Vector3.Dot(flat, dir);
                float lat = flat.magnitude;
                if (lat > 0.5f || above < -0.3f || above > 0.45f) continue;
                if (v.y > 2f && above < 0.05f) continue;   // still rising past it from below
                float along = Vector3.Dot(v, dir);
                if (Mathf.Abs(along) < 1.5f) continue;
                Vector3 vh = new Vector3(v.x, 0f, v.z);
                Vector3 dh = new Vector3(dir.x, 0f, dir.z);
                if (vh.sqrMagnitude > 0.5f && dh.sqrMagnitude > 0.01f && Vector3.Angle(vh, dh * Mathf.Sign(along)) > 60f) continue;
                float rank = lat + Mathf.Abs(above);
                if (rank < bestRank)
                {
                    bestRank = rank;
                    best = r;
                    bestS = s;
                }
            }
            if (best == null) return false;
            StartGrind(best, bestS, v);
            return true;
        }

        void StartGrind(GrindRail r, float s, Vector3 v)
        {
            if (trickActive && TrickProgress < 0.75f) { Bail("Landed on it mid-flip"); return; }
            trickActive = false;
            rig.EndFlip();
            EndGrab();
            AddSpin();

            rail = r;
            Vector3 dir = (r.B - r.A).normalized;
            float along = Vector3.Dot(v, dir);
            railDir = dir * Mathf.Sign(along);
            railS = s;
            grindSpeed = Mathf.Max(Mathf.Abs(along), 2f);

            // The board's angle to the rail picks the grind: straight = 50-50, sideways = boardslide.
            Vector3 bf = Vector3.ProjectOnPlane(airForward, Vector3.up);
            Vector3 rd = Vector3.ProjectOnPlane(railDir, Vector3.up);
            float rel = bf.sqrMagnitude > 0.01f && rd.sqrMagnitude > 0.01f ? Vector3.SignedAngle(rd, bf, Vector3.up) : 0f;
            float a = Mathf.Abs(rel);
            grindSideways = a > 45f && a < 135f;
            grindFakie = a >= 135f;
            grindYaw = grindSideways ? (rel > 0f ? 90f : -90f) : (grindFakie ? 180f : 0f);

            State = SkaterState.Grind;
            grindName = GrindName(stick.HoldZone);
            score.BeginHold(grindName, 100f, GrindRate(grindName));
            score.Landed();
            sfx.GrindStart();
        }

        void GrindStep(float dt)
        {
            if (rail == null)
            {
                ExitGrind(0.5f);
                return;
            }
            Vector3 ab = rail.B - rail.A;
            float len = ab.magnitude;
            Vector3 dirAB = ab / len;
            Vector3 target = rail.A + dirAB * Mathf.Clamp(railS, 0f, len);

            grindSpeed += Vector3.Dot(Vector3.down * slopeGravity, railDir) * dt;
            grindSpeed -= grindFriction * dt;
            if (grindSpeed < 0.5f)
            {
                ExitGrind(0.6f);
                return;
            }
            body.linearVelocity = railDir * grindSpeed + (target - body.position) * (0.5f / dt);
            railS += Vector3.Dot(railDir, dirAB) * grindSpeed * dt;

            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, railDir).normalized;
            Vector3 bf = Quaternion.AngleAxis(grindYaw, up) * railDir;
            body.MoveRotation(Quaternion.LookRotation(bf, up));
            Vector3 th = new Vector3(railDir.x, 0f, railDir.z);
            if (th.sqrMagnitude > 0.01f) TravelDirection = th.normalized;

            if (railS < -0.05f || railS > len + 0.05f) ExitGrind(0.8f);
        }

        void ExitGrind(float hop)
        {
            Vector3 v = railDir * grindSpeed + Vector3.up * hop;
            bool fakie = grindFakie;
            EndGrind();
            body.linearVelocity = v;
            groundNormal = Vector3.up;
            takeoffFakie = fakie;
            EnterAir(false, false);
            StraightenAfterGrind(fakie);
            grindCooldown = 0.35f;
        }

        // Come off a boardslide facing along your travel so the landing is clean.
        void StraightenAfterGrind(bool fakie)
        {
            Vector3 d = new Vector3(railDir.x, 0f, railDir.z);
            if (d.sqrMagnitude < 0.01f) return;
            airUp = Vector3.up;
            airForward = (fakie ? -d : d).normalized;
            body.MoveRotation(Quaternion.LookRotation(airForward, airUp));
        }

        void EndGrind()
        {
            if (State == SkaterState.Grind) score.EndHold();
            rail = null;
            sfx.GrindStop();
        }

        string GrindName(int hold)
        {
            if (grindSideways)
                return hold == FlickStick.S ? "Tailslide" : hold == FlickStick.N ? "Noseslide" : "Boardslide";
            string n = hold == FlickStick.S ? "5-0 Grind" : hold == FlickStick.N ? "Nosegrind" : "50-50 Grind";
            return grindFakie ? "Fakie " + n : n;
        }

        static float GrindRate(string name)
        {
            if (name.Contains("50-50")) return 120f;
            if (name.Contains("Boardslide")) return 150f;
            if (name.Contains("5-0")) return 170f;
            return 200f;
        }

        // ------------------------------------------------------------------ manuals and grabs

        void UpdateHolds(ControlFrame f)
        {
            int hold = stick.HoldZone;
            float mag = stick.Magnitude;
            switch (State)
            {
                case SkaterState.Ground:
                {
                    bool tail = (hold == FlickStick.S && mag < 0.78f) || f.ManualKey == 1;
                    bool nose = (hold == FlickStick.N && mag < 0.78f) || f.ManualKey == 2;
                    if ((tail || nose) && Mathf.Abs(speed) > 0.8f && groundNormal.y > 0.85f)
                    {
                        bool isNose = nose && !tail;
                        string name = isNose ? "Nose Manual" : "Manual";
                        float rate = isNose ? 170f : 140f;
                        if (!manual)
                        {
                            score.BeginHold(name, 50f, rate);
                            manualTime = 0f;
                        }
                        else if (isNose != noseManual) score.RenameHold(name, rate);
                        manual = true;
                        noseManual = isNose;
                    }
                    else EndManual();
                    break;
                }
                case SkaterState.Air:
                {
                    int g = f.GrabKey;
                    if (g == 0 && hold >= 0 && stick.HoldTime > 0.25f)
                        g = hold == FlickStick.E ? 1 : hold == FlickStick.W ? 2 : hold == FlickStick.S ? 3 : 4;
                    if (g != 0 && !trickActive && airTime > 0.1f)
                    {
                        string name = GrabName(g);
                        if (!grabbing) score.BeginHold(name, 150f, 300f);
                        else if (g != grabKind) score.RenameHold(name, 300f);
                        grabbing = true;
                        grabKind = g;
                    }
                    else EndGrab();
                    break;
                }
                case SkaterState.Grind:
                {
                    string name = GrindName(hold);
                    if (name != grindName)
                    {
                        grindName = name;
                        score.RenameHold(name, GrindRate(name));
                    }
                    break;
                }
            }
        }

        static string GrabName(int g) => g == 1 ? "Indy" : g == 2 ? "Melon" : g == 3 ? "Tail Grab" : "Nose Grab";

        void EndManual()
        {
            if (!manual) return;
            manual = false;
            if (manualTime < 0.35f) score.CancelHold();
            else score.EndHold();
        }

        void EndGrab()
        {
            if (!grabbing) return;
            grabbing = false;
            score.EndHold();
        }

        // ------------------------------------------------------------------ bails

        public void Bail(string reason)
        {
            if (State == SkaterState.Bail) return;
            Vector3 v = body.linearVelocity;
            if (State == SkaterState.Grind) sfx.GrindStop();
            rail = null;
            manual = grabbing = trickActive = false;
            score.Bail();
            State = SkaterState.Bail;
            LastBailReason = reason;
            bailTimer = 3.2f;
            rig.EndFlip();

            ragdoll = Ragdoll.Spawn(rig, v);
            rig.gameObject.SetActive(false);
            body.linearVelocity = Vector3.zero;
            body.isKinematic = true;
            capsule.enabled = false;
            sfx.Bail();
            game.OnBail(reason);
        }

        void FinishBail()
        {
            game.OnSlam(ragdoll != null ? ragdoll.SlamScore : 0);
            Respawn(safePos, safeYaw);
        }

        // ------------------------------------------------------------------ animation

        void UpdateRig(ControlFrame f, float dt)
        {
            var rs = new SkaterRig.RigState { ArmsOut = 0.15f };
            switch (State)
            {
                case SkaterState.Ground:
                {
                    bool windup = f.FlickActive && f.Flick.magnitude > 0.6f && Mathf.Abs(f.Flick.y) > 0.5f && !manual;
                    rs.Crouch = windup ? 0.75f : manual ? 0.2f : f.Brake ? 0.3f : 0.12f + Mathf.Clamp01(Mathf.Abs(speed) / 14f) * 0.2f;
                    rs.Lean = Mathf.Clamp(f.Steer.x * Mathf.Clamp01(Mathf.Abs(speed) / 4f), -1f, 1f) * (speed < -0.05f ? -1f : 1f);
                    rs.Manual = manual ? (noseManual ? 2 : 1) : 0;
                    rs.ArmsOut = manual ? 0.7f : 0.15f;
                    rs.Fakie = speed < -0.05f;
                    break;
                }
                case SkaterState.Air:
                    rs.Crouch = trickActive ? 0.85f : grabbing ? 1f : airTime < 0.15f ? 0.25f : 0.45f;
                    rs.Grab = grabbing ? grabKind : 0;
                    rs.ArmsOut = 0.45f;
                    rs.Fakie = takeoffFakie;
                    break;
                case SkaterState.Grind:
                    rs.Crouch = 0.35f;
                    rs.ArmsOut = 0.85f;
                    rs.Manual = grindName.Contains("5-0") || grindName.StartsWith("Tail") ? 1 : grindName.StartsWith("Nose") ? 2 : 0;
                    rs.Fakie = grindFakie;
                    break;
            }
            rig.Animate(dt, rs);
        }
    }
}
