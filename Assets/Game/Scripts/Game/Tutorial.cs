using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Learn to skate (Menu → Learn to skate): a lesson for each of the basics, from pushing to a 50-50 grind. Each
    /// lesson is first shown, then done. A coach (one of the real people, riding your stance) skates it in slow
    /// motion while a ghost thumb draws the move on your own controls: on the trick board where your thumb goes, on
    /// the stick, or on the left side for pushing and steering into a spin (a tilting phone with tilt steering). Then
    /// it's your go, with the ghost looping faintly, until you land it and roll away (the combo banks): then the next
    /// lesson. Watch it again or skip it from the buttons top left; RESET puts you back on the start line.
    /// Played on the challenges' flat stretch of Main Street (<see cref="City.Battle"/>): the coach and you take turns
    /// on the line, the one waiting stands to the side. The grab lesson puts a big kicker on the line and the grind
    /// lesson a long rail beside it, for as long as the lesson lasts (park editor pieces). Lessons done are saved
    /// (PlayerPrefs "lessons", one bit each). Runs after Challenges (which unlocks the player's controls when it's not
    /// playing) and before the skaters, so it can lock the player and hand the coach its frame.
    /// </summary>
    [DefaultExecutionOrder(-44)]
    public class Tutorial : MonoBehaviour
    {
        enum Check { Speed, Trick, Shove, Manual, Grab, Spin, Grind, Balance }
        enum Prop { None, Kicker, Rail }
        enum Phase { Intro, Show, Try, Passed, Done }
        // what the ghost does on the left side of the screen: pushes, or holds a steer through a spin
        enum Left { None, Push, Steer, Lean }   // Lean: the thumb up / down, balancing a manual

        class Lesson
        {
            public string Title;
            public bool Translate;      // trick names stay English; "PUSH" and "GRAB" are words
            public string Goal;
            // How to do it: on the trick board (Tilt instead with tilt steering, if it says something else), on the
            // stick, and on a PC.
            public string Board, Tilt, Stick, Pc;
            // left-handed (the steering thumb on the right), where Board / Stick (Tilt) name the left thumb or side
            public string Lefty, LeftyTilt;
            public Check Check;
            public TrickId Trick;
            public Prop Prop;
            public Left Left;
            // the moves the ghost thumb draws, one after another: on the trick board, and on the stick (or a mouse)
            public TrickList.Gesture[] OnBoard, OnStick;
        }

        // ------------------------------------------------------------------ the lessons

        // Stick angles: 0 = up (the nose), clockwise, like FlickStick's zones.
        const float Up = 0f, UpRight = 45f, Right = 90f, Down = 180f, UpLeft = 315f;

        static TrickList.Gesture G() => new TrickList.Gesture();

        // On the board a move starts where the thumb comes down (the tail); on the stick the thumb comes down in the
        // middle and pulls back first.
        static TrickList.Gesture BoardSwipe(float to) => G().From(Down).Line(to);
        static TrickList.Gesture StickFlick(float to) => G().FromCenter().Line(Down).Line(to);

        // the stick pushed out from the middle and held there
        static TrickList.Gesture StickHold(float a, float r = 0.85f)
        {
            TrickList.Gesture g = G().FromCenter().Line(a, r);
            g.Hold = g.Strokes[0][g.Strokes[0].Count - 1];
            return g;
        }

        static Lesson[] lessons;
        static Lesson[] Lessons => lessons ??= Build();

        static Lesson[] Build() => new[]
        {
            new Lesson
            {
                Title = "PUSH", Translate = true, Goal = "Get up to 15 km/h", Check = Check.Speed, Left = Left.Push,
                Tilt = "Tap the left side of the screen to push, or hold it up to keep pushing. Tilt the phone like a steering wheel to turn.",
                Board = "Drag your left thumb up to push (a quick tap pushes too), and left or right to steer.",
                Stick = "Drag your left thumb up to push (a quick tap pushes too), and left or right to steer.",
                LeftyTilt = "Tap the right side of the screen to push, or hold it up to keep pushing. Tilt the phone like a steering wheel to turn.",
                Lefty = "Drag your right thumb up to push (a quick tap pushes too), and left or right to steer.",
                Pc = "W pushes (hold it to keep pushing). A and D steer, S brakes.",
                OnBoard = new TrickList.Gesture[0], OnStick = new TrickList.Gesture[0],
            },
            new Lesson
            {
                Title = "OLLIE", Goal = "Land an ollie", Check = Check.Trick, Trick = TrickId.Ollie,
                Board = "Put your thumb on the tail, then swipe straight up the board. A snappy swipe pops higher.",
                Stick = "Put your thumb down, pull the stick back, then flick it straight up.",
                Pc = "Space. Or hold the left mouse button: pull back, then flick up.",
                OnBoard = new[] { BoardSwipe(Up) }, OnStick = new[] { StickFlick(Up) },
            },
            new Lesson
            {
                Title = "KICKFLIP", Goal = "Land a kickflip", Check = Check.Trick, Trick = TrickId.Kickflip,
                Board = "Thumb on the tail, then swipe up and out past the board's right edge.",
                Stick = "Pull the stick back, then flick it up and to the right.",
                Pc = "J. Or with the mouse: pull back, then flick up and to the right.",
                OnBoard = new[] { BoardSwipe(UpRight) }, OnStick = new[] { StickFlick(UpRight) },
            },
            new Lesson
            {
                Title = "HEELFLIP", Goal = "Land a heelflip", Check = Check.Trick, Trick = TrickId.Heelflip,
                Board = "Thumb on the tail, then swipe up and out past the board's left edge.",
                Stick = "Pull the stick back, then flick it up and to the left.",
                Pc = "L. Or with the mouse: pull back, then flick up and to the left.",
                OnBoard = new[] { BoardSwipe(UpLeft) }, OnStick = new[] { StickFlick(UpLeft) },
            },
            new Lesson
            {
                Title = "POP SHOVE-IT", Goal = "Land a pop shove-it", Check = Check.Shove, Trick = TrickId.BSShove,
                Board = "Thumb on the tail, then swipe round the right edge (round the left edge spins it the other way).",
                Stick = "Pull the stick back, then swing it round to the right (to the left spins it the other way).",
                Pc = "K (I spins it the other way). Or with the mouse: pull back, then round to the right.",
                OnBoard = new[] { G().From(Down).Arc(Down, Right) }, OnStick = new[] { G().FromCenter().Line(Down).Arc(Down, Right) },
            },
            new Lesson
            {
                Title = "MANUAL", Goal = "Manual for 2 seconds", Check = Check.Manual,
                Board = "While rolling, tap the tail, then press and hold it: you balance on the back wheels.",
                Stick = "While rolling, hold the stick halfway back: you balance on the back wheels.",
                Pc = "While rolling, hold Z.",
                OnBoard = new[] { TrickList.Gesture.TapThenHold(Down) }, OnStick = new[] { StickHold(Down, 0.42f) },
            },
            new Lesson
            {
                Title = "GRAB", Translate = true, Goal = "Grab off the kicker", Check = Check.Grab, Prop = Prop.Kicker,
                Board = "Push hard at the kicker. In the air, hold the board's right edge: an Indy.",
                Stick = "Push hard at the kicker. In the air, hold the stick to the right: an Indy.",
                Pc = "Push hard at the kicker (hold W). In the air, hold E: an Indy.",
                OnBoard = new[] { TrickList.Gesture.HoldAt(Right) }, OnStick = new[] { StickHold(Right, 0.8f) },
            },
            new Lesson
            {
                Title = "180", Goal = "Land a 180", Check = Check.Spin, Trick = TrickId.Ollie, Left = Left.Steer,
                Tilt = "Tilt the phone hard to one side as you ollie, and keep it tilted until you're round.",
                Board = "Hold your left thumb hard to one side as you ollie, and keep holding until you're round.",
                Stick = "Hold your left thumb hard to one side as you ollie, and keep holding until you're round.",
                Lefty = "Hold your right thumb hard to one side as you ollie, and keep holding until you're round.",
                Pc = "Hold A (or D) and press Space. Keep holding until you're round.",
                OnBoard = new[] { BoardSwipe(Up) }, OnStick = new[] { StickFlick(Up) },
            },
            new Lesson
            {
                Title = "50-50 GRIND", Goal = "Grind the rail", Check = Check.Grind, Prop = Prop.Rail,
                Board = "Roll along beside the rail. Ollie, then press and hold the middle of the board in the air: a 50-50.",
                Stick = "Roll along beside the rail. Ollie, then push the stick toward the rail (right) and hold it: a 50-50.",
                Pc = "Roll along beside the rail. Space to ollie, then hold the right arrow: a 50-50.",
                OnBoard = new[] { BoardSwipe(Up), TrickList.Gesture.HoldAt(0f, 0f) },
                OnStick = new[] { StickFlick(Up), StickHold(Right) },
            },
            new Lesson
            {
                Title = "BALANCE", Translate = true, Goal = "Manual for 5 seconds", Check = Check.Balance, Left = Left.Lean,
                Board = "Hold a manual and keep the bubble in the middle of the level beside you: push your left thumb up when it sinks, down when it rises.",
                Stick = "Hold the stick halfway back for a manual, and keep the bubble in the middle of the level beside you: push your left thumb up when it sinks, down when it rises.",
                Lefty = "Hold a manual and keep the bubble in the middle of the level beside you: push your right thumb up when it sinks, down when it rises.",
                Pc = "Hold Z for a manual, and keep the bubble in the middle of the level beside you: W when it sinks, S when it rises.",
                OnBoard = new[] { TrickList.Gesture.TapThenHold(Down) }, OnStick = new[] { StickHold(Down, 0.42f) },
            },
        };

        public static int Count => Lessons.Length;

        public static string TitleOf(int i) => Lessons[i].Translate ? Loc.T(Lessons[i].Title) : Lessons[i].Title;

        /// <summary>Every text a lesson shows (for LocTests: they're shown through variables).</summary>
        public static IEnumerable<string> Texts()
        {
            foreach (Lesson l in Lessons)
            {
                if (l.Translate) yield return l.Title;
                foreach (string s in new[] { l.Goal, l.Board, l.Tilt, l.Stick, l.Lefty, l.LeftyTilt, l.Pc })
                    if (s != null) yield return s;
            }
        }

        /// <summary>The lessons done, a bit each (saved).</summary>
        static int DoneMask
        {
            get => PlayerPrefs.GetInt("lessons", 0);
            set
            {
                PlayerPrefs.SetInt("lessons", value);
                PlayerPrefs.Save();
            }
        }

        public static bool IsDone(int i) => (DoneMask & (1 << i)) != 0;

        public static int DoneCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Count; i++) if (IsDone(i)) n++;
                return n;
            }
        }

        /// <summary>The first lesson not done yet (the first one when they all are).</summary>
        public static int FirstToDo
        {
            get
            {
                for (int i = 0; i < Count; i++) if (!IsDone(i)) return i;
                return 0;
            }
        }

        // ------------------------------------------------------------------ the session

        public bool Active { get; private set; }

        /// <summary>Slow motion while the coach shows a move (Game eases the time scale toward it); 1 otherwise.</summary>
        public float TimeScale { get; private set; } = 1f;

        Game game;
        Skater player;
        ScoreKeeper playerScore;
        SkateControls playerControls;
        Hud hud;
        SkateCamera cam;
        SkaterLook look;
        float defaultReach;

        Skater coach;
        ScoreKeeper coachScore;
        SkateControls coachControls;
        Skater watched;

        int index;
        Lesson L => Lessons[index];
        Phase phase;
        float timer;
        City.Spot venue;
        IEnumerator<ControlFrame> demo;
        bool coachFell;

        GameObject props;
        Prop propBuilt;
        // where the props go, metres along the line from the start: the kicker's middle, the rail's near end (it's
        // 8 m long, a little to the right of the line so you roll along beside it)
        const float KickerAt = 20f, RailStart = 14f, RailLength = 8f, RailSide = 0.4f;

        // the ghost thumb: in the demo the coach's script starts each move and says how long a hold lasts; trying, it
        // goes round and round on its own clock
        int ghostStep;
        float ghostT, ghostHold, ghostLoop, leftT, ghostSteer, shownSteer;
        float shownLean;   // the balance lesson: how far the ghost thumb leans (up +), the coach's or the one you need
        bool ghostOn, leftOn;
        const float ShowSpeed = 3f, TrySpeed = 3.6f;   // stick units a second the thumb moves at

        // trying: what happened since the last combo was banked or lost
        readonly List<AirRecord> airs = new List<AirRecord>();
        float manualBest;
        string grindName;
        float returnIn;

        bool Trying => Active && phase == Phase.Try;

        public void Init(Game g, Skater s, ScoreKeeper sc, SkateControls c, Hud h, SkateCamera sk, SkaterLook l)
        {
            game = g;
            player = s;
            playerScore = sc;
            playerControls = c;
            hud = h;
            cam = sk;
            look = l;
            defaultReach = s.grindReach;
            s.AirLanded += r => { if (Trying) airs.Add(r); };
            s.ManualEnded += (sec, a, b) => { if (Trying) manualBest = Mathf.Max(manualBest, sec); };
            s.GrindEnded += (rail, name, dist) => { if (Trying && dist > 0.8f) grindName = name; };
            sc.Banked += (v, text) => { if (Trying) Judge(text); };
            sc.Lost += text => { if (Trying) Missed(true, ""); };
        }

        /// <summary>Starts the lessons at this one (from the menu).</summary>
        public void Begin(int lesson)
        {
            Stop();
            Active = true;
            hud.Lessons = true;
            venue = game.CurrentCity.Battle;
            MakeCoach();
            StartLesson(Mathf.Clamp(lesson, 0, Count - 1));
        }

        public void Stop()
        {
            if (!Active && coach == null && props == null) return;
            Active = false;
            demo = null;
            TimeScale = 1f;
            if (coach != null)
            {
                coach.Respawn(coach.transform.position, 0f);   // clears away a ragdoll
                Destroy(coach.gameObject);
                coach = null;
                coachScore = null;
            }
            ClearProp();
            player.grindReach = defaultReach;
            playerControls.SkateLocked = false;
            hud.Lessons = false;
            hud.LessonButtons = 0;
            Watch(player, playerScore);
        }

        /// <summary>Leaves the lessons and goes back to skating at the spot.</summary>
        public void Quit()
        {
            Stop();
            game.RespawnAtSpot();
        }

        /// <summary>The reset button: back on the start line, while it's your go.</summary>
        public void OnReset()
        {
            if (Active && phase == Phase.Try) PlayerBack();
        }

        void MakeCoach()
        {
            SkaterLook l = look.Clone();
            int person = look.Person > 0 ? look.Person : 0;
            l.Person = 1 + (person % HumanBody.People.Length);   // someone other than you, riding your stance
            coachScore = new ScoreKeeper();
            coach = new GameObject("Coach").AddComponent<Skater>();
            coachControls = coach.gameObject.AddComponent<SkateControls>();
            coachControls.External = true;
            coachControls.Current = SkateControls.Idle;
            coach.Npc = true;
            coach.balanceOn = false;   // the coach shows the move, it doesn't wobble (but in the balance lesson's demo)
            coach.Init(game, coachControls, coachScore, l);
            coach.SoundIn3D();
            Physics.IgnoreCollision(coach.GetComponent<CapsuleCollider>(), player.GetComponent<CapsuleCollider>());
            ScoreKeeper mine = coachScore;
            mine.Banked += (v, t) => { if (watched == coach && coach != null) hud.ComboEnded(v, t, true); };
            mine.Lost += t => { if (watched == coach && coach != null) hud.ComboEnded(0, t, false); };
        }

        void Watch(Skater s, ScoreKeeper sc)
        {
            watched = s;
            cam.target = s;
            cam.Snap();
            hud.Watch(s, sc);
        }

        // ------------------------------------------------------------------ the line, and what's on it

        Quaternion Facing => Quaternion.Euler(0f, venue.Yaw, 0f);
        Vector3 Forward => Facing * Vector3.forward;
        Vector3 StartAt => venue.Position;
        Vector3 Aside => venue.Position + Facing * new Vector3(3f, 0f, -1.5f);

        float Along(Skater s) => Vector3.Dot(s.transform.position - StartAt, Forward);

        // where the kicker or the rail ends, along the line
        float PropEnd => L.Prop == Prop.Kicker ? KickerAt + 1.3f : L.Prop == Prop.Rail ? RailStart + RailLength : 0f;

        void BuildProp(Prop p)
        {
            if (p == propBuilt && (props != null || p == Prop.None)) return;
            ClearProp();
            propBuilt = p;
            if (p == Prop.None) return;
            Vector3 at = p == Prop.Kicker
                ? StartAt + Forward * KickerAt
                : StartAt + Forward * (RailStart + RailLength * 0.5f) + Facing * Vector3.right * RailSide;
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                at.y = hit.point.y;
            props = new GameObject("Lesson " + p);
            props.transform.SetPositionAndRotation(at, Facing);
            ParkKit.Build(props.transform, p == Prop.Kicker ? PieceKind.BigKicker : PieceKind.LongRail).SyncRails();
        }

        void ClearProp()
        {
            propBuilt = Prop.None;
            if (props == null) return;
            props.SetActive(false);   // its grind line goes now, the rest at the end of the frame
            Destroy(props);
            props = null;
        }

        // the coach on the start line, you to the side watching
        void PlaceForDemo()
        {
            coach.Respawn(StartAt, venue.Yaw);
            player.Respawn(Aside, venue.Yaw);
            Watch(coach, coachScore);
        }

        // your go: you on the line, the coach to the side
        void PlaceForTry()
        {
            coach.Respawn(Aside, venue.Yaw);
            player.Respawn(StartAt, venue.Yaw);
            Watch(player, playerScore);
        }

        void PlayerBack()
        {
            player.Respawn(StartAt, venue.Yaw);
            cam.Snap();
            ClearAttempt();
            returnIn = 0f;
        }

        // ------------------------------------------------------------------ the steps of a lesson

        void StartLesson(int i)
        {
            index = i;
            BuildProp(L.Prop);
            // the lesson's rail is a little to the side, so the board catches it from a little further away
            player.grindReach = L.Prop == Prop.Rail ? defaultReach + 0.3f : defaultReach;
            StartIntro(1.6f);
        }

        // the lesson's name over the coach on the line, then the demo
        void StartIntro(float seconds)
        {
            phase = Phase.Intro;
            timer = seconds;
            demo = null;
            TimeScale = 1f;
            ghostOn = leftOn = false;
            hud.LessonButtons = 0;
            PlaceForDemo();
        }

        void StartShow()
        {
            phase = Phase.Show;
            coachFell = false;
            ghostOn = leftOn = false;
            ghostSteer = shownSteer = shownLean = 0f;
            if (coach != null) coach.balanceOn = false;   // (the balance demo turns it on for its manual)
            demo = Demo().GetEnumerator();
            hud.LessonButtons = 1;
        }

        void StartTry()
        {
            phase = Phase.Try;
            demo = null;
            TimeScale = 1f;
            ghostOn = leftOn = false;
            ghostLoop = 0f;
            shownLean = 0f;
            if (coach != null) coach.balanceOn = false;
            returnIn = 0f;
            PlaceForTry();
            ClearAttempt();
            hud.LessonButtons = 2;
        }

        void Pass()
        {
            phase = Phase.Passed;
            timer = 2.6f;
            DoneMask |= 1 << index;
            Career.Changed();
            hud.LessonButtons = 0;
        }

        void Next()
        {
            if (index + 1 < Count) StartLesson(index + 1);
            else Finish();
        }

        void Finish()
        {
            phase = Phase.Done;
            timer = 0f;
            demo = null;
            TimeScale = 1f;
            hud.LessonButtons = 0;
            ClearProp();
            player.grindReach = defaultReach;
        }

        void ClearAttempt()
        {
            airs.Clear();
            manualBest = 0f;
            grindName = null;
        }

        // A combo was banked on your go: was the lesson's move in it?
        void Judge(string text)
        {
            Lesson l = L;
            if (l.Check == Check.Speed) return;   // pushing: only the speed counts
            bool ok = false;
            foreach (AirRecord r in airs)
            {
                switch (l.Check)
                {
                    case Check.Trick: ok |= r.HasTrick && r.Trick == l.Trick && !r.Nollie; break;
                    case Check.Shove: ok |= r.HasTrick && (r.Trick == TrickId.BSShove || r.Trick == TrickId.FSShove) && !r.Nollie; break;
                    case Check.Grab: ok |= r.Grab != 0; break;
                    case Check.Spin: ok |= r.SpinDeg >= 180; break;
                }
            }
            string why = string.IsNullOrEmpty(text) ? "" : Loc.F("That was {0}", text);
            switch (l.Check)
            {
                case Check.Manual:
                    ok = manualBest >= 1.9f;
                    if (!ok) why = Loc.T("Hold it for 2 seconds");
                    break;
                case Check.Balance:
                    ok = manualBest >= 4.9f;
                    if (!ok) why = Loc.T("Hold it for 5 seconds");
                    break;
                case Check.Grind:
                    ok = grindName != null;
                    if (!ok) why = Loc.T("No grind that time");
                    break;
                case Check.Grab:
                    if (!ok) why = Loc.T("No grab that time");
                    break;
                case Check.Spin:
                    if (!ok && airs.Count > 0) why = Loc.T("Not all the way round");
                    break;
            }
            ClearAttempt();
            if (ok) Pass();
            else Missed(false, why);
        }

        // Not it (the game already says when it's a bail): a moment, then back to the line if it's a way off.
        void Missed(bool bail, string why)
        {
            ClearAttempt();
            if (!bail) hud.Flash(Loc.T("NOT QUITE"), why, Ui.BailRed);
            returnIn = bail ? 3.5f : 1.6f;
        }

        bool FarFromStart(float m) => (player.transform.position - StartAt).sqrMagnitude > m * m;

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (!Active) return;
            // the player skates on their own go (and rolls on after landing it); otherwise they watch
            playerControls.SkateLocked = phase != Phase.Try && phase != Phase.Passed;
            if (hud.MenuVisible || hud.HelpVisible)
            {
                coachControls.Current = SkateControls.Idle;
                return;
            }
            float udt = Time.unscaledDeltaTime;
            ControlFrame raw = playerControls.Raw;
            switch (phase)
            {
                case Phase.Intro:
                    coachControls.Current = SkateControls.Idle;
                    timer -= udt;
                    if (timer <= 0f) StartShow();
                    break;

                case Phase.Show:
                    if (raw.LessonA)
                    {
                        StartTry();
                        break;
                    }
                    ghostT += udt;
                    leftT += udt;
                    shownSteer = Mathf.MoveTowards(shownSteer, ghostSteer, udt * 5f);
                    // the coach fell: once they're up again, from the top
                    if (coach.State == SkaterState.Bail)
                    {
                        coachFell = true;
                        TimeScale = 1f;
                        coachControls.Current = SkateControls.Idle;
                        break;
                    }
                    if (coachFell)
                    {
                        StartIntro(0.6f);
                        break;
                    }
                    if (demo != null && demo.MoveNext()) coachControls.Current = demo.Current;
                    else StartTry();
                    break;

                case Phase.Try:
                    coachControls.Current = SkateControls.Idle;
                    if (raw.LessonA)
                    {
                        StartIntro(0.8f);
                        break;
                    }
                    if (raw.LessonB)
                    {
                        Next();
                        break;
                    }
                    ghostLoop += udt;
                    if (L.Check == Check.Speed && player.Speed >= 15f / 3.6f)
                    {
                        Pass();
                        break;
                    }
                    if (returnIn > 0f)
                    {
                        returnIn -= udt;
                        if (returnIn <= 0f)
                        {
                            if (player.State == SkaterState.Bail) returnIn = 0.25f;
                            else if (L.Prop != Prop.None || FarFromStart(12f)) PlayerBack();
                        }
                    }
                    else if (player.State == SkaterState.Ground && !playerScore.HasCombo &&
                             ((L.Prop != Prop.None && Along(player) > PropEnd + 6f) || FarFromStart(70f)))
                        returnIn = 0.8f;   // went past the kicker or the rail without trying it, or wandered off
                    break;

                case Phase.Passed:
                    coachControls.Current = SkateControls.Idle;
                    timer -= udt;
                    if (timer <= 0f) Next();
                    break;

                case Phase.Done:
                    coachControls.Current = SkateControls.Idle;
                    timer += udt;
                    if (timer > 1.5f && (raw.AnyPress || raw.PushPressed)) Quit();
                    break;
            }
        }

        // ------------------------------------------------------------------ the coach's demos

        // The coach's controls, frame by frame, the way a player would give them: push up to speed, then the move in
        // slow motion with the ghost thumb drawing it (the pop comes as the thumb finishes), then roll away.

        static ControlFrame F() => SkateControls.Idle;

        TrickList.Gesture[] Moves => playerControls.BoardMode ? L.OnBoard : L.OnStick;

        void StartGhost(int step, float hold)
        {
            ghostStep = step;
            ghostT = 0f;
            ghostHold = hold;
            ghostOn = true;
        }

        IEnumerable<ControlFrame> Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return F();
        }

        // pushing up to a speed, while rolling and not past `until` metres along the line
        IEnumerable<ControlFrame> PushTo(float speed, float until)
        {
            for (float t = 0f; t < 8f && coach.Speed < speed && coach.State == SkaterState.Ground && Along(coach) < until; t += Time.deltaTime)
            {
                ControlFrame p = F();
                p.PushHeld = true;
                p.Steer.y = 1f;
                yield return p;
            }
        }

        IEnumerable<ControlFrame> Demo()
        {
            foreach (ControlFrame f in Wait(0.5f)) yield return f;
            switch (L.Check)
            {
                case Check.Speed:
                    // a push at a time, the ghost showing each one
                    for (int i = 0; i < 7 && coach.Speed < 5.3f; i++)
                    {
                        leftT = 0f;
                        leftOn = true;
                        ControlFrame p = F();
                        p.PushPressed = true;
                        yield return p;
                        foreach (ControlFrame f in Wait(0.8f)) yield return f;
                    }
                    leftOn = false;
                    foreach (ControlFrame f in Wait(1.2f)) yield return f;
                    break;

                case Check.Manual:
                {
                    foreach (ControlFrame f in PushTo(4.8f, 99f)) yield return f;
                    foreach (ControlFrame f in Wait(0.4f)) yield return f;
                    TimeScale = 0.4f;
                    StartGhost(0, 99f);
                    float down = MoveEnd(Moves[0], ShowSpeed);
                    while (ghostT < down) yield return F();
                    TimeScale = 1f;
                    for (float t = 0f; t < 2.4f && coach.State == SkaterState.Ground; t += Time.deltaTime)
                    {
                        ControlFrame m = F();
                        m.ManualKey = 1;
                        yield return m;
                    }
                    ghostHold = Mathf.Max(0f, ghostT - down);   // the thumb lifts
                    foreach (ControlFrame f in Wait(1.6f)) yield return f;
                    break;
                }

                case Check.Balance:
                {
                    // a long manual, the coach balancing it for real (the level beside them) and the ghost thumb
                    // showing the lean
                    foreach (ControlFrame f in PushTo(4.8f, 99f)) yield return f;
                    foreach (ControlFrame f in Wait(0.4f)) yield return f;
                    coach.balanceOn = true;
                    TimeScale = 0.4f;
                    StartGhost(0, 99f);
                    float down = MoveEnd(Moves[0], ShowSpeed);
                    while (ghostT < down) yield return F();
                    TimeScale = 1f;
                    for (float t = 0f; t < 5.6f && coach.State == SkaterState.Ground; t += Time.deltaTime)
                    {
                        ControlFrame m = F();
                        m.ManualKey = 1;
                        if (coach.BalanceKind == 1)
                        {
                            float lean = Mathf.Clamp(-(1.6f * coach.Balance + 0.9f * coach.BalanceDrift), -1f, 1f);
                            m.Steer.y = lean;
                            shownLean = lean;
                        }
                        yield return m;
                    }
                    shownLean = 0f;
                    coach.balanceOn = false;
                    ghostHold = Mathf.Max(0f, ghostT - down);   // the thumb lifts
                    foreach (ControlFrame f in Wait(1.6f)) yield return f;
                    break;
                }

                case Check.Grab:
                {
                    foreach (ControlFrame f in PushTo(6f, KickerAt - 5f)) yield return f;
                    while (coach.State == SkaterState.Ground && Along(coach) < KickerAt + 3f) yield return F();
                    TimeScale = 0.35f;
                    StartGhost(0, 99f);
                    float down = MoveEnd(Moves[0], ShowSpeed);
                    bool grabbed = false;
                    while (coach.State == SkaterState.Air)
                    {
                        ControlFrame a = F();
                        if (coach.AirTime > 0.1f && coach.Velocity.y > -3.2f)
                        {
                            a.GrabKey = GrabBook.Indy;
                            grabbed = true;
                        }
                        else if (grabbed && ghostHold > 90f) ghostHold = Mathf.Max(0f, ghostT - down);
                        yield return a;
                    }
                    if (ghostHold > 90f) ghostHold = Mathf.Max(0f, ghostT - down);
                    TimeScale = 1f;
                    foreach (ControlFrame f in Wait(1.8f)) yield return f;
                    break;
                }

                case Check.Grind:
                {
                    foreach (ControlFrame f in PushTo(5f, RailStart - 5f)) yield return f;
                    while (coach.State == SkaterState.Ground && Along(coach) < RailStart - 1.6f) yield return F();
                    foreach (ControlFrame f in Pop(TrickId.Ollie, 0f, true)) yield return f;
                    TimeScale = 0.6f;
                    while (coach.State == SkaterState.Grind)
                    {
                        ControlFrame g = F();
                        g.BoardPress = true;
                        yield return g;
                    }
                    ghostHold = Mathf.Max(0f, ghostT - MoveEnd(Moves[Moves.Length - 1], ShowSpeed));
                    TimeScale = 1f;
                    foreach (ControlFrame f in Wait(2.2f)) yield return f;
                    break;
                }

                default:
                    // a pop on flat ground: an ollie, a flip, a shove-it, or an ollie steered round into a 180
                    foreach (ControlFrame f in PushTo(4.6f, 99f)) yield return f;
                    foreach (ControlFrame f in Wait(0.5f)) yield return f;
                    bool spin = L.Check == Check.Spin;
                    foreach (ControlFrame f in Pop(spin ? TrickId.Ollie : L.Trick, spin ? -1f : 0f, false)) yield return f;
                    foreach (ControlFrame f in Wait(1.6f)) yield return f;
                    break;
            }
            TimeScale = 1f;
        }

        // Slow motion while the thumb draws the move; the pop as it finishes, then the air in slow motion. Steer > 0 (or
        // < 0) steers into a spin from the pop until it's nearly round; press presses the board in the air (a grind).
        IEnumerable<ControlFrame> Pop(TrickId trick, float steer, bool press)
        {
            TimeScale = 0.25f;
            StartGhost(0, 0f);
            float end = MoveEnd(Moves[0], ShowSpeed);
            while (ghostT < end)
            {
                if (steer != 0f && ghostT > end - 0.3f) ghostSteer = 1f;
                ControlFrame c = F();
                c.Crouch = true;   // down low, ready to pop
                yield return c;
            }
            ControlFrame pop = F();
            pop.DirectTrick = (int)trick;
            pop.Steer.x = steer;
            yield return pop;
            for (int k = 0; k < 6 && coach.State == SkaterState.Ground; k++)
            {
                ControlFrame w = F();
                w.Steer.x = steer;
                yield return w;
            }
            TimeScale = 0.4f;
            bool pressing = false;
            while (coach.State == SkaterState.Air)
            {
                ControlFrame a = F();
                if (steer != 0f)
                {
                    if (Mathf.Abs(coach.AirSpin) < 155f) a.Steer.x = steer;
                    else ghostSteer = 0f;
                }
                if (press && coach.AirTime > 0.08f)
                {
                    if (!pressing) StartGhost(1, 99f);
                    pressing = true;
                    a.BoardPress = true;
                }
                yield return a;
            }
            ghostSteer = 0f;
        }

        // ------------------------------------------------------------------ the ghost thumb

        // Its timeline for one move, seconds: a tap first if the move starts with one, the thumb coming down where the
        // move starts, drawing it, holding (a hold), lifting.
        const float GhostDown = 0.35f, GhostTap = 0.45f, GhostLift = 0.3f, GhostHold = 1.2f, GhostRest = 0.9f;

        static List<Vector2> PathOf(TrickList.Gesture g)
        {
            var path = new List<Vector2>();
            foreach (List<Vector2> s in g.Strokes) path.AddRange(s);
            return path;
        }

        static float LengthOf(List<Vector2> path)
        {
            float len = 0f;
            for (int i = 1; i < path.Count; i++) len += (path[i] - path[i - 1]).magnitude;
            return len;
        }

        static Vector2 PointAt(List<Vector2> path, float d)
        {
            for (int i = 1; i < path.Count; i++)
            {
                float seg = (path[i] - path[i - 1]).magnitude;
                if (d <= seg) return Vector2.Lerp(path[i - 1], path[i], seg > 1e-5f ? d / seg : 1f);
                d -= seg;
            }
            return path.Count > 0 ? path[path.Count - 1] : Vector2.zero;
        }

        // when the thumb has drawn the move (and a hold starts)
        static float MoveEnd(TrickList.Gesture g, float speed) =>
            (g.Tap.HasValue ? GhostTap : 0f) + GhostDown + LengthOf(PathOf(g)) / speed;

        static float GhostLength(TrickList.Gesture g, float speed, float hold) =>
            MoveEnd(g, speed) + (g.Hold.HasValue ? hold : 0f) + GhostLift;

        struct Thumb
        {
            public bool On, Tap;
            public Vector2 At, From;   // where it is, and where the move started (stick values)
            public float Alpha, Size, Drawn;   // Drawn: how far along the move it's got
        }

        static Thumb ThumbAt(TrickList.Gesture g, float t, float speed, float hold)
        {
            var th = new Thumb { Alpha = 1f, Size = 1f };
            if (g.Nothing || t < 0f) return th;
            if (g.Tap.HasValue)
            {
                if (t < GhostTap)
                {
                    // a quick tap: down, up
                    th.On = t < 0.3f;
                    th.Tap = true;
                    th.At = th.From = g.Tap.Value;
                    th.Size = t < 0.12f ? Mathf.Lerp(1.4f, 1f, t / 0.12f) : 1f + (t - 0.12f) * 2f;
                    th.Alpha = t < 0.12f ? t / 0.12f : Mathf.Clamp01(1f - (t - 0.15f) / 0.15f);
                    return th;
                }
                t -= GhostTap;
            }
            List<Vector2> path = PathOf(g);
            float len = LengthOf(path), move = len / speed;
            Vector2 start = path.Count > 0 ? path[0] : g.Hold ?? Vector2.zero;
            Vector2 end = g.Hold ?? (path.Count > 0 ? path[path.Count - 1] : start);
            th.From = start;
            th.On = true;
            if (t < GhostDown)
            {
                float k = t / GhostDown;
                th.At = start;
                th.Size = Mathf.Lerp(1.45f, 1f, k * k);   // coming down onto the screen
                th.Alpha = Mathf.Clamp01(k * 2.5f);
                return th;
            }
            t -= GhostDown;
            if (t < move)
            {
                float k = t / move;
                th.Drawn = len * k * k * (3f - 2f * k);
                th.At = PointAt(path, th.Drawn);
                return th;
            }
            t -= move;
            th.Drawn = len;
            th.At = end;
            float h = g.Hold.HasValue ? hold : 0f;
            if (t < h)
            {
                th.Size = 1f + 0.07f * Mathf.Sin(t * 10f);   // pressed, holding
                return th;
            }
            t -= h;
            if (t < GhostLift)
            {
                th.Alpha = 1f - t / GhostLift;
                th.Size = 1f + 0.5f * t / GhostLift;
                return th;
            }
            th.On = false;
            return th;
        }

        static int ZoneOf(Vector2 v)
        {
            float a = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
            return Mathf.RoundToInt((a < 0f ? a + 360f : a) / 45f) % 8;
        }

        // Where a point of the move is on the screen (GUI space). On the trick board: from where the thumb comes down
        // (the part of the board the move starts on, or the middle), moved the way BoardPad reads a finger, so copying
        // the ghost does the move. On the stick: round the stick's middle.
        Vector2 ToGui(Vector2 p, Vector2 from)
        {
            if (playerControls.BoardMode)
            {
                BoardPad b = playerControls.BoardLayout;
                Vector2 down = from.sqrMagnitude < 0.09f ? b.Center : b.ScreenOf(BoardPad.ZoneDir(ZoneOf(from)) * BoardPad.StartMag);
                Vector2 s = down + new Vector2((p.x - from.x) * b.Scale * BoardPad.Sideways, (p.y - from.y) * b.Scale);
                return new Vector2(s.x, Screen.height - s.y);
            }
            return StickCenter + new Vector2(p.x, -p.y) * playerControls.StickRadius;
        }

        // the stick's spot: where its hint sits on a phone (and the mouse's stick on a PC)
        Vector2 StickCenter
        {
            get
            {
                return playerControls.StickSpot;
            }
        }

        Vector2 LeftCenter
        {
            get
            {
                return playerControls.SteerSpot;
            }
        }

        // how hard the ghost steers into the 180, from the ollie's own timeline (trying)
        static float SteerAt(TrickList.Gesture g, float t, float speed)
        {
            float pop = MoveEnd(g, speed);
            float on = Mathf.Clamp01((t - (pop - 0.35f)) / 0.2f), off = Mathf.Clamp01((t - (pop + 0.9f)) / 0.25f);
            return on * (1f - off);
        }

        Texture2D dot, ring;

        void DrawMove(TrickList.Gesture g, float t, float speed, float hold, float alpha)
        {
            Thumb th = ThumbAt(g, t, speed, hold);
            if (!th.On) return;
            bool board = playerControls.BoardMode;
            float size = board ? playerControls.BoardGuiRect.width * 0.36f : playerControls.StickRadius * 0.46f;
            List<Vector2> path = PathOf(g);
            if (path.Count > 1 && !th.Tap)
            {
                // the whole move faintly, and in gold as far as the thumb has drawn it
                float len = LengthOf(path), step = 0.045f, dotSize = size * 0.32f;
                for (float d = 0f; d <= len; d += step)
                {
                    Vector2 p = ToGui(PointAt(path, d), th.From);
                    bool drawn = d <= th.Drawn;
                    GUI.color = drawn ? new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.9f * alpha) : new Color(1f, 1f, 1f, 0.22f * alpha * th.Alpha);
                    float s = drawn ? dotSize : dotSize * 0.7f;
                    GUI.DrawTexture(new Rect(p.x - s * 0.5f, p.y - s * 0.5f, s, s), dot);
                }
            }
            Vector2 at = ToGui(th.At, th.From);
            float rad = size * th.Size;
            GUI.color = new Color(1f, 1f, 1f, 0.5f * alpha * th.Alpha);
            GUI.DrawTexture(new Rect(at.x - rad, at.y - rad, rad * 2f, rad * 2f), dot);
            GUI.color = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, alpha * th.Alpha);
            GUI.DrawTexture(new Rect(at.x - rad, at.y - rad, rad * 2f, rad * 2f), ring);
            GUI.color = Color.white;
        }

        // The left side: a push (a tap with tilt steering, the thumb dragged up otherwise), or steering held one way
        // (the phone tilted, or the thumb held over).
        void DrawLeft(Left kind, float t, float steer, float alpha)
        {
            if (!playerControls.TouchMode || kind == Left.None) return;
            float r = playerControls.StickRadius;
            Vector2 c = LeftCenter;
            bool tilt = playerControls.TiltSteering;
            if (kind == Left.Steer && tilt)
            {
                DrawPhone(c, r, -26f * steer, alpha);
                return;
            }
            Vector2 at = c;
            float a = alpha, size = 1f;
            if (kind == Left.Push && tilt)
            {
                // a tap, and a ring spreading out from it
                if (t > 0.6f) return;
                a = alpha * Mathf.Clamp01(1f - (t - 0.12f) / 0.4f);
                size = t < 0.12f ? Mathf.Lerp(1.4f, 1f, t / 0.12f) : 1f;
                float spread = r * Mathf.Lerp(0.4f, 1.1f, Mathf.Clamp01(t / 0.5f));
                GUI.color = new Color(1f, 1f, 1f, 0.6f * alpha * Mathf.Clamp01(1f - t / 0.5f));
                GUI.DrawTexture(new Rect(c.x - spread, c.y - spread, spread * 2f, spread * 2f), ring);
            }
            else if (kind == Left.Push)
            {
                // down, up the pad, back
                if (t > 0.75f) return;
                float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.12f) / 0.2f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.5f) / 0.15f)));
                at = c + new Vector2(0f, -0.75f * r * up);
                a = alpha * Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((0.75f - t) / 0.1f);
            }
            else if (kind == Left.Lean)
            {
                // up the pad (lean forward) or down it (lean back), as far as it's needed
                at = c + new Vector2(0f, -0.75f * r * steer);
                a = alpha * Mathf.Clamp01(0.35f + Mathf.Abs(steer) * 2f);
            }
            else
            {
                if (steer <= 0.01f) return;
                at = c + new Vector2(-0.85f * r * steer, 0f);
                a = alpha * Mathf.Clamp01(steer * 3f);
            }
            GUI.color = new Color(1f, 1f, 1f, 0.25f * alpha);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), ring);
            float rad = r * 0.42f * size;
            GUI.color = new Color(1f, 1f, 1f, 0.5f * a);
            GUI.DrawTexture(new Rect(at.x - rad, at.y - rad, rad * 2f, rad * 2f), dot);
            GUI.color = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, a);
            GUI.DrawTexture(new Rect(at.x - rad, at.y - rad, rad * 2f, rad * 2f), ring);
            GUI.color = Color.white;
        }

        // the lean the ghost thumb shows, made bigger: the small corrections that keep a manual balanced barely move
        // a real thumb, but they should be easy to see
        float LeanShown => Mathf.Clamp(shownLean * 2f, -1f, 1f);

        // a phone held sideways like a steering wheel, turned by `angle` degrees (negative: to the left)
        static void DrawPhone(Vector2 c, float r, float angle, float alpha)
        {
            Matrix4x4 keep = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, c);
            var body = new Rect(c.x - r * 0.95f, c.y - r * 0.5f, r * 1.9f, r * 1.0f);
            Ui.Pill(body, new Color(1f, 1f, 1f, 0.8f * alpha));
            float e = r * 0.09f;
            Ui.Pill(new Rect(body.x + e, body.y + e, body.width - e * 2f, body.height - e * 2f), new Color(0.05f, 0.06f, 0.08f, 0.8f * alpha));
            Ui.Fill(new Rect(c.x - r * 0.3f, c.y - r * 0.03f, r * 0.6f, r * 0.06f), new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, alpha));
            GUI.matrix = keep;
        }

        // The ghost in the demo, where the coach's script has it.
        void DrawShowGhost()
        {
            TrickList.Gesture[] moves = Moves;
            if (ghostOn && ghostStep < moves.Length) DrawMove(moves[ghostStep], ghostT, ShowSpeed, ghostHold, 1f);
            if (L.Left == Left.Push && leftOn) DrawLeft(Left.Push, leftT, 0f, 1f);
            if (L.Left == Left.Steer) DrawLeft(Left.Steer, 0f, shownSteer, 1f);
            if (L.Left == Left.Lean && coach != null && coach.BalanceKind != 0)
            {
                BalanceMeter.Draw(coach, Ui.SafeRect(), Ui.Unit);
                DrawLeft(Left.Lean, 0f, LeanShown, 1f);
            }
        }

        // Trying: the moves one after another, a rest, and round again, fainter; out of the way while your thumb is on
        // the trick board or stick.
        void DrawTryGhost()
        {
            TrickList.Gesture[] moves = Moves;
            const float alpha = 0.7f;
            if (L.Left == Left.Push) DrawLeft(Left.Push, ghostLoop % 1.1f, 0f, alpha);
            if (L.Left == Left.Lean && player.BalanceKind == 1)
            {
                // in your manual: which way to push your thumb right now, against where the bubble's heading
                float want = Mathf.Clamp(-(1.6f * player.Balance + 0.9f * player.BalanceDrift), -1f, 1f);
                shownLean = Mathf.MoveTowards(shownLean, want, Time.unscaledDeltaTime * 6f);
                DrawLeft(Left.Lean, 0f, LeanShown, 1f);
                return;
            }
            if (moves.Length == 0) return;
            float total = GhostRest;
            foreach (TrickList.Gesture g in moves) total += GhostLength(g, TrySpeed, GhostHold);
            float t = ghostLoop % total, t0 = t;
            if (L.Left == Left.Steer) DrawLeft(Left.Steer, 0f, SteerAt(moves[0], t, TrySpeed), alpha);
            if (playerControls.Raw.FlickActive) return;
            for (int i = 0; i < moves.Length; i++)
            {
                float len = GhostLength(moves[i], TrySpeed, GhostHold);
                if (t0 < len)
                {
                    DrawMove(moves[i], t0, TrySpeed, GhostHold, alpha);
                    return;
                }
                t0 -= len;
            }
        }

        // ------------------------------------------------------------------ drawing

        GUIStyle small, title, how, status, big, card, sub;
        int styledFor = -1;
        readonly GUIContent content = new GUIContent();

        void EnsureStyles()
        {
            if (dot == null)
            {
                dot = SkateControls.Circle(128, 0f, 0.97f);
                ring = SkateControls.Circle(128, 0.80f, 0.97f);
            }
            if (styledFor == Screen.height && title != null) return;
            styledFor = Screen.height;
            float u = Ui.Unit;
            small = Ui.Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            title = Ui.Style(Mathf.RoundToInt(u * 1.0f), TextAnchor.MiddleCenter, FontStyle.Bold);
            how = Ui.Style(Mathf.RoundToInt(u * 0.48f), TextAnchor.UpperCenter, FontStyle.Normal);
            how.wordWrap = true;
            status = Ui.Style(Mathf.RoundToInt(u * 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            big = Ui.Style(Mathf.RoundToInt(u * 1.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            card = Ui.Style(Mathf.RoundToInt(u * 2.2f), TextAnchor.MiddleCenter, FontStyle.Bold);
            sub = Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleCenter, FontStyle.Bold);
            sub.wordWrap = true;
        }

        void OnDestroy()
        {
            if (dot != null) Destroy(dot);
            if (ring != null) Destroy(ring);
        }

        string How()
        {
            Lesson l = L;
            if (!playerControls.TouchMode) return Loc.T(l.Pc);
            // left-handed, the steering thumb is the right one (Lefty, LeftyTilt: the lessons that say which)
            bool lefty = SkateControls.LeftHanded;
            if (playerControls.TiltSteering && l.Tilt != null) return Loc.T(lefty && l.LeftyTilt != null ? l.LeftyTilt : l.Tilt);
            if (lefty && l.Lefty != null) return Loc.T(l.Lefty);
            if (!playerControls.BoardMode) return Loc.T(l.Stick);
            return Loc.T(l.Board);
        }

        string LessonLine => Loc.F("LESSON {0} OF {1}", index + 1, Count);

        void OnGUI()
        {
            if (!Active || hud == null || hud.MenuVisible || hud.HelpVisible) return;
            GUI.depth = -2;
            EnsureStyles();
            float u = Ui.Unit;
            Rect safe = Ui.SafeRect();
            switch (phase)
            {
                case Phase.Intro:
                {
                    float y = safe.y + safe.height * 0.26f;
                    Ui.Text(new Rect(safe.x, y, safe.width, u * 0.8f), LessonLine, sub, Ui.Accent);
                    string name = TitleOf(index);
                    Ui.Text(new Rect(safe.x, y + u * 0.7f, safe.width, u * 2.4f), name, card, Color.white, Ui.Fit(name, card, safe.width * 0.9f));
                    Ui.Text(new Rect(safe.x, y + u * 3f, safe.width, u * 0.9f), Loc.T("WATCH"), status, Color.white);
                    break;
                }
                case Phase.Show:
                    DrawPanel(safe, u);
                    DrawShowGhost();
                    break;
                case Phase.Try:
                    DrawPanel(safe, u);
                    DrawTryGhost();
                    break;
                case Phase.Passed:
                {
                    DrawPanel(safe, u);
                    float y = safe.y + safe.height * 0.32f;
                    float pop = 1f + 0.25f * Mathf.Clamp01((timer - 2.35f) / 0.25f);
                    Ui.Text(new Rect(safe.x, y, safe.width, u * 2f), Loc.T("NAILED IT!"), big, Ui.Accent, pop);
                    string next = index + 1 < Count ? Loc.F("Next: {0}", TitleOf(index + 1)) : Loc.T("That was the last lesson");
                    Ui.Text(new Rect(safe.x + u * 2f, y + u * 1.9f, safe.width - u * 4f, u * 1f), next.ToUpperInvariant(), sub, Color.white);
                    break;
                }
                case Phase.Done:
                {
                    float y = safe.y + safe.height * 0.3f;
                    Ui.Text(new Rect(safe.x, y, safe.width, u * 2f), Loc.T("THAT'S THE BASICS!"), big, Ui.Accent);
                    Ui.Text(new Rect(safe.x + u * 2f, y + u * 1.9f, safe.width - u * 4f, u * 1f), Loc.T("Every move is in the Trick list").ToUpperInvariant(), sub, Color.white);
                    if (timer > 1.5f)
                        Ui.Text(new Rect(safe.x, y + u * 3.2f, safe.width, u), Loc.T("TAP TO GO BACK TO SKATING"), small, new Color(1f, 1f, 1f, 0.7f));
                    break;
                }
            }
        }

        // Top middle: which lesson, its move, how to do it on your controls, and whose go it is.
        void DrawPanel(Rect safe, float u)
        {
            float w = Mathf.Min(safe.width * 0.42f, u * 13f);
            float pad = u * 0.35f;
            // in the middle, or as near as it gets without covering the buttons top right
            float cx = Mathf.Max(safe.x + u * 5f + w * 0.5f, Mathf.Min(safe.center.x, hud.TopButtonsX - u * 0.4f - w * 0.5f));
            string text = How();
            content.text = text;
            float howH = how.CalcHeight(content, w - pad * 2f);
            var panel = new Rect(cx - w * 0.5f, safe.y + u * 0.3f, w, u * 0.15f + u * 0.6f + u * 1.0f + howH + u * 0.85f + u * 0.15f);
            Ui.Pill(panel, new Color(0.04f, 0.05f, 0.07f, 0.6f));
            float y = panel.y + u * 0.15f;
            Ui.Text(new Rect(panel.x, y, panel.width, u * 0.6f), LessonLine, small, Ui.Accent);
            y += u * 0.6f;
            string name = TitleOf(index);
            Ui.Text(new Rect(panel.x, y, panel.width, u * 1.0f), name, title, Color.white, Ui.Fit(name, title, panel.width - pad * 2f));
            y += u * 1.0f;
            GUI.color = new Color(1f, 1f, 1f, 0.9f);
            Ui.Label(new Rect(panel.x + pad, y, w - pad * 2f, howH), text, how);
            GUI.color = Color.white;
            y += howH + u * 0.05f;
            string line = phase == Phase.Show ? Loc.T("WATCH")
                : Loc.T("YOUR TURN") + "  ·  " + Loc.T(L.Goal).ToUpperInvariant();
            Ui.Text(new Rect(panel.x, y, panel.width, u * 0.8f), line, status, phase == Phase.Show ? Ui.Accent : Color.white,
                Ui.Fit(line, status, panel.width - pad * 2f));
        }
    }
}
