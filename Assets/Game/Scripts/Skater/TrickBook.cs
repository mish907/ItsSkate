using UnityEngine;

namespace FlickCity
{
    public enum TrickId
    {
        Ollie, Kickflip, Heelflip, FSShove, BSShove, VarialKickflip, VarialHeelflip, TreFlip, LaserFlip,
        DoubleKickflip, DoubleHeelflip, TripleKickflip, TripleHeelflip,
        FS360Shove, BS360Shove, Hardflip, InwardHeelflip, Impossible,
        Hardflip360, InwardHeelflip360,
        // (added later, so they go on the end: the numbers above stay the same)
        QuadKickflip, QuadHeelflip,
        BackfootKickflip, BackfootHeelflip,   // late flips flicked off the tail by the back foot
        NoComply,   // an ollie with the front foot stepped off onto the ground: the back foot pops the board up to it
    }

    public struct TrickDef
    {
        public string Name;
        public int Points;
        public float Flip;      // board roll around its nose-tail axis, degrees: + brings the toe edge up first (kickflips)
        public float Shove;     // board spin around its up axis, degrees
        public float Wrap;      // board tumbling end over end (impossibles), degrees, the way the pop tipped it
        public float Duration;  // seconds until the board is caught (0 = nothing to catch)
        public float Pop;       // pop height multiplier

        public TrickDef(string name, int points, float flip, float shove, float wrap, float duration, float pop)
        {
            Name = name; Points = points; Flip = flip; Shove = shove; Wrap = wrap; Duration = duration; Pop = pop;
        }
    }

    /// <summary>The flip tricks the trick stick can do.</summary>
    public static class TrickBook
    {
        static readonly TrickDef[] defs =
        {
            new TrickDef("Ollie", 100, 0f, 0f, 0f, 0f, 1.00f),
            new TrickDef("Kickflip", 300, 360f, 0f, 0f, 0.34f, 1.03f),
            new TrickDef("Heelflip", 300, -360f, 0f, 0f, 0.34f, 1.03f),
            new TrickDef("FS Pop Shove-it", 250, 0f, -180f, 0f, 0.29f, 0.96f),
            new TrickDef("BS Pop Shove-it", 250, 0f, 180f, 0f, 0.29f, 0.96f),
            new TrickDef("Varial Kickflip", 500, 360f, 180f, 0f, 0.38f, 1.05f),
            new TrickDef("Varial Heelflip", 500, -360f, -180f, 0f, 0.38f, 1.05f),
            new TrickDef("360 Flip", 800, 360f, 360f, 0f, 0.45f, 1.08f),
            new TrickDef("Laser Flip", 800, -360f, -360f, 0f, 0.45f, 1.08f),
            new TrickDef("Double Kickflip", 600, 720f, 0f, 0f, 0.44f, 1.06f),
            new TrickDef("Double Heelflip", 600, -720f, 0f, 0f, 0.44f, 1.06f),
            new TrickDef("Triple Kickflip", 1000, 1080f, 0f, 0f, 0.53f, 1.08f),
            new TrickDef("Triple Heelflip", 1000, -1080f, 0f, 0f, 0.53f, 1.08f),
            new TrickDef("FS 360 Shove-it", 550, 0f, -360f, 0f, 0.38f, 1.00f),
            new TrickDef("BS 360 Shove-it", 550, 0f, 360f, 0f, 0.38f, 1.00f),
            new TrickDef("Hardflip", 650, 360f, -180f, 0f, 0.40f, 1.05f),
            new TrickDef("Inward Heelflip", 650, -360f, 180f, 0f, 0.40f, 1.05f),
            new TrickDef("Impossible", 700, 0f, 0f, 360f, 0.40f, 1.04f),
            new TrickDef("360 Hardflip", 900, 360f, -360f, 0f, 0.46f, 1.09f),
            new TrickDef("360 Inward Heelflip", 900, -360f, 360f, 0f, 0.46f, 1.09f),
            new TrickDef("Quad Kickflip", 1500, 1440f, 0f, 0f, 0.62f, 1.10f),
            new TrickDef("Quad Heelflip", 1500, -1440f, 0f, 0f, 0.62f, 1.10f),
            new TrickDef("Backfoot Kickflip", 400, 360f, 0f, 0f, 0.34f, 1.03f),
            new TrickDef("Backfoot Heelflip", 400, -360f, 0f, 0f, 0.34f, 1.03f),
            // the rider jumps off the foot on the ground, not off the board: a little lower than an ollie
            new TrickDef("No Comply", 200, 0f, 0f, 0f, 0f, 0.88f),
        };

        public static TrickDef Get(TrickId id) => defs[(int)id];

