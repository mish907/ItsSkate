using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    public enum ChallengeMode { None, Skate, OneUp, ScoreAttack }

    /// <summary>
    /// Challenges against another skater: the computer rival (Easy, Medium, Hard) or a friend on the same phone.
    /// <b>Game of S.K.A.T.E.</b>: one sets a flatground trick, the other has to land the same one or take a letter;
    /// miss your own set and the other sets. Spell S.K.A.T.E. and you lose (on the last letter you get two tries).
    /// <b>1-Up</b>: take turns at one combo each; beat the last one or take a letter, three letters (O.U.T.) and you're out.
    /// <b>Score attack</b>: two minutes at the spot you're at; beat the rival's score (or your friend's run).
    /// S.K.A.T.E. and 1-Up are played on a flat stretch of street (<see cref="City.Battle"/>); the one waiting stands
    /// to the side and the camera follows whoever's skating. Runs every frame before the skaters (after the input),
    /// handing the controls to whoever's turn it is.
    /// </summary>
    [DefaultExecutionOrder(-45)]
    public class Challenges : MonoBehaviour
    {
        public static readonly string[] Opponents = { "COMPUTER · EASY", "COMPUTER · MEDIUM", "COMPUTER · HARD", "2 PLAYERS" };
        public static readonly string[] ModeNames = { "", "GAME OF S.K.A.T.E.", "1-UP", "SCORE ATTACK" };
        static readonly string[] RivalNames = { "Marco", "Tal", "Yuki", "Dani" };
        const float SkateTime = 20f, OneUpTime = 30f, AttackTime = 120f;

        enum Phase { Ready, Attempt, Result, Handoff, Over }

        class Player
        {
            public string Name;
            public Skater Skater;
            public ScoreKeeper Score;
            public SkateControls Controls;
            public bool Human, Main;
            public RivalBrain Brain;
            public int Letters;
            public long RunScore;
        }

        public ChallengeMode Mode { get; private set; }
        public bool Active => Mode != ChallengeMode.None;

        public int Opponent
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("opponent", 1), 0, Opponents.Length - 1);
            set
            {
                PlayerPrefs.SetInt("opponent", Mathf.Clamp(value, 0, Opponents.Length - 1));
                PlayerPrefs.Save();
            }
        }

        bool TwoPlayers => Opponent == 3;

        Game game;
        Skater mainSkater;
        ScoreKeeper mainScore;
        SkateControls mainControls;
        Hud hud;
        SkateCamera cam;
        SkaterLook look;

        readonly Player[] players = new Player[2];
        Skater second;
        ScoreKeeper secondScore;
        int turn;              // whose go it is
        int lastHuman = -1;    // the last human to have a go (to know when to pass the phone)
        Phase phase;
        float timer, clock;
        string resultBig = "", resultSmall = "";
        Color resultColor = Color.white;
        int resultNext;

        // S.K.A.T.E.
        int setter;
        bool matching;
        string setText = "";
        Recipe setRecipe;
        int tries;
        readonly HashSet<string> used = new HashSet<string>();
        readonly HashSet<string> rivalSets = new HashSet<string>();
        int setCount;
        // 1-Up
        long bar;
        // score attack
        long rivalTarget;
        long attackStart;
        // the attempt in progress: what the skater did, for the rival to copy and to check it's flatground
        Recipe recording = new Recipe();
        bool grinded, offFlat, resolved;

        City.Spot venue;

        public void Init(Game g, Skater s, ScoreKeeper sc, SkateControls c, Hud h, SkateCamera sk, SkaterLook l)
        {
            game = g;
            mainSkater = s;
            mainScore = sc;
            mainControls = c;
            hud = h;
            cam = sk;
            look = l;
            Hook(s, sc);
        }

        // ------------------------------------------------------------------ starting and stopping

        public void Begin(ChallengeMode mode)
        {
            Stop();
            Mode = mode;
            bool computer = !TwoPlayers;
            var level = (Level)Mathf.Clamp(Opponent, 0, 2);

            players[0] = new Player
            {
                Name = computer ? "You" : "Player 1", Skater = mainSkater, Score = mainScore, Controls = mainControls,
                Human = true, Main = true,
            };
            bool needSecond = mode != ChallengeMode.ScoreAttack || TwoPlayers;
            int person = look.Person > 0 ? look.Person : 0;
            int other = 1 + (person % HumanBody.People.Length);   // someone else
            if (needSecond) MakeSecond(other, computer);
            players[1] = new Player
            {
                Name = computer ? RivalNames[(other - 1) % RivalNames.Length] : "Player 2",
                Skater = second, Score = secondScore, Controls = second != null ? second.GetComponent<SkateControls>() : null,
                Human = !computer, Brain = computer && second != null ? new RivalBrain(second) { Level = level } : null,
            };

            used.Clear();
            rivalSets.Clear();
            setCount = 0;
            setter = 0;
            matching = false;
            bar = 0;
            lastHuman = 0;
            turn = 0;
            venue = mode == ChallengeMode.ScoreAttack ? game.Spots[game.SpotIndex] : game.CurrentCity.Battle;
            if (mode == ChallengeMode.ScoreAttack && computer)
            {
                float k = level == Level.Easy ? 12000f : level == Level.Medium ? 30000f : 60000f;
                rivalTarget = (long)(Mathf.Round(k * Random.Range(0.85f, 1.15f) / 50f) * 50f);
            }
            BeginTurn(0);
        }

        public void Stop()
        {
            if (!Active && second == null) return;
            Mode = ChallengeMode.None;
            if (players[1]?.Brain != null) players[1].Brain.Stop();
            if (second != null)
            {
                second.Respawn(second.transform.position, 0f);   // clears away a ragdoll
                Destroy(second.gameObject);
                second = null;
                secondScore = null;
            }
            players[0] = players[1] = null;
            mainControls.SkateLocked = false;
            mainSkater.gameObject.SetActive(true);
            Watch(mainSkater, mainScore);
        }

        /// <summary>Leaves the challenge and goes back to skating at the spot.</summary>
        public void Quit()
        {
            Stop();
            game.RespawnAtSpot();
        }

        void MakeSecond(int person, bool computer)
        {
            SkaterLook l = look.Clone();
            l.Person = person;
            if (computer) l.Stance = Random.value < 0.35f ? 1 : 0;
            secondScore = new ScoreKeeper();
            second = new GameObject(computer ? "Rival" : "Player 2").AddComponent<Skater>();
            var c = second.gameObject.AddComponent<SkateControls>();
            c.External = true;
            c.Current = SkateControls.Idle;
            second.Npc = true;
            second.Init(game, c, secondScore, l);
            second.SoundIn3D();
            Physics.IgnoreCollision(second.GetComponent<CapsuleCollider>(), mainSkater.GetComponent<CapsuleCollider>());
            Hook(second, secondScore);
            secondScore.Banked += (v, t) => { if (hud != null && Watched == second) hud.ComboEnded(v, t, true); };
            secondScore.Lost += t => { if (hud != null && Watched == second) hud.ComboEnded(0, t, false); };
        }

        void Hook(Skater s, ScoreKeeper sc)
        {
            s.AirLanded += r => { if (IsTurn(s)) OnAir(r); };
            s.ManualEnded += (sec, a, b) => { if (IsTurn(s)) recording.Add(Move.Manual(sec)); };
            s.GrindStarted += r => { if (IsTurn(s)) grinded = true; };
            s.Bailed += why => { if (IsTurn(s)) Resolve(false, "", 0, why); };
            sc.Banked += (v, t) => { if (IsTurn(s)) Resolve(true, sc.LastFullText, v, ""); };
        }

        bool IsTurn(Skater s) => Active && phase == Phase.Attempt && !resolved && players[turn] != null && players[turn].Skater == s;

        Skater Watched { get; set; }

        void Watch(Skater s, ScoreKeeper sc)
        {
            Watched = s;
            cam.target = s;
            cam.Snap();
            hud.Watch(s, sc);
        }

        // ------------------------------------------------------------------ turns

        void BeginTurn(int who)
        {
            turn = who;
            Player p = players[who];
            if (p.Human && TwoPlayers && lastHuman != who)
            {
                phase = Phase.Handoff;
                timer = 0f;
                PlaceAll();
                return;
            }
            Ready();
        }

        void Ready()
        {
            Player p = players[turn];
            if (p.Human) lastHuman = turn;
            phase = Phase.Ready;
            timer = Mode == ChallengeMode.ScoreAttack ? 1.6f : 1.2f;
            PlaceAll();
        }

        // The one on their go at the start, the other standing to the side watching (or, in score attack, away).
        void PlaceAll()
        {
            Quaternion q = Quaternion.Euler(0f, venue.Yaw, 0f);
            Vector3 aside = venue.Position + q * new Vector3(3f, 0f, -1.5f);
            for (int i = 0; i < 2; i++)
            {
                Player p = players[i];
                if (p?.Skater == null) continue;
                if (i == turn)
                {
                    p.Skater.gameObject.SetActive(true);
                    p.Skater.Respawn(venue.Position, venue.Yaw);
                }
                else if (Mode == ChallengeMode.ScoreAttack) p.Skater.gameObject.SetActive(false);
                else
                {
                    p.Skater.gameObject.SetActive(true);
                    p.Skater.Respawn(aside, venue.Yaw);
                }
            }
            Watch(players[turn].Skater, players[turn].Score);
        }

        void StartAttempt()
        {
            phase = Phase.Attempt;
            resolved = false;
            grinded = offFlat = false;
            recording = new Recipe();
            Player p = players[turn];
            clock = Mode == ChallengeMode.ScoreAttack ? AttackTime : Mode == ChallengeMode.OneUp ? OneUpTime : SkateTime;
            attackStart = p.Score.Total;
            if (p.Brain != null)
            {
                Recipe r;
                if (Mode == ChallengeMode.OneUp) r = p.Brain.Beat(bar);
                else if (matching) r = setRecipe ?? new Recipe().Add(Move.Pop(TrickId.Kickflip));
                else
                {
                    r = p.Brain.SetTrick(setCount);
                    for (int k = 0; k < 30 && (rivalSets.Contains(Key(r)) || used.Contains(r.PredictName())); k++)
                        r = p.Brain.SetTrick(setCount + k);
                    rivalSets.Add(Key(r));
                }
                p.Brain.Skate(r);
            }
        }

        static string Key(Recipe r)
        {
            var sb = new System.Text.StringBuilder(r.Switch ? "S" : "-");
            foreach (Move m in r.Moves)
                sb.Append(m.IsManual ? "m" : (int)m.Trick + (m.Nollie ? "n" : "") + (m.SpinDeg > 0 ? (m.SpinFS ? "f" : "b") : "") + ",");
            return sb.ToString();
        }

        void OnAir(AirRecord r)
        {
            if (!r.Popped && !r.HasTrick)
            {
                if (Mathf.Abs(r.Drop) > 0.25f) offFlat = true;   // rolled off something
                return;
            }
            if (Mathf.Abs(r.Drop) > 0.35f || r.Peak > 1.4f) offFlat = true;
            if (recording.Moves.Count == 0)
            {
                recording.Switch = r.Switch;
                recording.Fakie = r.Fakie;
            }
            recording.Add(Move.From(r));
        }

        // ------------------------------------------------------------------ the rules

        string Letter(Player p) => Word.Substring(Mathf.Clamp(p.Letters - 1, 0, Word.Length - 1), 1);
        string Word => Mode == ChallengeMode.OneUp ? "OUT" : "SKATE";
        int Other(int i) => 1 - i;

        void Resolve(bool landed, string text, long value, string why)
        {
            if (resolved) return;
            resolved = true;
            Player p = players[turn];
            p.Brain?.Stop();
            switch (Mode)
            {
                case ChallengeMode.Skate: ResolveSkate(p, landed, text, why); break;
                case ChallengeMode.OneUp: ResolveOneUp(p, landed, value, why); break;
                case ChallengeMode.ScoreAttack: break;   // the clock ends it
            }
        }

        void ResolveSkate(Player p, bool landed, string text, string why)
        {
            if (landed && grinded) { landed = false; why = "Flatground only: no grinds"; }
            else if (landed && offFlat) { landed = false; why = "Flatground only"; }
            else if (landed && text.Contains("Powerslide")) { landed = false; why = "No powerslides"; }

            if (!matching)
            {
                if (landed && used.Contains(text))
                {
                    Show(text.ToUpperInvariant() + " WAS DONE ALREADY", Verb(p, "sets", "set") + " nothing, " + Verb(players[Other(turn)], "sets", "set"), Ui.BailRed, Other(turn));
                    setter = Other(turn);
                }
                else if (landed)
                {
                    used.Add(text);
                    setCount++;
                    setText = text;
                    setRecipe = recording;
                    matching = true;
                    Player f = players[Other(turn)];
                    tries = f.Letters == Word.Length - 1 ? 2 : 1;
                    Show(Name(p) + " set " + text.ToUpperInvariant(), Verb(f, "has", "have") + " to land it" + (tries == 2 ? " (two tries: last letter)" : ""),
                        Ui.Accent, Other(turn));
                }
                else
                {
                    setter = Other(turn);
                    Show(Name(p) + " missed", (why.Length > 0 ? why + "  ·  " : "") + Verb(players[setter], "sets", "set"), Ui.BailRed, setter);
                }
                return;
            }

            // matching the set trick
            if (landed && text == setText)
            {
                matching = false;
                Show(Name(p) + " landed it!", "No letter. " + Verb(players[setter], "sets", "set") + " again", Ui.Accent, setter);
                return;
            }
            tries--;
            string how = landed ? "That was " + text + ", not " + setText : why;
            if (tries > 0)
            {
                Show(Name(p) + " missed", how + "  ·  one more try", Ui.BailRed, turn);
                return;
            }
            matching = false;
            p.Letters++;
            if (p.Letters >= Word.Length) GameOver(players[setter], how);
            else Show(Verb(p, "takes", "take") + " a letter: " + Letter(p), how, Ui.BailRed, setter);
        }

        void ResolveOneUp(Player p, bool landed, long value, string why)
        {
            int next = Other(turn);
            if (landed && value > bar)
            {
                long old = bar;
                bar = value;
                Show(Name(p) + " put up " + value.ToString("N0"), old > 0 ? "beat " + old.ToString("N0") + "  ·  " + players[next].Name + " to beat it"
                    : players[next].Name + " to beat it", Ui.Accent, next);
                return;
            }
            if (bar <= 0)
            {
                Show(Name(p) + " missed", (why.Length > 0 ? why + "  ·  " : "") + Verb(players[next], "goes", "go"), Ui.BailRed, next);
                return;
            }
            string how = landed ? value.ToString("N0") + " didn't beat " + bar.ToString("N0") : why;
            p.Letters++;
            bar = 0;
            if (p.Letters >= Word.Length) GameOver(players[next], how);
            else Show(Verb(p, "takes", "take") + " a letter: " + Letter(p), how + "  ·  " + Verb(players[next], "starts", "start") + " a new one", Ui.BailRed, next);
        }

        void EndAttackRun()
        {
            Player p = players[turn];
            p.RunScore = p.Score.Total - attackStart;
            p.Brain?.Stop();
            if (!TwoPlayers)
            {
                bool won = p.RunScore > rivalTarget;
                string sc = p.RunScore.ToString("N0") + " vs " + rivalTarget.ToString("N0");
                Over(won ? "You beat " + players[1].Name + "!" : players[1].Name + " wins", sc, won ? Ui.Accent : Ui.BailRed);
                return;
            }
            if (turn == 0)
            {
                Show("Time!", "Player 1 scored " + p.RunScore.ToString("N0") + "  ·  Player 2's run", Ui.Accent, 1);
                return;
            }
            long a = players[0].RunScore, b = players[1].RunScore;
            string score = a.ToString("N0") + " vs " + b.ToString("N0");
            Over(a == b ? "A draw!" : (a > b ? "Player 1" : "Player 2") + " wins", score, Ui.Accent);
        }

        string Name(Player p) => p.Name;

        // "Tal sets" but "You set": the player against the computer is "You"
        static string Verb(Player p, string verb, string youVerb) => p.Name + " " + (p.Main && p.Name == "You" ? youVerb : verb);

        void GameOver(Player winner, string how)
        {
            bool youWon = winner.Main;
            string title = TwoPlayers ? winner.Name + " wins!" : youWon ? "You win!" : winner.Name + " wins";
            Over(title, how + "  ·  " + LettersLine(), youWon || TwoPlayers ? Ui.Accent : Ui.BailRed);
        }

        string LettersLine() => players[0].Name + " " + Spelled(players[0]) + "   " + players[1].Name + " " + Spelled(players[1]);

        string Spelled(Player p) => p.Letters == 0 ? "-" : string.Join(".", Word.Substring(0, Mathf.Min(p.Letters, Word.Length)).ToCharArray()) + ".";

        void Show(string big, string small, Color c, int next)
        {
            phase = Phase.Result;
            timer = 2.6f;
            resultBig = big;
            resultSmall = small;
            resultColor = c;
            resultNext = next;
        }

        void Over(string big, string small, Color c)
        {
            phase = Phase.Over;
            timer = 0f;
            resultBig = big;
            resultSmall = small;
            resultColor = c;
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (!Active)
            {
                mainControls.SkateLocked = false;
                return;
            }
            float dt = Time.deltaTime;
            Player p = players[turn];
            bool attempt = phase == Phase.Attempt;

            // the controls go to whoever is skating
            mainControls.SkateLocked = !(attempt && p.Main);
            for (int i = 0; i < 2; i++)
            {
                Player q = players[i];
                if (q == null || q.Main || q.Controls == null) continue;
                if (attempt && i == turn)
                    q.Controls.Current = q.Brain != null ? q.Brain.Tick() : SkateControls.SkatingOnly(mainControls.Raw);
                else q.Controls.Current = SkateControls.Idle;
            }

            switch (phase)
            {
                case Phase.Handoff:
                    timer += Time.unscaledDeltaTime;
                    if (timer > 0.6f && (mainControls.Raw.AnyPress || mainControls.Raw.PushPressed || mainControls.Raw.FlickReleased)) Ready();
                    break;
                case Phase.Ready:
                    timer -= dt;
                    if (timer <= 0f) StartAttempt();
                    break;
                case Phase.Attempt:
                    clock -= dt;
                    if (Mode == ChallengeMode.ScoreAttack)
                    {
                        // when time's up, a combo still going gets to finish (or not)
                        if (clock <= 0f && (!p.Score.HasCombo || clock < -6f) && p.Skater.State != SkaterState.Bail) EndAttackRun();
                    }
                    else if (clock <= 0f && !p.Score.HasCombo && p.Skater.State == SkaterState.Ground)
                        Resolve(false, "", 0, "Out of time");
                    else if (p.Brain != null && !p.Brain.Busy && clock < (Mode == ChallengeMode.OneUp ? OneUpTime : SkateTime) - 10f
                             && !p.Score.HasCombo && p.Skater.State == SkaterState.Ground)
                        Resolve(false, "", 0, "Didn't get it");
                    break;
                case Phase.Result:
                    timer -= dt;
                    if (timer <= 0f) BeginTurn(resultNext);
                    break;
                case Phase.Over:
                    timer += Time.unscaledDeltaTime;
                    if (timer > 2f && (mainControls.Raw.AnyPress || mainControls.Raw.PushPressed)) Quit();
                    break;
            }
        }

        /// <summary>The reset button: back to the start if nothing has happened yet on this go (score attack: to the spot).</summary>
        public void OnReset()
        {
            if (!Active) return;
            Player p = players[turn];
            if (phase != Phase.Attempt || !p.Human) return;
            if (Mode == ChallengeMode.ScoreAttack || (!p.Score.HasCombo && p.Skater.State == SkaterState.Ground && recording.Moves.Count == 0))
            {
                p.Skater.Respawn(venue.Position, venue.Yaw);
                cam.Snap();
            }
        }

        // ------------------------------------------------------------------ drawing

        GUIStyle head, nameStyle, info, big, small, letters;
        int styledFor = -1;

        void EnsureStyles()
        {
            if (styledFor == Screen.height && head != null) return;
            styledFor = Screen.height;
            float u = Ui.Unit;
            head = Ui.Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            nameStyle = Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleLeft, FontStyle.Bold);
            letters = Ui.Style(Mathf.RoundToInt(u * 0.75f), TextAnchor.MiddleCenter, FontStyle.Bold);
            info = Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleCenter, FontStyle.Bold);
            big = Ui.Style(Mathf.RoundToInt(u * 1.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            small = Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleCenter, FontStyle.Bold);
            small.wordWrap = true;
        }

        void OnGUI()
        {
            if (!Active || hud == null || hud.MenuVisible || hud.HelpVisible) return;
            GUI.depth = -2;
            EnsureStyles();
            float u = Ui.Unit;
            Rect safe = Ui.SafeRect();
            float w = u * 11f;
            var panel = new Rect(safe.center.x - w * 0.5f, safe.y + u * 0.3f, w, Mode == ChallengeMode.ScoreAttack ? u * 2.6f : u * 3.3f);
            Ui.Pill(panel, new Color(0.04f, 0.05f, 0.07f, 0.55f));
            Ui.Text(new Rect(panel.x, panel.y + u * 0.08f, panel.width, u * 0.6f), ModeNames[(int)Mode], head, Ui.Accent);

            if (Mode == ChallengeMode.ScoreAttack) DrawAttack(panel, u);
            else
            {
                for (int i = 0; i < 2; i++) DrawRow(players[i], i == turn, new Rect(panel.x + u * 0.35f, panel.y + u * (0.72f + i * 0.85f), panel.width - u * 0.7f, u * 0.8f), u);
                Fit(new Rect(panel.x + u * 0.2f, panel.yMax - u * 0.82f, panel.width - u * 0.4f, u * 0.7f), Instruction(), info, Color.white);
            }

            if (phase == Phase.Result || phase == Phase.Over)
            {
                float y = safe.y + safe.height * 0.3f;
                Fit(new Rect(safe.x + u, y, safe.width - u * 2f, u * 1.8f), resultBig.ToUpperInvariant(), big, resultColor);
                Ui.Text(new Rect(safe.x + u * 2f, y + u * 1.7f, safe.width - u * 4f, u * 1.4f), resultSmall.ToUpperInvariant(), small, Color.white);
                if (phase == Phase.Over && timer > 2f)
                    Ui.Text(new Rect(safe.x, y + u * 3.2f, safe.width, u), "TAP TO GO BACK TO SKATING", small, new Color(1f, 1f, 1f, 0.7f));
            }
            else if (phase == Phase.Handoff)
            {
                Ui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, 0.8f));
                Ui.Text(new Rect(safe.x, safe.y + safe.height * 0.35f, safe.width, u * 1.8f), (players[turn].Name + "'s go").ToUpperInvariant(), big, Ui.Accent);
                Ui.Text(new Rect(safe.x, safe.y + safe.height * 0.35f + u * 1.9f, safe.width, u), "PASS THE PHONE · TAP TO START", small, Color.white);
            }
            else if (phase == Phase.Ready)
            {
                string go = players[turn].Brain != null ? players[turn].Name + "'s go" : players[turn].Main && !TwoPlayers ? "Your go" : players[turn].Name + "'s go";
                Ui.Text(new Rect(safe.x, safe.y + safe.height * 0.32f, safe.width, u * 1.8f), go.ToUpperInvariant(), big, Color.white);
            }
        }

        // text squeezed smaller if it's too long for the panel
        static void Fit(Rect r, string text, GUIStyle style, Color c)
        {
            float need = style.CalcSize(new GUIContent(text)).x * Ui.Condense;
            Ui.Text(r, text, style, c, Mathf.Min(1f, r.width / Mathf.Max(1f, need)));
        }

        void DrawRow(Player p, bool on, Rect r, float u)
        {
            if (on) Ui.Fill(new Rect(r.x - u * 0.2f, r.y + r.height * 0.2f, u * 0.1f, r.height * 0.6f), Ui.Accent);
            Ui.Text(new Rect(r.x, r.y, r.width * 0.45f, r.height), p.Name.ToUpperInvariant(), nameStyle, on ? Color.white : new Color(1f, 1f, 1f, 0.7f));
            string word = Word;
            float lw = u * 0.78f, x0 = r.xMax - lw * word.Length;
            for (int i = 0; i < word.Length; i++)
            {
                bool got = i < p.Letters;
                var lr = new Rect(x0 + lw * i, r.y, lw, r.height);
                if (got) Ui.Pill(new Rect(lr.x + u * 0.06f, lr.y + u * 0.06f, lr.width - u * 0.12f, lr.height - u * 0.12f), new Color(Ui.BailRed.r, Ui.BailRed.g, Ui.BailRed.b, 0.85f));
                Ui.Text(lr, word.Substring(i, 1), letters, got ? Color.white : new Color(1f, 1f, 1f, 0.25f));
            }
        }

        string Instruction()
        {
            // while a result shows, the line already says what the next go is
            Player p = players[phase == Phase.Result ? resultNext : turn];
            bool you = p.Main && !TwoPlayers;
            string time = phase == Phase.Attempt ? "  ·  " + Mathf.Max(0, Mathf.CeilToInt(clock)) : "";
            if (Mode == ChallengeMode.OneUp)
            {
                string what = bar > 0 ? "BEAT " + bar.ToString("N0") : "SET A COMBO";
                return (you ? what : p.Name.ToUpperInvariant() + ": " + what) + time;
            }
            if (matching) return (you ? "MATCH " : p.Name.ToUpperInvariant() + " MATCHES ") + setText.ToUpperInvariant() + time;
            return (you ? "SET A TRICK" : p.Name.ToUpperInvariant() + " SETS A TRICK") + time;
        }

        void DrawAttack(Rect panel, float u)
        {
            Player p = players[turn];
            long now = p.Score.Total - attackStart + (p.Score.HasCombo ? 0 : 0);
            if (phase != Phase.Attempt) now = phase == Phase.Ready || phase == Phase.Handoff ? 0 : p.RunScore;
            int secs = Mathf.Max(0, Mathf.CeilToInt(phase == Phase.Attempt ? clock : AttackTime));
            string t = (secs / 60) + ":" + (secs % 60).ToString("00");
            Ui.Text(new Rect(panel.x, panel.y + u * 0.62f, panel.width, u * 1.0f), t, big, clock < 10f && phase == Phase.Attempt ? Ui.BailRed : Color.white, 0.7f);
            string vs = !TwoPlayers
                ? "YOU " + now.ToString("N0") + "   ·   " + players[1].Name.ToUpperInvariant() + " " + rivalTarget.ToString("N0")
                : "P1 " + (turn == 0 ? now : players[0].RunScore).ToString("N0") + "   ·   P2 " + (turn == 1 ? now : players[1].RunScore).ToString("N0");
            Fit(new Rect(panel.x + u * 0.2f, panel.yMax - u * 0.85f, panel.width - u * 0.4f, u * 0.7f), vs, info, Color.white);
        }
    }
}
