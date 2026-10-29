namespace FlickCity
{
    public enum TrickId { Ollie, Kickflip, Heelflip, FSShove, BSShove, VarialKickflip, VarialHeelflip, TreFlip, LaserFlip }

    public struct TrickDef
    {
        public string Name;
        public int Points;
        public float Flip;      // board roll around its nose-tail axis, degrees
        public float Shove;     // board spin around its up axis, degrees
        public float Duration;  // seconds until the board is caught (0 = nothing to catch)
        public float Pop;       // pop height multiplier

        public TrickDef(string name, int points, float flip, float shove, float duration, float pop)
        {
            Name = name; Points = points; Flip = flip; Shove = shove; Duration = duration; Pop = pop;
        }
    }

    /// <summary>The flip tricks the trick stick can do.</summary>
    public static class TrickBook
    {
        static readonly TrickDef[] defs =
        {
            new TrickDef("Ollie", 100, 0f, 0f, 0f, 1.00f),
            new TrickDef("Kickflip", 300, -360f, 0f, 0.42f, 1.03f),
            new TrickDef("Heelflip", 300, 360f, 0f, 0.42f, 1.03f),
            new TrickDef("FS Pop Shove-it", 250, 0f, -180f, 0.36f, 0.96f),
            new TrickDef("BS Pop Shove-it", 250, 0f, 180f, 0.36f, 0.96f),
            new TrickDef("Varial Kickflip", 500, -360f, 180f, 0.48f, 1.05f),
            new TrickDef("Varial Heelflip", 500, 360f, -180f, 0.48f, 1.05f),
            new TrickDef("360 Flip", 800, -360f, 360f, 0.56f, 1.08f),
            new TrickDef("Laser Flip", 800, 360f, -360f, 0.56f, 1.08f),
        };

        public static TrickDef Get(TrickId id) => defs[(int)id];
    }
}