        /// <summary>
        /// Rolling fakie, the natural back foot pops the end in front: with a body 180 an ollie is a Half-Cab, with a
        /// 360 a Cab, and a kickflip or heelflip with a 180 a Half-Cab Flip / Heelflip. Null when there's no such name.
        /// </summary>
        public static string CabName(TrickId id, int deg, bool frontside)
        {
            string side = frontside ? "FS " : "BS ";
            if (deg == 180)
            {
                if (id == TrickId.Ollie) return side + "Half-Cab";
                if (id == TrickId.Kickflip) return side + "Half-Cab Flip";
                if (id == TrickId.Heelflip) return side + "Half-Cab Heelflip";
            }
            if (deg == 360 && id == TrickId.Ollie) return side + "Cab";
            return null;
        }

        /// <summary>
        /// Names for a flip trick done with a 180 body spin, the way skaters call them
        /// ("BS Flip" rather than "Kickflip + BS 180"). Null when there is no special name.
        /// </summary>
        public static string SpinName(TrickId id, bool frontside)
        {
            switch (id)
            {
                case TrickId.Ollie: return frontside ? "FS 180" : "BS 180";
                case TrickId.Kickflip: return frontside ? "FS Flip" : "BS Flip";
                case TrickId.Heelflip: return frontside ? "FS Heelflip" : "BS Heelflip";
                case TrickId.BS360Shove: return frontside ? null : "Bigspin";
                case TrickId.FS360Shove: return frontside ? "FS Bigspin" : null;
                case TrickId.TreFlip: return frontside ? null : "Bigspin Flip";
                case TrickId.LaserFlip: return frontside ? "FS Bigspin Heelflip" : null;
                default: return null;
            }
        }
    }

    public enum GrindId
    {
        FiftyFifty, FiveO, Nosegrind, Smith, Feeble, Crooked, Overcrook, Willy, Suski,
        Boardslide, Lipslide, Noseslide, Tailslide, Bluntslide, Nosebluntslide,
        Salad, Overwilly,
        Darkslide,   // a slide with the board upside down, grip on the rail and the feet on its underside
    }

    public struct GrindDef
    {
        public string Name;
        public int Points;      // for locking in
        public float Rate;      // points per second held
        public float Friction;  // slow-down on the flat, m/s²
        public bool Slide;      // on the deck (wood), not the trucks

        public GrindDef(string name, int points, float rate, float friction, bool slide)
        {
            Name = name; Points = points; Rate = rate; Friction = friction; Slide = slide;
        }
    }

    /// <summary>
    /// Grinds and slides. Which one you get comes from the board's angle to the rail (straight or sideways) and which
    /// way the trick stick is pushed, read against the side the rail is on: down is the tail, up the nose, and the
    /// sideways part is toward the rail or away from it. Straight: toward 50-50, down and toward 5-0 (the tail
    /// grind), up and toward nosegrind, down feeble, up crooked, down and away smith, up and away overcrook, away
    /// willy. Sideways: toward boardslide (lipslide if the tail went over), down and toward tailslide, up and toward
    /// noseslide, down bluntslide, up nosebluntslide.
    /// </summary>
    public static class GrindBook
    {
        static readonly GrindDef[] defs =
        {
            new GrindDef("50-50 Grind", 100, 120f, 0.8f, false),
            new GrindDef("5-0 Grind", 120, 170f, 1.1f, false),
            new GrindDef("Nosegrind", 140, 200f, 1.2f, false),
            new GrindDef("Smith Grind", 180, 240f, 1.4f, false),
            new GrindDef("Feeble Grind", 180, 240f, 1.4f, false),
            new GrindDef("Crooked Grind", 200, 260f, 1.5f, false),
            new GrindDef("Overcrook", 220, 280f, 1.5f, false),
            new GrindDef("Willy Grind", 170, 220f, 1.3f, false),
            new GrindDef("Suski Grind", 170, 220f, 1.3f, false),
            new GrindDef("Boardslide", 120, 150f, 1.7f, true),
            new GrindDef("Lipslide", 150, 180f, 1.7f, true),
            new GrindDef("Noseslide", 160, 200f, 2.0f, true),
            new GrindDef("Tailslide", 160, 200f, 2.0f, true),
            new GrindDef("Bluntslide", 220, 280f, 2.3f, true),
            new GrindDef("Nosebluntslide", 240, 300f, 2.3f, true),
            new GrindDef("Salad Grind", 190, 250f, 1.4f, false),
            new GrindDef("Overwilly", 210, 270f, 1.4f, false),
            // grip tape on the rail drags harder than wood
            new GrindDef("Darkslide", 320, 340f, 2.6f, true),
        };

        public static GrindDef Get(GrindId id) => defs[(int)id];

