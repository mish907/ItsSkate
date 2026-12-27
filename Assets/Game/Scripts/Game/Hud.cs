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
        public enum Button { None, Reset, Camera, Spot, Help, Graphics, Customize, Menu, Switch, MarkSet, MarkGo, LessonA, LessonB, Record, Replay, Drop }

        public bool HelpVisible { get; set; }
        /// <summary>The customise screen is up: it draws itself and the HUD stays out of the way.</summary>
        public bool MenuVisible { get; set; }
        public string SpotName = "";
        public GUIStyle SmallCentered => smallCentered ?? GUI.skin.label;

        Skater skater;
        ScoreKeeper score;
        SkateControls controls;
        readonly Rect[] rects = new Rect[16];
        /// <summary>A session marker is down (Game): the BACK button shows.</summary>
        public bool HasMarker { get; set; }
        /// <summary>Riding free (no lesson or challenge, from Game): the DROP button shows.</summary>
        public bool FreeRide { get; set; }
        /// <summary>The video recorder (the REC button) and the mini map (under the buttons), from Game.</summary>
        public VideoRecorder Recorder { get; set; }
        public MiniMap Map { get; set; }
        /// <summary>
        /// Learn to skate is on (<see cref="Tutorial"/>): no session marker buttons or spot banner. LessonButtons says
        /// which of its buttons show, top left under the score: 0 none, 1 TRY IT (while the coach shows the move),
        /// 2 WATCH AGAIN and SKIP (your go).
        /// </summary>
        public bool Lessons { get; set; }
        public int LessonButtons { get; set; }
        /// <summary>Where the buttons along the top right start (GUI x), so the lesson panel can keep clear of them.</summary>
        public float TopButtonsX { get { Layout(); return topButtonsX; } }
        float topButtonsX;
        Rect miniMapRect;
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

        string banner = "", bannerSub = "";
        float bannerTimer;

        GUIStyle big, smallCentered, button, help, title, trick, points, bannerStyle, label;
        int styledFor = -1;

        public void Init(Skater s, ScoreKeeper sc, SkateControls c)
        {
            skater = s;
            score = sc;
            controls = c;
        }

        /// <summary>Shows another skater's trick line and speed (whoever's go it is in a challenge).</summary>
        public void Watch(Skater s, ScoreKeeper sc)
        {
            if (s == skater && sc == score) return;
            skater = s;
            score = sc;
            lastCount = 0;
            endTimer = 0f;
        }

        /// <summary>A Flash message is still up.</summary>
        public bool Flashing => flashTimer > 0f;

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
        public void ShowLocation(string name, string sub = null)
        {
            SpotName = name;
            banner = name;
            bannerSub = sub ?? "";
            bannerTimer = 3.2f;
        }

        public static Rect SafeGuiRect() => Ui.SafeRect();

        static float Unit => Ui.Unit;

        void Layout()
        {
            Rect safe = SafeGuiRect();
            float u = Unit, h = u * 1.25f, gap = u * 0.25f;
            float x = safe.xMax - gap * 1.6f;
            float y = safe.y + gap * 1.6f;
            // the rest (skater, spots, graphics, help) is in the menu
            Place(Button.Menu, ref x, y, u * 2.6f, h, gap);
            Place(Button.Reset, ref x, y, u * 2.5f, h, gap);
            Place(Button.Camera, ref x, y, u * 2.1f, h, gap);
            // REC: record a video (wider while recording, for the time)
            bool recording = Recorder != null && Recorder.Current != VideoRecorder.State.Idle;
            Place(Button.Record, ref x, y, u * (recording ? 3.4f : 2.1f), h, gap);
            // REPLAY: the last half minute again
            Place(Button.Replay, ref x, y, u * 2.9f, h, gap);
            // the session marker: drop one where you are, and go back to it (only once there is one)
            if (Lessons) rects[(int)Button.MarkSet] = rects[(int)Button.MarkGo] = Rect.zero;
            else
            {
                Place(Button.MarkSet, ref x, y, u * 2.3f, h, gap);
                if (HasMarker) Place(Button.MarkGo, ref x, y, u * 2.3f, h, gap);
                else rects[(int)Button.MarkGo] = Rect.zero;
            }
            // DROP: a park piece ahead (DropPieces), free ride only
            if (FreeRide) Place(Button.Drop, ref x, y, u * 2.3f, h, gap);
            else rects[(int)Button.Drop] = Rect.zero;
            topButtonsX = x + gap;
            // the mini map, right under the buttons (clear of the trick board's nose below it)
            float ms = u * 4.4f;
            miniMapRect = new Rect(safe.xMax - gap * 1.6f - ms, y + h + gap * 1.6f, ms, ms);
            // the lesson's buttons, top left under the score and speed
            float lw = u * 4.2f, lx = safe.x + u * 0.6f, ly = safe.y + u * 2.9f;
            rects[(int)Button.LessonA] = Lessons && LessonButtons > 0 ? new Rect(lx, ly, lw, h) : Rect.zero;
            rects[(int)Button.LessonB] = Lessons && LessonButtons > 1 ? new Rect(lx, ly + h + gap, lw, h) : Rect.zero;
            // Switch sits by the trick stick, on the right edge just above where the thumb rests, so it's a short
            // reach mid-line (left-handed: the left edge). (A flick passing over it doesn't press it: buttons only take
            // a touch that starts on them.) It's round, with the turn-round icon in it (SwitchIcon) and SWITCH small
            // underneath.
            float r = controls != null ? controls.StickRadius : Screen.height * 0.1f;
            float d = u * 2.2f;
            bool lefty = SkateControls.LeftHanded;
            if (controls != null && controls.BoardMode)
            {
                // with the trick board, beside its nose on the screen's middle side, out of the way of moves that
                // start on its edge
                Rect b = controls.BoardGuiRect;
                float sx = lefty ? b.xMax + b.width * 0.55f : b.x - b.width * 0.55f - d;
                rects[(int)Button.Switch] = new Rect(sx, b.y, d, d);
            }
            else
            {
                float sx = lefty ? safe.x + gap * 1.6f + u * 0.4f : safe.xMax - gap * 1.6f - d - u * 0.4f;
                rects[(int)Button.Switch] = new Rect(sx, safe.yMax - r * 2.45f - gap - d - u * 0.45f, d, d);
            }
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
            FrameRate.Tick();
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
            if (styledFor == Screen.height && big != null) return;
            styledFor = Screen.height;
            float u = Unit;
            big = Ui.Style(Mathf.RoundToInt(u * 1.7f), TextAnchor.MiddleCenter, FontStyle.Bold);
            title = Ui.Style(Mathf.RoundToInt(u * 2.1f), TextAnchor.UpperCenter, FontStyle.Bold);
            smallCentered = Ui.Style(Mathf.RoundToInt(u * 0.55f), TextAnchor.MiddleCenter, FontStyle.Normal);
            label = Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleLeft, FontStyle.Bold);
            button = Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleCenter, FontStyle.Bold);
            trick = Ui.Style(Mathf.RoundToInt(u * 0.9f), TextAnchor.MiddleCenter, FontStyle.Bold);
            points = Ui.Style(Mathf.RoundToInt(u * 1.3f), TextAnchor.MiddleCenter, FontStyle.Bold);
            bannerStyle = Ui.Style(Mathf.RoundToInt(u * 1.55f), TextAnchor.MiddleLeft, FontStyle.Bold);
            help = Ui.Style(Mathf.RoundToInt(u * 0.42f), TextAnchor.UpperLeft, FontStyle.Normal);
            help.wordWrap = true;
            help.richText = true;
        }

        // The old plain shadowed text, for the help screen's small print.
        void Shadow(Rect r, string text, GUIStyle style, Color color)
        {
            text = Ui.BeginRtl(text, style, r.width, out Ui.RtlState rtl);
            Color old = style.normal.textColor;
            float o = Mathf.Max(1f, style.fontSize * 0.07f);
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.7f);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
            Ui.EndRtl(style, rtl);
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
                if (!Lessons) DrawBanner(safe, u);
                DrawTrickLine(safe, u);
                if (Map != null) Map.Draw(miniMapRect);
                DrawPopCharge(safe, u);
                BalanceMeter.Draw(skater, safe, u);
            }

            // big messages (bails, slams, settings)
            if (flashTimer > 0f && !HelpVisible)
            {
                float a = Mathf.Clamp01(flashTimer / 0.4f);
                float pop = 1f + 0.25f * Mathf.Clamp01((flashTimer - 1.9f) / 0.3f);
                Color col = new Color(flashColor.r, flashColor.g, flashColor.b, a);
                Ui.Text(new Rect(safe.x, safe.y + safe.height * 0.28f, safe.width, u * 2f), flashBig.ToUpperInvariant(), big, col, pop);
                if (!string.IsNullOrEmpty(flashSmall))
                    Ui.Text(new Rect(safe.x, safe.y + safe.height * 0.28f + u * 1.9f, safe.width, u), flashSmall.ToUpperInvariant(),
                        button, new Color(1f, 1f, 1f, a));
            }

            DrawSwitch(skater != null && skater.IsSwitch);
            DrawButton(Button.Camera, Loc.T("CAM"));
            DrawButton(Button.Reset, Loc.T("RESET"));
            DrawButton(Button.Menu, Loc.T("MENU"));
            DrawRecord();
            DrawButton(Button.Replay, Loc.T("REPLAY"));
            if (!Lessons)
            {
                DrawButton(Button.MarkSet, Loc.T("MARK"));
                if (HasMarker) DrawButton(Button.MarkGo, Loc.T("BACK", "marker"));
                if (FreeRide) DrawButton(Button.Drop, Loc.T("DROP"));
            }
            else if (!HelpVisible)
            {
                if (LessonButtons == 1) DrawButton(Button.LessonA, Loc.T("TRY IT"), true);
                if (LessonButtons == 2)
                {
                    DrawButton(Button.LessonA, Loc.T("WATCH AGAIN"));
                    DrawButton(Button.LessonB, Loc.T("SKIP"));
                }
            }

            if (controls != null) controls.DrawGUI();

            if (!HelpVisible && controls != null && !controls.TouchMode)
            {
                Shadow(new Rect(safe.x, safe.yMax - u * 0.95f, safe.width, u * 0.8f),
                    Loc.T("W push · A/D steer · S brake (fast = powerslide; in the air W/S = flips) · hold left mouse and flick = tricks · arrows = trick stick · 1 mark / 2 back / 3 replay · Esc = menu · H = help"),
                    smallCentered, new Color(1f, 1f, 1f, 0.5f));
            }

            if (HelpVisible) DrawHelp(safe, u);
        }

        // Top left: the score, the speed under it, and the frame rate under that when Settings → Show FPS is on
        // (it ends just above where the spot banner starts).
        void DrawCorner(Rect safe, float u)
        {
            float x = safe.x + u * 0.6f, y = safe.y + u * 0.35f;
            Ui.Text(new Rect(x, y, u * 12f, u * 1.1f), score.Total.ToString("N0"), label, Color.white, 1.45f);
            if (skater != null)
            {
                string spd = Mathf.RoundToInt(skater.Speed * 3.6f) + " " + Loc.T("KM/H") + (skater.IsSwitch ? "  ·  SWITCH" : "") +
                             (skater.IsFakie ? "  ·  FAKIE" : "");
                Ui.Text(new Rect(x, y + u * 1.05f, u * 12f, u * 0.7f), spd, label, new Color(1f, 1f, 1f, 0.7f), 0.75f);
            }
            FrameRate.Draw(new Rect(x, y + u * 1.65f, u * 12f, u * 0.55f), label, 0.65f);
        }

        // The spot's name slides in from the left under an accent bar, holds, then fades.
        void DrawBanner(Rect safe, float u)
        {
            if (bannerTimer <= 0f || string.IsNullOrEmpty(banner)) return;
            float shown = 3.2f - bannerTimer;
            float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01(shown / 0.35f), 3f);
            float a = Mathf.Clamp01(bannerTimer / 0.6f) * Mathf.Clamp01(shown / 0.15f);
            float x = safe.x + u * 0.6f - (1f - slide) * u * 4f, y = safe.y + u * 2.6f;
            Ui.Fill(new Rect(x, y, u * 2.2f * slide, u * 0.14f), new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, a));
            Ui.Text(new Rect(x, y + u * 0.2f, safe.xMax - x - u * 6f, u * 1.6f), banner.ToUpperInvariant(), bannerStyle, new Color(1f, 1f, 1f, a));
            if (bannerSub.Length > 0)
                Ui.Text(new Rect(x, y + u * 1.7f, safe.xMax - x - u * 6f, u * 0.8f), bannerSub.ToUpperInvariant(), label, new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, a), 0.85f);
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
                Ui.Text(names, score.ComboText.ToUpperInvariant(), trick, Color.white, s);
                string mult = score.ComboCount > 1 ? "  X" + score.ComboCount : "";
                Ui.Text(pts, score.ComboValue.ToString("N0") + mult, points, Ui.Accent, 1f + 0.1f * punch);
                return;
            }
            if (endTimer <= 0f) return;
            float a = Mathf.Clamp01(endTimer / 0.5f);
            float rise = (1f - Mathf.Clamp01(endTimer / 1.8f)) * u * 0.5f;
            if (endBanked)
            {
                Ui.Text(new Rect(names.x, names.y - rise, names.width, names.height), endText.ToUpperInvariant(), trick,
                    new Color(1f, 1f, 1f, a * 0.85f));
                Ui.Text(new Rect(pts.x, pts.y - rise, pts.width, pts.height), "+" + endValue.ToString("N0"), points,
                    new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, a), 1f + 0.15f * Mathf.Clamp01((endTimer - 1.55f) / 0.25f));
            }
            else
            {
                Ui.Text(names, endText.ToUpperInvariant(), trick, new Color(Ui.BailRed.r, Ui.BailRed.g, Ui.BailRed.b, a * 0.9f));
                Ui.Fill(new Rect(safe.center.x - u * 3f, names.center.y, u * 6f, Mathf.Max(2f, u * 0.08f)),
                    new Color(Ui.BailRed.r, Ui.BailRed.g, Ui.BailRed.b, a * 0.8f));
            }
        }

        // REC: a red dot and the time while recording, SAVING while the video is put in the gallery.
        void DrawRecord()
        {
            Rect r = rects[(int)Button.Record];
            VideoRecorder.State st = Recorder != null ? Recorder.Current : VideoRecorder.State.Idle;
            if (st == VideoRecorder.State.Idle)
            {
                DrawButton(Button.Record, Loc.T("REC"));
                return;
            }
            bool recording = st == VideoRecorder.State.Recording;
            Ui.Pill(r, recording ? new Color(0.75f, 0.08f, 0.08f, 0.85f) : new Color(0.04f, 0.05f, 0.07f, 0.6f));
            string text;
            if (recording)
            {
                int secs = Mathf.FloorToInt(Recorder.Seconds);
                text = Loc.T("REC") + " " + (secs / 60) + ":" + (secs % 60).ToString("00");
                // a blinking white dot at the left end
                float d = Unit * 0.3f;
                if (Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f) Ui.Fill(new Rect(r.x + Unit * 0.35f, r.center.y - d * 0.5f, d, d), Color.white);
            }
            else text = st == VideoRecorder.State.Saving ? Loc.T("SAVING") : Loc.T("REC") + "...";
            Rect tr = recording ? new Rect(r.x + Unit * 0.5f, r.y, r.width - Unit * 0.5f, r.height) : r;
            Ui.Text(tr, text, button, Color.white, Ui.Fit(text, button, tr.width - Unit * 0.4f));
        }

        // Holding the tail down charges the pop: a small meter above the trick line fills while it does.
        void DrawPopCharge(Rect safe, float u)
        {
            float charge = skater != null ? skater.PopCharge : 0f;
            if (charge <= 0f) return;
            float w = u * 3.6f, hgt = Mathf.Max(3f, u * 0.16f);
            Rect bar = new Rect(safe.center.x - w * 0.5f, safe.yMax - u * 4.9f, w, hgt);
            Ui.Fill(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), new Color(0f, 0f, 0f, 0.45f));
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * charge, bar.height), charge >= 1f ? Color.white : Ui.Accent);
            Ui.Text(new Rect(bar.x, bar.y - u * 0.75f, bar.width, u * 0.65f), Loc.T("POP"), label, new Color(1f, 1f, 1f, 0.8f), 0.8f);
        }

        // A dark pill, or gold with dark text while what it switches on is on.
        void DrawButton(Button b, string text, bool on = false)
        {
            Rect r = rects[(int)b];
            Ui.Pill(r, on ? new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.9f) : new Color(0.04f, 0.05f, 0.07f, 0.5f));
            Ui.Text(r, text, button, on ? new Color(0.08f, 0.08f, 0.1f) : Color.white, Ui.Fit(text, button, r.width - Unit * 0.4f), !on);
        }

        // The switch button: a dark round with the white icon, or gold with a dark one while riding switch; SWITCH
        // under it in small letters.
        void DrawSwitch(bool on)
        {
            Rect r = rects[(int)Button.Switch];
            if (r.width <= 0f) return;
            float u = Unit;
            Ui.Round(r, on ? new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.92f) : new Color(0.04f, 0.05f, 0.07f, 0.55f), r.width * 0.5f);
            Ui.Ring(r, new Color(1f, 1f, 1f, on ? 0.9f : 0.35f), Mathf.Max(1.5f, u * 0.06f), r.width * 0.5f);
            float s = r.width * 0.8f;
            var icon = new Rect(r.center.x - s * 0.5f, r.center.y - s * 0.5f, s, s);
            GUI.DrawTexture(icon, SwitchIcon, ScaleMode.ScaleToFit, true, 0f, on ? new Color(0.08f, 0.08f, 0.1f) : Color.white, 0f, 0f);
            Ui.Text(new Rect(r.x - u, r.yMax + u * 0.02f, r.width + u * 2f, u * 0.5f), "SWITCH", smallCentered, new Color(1f, 1f, 1f, 0.8f), 0.8f);
        }

        static Texture2D switchIcon;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetIcon() => switchIcon = null;

        /// <summary>
        /// The switch icon, drawn once in white: a skateboard from above (deck and four wheels) inside two arrows chasing
        /// each other round it, for turning round to ride the other way. Supersampled 4×4 for smooth edges.
        /// </summary>
        static Texture2D SwitchIcon
        {
            get
            {
                if (switchIcon != null) return switchIcon;
                const int N = 128, S = 4;
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < S; sy++)
                            for (int sx = 0; sx < S; sx++)
                            {
                                // -1..1, y up
                                var p = new Vector2((x + (sx + 0.5f) / S) / N * 2f - 1f, (y + (sy + 0.5f) / S) / N * 2f - 1f);
                                if (InSwitchIcon(p)) hits++;
                            }
                        px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * hits / (S * S)));
                    }
                switchIcon = new Texture2D(N, N, TextureFormat.RGBA32, true)
                {
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave,
                };
                switchIcon.SetPixels32(px);
                switchIcon.Apply(true, true);
                return switchIcon;
            }
        }

        static bool InSwitchIcon(Vector2 p)
        {
            // the board, across the middle: a capsule deck and a wheel at each corner
            const float half = 0.34f, deckR = 0.1f;
            if (Mathf.Abs(p.y) <= deckR && Mathf.Abs(p.x) <= half) return true;
            if ((p - new Vector2(half, 0f)).magnitude <= deckR || (p - new Vector2(-half, 0f)).magnitude <= deckR) return true;
            foreach (float wx in new[] { -0.22f, 0.22f })
                foreach (float wy in new[] { -0.15f, 0.15f })
                    if (Mathf.Abs(p.x - wx) <= 0.05f && Mathf.Abs(p.y - wy) <= 0.035f) return true;

            // two arcs round it, each with an arrowhead at its end, turning anticlockwise
            const float R = 0.74f, thick = 0.075f;
            float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
            if (ang < 0f) ang += 360f;
            float rad = p.magnitude;
            if (Mathf.Abs(rad - R) <= thick && ((ang >= 25f && ang <= 140f) || (ang >= 205f && ang <= 320f))) return true;
            foreach (float end in new[] { 140f, 320f })
            {
                float a = (end + 8f) * Mathf.Deg2Rad;
                var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));    // outward
                var t = new Vector2(-n.y, n.x);                      // the way it turns
                Vector2 c = n * R;
                if (InTriangle(p, c + t * 0.2f, c + n * 0.19f - t * 0.04f, c - n * 0.19f - t * 0.04f)) return true;
            }
            return false;
        }

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f, pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }

        static float Cross(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

        // the balance meter (BalanceMeter), for both phone layouts
        const string BalanceHelp =
            "<b>Balance</b>: in a manual or on a rail, keep the bubble in the middle of the level beside you. On a rail " +
            "lean the way you steer; in a manual push your left thumb up / down (or tilt the phone forward / back). Tip a " +
            "manual over the back (a nose manual over the front) or a grind off the side and you slam; tip a manual the " +
            "other way and the wheels just come down. Settings → Balance makes it easier, harder or turns it off.";

        // Shown at the top of the phone's help when Settings → Left-handed is on (the rest says left and right as for
        // right-handed players).
        // the DROP button (DropPieces), in both phone helps
        const string DropHelp =
            "<b>DROP</b> (top right, free ride): a kicker ahead of you. Tap it again within a few seconds for a flat rail, " +
            "a ledge, a manual pad or a big kicker, and once more to take it away. Up to four stay out until you change spot.";

        const string LeftyHelp =
            "<b>Left-handed</b> (Settings): the sides swap. Steering is on the right of the screen and the tricks on the " +
            "left, so where this says left side, read right, and the other way round.";

        void DrawHelp(Rect safe, float u)
        {
            Ui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, 0.85f));
            Rect head = new Rect(safe.x, safe.y + u * 0.3f, safe.width, u * 2.2f);
            Ui.Text(head, "FLICK CITY", title, Color.white);
            Ui.Fill(new Rect(safe.center.x - u * 1.6f, head.yMax + u * 0.15f, u * 3.2f, u * 0.12f), Ui.Accent);

            float gap = u * 0.6f;
            float colW = Mathf.Min((safe.width - u - gap * 3f) / 4f, u * 11f);
            float top = safe.y + u * 2.9f;
            float total = colW * 4f + gap * 3f;
            float x0 = safe.x + (safe.width - total) * 0.5f;
            float hgt = safe.height - u * 4.2f;

            if (controls != null && controls.BoardMode)
            {
                DrawColumns(BoardHelpColumns(), x0, top, colW, gap, hgt);
                Ui.Text(new Rect(safe.x, safe.yMax - u * 1.1f, safe.width, u), Loc.T("TAP OR PRESS ANY KEY TO SKATE"), button, Color.white);
                return;
            }

            var cols = new string[4];
            cols[0] = Column(
                Head("PHONE"),
                SkateControls.LeftHanded ? LeftyHelp : null,
                "<b>Left side</b>: steering pad. Drag left/right to steer (hard left/right spins you in the air), up to push, " +
                "down to brake. Brake fast = <b>powerslide</b>. A quick tap also pushes. Hold push through a ramp's curve to " +
                "<b>pump</b> it for speed.",
                "<b>Right side</b>: trick stick. Thumb down, <b>pull back, then flick</b>. A snappy flick pops higher.",
                "<b>Higher</b>: hold the pull-back a moment before you flick (the POP meter fills): up to about twice as high, and spins go round faster: fully charged, steer the whole way for a 360.",
                "<b>Faster</b>: keep holding push: after a second the pushes get stronger, up to about 32 km/h.",
                "Hold it halfway back / up on the ground = manual / nose manual (or land with it held). Flick from " +
                "there for a trick out of it.",
                BalanceHelp,
                "Hold it halfway left / right on the ground = <b>Primo</b>: the board tips up onto that edge and slides.",
                "<b>SWITCH</b> (right, above the stick): turn round and ride with the other foot forward. Rolling " +
                "fakie, it turns you to face the way you're going.",
                "",
                Head("PC (TESTING)"),
                "W push · A/D steer · S brake · Alt switch",
                "Left mouse or arrow keys = trick stick",
                "Space J L K I U O N M: ollie, kickflip, heelflip, shove-its, varials, 360 flip, laser flip",
                "G hardflip · V inward heel · B impossible · Y double kickflip · P 360 shove-it",
                "Ctrl + key = nollie · Z/X manuals · E/Q/Shift/F grabs (+ arrows to tweak) · W/S in the air = flips",
                "S + Space = no comply · , / . = primo",
                "W/S balance a manual · A/D balance a grind",
                "4 drops a park piece ahead (again: the next kind)",
                "1 drop a marker · 2 back to it · R reset · T spot · C camera · F2 graphics · Tab skater · H help · Esc menu",
                "",
                Head("MENU") + " " + Loc.T("(top right): maps, spots, your skater (a real person or your own), stance, board and settings"));
            cols[1] = Column(
                Head("FLIP TRICKS") + " " + Loc.T("(pull back first)"),
                "Up: <b>Ollie</b> · up-right: <b>Kickflip</b> · up-left: <b>Heelflip</b>",
                "...and keep sweeping round: <b>Double</b>, <b>Triple</b>, <b>Quad</b>",
                "Round to the right: <b>BS Shove-it</b> · to the left: <b>FS Shove-it</b>",
                "From the left, round the bottom to the right: <b>BS 360 Shove-it</b> (from the right: <b>FS</b>)",
                "Up, then straight back down: <b>Impossible</b>",
                "Brake while you hold it back, then up: <b>No Comply</b> (the front foot steps off)",
                Head("SHOVE-IT + FLIP"),
                "Do the shove-it part round the edge, then flick the flip: up-right kickflip, up-left heelflip.",
                "Back, a little right: up-right <b>Varial Kickflip</b>, up-left <b>Inward Heelflip</b>",
                "Back, a little left: up-right <b>Hardflip</b>, up-left <b>Varial Heelflip</b>",
                "Left, round to the bottom: up-right <b>360 Flip</b>, up-left <b>360 Inward Heel</b>",
                "Right, round to the bottom: up-left <b>Laser Flip</b>, up-right <b>360 Hardflip</b>",
                "Push up first instead of back: <b>Nollie</b>",
                "Spin 180 with a flip: <b>BS Flip</b>, <b>FS Heelflip</b>, <b>Bigspin</b> ...");
            cols[2] = Column(
                Head("GRINDS AND SLIDES"),
                "Jump at a rail, ledge or curb and <b>push the stick</b> in the air: no push, no grind (and come down on a " +
                "rail without one and you hang up on it). Board straight = grind, sideways = slide. Which way you push " +
                "picks it (\"toward\" = the rail's side):",
                "<b>Straight</b>: toward 50-50 · down + toward <b>5-0</b> (tail grind) · up + toward <b>Nosegrind</b> · " +
                "down Feeble · up Crooked · down + away Smith · up + away Overcrook · away Willy",
                "<b>Sideways</b>: toward Boardslide (Lipslide if the tail went over) · down + toward Tailslide · " +
                "up + toward Noseslide · down Bluntslide · up Nosebluntslide",
                "Hold another way to change it. Flick to pop off with a trick; jump off and leave the stick and you're off.",
                "Boardslide, then push toward the rail again: <b>Darkslide</b> (the board upside down). Or come onto it " +
                "sideways half way through a kickflip or heelflip.",
                "",
                Head("WALL RIDES"),
                "Going along a wall, jump and push the stick toward it. Real gravity: you ride up it and back down. " +
                "Flick to pop off it with a trick.",
                "",
                Head("PARK EDITOR"),
                "In the menu: build your own spot anywhere on the map from ramps, rails, ledges and stairs, then tap SKATE " +
                "to ride it. Each map keeps its own park.");
            cols[3] = Column(
                Head("IN THE AIR"),
                "<b>Grabs</b>: hold the stick. Right Indy · left Melon · down Tail · up Nose · up-right Mute · " +
                "up-left Method · down-right Crail · down-left Stalefish. Then slide up, down or across to tweak it " +
                "(Nosebone, Tailbone, Tuck Knee, Christ Air, Rocket Air ... see the Trick list)",
                "<b>Late tricks</b>: once the board is caught, flick quickly out and back (no pull-back). " +
                "Right Kickflip · left Heelflip · down-right / down-left <b>Backfoot</b> flips · up Impossible. " +
                "Swing round the bottom for a late shove-it, or do any full trick again.",
                "<b>Body flips</b>: with big air, push (forward) = Frontflip, brake (back) = Backflip. Hold for a double.",
                "Steer to spin. Catch the board before you land, and land straight: a bit off is sketchy, too far off and you bail.",
                "",
                "Land tricks in a row for a combo. Roll away to bank it. Bail and it's gone. MARK drops a spot to come BACK to.",
                "",
                "<b>REC</b> (top right): record a video with sound to the phone's gallery (Movies / Flick City). Press it again to stop. The round map under it shows where you are (Settings → Mini map).",
                "<b>REPLAY</b>: watch the last 30 seconds again from any camera, slow it down, and save a clip as a video.",
                DropHelp);
            DrawColumns(cols, x0, top, colW, gap, hgt);

            Ui.Text(new Rect(safe.x, safe.yMax - u * 1.1f, safe.width, u), Loc.T("TAP OR PRESS ANY KEY TO SKATE"), button, Color.white);
        }

        // A help heading in gold.
        static string Head(string english) => "<color=#FFCC38><b>" + Loc.T(english) + "</b></color>";

        // A help column: each paragraph translated on its own (a heading is already done), one to a line; "" is a
        // blank line, null is left out.
        static string Column(params string[] paragraphs)
        {
            var lines = new System.Collections.Generic.List<string>(paragraphs.Length);
            foreach (string p in paragraphs)
                if (p != null) lines.Add(p.StartsWith("<color") ? p : Loc.T(p));
            return string.Join("\n", lines);
        }

        // The four help columns side by side. A longer language (Russian) can run past the bottom at the help's size,
        // so the text is made smaller, down to 70%, until every column fits. Worked out again only when the text or
        // the screen changes.
        int fitSize;
        long fitKey = -1;

        void DrawColumns(string[] cols, float x0, float top, float colW, float gap, float hgt)
        {
            int baseSize = help.fontSize;
            long key = ((long)baseSize << 48) ^ ((long)Mathf.RoundToInt(colW) << 32) ^ ((long)Mathf.RoundToInt(hgt) << 16)
                ^ (long)(cols[0].Length + cols[1].Length * 3 + cols[2].Length * 7 + cols[3].Length * 13 + (int)Loc.Current * 100003);
            if (key != fitKey)
            {
                fitKey = key;
                var content = new GUIContent();
                int least = Mathf.CeilToInt(baseSize * 0.7f);
                for (fitSize = baseSize; fitSize > least; fitSize--)
                {
                    help.fontSize = fitSize;
                    bool fits = true;
                    foreach (string c in cols)
                    {
                        content.text = c;
                        if (help.CalcHeight(content, colW) > hgt) { fits = false; break; }
                    }
                    if (fits) break;
                }
            }
            help.fontSize = fitSize;
            for (int i = 0; i < cols.Length; i++)
            {
                int slot = Loc.Rtl ? cols.Length - 1 - i : i;   // read right to left in Hebrew: the first column on the right
                Ui.Label(new Rect(x0 + (colW + gap) * slot, top, colW, hgt), cols[i], help);
            }
            help.fontSize = baseSize;
        }

        // The phone's help with the trick board: the same moves as the stick, drawn on the board from where your foot
        // would go ("the tail" is the stick's "back", "the nose" its "up", the edges its sides).
        string[] BoardHelpColumns()
        {
            bool tilt = SkateControls.Scheme == ControlScheme.TiltBoard;
            var cols = new string[4];
            cols[0] = Column(
                Head("PHONE"),
                SkateControls.LeftHanded ? LeftyHelp : null,
                tilt
                    ? "<b>Tilt the phone</b> like a steering wheel to turn (and to spin in the air). Tip it forward to " +
                      "crouch (pumps ramps), back to brake. Menu → Settings → Center tilt if straight feels off."
                    : "<b>Left side</b>: steering pad. Drag left/right to steer (and spin in the air), up to push, down " +
                      "to brake (fast = <b>powerslide</b>). A quick tap also pushes.",
                tilt
                    ? "<b>Left side</b>: tap to push, or hold it up to keep pushing; hold it down to brake (fast = " +
                      "<b>powerslide</b>). Hold push through a ramp's curve to <b>pump</b>."
                    : null,
                "<b>Faster</b>: keep holding push: after a second the pushes get stronger, up to about 32 km/h.",
                "<b>The board</b> (bottom right, nose up): tricks are drawn on it from where your foot would go. " +
                "Put your thumb on the <b>tail</b> and swipe: the bigger and snappier, the higher the pop.",
                "<b>Higher</b>: rest your thumb on the tail a moment before you swipe (the POP meter fills): up to about twice as high, and spins go round faster: fully charged, steer the whole way for a 360.",
                "<b>Manual</b>: tap the tail, then hold it. <b>Nose manual</b>: tap the nose, then hold it. Or land " +
                "with your thumb on the tail / nose. Swipe from there for a trick out of it.",
                BalanceHelp,
                "<b>Primo</b>: tap an edge, then hold it: the board tips up onto that edge and slides.",
                "<b>SWITCH</b> (beside the board's nose): ride with the other foot forward.",
                "Menu → Settings → Controls: tilt or thumb steering, or the trick stick instead of the board.");
            cols[1] = Column(
                Head("FLIP TRICKS") + " " + Loc.T("(start on the tail)"),
                "Straight up the board: <b>Ollie</b> · up and out past the nose's right corner: <b>Kickflip</b> · " +
                "past its left corner: <b>Heelflip</b>",
                "...and keep curling round: <b>Double</b>, <b>Triple</b>, <b>Quad</b>",
                "Round the right edge: <b>BS Shove-it</b> · the left edge: <b>FS Shove-it</b>",
                "From the left edge, round the tail to the right edge: <b>BS 360 Shove-it</b> (from the right: <b>FS</b>)",
                "Up, then straight back down: <b>Impossible</b>",
                "Brake with your thumb on the tail, then straight up: <b>No Comply</b> (the front foot steps off)",
                Head("SHOVE-IT + FLIP"),
                "Slide along the tail out to its edge first (a clear corner, not a curve), then flick out past a " +
                "corner of the nose.",
                "Tail, slide right: right corner <b>Varial Kickflip</b>, left corner <b>Inward Heelflip</b>",
                "Tail, slide left: right corner <b>Hardflip</b>, left corner <b>Varial Heelflip</b>",
                "Left edge, round the tail: right corner <b>360 Flip</b>, left corner <b>360 Inward Heel</b>",
                "Right edge, round the tail: left corner <b>Laser Flip</b>, right corner <b>360 Hardflip</b>",
                "Start on the nose instead of the tail: <b>Nollie</b> anything");
            cols[2] = Column(
                Head("GRINDS AND SLIDES"),
                "Jump at a rail, ledge or curb and <b>press the board</b> in the air: no press, no grind. Where you press " +
                "picks it (\"toward\" = the rail's side):",
                "<b>Middle</b>: 50-50 (sideways: Boardslide) · tail corner toward the rail <b>5-0</b> · nose corner " +
                "toward <b>Nosegrind</b> · tail Feeble · nose Crooked · tail corner away Smith · nose corner away " +
                "Overcrook · edge away Willy",
                "<b>Sideways</b>: tail corner toward Tailslide · nose corner toward Noseslide · tail Bluntslide · nose " +
                "Nosebluntslide",
                "Press somewhere else to change it. Swipe to pop off with a trick.",
                "Boardslide, then press the middle again: <b>Darkslide</b> (the board upside down). Or come onto it " +
                "sideways half way through a kickflip or heelflip.",
                "",
                Head("WALL RIDES"),
                "Going along a wall, jump and press the board's edge on the wall's side.",
                "",
                Head("PARK EDITOR"),
                "In the menu: build your own spot anywhere on the map from ramps, rails, ledges and stairs, then tap SKATE " +
                "to ride it. Each map keeps its own park.");
            cols[3] = Column(
                Head("IN THE AIR"),
                "<b>Grabs</b>: hold part of the board. Right edge Indy · left edge Melon · tail Tail grab · nose Nose " +
                "grab · nose corners Mute / Method · tail corners Crail / Stalefish. Then slide your thumb toward the " +
                "nose, the tail or across to tweak it (Nosebone, Tuck Knee, Christ Air, Rocket Air ... see the Trick list)",
                "<b>Late tricks</b>: once the board is caught, a quick tap or flick on it. Right edge Kickflip · left " +
                "edge Heelflip · a tail corner a <b>Backfoot</b> flip · nose Impossible. Round the tail: a late shove-it.",
                tilt
                    ? "<b>Body flips</b>: with big air, tip the phone back (Backflip) or forward (Frontflip). Hold it for a double."
                    : "<b>Body flips</b>: with big air, hold the left side down (Backflip) or up (Frontflip). Hold it for a double.",
                "<b>Trick Mode</b>: time slows while your thumb is on the board (Settings).",
                "Catch the board and land straight, or you bail. MARK drops a spot to come BACK to.",
                "<b>REC</b> (top right): record a video with sound to the phone's gallery (Movies / Flick City). Press it again to stop. The round map under it shows where you are (Settings → Mini map).",
                "<b>REPLAY</b>: watch the last 30 seconds again from any camera, slow it down, and save a clip as a video.",
                DropHelp);
            return cols;
        }
    }
}
