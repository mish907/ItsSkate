using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The HUD, laid out like the console skate games: while you ride there's almost nothing on screen. The trick
    /// line sits low in the middle (the tricks in the combo, with its points and multiplier underneath), a location
    /// banner slides in when you arrive at a spot, and the score and the buttons stay small in the corners. Text is
    /// bold, capitalised and condensed (squeezed sideways), with an outline so it reads on bright concrete.
    /// Drawn with IMGUI so it needs no scene setup. Buttons are hit-tested by SkateControls so they work with
    /// several fingers on the screen.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public enum Button { None, Reset, Camera, Spot, Help, Graphics, Customize }

        public static readonly Color Accent = new Color(1f, 0.80f, 0.22f);
        public static readonly Color BailRed = new Color(1f, 0.36f, 0.30f);
        const float Condense = 0.8f;

        public bool HelpVisible { get; set; }
        /// <summary>The customise screen is up: it draws itself and the HUD stays out of the way.</summary>
        public bool MenuVisible { get; set; }
        public string SpotName = "";
        public GUIStyle SmallCentered => smallCentered ?? GUI.skin.label;

        Skater skater;
        ScoreKeeper score;
        SkateControls controls;
        readonly Rect[] rects = new Rect[7];
        string flashBig = "", flashSmall = "";
        Color flashColor = Color.white;
        float flashTimer;

        // the trick line: a punch when a trick joins the combo, and the finished combo lingering after it ends
        int lastCount;
        float punch;
        string endText = "";
        long endValue;
        bool endBanked;
        float endTimer;

        string banner = "";
        float bannerTimer;

        GUIStyle big, smallCentered, button, help, title, trick, points, bannerStyle, label;
        int styledFor = -1;
        Texture2D white;

        public void Init(Skater s, ScoreKeeper sc, SkateControls c)
        {
            skater = s;
            score = sc;
            controls = c;
        }

        public void Flash(string bigText, string smallText, Color color)
        {
            flashBig = bigText;
            flashSmall = smallText;
            flashColor = color;
            flashTimer = 2.2f;
        }

        /// <summary>A combo was banked (rolled away clean) or lost (bailed): it stays on the trick line for a moment.</summary>
        public void ComboEnded(long value, string text, bool banked)
        {
            endText = text;
            endValue = value;
            endBanked = banked;
            endTimer = banked ? 1.8f : 1.4f;
            lastCount = 0;
        }

        /// <summary>The name of the place slides in at the top left, the way the skate games announce a spot.</summary>
        public void ShowLocation(string name)
        {
            SpotName = name;
            banner = name;
            bannerTimer = 3.2f;
        }

        public static Rect SafeGuiRect()
        {
            Rect sa = Screen.safeArea;
            return new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
        }

        static float Unit => Screen.height / 20f;

        void Layout()
        {
            Rect safe = SafeGuiRect();
            float u = Unit, h = u * 1.25f, gap = u * 0.25f;
            float x = safe.xMax - gap * 1.6f;
            float y = safe.y + gap * 1.6f;
            Place(Button.Help, ref x, y, u * 1.4f, h, gap);
            Place(Button.Reset, ref x, y, u * 2.5f, h, gap);
            Place(Button.Camera, ref x, y, u * 2.1f, h, gap);
            Place(Button.Spot, ref x, y, u * 2.3f, h, gap);
            Place(Button.Graphics, ref x, y, u * 2.1f, h, gap);
            Place(Button.Customize, ref x, y, u * 2.9f, h, gap);
        }

        void Place(Button b, ref float right, float y, float w, float h, float gap)
        {
            rects[(int)b] = new Rect(right - w, y, w, h);
            right -= w + gap;
        }

        public Button HitButton(Vector2 gui)
        {
            if (MenuVisible) return Button.None;
            Layout();
            for (int i = 1; i < rects.Length; i++)
                if (rects[i].Contains(gui)) return (Button)i;
            return Button.None;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            flashTimer -= dt;
            endTimer -= dt;
            bannerTimer -= dt;
            punch = Mathf.Max(0f, punch - dt * 5f);
            if (score != null)
            {
                int n = score.ComboCount;
                if (n > lastCount) punch = 1f;
                if (score.HasCombo) endTimer = 0f;
                lastCount = n;
            }
        }

        void EnsureStyles()
        {
            if (white == null)
            {
                white = new Texture2D(1, 1);
                white.SetPixel(0, 0, Color.white);
                white.Apply();
            }
            if (styledFor == Screen.height && big != null) return;
            styledFor = Screen.height;
            float u = Unit;
            big = Style(Mathf.RoundToInt(u * 1.7f), TextAnchor.MiddleCenter, FontStyle.Bold);
            title = Style(Mathf.RoundToInt(u * 2.1f), TextAnchor.UpperCenter, FontStyle.Bold);
            smallCentered = Style(Mathf.RoundToInt(u * 0.55f), TextAnchor.MiddleCenter, FontStyle.Normal);
            label = Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleLeft, FontStyle.Bold);
            button = Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleCenter, FontStyle.Bold);
            trick = Style(Mathf.RoundToInt(u * 0.9f), TextAnchor.MiddleCenter, FontStyle.Bold);
            points = Style(Mathf.RoundToInt(u * 1.3f), TextAnchor.MiddleCenter, FontStyle.Bold);
            bannerStyle = Style(Mathf.RoundToInt(u * 1.55f), TextAnchor.MiddleLeft, FontStyle.Bold);
            help = Style(Mathf.RoundToInt(u * 0.42f), TextAnchor.UpperLeft, FontStyle.Normal);
            help.wordWrap = true;
            help.richText = true;
        }

        static GUIStyle Style(int size, TextAnchor anchor, FontStyle fs)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, size), alignment = anchor, fontStyle = fs, wordWrap = false };
            s.normal.textColor = Color.white;
            return s;
        }

        // HUD text: condensed about the side it's anchored to (scale > 1 makes it bigger round the same point),
        // with a dark outline and a soft drop shadow.
        void Text(Rect r, string text, GUIStyle style, Color color, float scale = 1f)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextAnchor a = style.alignment;
            float px = a == TextAnchor.UpperLeft || a == TextAnchor.MiddleLeft || a == TextAnchor.LowerLeft ? r.x
                : a == TextAnchor.UpperRight || a == TextAnchor.MiddleRight || a == TextAnchor.LowerRight ? r.xMax : r.center.x;
            Vector2 pivot = new Vector2(px, r.center.y);
            float sx = Condense * scale, sy = scale;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(pivot, Quaternion.identity, new Vector3(sx, sy, 1f)) *
                         Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
            // the rect in the squeezed space that lands back on r
            var lr = new Rect(pivot.x + (r.x - pivot.x) / sx, pivot.y + (r.y - pivot.y) / sy, r.width / sx, r.height / sy);

            Color keep = style.normal.textColor;
            float o = Mathf.Max(1f, style.fontSize * 0.055f);
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.35f);
            GUI.Label(new Rect(lr.x + o * 1.2f, lr.y + o * 2.2f, lr.width, lr.height), text, style);
            style.normal.textColor = new Color(0.03f, 0.03f, 0.04f, color.a * 0.85f);
            GUI.Label(new Rect(lr.x - o, lr.y - o, lr.width, lr.height), text, style);
            GUI.Label(new Rect(lr.x + o, lr.y - o, lr.width, lr.height), text, style);
            GUI.Label(new Rect(lr.x - o, lr.y + o, lr.width, lr.height), text, style);
            GUI.Label(new Rect(lr.x + o, lr.y + o, lr.width, lr.height), text, style);
            style.normal.textColor = color;
            GUI.Label(lr, text, style);
            style.normal.textColor = keep;
            GUI.matrix = old;
        }

        // The old plain shadowed text, for the help screen's small print.
        void Shadow(Rect r, string text, GUIStyle style, Color color)
        {
            Color old = style.normal.textColor;
            float o = Mathf.Max(1f, style.fontSize * 0.07f);
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.7f);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = Color.white;
        }

        // a rounded box (IMGUI rounds the corners itself)
        void Pill(Rect r, Color c)
        {
            GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0f, c, 0f, r.height * 0.3f);
        }

        void OnGUI()
        {
            if (score == null || MenuVisible) return;
            EnsureStyles();
            Layout();
            Rect safe = SafeGuiRect();
            float u = Unit;

            if (!HelpVisible)
            {
                DrawCorner(safe, u);
                DrawBanner(safe, u);
                DrawTrickLine(safe, u);
            }

            // big messages (bails, slams, settings)
            if (flashTimer > 0f && !HelpVisible)
            {
                float a = Mathf.Clamp01(flashTimer / 0.4f);
                float pop = 1f + 0.25f * Mathf.Clamp01((flashTimer - 1.9f) / 0.3f);
                Color col = new Color(flashColor.r, flashColor.g, flashColor.b, a);
                Text(new Rect(safe.x, safe.y + safe.height * 0.28f, safe.width, u * 2f), flashBig.ToUpperInvariant(), big, col, pop);
                if (!string.IsNullOrEmpty(flashSmall))
                    Text(new Rect(safe.x, safe.y + safe.height * 0.28f + u * 1.9f, safe.width, u), flashSmall.ToUpperInvariant(),
                        button, new Color(1f, 1f, 1f, a));
            }

            DrawButton(Button.Customize, "SKATER");
            DrawButton(Button.Graphics, "GFX");
            DrawButton(Button.Spot, "SPOT");
            DrawButton(Button.Camera, "CAM");
            DrawButton(Button.Reset, "RESET");
            DrawButton(Button.Help, "?");

            if (controls != null) controls.DrawGUI();

            if (!HelpVisible && controls != null && !controls.TouchMode)
            {
                Shadow(new Rect(safe.x, safe.yMax - u * 0.95f, safe.width, u * 0.8f),
                    "W push · A/D steer · S brake (fast = powerslide) · hold left mouse and flick = tricks · arrows = trick stick · Tab = skater · H = help",
                    smallCentered, new Color(1f, 1f, 1f, 0.5f));
            }

            if (HelpVisible) DrawHelp(safe, u);
        }

        // Top left: the score, and the speed under it.
        void DrawCorner(Rect safe, float u)
        {
            float x = safe.x + u * 0.6f, y = safe.y + u * 0.35f;
            Text(new Rect(x, y, u * 12f, u * 1.1f), score.Total.ToString("N0"), label, Color.white, 1.45f);
            if (skater != null)
            {
                string spd = Mathf.RoundToInt(skater.Speed * 3.6f) + " KM/H" + (skater.IsFakie ? "  ·  FAKIE" : "");
                Text(new Rect(x, y + u * 1.05f, u * 12f, u * 0.7f), spd, label, new Color(1f, 1f, 1f, 0.7f), 0.75f);
            }
        }

        // The spot's name slides in from the left under an accent bar, holds, then fades.
        void DrawBanner(Rect safe, float u)
        {
            if (bannerTimer <= 0f || string.IsNullOrEmpty(banner)) return;
            float shown = 3.2f - bannerTimer;
            float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01(shown / 0.35f), 3f);
            float a = Mathf.Clamp01(bannerTimer / 0.6f) * Mathf.Clamp01(shown / 0.15f);
            float x = safe.x + u * 0.6f - (1f - slide) * u * 4f, y = safe.y + u * 2.6f;
            Fill(new Rect(x, y, u * 2.2f * slide, u * 0.14f), new Color(Accent.r, Accent.g, Accent.b, a));
            Text(new Rect(x, y + u * 0.2f, u * 16f, u * 1.6f), banner.ToUpperInvariant(), bannerStyle, new Color(1f, 1f, 1f, a));
        }

        // Low in the middle: the tricks in the combo, and under them the points and multiplier. A trick joining the
        // combo punches the line; a finished combo stays a moment, in the accent colour if banked, red if lost.
        void DrawTrickLine(Rect safe, float u)
        {
            float namesY = safe.yMax - u * 4.1f, pointsY = safe.yMax - u * 3.0f;
            Rect names = new Rect(safe.x + u, namesY, safe.width - u * 2f, u * 1.1f);
            Rect pts = new Rect(safe.x, pointsY, safe.width, u * 1.5f);
            if (score.HasCombo)
            {
                float s = 1f + 0.18f * punch * punch;
                Text(names, score.ComboText.ToUpperInvariant(), trick, Color.white, s);
                string mult = score.ComboCount > 1 ? "  X" + score.ComboCount : "";
                Text(pts, score.ComboValue.ToString("N0") + mult, points, Accent, 1f + 0.1f * punch);
                return;
            }
            if (endTimer <= 0f) return;
            float a = Mathf.Clamp01(endTimer / 0.5f);
            float rise = (1f - Mathf.Clamp01(endTimer / 1.8f)) * u * 0.5f;
            if (endBanked)
            {
                Text(new Rect(names.x, names.y - rise, names.width, names.height), endText.ToUpperInvariant(), trick,
                    new Color(1f, 1f, 1f, a * 0.85f));
                Text(new Rect(pts.x, pts.y - rise, pts.width, pts.height), "+" + endValue.ToString("N0"), points,
                    new Color(Accent.r, Accent.g, Accent.b, a), 1f + 0.15f * Mathf.Clamp01((endTimer - 1.55f) / 0.25f));
            }
            else
            {
                Text(names, endText.ToUpperInvariant(), trick, new Color(BailRed.r, BailRed.g, BailRed.b, a * 0.9f));
                Fill(new Rect(safe.center.x - u * 3f, names.center.y, u * 6f, Mathf.Max(2f, u * 0.08f)),
                    new Color(BailRed.r, BailRed.g, BailRed.b, a * 0.8f));
            }
        }

        void DrawButton(Button b, string text)
        {
            Rect r = rects[(int)b];
            Pill(r, new Color(0.04f, 0.05f, 0.07f, 0.5f));
            Text(r, text, button, Color.white);
        }

        void DrawHelp(Rect safe, float u)
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, 0.85f));
            Rect head = new Rect(safe.x, safe.y + u * 0.3f, safe.width, u * 2.2f);
            Text(head, "FLICK CITY", title, Color.white);
            Fill(new Rect(safe.center.x - u * 1.6f, head.yMax + u * 0.15f, u * 3.2f, u * 0.12f), Accent);

            float gap = u * 0.6f;
            float colW = Mathf.Min((safe.width - u - gap * 3f) / 4f, u * 11f);
            float top = safe.y + u * 2.9f;
            float total = colW * 4f + gap * 3f;
            float x0 = safe.x + (safe.width - total) * 0.5f;
            float hgt = safe.height - u * 4.2f;
            const string H = "<color=#FFCC38><b>", E = "</b></color>";

            GUI.Label(new Rect(x0, top, colW, hgt),
                H + "PHONE" + E + "\n" +
                "<b>Left side</b>: steering pad. Drag left/right to steer (and spin in the air), up to push, down to brake. " +
                "Brake fast = <b>powerslide</b>. A quick tap also pushes.\n" +
                "<b>Right side</b>: trick stick. Thumb down, <b>pull back, then flick</b>. A snappy flick pops higher.\n" +
                "Hold it halfway back / up on the ground = manual / nose manual.\n\n" +
                H + "PC (TESTING)" + E + "\n" +
                "W push · A/D steer · S brake\n" +
                "Left mouse or arrow keys = trick stick\n" +
                "Space J L K I U O N M: ollie, kickflip, heelflip, shove-its, varials, 360 flip, laser flip\n" +
                "G hardflip · V inward heel · B impossible · Y double kickflip · P 360 shove-it\n" +
                "Ctrl + key = nollie · Z/X manuals\n" +
                "R reset · T spot · C camera · F2 graphics · Tab skater · H help\n\n" +
                H + "SKATER" + E + " (top right): change your skater, clothes, stance (regular or goofy) and board",
                help);
            GUI.Label(new Rect(x0 + (colW + gap), top, colW, hgt),
                H + "FLIP TRICKS" + E + " (pull back first)\n" +
                "Up: <b>Ollie</b>\n" +
                "Up-right: <b>Kickflip</b> · up-left: <b>Heelflip</b>\n" +
                "...and keep sweeping round: <b>Double</b>, then <b>Triple</b>\n" +
                "Round the left side: <b>FS Shove-it</b>\n" +
                "Round the right side: <b>BS Shove-it</b>\n" +
                "...and keep going round: <b>360 Shove-it</b>\n" +
                "Down-left, then up-right: <b>Varial Kickflip</b>\n" +
                "Down-right, then up-left: <b>Varial Heelflip</b>\n" +
                "Round to the left, then flick up-right: <b>Hardflip</b>\n" +
                "Round to the right, then flick up-left: <b>Inward Heelflip</b>\n" +
                "Up, then straight back down: <b>Impossible</b>\n" +
                "Left, round the bottom to the right: <b>360 Flip</b>\n" +
                "Right, round the bottom to the left: <b>Laser Flip</b>\n" +
                "Push up first instead of back: <b>Nollie</b>\n" +
                "Spin 180 with a flip: <b>BS Flip</b>, <b>FS Heelflip</b>, <b>Bigspin</b> ...",
                help);
            GUI.Label(new Rect(x0 + (colW + gap) * 2f, top, colW, hgt),
                H + "GRINDS AND SLIDES" + E + "\n" +
                "Come down on a rail, ledge or curb. Board straight = grind, turned sideways = slide. " +
                "Hold the stick to pick one (switch any time; long holds count as new tricks):\n" +
                "<b>Straight</b>: nothing 50-50 · down 5-0 · up Nosegrind · down-right Smith · down-left Feeble · " +
                "up-right Crooked · up-left Overcrook · right Willy · left Suski\n" +
                "<b>Sideways</b>: nothing Boardslide (Lipslide if the tail went over) · down Tailslide · up Noseslide · " +
                "down-left/right Bluntslide · up-left/right Nosebluntslide\n" +
                "Metal rails are fast, ledges slower, slides slowest.\n" +
                "Flick to pop off with a trick.",
                help);
            GUI.Label(new Rect(x0 + (colW + gap) * 3f, top, colW, hgt),
                H + "IN THE AIR" + E + "\n" +
                "<b>Grabs</b>: hold the stick. Right Indy · left Melon · down Tail · up Nose · up-right Mute · " +
                "up-left Method · down-right Crail · down-left Stalefish\n" +
                "<b>Late tricks</b>: once the board is caught, flick quickly out and back (no pull-back). " +
                "Right Kickflip · left Heelflip · down-right / down-left Shove-it · up Impossible. " +
                "Or do any full trick again.\n" +
                "Steer to spin. Catch the board before you land, and land straight: a bit off is sketchy, too far off and you bail.\n\n" +
                "Land tricks in a row for a combo. Roll away to bank it. Bail and it's gone.",
                help);

            Text(new Rect(safe.x, safe.yMax - u * 1.1f, safe.width, u), "TAP OR PRESS ANY KEY TO SKATE", button, Color.white);
        }
    }
}