        /// <summary>
        /// How hard it is to stay balanced on (Skater's balance meter): 1 for a 50-50 or a boardslide, more for a grind on
        /// one truck or hanging off the rail, most for the bluntslides and the darkslide. It scales how fast the balance
        /// wobbles and tips.
        /// </summary>
        public static float Balance(GrindId g)
        {
            switch (g)
            {
                case GrindId.FiftyFifty: case GrindId.Boardslide: return 1f;
                case GrindId.Lipslide: case GrindId.FiveO: return 1.1f;
                case GrindId.Nosegrind: case GrindId.Noseslide: case GrindId.Tailslide: return 1.2f;
                case GrindId.Willy: case GrindId.Suski: case GrindId.Smith: case GrindId.Feeble: case GrindId.Crooked: return 1.3f;
                case GrindId.Overcrook: case GrindId.Overwilly: case GrindId.Salad: return 1.4f;
                default: return 1.5f;   // the bluntslides, the darkslide
            }
        }

        /// <summary>
        /// Pushing the same way again in the middle of a grind turns it into its other version: a smith with the nose
        /// lifted is a salad grind, a willy over the far side an overwilly, a feeble with the nose up a suski, a
        /// boardslide (or lipslide) flipped over onto its grip a darkslide (and back). Returns the grind itself when it
        /// has no other version.
        /// </summary>
        public static GrindId Variant(GrindId g)
        {
            switch (g)
            {
                case GrindId.Smith: return GrindId.Salad;
                case GrindId.Salad: return GrindId.Smith;
                case GrindId.Willy: return GrindId.Overwilly;
                case GrindId.Overwilly: return GrindId.Willy;
                case GrindId.Feeble: return GrindId.Suski;
                case GrindId.Suski: return GrindId.Feeble;
                case GrindId.Boardslide: case GrindId.Lipslide: return GrindId.Darkslide;
                case GrindId.Darkslide: return GrindId.Boardslide;
                default: return g;
            }
        }

        /// <param name="stick">Which way the trick stick is pushed (screen left/right, up = the nose).</param>
        /// <param name="railSide">Which side the rail was on as you came onto it: +1 your right, -1 your left.</param>
        public static GrindId Pick(bool sideways, Vector2 stick, float railSide)
        {
            // 0 up, 2 toward the rail, 4 down, 6 away from it (eighths of a turn)
            float a = Mathf.Atan2(stick.x * railSide, stick.y) * Mathf.Rad2Deg;
            int dir = Mathf.RoundToInt((a < 0f ? a + 360f : a) / 45f) % 8;
            if (sideways)
            {
                switch (dir)
                {
                    case 3: return GrindId.Tailslide;
                    case 1: return GrindId.Noseslide;
                    case 4: case 5: return GrindId.Bluntslide;
                    case 0: case 7: return GrindId.Nosebluntslide;
                    default: return GrindId.Boardslide;
                }
            }
            switch (dir)
            {
                case 3: return GrindId.FiveO;
                case 1: return GrindId.Nosegrind;
                case 4: return GrindId.Feeble;
                case 0: return GrindId.Crooked;
                case 5: return GrindId.Smith;
                case 7: return GrindId.Overcrook;
                case 6: return GrindId.Willy;
                default: return GrindId.FiftyFifty;
            }
        }

        /// <summary>How slippery each kind of grind line is (metal rails are fastest).</summary>
        public static float SurfaceFriction(string kind) => kind == "Rail" ? 0.8f : kind == "Curb" ? 1.25f : 1f;
    }

    /// <summary>
    /// Grabs. The eight plain ones are picked by where the trick stick is held in the air (on the trick board, the part
    /// of it held). While holding one, sliding to another part of it tweaks it into an advanced grab: toward the nose
    /// (a bone, the front leg straightened), toward the tail (the back leg), or across to the other edge (a tuck knee,
    /// or a two-handed version). Grabs are plain ints (0 none) so a challenge or the rival can copy one.
    /// </summary>
    public static class GrabBook
    {
        // the plain grabs: 1 indy, 2 melon, 3 tail grab, 4 nose grab, 5 mute, 6 method, 7 crail, 8 stalefish
        public const int Indy = 1, Melon = 2, TailGrab = 3, NoseGrab = 4, Mute = 5, Method = 6, Crail = 7, Stalefish = 8;
        // the advanced ones
        public const int Nosebone = 9, Tailbone = 10, TuckKnee = 11,
            MuteNosebone = 12, MuteTailbone = 13, MuteTuckKnee = 14,
            StaleNosebone = 15, StaleTailbone = 16, StaleTuckKnee = 17,
            BSTweak = 18, Stiffy = 19, DoubleGrab = 20,
            ChristAir = 21, Coffin = 22, CrossBone = 23,
            RocketAir = 24, FSShiftyNose = 25, BSShiftyNose = 26,
            NoFootAir = 27, FSShiftyTail = 28, BSShiftyTail = 29;
        public const int Count = 30;

