using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    public enum SkaterState { Ground, Air, Grind, Bail, WallRide }

    /// <summary>What happened in one air, reported when it lands clean (for challenges, spot goals and the rival).</summary>
    public struct AirRecord
    {
        public bool HasTrick, HasLate;
        public TrickId Trick, Late;
        public bool Nollie;          // the trick stick's nollie flick (the other end popped)
        public bool Fakie, Switch;   // rolling backward / riding switch at take-off
        public int SpinDeg;          // the body spin rounded to 180s (0 none)
        public bool SpinFS;
        public int Grab;             // the last grab held (GrabBook kind, 0 none)
        public bool Popped;          // an ollie or trick, not just rolling off something
        public Vector3 Takeoff, Landing;
        public float Peak;           // highest the board got above where it took off, m
        public float Drop => Takeoff.y - Landing.y;
        public float Distance => new Vector2(Landing.x - Takeoff.x, Landing.z - Takeoff.z).magnitude;
        public string Name;          // the first trick as the combo names it ("Nollie Kickflip", "BS Flip")
    }

    /// <summary>
    /// The skater's physics and state machine: rolling, pushing, carving, powerslides, popping,
    /// flip tricks (and late flips), spins, landing checks, quarter-pipe airs, grinds and slides,
    /// wall rides, manuals, grabs and bails.
    /// Grinds and wall rides happen only when you mean them: the trick stick pushed out in the air, after the pop's
    /// own flick (toward the wall for a wall ride; for a grind, which way picks it). Coming down onto a rail
    /// without it, you hang up on it.
    /// The body is a frictionless capsule that floats 0.22 m above the board so it only
    /// touches walls; the board follows the ground with two ray casts (front and back trucks).
    /// </summary>
    public class Skater : MonoBehaviour
    {
        // Real-life scale: gravity is 9.81, a good ollie gets the wheels about half a metre up, pushing tops out about
        // 23 km/h, and the trucks can't turn tighter than about 2 m, or harder than the wheels grip.
        [Header("Rolling")]
        public float pushBoost = 1.9f;       // what a push from a standstill gives, m/s (less the faster you go)
        public float maxPushSpeed = 6.5f;    // pushing doesn't get you faster than this (hills do), unless you keep holding push
        public float pushInterval = 0.7f;
        // Holding push (the left thumb up, W): after sprintDelay the pushes come quicker and harder, and over sprintBuild
        // more seconds they carry you on up to sprintPushSpeed. Let go and it's back to ordinary pushing.
        public float sprintPushSpeed = 9f;   // about 32 km/h
        public float sprintDelay = 1f;
        public float sprintBuild = 3f;
        public float sprintInterval = 0.5f;
        public float rollFriction = 0.18f;
        public float drag = 0.0035f;
        public float brakeDecel = 3f;
        public float turnRadius = 1.9f;      // the tightest the trucks turn the board at full lean, m
        public float pivotRate = 70f;        // walking pace and slower, the back foot pivots the board round, deg/s
        public float maxCarveAccel = 6f;     // how hard the wheels grip sideways, m/s²: fast carves are wide
        public float leanSpeed = 5f;         // how quickly the board rolls onto its edge to turn
        public float slopeGravity = 9.81f;
        public float autoCarve = 0.6f;
        public float pumpAccel = 1.5f;       // holding push through a ramp's curve: pumping it, m/s²

        [Header("Powerslides")]
        public float powerslideSpeed = 4f;   // braking faster than this is a powerslide
        public float powerslideDecel = 5.5f;

        [Header("Primos")]
        public float primoDecel = 2.6f;      // the board on its edge scrapes along: it slows about this hard, m/s²
        public float primoStartSpeed = 1.2f; // slower than this it can't be started ...
        public float primoKeepSpeed = 0.6f;  // ... or held

        [Header("Air")]
        public float airGravity = 9.81f;
        public float vertGravity = 9.81f;
        public float popSpeed = 3.3f;        // a snappy ollie: the wheels go about 0.55 m up, 0.67 s in the air
        // Rolling up a ramp at least this fast (m/s upward), a lip the wheels can't follow over throws the board off it
        // (RampLip): a kicker launches you without an ollie. Slower, you roll over it.
        public float takeoffRise = 1.2f;
        public float takeoffSlack = 0.04f;   // m the ground ahead may fall below the board's flight before it counts
        public float latePop = 0.15f;        // s after flying off a lip that a pop still counts, off the lip
        public float weakPop = 0.8f;         // a lazy flick pops this much of a snappy one
        // Charging the pop: holding the tail down (the stick pulled back, a thumb resting on the board's tail; up or the
        // nose for a nollie) before the flick. A quick ollie's own pull-back doesn't charge; held chargeTime longer
        // than chargeStart it's fully charged and takes off chargeBoost faster: the wheels about 1 m up, not 0.55 m.
        public float chargeBoost = 0.35f;
        public float chargeStart = 0.15f;
        public float chargeTime = 0.85f;
        public float spinSpeed = 330f;       // held through a flat ollie's air that's about a 180; longer airs, more
        // A charged pop throws a harder spin too, the way a skater winds up for a 360: at a full charge spins go this much
        // faster, so the turn held through its longer air goes about all the way round (a quick ollie's is about a 180).
        public float spinCharge = 0.3f;
        public float spinAccel = 1500f;      // spins wind up instead of starting at full speed
        public float spinWindup = 0.5f;      // share of a spin you take off with if already steering hard
        public float spinDeadzone = 0.55f;   // steering less than this in the air (or carving into a pop) doesn't spin you
        public float lineUpRate = 140f;      // not spinning, the rider turns the board in line with the way they're going, deg/s
        public float lipStallSpeed = 1.5f;   // slower than this at a quarter's coping, the board stops there and rolls back in
        public float lipLook = 0.35f;        // how far ahead of the board's middle the lip is looked for, m
        public float spineCarry = 0.9f;      // over a spine's top, how fast the rider carries on toward its far side, m/s
        const float VertFace = 0.45f;       // a face steeper than this (its normal's y below it, about 63°) launches vert airs

        [Header("Grinds and bails")]
        public float wallBailSpeed = 7f;
        public float maxLandingImpact = 11f; // about a 6 m fall
        public float cleanLanding = 25f;     // the board this far off the way you're going still lands clean (it straightens)
        public float sideLanding = 60f;      // ... further than this you can't ride it out

        [Header("Wall rides")]
        public float wallReach = 0.75f;      // how near the board a wall has to be to get onto it, m
        public float wallMinSpeed = 2.5f;    // going along it at least this fast
        public float wallOffSpeed = 1.6f;    // slower than this the wheels can't hold it and you come off
        public float wallTilt = 70f;         // how far the board leans up onto the wall, degrees from flat
        public float wallKick = 22f;         // meeting it, the rider turns the board this far up it (the speed goes with it)

        // A manual or a grind has to be balanced (the HUD's balance meter). The balance runs -1 .. 1, 0 just right: off
        // centre it tips further by itself, bumps and wobbles push it about, both a little more each second held, and
        // the rider leans against them. Reaching an end, it's gone. Tuned so that a second or two holds with no help at
        // all (about 3.4 s on average for a 50-50, hardly ever under 1.5) and leaning against it keeps one going.
        [Header("Balance (manuals and grinds)")]
        public bool balanceOn = true;          // off: they hold as long as they're held (the rival's always do)
        public float balanceTip = 0.9f;        // how fast it tips further, per unit off centre (1/s²), at the start
        public float balanceTipGrow = 0.3f;    // ... and this much more for each second held, up to 8
        public float balanceWobble = 0.6f;     // the bumps and wobbles (smooth noise, 1/s²)
        public float balanceWobbleGrow = 0.12f;
        public float balanceLean = 3.2f;       // the rider leaning against it, at full (1/s²)
        public float balanceDamp = 1.6f;

        static int balanceLevel = -1;   // (read from the settings the first time it's wanted)

        /// <summary>
        /// Settings → Balance: 0 off (manuals and grinds hold as long as they're held, no meter), 1 easy, 2 normal,
        /// 3 hard. For everyone who balances (see balanceOn), player 2 too.
        /// </summary>
        public static int BalanceLevel
        {
            get
            {
                if (balanceLevel < 0) balanceLevel = Mathf.Clamp(PlayerPrefs.GetInt("balance", 2), 0, 3);
                return balanceLevel;
            }
            set
            {
                balanceLevel = Mathf.Clamp(value, 0, 3);
                PlayerPrefs.SetInt("balance", balanceLevel);
                PlayerPrefs.Save();
            }
        }

        public static string BalanceLevelName(int level) =>
            Loc.T(level <= 0 ? "OFF" : level == 1 ? "EASY" : level == 2 ? "NORMAL" : "HARD");

        // How much the tip and the wobble are scaled at each level. Easy: a hands-off 50-50 lasts about 5 s and any
        // leaning keeps anything going; hard: leaning well, a 50-50 lasts about 10 s, a bluntslide about 6.
        static float BalanceScale(int level) => level <= 1 ? 0.55f : level == 2 ? 1f : 1.45f;

        const int SkaterLayer = 2;   // "Ignore Raycast"

        /// <summary>A second skater (the rival or player 2): its bails and falls are its own, not the game's.</summary>
        public bool Npc { get; set; }

        /// <summary>How far to the side of a rail the board still locks onto it, m (Learn to skate's grind lesson gives a little more).</summary>
        public float grindReach = 0.5f;

        public event Action<AirRecord> AirLanded;
        public event Action<string> Bailed;
        public event Action<GrindRail> GrindStarted;
        /// <summary>The rail, the grind's name, and how far along it you went (m).</summary>
        public event Action<GrindRail, string, float> GrindEnded;
        /// <summary>A manual (or nose manual) held long enough to count: seconds, and where it started and ended.</summary>
        public event Action<float, Vector3, Vector3> ManualEnded;

        public bool InManual => manual;
        public bool InPrimo => primo;
        /// <summary>The balance meter to show: 0 none, 1 a manual (forward / back), 2 a grind (left / right).</summary>
        public int BalanceKind => !balancing ? 0 : State == SkaterState.Grind ? 2 : 1;
        /// <summary>-1 .. 1, 0 just right: in a manual + is the weight forward, on a rail + to the right of the way you're going.</summary>
        public float Balance => balance;
        /// <summary>How fast the balance is moving (per second; the Learn-to-skate coach leans against it).</summary>
        public float BalanceDrift => balanceVel;
        /// <summary>In a manual, the end that throws you if it tips that far (-1 back: a manual; +1 forward: a nose manual).
        /// Tipping the other way only puts the wheels down.</summary>
        public int BalanceFallSide => noseManual ? 1 : -1;
        /// <summary>How far the body has spun in this air, degrees (signed).</summary>
        public float AirSpin => airSpin;
        public float AirTime => State == SkaterState.Air ? airTime : 0f;
        public Vector3 Velocity => body != null ? body.linearVelocity : Vector3.zero;
        public ScoreKeeper Score => score;

        AirRecord rec;
        float grindStartS;
        Vector3 manualStart;
        const int WorldMask = ~(1 << SkaterLayer);

        public SkaterState State { get; private set; }
        public Vector3 TravelDirection { get; private set; } = Vector3.forward;
        public bool IsFakie => State == SkaterState.Ground ? speed < -0.05f : takeoffFakie;
        /// <summary>Riding switch: the other foot forward (the rig stands the other stance's way round).</summary>
        public bool IsSwitch => switchStance;
        public string LastBailReason { get; private set; }

        public float Speed
        {
            get
            {
                if (State == SkaterState.Ground) return Mathf.Abs(speed);
                if (State == SkaterState.Grind) return grindSpeed;
                if (State == SkaterState.WallRide) return wallVel.magnitude;
                return body != null && !body.isKinematic ? body.linearVelocity.magnitude : 0f;
            }
        }

        /// <summary>What the camera should look at (the ragdoll while bailing).</summary>
        public Vector3 FocusPoint => State == SkaterState.Bail && ragdoll != null ? ragdoll.Center : transform.position;

        public SkaterRig Rig => rig;
        public bool Goofy => rig != null && rig.Goofy;
        public SkateAudio Sfx => sfx;
        /// <summary>The ragdoll of a bail in progress, or null.</summary>
        public Ragdoll CurrentRagdoll => ragdoll;
        /// <summary>Goes up by one every time the skater is put somewhere new (the replay doesn't blend across that).</summary>
        public int Respawns { get; private set; }

        /// <summary>Every skater there is (you, a rival, a coach): the replay records them all.</summary>
        public static IReadOnlyList<Skater> All => all;
        static readonly List<Skater> all = new List<Skater>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAll() => all.Clear();

        void Awake() => all.Add(this);
        void OnDestroy() => all.Remove(this);

        /// <summary>0 skating; while customising, 1 standing beside the board, 2 standing on it (to show the stance).</summary>
        public int Showroom { get; private set; }

        // Frontside / backside: which way a turn, spin or slide goes for this rider. Regular rolling
        // forward, counter-clockwise from above (negative yaw) is frontside; goofy and fakie each flip it.
        bool IsFrontside(float yaw, bool fakie) => yaw * (Goofy ? -1f : 1f) * (fakie ? -1f : 1f) < 0f;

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
        float speed, pushTimer, lean;
        // a push in progress: once the foot is down the board gains pushTotal in all (pushLeft still to come) over
        // pushContact seconds, the shove building up, peaking mid-stroke and easing off as the leg straightens behind
        float pushClock = 9f, pushContact, pushLeft, pushTotal;
        Vector3 lastGroundNormal = Vector3.up;
        bool pumping;
        bool pushQueued, switchStance;
        float pushHeldTime;              // how long push has been held (sprinting)
        float windupHeld, windupGone = 9f;   // how long the tail has been held down for the pop, and since it was let go
        bool manual, noseManual;
        bool landedHolding;   // came down with the stick held back or up: straight into a manual, however far it's held
        float manualTime;
        // the balance in a manual or a grind (see balanceOn): where it is, how fast it's going, how long it's been held,
        // and how hard this manual or grind is to balance; the wobble eases from one random push to the next
        float balance, balanceVel, balanceTime, balanceHard = 1f;
        float wobbleFrom, wobbleTo, wobblePhase;
        bool balancing;
        bool manualDropped;   // the manual tipped forward onto all four wheels: not again until the thumb (key) lets go
        bool powersliding;
        float slideDir;
        // a primo: the board rolled onto its edge, the rider standing on the edge on top; side +1 the right, -1 the left
        // (the trick stick's way, as you look along the way you're rolling)
        bool primo;
        int primoSide;
        float primoTime;
        // the front foot stepped off onto the ground, the tail held down ready to pop: a no comply (a moment after
        // it's gone still counts: the thumbs don't leave the brake and the tail at quite the same time)
        bool footDown;
        float sinceFootDown = 9f;

        // air
        Vector3 airUp = Vector3.up, airForward = Vector3.forward, takeoffNormal = Vector3.up;
        Vector3 vertAlong = Vector3.right;   // along the coping, in a vert air
        float vertCurve;                     // the coping's curve, deg per metre along it (0 straight)
        float airTime, airSpin, spinVel, spinTop, autoSpinLeft, autoSpinRate, autoSpinDir, landGrace;
        float landIn = 9f;              // about how long until the wheels come down
        bool vertLaunch, takeoffFakie, poppedThisAir;
        bool rampLaunch;                // this air began by flying off a ramp's lip (RampLip), not popped
        int airTricks;                  // flip tricks done in this air
        TrickId firstTrick;
        int firstTrickPart = -1;
        string firstTrickPrefix = "";

        // flip trick in progress
        TrickDef trick;
        bool trickActive;
        float trickTime, sinceTrick = 9f;
        int trickPart = -1;
        string trickPrefix = "";
        float trickBonus = 1f;
        float TrickProgress => !trickActive || trick.Duration <= 0f ? 1f : trickTime / trick.Duration;

        // grab: the plain grab held and where on the stick (board) it's held; sliding from there tweaks it
        bool grabbing;
        int grabKind, grabPlain, grabZone = -1;

        // Body flips (backflip / frontflip): forward or back on the left thumb, the keys, or tilting the phone, pressed
        // fresh in the air with time to go round. The rider (and the board under them) turns end over end; land
        // anywhere but right way up and you slam.
        float bodyFlip;          // how far round, degrees (+ forward)
        int bodyFlipDir;         // +1 frontflip, -1 backflip, 0 none
        int bodyFlipTurns;       // whole turns started
        int bodyFlipPart = -1;
        bool bodyFlipArmed;
        public float bodyFlipRate = 540f;   // deg/s: a turn in two thirds of a second
        public float bodyFlipLead = 0.6f;   // it only starts with about this long left before the wheels come down

        // grind: the stick zone that picked it (pushing that way again gives its other version)
        int grindZone = -1;
        bool grindRearmed;
        bool pressRearmed;   // the trick board's middle let go since it was last pressed in this grind

        // grind
        GrindRail rail;
        Vector3 railDir;
        float railS, grindSpeed, grindCooldown, grindYaw;
        bool grindSideways, grindFakie, grindFS, tailOver;
        int nearSide = 1;
        float railSide = 1f;   // the side the rail was on as we came onto it: +1 our right, -1 our left
        Vector3 grindFrom;     // flat, from the rail toward where we came onto it from
        GrindId grind;
        string grindName = "";

        // Meaning to grind or ride a wall: the trick stick pushed out. A pop's own flick doesn't count, so after a pop
        // the stick has to be let go (or come back to the middle) before pushing it again.
        bool rideArmed = true;
        float rideClock, rideIntentAt = -9f;
        Vector2 rideDir;
        bool rideNear;   // a rail or wall close enough that the stick is for riding it, not late tricks or grabs
        bool RideIntent => rideClock - rideIntentAt < 0.2f;

        // wall ride
        Vector3 wallNormal = Vector3.forward, wallVel;
        float wallTime, wallCooldown;
        bool wallFakie;
        string wallName = "";

        // bail
        float bailTimer;
        Ragdoll ragdoll;
        Vector3 safePos;
        float safeYaw, safeTimer;

        public void Init(Game g, SkateControls c, ScoreKeeper s, SkaterLook look)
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

            rig = SkaterRig.Build(transform, look);
            sfx = gameObject.AddComponent<SkateAudio>();
        }

        /// <summary>Rebuilds the skater and board for a new look; the stance changes how tricks are named.</summary>
        public void ApplyLook(SkaterLook look) => rig.ApplyLook(look);

        /// <summary>Stops skating to be customised: standing still on flat ground.</summary>
        public void EnterShowroom()
        {
            bool flat = State == SkaterState.Ground && groundNormal.y > 0.97f;
            Vector3 d = TravelDirection;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Respawn(flat ? body.position : safePos, flat ? yaw : safeYaw);
            Showroom = 1;
        }

        public void SetShowroom(int mode) => Showroom = Mathf.Clamp(mode, 1, 2);

        /// <summary>
        /// Rolling straight off at a speed (negative rolls fakie), as if from a run-up: the computer rival uses it to
        /// roll in fakie, which you can't push into from a standstill.
        /// </summary>
        public void Launch(float spd)
        {
            if (State != SkaterState.Ground) return;
            speed = spd;
            body.linearVelocity = forward * speed;
            TravelDirection = speed < -0.05f ? -forward : forward;
        }

        public void ExitShowroom()
        {
            Showroom = 0;
            Respawn(body.position, Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg);
        }

        public void Respawn(Vector3 pos, float yaw)
        {
            if (ragdoll != null)
            {
                Destroy(ragdoll.gameObject);
                ragdoll = null;
            }
            Respawns++;
            rig.gameObject.SetActive(true);
            switchStance = false;
            rig.SetSwitch(false, false);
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

            speed = lean = spinVel = pushLeft = pushHeldTime = windupHeld = 0f;
            pushClock = 9f;
            manual = grabbing = trickActive = powersliding = landedHolding = primo = footDown = false;
            balancing = manualDropped = false;
            grabPlain = 0;
            grabZone = -1;
            bodyFlip = 0f;
            bodyFlipDir = bodyFlipTurns = 0;
            bodyFlipPart = -1;
            trickPart = firstTrickPart = -1;
            rail = null;
            rideArmed = true;
            rideIntentAt = -9f;
            wallCooldown = 0f;
            stick.Reset();
            State = SkaterState.Ground;
            TravelDirection = forward;
            safePos = pos;
            safeYaw = yaw;
            score.Clear();
            sfx.GrindStop();
            sfx.Powerslide(false);
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            float dt = Time.deltaTime;
            ControlFrame f = controls.Current;

            if (Showroom > 0)
            {
                // the game is paused while customising, so this runs on real time
                float udt = Time.unscaledDeltaTime;
                rig.Animate(udt, new SkaterRig.RigState
                {
                    Crouch = 0.1f, ArmsOut = 0.12f, Grind = -1, NearSide = 1, Rolling = true, Showroom = Showroom,
                });
                sfx.Tick(udt, true, 0f, false, 0f);
                return;
            }

            if (State == SkaterState.Bail)
            {
                bailTimer -= dt;
                if (bailTimer <= 0f || (bailTimer < 1.8f && f.AnyPress)) FinishBail();
                return;
            }
            // in a manual, up / forward is leaning onto the nose, not a push for later
            if (f.PushPressed && !manual) pushQueued = true;
            if (f.Switch) ToggleSwitch();
            UpdateRideIntent(f, dt);
            pushHeldTime = f.PushHeld ? pushHeldTime + dt : 0f;
            // The pop charges while the tail is held down on the ground, on the real clock (Trick Mode slows the game
            // while a thumb is on the board). It keeps a moment after the thumb leaves the tail: the flick is on its way.
            float rdt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (State == SkaterState.Ground && IsWindup(f)) { windupHeld += rdt; windupGone = 0f; }
            else if ((windupGone += rdt) > 0.4f) windupHeld = 0f;
            // Braking with the tail held down, the front foot steps off onto the ground instead of dragging (or kicking
            // the board out into a powerslide): popping from there is a no comply.
            footDown = State == SkaterState.Ground && f.Brake && IsWindup(f) && f.Flick.y < 0f && !powersliding && !primo;
            sinceFootDown = footDown ? 0f : sinceFootDown + rdt;

            stick.HeldPull = manual;
            stick.ReleaseOllie = !f.Board;
            FlickStick.Result r = stick.Update(f.Flick, f.FlickActive, f.FlickReleased, State == SkaterState.Air, dt);
            // in the air by a rail or a wall, the stick is for getting onto it, not for late tricks; holding a grab it's
            // for tweaking the grab
            bool stickFree = !(State == SkaterState.Air && (rideNear || grabbing));
            if (r.Fired && stickFree) TryTrick(r.Trick, r.Nollie, r.Power);
            else if (r.Upgraded && stickFree) UpgradeTrick(r.Trick);
            else if (f.DirectTrick >= 0) TryTrick((TrickId)f.DirectTrick, f.NollieKey, 1f);
            if (State == SkaterState.Air) UpdateBodyFlip(f, dt);

            sinceTrick += dt;
            if (trickActive)
            {
                trickTime += dt;
                if (trickTime >= trick.Duration) trickActive = false;
            }
            if (manual) manualTime += dt;
            if (primo) primoTime += dt;

            UpdateHolds(f);
            UpdateBalance(f, dt);
            if (State == SkaterState.Bail) return;
            score.Tick(dt, State == SkaterState.Ground && !manual && !powersliding && !primo);
            UpdateRig(f, dt);
            bool wall = State == SkaterState.WallRide;
            sfx.Tick(dt, State == SkaterState.Ground || wall, wall ? wallVel.magnitude : Mathf.Abs(speed), State == SkaterState.Grind,
                grindSpeed);

            if (transform.position.y < -30f)
            {
                if (Npc) Respawn(safePos, safeYaw);
                else game.RespawnAtSpot();
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            grindCooldown -= dt;
            wallCooldown -= dt;
            switch (State)
            {
                case SkaterState.Ground: GroundStep(dt); break;
                case SkaterState.Air: AirStep(dt); break;
                case SkaterState.Grind: GrindStep(dt); break;
                case SkaterState.WallRide: WallRideStep(dt); break;
            }
        }

        /// <summary>
        /// Trick Mode wants time slowed down: a finger on the trick board in the air, or drawing a move on it on the
        /// ground (not resting on it, not holding a manual).
        /// </summary>
        public bool TrickModeWanted
        {
            get
            {
                ControlFrame f = controls.Current;
                if (!f.Board || !f.FlickActive || Npc) return false;
                if (State == SkaterState.Air) return true;
                return State == SkaterState.Ground && !manual && stick.Magnitude > 0.3f && stick.HoldTime < 0.25f;
            }
        }

        // The trick stick pushed out (half way or more) counts as meaning to grind or ride a wall, for a moment after
        // too. Not straight after a pop: its flick is still going, so the stick has to come back first.
        void UpdateRideIntent(ControlFrame f, float dt)
        {
            rideClock += dt;
            float m = f.FlickActive ? Mathf.Min(1f, f.Flick.magnitude) : 0f;
            if (m < 0.3f) rideArmed = true;
            if (rideArmed && m >= 0.5f)
            {
                rideIntentAt = rideClock;
                rideDir = f.Flick / m;
            }
            else if (f.BoardPress)
            {
                // a finger pressed on the trick board's middle: both trucks on it (a 50-50, or a boardslide)
                rideIntentAt = rideClock;
                rideDir = Vector2.zero;
            }
        }

        // a pop's flick doesn't count as wanting to grind or ride a wall
        void Disarm()
        {
            rideArmed = false;
            rideIntentAt = -9f;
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
                if (GroundRay(p + up * 0.5f + offset, -up, 0.5f + reach, out RaycastHit h) && Vector3.Dot(h.normal, up) > 0.35f)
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

        // A ray for the ground that goes past rails and posts: the wheels can't roll along a thin bar.
        static bool GroundRay(Vector3 from, Vector3 dir, float dist, out RaycastHit hit)
        {
            for (int i = 0; i < 3; i++)
            {
                if (!Physics.Raycast(from, dir, out hit, dist, WorldMask, QueryTriggerInteraction.Ignore)) return false;
                if (!IsBar(hit.collider)) return true;
                float past = hit.distance + 0.12f;
                from += dir * past;
                dist -= past;
                if (dist <= 0f) break;
            }
            hit = default;
            return false;
        }

        // a rail, a post or a pole: a round collider a few centimetres across
        static bool IsBar(Collider c)
        {
            if (!(c is CapsuleCollider cap)) return false;
            Vector3 s = cap.transform.lossyScale;
            return cap.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)) < 0.08f;
        }

        void GroundStep(float dt)
        {
            // Going up a steep face to its lip: the wheels can't follow the edge round onto a deck (or over a spine),
            // so the board leaves here, still in front of the coping, for a vert air. Too slow to get above it, the
            // wheels stop at the coping and roll back in.
            if (AtLip(out Vector3 lipNormal))
            {
                if (Mathf.Abs(speed) >= lipStallSpeed)
                {
                    groundNormal = lipNormal;   // launch off the face's top, not the board's average of it
                    EnterAir(false, true);
                    return;
                }
                speed = 0f;
            }
            int lip = RampLip(dt, out Vector3 rampLip, out Vector3 faceAt, out Vector3 faceNormal);
            if (lip == 2)
            {
                // off at the lip's angle, as fast as you were rolling. The back of the board is still over the face
                // for a moment: it can't land back on it until it's past.
                Vector3 travel = speed >= 0f ? forward : -forward;
                groundNormal = rampLip;
                body.linearVelocity = Vector3.ProjectOnPlane(travel, rampLip).normalized * Mathf.Abs(speed);
                EnterAir(false, false);
                rampLaunch = true;
                landGrace = Mathf.Max(landGrace, 0.5f / Mathf.Max(Mathf.Abs(speed), 1f));
                return;
            }
            Vector3 gp, n;
            if (lip == 1)
            {
                gp = faceAt;   // the front of the board over the edge: on the back half's face
                n = faceNormal;
            }
            else if (!SampleGround(groundNormal, forward, 0.45f, out gp, out n))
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

            // Steering leans the board onto its edge and the trucks turn it: at full lean round a circle of turnRadius,
            // so the faster you go the faster it turns, until the wheels can't grip any harder and fast carves get
            // wide. The lean takes a moment to build. At walking pace and slower the board hardly turns on its trucks,
            // so the rider pivots it round on the back wheels instead.
            lean = Mathf.MoveTowards(lean, f.Steer.x, leanSpeed * dt);
            float turn = Mathf.Max(sp / turnRadius * Mathf.Rad2Deg, pivotRate * Mathf.Clamp01(1f - sp / 2f));
            turn = Mathf.Min(turn, maxCarveAccel / Mathf.Max(sp, 0.5f) * Mathf.Rad2Deg) * (manual ? 0.5f : 1f) * (powersliding || primo ? 0.3f : 1f);
            forward = Quaternion.AngleAxis(lean * turn * dt, groundNormal) * forward;

            // gravity along the slope, and ramps turning you back downhill like a carve
            Vector3 g = Vector3.down * slopeGravity;
            speed += Vector3.Dot(g, forward) * dt;
            float lateral = Vector3.Dot(g, right);
            forward = (forward + right * (lateral / (Mathf.Max(sp, 1.5f) * dirSign)) * autoCarve * dt).normalized;

            // Pushing: the foot touches down a moment after you push and speeds the board up while it's on the ground
            // (the rig keeps it planted there as the board rolls on): a long shove from a standstill, a quick dab when
            // you're already rolling fast.
            pushTimer -= dt;
            bool wantPush = pushQueued || f.PushHeld;
            pushQueued = false;
            // held a while, pushing goes on past the usual top speed (Sprint)
            float sprint = Sprint, pushCap = Mathf.Lerp(maxPushSpeed, sprintPushSpeed, sprint);
            if (wantPush && !manual && !powersliding && !primo && !footDown && pushTimer <= 0f && sp < pushCap && groundNormal.y > 0.8f)
            {
                pushLeft = dirSign * pushBoost * (1f - 0.5f * sp / pushCap);
                // as long as it takes the board to roll the leg's stroke, speeding up as it goes
                pushContact = Mathf.Clamp(SkaterRig.PushStroke * 0.95f / (sp + 0.5f * Mathf.Abs(pushLeft)), 0.12f, 0.36f);
                pushTotal = pushLeft;
                pushClock = 0f;
                pushTimer = Mathf.Max(Mathf.Lerp(pushInterval, sprintInterval, sprint), SkaterRig.PushReach + pushContact + 0.1f);
                rig.Push(pushContact);
            }
            // Pumping: through a ramp's curve the rider crouches and stands up against it, which gains speed going up
            // or coming down. It's how you get to the top of a ramp taller than pushing takes you. Crouching (the phone
            // tilted forward) pumps too.
            float curve = Vector3.Angle(lastGroundNormal, n) * Mathf.Deg2Rad / Mathf.Max(sp * dt, 0.002f);
            lastGroundNormal = n;
            pumping = (wantPush || f.Crouch) && !manual && !powersliding && !primo && curve > 0.1f && groundNormal.y < 0.97f;
            if (pumping) speed += dirSign * pumpAccel * dt;
            pushClock += dt;
            if (manual || powersliding || primo) pushLeft = 0f;
            if (pushLeft != 0f && pushClock >= SkaterRig.PushReach)
            {
                if (pushClock - dt < SkaterRig.PushReach) sfx.Push();   // the foot hits the ground
                // a half sine of force: what the shove has given by now, less what it had already
                float u = Mathf.Clamp01((pushClock - SkaterRig.PushReach) / pushContact);
                float a = u >= 1f ? pushLeft : pushTotal * 0.5f * (1f - Mathf.Cos(u * Mathf.PI)) - (pushTotal - pushLeft);
                if (Mathf.Abs(a) > Mathf.Abs(pushLeft)) a = pushLeft;
                speed += a;
                pushLeft -= a;
            }

            // Braking: drag a foot when slow; when fast, kick the board sideways into a powerslide. With the tail held
            // down the front foot steps off onto the ground instead (a no comply's), which slows you less.
            bool slide = f.Brake && !manual && !primo && !footDown && groundNormal.y > 0.8f && sp > (powersliding ? 1.2f : powerslideSpeed);
            if (slide && !powersliding) StartPowerslide(f.Steer.x);
            else if (!slide && powersliding) EndPowerslide();
            if (powersliding) speed = Mathf.MoveTowards(speed, 0f, powerslideDecel * dt);
            else if (primo) speed = Mathf.MoveTowards(speed, 0f, primoDecel * dt);
            else if (f.Brake && !manual) speed = Mathf.MoveTowards(speed, 0f, (footDown ? 0.5f : 1f) * brakeDecel * dt);   // (in a manual, down is leaning back)

            // rolling resistance, air drag and the scrub of carving
            float loss = (rollFriction + drag * speed * speed + Mathf.Abs(lean) * Mathf.Min(sp, 6f) * 0.05f) * dt;
            speed = Mathf.Clamp(Mathf.MoveTowards(speed, 0f, loss), -25f, 25f);

            // too slow going across a steep wall: you fall off it (going up or down it, you roll back down instead)
            if (groundNormal.y < 0.3f && Mathf.Abs(speed) < 2.5f && Mathf.Abs(forward.y) < 0.7f)
            {
                EnterAir(false, false);
                return;
            }

            float dist = Vector3.Dot(body.position - gp, groundNormal);
            body.linearVelocity = forward * speed - groundNormal * Mathf.Clamp(dist / dt * 0.6f, -12f, 12f);
            body.MoveRotation(Quaternion.LookRotation(forward, groundNormal));
            TravelDirection = speed < -0.05f ? -forward : forward;

            // remember a safe flat spot to come back to after a bail
            if (groundNormal.y > 0.97f && !manual && !primo && Mathf.Abs(speed) < 12f)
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

        // Rolling up a ramp too fast to follow its top over (a kicker's lip, the top edge of a bank or a funbox): past
        // the edge the ground falls away below where the board would go if it flew on, so following it would take the
        // wheels being pulled down harder than gravity can. A real board's front wheels go on over the edge in the air
        // while the back wheels carry on up the face, and it leaves at the lip at the lip's angle; so here:
        //   0: not that (too slow, not on a ramp, or steeper than a kicker: a quarter pipe's face, AtLip's): the
        //      ground as usual;
        //   1: the edge is under the front half of the board: ride the face on the back half (faceAt, faceNormal),
        //      the front hanging over, not dragged down after the edge by the ground probe's front ray;
        //   2: the middle of the board is at the edge: take off, at lipNormal's face.
        // Only on a real ramp: the back wheels and halfway to the middle on the same face, tilted up the way you're
        // going (a bevel or a bump that only tips the board doesn't count), and only going up it at a real speed, so a
        // slow roll goes over as before and rolling level or downhill off a kerb or a drop never counts. The probes go
        // down the face's normal from above it (as AtLip's do), so a ramp curving up ahead is met, not missed.
        int RampLip(float dt, out Vector3 lipNormal, out Vector3 faceAt, out Vector3 faceNormal)
        {
            lipNormal = faceNormal = groundNormal;
            faceAt = body.position;
            Vector3 n = groundNormal;
            if (n.y < RampFaceY) return 0;
            Vector3 travel = speed >= 0f ? forward : -forward;
            float sp = Mathf.Abs(speed);
            if (travel.y * sp < takeoffRise) return 0;
            Vector3 flat = new Vector3(travel.x, 0f, travel.z).normalized;
            Vector3 p = body.position;
            if (!RampFace(p, n, travel, flat, -0.28f, out RaycastHit back) || !RampFace(p, n, travel, flat, -0.14f, out RaycastHit mid)
                || Vector3.Angle(back.normal, mid.normal) > 12f)
                return 0;
            faceNormal = (back.normal + mid.normal).normalized;
            faceAt = mid.point + travel * 0.14f;
            lipNormal = mid.normal;
            float reach = 0.34f + sp * dt * 2f;   // a little past the front wheels, and the next frame or two of travel
            float onFace = -0.14f;
            for (float d = 0f; d <= reach; d += 0.06f)
            {
                if (FallsAway(p, n, travel, sp, d, out RaycastHit h))
                {
                    if (d > 0.06f + sp * dt) return 1;
                    // taking off: the face's angle right at its edge (a curved ramp is built of flat strips, the
                    // steepest the last), found between the last probe on it and the first past it
                    float a = onFace, b = d;
                    for (int i = 0; i < 4; i++)
                    {
                        float m = (a + b) * 0.5f;
                        if (FallsAway(p, n, travel, sp, m, out RaycastHit hm)) b = m;
                        else
                        {
                            a = m;
                            if (Vector3.Angle(hm.normal, back.normal) < 15f) lipNormal = hm.normal;
                        }
                    }
                    return 2;
                }
                onFace = d;
                if (Vector3.Angle(h.normal, back.normal) < 15f) lipNormal = h.normal;   // the face up to the edge
            }
            return 0;
        }

        // Past a ramp's edge `d` metres along the board: no ground under the board's flight from here, or the ground
        // further below it than takeoffSlack.
        bool FallsAway(Vector3 p, Vector3 n, Vector3 travel, float sp, float d, out RaycastHit h)
        {
            float t = d / sp;
            Vector3 fly = p + travel * d + Vector3.down * (0.5f * airGravity * t * t);
            return !GroundRay(p + n * 0.5f + travel * d, -n, 1.1f, out h) || Vector3.Dot(h.point - fly, n) < -takeoffSlack;
        }

        // A ramp's face `d` metres along the board: under it, no steeper than a kicker, tilted at least 8° up the way
        // you go.
        const float RampFaceY = 0.77f;   // about 40°: the big kicker's lip is 38°, a quarter pipe goes on to vertical
        static bool RampFace(Vector3 p, Vector3 n, Vector3 travel, Vector3 flat, float d, out RaycastHit h)
        {
            return GroundRay(p + n * 0.5f + travel * d, -n, 1.1f, out h) && h.normal.y >= RampFaceY && Vector3.Dot(h.normal, flat) < -0.14f;
        }

        // Riding up a ramp toward its lip: a little way ahead the surface turns sharply away (a deck, a spine's far side)
        // or ends. Looked for in steps up the face, so the face's own normal just below the lip comes back too: only a
        // lip at the top of a face steep enough for a vert air (the same test as EnterAir's) counts.
        bool AtLip(out Vector3 lipNormal)
        {
            lipNormal = groundNormal;
            if (groundNormal.y >= 0.8f) return false;
            Vector3 travel = speed >= 0f ? forward : -forward;
            if (travel.y < 0.3f) return false;
            Vector3 last = groundNormal;
            for (int i = 1; i <= 4; i++)
            {
                Vector3 from = body.position + groundNormal * 0.5f + travel * (lipLook * i / 4f);
                bool hit = GroundRay(from, -groundNormal, 0.8f, out RaycastHit h);
                if (!hit || Vector3.Angle(h.normal, last) > 30f)
                {
                    lipNormal = last;
                    return last.y < VertFace;
                }
                last = h.normal;
            }
            return false;
        }

        void StartPowerslide(float steer)
        {
            EndManual();
            powersliding = true;
            // steering left as you brake swings the board counter-clockwise: frontside for a regular rider
            slideDir = steer < -0.2f ? -1f : 1f;
            score.BeginHold(IsFrontside(slideDir, speed < -0.05f) ? "FS Powerslide" : "BS Powerslide", 60f, 120f);
            sfx.Powerslide(true);
        }

        void EndPowerslide()
        {
            if (!powersliding) return;
            powersliding = false;
            if (score.HoldSeconds < 0.3f) score.CancelHold();
            else score.EndHold();
            sfx.Powerslide(false);
        }

        /// <summary>
        /// Turns round to ride with the other foot forward (switch), or back again. Rolling forward, the rider hops
        /// and spins round on the board. Rolling fakie the feet are already the switch way round (and switch fakie
        /// the natural way), so the rider just turns to face the way they're going: the board's nose and tail swap.
        /// </summary>
        public void ToggleSwitch()
        {
            if (State != SkaterState.Ground || manual || powersliding || primo) return;
            bool back = speed < -0.05f;
            switchStance = !switchStance;
            pushLeft = 0f;   // the push stops (the rig takes the foot back)
            if (back)
            {
                forward = -forward;
                speed = -speed;
                Quaternion rot = Quaternion.LookRotation(forward, groundNormal);
                transform.rotation = rot;
                body.rotation = rot;
            }
            rig.SetSwitch(switchStance, !back);
        }

        void OnCollisionEnter(Collision c) => HandleContact(c, true);
        void OnCollisionStay(Collision c) => HandleContact(c, false);

        void HandleContact(Collision c, bool first)
        {
            if (State == SkaterState.Bail || State == SkaterState.Grind || State == SkaterState.WallRide || c.contactCount == 0) return;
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
                    Bail(Loc.T("Ran into a wall"));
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
                    // coming down onto a rail (not grinding it) you hang up on it; anything else you land on
                    if (IsBar(c.collider)) { if (Vector3.Dot(body.linearVelocity, n) < 0f) Bail(Loc.T("Hung up on the rail")); }
                    else if (landGrace <= 0f && Vector3.Dot(body.linearVelocity, n) < 0.5f)
                    {
                        if (DeckBehindLip(cp.point, n)) SlipOffDeck();
                        else Land(cp.point, n);
                    }
                    return;
                }
                if (first && Mathf.Abs(Vector3.Dot(c.relativeVelocity, n)) > wallBailSpeed) Bail(Loc.T("Slammed into a wall"));
            }
        }

        // ------------------------------------------------------------------ tricks

        void TryTrick(TrickId id, bool nollie, float power)
        {
            // a no comply needs the ground to step off onto
            if (id == TrickId.NoComply && State != SkaterState.Ground) id = TrickId.Ollie;
            // an ollie popped with the front foot down on the ground (braking with the tail held, or just braking going
            // slow enough not to powerslide) is a no comply. (The thumb coming up from the tail to flick passes halfway
            // back, which starts a manual for a frame: with the foot down a moment ago that isn't one.)
            ControlFrame f = controls.Current;
            if (id == TrickId.Ollie && !nollie && State == SkaterState.Ground && !primo
                && (sinceFootDown < 0.25f || (f.Brake && !powersliding && !manual)))
                id = TrickId.NoComply;
            TrickDef def = TrickBook.Get(id);
            switch (State)
            {
                case SkaterState.Ground:
                    PopFromGround(def, id, nollie, power);
                    break;
                case SkaterState.Grind:
                    PopFromGrind(def, id, nollie, power);
                    break;
                case SkaterState.WallRide:
                    PopFromWall(def, id, nollie, power);
                    break;
                case SkaterState.Air:
                    // A moment after flying off a ramp's lip (not popped yet): the pop still counts, off the lip
                    if (rampLaunch && !poppedThisAir && airTricks == 0 && !trickActive && airTime < latePop)
                    {
                        PopOffLip(def, id, nollie, power);
                        break;
                    }
                    // Late flips: flick again once the board has been caught. Flipping straight
                    // after rolling off something without popping is just a flip off a drop.
                    if (id == TrickId.Ollie || id == TrickId.NoComply || trickActive) break;
                    EndGrab();
                    StartTrick(def, id, false, poppedThisAir || airTricks > 0);
                    break;
            }
        }

        // Carrying the flick on right after it fired: the board has barely started, so swap in the bigger trick.
        void UpgradeTrick(TrickId id)
        {
            if (State != SkaterState.Air || sinceTrick > 0.35f || trickPart < 0) return;
            // a no comply's board is already on its way up to the foot that stepped off: nothing to carry it into
            if (trickPart == firstTrickPart && firstTrick == TrickId.NoComply) return;
            TrickDef def = TrickBook.Get(id);
            trick = def;
            trickActive = def.Duration > 0f;
            trickTime = sinceTrick;
            score.ReplacePart(trickPart, trickPrefix + def.Name, def.Points * trickBonus);
            if (trickPart == firstTrickPart)
            {
                firstTrick = id;
                rec.Trick = id;
                rec.Name = trickPrefix + def.Name;
            }
            else if (rec.HasLate) rec.Late = id;
            rig.UpgradeFlip(def.Flip, def.Shove, def.Wrap, def.Duration, sinceTrick);
        }

        float PopHeight(TrickDef def, float power) => popSpeed * def.Pop * Mathf.Lerp(weakPop, 1f, power);

        /// <summary>The tail held down ready to pop (the stick pulled right back, or up for a nollie), not in a manual.</summary>
        bool IsWindup(ControlFrame f) => f.FlickActive && f.Flick.magnitude > 0.6f && Mathf.Abs(f.Flick.y) > 0.5f && !manual;

        /// <summary>How charged the next pop is, 0 (a quick ollie) .. 1 (the tail held about a second): the HUD's meter.</summary>
        public float PopCharge => State == SkaterState.Ground ? Mathf.Clamp01((windupHeld - chargeStart) / chargeTime) : 0f;

        /// <summary>How far holding push has gone past ordinary pushing, 0 .. 1 (sprintPushSpeed).</summary>
        public float Sprint => Mathf.Clamp01((pushHeldTime - sprintDelay) / sprintBuild);

        void PopFromGround(TrickDef def, TrickId id, bool nollie, float power)
        {
            EndManual();
            EndPrimo();
            EndPowerslide();
            // popping in the middle of a push: a foot that was already pushing gives the rest of its shove at once
            if (pushClock >= SkaterRig.PushReach) speed += pushLeft;
            pushLeft = 0f;
            takeoffFakie = speed < -0.3f;
            // the tail held down a while first pops higher
            float charge = PopCharge;
            windupHeld = 0f;
            body.linearVelocity = forward * speed + groundNormal * (PopHeight(def, power) * (1f + chargeBoost * charge));
            EnterAir(true, true);
            Disarm();
            // a charged pop spins faster (about a 360 at a full charge with the turn held); steering hard as you pop,
            // you take off with some of it wound up (a gentle carve doesn't)
            spinTop = spinSpeed * (1f + spinCharge * charge);
            spinVel = SpinInput(controls.Current.Steer.x) * spinTop * spinWindup;
            StartTrick(def, id, nollie, false);
            sfx.Pop();
        }

        // Popped just after the board flew off a ramp's lip by itself (latePop): the same pop as from the ground, off
        // the lip's face, so pressing a moment late on a kicker doesn't lose it.
        void PopOffLip(TrickDef def, TrickId id, bool nollie, float power)
        {
            float charge = Mathf.Clamp01((windupHeld - chargeStart) / chargeTime);
            windupHeld = 0f;
            body.linearVelocity += takeoffNormal * (PopHeight(def, power) * (1f + chargeBoost * charge));
            rampLaunch = false;
            poppedThisAir = true;
            rec.Popped = true;
            landGrace = Mathf.Max(landGrace, 0.08f);
            Disarm();
            spinTop = spinSpeed * (1f + spinCharge * charge);
            spinVel = SpinInput(controls.Current.Steer.x) * spinTop * spinWindup;
            StartTrick(def, id, nollie, false);
            sfx.Pop();
        }

        void PopFromGrind(TrickDef def, TrickId id, bool nollie, float power)
        {
            // popping off, you jump out to the side you came from, so you come down beside it (not back on it)
            Vector3 v = railDir * grindSpeed + Vector3.up * (PopHeight(def, power) * 0.9f) + grindFrom * 1.3f;
            bool fakie = grindFakie;
            EndGrind();
            body.linearVelocity = v;
            groundNormal = Vector3.up;
            takeoffFakie = fakie;
            EnterAir(true, false);
            StraightenAfterGrind(fakie);
            grindCooldown = 0.3f;
            Disarm();
            StartTrick(def, id, nollie, false);
            sfx.Pop();
        }

        void StartTrick(TrickDef def, TrickId id, bool nollie, bool late)
        {
            trick = def;
            trickActive = def.Duration > 0f;
            trickTime = 0f;
            sinceTrick = 0f;
            airTricks++;
            if (late)
            {
                trickPrefix = "Late ";
                trickBonus = 1.3f;
            }
            else
            {
                // Named for which foot pops which end: the usual back foot on the end at the back is plain, the front
                // foot on the end in front a nollie, the back foot on the end in front fakie, the front foot on the end
                // at the back switch. Riding switch the feet are the other way round.
                bool otherFoot = nollie != switchStance, leading = nollie != takeoffFakie;
                trickPrefix = otherFoot ? (leading ? "Nollie " : "Switch ") : (leading ? "Fakie " : "");
                trickBonus = otherFoot && !leading ? 1.5f : otherFoot || leading ? 1.25f : 1f;
            }
            trickPart = score.Add(trickPrefix + def.Name, def.Points * trickBonus);
            if (late)
            {
                rec.HasLate = true;
                rec.Late = id;
            }
            else if (!rec.HasTrick)
            {
                rec.HasTrick = true;
                rec.Trick = id;
                rec.Nollie = nollie;
                rec.Name = trickPrefix + def.Name;
            }
            if (airTricks == 1)
            {
                firstTrick = id;
                firstTrickPart = trickPart;
                firstTrickPrefix = trickPrefix;
            }
            rig.StartFlip(def.Flip, def.Shove, def.Wrap, def.Duration, nollie, !late);
            if (id == TrickId.NoComply) rig.StartNoComply();
            if (def.Duration > 0f) sfx.Flick();
        }

        // ------------------------------------------------------------------ air

        void EnterAir(bool popped, bool allowVert)
        {
            EndManual();
            EndPrimo();
            EndPowerslide();
            if (!popped && State == SkaterState.Ground) takeoffFakie = speed < -0.3f;
            State = SkaterState.Air;
            pushLeft = 0f;
            rideNear = false;
            landIn = 9f;
            airTime = 0f;
            airSpin = 0f;
            spinVel = 0f;
            spinTop = spinSpeed;
            autoSpinLeft = 0f;
            airTricks = 0;
            trickPart = firstTrickPart = -1;
            poppedThisAir = popped;
            rampLaunch = false;   // (RampLip's take-off sets it after)
            landGrace = popped ? 0.08f : 0.05f;
            bodyFlip = 0f;
            bodyFlipDir = bodyFlipTurns = 0;
            bodyFlipPart = -1;
            // forward or back already held as you take off (pushing, braking) doesn't flip you: let go first
            bodyFlipArmed = Mathf.Abs(FlipInput(controls.Current)) < 0.35f;
            airUp = transform.up;
            airForward = transform.forward;
            takeoffNormal = groundNormal;
            rec = new AirRecord
            {
                Fakie = takeoffFakie, Switch = switchStance, Popped = popped, Takeoff = body.position, Name = "",
            };

            Vector3 v = body.linearVelocity;
            vertCurve = 0f;
            vertLaunch = allowVert && groundNormal.y < VertFace && v.y > 1f;
            if (vertLaunch)
            {
                // Off a quarter pipe: go straight up, turn around on the way, come back down the ramp.
                Vector3 nh = new Vector3(groundNormal.x, 0f, groundNormal.z).normalized;   // points back into the park
                Vector3 along = Vector3.Cross(Vector3.up, nh);                              // along the coping
                float tang = Vector3.Dot(v, along);
                float rise = new Vector2(v.y, Vector3.Dot(v, -nh)).magnitude;
                // Over a spine (the far side falls away from you just past the top), carry on over and come down it
                // facing the same way, the board pitching over the top. Anything else, come back down the same ramp.
                if (SpineBeyond(nh, out Vector3 farNormal))
                {
                    v = Vector3.up * (rise * 0.95f) + along * tang - nh * spineCarry;
                    takeoffNormal = farNormal;
                }
                else
                {
                    // The board turns round in the air from the way it went up the face to the way it'll come down
                    // it: straight up and down, a 180; carving up at an angle, less (it comes down at the same angle
                    // the other side of straight down). Steering the other way takes it the long way round.
                    Vector3 n = groundNormal;
                    Vector3 upFace = Vector3.ProjectOnPlane(Vector3.up, n).normalized;
                    Vector3 vin = Vector3.ProjectOnPlane(body.linearVelocity, n);
                    float vUp = Vector3.Dot(vin, upFace);
                    Vector3 vout = vin - upFace * (2f * vUp);
                    float steer = controls.Current.Steer.x;
                    float turn;
                    if (Mathf.Abs(tang) < 0.3f || vin.sqrMagnitude < 0.01f)
                        turn = 180f * (Mathf.Abs(steer) > 0.2f ? Mathf.Sign(steer) : (tang >= 0f ? 1f : -1f));
                    else
                    {
                        turn = Vector3.SignedAngle(vin, vout, n);
                        if (Mathf.Abs(steer) > 0.2f && Mathf.Sign(steer) != Mathf.Sign(turn)) turn -= Mathf.Sign(turn) * 360f;
                    }
                    v = Vector3.up * (rise * 0.97f) + along * tang + nh * 0.25f;
                    vertAlong = along;
                    vertCurve = CopingCurve(along);
                    autoSpinLeft = Mathf.Abs(turn);
                    autoSpinDir = Mathf.Sign(turn);
                    autoSpinRate = autoSpinLeft / Mathf.Max(0.3f, 2f * v.y / vertGravity * 0.7f);
                }
                body.linearVelocity = v;
            }
        }

        // How fast a curved ramp (a bowl's corner, a round end) turns along its coping, degrees per metre (signed, as a
        // yaw going along `along`): from the face's normal half a metre either side. 0 on a straight one, or at an end.
        float CopingCurve(Vector3 along)
        {
            Vector3 n = groundNormal;
            Vector3 down = -Vector3.ProjectOnPlane(Vector3.up, n).normalized * 0.3f;
            if (!GroundRay(body.position + n * 0.5f + down - along * 0.5f, -n, 1f, out RaycastHit a)) return 0f;
            if (!GroundRay(body.position + n * 0.5f + down + along * 0.5f, -n, 1f, out RaycastHit b)) return 0f;
            Vector3 ha = Flat(a.normal), hb = Flat(b.normal);
            if (ha.sqrMagnitude < 0.25f || hb.sqrMagnitude < 0.25f) return 0f;
            float turn = Vector3.SignedAngle(ha, hb, Vector3.up);
            return Mathf.Abs(turn) < 2f || Mathf.Abs(turn) > 45f ? 0f : turn;
        }

        // Just past the top, a steep face going down the other way: a spine's far side (nh points back where we came from).
        bool SpineBeyond(Vector3 nh, out Vector3 farNormal)
        {
            farNormal = Vector3.up;
            Vector3 from = body.position + Vector3.up * 0.8f - nh * 0.7f;
            if (!GroundRay(from, Vector3.down, 3f, out RaycastHit h)) return false;
            Vector3 fh = new Vector3(h.normal.x, 0f, h.normal.z);
            if (fh.magnitude < 0.2f || Vector3.Dot(fh.normalized, -nh) < 0.7f) return false;
            farNormal = h.normal;
            return true;
        }

        void AirStep(float dt)
        {
            airTime += dt;
            rec.Peak = Mathf.Max(rec.Peak, body.position.y - rec.Takeoff.y);
            landGrace -= dt;
            pushQueued = false;
            ControlFrame f = controls.Current;

            Vector3 v = body.linearVelocity + Vector3.down * ((vertLaunch ? vertGravity : airGravity) * dt);
            if (vertLaunch && vertCurve != 0f)
            {
                // A vert air on a curved ramp follows the coping round, so carving along it you come back down onto it
                // (the way a bowl rider steers an air round a corner).
                Quaternion q = Quaternion.AngleAxis(vertCurve * Vector3.Dot(v, vertAlong) * dt, Vector3.up);
                v = q * v;
                vertAlong = q * vertAlong;
                takeoffNormal = q * takeoffNormal;
                airUp = q * airUp;
                airForward = q * airForward;
            }
            body.linearVelocity = v;

            // Spins: steering hard winds the body round; let go and it settles. The automatic
            // quarter-pipe 180 doesn't count as a spin.
            float spinIn = SpinInput(f.Steer.x);
            spinVel = Mathf.MoveTowards(spinVel, spinIn * spinTop, spinAccel * dt);
            float yaw = spinVel * dt;
            airSpin += yaw;
            if (autoSpinLeft > 0f)
            {
                float a = Mathf.Min(autoSpinLeft, autoSpinRate * dt);
                autoSpinLeft -= a;
                yaw += a * autoSpinDir;
            }
            // Not spinning, the rider turns the board in line with the way they're going (or straight fakie), the way
            // a skater straightens up for the landing, so a pop out of a carve, or the end of a spin, comes down straight.
            Vector3 hvel = new Vector3(v.x, 0f, v.z);
            if (spinIn == 0f && Mathf.Abs(spinVel) < 60f && autoSpinLeft <= 0f && !vertLaunch && hvel.sqrMagnitude > 1f)
            {
                Vector3 flat = Vector3.ProjectOnPlane(airForward, airUp);
                float off = Vector3.SignedAngle(Vector3.ProjectOnPlane(hvel, airUp), flat, airUp);
                if (Mathf.Abs(off) > 90f) off -= Mathf.Sign(off) * 180f;
                yaw -= Mathf.Clamp(off, -lineUpRate * dt, lineUpRate * dt);
            }
            airForward = Quaternion.AngleAxis(yaw, airUp) * airForward;

            // About when the wheels come down, for the rig to reach the legs out for the ground: falling onto what's
            // below, or sooner onto something ahead (the sweep below).
            float g = vertLaunch ? vertGravity : airGravity;
            landIn = 9f;
            if (Physics.Raycast(body.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit below, 40f, WorldMask,
                    QueryTriggerInteraction.Ignore))
            {
                float h = Mathf.Max(0f, below.distance - 0.2f);
                landIn = (v.y + Mathf.Sqrt(v.y * v.y + 2f * g * h)) / g;
            }

            // level out, and line up with whatever we're about to land on
            Vector3 targetUp = vertLaunch ? takeoffNormal : Vector3.up;
            float blend = 2.5f;
            Vector3 probe = v.sqrMagnitude > 1f ? v.normalized : Vector3.down;
            if (Physics.SphereCast(body.position + airUp * 0.6f, 0.25f, probe, out RaycastHit hit, 3f, WorldMask,
                    QueryTriggerInteraction.Ignore) && (hit.normal.y > 0.25f || vertLaunch))
            {
                targetUp = hit.normal;
                blend = Mathf.Lerp(10f, 3f, hit.distance / 3f);
                if (v.y < 0f && hit.normal.y > 0.25f) landIn = Mathf.Min(landIn, Mathf.Max(0f, hit.distance - 0.35f) / Mathf.Max(v.magnitude, 0.5f));
            }
            airUp = Vector3.Slerp(airUp, targetUp, Mathf.Clamp01(blend * dt)).normalized;
            Vector3 fw = Vector3.ProjectOnPlane(airForward, airUp);
            if (fw.sqrMagnitude < 1e-4f) fw = Vector3.ProjectOnPlane(transform.forward, airUp);
            airForward = fw.normalized;
            body.MoveRotation(Quaternion.LookRotation(airForward, airUp));

            Vector3 hv = new Vector3(v.x, 0f, v.z);
            if (hv.sqrMagnitude > 4f) TravelDirection = hv.normalized;

            rideNear = RailNear(v) || WallNear(v, f.FlickActive ? f.Flick.x : 0f);
            if (grindCooldown <= 0f && TryStartGrind(v)) return;
            if (wallCooldown <= 0f && TryStartWallRide(v)) return;
            if (landGrace <= 0f) TryLand(v, dt);
        }

        // Steering in the air (or into a pop) spins you only past spinDeadzone, and then at full speed: a skater
        // either throws a spin or doesn't, and half a spin would land sideways. How long you hold it is how far round
        // you go. A gentle carve doesn't spin you, and the rider lines the landing up instead.
        float SpinInput(float steer) => Mathf.Abs(steer) <= spinDeadzone ? 0f : Mathf.Sign(steer);

        // ------------------------------------------------------------------ body flips

        // Forward (+) or back (-): the left thumb or the keys (push / brake), a controller's left stick, or the phone
        // tilted forward or back.
        static float FlipInput(ControlFrame f) => Mathf.Abs(f.Steer.y) >= Mathf.Abs(f.Pitch) ? f.Steer.y : f.Pitch;

        static string BodyFlipName(int dir, int turns) =>
            (turns >= 3 ? "Triple " : turns == 2 ? "Double " : "") + (dir > 0 ? "Frontflip" : "Backflip");

        static float BodyFlipPoints(int turns) => turns >= 3 ? 6000f : turns == 2 ? 3500f : 1500f;

        // Pressed fresh in the air with time to go round, the rider throws a backflip (frontflip), the board held
        // under the feet. Still holding as it comes round, with time left, it goes round again (a double, a triple).
        void UpdateBodyFlip(ControlFrame f, float dt)
        {
            float input = FlipInput(f);
            if (Mathf.Abs(input) < 0.35f) bodyFlipArmed = true;
            if (bodyFlipDir == 0)
            {
                if (!bodyFlipArmed || Mathf.Abs(input) < 0.7f || airTime < 0.1f || trickActive || landIn < bodyFlipLead) return;
                bodyFlipArmed = false;
                bodyFlipDir = input > 0f ? 1 : -1;
                bodyFlip = 0f;
                bodyFlipTurns = 1;
                bodyFlipPart = score.Add(BodyFlipName(bodyFlipDir, 1), BodyFlipPoints(1));
                sfx.Flick();
                return;
            }
            bodyFlip += bodyFlipDir * bodyFlipRate * dt;
            if (Mathf.Abs(bodyFlip) < bodyFlipTurns * 360f) return;
            bool again = Mathf.Abs(input) > 0.7f && Mathf.Sign(input) == bodyFlipDir && landIn >= bodyFlipLead && bodyFlipTurns < 3;
            if (again)
            {
                bodyFlipTurns++;
                score.ReplacePart(bodyFlipPart, BodyFlipName(bodyFlipDir, bodyFlipTurns), BodyFlipPoints(bodyFlipTurns));
                return;
            }
            // round and right way up
            bodyFlip = 0f;
            bodyFlipDir = 0;
            bodyFlipArmed = false;
        }

        // Right way up (or nearly: the last 50° the rider can pull round as the wheels come down).
        bool BodyFlipLanded() => bodyFlipDir == 0 || Mathf.Abs(bodyFlip) >= bodyFlipTurns * 360f - 50f;

        void TryLand(Vector3 v, float dt)
        {
            if (vertLaunch && v.y > 0f) return;   // still going up the wall
            float reach = Mathf.Max(0.15f, -Vector3.Dot(v, airUp) * dt * 1.5f);
            if (SampleGround(airUp, airForward, reach, out Vector3 gp, out Vector3 n) && Vector3.Dot(v, n) < 0.5f && !DeckBehindLip(gp, n))
            {
                Land(gp, n);
                return;
            }
            if (v.y < 0f && GroundRay(body.position + Vector3.up * 0.5f, Vector3.down, 0.5f + Mathf.Max(0.15f, -v.y * dt * 1.5f),
                    out RaycastHit h) && h.normal.y > 0.3f && !DeckBehindLip(h.point, h.normal))
                Land(h.point, h.normal);
        }

        // Coming down from a vert air with the board still in front of the coping: the deck behind it (up at the
        // coping, facing another way from the ramp) isn't where you land. A small air that only just cleared the
        // coping used to catch the deck's edge there, count as standing on it, get lifted up onto it over the edge,
        // then tip back in upright and bail ("Landed crooked"); now it comes down the ramp's face. A board that
        // drifted on over the deck still lands on it.
        bool DeckBehindLip(Vector3 point, Vector3 n)
        {
            if (!vertLaunch || point.y < rec.Takeoff.y - 0.5f || Vector3.Angle(n, takeoffNormal) < 45f) return false;
            Vector3 nh = new Vector3(takeoffNormal.x, 0f, takeoffNormal.z);
            if (nh.sqrMagnitude < 0.04f) return false;
            return Vector3.Dot(body.position - rec.Takeoff, nh.normalized) > -0.15f;   // the board still in front of the coping
        }

        // Touching the deck's edge like that, the board doesn't rest there on its tail: it slips off it, back over the
        // ramp, and comes down the face.
        void SlipOffDeck()
        {
            Vector3 nh = new Vector3(takeoffNormal.x, 0f, takeoffNormal.z).normalized;
            float away = Vector3.Dot(body.linearVelocity, nh);
            if (away < 0.8f) body.linearVelocity += nh * (0.8f - away);
        }

        void Land(Vector3 gp, Vector3 n)
        {
            Vector3 v = body.linearVelocity;
            float impact = -Vector3.Dot(v, n);
            if (!BodyFlipLanded()) { Bail(Loc.T(bodyFlipDir > 0 ? "Under-rotated the frontflip" : "Under-rotated the backflip")); return; }
            if (trickActive && TrickProgress < 0.8f) { Bail(Loc.F("Didn't catch the {0}", trick.Name)); return; }
            if (Vector3.Angle(airUp, n) > 55f) { Bail(Loc.T("Landed crooked")); return; }
            if (impact > maxLandingImpact) { Bail(Loc.T("Too big a drop")); return; }

            Vector3 vt = Vector3.ProjectOnPlane(v, n);
            Vector3 fwd = Vector3.ProjectOnPlane(airForward, n).normalized;
            float vm = vt.magnitude;
            float wobble = trickActive ? 0.5f : 0f;   // caught the board just in time
            if (vm > 1.2f)
            {
                // The wheels roll where you're going, so a board a little off straightens as it lands. Further off
                // it's sketchy (you scrub speed and wobble); too far and you can't ride it out.
                float ang = Vector3.SignedAngle(fwd, vt, n);
                float off = Mathf.Min(Mathf.Abs(ang), 180f - Mathf.Abs(ang));
                if (off > sideLanding) { Bail(Loc.T("Landed sideways")); return; }
                if (Mathf.Abs(ang) <= 90f) { forward = vt / vm; speed = vm; }
                else { forward = -vt / vm; speed = -vm; }
                if (off > cleanLanding)
                {
                    speed *= Mathf.Lerp(0.9f, 0.7f, Mathf.InverseLerp(cleanLanding, sideLanding, off));
                    wobble = Mathf.InverseLerp(cleanLanding - 10f, sideLanding, off) * Mathf.Sign(ang);
                }
            }
            else
            {
                forward = fwd;
                speed = Vector3.Dot(vt, fwd);
            }
            speed *= Mathf.Clamp01(1f - 0.012f * impact);
            groundNormal = n;
            State = SkaterState.Ground;
            // coming down with the stick held back (or up) rolls straight into a manual (nose manual)
            int held = StickZone(controls.Current);
            landedHolding = FlickStick.IsBack(held) || FlickStick.IsTop(held);
            trickActive = false;
            rig.EndFlip();
            EndGrab();
            bodyFlip = 0f;
            bodyFlipDir = 0;

            AddSpin();
            if (vertLaunch) score.Add("Air", 100f + 100f * airTime);
            else if (airTime > 1.1f) score.Add("Big Air", 80f * airTime);
            score.Landed();
            rig.Land(impact, wobble);
            sfx.Land(impact);
            trickPart = firstTrickPart = -1;

            body.linearVelocity = forward * speed;
            body.MoveRotation(Quaternion.LookRotation(forward, n));
            TravelDirection = speed < -0.05f ? -forward : forward;

            rec.Landing = gp;
            AirLanded?.Invoke(rec);
        }

        void AddSpin()
        {
            float total = Mathf.Abs(airSpin);
            int k = Mathf.RoundToInt(total / 180f);
            if (k < 1 || Mathf.Abs(total - k * 180f) > 60f) return;
            int deg = k * 180;
            float pts = deg == 180 ? 200f : deg == 360 ? 450f : deg == 540 ? 750f : 1100f;
            bool fs = IsFrontside(airSpin, takeoffFakie);
            rec.SpinDeg = deg;
            rec.SpinFS = fs;
            // Rolling fakie and popping with the natural back foot, a spin has the Caballero's names: a fakie ollie 180
            // is a Half-Cab, a 360 a Cab; a fakie kickflip 180 a Half-Cab Flip.
            if (airTricks == 1 && firstTrickPart >= 0 && firstTrickPrefix == "Fakie ")
            {
                string cab = TrickBook.CabName(firstTrick, deg, fs);
                if (cab != null && score.MergePart(firstTrickPart, cab, pts))
                {
                    rec.Name = cab;
                    return;
                }
            }
            // a single flip trick with a 180 has its own name: BS Flip, FS Heelflip, Bigspin ...
            if (deg == 180 && airTricks == 1 && firstTrickPart >= 0)
            {
                string named = TrickBook.SpinName(firstTrick, fs);
                if (named != null && score.MergePart(firstTrickPart, firstTrickPrefix + named, pts))
                {
                    rec.Name = firstTrickPrefix + named;
                    return;
                }
            }
            score.Add((fs ? "FS " : "BS ") + deg, pts);
        }

        // ------------------------------------------------------------------ grinds

        bool TryStartGrind(Vector3 v)
        {
            Vector3 p = body.position;
            GrindRail best = null;
            float bestRank = float.MaxValue, bestS = 0f, bestLat = 0f, bestAbove = 0f;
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
                if (lat > grindReach || above < -0.3f || above > 0.45f) continue;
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
                    bestLat = lat;
                    bestAbove = above;
                }
            }
            if (best == null) return false;
            // holding a grab (the stick held out, as it is to grind) isn't meaning to grind
            if (!RideIntent || grabbing)
            {
                // Not meaning to grind it: a ledge or a curb you just land on, but a rail the board has come down onto
                // you hang up on.
                if (best.Kind != "Rail" || bestLat > 0.22f || bestAbove > 0.03f || v.y >= 0f) return false;
                Bail(Loc.T("Hung up on the rail"));
                return true;
            }
            StartGrind(best, bestS, v);
            return true;
        }

        // A rail close by in the air (below, ahead or a little to the side, running the way you're going): the stick
        // is for grinding it now.
        bool RailNear(Vector3 v)
        {
            if (vertLaunch && v.y > 0f) return false;   // still going up past the coping: it's for grabs and flips

            Vector3 p = body.position;
            foreach (GrindRail r in GrindRail.All)
            {
                Vector3 ab = r.B - r.A;
                float len = ab.magnitude;
                if (len < 0.5f) continue;
                Vector3 dir = ab / len;
                float s = Vector3.Dot(p - r.A, dir);
                if (s < -1f || s > len + 0.5f) continue;
                Vector3 off = p - (r.A + dir * Mathf.Clamp(s, 0f, len));
                Vector3 flat = new Vector3(off.x, 0f, off.z);
                flat -= dir * Vector3.Dot(flat, dir);
                if (flat.magnitude > grindReach + 0.3f || off.y < -0.6f || off.y > 1.2f) continue;
                // not going along it (straight up past a quarter's coping, say): it can't be ground, so it's no reason
                // to keep the stick from grabs and late flips
                if (Mathf.Abs(Vector3.Dot(v, dir)) < 1.5f) continue;
                Vector3 vh = new Vector3(v.x, 0f, v.z), dh = new Vector3(dir.x, 0f, dir.z);
                if (vh.sqrMagnitude > 0.5f && dh.sqrMagnitude > 0.01f && Vector3.Angle(vh, dh * Mathf.Sign(Vector3.Dot(v, dir))) > 60f) continue;
                return true;
            }
            return false;
        }

        void StartGrind(GrindRail r, float s, Vector3 v)
        {
            // Caught on it mid-flip you slam, unless it's a kickflip or heelflip about half way round with the board
            // coming onto it sideways: then it lands upside down, grip on the rail, and you ride it: a darkslide.
            bool dark = false;
            if (trickActive && TrickProgress < 0.75f)
            {
                dark = trick.Flip != 0f && trick.Shove == 0f && trick.Wrap == 0f && rig.BoardUpsideDown && SidewaysOn(r, v);
                if (!dark) { Bail(Loc.T("Landed on it mid-flip")); return; }
            }
            if (!BodyFlipLanded()) { Bail(Loc.T("Came down on it upside down")); return; }
            trickActive = false;
            if (dark) rig.RollFromFlip();
            rig.EndFlip();
            EndGrab();
            bodyFlip = 0f;
            bodyFlipDir = 0;
            AddSpin();

            rail = r;
            Vector3 dir = (r.B - r.A).normalized;
            float along = Vector3.Dot(v, dir);
            railDir = dir * Mathf.Sign(along);
            railS = s;
            grindSpeed = Mathf.Max(Mathf.Abs(along), 2f);

            // The board's angle to the rail: straight = a grind, sideways = a slide.
            Vector3 bf = Vector3.ProjectOnPlane(airForward, Vector3.up);
            Vector3 rd = Vector3.ProjectOnPlane(railDir, Vector3.up);
            float rel = bf.sqrMagnitude > 0.01f && rd.sqrMagnitude > 0.01f ? Vector3.SignedAngle(rd, bf, Vector3.up) : 0f;
            float a = Mathf.Abs(rel);
            grindSideways = a > 45f && a < 135f;
            grindFakie = a >= 135f;
            grindYaw = grindSideways ? (rel > 0f ? 90f : -90f) : (grindFakie ? 180f : 0f);

            // Which side of the rail we came from decides frontside or backside, which way
            // a smith or crooked grind hangs, and whether a slide is a boardslide or a lipslide.
            Vector3 rdn = rd.sqrMagnitude > 0.01f ? rd.normalized : Vector3.forward;
            Vector3 lat = Vector3.ProjectOnPlane(new Vector3(v.x, 0f, v.z), rdn);
            Vector3 side = Vector3.ProjectOnPlane(new Vector3(body.position.x - r.A.x, 0f, body.position.z - r.A.z), rdn);
            Vector3 cameFrom = lat.magnitude > 0.4f ? -lat.normalized
                : side.magnitude > 0.05f ? side.normalized : -transform.right;
            // the rail was on our toe side (rig +X for regular, -X for goofy): we faced it
            grindFS = Vector3.Dot(cameFrom, transform.right) * (Goofy ? -1f : 1f) < 0f;
            // and on our right or left as we went (the trick stick's toward-the-rail)
            railSide = Vector3.Dot(-cameFrom, Vector3.Cross(Vector3.up, rdn)) >= 0f ? 1f : -1f;
            grindFrom = cameFrom;

            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, railDir).normalized;
            Quaternion grindRot = Quaternion.LookRotation(Quaternion.AngleAxis(grindYaw, up) * railDir, up);
            nearSide = Vector3.Dot(cameFrom, grindRot * Vector3.right) >= 0f ? 1 : -1;
            tailOver = Vector3.Dot(grindRot * Vector3.forward, cameFrom) > 0f;   // nose points back where we came from

            State = SkaterState.Grind;
            grindStartS = s;
            GrindStarted?.Invoke(r);
            grind = dark ? GrindId.Darkslide : PickGrind(rideDir);
            // the way the stick was pushed to get on: pushing it that way again (after letting it come back) gives the
            // grind's other version
            grindZone = rideDir == Vector2.zero ? -1 : ZoneOfDir(rideDir);
            grindRearmed = StickZone(controls.Current) < 0;
            pressRearmed = !controls.Current.BoardPress;
            grindName = GrindLabel(grind);
            GrindDef gd = GrindBook.Get(grind);
            score.BeginHold(grindName, gd.Points, gd.Rate);
            score.Landed();
            sfx.GrindStart(r.Kind, gd.Slide);
            BeginBalance(GrindBook.Balance(grind));
        }

        // the board coming onto the rail sideways across it (a slide), not along it
        bool SidewaysOn(GrindRail r, Vector3 v)
        {
            Vector3 dir = (r.B - r.A).normalized;
            Vector3 bf = Vector3.ProjectOnPlane(airForward, Vector3.up);
            Vector3 rd = Vector3.ProjectOnPlane(dir * Mathf.Sign(Vector3.Dot(v, dir)), Vector3.up);
            if (bf.sqrMagnitude < 0.01f || rd.sqrMagnitude < 0.01f) return false;
            float a = Mathf.Abs(Vector3.SignedAngle(rd, bf, Vector3.up));
            return a > 45f && a < 135f;
        }

        static int ZoneOfDir(Vector2 d)
        {
            float a = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            return Mathf.RoundToInt((a < 0f ? a + 360f : a) / 45f) % 8;
        }

        // which grind the stick pushed this way makes (read against the side the rail was on)
        GrindId PickGrind(Vector2 dir)
        {
            // no way at all: the middle of the trick board pressed down, the plain grind or slide
            GrindId g = dir == Vector2.zero ? (grindSideways ? GrindId.Boardslide : GrindId.FiftyFifty)
                : GrindBook.Pick(grindSideways, dir, railSide);
            return g == GrindId.Boardslide && tailOver ? GrindId.Lipslide : g;
        }

        string GrindLabel(GrindId g)
        {
            // lipslides are named by the way you turn, which is the opposite of the side you came from
            bool fs = g == GrindId.Lipslide ? !grindFS : grindFS;
            string n = (fs ? "FS " : "BS ") + GrindBook.Get(g).Name;
            if (grindFakie) return grindSideways ? n : "Fakie " + n;
            return switchStance ? "Switch " + n : n;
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
            GrindDef gd = GrindBook.Get(grind);

            // trucks on metal are fast, wood on concrete is slow; downhill rails pull you along
            grindSpeed += Vector3.Dot(Vector3.down * slopeGravity, railDir) * dt;
            grindSpeed -= gd.Friction * GrindBook.SurfaceFriction(rail.Kind) * dt;
            if (grindSpeed < 0.5f)
            {
                ExitGrind(0.6f);
                return;
            }

            // the trucks (grinds) or the deck (slides) sit on the rail
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, railDir).normalized;
            float sink = gd.Slide ? SkaterRig.SlideSink : SkaterRig.GrindSink;
            Vector3 target = rail.A + dirAB * Mathf.Clamp(railS, 0f, len) - up * sink;
            body.linearVelocity = railDir * grindSpeed + (target - body.position) * (0.5f / dt);
            railS += Vector3.Dot(railDir, dirAB) * grindSpeed * dt;

            Vector3 bf = Quaternion.AngleAxis(grindYaw, up) * railDir;
            body.MoveRotation(Quaternion.LookRotation(bf, up));
            Vector3 th = new Vector3(railDir.x, 0f, railDir.z);
            if (th.sqrMagnitude > 0.01f) TravelDirection = th.normalized;

            if ((railS < -0.05f || railS > len + 0.05f) && !NextRail(railS > len)) ExitGrind(0.8f);
        }

        // Off the end of a grind line onto another that carries on from it (a curved coping is several short ones).
        bool NextRail(bool pastB)
        {
            Vector3 end = pastB ? rail.B : rail.A;
            foreach (GrindRail r in GrindRail.All)
            {
                if (r == rail || r.Kind != rail.Kind) continue;
                Vector3 ab = r.B - r.A;
                float len = ab.magnitude;
                if (len < 0.3f) continue;
                bool fromA = (r.A - end).sqrMagnitude < 0.0025f;
                if (!fromA && (r.B - end).sqrMagnitude >= 0.0025f) continue;
                Vector3 dir = fromA ? ab / len : -ab / len;
                if (Vector3.Angle(dir, railDir) > 35f) continue;
                float over = pastB ? railS - (rail.B - rail.A).magnitude : -railS;
                rail = r;
                railDir = dir;
                railS = fromA ? over : len - over;
                return true;
            }
            return false;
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

        // Come off a slide facing along your travel so the landing is clean.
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
            if (State == SkaterState.Grind)
            {
                score.EndHold();
                if (rail != null) GrindEnded?.Invoke(rail, grindName, Mathf.Abs(railS - grindStartS));
            }
            rail = null;
            sfx.GrindStop();
        }

        // ------------------------------------------------------------------ wall rides

        // A wall beside the board on the side the stick points to, close enough that the stick is for riding it.
        bool WallNear(Vector3 v, float stickX)
        {
            Vector3 hv = new Vector3(v.x, 0f, v.z);
            if (Mathf.Abs(stickX) < 0.35f || hv.sqrMagnitude < 1f) return false;
            Vector3 side = Vector3.Cross(Vector3.up, hv.normalized) * Mathf.Sign(stickX);
            return FindWall(body.position + Vector3.up * 0.15f, side, 1.2f, out _);
        }

        // a wall: a face standing (nearly) upright, not a ramp, the ground or a rail
        static bool FindWall(Vector3 from, Vector3 dir, float reach, out RaycastHit hit) =>
            Physics.Raycast(from, dir, out hit, reach, WorldMask, QueryTriggerInteraction.Ignore)
            && Mathf.Abs(hit.normal.y) < 0.3f && !IsBar(hit.collider);

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // In the air, the stick pushed toward a wall you're going along: onto it.
        bool TryStartWallRide(Vector3 v)
        {
            if (!RideIntent || Mathf.Abs(rideDir.x) < 0.35f || vertLaunch) return false;
            if (trickActive && TrickProgress < 0.75f) return false;   // still flipping: the board isn't under you yet
            if (bodyFlipDir != 0) return false;                       // still going round end over end
            Vector3 hv = Flat(v);
            if (hv.magnitude < wallMinSpeed) return false;
            Vector3 side = Vector3.Cross(Vector3.up, hv.normalized) * Mathf.Sign(rideDir.x);
            if (!FindWall(body.position + Vector3.up * 0.15f, side, wallReach, out RaycastHit hit)) return false;
            Vector3 n = Flat(hit.normal).normalized;
            // the wheels keep the speed along the wall, and lose what went into it; hit nearly head on, not enough's left
            Vector3 vp = Vector3.ProjectOnPlane(v, n);
            Vector3 along = Flat(vp);
            if (along.magnitude < wallMinSpeed || Vector3.Angle(hv, along) > 55f) return false;
            // something to ride: the wall goes on up above where the board meets it
            if (!FindWall(hit.point + n * 0.4f + Vector3.up * 0.5f, -n, 0.8f, out _)) return false;
            StartWallRide(hit.point, n, vp);
            return true;
        }

        void StartWallRide(Vector3 point, Vector3 n, Vector3 vp)
        {
            EndGrab();
            AddSpin();
            trickActive = false;
            rig.EndFlip();

            // Meeting the wall the rider turns the board up it, so some of the speed along it goes up it (nothing is
            // gained: the wheels just roll where the board points).
            float sp = vp.magnitude;
            Vector3 along = Flat(vp).normalized;
            float climb = Mathf.Asin(Mathf.Clamp(vp.y / sp, -1f, 1f)) * Mathf.Rad2Deg;
            climb = Mathf.Clamp(climb + wallKick, -60f, 50f) * Mathf.Deg2Rad;
            wallVel = (along * Mathf.Cos(climb) + Vector3.up * Mathf.Sin(climb)) * sp;
            wallNormal = n;
            wallTime = 0f;
            // the board's nose pointing back the way you're going: riding it fakie
            wallFakie = Vector3.Dot(Flat(airForward), along) < 0f;
            // facing the wall (it's on the toe side) is frontside
            bool fs = Vector3.Dot(-n, transform.right) * (Goofy ? -1f : 1f) > 0f;
            wallName = (wallFakie ? "Fakie " : switchStance ? "Switch " : "") + (fs ? "FS " : "BS ") + "Wallride";

            State = SkaterState.WallRide;
            score.BeginHold(wallName, 150f, 260f);
            score.Landed();
            sfx.Land(2f);
        }

        // Riding the wall. The wheels roll where the board points, and real gravity pulls along the wall: on an upright
        // wall nothing holds you up but the speed you came in with, so you ride a curve up it and back down. You come
        // off when it's too slow for the wheels to hold, when it points you down the wall, near the ground, or when the
        // wall ends.
        void WallRideStep(float dt)
        {
            wallTime += dt;
            // (far enough to find it from where the board met it, before it's pulled in to the wall)
            if (!FindWall(body.position + wallNormal * 0.4f + Vector3.up * 0.05f, -wallNormal, 0.4f + wallReach + 0.3f, out RaycastHit hit))
            {
                LeaveWall();
                return;
            }
            Vector3 n = wallNormal = Flat(hit.normal).normalized;
            wallVel = Vector3.ProjectOnPlane(wallVel + Vector3.down * (airGravity * dt), n);
            float sp = wallVel.magnitude;
            float loss = (rollFriction + drag * sp * sp) * dt;
            if (sp > 1e-3f) wallVel *= Mathf.Max(0f, sp - loss) / sp;
            sp = wallVel.magnitude;
            Vector3 dir = sp > 1e-3f ? wallVel / sp : Vector3.down;
            bool low = Physics.Raycast(body.position + n * 0.1f, Vector3.down, 0.3f, WorldMask, QueryTriggerInteraction.Ignore);
            if (sp < wallOffSpeed || dir.y < -0.8f || low || wallTime > 3f)
            {
                LeaveWall();
                return;
            }

            // the board leans up onto the wall as it meets it, wheels on the wall, the rider out from it
            float tilt = wallTilt * Mathf.SmoothStep(0f, 1f, wallTime / 0.12f) * Mathf.Deg2Rad;
            Vector3 boardUp = Vector3.up * Mathf.Cos(tilt) + n * Mathf.Sin(tilt);
            // keep the wheels on the wall: correct only straight in or out of it, never up (that would hold you up)
            body.linearVelocity = wallVel + n * (Vector3.Dot(hit.point - body.position, n) * Mathf.Min(14f, 0.5f / dt));
            body.MoveRotation(Quaternion.LookRotation(wallFakie ? -dir : dir, boardUp));
            Vector3 th = Flat(wallVel);
            if (th.sqrMagnitude > 0.01f) TravelDirection = th.normalized;
        }

        // Off the wall without popping: a little push away from it, the board coming back level for the landing.
        void LeaveWall()
        {
            Vector3 v = wallVel + wallNormal * 0.6f;
            FinishWall(v);
            EnterAir(false, false);
            LevelOffWall();
        }

        // Popping off the wall: away from it and up, with whatever trick the flick was.
        void PopFromWall(TrickDef def, TrickId id, bool nollie, float power)
        {
            float h = PopHeight(def, power);
            FinishWall(wallVel + wallNormal * (h * 0.45f) + Vector3.up * (h * 0.7f));
            EnterAir(true, false);
            LevelOffWall();
            Disarm();
            StartTrick(def, id, nollie, false);
            sfx.Pop();
        }

        void FinishWall(Vector3 v)
        {
            bool fakie = wallFakie;
            EndWallRide();
            body.linearVelocity = v;
            groundNormal = Vector3.up;
            takeoffFakie = fakie;
            wallCooldown = 0.4f;
        }

        void LevelOffWall()
        {
            airUp = Vector3.Slerp(transform.up, Vector3.up, 0.7f).normalized;
            Vector3 fw = Flat(transform.forward);
            airForward = fw.sqrMagnitude > 1e-4f ? fw.normalized : Flat(TravelDirection).normalized;
            body.MoveRotation(Quaternion.LookRotation(airForward, airUp));
        }

        void EndWallRide()
        {
            if (State == SkaterState.WallRide) score.EndHold();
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
                    // Half way back (up) starts a manual (nose manual); all the way is setting up an ollie. Once in one,
                    // or landing with the stick held back (up), any amount keeps it, so the thumb can sit on the tail
                    // ready to flick a trick out of it.
                    // (On the trick board a thumb on the tail is getting ready to pop: manuals there come from a tap
                    // then a hold on the tail or nose, which SkateControls sends as ManualKey.)
                    int now = StickZone(f);
                    // A primo: half way to one side, held a moment (on the trick board an edge tapped then held, which
                    // comes as PrimoKey), tips the board up onto that edge. Once on it the stick anywhere out to either
                    // side keeps it there.
                    int side = f.PrimoKey;
                    if (side == 0 && primo && (now == FlickStick.E || now == FlickStick.W)) side = primoSide;
                    if (side == 0 && !f.Board && mag < 0.78f && stick.HoldTime >= 0.3f && (hold == FlickStick.E || hold == FlickStick.W))
                        side = hold == FlickStick.E ? 1 : -1;
                    if (side != 0 && !powersliding && !footDown && groundNormal.y > 0.9f
                        && Mathf.Abs(speed) > (primo ? primoKeepSpeed : primoStartSpeed))
                    {
                        landedHolding = false;
                        if (!primo) StartPrimo(side);
                        break;
                    }
                    if (primo)
                    {
                        EndPrimo();
                        // whatever the thumb does next starts afresh from where it is (back off the side for an ollie
                        // out of it isn't the start of a 360 shove-it)
                        stick.Reset();
                    }
                    bool held = manual || landedHolding;
                    bool halfway = mag < 0.78f && !f.Board;
                    bool tail = (FlickStick.IsBack(hold) && halfway) || f.ManualKey == 1 || (held && FlickStick.IsBack(now));
                    bool nose = (FlickStick.IsTop(hold) && halfway) || f.ManualKey == 2 || (held && FlickStick.IsTop(now));
                    landedHolding = false;
                    // a manual that tipped onto all four wheels doesn't start again while the thumb (key) still holds it
                    if (manualDropped)
                    {
                        if (tail || nose) tail = nose = false;
                        else manualDropped = false;
                    }
                    if ((tail || nose) && !powersliding && Mathf.Abs(speed) > 0.8f && groundNormal.y > 0.85f)
                    {
                        bool isNose = nose && !tail;
                        string name = (switchStance ? "Switch " : "") + (isNose ? "Nose Manual" : "Manual");
                        float rate = isNose ? 170f : 140f;
                        if (!manual)
                        {
                            score.BeginHold(name, 50f, rate);
                            manualTime = 0f;
                            manualStart = body.position;
                            BeginBalance(isNose ? 1.15f : 1f);
                        }
                        else if (isNose != noseManual)
                        {
                            score.RenameHold(name, rate);
                            balanceHard = isNose ? 1.15f : 1f;
                        }
                        manual = true;
                        noseManual = isNose;
                    }
                    else EndManual();
                    break;
                }
                case SkaterState.Air:
                {
                    // Holding the stick grabs, but not by a rail or a wall (that's for getting onto it), and not back or
                    // up just before landing (that's setting up a manual). Holding a grab, sliding to another part of
                    // the stick (the board) tweaks it into an advanced grab (GrabBook.Tweak); back where it started it's
                    // the plain grab again.
                    bool forManual = (FlickStick.IsBack(hold) || FlickStick.IsTop(hold)) && landIn < 0.35f;
                    int g = 0;
                    if (f.GrabKey != 0)
                    {
                        // a key, a trigger or the rival: that grab, tweaked by the arrow keys (right stick) held another way
                        g = f.GrabKey;
                        int home = GrabBook.Home(g);
                        if (home >= 0 && hold >= 0 && hold != home)
                        {
                            int t = GrabBook.Tweak(g, home, hold);
                            if (t != 0) g = t;
                        }
                        grabZone = -1;
                    }
                    else if (grabbing && grabZone >= 0 && mag >= 0.3f && !forManual)
                    {
                        // still holding (between parts the hold zone is -1 for a moment: keep what it was)
                        g = grabKind;
                        if (hold == grabZone) g = grabPlain;
                        else if (hold >= 0)
                        {
                            int t = GrabBook.Tweak(grabPlain, grabZone, hold);
                            if (t != 0) g = t;
                        }
                    }
                    else if (hold >= 0 && stick.HoldTime > 0.25f && !rideNear && !forManual)
                    {
                        g = GrabBook.FromHold(hold);
                        grabPlain = g;
                        grabZone = hold;
                    }
                    if (g != 0 && !trickActive && airTime > 0.1f)
                    {
                        string name = GrabBook.Name(g);
                        rec.Grab = g;
                        if (!grabbing) score.BeginHold(name, 150f, GrabBook.Rate(g));
                        else if (g != grabKind) score.RenameHold(name, GrabBook.Rate(g));
                        grabbing = true;
                        grabKind = g;
                    }
                    else EndGrab();
                    break;
                }
                case SkaterState.Grind:
                {
                    // Held a moment another way, the grind changes. Pushed the same way again (after letting the stick
                    // come back) it turns into that grind's other version: smith and salad, willy and overwilly, feeble
                    // and suski. Let go and it stays as it is.
                    if (mag < 0.3f) grindRearmed = true;
                    // the trick board's middle pressed again after letting go: the grind's other version too (a
                    // boardslide flipped over onto its grip)
                    if (!f.BoardPress) pressRearmed = true;
                    else if (pressRearmed)
                    {
                        pressRearmed = false;
                        SwitchGrind(VariantOf(grind));
                        break;
                    }
                    if (hold < 0) break;
                    GrindId g;
                    if (hold == grindZone)
                    {
                        if (!grindRearmed) break;
                        g = VariantOf(grind);
                    }
                    else
                    {
                        g = PickGrind(ZoneDir(hold));
                        grindZone = hold;
                    }
                    grindRearmed = false;
                    SwitchGrind(g);
                    break;
                }
            }
        }

        void SwitchGrind(GrindId g)
        {
            if (g == grind) return;
            grind = g;
            grindName = GrindLabel(g);
            GrindDef gd = GrindBook.Get(g);
            // switching after a proper hold is a new trick in the combo ("5-0 to smith")
            if (score.HoldSeconds > 0.4f) score.BeginHold(grindName, gd.Points * 0.5f, gd.Rate);
            else score.RenameHold(grindName, gd.Rate);
            sfx.GrindStart(rail.Kind, gd.Slide);
            balanceHard = GrindBook.Balance(g);   // the balance carries on where it was
        }

        // the grind's other version, on this rail (a darkslide turned back over is a lipslide if the tail went over)
        GrindId VariantOf(GrindId g)
        {
            GrindId v = GrindBook.Variant(g);
            return v == GrindId.Boardslide && tailOver ? GrindId.Lipslide : v;
        }

        void StartPrimo(int side)
        {
            EndManual();
            primo = true;
            primoSide = side;
            primoTime = 0f;
            score.BeginHold((switchStance ? "Switch " : "") + "Primo", 80f, 190f);
            sfx.Powerslide(true);
        }

        void EndPrimo()
        {
            if (!primo) return;
            primo = false;
            // a moment on its edge and back isn't a primo
            if (primoTime < 0.35f) score.CancelHold();
            else score.EndHold();
            sfx.Powerslide(false);
        }

        // The 8-way zone the trick stick is pushed into right now (FlickStick.N ...), or -1 near the middle.
        static int StickZone(ControlFrame f)
        {
            if (!f.FlickActive || f.Flick.magnitude < 0.3f) return -1;
            float a = Mathf.Atan2(f.Flick.x, f.Flick.y) * Mathf.Rad2Deg;
            return Mathf.RoundToInt((a < 0f ? a + 360f : a) / 45f) % 8;
        }

        static Vector2 ZoneDir(int zone) =>
            new Vector2(Mathf.Sin(zone * 45f * Mathf.Deg2Rad), Mathf.Cos(zone * 45f * Mathf.Deg2Rad));

        void EndManual()
        {
            if (!manual) return;
            manual = false;
            if (manualTime < 0.35f) score.CancelHold();
            else
            {
                score.EndHold();
                ManualEnded?.Invoke(manualTime, manualStart, body.position);
            }
        }

        // ------------------------------------------------------------------ balance

        // A manual or a grind starts balanced, near enough: a little off, a little on its way.
        void BeginBalance(float hard)
        {
            balancing = balanceOn && BalanceLevel > 0;   // (off for the rival and the coach, and in the settings)
            balanceHard = hard;
            balanceTime = 0f;
            wobbleFrom = UnityEngine.Random.Range(-1f, 1f);
            wobbleTo = UnityEngine.Random.Range(-1f, 1f);
            wobblePhase = 0f;
            balance = UnityEngine.Random.Range(-0.1f, 0.1f);
            balanceVel = UnityEngine.Random.Range(-0.12f, 0.12f);
        }

        // The balance moves on (see balanceOn), the rider leaning against it with the steering: left / right on a rail
        // (the left thumb, tilting the phone, A / D), forward / back in a manual (the left thumb up / down, tilting the
        // phone forward / back, W / S). At an end it's gone: off the rail to that side; in a manual, over the back
        // (a nose manual: the front) is a fall, the other way just puts all four wheels down.
        void UpdateBalance(ControlFrame f, float dt)
        {
            if (State != SkaterState.Ground) manualDropped = false;
            if (!balancing) return;
            bool grind = State == SkaterState.Grind;
            if (!grind && !(manual && State == SkaterState.Ground))
            {
                balancing = false;
                return;
            }
            int level = BalanceLevel;
            if (level <= 0)
            {
                balancing = false;   // turned off in the menu half way through
                return;
            }
            balanceTime += dt;
            float lean = grind ? f.Steer.x : Mathf.Clamp(f.Steer.y + f.Pitch, -1f, 1f);
            float held = Mathf.Min(balanceTime, 8f);
            // a new random push (as likely either way) every 1.25 s, eased into from the last
            wobblePhase += dt * 0.8f;
            while (wobblePhase >= 1f)
            {
                wobblePhase -= 1f;
                wobbleFrom = wobbleTo;
                wobbleTo = UnityEngine.Random.Range(-1f, 1f);
            }
            float wobble = Mathf.Lerp(wobbleFrom, wobbleTo, Mathf.SmoothStep(0f, 1f, wobblePhase));
            balanceVel += (balanceHard * BalanceScale(level) * ((balanceTip + balanceTipGrow * held) * balance + (balanceWobble + balanceWobbleGrow * held) * wobble)
                           + balanceLean * Mathf.Clamp(lean, -1f, 1f) - balanceDamp * balanceVel) * dt;
            balance += balanceVel * dt;
            if (Mathf.Abs(balance) < 1f) return;

            int side = balance > 0f ? 1 : -1;
            balance = side;
            balancing = false;
            if (grind)
            {
                // off the rail to that side
                Vector3 along = new Vector3(railDir.x, 0f, railDir.z);
                Vector3 right = along.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, along.normalized) : transform.right;
                body.linearVelocity = railDir * grindSpeed + right * (side * 1.6f) + Vector3.up * 0.4f;
                Bail(Loc.T("Lost your balance on the rail"));
            }
            else if (side == BalanceFallSide) Bail(Loc.T(noseManual ? "Went over the nose" : "Went over the back"));
            else
            {
                manualDropped = true;
                EndManual();
            }
        }

        void EndGrab()
        {
            grabPlain = 0;
            grabZone = -1;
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
            manual = grabbing = trickActive = footDown = false;
            if (powersliding || primo)
            {
                powersliding = primo = false;
                sfx.Powerslide(false);
            }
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
            if (!Npc) game.OnBail(reason);
            Bailed?.Invoke(reason);
        }

        void FinishBail()
        {
            if (!Npc) game.OnSlam(ragdoll != null ? ragdoll.SlamScore : 0);
            Respawn(safePos, safeYaw);
        }

        /// <summary>Its sounds come from where it is (the rival's), instead of from the camera.</summary>
        public void SoundIn3D() => sfx.Make3D();

        // ------------------------------------------------------------------ animation

        void UpdateRig(ControlFrame f, float dt)
        {
            var rs = new SkaterRig.RigState { ArmsOut = 0.15f, Grind = -1, NearSide = 1 };
            switch (State)
            {
                case SkaterState.Ground:
                {
                    bool windup = IsWindup(f);
                    // charging the pop sinks lower
                    rs.Crouch = windup ? Mathf.Lerp(0.88f, 1f, PopCharge) : manual ? 0.2f : primo ? 0.25f : powersliding ? 0.55f : pumping ? 0.5f
                        : f.Crouch ? 0.5f : f.Brake ? 0.3f : 0.16f + Mathf.Clamp01(Mathf.Abs(speed) / 8f) * 0.22f;
                    rs.Windup = windup;
                    rs.WindupNollie = windup && f.Flick.y > 0f;
                    rs.NoComplySet = footDown;
                    float back = speed < -0.05f ? -1f : 1f;
                    rs.Lean = primo ? 0f : Mathf.Clamp(lean * Mathf.Clamp01(Mathf.Abs(speed) / 4f), -1f, 1f) * back;
                    rs.Manual = manual ? (noseManual ? 2 : 1) : 0;
                    // the stick's side as you look along the way you're rolling: rolling fakie that's the board's other side
                    rs.Primo = primo ? primoSide * (int)back : 0;
                    rs.ArmsOut = manual || primo ? 0.7f : powersliding ? 0.6f : 0.15f;
                    rs.Fakie = speed < -0.05f;
                    rs.Powerslide = powersliding ? slideDir : 0f;
                    rs.Rolling = true;
                    rs.WheelSpeed = speed;
                    break;
                }
                case SkaterState.Air:
                    // the knees come up as the board does (the rig's tuck), so the hips only sink a little
                    // a body flip tucks right up, holding the board under the feet (an indy) unless already grabbing
                    rs.Crouch = grabbing || bodyFlipDir != 0 ? 1f : 0.22f;
                    rs.LandIn = landIn;
                    rs.Grab = grabbing ? grabKind : bodyFlipDir != 0 ? GrabBook.Indy : 0;
                    rs.BodyFlip = bodyFlip;
                    rs.ArmsOut = 0.45f;
                    rs.Fakie = takeoffFakie;
                    rs.SpinRate = spinVel;
                    break;
                case SkaterState.Grind:
                    rs.Crouch = GrindBook.Get(grind).Slide ? 0.4f : 0.35f;
                    rs.ArmsOut = 0.85f;
                    rs.Grind = (int)grind;
                    rs.NearSide = nearSide;
                    rs.Fakie = grindFakie;
                    break;
                case SkaterState.WallRide:
                    rs.Crouch = 0.45f;
                    rs.ArmsOut = 0.9f;
                    rs.Rolling = true;
                    rs.WheelSpeed = wallVel.magnitude * (wallFakie ? -1f : 1f);
                    rs.Fakie = wallFakie;
                    rs.WallRide = true;
                    break;
            }
            rig.Animate(dt, rs);
        }
    }
}
