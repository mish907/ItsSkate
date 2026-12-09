using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The menu: the title screen when the game starts and the pause menu after. A list down the left in the HUD's
    /// condensed capitals over a dark fade, the skater framed on the right while the camera circles them.
    /// Main: skate (or resume), the map, its spots, the trick list, the Skater screen, settings, how to play, quit.
    /// Map: Flick City or World Spots. Spots: every spot on the map. Trick list: every move with a picture of how to
    /// do it on the trick board or stick (TrickList), a tab per kind. Settings: graphics, camera, sound, controls (tilt
    /// or thumb steering with the trick board, or the trick stick), tilt sensitivity and centring, and the language
    /// (Loc: every label is translated as it's added, so changing it rebuilds the page in the new language).
    /// Taps and clicks are read directly (like the Skater screen), so it works with a finger, a mouse, the keyboard
    /// (arrows, Enter, Esc) or a controller (d-pad, A, B).
    /// </summary>
    public class GameMenu : MonoBehaviour
    {
        enum Page { Main, Maps, Spots, Settings, Tricks, Challenges, Goals, SpotGoals, Lessons }

        struct Item
        {
            public string Label, Value;
            public Action<int> Act;   // 0 = choose it, ±1 = change its value left / right
        }

        public bool Visible { get; private set; }

        Game game;
        Page page;
        int selected, openedFrame;
        float shown;
        readonly List<Item> items = new List<Item>();
        readonly List<Rect> rects = new List<Rect>();
        readonly List<TouchPoint> touches = new List<TouchPoint>();
        Vector2 lastMouse;
        GUIStyle title, item, value, small, cardName, cardHow, note;
        int styledFor = -1;
        int trickCat;
        string goalSpot = "";
        string tiltNote;   // after Center Tilt: whether it worked

        static readonly string[] PageNames = { "", "MAP", "SPOTS", "SETTINGS", "TRICK LIST", "CHALLENGES", "SPOT GOALS", "SPOT GOALS", "LEARN TO SKATE" };

        public void Init(Game g) => game = g;

        public void Open()
        {
            Visible = true;
            openedFrame = Time.frameCount;
            shown = 0f;
            Go(Page.Main);
        }

        public void Close() => Visible = false;

        void Go(Page p)
        {
            page = p;
            selected = 0;
            Build();
            // on the spot list, start at the spot you're at; on the trick list, at the last tab looked at
            if (p == Page.Spots) selected = Mathf.Clamp(game.SpotIndex, 0, items.Count - 1);
            if (p == Page.Tricks) selected = trickCat;
            // on the lessons, at the next one to do
            if (p == Page.Lessons) selected = Mathf.Clamp(Tutorial.FirstToDo + (game.Tutorial.Active ? 1 : 0), 0, items.Count - 1);
        }

        void Add(string label, string val, Action<int> act) => items.Add(new Item { Label = label, Value = val, Act = act });

        static string MapName(int map) => Loc.T(Game.MapNames[map]).ToUpperInvariant();

        // a spot's name without its city ("EMB · SF" → "EMB"), to fit beside a label
        static string Short(string spot)
        {
            int dot = spot.IndexOf(" · ", StringComparison.Ordinal);
            return (dot > 0 ? spot.Substring(0, dot) : spot).ToUpperInvariant();
        }

        void Build()
        {
            items.Clear();
            switch (page)
            {
                case Page.Main:
                    Add(Loc.T(game.Started ? "RESUME" : "SKATE"), null, d => { if (d == 0) game.Resume(); });
                    Add(Loc.T("LEARN TO SKATE"), game.Tutorial.Active ? Loc.T("PLAYING")
                        : Tutorial.DoneCount == Tutorial.Count ? Loc.T("DONE") : Tutorial.DoneCount + " / " + Tutorial.Count,
                        d => { if (d == 0) Go(Page.Lessons); });
                    Add(Loc.T("CHALLENGES"), game.Challenges.Active ? Loc.T("PLAYING") : null,
                        d => { if (d == 0) Go(Page.Challenges); });
                    Add(Loc.T("MAP"), MapName(game.Map), d =>
                    {
                        if (d == 0) Go(Page.Maps);
                        else
                        {
                            game.LoadMap((game.Map + d + Game.MapNames.Length) % Game.MapNames.Length);
                            Build();
                        }
                    });
                    Add(Loc.T("SPOTS"), Short(game.Spots[game.SpotIndex].Name), d => { if (d == 0) Go(Page.Spots); });
                    Add(Loc.T("PARK EDITOR"), game.ParkPieces > 0 ? Loc.Count(game.ParkPieces, "{0} piece", "{0} pieces").ToUpperInvariant() : null, d => { if (d == 0) game.OpenParkEditor(); });
                    Add(Loc.T("TRICK LIST"), null, d => { if (d == 0) Go(Page.Tricks); });
                    Add(Loc.T("SKATER"), null, d => { if (d == 0) game.OpenSkaterFromMenu(); });
                    Add(Loc.T("SETTINGS"), null, d => { if (d == 0) Go(Page.Settings); });
                    Add(Loc.T("HOW TO PLAY"), null, d => { if (d == 0) game.OpenHelpFromMenu(); });
                    Add(Loc.T("QUIT"), null, d => { if (d == 0) game.Quit(); });
                    break;
                case Page.Maps:
                    for (int i = 0; i < Game.MapNames.Length; i++)
                    {
                        int m = i;
                        Add(MapName(i), m == game.Map ? Loc.T("HERE") : null, d =>
                        {
                            if (d != 0) return;
                            game.LoadMap(m);
                            Go(Page.Main);
                        });
                    }
                    Add(Loc.T("BACK"), null, d => { if (d == 0) Go(Page.Main); });
                    break;
                case Page.Spots:
                    for (int i = 0; i < game.Spots.Count; i++)
                    {
                        int s = i;
                        Add(game.Spots[i].Name.ToUpperInvariant(), null, d => { if (d == 0) game.GoToSpot(s); });
                    }
                    Add(Loc.T("BACK"), null, d => { if (d == 0) Go(Page.Main); });
                    break;
                case Page.Tricks:
                    for (int i = 0; i < TrickList.Categories.Count; i++)
                    {
                        int c = i;
                        Add(Loc.T(TrickList.Categories[i].Name), null, d => { if (d == 0) trickCat = c; });
                    }
                    Add(Loc.T("BACK"), null, d => { if (d == 0) Go(Page.Main); });
                    break;
                case Page.Challenges:
                {
                    Challenges ch = game.Challenges;
                    if (ch.Active)
                        Add(Loc.F("QUIT {0}", Loc.T(Challenges.ModeNames[(int)ch.Mode])), null, d =>
                        {
                            if (d != 0) return;
                            ch.Quit();
                            game.Resume();
                        });
                    Add(Loc.T("GAME OF S.K.A.T.E."), null, d => { if (d == 0) game.StartChallenge(ChallengeMode.Skate); });
                    Add(Loc.T("1-UP"), null, d => { if (d == 0) game.StartChallenge(ChallengeMode.OneUp); });
                    Add(Loc.T("SCORE ATTACK"), Short(game.Spots[game.SpotIndex].Name), d => { if (d == 0) game.StartChallenge(ChallengeMode.ScoreAttack); });
                    Add(Loc.T("OPPONENT"), Loc.T(Challenges.Opponents[ch.Opponent]), d =>
                    {
                        int n = Challenges.Opponents.Length;
                        ch.Opponent = (ch.Opponent + (d == 0 ? 1 : d) + n) % n;
                        Build();
                    });
                    Add(Loc.T("SPOT GOALS"), game.Goals.DoneCount + " / " + game.Goals.Goals.Count, d => { if (d == 0) Go(Page.Goals); });
                    Add(Loc.T("BACK"), null, d => { if (d == 0) Go(Page.Main); });
                    break;
                }
                case Page.Lessons:
                {
                    Tutorial tu = game.Tutorial;
                    if (tu.Active)
                        Add(Loc.T("QUIT LESSONS"), null, d =>
                        {
                            if (d != 0) return;
                            tu.Quit();
                            game.Resume();
                        });
                    for (int i = 0; i < Tutorial.Count; i++)
                    {
                        int k = i;
                        Add((i + 1) + "  " + Tutorial.TitleOf(i), Tutorial.IsDone(i) ? Loc.T("DONE") : null,
                            d => { if (d == 0) game.StartTutorial(k); });
                    }
                    Add(Loc.T("BACK"), null, d => { if (d == 0) Go(Page.Main); });
                    break;
                }
                case Page.Goals:
                {
                    var seen = new HashSet<string>();
                    foreach (City.Spot sp in game.Spots)
                    {
                        int n = 0, done = 0;
                        foreach (Goal g in game.Goals.Goals)
                            if (g.Spot == sp.Name)
                            {
                                n++;
                                if (game.Goals.IsDone(g)) done++;
                            }
                        if (n == 0 || !seen.Add(sp.Name)) continue;
                        string spot = sp.Name;
                        Add(Short(spot), done + " / " + n, d =>
                        {
                            if (d != 0) return;
                            goalSpot = spot;
                            Go(Page.SpotGoals);
                        });
                    }
                    Add(Loc.T("BACK"), null, d => { if (d == 0) Go(Page.Challenges); });
                    break;
                }
                case Page.SpotGoals:
                {
                    foreach (Goal g in game.Goals.Goals)
                        if (g.Spot == goalSpot) Add(Loc.T(g.Text).ToUpperInvariant(), game.Goals.IsDone(g) ? Loc.T("DONE") : null, d => { });
                    int index = 0;
                    for (int i = 0; i < game.Spots.Count; i++) if (game.Spots[i].Name == goalSpot) index = i;
                    Add(Loc.T("SKATE HERE"), null, d => { if (d == 0) game.GoToSpot(index); });
                    Add(Loc.T("BACK"), null, d => { if (d == 0) Go(Page.Goals); });
                    break;
                }
                case Page.Settings:
                    Add(Loc.T("GRAPHICS"), Loc.T(game.HighGraphics ? "HIGH" : "LOW", "graphics"), d => { game.ToggleGraphics(); Build(); });
                    Add(Loc.T("CAMERA"), Loc.T(game.LowCamera ? "LOW" : "HIGH", "camera"), d => { game.ToggleCamera(); Build(); });
                    Add(Loc.T("SOUND"), Loc.T(game.SoundOn ? "ON" : "OFF"), d => { game.ToggleSound(); Build(); });
                    // how the phone is played: tilt or thumb steering with the trick board, or the trick stick
                    Add(Loc.T("CONTROLS"), SkateControls.SchemeName(SkateControls.Scheme), d =>
                    {
                        SkateControls.Scheme = (ControlScheme)(((int)SkateControls.Scheme + (d < 0 ? 2 : 1)) % 3);
                        TrickList.Rebuild();
                        Build();
                    });
                    if (SkateControls.Scheme == ControlScheme.TiltBoard)
                    {
                        Add(Loc.T("TILT STEERING"), SkateControls.TiltLevelName(SkateControls.TiltLevel), d =>
                        {
                            SkateControls.TiltLevel = (SkateControls.TiltLevel + (d < 0 ? 2 : 1)) % 3;
                            Build();
                        });
                        // tipped forward crouches, back brakes; in the air, frontflips and backflips
                        Add(Loc.T("TILT FWD / BACK"), Loc.T(SkateControls.TiltPitch ? "ON" : "OFF"), d =>
                        {
                            SkateControls.TiltPitch = !SkateControls.TiltPitch;
                            Build();
                        });
                        Add(Loc.T("CENTER TILT"), tiltNote == null ? null : Loc.T(tiltNote), d =>
                        {
                            if (d != 0) return;
                            tiltNote = SkateControls.CenterTilt() ? "DONE" : "NO TILT SENSOR";
                            Build();
                        });
                    }
                    if (SkateControls.Scheme != ControlScheme.Stick)
                    {
                        // time slows while a finger is on the trick board
                        Add(Loc.T("TRICK MODE"), SkateControls.TrickModeName(SkateControls.TrickMode), d =>
                        {
                            SkateControls.TrickMode = (SkateControls.TrickMode + (d < 0 ? 2 : 1)) % 3;
                            Build();
                        });
                    }
                    // where you are: a round map under the top right buttons (MiniMap)
                    Add(Loc.T("MINI MAP"), Loc.T(MiniMap.Shown ? "ON" : "OFF"), d => { MiniMap.Shown = !MiniMap.Shown; Build(); });
                    // a frame-rate readout under the speed, for playtesting (FrameRate)
                    Add(Loc.T("SHOW FPS"), Loc.T(FrameRate.Shown ? "ON" : "OFF"), d => { FrameRate.Shown = !FrameRate.Shown; Build(); });
                    // in the language's own words; the English word stays beside it, in case the letters don't show
                    Add(Loc.Current == Language.English ? "LANGUAGE" : Loc.T("LANGUAGE") + " · LANGUAGE", Loc.LanguageNames[(int)Loc.Current], d =>
                    {
                        Loc.Cycle(d);
                        Build();
                    });
                    Add(Loc.T("BACK"), null, d => { if (d == 0) Go(Page.Main); });
                    break;
            }
            selected = Mathf.Clamp(selected, 0, items.Count - 1);
        }

        void Back()
        {
            if (page == Page.SpotGoals) Go(Page.Goals);
            else if (page == Page.Goals) Go(Page.Challenges);
            else if (page != Page.Main) Go(Page.Main);
            else if (game.Started) game.Resume();
        }

        void Act(int index, int d)
        {
            if (index < 0 || index >= items.Count) return;
            selected = index;
            items[index].Act(d);
        }

        void Step(int d)
        {
            if (items.Count > 0) selected = (selected + d + items.Count) % items.Count;
        }

        // ------------------------------------------------------------------ input

        void Update()
        {
            if (!Visible) return;
            shown += Time.unscaledDeltaTime;
            if (Time.frameCount == openedFrame) return;   // the press that opened it
            Layout();
            int columns = Columns, perColumn = PerColumn;

            RawInput.GetTouches(touches);
            foreach (TouchPoint t in touches)
                if (t.Began && Hit(new Vector2(t.Pos.x, Screen.height - t.Pos.y), out int i))
                {
                    Act(i, 0);
                    return;
                }
            if (touches.Count == 0 && RawInput.HasMouse)
            {
                Vector2 m = RawInput.MousePosition;
                Vector2 gui = new Vector2(m.x, Screen.height - m.y);
                if ((m - lastMouse).sqrMagnitude > 4f && Hit(gui, out int hover)) selected = hover;
                lastMouse = m;
                if (RawInput.MouseDown(0) && Hit(gui, out int i))
                {
                    Act(i, 0);
                    return;
                }
            }

            if (RawInput.HasKeyboard)
            {
                if (RawInput.Pressed(Key2.Escape)) { Back(); return; }
                if (RawInput.Pressed(Key2.Up)) Step(-1);
                if (RawInput.Pressed(Key2.Down)) Step(1);
                if (RawInput.Pressed(Key2.Left)) Side(-1, columns, perColumn);
                if (RawInput.Pressed(Key2.Right)) Side(1, columns, perColumn);
                if (RawInput.Pressed(Key2.Enter) || RawInput.Pressed(Key2.Space)) { Act(selected, 0); return; }
            }
            RawInput.PadState p = RawInput.Pad();
            if (p.Present)
            {
                if (p.Cancel) { Back(); return; }
                if (p.PadUp) Step(-1);
                if (p.PadDown) Step(1);
                if (p.PadLeft) Side(-1, columns, perColumn);
                if (p.PadRight) Side(1, columns, perColumn);
                if (p.Confirm) Act(selected, 0);
            }
        }

        // left / right: change a setting's value, or move across the spot list's columns
        void Side(int d, int columns, int perColumn)
        {
            if (page == Page.Tricks) Step(d);
            else if (columns > 1)
            {
                int c = Mathf.Clamp(selected / perColumn + d, 0, columns - 1);
                selected = Mathf.Min(c * perColumn + selected % perColumn, items.Count - 1);
            }
            else if (items.Count > 0 && items[selected].Value != null) Act(selected, d);
        }

        bool Hit(Vector2 gui, out int index)
        {
            for (int i = 0; i < rects.Count && i < items.Count; i++)
                if (rects[i].Contains(gui))
                {
                    index = i;
                    return true;
                }
            index = -1;
            return false;
        }

        // ------------------------------------------------------------------ drawing

        // Settings stays one column like the main menu (it has 11 rows with tilt steering); long lists split in two
        int Columns => page != Page.Tricks && page != Page.Main && page != Page.Settings && page != Page.Lessons && items.Count > 9 ? 2 : 1;
        int PerColumn => Mathf.CeilToInt(items.Count / (float)Columns);
        // (a long list, like World Spots' 24 spots, squeezes its rows to fit under the title)
        float RowHeight => Mathf.Min(Ui.Unit * (Columns > 1 ? 1.05f : 1.3f), (Ui.SafeRect().height - Ui.Unit * 5.2f) / Mathf.Max(1, PerColumn));

        Rect Panel()
        {
            Rect safe = Ui.SafeRect();
            float u = Ui.Unit;
            bool wide = Columns > 1 || page == Page.SpotGoals;
            float w = Mathf.Min(safe.width * (wide ? 0.66f : 0.42f), u * (wide ? 26f : 15f));
            return new Rect(safe.x + u * 0.8f, safe.y, w, safe.height);
        }

        void Layout()
        {
            rects.Clear();
            if (page == Page.Tricks)
            {
                // tabs along the top, back at the bottom left
                Rect safe = Ui.SafeRect();
                float uu = Ui.Unit, x0 = safe.x + uu * 0.8f;
                int tabs = items.Count - 1;
                float tw = (safe.width - uu * 1.6f) / Mathf.Max(1, tabs);
                for (int i = 0; i < tabs; i++) rects.Add(new Rect(x0 + tw * i, safe.y + uu * 2.9f, tw - uu * 0.2f, uu * 1.0f));
                rects.Add(new Rect(x0, safe.yMax - uu * 1.35f, uu * 3f, uu * 1.0f));
                return;
            }
            Rect panel = Panel();
            float u = Ui.Unit, rowH = RowHeight;
            int per = PerColumn;
            float colW = panel.width / Columns;
            float top = panel.y + u * 4.6f;
            for (int i = 0; i < items.Count; i++)
                rects.Add(new Rect(panel.x + colW * (i / per), top + rowH * (i % per), colW - u * 0.4f, rowH * 0.92f));
        }

        void EnsureStyles()
        {
            if (styledFor == Screen.height && title != null) return;
            styledFor = Screen.height;
            float u = Ui.Unit;
            title = Ui.Style(Mathf.RoundToInt(u * 2.1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            item = Ui.Style(Mathf.RoundToInt(u * 0.95f), TextAnchor.MiddleLeft, FontStyle.Bold);
            value = Ui.Style(Mathf.RoundToInt(u * 0.75f), TextAnchor.MiddleRight, FontStyle.Bold);
            small = Ui.Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.MiddleLeft, FontStyle.Bold);
            cardName = Ui.Style(Mathf.RoundToInt(u * 0.72f), TextAnchor.UpperLeft, FontStyle.Bold);
            cardHow = Ui.Style(Mathf.RoundToInt(u * 0.48f), TextAnchor.UpperLeft, FontStyle.Normal);
            cardHow.wordWrap = true;
            note = Ui.Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.UpperLeft, FontStyle.Normal);
            note.wordWrap = true;
        }

        void OnGUI()
        {
            if (!Visible) return;
            EnsureStyles();
            Layout();
            float u = Ui.Unit;
            Rect safe = Ui.SafeRect();
            Rect panel = Panel();
            float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01(shown / 0.35f), 3f);
            float dx = (slide - 1f) * u * 3f;

            if (page == Page.Tricks)
            {
                DrawTricks(safe, u, slide);
                return;
            }
            Ui.Shade(new Rect(0f, 0f, panel.xMax + u * 6f, Screen.height), 0.72f * slide);

            // the game's name, and where in the menu you are
            var head = new Rect(panel.x + dx, safe.y + u * 0.9f, panel.width, u * 2.2f);
            Ui.Text(head, "FLICK CITY", title, new Color(1f, 1f, 1f, slide));
            Ui.Fill(new Rect(panel.x + dx, head.yMax + u * 0.05f, u * 2.6f, u * 0.13f), Ui.Accent);
            // a map made from OpenStreetMap's data credits it (its licence, the ODbL, asks for that)
            string sub = page == Page.Main ? MapName(game.Map) + (game.Map >= 2 ? "  ·  © OPENSTREETMAP" : "")
                : page == Page.SpotGoals ? Short(goalSpot) : Loc.T(PageNames[(int)page]);
            Ui.Text(new Rect(panel.x + dx + u * 2.9f, head.yMax - u * 0.25f, panel.width, u * 0.7f), sub, small, Ui.Accent);

            bool items2 = Columns > 1 || page == Page.SpotGoals;
            GUIStyle itemStyle = item;
            int keepSize = item.fontSize;
            if (items2) item.fontSize = Mathf.RoundToInt(u * 0.68f);
            for (int i = 0; i < items.Count && i < rects.Count; i++)
            {
                Rect r = rects[i];
                r.x += dx;
                bool on = i == selected;
                if (on)
                {
                    Ui.Fill(new Rect(r.x - u * 0.35f, r.y + r.height * 0.18f, u * 0.13f, r.height * 0.64f), Ui.Accent);
                    Ui.Fill(new Rect(r.x - u * 0.2f, r.y, r.width + u * 0.2f, r.height), new Color(1f, 1f, 1f, 0.07f));
                }
                Ui.Text(r, items[i].Label, itemStyle, on ? Color.white : new Color(1f, 1f, 1f, 0.72f), on ? 1.08f : 1f);
                if (items[i].Value != null)
                {
                    string v = items[i].Value;
                    if ((page == Page.Settings && items[i].Label != Loc.T("CENTER TILT")) || (page == Page.Challenges && items[i].Label == Loc.T("OPPONENT")))
                        v = "‹  " + v + "  ›";
                    Ui.Text(new Rect(r.x, r.y, r.width - u * 0.2f, r.height), v, value, on ? Ui.Accent : new Color(1f, 1f, 1f, 0.55f));
                }
            }
            item.fontSize = keepSize;

            bool keys = RawInput.HasKeyboard && !Application.isMobilePlatform;
            string hint = Loc.T(keys ? "ARROWS CHOOSE · ENTER SELECT · ESC BACK" : "TAP TO CHOOSE");
            Ui.Text(new Rect(panel.x + dx, safe.yMax - u * 1.2f, panel.width, u * 0.8f), hint, small, new Color(1f, 1f, 1f, 0.55f));
        }

        // The trick list: a tab per kind of move, and a card per move with its picture on the stick.
        void DrawTricks(Rect safe, float u, float fade)
        {
            List<TrickList.Category> cats = TrickList.Categories;
            if (selected < cats.Count) trickCat = selected;
            trickCat = Mathf.Clamp(trickCat, 0, cats.Count - 1);
            Ui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, 0.9f * fade));

            var head = new Rect(safe.x + u * 0.8f, safe.y + u * 0.5f, safe.width, u * 2f);
            Ui.Text(head, Loc.T("TRICK LIST"), title, Color.white);
            Ui.Fill(new Rect(head.x, head.yMax - u * 0.1f, u * 2.6f, u * 0.13f), Ui.Accent);

            for (int i = 0; i < cats.Count && i < rects.Count; i++)
            {
                Rect r = rects[i];
                bool on = i == trickCat, sel = i == selected;
                Ui.Pill(r, on ? new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.95f) : new Color(1f, 1f, 1f, sel ? 0.16f : 0.08f));
                small.alignment = TextAnchor.MiddleCenter;
                Ui.Text(r, items[i].Label, small, on ? new Color(0.08f, 0.08f, 0.1f) : Color.white, Ui.Fit(items[i].Label, small, r.width * 0.92f), !on);
                small.alignment = TextAnchor.MiddleLeft;
            }

            TrickList.Category cat = cats[trickCat];
            float x0 = safe.x + u * 0.8f, w = safe.width - u * 1.6f;
            GUI.color = new Color(1f, 1f, 1f, 0.75f);
            Ui.Label(new Rect(x0, safe.y + u * 4.05f, w, u * 1.2f), Loc.T(cat.Note), note);
            GUI.color = Color.white;

            // the cards, four across
            const int cols = 4;
            int rows = Mathf.CeilToInt(cat.Entries.Count / (float)cols);
            float top = safe.y + u * 5.3f, bottom = safe.yMax - u * 1.6f;
            float cw = w / cols, ch = Mathf.Min((bottom - top) / Mathf.Max(1, rows), u * 3.4f);
            for (int i = 0; i < cat.Entries.Count; i++)
            {
                TrickList.Entry e = cat.Entries[i];
                var card = new Rect(x0 + cw * (i % cols), top + ch * (i / cols), cw - u * 0.25f, ch - u * 0.2f);
                Ui.Pill(card, new Color(1f, 1f, 1f, 0.06f));
                float s = card.height - u * 0.3f;
                var icon = new Rect(card.x + u * 0.15f, card.y + u * 0.15f, s, s);
                Ui.Pill(icon, new Color(0f, 0f, 0f, 0.55f));
                GUI.DrawTexture(icon, e.Icon, ScaleMode.ScaleToFit, true);
                float tx = icon.xMax + u * 0.25f, tw = card.xMax - tx - u * 0.15f;
                // a long name shrinks to fit its card
                string name = e.Name.ToUpperInvariant();
                float need = cardName.CalcSize(new GUIContent(name)).x * Ui.Condense;
                Ui.Text(new Rect(tx, card.y + u * 0.2f, tw, u * 0.9f), name, cardName, Color.white, Mathf.Min(1f, tw / Mathf.Max(1f, need)));
                GUI.color = new Color(1f, 1f, 1f, 0.7f);
                Ui.Label(new Rect(tx, card.y + u * 1.05f, tw, card.height - u * 1.1f), Loc.T(e.How), cardHow);
                GUI.color = Color.white;
            }

            if (rects.Count > cats.Count)
            {
                Rect b = rects[cats.Count];
                bool sel = selected == cats.Count;
                Ui.Pill(b, new Color(1f, 1f, 1f, sel ? 0.2f : 0.1f));
                small.alignment = TextAnchor.MiddleCenter;
                Ui.Text(b, Loc.T("BACK"), small, Color.white);
                small.alignment = TextAnchor.MiddleLeft;
            }
            bool keys = RawInput.HasKeyboard && !Application.isMobilePlatform;
            string hint = Loc.T(keys ? "LEFT / RIGHT CHANGE TAB · ESC BACK" : "TAP A TAB");
            Ui.Text(new Rect(x0 + u * 3.6f, safe.yMax - u * 1.35f, w, u * 1f), hint, small, new Color(1f, 1f, 1f, 0.55f));
        }
    }
}
