using UnityEngine;

namespace FlickCity
{
    public enum TrickId
    {
        Ollie, Kickflip, Heelflip, FSShove, BSShove, VarialKickflip, VarialHeelflip, TreFlip, LaserFlip,
        DoubleKickflip, DoubleHeelflip, TripleKickflip, TripleHeelflip,
        FS360Shove, BS360Shove, Hardflip, InwardHeelflip, Impossible,
        Hardflip360, InwardHeelflip360,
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
        };

        public static TrickDef Get(TrickId id) => defs[(int)id];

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
        };

        public static GrindDef Get(GrindId id) => defs[(int)id];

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

    /// <summary>Grabs, picked by where the trick stick is held in the air.</summary>
    public static class GrabBook
    {
        // 1 indy, 2 melon, 3 tail grab, 4 nose grab, 5 mute, 6 method, 7 crail, 8 stalefish
        static readonly string[] names = { "", "Indy", "Melon", "Tail Grab", "Nose Grab", "Mute", "Method", "Crail", "Stalefish" };
        static readonly float[] rates = { 0f, 300f, 300f, 280f, 280f, 320f, 360f, 340f, 360f };

        public static string Name(int g) => names[g];
        public static float Rate(int g) => rates[g];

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