        static readonly string[] names =
        {
            "", "Indy", "Melon", "Tail Grab", "Nose Grab", "Mute", "Method", "Crail", "Stalefish",
            "Nosebone", "Tailbone", "Tuck Knee",
            "Mute Nosebone", "Mute Tailbone", "Mute Tuck Knee",
            "Stale Nosebone", "Stale Tailbone", "Stale Tuck Knee",
            "BS Tweak", "Stiffy", "Double Grab",
            "Christ Air", "Coffin", "Cross Bone",
            "Rocket Air", "FS Shifty Nose Grab", "BS Shifty Nose Grab",
            "No-foot Air", "FS Shifty Tail Grab", "BS Shifty Tail Grab",
        };
        static readonly float[] rates =
        {
            0f, 300f, 300f, 280f, 280f, 320f, 360f, 340f, 360f,
            420f, 420f, 400f,
            460f, 460f, 440f,
            480f, 480f, 460f,
            420f, 440f, 460f,
            560f, 540f, 500f,
            520f, 420f, 420f,
            600f, 420f, 420f,
        };

        // for each plain grab, what sliding toward the nose, toward the tail, or across gives (0 = nothing)
        static readonly int[,] tweaks =
        {
            { 0, 0, 0 },                              // (none)
            { Nosebone, Tailbone, TuckKnee },         // indy
            { BSTweak, Stiffy, DoubleGrab },          // melon
            { NoFootAir, 0, 0 },                      // tail grab (sideways: the shifties, below)
            { 0, RocketAir, 0 },                      // nose grab (sideways: the shifties)
            { MuteNosebone, MuteTailbone, MuteTuckKnee },
            { ChristAir, Coffin, CrossBone },         // method
            { 0, 0, 0 },                              // crail
            { StaleNosebone, StaleTailbone, StaleTuckKnee },
        };

        public static string Name(int g) => g > 0 && g < Count ? names[g] : "";
        public static float Rate(int g) => g > 0 && g < Count ? rates[g] : 0f;
        public static bool IsAdvanced(int g) => g > Stalefish && g < Count;

        /// <summary>
        /// The advanced grab made by sliding from the plain grab's spot (stick zone <paramref name="from"/>) to zone
        /// <paramref name="to"/>, or 0 when that slide doesn't make one.
        /// </summary>
        public static int Tweak(int plain, int from, int to)
        {
            if (plain <= 0 || plain > Stalefish || from < 0 || to < 0 || from == to) return 0;
            Vector2 a = Dir(from), b = Dir(to);
            if (from == FlickStick.N || from == FlickStick.S)
            {
                // the nose or the tail: sideways is a shifty (the right edge frontside), the other end its own move
                if (b.x > 0.3f) return from == FlickStick.N ? FSShiftyNose : FSShiftyTail;
                if (b.x < -0.3f) return from == FlickStick.N ? BSShiftyNose : BSShiftyTail;
                return tweaks[plain, from == FlickStick.N ? 1 : 0];
            }
            if (Mathf.Sign(b.x) == -Mathf.Sign(a.x) && Mathf.Abs(b.x) > 0.3f) return tweaks[plain, 2];   // across
            if (b.y > a.y + 0.2f) return tweaks[plain, 0];                                              // toward the nose
            if (b.y < a.y - 0.2f) return tweaks[plain, 1];                                              // toward the tail
            return 0;
        }

        static Vector2 Dir(int zone) => new Vector2(Mathf.Sin(zone * 45f * Mathf.Deg2Rad), Mathf.Cos(zone * 45f * Mathf.Deg2Rad));

        /// <summary>Where on the stick a plain grab is held (FlickStick zone); -1 for an advanced one.</summary>
        public static int Home(int g)
        {
            for (int z = 0; z < 8; z++)
                if (FromHold(z) == g) return z;
            return -1;
        }

        /// <summary>The plain grab an advanced one is a tweak of (itself if it's plain).</summary>
        public static int Plain(int g)
        {
            if (g <= Stalefish) return g;
            for (int p = 1; p <= Stalefish; p++)
                for (int k = 0; k < 3; k++)
                    if (tweaks[p, k] == g) return p;
            if (g == FSShiftyNose || g == BSShiftyNose) return NoseGrab;
            if (g == FSShiftyTail || g == BSShiftyTail) return TailGrab;
            return 0;
        }

        public static int FromHold(int hold)
        {
            switch (hold)
            {
                case FlickStick.E: return 1;
                case FlickStick.W: return 2;
                case FlickStick.S: return 3;
                case FlickStick.N: return 4;
                case FlickStick.NE: return 5;
                case FlickStick.NW: return 6;
                case FlickStick.SE: return 7;
                case FlickStick.SW: return 8;
                default: return 0;
            }
        }
    }
}
