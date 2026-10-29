using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Score, combo, messages, the top-right buttons and the help screen.
    /// Drawn with IMGUI so it needs no scene setup. Buttons are hit-tested by
    /// SkateControls so they work with several fingers on the screen.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public enum Button { None, Reset, Camera, Spot, Help }

        public bool HelpVisible { get; set; }
        public string SpotName = "";
        public GUIStyle SmallCentered => smallCentered ?? GUI.skin.label;

        Skater skater;
        ScoreKeeper score;
        SkateControls controls;
        readonly Rect[] rects = new Rect[5];
        string flashBig = "", flashSmall = "";
        Color flashColor = Color.white;
        float flashTimer;
        GUIStyle big, mid, small, smallCentered, button, help, title;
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

        public static Rect SafeGuiRect()
        {
            Rect sa = Screen.safeArea;
            return new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
        }

        static float Unit => Screen.height / 20f;

        void Layout()
        {
            Rect safe = SafeGuiRect();
            float u = Unit, h = u * 1.4f, gap = u * 0.3f;
            float x = safe.xMax - gap;
            float y = safe.y + gap;
            Place(Button.Help, ref x, y, u * 1.5f, h, gap);
            Place(Button.Reset, ref x, y, u * 2.6f, h, gap);
            Place(Button.Camera, ref x, y, u * 2.4f, h, gap);
            Place(Button.Spot, ref x, y, u * 2.6f, h, gap);
        }

        void Place(Button b, ref float right, float y, float w, float h, float gap)
        {
            rects[(int)b] = new Rect(right - w, y, w, h);
            right -= w + gap;
        }

        public Button HitButton(Vector2 gui)
        {
            Layout();
            for (int i = 1; i < rects.Length; i++)
                if (rects[i].Contains(gui)) return (Button)i;
            return Button.None;
        }

        void Update()
        {
            flashTimer -= Time.unscaledDeltaTime;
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
            big = Style(Mathf.RoundToInt(u * 1.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            title = Style(Mathf.RoundToInt(u * 1.9f), TextAnchor.UpperCenter, FontStyle.Bold);
            mid = Style(Mathf.RoundToInt(u * 0.95f), TextAnchor.UpperLeft, FontStyle.Bold);
            small = Style(Mathf.RoundToInt(u * 0.55f), TextAnchor.UpperLeft, FontStyle.Normal);
            smallCentered = Style(Mathf.RoundToInt(u * 0.55f), TextAnchor.MiddleCenter, FontStyle.Normal);
            button = Style(Mathf.RoundToInt(u * 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            help = Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.UpperLeft, FontStyle.Normal);
            help.wordWrap = true;
            help.richText = true;
        }

        static GUIStyle Style(int size, TextAnchor anchor, FontStyle fs)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, size), alignment = anchor, fontStyle = fs, wordWrap = false };
            s.normal.textColor = Color.white;
            return s;
        }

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

        void OnGUI()
        {
            if (score == null) return;
            EnsureStyles();
            Layout();
            Rect safe = SafeGuiRect();
            float u = Unit;

            // score and spot
            Shadow(new Rect(safe.x + u * 0.5f, safe.y + u * 0.3f, u * 12f, u * 1.3f), score.Total.ToString("N0"), mid, Color.white);
            Shadow(new Rect(safe.x + u * 0.5f, safe.y + u * 1.45f, u * 12f, u * 0.9f), SpotName, small, new Color(1f, 1f, 1f, 0.8f));

            // the combo being built
            if (score.HasCombo)
            {
                Rect line = new Rect(safe.x, safe.y + u * 2.6f, safe.width, u * 0.9f);
                Shadow(line, score.ComboText, smallCentered, Color.white);
                Rect val = new Rect(safe.x, safe.y + u * 3.4f, safe.width, u * 1.1f);
                var c = mid.alignment;
                mid.alignment = TextAnchor.MiddleCenter;
                Shadow(val, score.ComboValue.ToString("N0") + "  x" + score.ComboCount, mid, new Color(1f, 0.88f, 0.4f));
                mid.alignment = c;
            }

            // big messages
            if (flashTimer > 0f && !HelpVisible)
            {
                float a = Mathf.Clamp01(flashTimer / 0.4f);
                Color col = new Color(flashColor.r, flashColor.g, flashColor.b, a);
                Shadow(new Rect(safe.x, safe.y + safe.height * 0.3f, safe.width, u * 2f), flashBig, big, col);
                if (!string.IsNullOrEmpty(flashSmall))
                    Shadow(new Rect(safe.x, safe.y + safe.height * 0.3f + u * 1.9f, safe.width, u), flashSmall, smallCentered, new Color(1f, 1f, 1f, a));
            }

            // speed
            if (skater != null && !HelpVisible)
            {
                string spd = Mathf.RoundToInt(skater.Speed * 3.6f) + " km/h" + (skater.IsFakie ? "  fakie" : "");
                Shadow(new Rect(safe.x, safe.yMax - u * 1.1f, safe.width, u), spd, smallCentered, new Color(1f, 1f, 1f, 0.7f));
            }

            DrawButton(Button.Spot, "Spot");
            DrawButton(Button.Camera, "Cam");
            DrawButton(Button.Reset, "Reset");
            DrawButton(Button.Help, "?");

            if (controls != null) controls.DrawGUI();

            if (!HelpVisible && controls != null && !controls.TouchMode)
            {
                Shadow(new Rect(safe.x, safe.yMax - u * 1.9f, safe.width, u),
                    "W push · A/D steer · S brake · hold left mouse and flick = tricks · arrows = trick stick · H = help",
                    smallCentered, new Color(1f, 1f, 1f, 0.55f));
            }

            if (HelpVisible) DrawHelp(safe, u);
        }

        void DrawButton(Button b, string label)
        {
            Rect r = rects[(int)b];
            Fill(r, new Color(0f, 0f, 0f, 0.38f));
            Shadow(r, label, button, Color.white);
        }

        void DrawHelp(Rect safe, float u)
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, 0.8f));
            Shadow(new Rect(safe.x, safe.y + u * 0.6f, safe.width, u * 2.2f), "FLICK CITY", title, new Color(1f, 0.82f, 0.3f));

            float colW = Mathf.Min(safe.width * 0.31f, u * 14f);
            float top = safe.y + u * 3f, gap = u * 0.8f;
            float total = colW * 3f + gap * 2f;
            float x0 = safe.x + (safe.width - total) * 0.5f;
            float hgt = safe.height - u * 4.5f;

            GUI.Label(new Rect(x0, top, colW, hgt),
                "<b>PHONE</b>\n" +
                "<b>Left side</b>: steering pad. Drag left/right to steer (spin in the air), drag up to push, down to brake. A quick tap also pushes.\n\n" +
                "<b>Right side</b>: the trick stick. Put a thumb down, <b>pull back, then flick</b>.\n\n" +
                "Hold the stick halfway back on the ground = manual (halfway up = nose manual). Hold it in the air = grab.",
                help);
            GUI.Label(new Rect(x0 + colW + gap, top, colW, hgt),
                "<b>TRICK STICK</b>\n" +
                "Down, then up: <b>Ollie</b>\n" +
                "Down, then up-right: <b>Kickflip</b>\n" +
                "Down, then up-left: <b>Heelflip</b>\n" +
                "Down, round the left: <b>FS Pop Shove-it</b>\n" +
                "Down, round the right: <b>BS Pop Shove-it</b>\n" +
                "Down-left, then up-right: <b>Varial Kickflip</b>\n" +
                "Down-right, then up-left: <b>Varial Heelflip</b>\n" +
                "Left, round the bottom to the right: <b>360 Flip</b>\n" +
                "Right, round the bottom to the left: <b>Laser Flip</b>\n" +
                "Same moves upside-down (push up first): <b>Nollie</b>\n" +
                "Come down on a rail or ledge to grind. Turn sideways in the air for a boardslide.",
                help);
            GUI.Label(new Rect(x0 + (colW + gap) * 2f, top, colW, hgt),
                "<b>PC (testing)</b>\n" +
                "W push · A/D steer and spin · S brake\n" +
                "Hold <b>left mouse</b> and move = trick stick\n" +
                "Right mouse = push\n" +
                "Arrow keys = trick stick (down, then up = ollie)\n" +
                "Space ollie · J kickflip · L heelflip · K/I shove-its\n" +
                "U/O varial kick/heel · N 360 flip · M laser flip\n" +
                "Hold Ctrl with a trick key = nollie\n" +
                "Z manual · X nose manual\n" +
                "E indy · Q melon · Shift tail grab · F nose grab\n" +
                "R reset · T next spot · C camera · H help\n\n" +
                "Land tricks in a row for a combo. Roll away to bank it. Bail and it's gone.",
                help);

            Shadow(new Rect(safe.x, safe.yMax - u * 1.3f, safe.width, u), "Tap or press any key to skate", smallCentered, Color.white);
        }
    }
}
