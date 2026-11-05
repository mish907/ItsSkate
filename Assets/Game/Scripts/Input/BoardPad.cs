using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The trick board: a skateboard seen from above, drawn on the screen with its nose up. You do tricks on it the
    /// way you'd use your feet on a real board. Where a finger first touches decides where the move starts:
    /// the tail (pressed down, ready to pop), the nose (a nollie), an edge (the far side of a 360), a corner, or the
    /// middle (in the air: a quick flick out of there is a late trick). From there the finger's movement drives the same
    /// 8-zone trick reader as the stick (<see cref="FlickStick"/>), so the moves are the same shapes: from the tail
    /// straight up the board is an ollie, up and off the nose's right corner a kickflip, round the right edge a BS
    /// shove-it, from the left edge round the tail and off the right corner a 360 flip.
    /// Only the start is placed on the board. After that the move is measured from where the finger came down, in
    /// <see cref="Scale"/> pixels per stick unit, so a short swipe works and the finger can run off the board.
    /// This class is plain maths (screen pixels in, stick values out), so FlickStickTests can play finger paths through it.
    /// </summary>
    public class BoardPad
    {
        /// <summary>The board's middle, in screen pixels (origin bottom-left).</summary>
        public Vector2 Center;
        /// <summary>The board's drawn length (nose to tail) and width, in pixels.</summary>
        public float Length = 600f, Width = 200f;

        /// <summary>
        /// A finger on the tail, nose, an edge or a corner starts this far out on the stick: past the rim (the move has
        /// begun) and far enough back that the skater crouches ready to pop. Not further: from out here a short slide
        /// along the tail already swings far enough round for a shove-it part (a varial's), and a swipe up the board
        /// crosses the middle soon enough that a little drift doesn't make it a flip. (Manuals on the board are a tap
        /// then a hold, so resting a thumb on the tail is only getting ready.)
        /// </summary>
        public const float StartMag = 0.66f;

        /// <summary>Past this far along the board from the middle (as a share of half the length) is the tail or the nose.</summary>
        public const float EndZone = 0.36f;
        /// <summary>In the middle stretch, past this far across (as a share of half the width) is an edge.</summary>
        public const float SideZone = 0.5f;
        /// <summary>On the tail or the nose, past this far across is its corner.</summary>
        public const float CornerZone = 0.8f;

        /// <summary>Pixels of finger travel per stick unit, up and down the board: from the tail to the nose's rim is a third of it.</summary>
        public float Scale => Length * 0.24f;

        /// <summary>
        /// Sideways, a stick unit is this much longer. A move starts out at the rim (the tail), so by the time a swipe
        /// up the board reaches the nose's side of the stick its sideways drift has grown about 2.6 times as an angle:
        /// a thumb that wanders 10° would already be a kickflip. Counting sideways movement a little less keeps an
        /// ollie that drifts up to about 11° an ollie, while a flip flicked out at an angle (past the nose's corner) is
        /// still a flip, and shove-it swings only have to go a little past the board's edge.
        /// </summary>
        public const float Sideways = 1.3f;

        /// <summary>Where the current touch came down, and the stick value it started at.</summary>
        public Vector2 Origin { get; private set; }
        public Vector2 StartStick { get; private set; }
        /// <summary>The part of the board the current touch started on (a <see cref="FlickStick"/> zone), or -1 for the middle.</summary>
        public int StartZone { get; private set; } = -1;

        /// <summary>
        /// Lays the board out round <paramref name="center"/> (screen pixels, origin bottom-left), sized for a thumb from
        /// <paramref name="screenHeight"/> and <paramref name="dpi"/>.
        /// </summary>
        public void Place(Vector2 center, float screenHeight, float dpi)
        {
            if (dpi < 1f) dpi = 160f;
            Length = Mathf.Clamp(dpi * 1.75f, screenHeight * 0.42f, screenHeight * 0.62f);
            Width = Length * 0.34f;
            Center = center;
        }

        /// <summary>Which part of the board a screen point is on: a FlickStick zone (N = the nose ...), or -1 for the middle.</summary>
        public int ZoneAt(Vector2 p)
        {
            float along = (p.y - Center.y) / (Length * 0.5f);   // -1 the tail's end .. 1 the nose's end
            float across = (p.x - Center.x) / (Width * 0.5f);   // -1 the left edge .. 1 the right edge
            if (along <= -EndZone || along >= EndZone)
            {
                bool nose = along > 0f;
                if (across >= CornerZone) return nose ? FlickStick.NE : FlickStick.SE;
                if (across <= -CornerZone) return nose ? FlickStick.NW : FlickStick.SW;
                return nose ? FlickStick.N : FlickStick.S;
            }
            if (across >= SideZone) return FlickStick.E;
            if (across <= -SideZone) return FlickStick.W;
            return -1;
        }

        /// <summary>The unit stick direction of a zone (0 = up, clockwise).</summary>
        public static Vector2 ZoneDir(int zone) =>
            new Vector2(Mathf.Sin(zone * 45f * Mathf.Deg2Rad), Mathf.Cos(zone * 45f * Mathf.Deg2Rad));

        /// <summary>A finger comes down on the board at screen point p: returns the stick value it starts at.</summary>
        public Vector2 Begin(Vector2 p)
        {
            Origin = p;
            StartZone = ZoneAt(p);
            if (StartZone >= 0) StartStick = ZoneDir(StartZone) * StartMag;
            else
            {
                // the middle: a little way toward where on it, but well inside the stick's centre
                float along = (p.y - Center.y) / (Length * 0.5f), across = (p.x - Center.x) / (Width * 0.5f);
                StartStick = Vector2.ClampMagnitude(new Vector2(across * 0.12f, along * 0.25f), 0.15f);
            }
            return StartStick;
        }

        /// <summary>The stick value for the finger now at screen point p.</summary>
        public Vector2 StickAt(Vector2 p)
        {
            Vector2 d = p - Origin;
            return Vector2.ClampMagnitude(StartStick + new Vector2(d.x / (Scale * Sideways), d.y / Scale), 1f);
        }

        /// <summary>Where on the drawn board a start spot shows (for the dot marking where the move began).</summary>
        public Vector2 ScreenOf(Vector2 stick) =>
            Center + new Vector2(stick.x * Width * 0.5f * 0.75f / StartMag, stick.y * Length * 0.5f * 0.8f / StartMag);
    }
}
