using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The menu: the title screen when the game starts and the pause menu after. A list down the left in the HUD's
    /// condensed capitals over a dark fade, the skater framed on the right while the camera circles them.
    /// Main: skate (or resume), the replay, Career, Free ride, the Skater screen, music, settings, quit.
    /// Career: the player's name, rank, XP and bests (Career) over its rows: the name, Challenges (the map's spot goals),
    /// Games (S.K.A.T.E., 1-Up, Score Attack against the computer or a friend) and How to (Learn to skate, the trick
    /// list, How to play). Free ride: skate, the map and its spots, Games, the park editor. BACK goes up a level; Games
    /// goes back to whichever of Career and Free ride it came from. Map: the whole screen, a tab per map along the top
    /// and every spot of the map below, in cards grouped by city or park (the part of a spot's name that repeats,
    /// "EMB · SF" under SF), flowed into columns. Music: your own songs, or Spotify or YouTube Music (MusicPlayer).
    /// Trick list: every move with a picture of how to do it on the trick board or stick (TrickList), a tab per kind. Settings: graphics, camera, sound (a volume each for all
    /// sound, the board, the city and the music: Volumes), controls (tilt or thumb steering with the trick board, or
    /// the trick stick), tilt sensitivity and centring, and the language (Loc: every label is translated as it's
    /// added, so changing it rebuilds the page in the new language). BACK is a gold button at the bottom left of
    /// every page but the main one.
    /// Taps and clicks are read directly (like the Skater screen), so it works with a finger, a mouse, the keyboard
    /// (arrows, Enter, Esc) or a controller (d-pad, A, B).
    /// </summary>
    public class GameMenu : MonoBehaviour
    {
        enum Page { Main, Maps, Settings, Tricks, Challenges, Goals, SpotGoals, Lessons, Sound, Music, Career, FreeRide, HowTo }

        struct Item
        {
            public string Label, Value;
            public Action<int> Act;   // 0 = choose it, ±1 = change its value left / right
            public int Volume;        // a volume slider: SoundKind + 1 (0: not one)
            public string Group;      // on the map page: the city or park a spot card is under
            public bool Here;         // on the map page: the map or spot you're at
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
        GUIStyle title, item, value, small, smallMid, tab, backStyle, cardName, spotName, cardHow, note;
        int styledFor = -1;
        int trickCat;
        string goalSpot = "";
        string tiltNote;   // after Center Tilt: whether it worked
        int backIndex = -1;   // the BACK button's item, drawn apart from the list
        int mapTabs;          // on the map page: the first items are the maps' tabs, then the spots
        int musicVersion;
        readonly List<(string text, Rect r)> headers = new List<(string, Rect)>();

        static readonly string[] PageNames = { "", "MAP", "SETTINGS", "TRICK LIST", "GAMES", "CHALLENGES", "SPOT GOALS", "LEARN TO SKATE", "SOUND", "MUSIC", "CAREER", "FREE RIDE", "HOW TO" };

        Page gamesFrom = Page.Career;   // Games is under both Career and Free ride: BACK goes to the one it came from
        Page closedOn = Page.Main;      // where the menu was left for the help, the Skater screen, the editor, the replay

        // typing the player's name (Career → Name): the phone's keyboard, or keys on a computer
        bool editing;
        string editText = "";
        TouchScreenKeyboard keyboard;
        int nameRow = -1;
        int cardXp, cardGoals, cardGoalTotal;   // the career card's numbers, read when the page is built

        public void Init(Game g) => game = g;

        public void Open() => OpenAt(Page.Main);

        /// <summary>Back from the help, the Skater screen, the park editor or the replay: the page they were opened from.</summary>
        public void Reopen() => OpenAt(closedOn);

        void OpenAt(Page p)
        {
            Visible = true;
            openedFrame = Time.frameCount;
            shown = 0f;
            Go(p);
        }

        public void Close()
        {
            StopEditing(false);
            closedOn = page;
            Visible = false;
        }

        // the page BACK goes to
        Page Parent(Page p)
        {
            switch (p)
            {
                case Page.HowTo: case Page.Goals: return Page.Career;
                case Page.Lessons: case Page.Tricks: return Page.HowTo;
                case Page.Maps: return Page.FreeRide;
                case Page.Challenges: return gamesFrom;
                case Page.SpotGoals: return Page.Goals;
                case Page.Sound: return Page.Settings;
                default: return Page.Main;
            }
        }

        void Go(Page p)
        {
            StopEditing(false);
            if (p == Page.Challenges && (page == Page.Career || page == Page.FreeRide)) gamesFrom = page;
            page = p;
            selected = 0;
            Build();
            // on the map, start at the spot you're at; on the trick list, at the last tab looked at
            if (p == Page.Maps) selected = Mathf.Clamp(mapTabs + game.SpotIndex, 0, items.Count - 1);
            if (p == Page.Tricks) selected = trickCat;
            // on the lessons, at the next one to do
            if (p == Page.Lessons) selected = Mathf.Clamp(Tutorial.FirstToDo + (game.Tutorial.Active ? 1 : 0), 0, items.Count - 1);
        }

        void Add(string label, string val, Action<int> act) => items.Add(new Item { Label = label, Value = val, Act = act });

        // the gold BACK button, to the page above
        void AddBack(Page to)
        {
            backIndex = items.Count;
            Add(Loc.T("BACK"), null, d => { if (d == 0) Go(to); });
        }

        // a volume: ‹ › or a tap on − / + changes it a step, a tap on the bar sets it
        void AddVolume(string label, SoundKind k) =>
            items.Add(new Item { Label = label, Value = Volumes.Percent(k), Volume = (int)k + 1, Act = d =>
            {
                // Enter goes up a step, and from the top back to silent
                Volumes.Step(k, d != 0 ? d : Volumes.Level(k) >= Volumes.Steps ? -Volumes.Steps : 1);
                Build();
            } });

        /// <summary>
        /// A spot's card title and the group it's under. Names are "A · B"; whichever side repeats across the map is the
        /// group (World Spots' cities: "EMB · SF" is EMB under SF; World Parks' parks: "Venice · bowl" is bowl under
        /// Venice). A name without the dot goes under a group it names ("Place de la République"), else on its own.
        /// </summary>
        static void Grouped(IReadOnlyList<City.Spot> spots, List<(string title, string group)> into)
        {
            into.Clear();
            var left = new Dictionary<string, int>();
            var right = new Dictionary<string, int>();
            foreach (City.Spot sp in spots)
                if (Split(sp.Name, out string a, out string b))
                {
                    left[a] = left.TryGetValue(a, out int n) ? n + 1 : 1;
                    right[b] = right.TryGetValue(b, out int m) ? m + 1 : 1;
                }
            int repeatL = 0, repeatR = 0;
            foreach (int n in left.Values) if (n > 1) repeatL += n;
            foreach (int n in right.Values) if (n > 1) repeatR += n;
            bool byRight = repeatR > repeatL;
            Dictionary<string, int> groups = byRight ? right : left;
            foreach (City.Spot sp in spots)
            {
                if (Split(sp.Name, out string a, out string b))
                {
                    into.Add(byRight ? (a, b) : (b, a));
                    continue;
                }
                string g = "";
                foreach (string k in groups.Keys)
                    if (sp.Name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) g = k;
                into.Add((sp.Name, g));
            }
        }

        static bool Split(string name, out string a, out string b)
        {
            int dot = name.IndexOf(" · ", StringComparison.Ordinal);
            a = dot > 0 ? name.Substring(0, dot) : name;
            b = dot > 0 ? name.Substring(dot + 3) : null;
            return dot > 0;
        }

        static readonly List<(string title, string group)> grouped = new List<(string, string)>();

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
            backIndex = -1;
            mapTabs = 0;
            built++;
            if (game.Music != null) musicVersion = game.Music.Version;
            switch (page)
            {
                case Page.Main:
                    Add(Loc.T(game.Started ? "RESUME" : "SKATE"), null, d => { if (d == 0) game.Resume(); });
                    if (game.Started && game.CanReplay) Add(Loc.T("REPLAY"), null, d => { if (d == 0) game.OpenReplay(); });
                    Add(Loc.T("CAREER"), game.Challenges.Active || game.Tutorial.Active ? Loc.T("PLAYING") : Career.RankName(Career.Rank),
                        d => { if (d == 0) Go(Page.Career); });
                    Add(Loc.T("FREE RIDE"), MapName(game.Map) + "  ·  " + Short(game.Spots[game.SpotIndex].Name), d => { if (d == 0) Go(Page.FreeRide); });
                    Add(Loc.T("SKATER"), null, d => { if (d == 0) game.OpenSkaterFromMenu(); });
                    Add(Loc.T("MUSIC"), MusicValue(), d => { if (d == 0) Go(Page.Music); });
                    Add(Loc.T("SETTINGS"), null, d => { if (d == 0) Go(Page.Settings); });
                    Add(Loc.T("QUIT"), null, d => { if (d == 0) game.Quit(); });
                    break;
                case Page.Career:
                {
                    cardXp = Career.Xp;
                    Career.GoalCounts(out cardGoals, out cardGoalTotal);
                    nameRow = items.Count;
                    Add(Loc.T("NAME"), Career.HasName ? Career.Name.ToUpperInvariant() : Loc.T("TAP TO SET"), d => { if (d == 0) StartEditing(); });
                    Add(Loc.T("CHALLENGES"), game.Goals.DoneCount + " / " + game.Goals.Goals.Count, d => { if (d == 0) Go(Page.Goals); });
                    Add(Loc.T("GAMES"), game.Challenges.Active ? Loc.T("PLAYING") : null, d => { if (d == 0) Go(Page.Challenges); });
                    Add(Loc.T("HOW TO"), game.Tutorial.Active ? Loc.T("PLAYING") : null, d => { if (d == 0) Go(Page.HowTo); });
                    AddBack(Page.Main);
                    break;
                }
                case Page.HowTo:
                    Add(Loc.T("LEARN TO SKATE"), game.Tutorial.Active ? Loc.T("PLAYING")
                        : Tutorial.DoneCount == Tutorial.Count ? Loc.T("DONE") : Tutorial.DoneCount + " / " + Tutorial.Count,
                        d => { if (d == 0) Go(Page.Lessons); });
                    Add(Loc.T("TRICK LIST"), null, d => { if (d == 0) Go(Page.Tricks); });
                    Add(Loc.T("HOW TO PLAY"), null, d => { if (d == 0) game.OpenHelpFromMenu(); });
                    AddBack(Page.Career);
                    break;
                case Page.FreeRide:
                    // skating on your own: out of a game or a lesson, back to the spot
                    Add(Loc.T("SKATE"), null, d =>
                    {
                        if (d != 0) return;
                        if (game.Challenges.Active || game.Tutorial.Active) game.GoToSpot(game.SpotIndex);
                        else game.Resume();
                    });
                    Add(Loc.T("MAP"), MapName(game.Map) + "  ·  " + Short(game.Spots[game.SpotIndex].Name), d =>
                    {
                        if (d == 0) Go(Page.Maps);
                        else
                        {
                            game.LoadMap((game.Map + d + Game.MapNames.Length) % Game.MapNames.Length);
                            Build();
                        }
                    });
                    Add(Loc.T("GAMES"), game.Challenges.Active ? Loc.T("PLAYING") : null, d => { if (d == 0) Go(Page.Challenges); });
                    Add(Loc.T("PARK EDITOR"), game.ParkPieces > 0 ? Loc.Count(game.ParkPieces, "{0} piece", "{0} pieces").ToUpperInvariant() : null, d => { if (d == 0) game.OpenParkEditor(); });
                    AddBack(Page.Main);
                    break;
                case Page.Maps:
                {
                    // a tab per map (choosing one loads it and stays here, to pick a spot), then its spots
                    for (int i = 0; i < Game.MapNames.Length; i++)
                    {
                        int m = i;
                        items.Add(new Item { Label = MapName(i), Here = m == game.Map, Act = d =>
                        {
                            if (d != 0 || m == game.Map) return;
                            game.LoadMap(m);
                            Build();
                            selected = m;
                        } });
                    }
                    mapTabs = items.Count;
                    Grouped(game.Spots, grouped);
                    for (int i = 0; i < game.Spots.Count; i++)
                    {
                        int s = i;
                        items.Add(new Item
                        {
                            Label = grouped[i].title.ToUpperInvariant(), Group = grouped[i].group.ToUpperInvariant(),
                            Here = i == game.SpotIndex, Act = d => { if (d == 0) game.GoToSpot(s); },
                        });
                    }
                    AddBack(Page.FreeRide);
                    break;
                }
                case Page.Music:
                {
                    MusicPlayer mp = game.Music;
                    Add(Loc.T("SOURCE"), Loc.T(MusicPlayer.SourceNames[(int)mp.Source]), d => { mp.CycleSource(d); Build(); });
                    if (mp.Source == MusicSource.MyMusic)
                    {
                        if (mp.Folders.Count > 0)
                        {
                            Add(Loc.T("FOLDER"), mp.FolderName.ToUpperInvariant() + "  (" + mp.SongCount + ")", d => { mp.CycleFolder(d); Build(); });
                            Add(Loc.T("SHUFFLE"), Loc.T(mp.Shuffle ? "ON" : "OFF"), d => { mp.ToggleShuffle(); Build(); });
                        }
                        Add(Loc.T("PLAY / PAUSE"), mp.NowPlaying == null ? null : Loc.T(mp.Paused ? "PAUSED" : "PLAYING"), d => { if (d == 0) { mp.PlayPause(); Build(); } });
                        Add(Loc.T("NEXT SONG"), null, d => { if (d == 0) mp.Next(); });
                        Add(Loc.T("PREVIOUS SONG"), null, d => { if (d == 0) mp.Previous(); });
                        AddVolume(Loc.T("VOLUME"), SoundKind.Music);
                        Add(Loc.T("LOOK FOR SONGS"), mp.Scanning ? Loc.T("LOOKING") : null, d => { if (d == 0) { mp.Rescan(true); Build(); } });
                    }
                    else if (mp.Source != MusicSource.Off)
                    {
                        string app = Loc.T(MusicPlayer.SourceNames[(int)mp.Source]);
                        Add(Loc.F("OPEN {0}", app), null, d => { if (d == 0) mp.OpenApp(); });
                        Add(Loc.T("PLAY / PAUSE"), null, d => { if (d == 0) mp.PlayPause(); });
                        Add(Loc.T("NEXT SONG"), null, d => { if (d == 0) mp.Next(); });
                        Add(Loc.T("PREVIOUS SONG"), null, d => { if (d == 0) mp.Previous(); });
                    }
                    AddBack(Page.Main);
                    break;
                }
                case Page.Sound:
                    AddVolume(Loc.T("ALL SOUND"), SoundKind.Master);
                    AddVolume(Loc.T("SKATEBOARD"), SoundKind.Board);
                    AddVolume(Loc.T("CITY"), SoundKind.City);
                    AddVolume(Loc.T("MUSIC"), SoundKind.Music);
                    AddBack(Page.Settings);
                    break;
                case Page.Tricks:
                    for (int i = 0; i < TrickList.Categories.Count; i++)
                    {
                        int c = i;
                        Add(Loc.T(TrickList.Categories[i].Name), null, d => { if (d == 0) trickCat = c; });
                    }
                    AddBack(Page.HowTo);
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
                    AddBack(gamesFrom);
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
                    AddBack(Page.HowTo);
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
                    AddBack(Page.Career);
                    break;
                }
                case Page.SpotGoals:
                {
                    foreach (Goal g in game.Goals.Goals)
                        if (g.Spot == goalSpot) Add(Loc.T(g.Text).ToUpperInvariant(), game.Goals.IsDone(g) ? Loc.T("DONE") : null, d => { });
                    int index = 0;
                    for (int i = 0; i < game.Spots.Count; i++) if (game.Spots[i].Name == goalSpot) index = i;
                    Add(Loc.T("SKATE HERE"), null, d => { if (d == 0) game.GoToSpot(index); });
                    AddBack(Page.Goals);
                    break;
                }
                case Page.Settings:
                    Add(Loc.T("GRAPHICS"), Loc.T(game.HighGraphics ? "HIGH" : "LOW", "graphics"), d => { game.ToggleGraphics(); Build(); });
                    Add(Loc.T("CAMERA"), Loc.T(game.LowCamera ? "LOW" : "HIGH", "camera"), d => { game.ToggleCamera(); Build(); });
                    // a volume each for everything, the board, the city and the music; ‹ › here is everything's
                    Add(Loc.T("SOUND"), Volumes.Percent(SoundKind.Master), d =>
                    {
                        if (d == 0) Go(Page.Sound);
                        else
                        {
                            Volumes.Step(SoundKind.Master, d);
                            Build();
                        }
                    });
                    // how the phone is played: tilt or thumb steering with the trick board, or the trick stick
                    Add(Loc.T("CONTROLS"), SkateControls.SchemeName(SkateControls.Scheme), d =>
                    {
                        SkateControls.Scheme = (ControlScheme)(((int)SkateControls.Scheme + (d < 0 ? 2 : 1)) % 3);
                        TrickList.Rebuild();
                        Build();
                    });
                    // the trick board (or stick) on the left and the steering on the right
                    Add(Loc.T("LEFT-HANDED"), Loc.T(SkateControls.LeftHanded ? "ON" : "OFF"), d =>
                    {
                        SkateControls.LeftHanded = !SkateControls.LeftHanded;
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
                    // how hard manuals and grinds are to balance (Skater.BalanceLevel); off, they just hold
                    Add(Loc.T("BALANCE"), Skater.BalanceLevelName(Skater.BalanceLevel), d =>
                    {
                        Skater.BalanceLevel = (Skater.BalanceLevel + (d < 0 ? 3 : 1)) % 4;
                        Build();
                    });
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
                    AddBack(Page.Main);
                    break;
            }
            selected = Mathf.Clamp(selected, 0, items.Count - 1);
        }

        string MusicValue()
        {
            MusicPlayer mp = game.Music;
            if (mp == null || mp.Source == MusicSource.Off) return Loc.T("OFF");
            if (mp.Source == MusicSource.MyMusic && mp.NowPlaying != null && !mp.Paused) return "♪  " + Loc.T("PLAYING");
            return Loc.T(MusicPlayer.SourceNames[(int)mp.Source]);
        }

        void Back()
        {
            if (editing) StopEditing(false);
            else if (page != Page.Main) Go(Parent(page));
            else if (game.Started) game.Resume();
        }

        // ------------------------------------------------------------------ the name

        void StartEditing()
        {
            editing = true;
            editText = Career.Name;
            keyboard = null;
            // a phone types with its own keyboard; a computer with keys (read in OnGUI)
            if (Application.isMobilePlatform && TouchScreenKeyboard.isSupported)
            {
                keyboard = TouchScreenKeyboard.Open(editText, TouchScreenKeyboardType.Default, false, false, false, false, "", Career.MaxName);
                if (keyboard != null) keyboard.characterLimit = Career.MaxName;
            }
            Build();
        }

        void StopEditing(bool keep)
        {
            if (!editing) return;
            editing = false;
            if (keyboard != null)
            {
                if (keyboard.active) keyboard.active = false;
                keyboard = null;
            }
            if (keep) Career.Name = editText;
            Build();
        }

        // the phone's keyboard: follow what's typed, and keep it when it's closed with Done (or tapped away from)
        void PollKeyboard()
        {
            if (keyboard == null) return;
            editText = Filter(keyboard.text);
            switch (keyboard.status)
            {
                case TouchScreenKeyboard.Status.Done:
                case TouchScreenKeyboard.Status.LostFocus:
                    StopEditing(true);
                    break;
                case TouchScreenKeyboard.Status.Canceled:
                    StopEditing(false);
                    break;
            }
        }

        static string Filter(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in s)
                if (Career.Allowed(c) && sb.Length < Career.MaxName) sb.Append(c);
            return sb.ToString();
        }

        // keys typed on a computer, while the name is being typed
        void TypeKeys(Event e)
        {
            if (!editing || keyboard != null || e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) StopEditing(true);
            else if (e.keyCode == KeyCode.Escape) StopEditing(false);
            else if (e.keyCode == KeyCode.Backspace)
            {
                if (editText.Length > 0) editText = editText.Substring(0, editText.Length - 1);
            }
            else if (e.character != '\0' && Career.Allowed(e.character) && editText.Length < Career.MaxName) editText += e.character;
            else return;
            e.Use();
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
            if (editing)
            {
                PollKeyboard();
                // a tap or click anywhere else keeps the name
                RawInput.GetTouches(touches);
                bool tapped = false;
                foreach (TouchPoint t in touches) tapped |= t.Began;
                if (keyboard == null && (tapped || (RawInput.HasMouse && RawInput.MouseDown(0)))) StopEditing(true);
                return;
            }
            // the music page (and the main menu's music line) follow the player: a scan ending, a song starting
            if ((page == Page.Music || page == Page.Main) && game.Music != null && game.Music.Version != musicVersion) Build();
            Layout();
            int columns = Columns, perColumn = PerColumn;

            RawInput.GetTouches(touches);
            foreach (TouchPoint t in touches)
            {
                var gui = new Vector2(t.Pos.x, Screen.height - t.Pos.y);
                if (t.Began && Hit(gui, out int i))
                {
                    Tap(i, gui);
                    return;
                }
            }
            if (touches.Count == 0 && RawInput.HasMouse)
            {
                Vector2 m = RawInput.MousePosition;
                Vector2 gui = new Vector2(m.x, Screen.height - m.y);
                if ((m - lastMouse).sqrMagnitude > 4f && Hit(gui, out int hover)) selected = hover;
                lastMouse = m;
                if (RawInput.MouseDown(0) && Hit(gui, out int i))
                {
                    Tap(i, gui);
                    return;
                }
            }

            if (RawInput.HasKeyboard)
            {
                if (RawInput.Pressed(Key2.Escape)) { Back(); return; }
                if (RawInput.Pressed(Key2.Up)) Vertical(-1);
                if (RawInput.Pressed(Key2.Down)) Vertical(1);
                if (RawInput.Pressed(Key2.Left)) Side(-1, columns, perColumn);
                if (RawInput.Pressed(Key2.Right)) Side(1, columns, perColumn);
                if (RawInput.Pressed(Key2.Enter) || RawInput.Pressed(Key2.Space)) { Act(selected, 0); return; }
            }
            RawInput.PadState p = RawInput.Pad();
            if (p.Present)
            {
                if (p.Cancel) { Back(); return; }
                if (p.PadUp) Vertical(-1);
                if (p.PadDown) Vertical(1);
                if (p.PadLeft) Side(-1, columns, perColumn);
                if (p.PadRight) Side(1, columns, perColumn);
                if (p.Confirm) Act(selected, 0);
            }
        }

        // a tap or click: a volume's − / + or bar changes it, anything else is chosen
        void Tap(int i, Vector2 gui)
        {
            selected = i;
            Item it = items[i];
            if (it.Volume > 0)
            {
                var k = (SoundKind)(it.Volume - 1);
                SliderParts(rects[i], out Rect minus, out Rect bar, out Rect plus);
                if (minus.Contains(gui)) Volumes.Step(k, -1);
                else if (plus.Contains(gui)) Volumes.Step(k, 1);
                else if (gui.x > minus.xMax && gui.x < plus.x)
                    Volumes.Step(k, Mathf.Clamp(Mathf.CeilToInt((gui.x - bar.x) / bar.width * Volumes.Steps), 0, Volumes.Steps) - Volumes.Level(k));
                else return;   // the label only picks the row
                Build();
                return;
            }
            Act(i, 0);
        }

        // up / down: the next row, or on the map page the nearest card above or below
        void Vertical(int d)
        {
            if (page == Page.Maps) Move(new Vector2(0f, d));
            else Step(d);
        }

        // on the map page, arrows go to the nearest tab, card or button that way
        void Move(Vector2 dir)
        {
            if (selected < 0 || selected >= rects.Count)
            {
                selected = 0;
                return;
            }
            Vector2 from = rects[selected].center;
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < rects.Count && i < items.Count; i++)
            {
                if (i == selected) continue;
                Vector2 d = rects[i].center - from;
                float along = Vector2.Dot(d, dir);
                if (along < 1f) continue;
                float across = Mathf.Abs(dir.x != 0f ? d.y : d.x);
                float score = along + across * 3f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            if (best >= 0) selected = best;
        }

        // left / right: change a setting's value, or move across the columns
        void Side(int d, int columns, int perColumn)
        {
            if (page == Page.Tricks) Step(d);
            else if (page == Page.Maps) Move(new Vector2(d, 0f));
            else if (columns > 1 && selected != backIndex)
            {
                int c = Mathf.Clamp(selected / perColumn + d, 0, columns - 1);
                selected = Mathf.Min(c * perColumn + selected % perColumn, ListCount - 1);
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

        // ------------------------------------------------------------------ layout

        // the rows of the list (BACK is apart, at the bottom)
        int ListCount => backIndex >= 0 ? items.Count - 1 : items.Count;
        // long lists (spot goals) split in two; the main menu, settings, lessons, sound and music stay one column
        int Columns => (page == Page.Challenges || page == Page.Goals || page == Page.SpotGoals) && ListCount > 9 ? 2 : 1;
        int PerColumn => Mathf.Max(1, Mathf.CeilToInt(ListCount / (float)Columns));
        // (a long list squeezes its rows to fit between the title and BACK)
        float RowHeight => Mathf.Min(Ui.Unit * (Columns > 1 ? 1.05f : 1.3f),
            (Ui.SafeRect().height - Ui.Unit * ((backIndex >= 0 ? 6.9f : 6.0f) + (page == Page.Career ? CardBottom - 4.6f : 0f))) / PerColumn);

        // the career card, between the title and Career's rows (in units from the top of the safe area)
        const float CardTop = 4.2f, CardBottom = 10.6f;

        Rect Panel()
        {
            Rect safe = Ui.SafeRect();
            float u = Ui.Unit;
            bool wide = Columns > 1 || page == Page.SpotGoals;
            float w = Mathf.Min(safe.width * (wide ? 0.66f : 0.42f), u * (wide ? 26f : 15f));
            return new Rect(safe.x + u * 0.8f, safe.y, w, safe.height);
        }

        // the gold BACK button, bottom left
        static Rect BackRect(Rect safe, float u, float x) => new Rect(x, safe.yMax - u * 1.95f, u * 4.6f, u * 1.4f);

        int built, layoutBuilt = -1, layoutW, layoutH;

        void Layout()
        {
            if (layoutBuilt == built && layoutW == Screen.width && layoutH == Screen.height && rects.Count == items.Count) return;
            layoutBuilt = built;
            layoutW = Screen.width;
            layoutH = Screen.height;
            rects.Clear();
            headers.Clear();
            Rect safe = Ui.SafeRect();
            float u = Ui.Unit;
            if (page == Page.Tricks)
            {
                // tabs along the top, back at the bottom left
                float x0 = safe.x + u * 0.8f;
                int tabs = items.Count - 1;
                float tw = (safe.width - u * 1.6f) / Mathf.Max(1, tabs);
                for (int i = 0; i < tabs; i++) rects.Add(new Rect(x0 + tw * i, safe.y + u * 2.9f, tw - u * 0.2f, u * 1.0f));
                rects.Add(BackRect(safe, u, x0));
                return;
            }
            if (page == Page.Maps)
            {
                LayoutMaps(safe, u);
                return;
            }
            Rect panel = Panel();
            float rowH = RowHeight;
            int per = PerColumn, n = ListCount;
            float colW = panel.width / Columns;
            float top = panel.y + u * (page == Page.Career ? CardBottom : 4.6f);
            for (int i = 0; i < items.Count; i++)
            {
                if (i == backIndex) rects.Add(BackRect(safe, u, panel.x));
                else rects.Add(new Rect(panel.x + colW * (i / per), top + rowH * (i % per), colW - u * 0.4f, rowH * 0.92f));
            }
        }

        // The map page: the maps' tabs across the top, then the spots in cards. Each group (a city, a park) is its header
        // and its cards one under the other, kept together in one column; the groups flow down and across in order.
        void LayoutMaps(Rect safe, float u)
        {
            float x0 = safe.x + u * 0.8f, w = safe.width - u * 1.6f;
            float tw = w / Mathf.Max(1, mapTabs);
            for (int i = 0; i < mapTabs; i++) rects.Add(new Rect(x0 + tw * i, safe.y + u * 2.9f, tw - u * 0.2f, u * 1.15f));

            // the groups in order, each a header (if there's more than one group) and its spots
            var blocks = new List<(string head, List<int> spots)>();
            for (int i = mapTabs; i < items.Count; i++)
            {
                if (i == backIndex) continue;
                string g = items[i].Group;
                int at = string.IsNullOrEmpty(g) ? -1 : blocks.FindIndex(b => b.head == g);
                if (at < 0)
                {
                    blocks.Add((string.IsNullOrEmpty(g) ? null : g, new List<int>()));
                    at = blocks.Count - 1;
                }
                blocks[at].spots.Add(i);
            }
            bool heads = blocks.Count > 1;
            int lines = 0;
            foreach (var b in blocks) lines += b.spots.Count + (heads && b.head != null ? 1 : 0);
            int cols = lines <= 7 ? 2 : lines <= 16 ? 3 : 4;
            int target = Mathf.CeilToInt(lines / (float)cols);

            // which column and row each block starts at
            var place = new List<Vector2Int>();
            int col = 0, row = 0, rows = 1;
            foreach (var b in blocks)
            {
                int n = b.spots.Count + (heads && b.head != null ? 1 : 0);
                if (row > 0 && row + n > target && col < cols - 1)
                {
                    col++;
                    row = 0;
                }
                place.Add(new Vector2Int(col, row));
                row += n;
                rows = Mathf.Max(rows, row);
            }

            float top = safe.y + u * 4.6f, bottom = safe.yMax - u * 2.4f;
            float rowH = Mathf.Min(u * 1.3f, (bottom - top) / rows);
            float colW = w / cols;
            var spotRects = new Dictionary<int, Rect>();
            for (int k = 0; k < blocks.Count; k++)
            {
                float x = x0 + colW * place[k].x;
                int r = place[k].y;
                if (heads && blocks[k].head != null)
                {
                    headers.Add((blocks[k].head, new Rect(x, top + rowH * r, colW - u * 0.4f, rowH)));
                    r++;
                }
                foreach (int i in blocks[k].spots)
                {
                    spotRects[i] = new Rect(x, top + rowH * r + rowH * 0.06f, colW - u * 0.4f, rowH * 0.88f);
                    r++;
                }
            }
            for (int i = mapTabs; i < items.Count; i++)
                rects.Add(i == backIndex ? BackRect(safe, u, x0) : spotRects[i]);
        }

        // a volume row's parts: − on the left, the bar, + on the right (the hit areas are the row's full height)
        static void SliderParts(Rect r, out Rect minus, out Rect bar, out Rect plus)
        {
            float u = Ui.Unit;
            float w = Mathf.Min(r.width * 0.55f, u * 8f);
            minus = new Rect(r.xMax - w, r.y, u * 1.1f, r.height);
            plus = new Rect(r.xMax - u * 1.1f, r.y, u * 1.1f, r.height);
            bar = new Rect(minus.xMax + u * 0.15f, r.center.y - u * 0.2f, plus.x - minus.xMax - u * 0.3f, u * 0.4f);
        }

        // ------------------------------------------------------------------ drawing

        void EnsureStyles()
        {
            if (styledFor == Screen.height && title != null) return;
            styledFor = Screen.height;
            float u = Ui.Unit;
            title = Ui.Style(Mathf.RoundToInt(u * 2.1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            item = Ui.Style(Mathf.RoundToInt(u * 0.95f), TextAnchor.MiddleLeft, FontStyle.Bold);
            value = Ui.Style(Mathf.RoundToInt(u * 0.75f), TextAnchor.MiddleRight, FontStyle.Bold);
            small = Ui.Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.MiddleLeft, FontStyle.Bold);
            smallMid = Ui.Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            tab = Ui.Style(Mathf.RoundToInt(u * 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            backStyle = Ui.Style(Mathf.RoundToInt(u * 0.78f), TextAnchor.MiddleCenter, FontStyle.Bold);
            cardName = Ui.Style(Mathf.RoundToInt(u * 0.72f), TextAnchor.UpperLeft, FontStyle.Bold);
            spotName = Ui.Style(Mathf.RoundToInt(u * 0.66f), TextAnchor.MiddleLeft, FontStyle.Bold);
            cardHow = Ui.Style(Mathf.RoundToInt(u * 0.48f), TextAnchor.UpperLeft, FontStyle.Normal);
            cardHow.wordWrap = true;
            note = Ui.Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.UpperLeft, FontStyle.Normal);
            note.wordWrap = true;
        }

        void OnGUI()
        {
            if (!Visible) return;
            TypeKeys(Event.current);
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
            if (page == Page.Maps)
            {
                DrawMaps(safe, u, slide);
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
            if (page == Page.Career) DrawCareer(new Rect(panel.x + dx, safe.y + u * CardTop, panel.width - u * 0.4f, u * (CardBottom - CardTop - 0.5f)), u, slide);

            bool items2 = Columns > 1 || page == Page.SpotGoals;
            GUIStyle itemStyle = item;
            int keepSize = item.fontSize;
            if (items2) item.fontSize = Mathf.RoundToInt(u * 0.68f);
            for (int i = 0; i < items.Count && i < rects.Count; i++)
            {
                if (i == backIndex) continue;
                Rect r = rects[i];
                r.x += dx;
                bool on = i == selected;
                if (on)
                {
                    Ui.Fill(new Rect(r.x - u * 0.35f, r.y + r.height * 0.18f, u * 0.13f, r.height * 0.64f), Ui.Accent);
                    Ui.Fill(new Rect(r.x - u * 0.2f, r.y, r.width + u * 0.2f, r.height), new Color(1f, 1f, 1f, 0.07f));
                }
                Color labelColor = on ? Color.white : new Color(1f, 1f, 1f, 0.72f);
                if (items[i].Volume > 0)
                {
                    SliderParts(r, out Rect minus, out _, out _);
                    Ui.Text(r, items[i].Label, itemStyle, labelColor, (on ? 1.08f : 1f) * Ui.Fit(items[i].Label, itemStyle, minus.x - r.x - u * 0.3f));
                    DrawSlider(r, (SoundKind)(items[i].Volume - 1), on);
                    continue;
                }
                Ui.Text(r, items[i].Label, itemStyle, labelColor, on ? 1.08f : 1f);
                if (editing && i == nameRow && page == Page.Career)
                {
                    // the name being typed, with a blinking caret
                    string typed = editText.ToUpperInvariant() + (Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f ? "|" : " ");
                    Ui.Fill(new Rect(r.xMax - u * 7.6f, r.y + r.height * 0.12f, u * 7.4f, r.height * 0.76f), new Color(0f, 0f, 0f, 0.45f));
                    Ui.Text(new Rect(r.x, r.y, r.width - u * 0.35f, r.height), typed, value, Ui.Accent, Ui.Fit(typed, value, u * 7f));
                    continue;
                }
                if (items[i].Value != null)
                {
                    string v = items[i].Value;
                    bool arrows = page == Page.Settings ? items[i].Label != Loc.T("CENTER TILT")
                        : page == Page.Challenges ? items[i].Label == Loc.T("OPPONENT")
                        : page == Page.FreeRide ? items[i].Label == Loc.T("MAP")
                        : page == Page.Music && (items[i].Label == Loc.T("SOURCE") || items[i].Label == Loc.T("FOLDER") || items[i].Label == Loc.T("SHUFFLE"));
                    if (arrows) v = "‹  " + v + "  ›";
                    // a long value (a folder's name) shrinks to fit beside its label
                    float room = r.width - u * 0.2f - (items2 ? u * 3f : u * 5.2f);
                    Ui.Text(new Rect(r.x, r.y, r.width - u * 0.2f, r.height), v, value, on ? Ui.Accent : new Color(1f, 1f, 1f, 0.55f), Ui.Fit(v, value, room));
                }
            }
            item.fontSize = keepSize;

            if (page == Page.Music) DrawMusicNote(u, dx);

            bool keys = RawInput.HasKeyboard && !Application.isMobilePlatform;
            string hint = Loc.T(keys ? "ARROWS CHOOSE · ENTER SELECT · ESC BACK" : "TAP TO CHOOSE");
            if (editing) hint = Loc.T(keys ? "TYPE YOUR NAME · ENTER KEEP · ESC CANCEL" : "TYPE YOUR NAME");
            if (backIndex >= 0 && backIndex < rects.Count)
            {
                Rect b = rects[backIndex];
                b.x += dx;
                DrawBack(b, selected == backIndex, slide);
                Ui.Text(new Rect(b.xMax + u * 0.6f, b.y, panel.width, b.height), hint, small, new Color(1f, 1f, 1f, 0.55f));
            }
            else Ui.Text(new Rect(panel.x + dx, safe.yMax - u * 1.2f, panel.width, u * 0.8f), hint, small, new Color(1f, 1f, 1f, 0.55f));
        }

        // Career's card: the name, the rank and XP with a bar to the next rank, and what's been done
        void DrawCareer(Rect r, float u, float a)
        {
            Ui.Pill(r, new Color(1f, 1f, 1f, 0.06f * a));
            float x = r.x + u * 0.45f, w = r.width - u * 0.9f, y = r.y + u * 0.3f;
            var white = new Color(1f, 1f, 1f, a);
            var dim = new Color(1f, 1f, 1f, 0.65f * a);
            var gold = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, a);

            string name = Career.HasName ? Career.Name.ToUpperInvariant() : Loc.T("NO NAME YET");
            Ui.Text(new Rect(x, y, w, u * 1.1f), name, item, Career.HasName ? white : dim, Ui.Fit(name, item, w));
            y += u * 1.15f;

            int xp = cardXp, rank = Career.RankOf(xp);
            float t = Career.RankProgress(xp, out int nextXp);
            string rankLine = Career.RankName(rank) + "   " + xp.ToString("N0") + " XP";
            Ui.Text(new Rect(x, y, w, u * 0.8f), rankLine, value, gold, Ui.Fit(rankLine, value, w));
            small.alignment = TextAnchor.MiddleLeft;
            Ui.Text(new Rect(x, y, w, u * 0.8f), Loc.T("RANK"), small, dim);
            y += u * 0.95f;

            // the bar to the next rank
            var bar = new Rect(x, y, w, u * 0.28f);
            Ui.Fill(bar, new Color(1f, 1f, 1f, 0.14f * a));
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * t, bar.height), gold);
            y += u * 0.4f;
            string next = rank >= Career.Ranks.Length - 1 ? Loc.T("TOP RANK")
                : Loc.F("{0} AT {1} XP", Career.RankName(rank + 1), nextXp.ToString("N0"));
            Ui.Text(new Rect(x, y, w, u * 0.6f), next, small, dim, Ui.Fit(next, small, w));
            y += u * 0.8f;

            string done = Loc.F("LESSONS {0}/{1}", Tutorial.DoneCount, Tutorial.Count) + "  ·  "
                + Loc.F("GOALS {0}/{1}", cardGoals, cardGoalTotal) + "  ·  " + Loc.F("WINS {0}/{1}", Career.WinCount, Career.Games);
            Ui.Text(new Rect(x, y, w, u * 0.6f), done, small, white, Ui.Fit(done, small, w));
            y += u * 0.65f;
            string bests = Loc.F("BEST COMBO {0}", Career.BestCombo.ToString("N0")) + "  ·  "
                + Loc.F("GRIND {0} M", Career.BestGrind.ToString("0.0")) + "  ·  " + Loc.F("MANUAL {0} S", Career.BestManual.ToString("0.0"));
            Ui.Text(new Rect(x, y, w, u * 0.6f), bests, small, white, Ui.Fit(bests, small, w));
        }

        // BACK: a gold pill with a dark arrow and word, ringed in white while it's the one picked
        void DrawBack(Rect r, bool sel, float a)
        {
            float u = Ui.Unit;
            if (sel)
            {
                float g = u * 0.1f;
                Ui.Round(new Rect(r.x - g, r.y - g, r.width + g * 2f, r.height + g * 2f), new Color(1f, 1f, 1f, 0.95f * a), r.height * 0.5f + g);
            }
            Ui.Round(r, new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, a), r.height * 0.5f);
            var dark = new Color(0.08f, 0.08f, 0.1f, a);
            var arrow = new Rect(r.x + u * 0.25f, r.y - u * 0.08f, u * 1.1f, r.height);
            Ui.Text(arrow, "‹", title, dark, 0.62f, false);
            string word = Loc.T("BACK");
            var text = new Rect(arrow.xMax - u * 0.2f, r.y, r.xMax - arrow.xMax - u * 0.1f, r.height);
            Ui.Text(text, word, backStyle, dark, Ui.Fit(word, backStyle, text.width - u * 0.2f), false);
        }

        // a volume: − and + in rounds at the ends, ten steps between
        void DrawSlider(Rect r, SoundKind k, bool on)
        {
            float u = Ui.Unit;
            SliderParts(r, out Rect minus, out Rect bar, out Rect plus);
            Color accent = on ? Ui.Accent : new Color(1f, 1f, 1f, 0.8f);
            foreach ((Rect zone, string sign) in new[] { (minus, "−"), (plus, "+") })
            {
                float s = Mathf.Min(zone.width, zone.height) * 0.78f;
                var c = new Rect(zone.center.x - s * 0.5f, zone.center.y - s * 0.5f, s, s);
                Ui.Round(c, new Color(1f, 1f, 1f, on ? 0.2f : 0.1f), s * 0.5f);
                Ui.Text(c, sign, smallMid, Color.white, 1.5f, false);
            }
            int level = Volumes.Level(k);
            float gap = u * 0.08f, segW = (bar.width - gap * (Volumes.Steps - 1)) / Volumes.Steps;
            for (int i = 0; i < Volumes.Steps; i++)
            {
                var seg = new Rect(bar.x + (segW + gap) * i, bar.y, segW, bar.height);
                Ui.Fill(seg, i < level ? accent : new Color(1f, 1f, 1f, 0.14f));
            }
        }

        // under the music page's list: what's playing, or why nothing is
        void DrawMusicNote(float u, float dx)
        {
            MusicPlayer mp = game.Music;
            int last = ListCount - 1;
            if (mp == null || last < 0 || last >= rects.Count) return;
            string text;
            bool phone = Application.isMobilePlatform;
            if (mp.Source == MusicSource.Off)
                text = Loc.T("Play your own songs while you skate, or Spotify or YouTube Music alongside the game.");
            else if (mp.Source != MusicSource.MyMusic)
                text = Loc.F("Pick a playlist in {0} and come back: it keeps playing while you skate. Play / pause, next and previous here work on it.",
                    MusicPlayer.AppNames[(int)mp.Source]);
            else if (mp.Scanning) text = Loc.T("Looking for songs…");
            else if (mp.NoPermission)
                text = Loc.T("Flick City isn't allowed to read your songs. Allow it in the phone's Settings → Apps → Flick City → Permissions, then Look for songs.");
            else if (mp.Scanned && mp.Folders.Count == 0)
                text = Loc.T(phone ? "No songs found. Put MP3, OGG or WAV files in the phone's Music or Download folder, then Look for songs."
                    : "No songs found. Put MP3, OGG or WAV files in your Music or Downloads folder, then Look for songs.");
            else if (mp.NowPlaying != null) text = "♪  " + mp.NowPlaying;
            else return;
            Rect lastRow = rects[last];
            Rect panel = Panel();
            float y = lastRow.yMax + u * 0.35f;
            var r = new Rect(panel.x + dx, y, panel.width - u * 0.4f, Mathf.Max(u, (Ui.SafeRect().yMax - u * 2.1f) - y));
            GUI.color = new Color(1f, 1f, 1f, 0.75f);
            Ui.Label(r, text, note);
            GUI.color = Color.white;
        }

        // The map page: a tab per map, then the map's spots in cards under their city or park.
        void DrawMaps(Rect safe, float u, float fade)
        {
            Ui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, 0.88f * fade));
            float x0 = safe.x + u * 0.8f, w = safe.width - u * 1.6f;
            var head = new Rect(x0, safe.y + u * 0.5f, w, u * 2f);
            Ui.Text(head, Loc.T("MAP"), title, Color.white);
            Ui.Fill(new Rect(head.x, head.yMax - u * 0.1f, u * 2.6f, u * 0.13f), Ui.Accent);
            // what's here, and the credit a map from OpenStreetMap's data asks for (ODbL)
            string sub = Loc.Count(game.Spots.Count, "{0} spot", "{0} spots").ToUpperInvariant() + (game.Map >= 2 ? "  ·  © OPENSTREETMAP" : "");
            Ui.Text(new Rect(head.x + u * 2.9f, head.yMax - u * 0.45f, w, u * 0.7f), sub, small, Ui.Accent);

            var dark = new Color(0.08f, 0.08f, 0.1f);
            for (int i = 0; i < mapTabs && i < rects.Count; i++)
            {
                Rect r = rects[i];
                bool here = items[i].Here, sel = i == selected;
                if (sel && !here) Ui.Ring(r, new Color(1f, 1f, 1f, 0.8f), u * 0.07f, r.height * 0.3f);
                Ui.Pill(r, here ? new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.95f) : new Color(1f, 1f, 1f, sel ? 0.18f : 0.08f));
                if (sel && here) Ui.Ring(r, Color.white, u * 0.07f, r.height * 0.3f);
                Ui.Text(r, items[i].Label, tab, here ? dark : Color.white, Ui.Fit(items[i].Label, tab, r.width - u * 0.3f), !here);
            }

            foreach ((string text, Rect r) in headers)
            {
                Ui.Text(new Rect(r.x, r.y + r.height * 0.25f, r.width, r.height * 0.7f), text, small, Ui.Accent, Ui.Fit(text, small, r.width));
                Ui.Fill(new Rect(r.x, r.yMax - u * 0.06f, r.width, u * 0.04f), new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.35f));
            }

            for (int i = mapTabs; i < items.Count && i < rects.Count; i++)
            {
                if (i == backIndex) continue;
                Rect r = rects[i];
                bool sel = i == selected, here = items[i].Here;
                Ui.Pill(r, new Color(1f, 1f, 1f, sel ? 0.17f : 0.06f));
                if (sel) Ui.Ring(r, new Color(1f, 1f, 1f, 0.85f), u * 0.06f, r.height * 0.3f);
                if (here) Ui.Fill(new Rect(r.x + u * 0.12f, r.y + r.height * 0.2f, u * 0.12f, r.height * 0.6f), Ui.Accent);
                float tagW = here ? u * 1.6f : 0f;
                var name = new Rect(r.x + u * 0.4f, r.y, r.width - u * 0.6f - tagW, r.height);
                Ui.Text(name, items[i].Label, spotName, sel || here ? Color.white : new Color(1f, 1f, 1f, 0.8f), Ui.Fit(items[i].Label, spotName, name.width));
                if (here)
                {
                    string t = Loc.T("HERE");
                    var tag = new Rect(r.xMax - tagW, r.y, tagW - u * 0.2f, r.height);
                    small.alignment = TextAnchor.MiddleRight;
                    Ui.Text(tag, t, small, Ui.Accent, Ui.Fit(t, small, tag.width));
                    small.alignment = TextAnchor.MiddleLeft;
                }
            }

            if (backIndex >= 0 && backIndex < rects.Count)
            {
                Rect b = rects[backIndex];
                DrawBack(b, selected == backIndex, fade);
                bool keys = RawInput.HasKeyboard && !Application.isMobilePlatform;
                string hint = Loc.T(keys ? "ARROWS CHOOSE · ENTER SELECT · ESC BACK" : "TAP A MAP, THEN A SPOT");
                Ui.Text(new Rect(b.xMax + u * 0.6f, b.y, w, b.height), hint, small, new Color(1f, 1f, 1f, 0.55f));
            }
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
            float top = safe.y + u * 5.3f, bottom = safe.yMax - u * 2.2f;   // clear of BACK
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

            float hintX = x0 + u * 3.6f;
            if (rects.Count > cats.Count)
            {
                Rect b = rects[cats.Count];
                DrawBack(b, selected == cats.Count, fade);
                hintX = b.xMax + u * 0.6f;
            }
            bool keys = RawInput.HasKeyboard && !Application.isMobilePlatform;
            string hint = Loc.T(keys ? "LEFT / RIGHT CHANGE TAB · ESC BACK" : "TAP A TAB");
            Ui.Text(new Rect(hintX, safe.yMax - u * 1.95f, w, u * 1.4f), hint, small, new Color(1f, 1f, 1f, 0.55f));
        }
    }
}
