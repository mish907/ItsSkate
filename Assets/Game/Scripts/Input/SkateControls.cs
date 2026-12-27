using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>Everything the player asked for this frame, from any device.</summary>
    public struct ControlFrame
    {
        public Vector2 Steer;          // x: left/right (spin in the air), y: up = push, down = brake (in the air: flips)
        public bool PushHeld, PushPressed, Brake;
        public float Pitch;            // the phone tilted forward (+) or back (-), -1 .. 1 (in the air: front / back flips)
        public bool Crouch;            // tilted forward: crouch low (pumps ramps)
        public Vector2 Flick;          // trick stick, inside the unit circle
        public bool FlickActive;       // a finger / mouse / stick is on the trick stick
        public bool FlickReleased;     // it was let go this frame (Flick = where it was)
        public bool Board;             // the trick input comes from the trick board, not a stick
        public bool BoardPress;        // a finger held on the trick board's middle (in the air: a 50-50)
        public int DirectTrick;        // keyboard shortcut (TrickId), -1 = none
        public bool NollieKey;
        public int GrabKey;            // 0 none, else a GrabBook grab (keys: 1 indy, 2 melon, 3 tail grab, 4 nose grab)
        public int ManualKey;          // 0 none, 1 manual, 2 nose manual
        public int PrimoKey;           // 0 none, else a primo onto the board's right (+1) or left (-1) edge
        public bool Switch;            // turn round to ride switch (or back)
        public bool Record;            // REC: start or stop recording a video
        public bool Replay;            // REPLAY: watch the last half minute again
        public bool MarkSet, MarkGo;   // session marker: drop it here / go back to it
        public bool Drop;              // DROP: a park piece ahead (DropPieces), or the next kind in its place
        public bool Reset, CameraToggle, NextSpot, Help, GraphicsToggle, Customize, Menu, AnyPress;
        public bool LessonA, LessonB;  // Learn to skate's buttons (TRY IT, or WATCH AGAIN; SKIP)
    }

    /// <summary>How the phone is played (Settings → Controls).</summary>
    public enum ControlScheme
    {
        TiltBoard,    // tilt the phone to steer, left thumb pushes, right thumb does tricks on the board
        ThumbBoard,   // left thumb steers and pushes, right thumb does tricks on the board
        Stick,        // left thumb steers and pushes, right thumb is a trick stick (pull back, then flick)
    }

    /// <summary>
    /// Phone, the board schemes (the default): a skateboard drawn bottom right, seen from above with its nose up
    /// (<see cref="BoardPad"/>). Tricks are drawn on it starting where you'd put a foot: from the tail up the board is an
    /// ollie, off the nose's corner a flip, round an edge a shove-it; start on the nose for a nollie. Tap the tail (nose)
    /// then hold it for a manual (nose manual), an edge for a primo. In the air, hold part of it to grab, tap an edge for a late flip, or
    /// press it as you reach a rail to grind. Steering is by tilting the phone like a wheel, or the left thumb.
    /// Left side of the screen: push (tap, or hold up), brake (hold down); in the thumb schemes it steers too.
    /// Phone, the stick scheme: right side = trick stick (pull back, then flick).
    /// PC: keyboard and mouse. Also game controllers.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class SkateControls : MonoBehaviour
    {
        public ControlFrame Current;
        public Hud hud;
        public CustomizeMenu menu;   // while it's open, it reads the input itself
        public GameMenu gameMenu;    // the same
        public ParkEditor parkEditor;   // the same
        public ReplayEditor replay;     // the same
        public bool TouchMode { get; private set; }

        // "left" is the steering thumb and "right" the trick thumb (on the other sides when LeftHanded)
        int leftId = -1, rightId = -1;
        Vector2 leftOrigin, leftPos, rightOrigin, rightPos;
        float leftStart, rightStart;
        bool leftMoved;
        bool mouseStick;
        Vector2 mouseOrigin, mousePos;
        float keyStickTimer = 99f;
        readonly List<TouchPoint> touches = new List<TouchPoint>();
        Texture2D ring, dot, boardTex;

        // the trick board
        readonly BoardPad board = new BoardPad();
        float lastTapAt = -9f;
        int lastTapZone = -9;
        bool tapHold;   // this touch came straight after a tap on the same end (a manual) or edge (a primo)

        // tilt steering, and tilting forward / back
        float tiltSteer, tiltPitch;
        bool tiltOk;

        // ---------- settings (kept in PlayerPrefs) ----------

        public static ControlScheme Scheme
        {
            get => (ControlScheme)Mathf.Clamp(PlayerPrefs.GetInt("controls", 0), 0, 2);
            set
            {
                PlayerPrefs.SetInt("controls", (int)value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Tilt steering: 0 low (a big tilt for a full turn) .. 2 high.</summary>
        public static int TiltLevel
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("tiltLevel", 1), 0, 2);
            set
            {
                PlayerPrefs.SetInt("tiltLevel", Mathf.Clamp(value, 0, 2));
                PlayerPrefs.Save();
            }
        }

        /// <summary>Where "straight" is for tilt steering: the sideways share of gravity when held level (0 = flat).</summary>
        public static float TiltZero
        {
            get => PlayerPrefs.GetFloat("tiltZero", 0f);
            set
            {
                PlayerPrefs.SetFloat("tiltZero", value);
                PlayerPrefs.Save();
            }
        }

        public static string SchemeName(ControlScheme s) =>
            Loc.T(s == ControlScheme.TiltBoard ? "TILT + BOARD" : s == ControlScheme.ThumbBoard ? "THUMB + BOARD" : "TRICK STICK");

        public static string TiltLevelName(int level) => Loc.T(level <= 0 ? "LOW" : level == 1 ? "MEDIUM" : "HIGH", "tilt");

        // the tilt (degrees either way) that steers fully round
        static float FullTilt => TiltLevel <= 0 ? 32f : TiltLevel == 1 ? 24f : 16f;

        /// <summary>Takes the way the phone is held now as straight ahead (and level). False if there's no tilt sensor.</summary>
        public static bool CenterTilt()
        {
            if (!RawInput.Tilt(out Vector3 g)) return false;
            TiltZero = Mathf.Clamp(g.x / g.magnitude, -0.5f, 0.5f);
            pitchZero = PitchOf(g);
            return true;
        }

        /// <summary>
        /// Tilting the phone forward crouches (pumps ramps), back brakes (a powerslide when fast); in the air forward is
        /// a frontflip, back a backflip. Tilt + board scheme only. Settings → Tilt forward/back.
        /// </summary>
        public static bool TiltPitch
        {
            get => PlayerPrefs.GetInt("tiltPitch", 1) == 1;
            set
            {
                PlayerPrefs.SetInt("tiltPitch", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        static int leftHanded = -1;   // (read from the settings the first time it's wanted)

        /// <summary>
        /// Settings → Left-handed: the trick board (or the trick stick) on the left of the screen and the steering on the
        /// right. The moves themselves are the same: only where they're done swaps sides.
        /// </summary>
        public static bool LeftHanded
        {
            get
            {
                if (leftHanded < 0) leftHanded = PlayerPrefs.GetInt("leftHanded", 0) == 1 ? 1 : 0;
                return leftHanded == 1;
            }
            set
            {
                leftHanded = value ? 1 : 0;
                PlayerPrefs.SetInt("leftHanded", leftHanded);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Trick Mode: time slows while a finger is on the trick board. 0 off, 1 a little, 2 a lot.</summary>
        public static int TrickMode
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("trickMode", 1), 0, 2);
            set
            {
                PlayerPrefs.SetInt("trickMode", Mathf.Clamp(value, 0, 2));
                PlayerPrefs.Save();
            }
        }

        public static string TrickModeName(int level) => Loc.T(level <= 0 ? "OFF" : level == 1 ? "LOW" : "HIGH", "trickmode");

        /// <summary>How fast time runs in Trick Mode (1 when it's off).</summary>
        public static float TrickModeScale => TrickMode <= 0 ? 1f : TrickMode == 1 ? 0.7f : 0.45f;

        // How far forward the phone is tipped, degrees: 0 held upright facing you, 90 lying face up. Holding it however
        // is comfortable is "level": that's taken whenever you start skating (and with Center tilt).
        static float pitchZero = 45f;

        static float PitchOf(Vector3 g) => Mathf.Atan2(-g.z, -g.y) * Mathf.Rad2Deg;

        /// <summary>The way the phone is held now is level for tilting forward and back.</summary>
        public static void LevelPitch()
        {
            if (RawInput.Tilt(out Vector3 g)) pitchZero = PitchOf(g);
        }

        /// <summary>The trick board is on screen (a phone, a board scheme).</summary>
        public bool BoardMode => TouchMode && Scheme != ControlScheme.Stick;

        /// <summary>Steering by tilting the phone right now.</summary>
        public bool TiltSteering => BoardMode && Scheme == ControlScheme.TiltBoard && tiltOk;

        public float StickRadius
        {
            get
            {
                if (!TouchMode) return Screen.height * 0.1f;
                float dpi = Screen.dpi > 1f ? Screen.dpi : 160f;
                return Mathf.Clamp(dpi * 0.42f, Screen.height * 0.09f, Screen.height * 0.2f);
            }
        }

        /// <summary>Where the steering thumb rests (GUI space): its hint's middle, low on its side of the screen.</summary>
        public Vector2 SteerSpot
        {
            get
            {
                Rect safe = Hud.SafeGuiRect();
                float r = StickRadius;
                return new Vector2(LeftHanded ? safe.xMax - r * 1.5f : safe.x + r * 1.5f, safe.yMax - r * 1.35f);
            }
        }

        /// <summary>Where the trick stick's thumb rests (GUI space): its hint's middle, low on the other side.</summary>
        public Vector2 StickSpot
        {
            get
            {
                Rect safe = Hud.SafeGuiRect();
                float r = StickRadius;
                return new Vector2(LeftHanded ? safe.x + r * 1.6f : safe.xMax - r * 1.6f, safe.yMax - r * 1.35f);
            }
        }

        /// <summary>The trick board as laid out now (screen space, y up), for drawing a move on it.</summary>
        public BoardPad BoardLayout
        {
            get
            {
                LayoutBoard();
                return board;
            }
        }

        /// <summary>The trick board as drawn, in GUI space (y down).</summary>
        public Rect BoardGuiRect
        {
            get
            {
                LayoutBoard();
                return new Rect(board.Center.x - board.Width * 0.5f, Screen.height - board.Center.y - board.Length * 0.5f,
                    board.Width, board.Length);
            }
        }

        void Start()
        {
            TouchMode = Application.isMobilePlatform;
        }

        /// <summary>Driven from outside (the computer rival, or player 2's skater fed by Challenges): reads no input itself.</summary>
        public bool External;

        /// <summary>Everything the player did this frame, even while <see cref="SkateLocked"/> keeps it from the skater.</summary>
        public ControlFrame Raw;

        /// <summary>
        /// Someone else is skating (a challenge turn): <see cref="Current"/> keeps the menu, camera, help and reset
        /// buttons, but nothing that moves the skater.
        /// </summary>
        public bool SkateLocked;

        public static ControlFrame Idle => new ControlFrame { DirectTrick = -1 };

        /// <summary>A frame with only the skating in it (for handing the player's input to another skater).</summary>
        public static ControlFrame SkatingOnly(ControlFrame f) => new ControlFrame
        {
            Steer = f.Steer, PushHeld = f.PushHeld, PushPressed = f.PushPressed, Brake = f.Brake, Pitch = f.Pitch,
            Crouch = f.Crouch, Flick = f.Flick,
            FlickActive = f.FlickActive, FlickReleased = f.FlickReleased, Board = f.Board, BoardPress = f.BoardPress,
            DirectTrick = f.DirectTrick, NollieKey = f.NollieKey, GrabKey = f.GrabKey, ManualKey = f.ManualKey,
            PrimoKey = f.PrimoKey, Switch = f.Switch, AnyPress = f.AnyPress,
        };

        void Update()
        {
            if (External) return;
            var f = new ControlFrame { DirectTrick = -1 };
            if ((menu != null && menu.Visible) || (gameMenu != null && gameMenu.Visible) || (parkEditor != null && parkEditor.Visible) ||
                (replay != null && replay.Visible))
            {
                RawInput.GetTouches(touches);
                if (touches.Count > 0) TouchMode = true;
                leftId = rightId = -1;
                mouseStick = false;
                Raw = Current = f;
                return;
            }
            ReadTilt();
            ReadTouches(ref f);
            ReadMouse(ref f);
            ReadKeyboard(ref f);
            ReadPad(ref f);
            f.Steer = Vector2.ClampMagnitude(f.Steer, 1f);
            // tilting steers on its own (the keys or a controller still win while they're used)
            if (TiltSteering && Mathf.Abs(f.Steer.x) < 0.01f) f.Steer.x = tiltSteer;
            // tipped forward crouches, back brakes (and in the air they flip you)
            if (TiltSteering && TiltPitch)
            {
                f.Pitch = tiltPitch;
                if (tiltPitch > 0.5f) f.Crouch = true;
                if (tiltPitch < -0.5f) f.Brake = true;
            }
            Raw = f;
            if (SkateLocked)
            {
                f = new ControlFrame
                {
                    DirectTrick = -1, Reset = f.Reset, CameraToggle = f.CameraToggle, Help = f.Help, GraphicsToggle = f.GraphicsToggle,
                    Customize = f.Customize, Menu = f.Menu, AnyPress = f.AnyPress, Record = f.Record, Replay = f.Replay,
                };
            }
            Current = f;
        }

        // The phone held like a steering wheel: how far it's turned from straight (TiltZero) steers, with a small dead
        // zone and a little smoothing so a shaky hand doesn't wobble the skater.
        void ReadTilt()
        {
            if (!TouchMode || Scheme != ControlScheme.TiltBoard || !RawInput.Tilt(out Vector3 g))
            {
                tiltOk = false;
                tiltSteer = tiltPitch = 0f;
                return;
            }
            tiltOk = true;
            float side = g.x / g.magnitude - TiltZero;                    // sine of the turn
            float deg = Mathf.Asin(Mathf.Clamp(side, -1f, 1f)) * Mathf.Rad2Deg;
            const float dead = 2.5f;
            float want = Mathf.Sign(deg) * Mathf.Clamp01((Mathf.Abs(deg) - dead) / (FullTilt - dead));
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime / 0.06f);
            tiltSteer = Mathf.Lerp(tiltSteer, want, k);
            // Forward and back: a bigger dead zone than steering (people shift how they hold a phone), full at 30°.
            float pitch = Mathf.DeltaAngle(pitchZero, PitchOf(g));
            const float pitchDead = 12f, pitchFull = 30f;
            float pitchWant = Mathf.Sign(pitch) * Mathf.Clamp01((Mathf.Abs(pitch) - pitchDead) / (pitchFull - pitchDead));
            tiltPitch = Mathf.Lerp(tiltPitch, pitchWant, k);
        }

        void Press(ref ControlFrame f, Hud.Button b)
        {
            switch (b)
            {
                case Hud.Button.Reset: f.Reset = true; break;
                case Hud.Button.Camera: f.CameraToggle = true; break;
                case Hud.Button.Spot: f.NextSpot = true; break;
                case Hud.Button.Help: f.Help = true; break;
                case Hud.Button.Graphics: f.GraphicsToggle = true; break;
                case Hud.Button.Customize: f.Customize = true; break;
                case Hud.Button.Menu: f.Menu = true; break;
                case Hud.Button.Switch: f.Switch = true; break;
                case Hud.Button.MarkSet: f.MarkSet = true; break;
                case Hud.Button.MarkGo: f.MarkGo = true; break;
                case Hud.Button.LessonA: f.LessonA = true; break;
                case Hud.Button.LessonB: f.LessonB = true; break;
                case Hud.Button.Record: f.Record = true; break;
                case Hud.Button.Replay: f.Replay = true; break;
                case Hud.Button.Drop: f.Drop = true; break;
            }
        }

        bool StillDown(int id)
        {
            foreach (var t in touches)
                if (t.Id == id) return true;
            return false;
        }

        void ReadTouches(ref ControlFrame f)
        {
            RawInput.GetTouches(touches);
            if (touches.Count > 0) TouchMode = true;
            bool onBoard = BoardMode;
            if (onBoard) LayoutBoard();
            float r = StickRadius;

            foreach (var t in touches)
            {
                if (t.Began)
                {
                    f.AnyPress = true;
                    Vector2 gui = new Vector2(t.Pos.x, Screen.height - t.Pos.y);
                    Hud.Button b = hud != null ? hud.HitButton(gui) : Hud.Button.None;
                    if (b != Hud.Button.None) { Press(ref f, b); continue; }
                    if (hud != null && hud.HelpVisible) continue;
                    // the steering side: the left 42% of the screen (left-handed, the right 42%); the rest is tricks
                    if (LeftHanded ? t.Pos.x > Screen.width * 0.58f : t.Pos.x < Screen.width * 0.42f)
                    {
                        if (leftId < 0)
                        {
                            leftId = t.Id;
                            leftOrigin = leftPos = t.Pos;
                            leftStart = Time.unscaledTime;
                            leftMoved = false;
                        }
                    }
                    else if (rightId < 0)
                    {
                        rightId = t.Id;
                        rightOrigin = rightPos = t.Pos;
                        rightStart = Time.unscaledTime;
                        if (onBoard) BeginBoard(t.Pos);
                    }
                }

                if (t.Id == leftId)
                {
                    leftPos = t.Pos;
                    Vector2 d = leftPos - leftOrigin;
                    if (d.magnitude > r * 0.25f) leftMoved = true;
                    // the steering pad follows a finger that slides too far
                    if (d.magnitude > r * 1.15f) leftOrigin = leftPos - d.normalized * r * 1.15f;
                    if (t.Ended)
                    {
                        if (!leftMoved && Time.unscaledTime - leftStart < 0.3f) f.PushPressed = true;
                        leftId = -1;
                    }
                }
                if (t.Id == rightId)
                {
                    rightPos = t.Pos;
                    if (t.Ended)
                    {
                        f.FlickReleased = true;
                        f.Flick = RightStick(onBoard, r);
                        if (onBoard) EndBoard();
                        rightId = -1;
                    }
                }
            }

            // touches can vanish without an "ended" event when the app loses focus
            if (leftId >= 0 && !StillDown(leftId)) leftId = -1;
            if (rightId >= 0 && !StillDown(rightId))
            {
                rightId = -1;
                f.FlickReleased = true;
                tapHold = false;
            }

            if (leftId >= 0)
            {
                Vector2 v = Vector2.ClampMagnitude((leftPos - leftOrigin) / r, 1f);
                // tilting steers instead, so this thumb only pushes and brakes
                float x = TiltSteering || Mathf.Abs(v.x) < 0.12f ? 0f : v.x;
                f.Steer = new Vector2(x, v.y);
                if (v.y > 0.5f) f.PushHeld = true;
                if (v.y < -0.5f) f.Brake = true;   // fast, that's a powerslide (holding the tail, a foot down for a no comply)
            }
            if (rightId >= 0)
            {
                f.FlickActive = true;
                f.Flick = RightStick(onBoard, r);
                if (onBoard)
                {
                    float held = Time.unscaledTime - rightStart;
                    bool still = (rightPos - rightOrigin).magnitude < board.Scale * 0.35f;
                    // tap, then hold the tail (nose): a manual (nose manual), once it's clearly a hold, until the finger
                    // flicks; an edge: a primo onto it
                    if (tapHold && still && held > 0.08f)
                    {
                        int z = board.StartZone;
                        if (z == FlickStick.E || z == FlickStick.W) f.PrimoKey = z == FlickStick.E ? 1 : -1;
                        else f.ManualKey = z == FlickStick.N ? 2 : 1;
                    }
                    // held on the middle: pressing the board down (onto a rail, in the air)
                    if (board.StartZone < 0 && f.Flick.magnitude < 0.3f && held > 0.05f) f.BoardPress = true;
                }
            }
            f.Board = onBoard;
        }

        Vector2 RightStick(bool onBoard, float r) =>
            onBoard ? board.StickAt(rightPos) : Vector2.ClampMagnitude((rightPos - rightOrigin) / r, 1f);

        void BeginBoard(Vector2 p)
        {
            board.Begin(p);
            int z = board.StartZone;
            tapHold = (z == FlickStick.S || z == FlickStick.N || z == FlickStick.E || z == FlickStick.W) && z == lastTapZone
                      && Time.unscaledTime - lastTapAt < 0.4f;
        }

        void EndBoard()
        {
            // a quick touch that didn't go anywhere is a tap (the first half of tap-and-hold for a manual)
            bool tap = !tapHold && Time.unscaledTime - rightStart < 0.25f &&
                       (rightPos - rightOrigin).magnitude < board.Scale * 0.25f;
            lastTapAt = tap ? Time.unscaledTime : -9f;
            lastTapZone = tap ? board.StartZone : -9;
            tapHold = false;
        }

        // Bottom right (left-handed, bottom left), clear of the screen's edge so its outer edge and corners are easy to
        // reach.
        void LayoutBoard()
        {
            Rect safe = Hud.SafeGuiRect();
            board.Place(Vector2.zero, Screen.height, Screen.dpi);
            float cx = LeftHanded ? safe.x + board.Width * 1.25f : safe.xMax - board.Width * 1.25f;
            float bottom = safe.yMax - board.Length * 0.05f;   // GUI space
            board.Center = new Vector2(cx, Screen.height - (bottom - board.Length * 0.5f));
        }

        void ReadMouse(ref ControlFrame f)
        {
            if (TouchMode || !RawInput.HasMouse) return;
            Vector2 p = RawInput.MousePosition;
            float r = StickRadius;
            if (RawInput.MouseDown(0))
            {
                f.AnyPress = true;
                Vector2 gui = new Vector2(p.x, Screen.height - p.y);
                Hud.Button b = hud != null ? hud.HitButton(gui) : Hud.Button.None;
                if (b != Hud.Button.None) Press(ref f, b);
                else if (hud == null || !hud.HelpVisible)
                {
                    mouseStick = true;
                    mouseOrigin = mousePos = p;
                }
            }
            if (mouseStick)
            {
                mousePos = p;
                Vector2 v = Vector2.ClampMagnitude((mousePos - mouseOrigin) / r, 1f);
                if (!RawInput.MouseHeld(0))
                {
                    mouseStick = false;
                    if (!f.FlickActive && !f.FlickReleased) { f.FlickReleased = true; f.Flick = v; }
                }
                else if (!f.FlickActive)
                {
                    f.FlickActive = true;
                    f.Flick = v;
                }
            }
            if (RawInput.MouseDown(1)) { f.PushPressed = true; f.AnyPress = true; }
            if (RawInput.MouseHeld(1)) f.PushHeld = true;
        }

        void ReadKeyboard(ref ControlFrame f)
        {
            if (!RawInput.HasKeyboard) return;
            float x = (RawInput.Held(Key2.D) ? 1f : 0f) - (RawInput.Held(Key2.A) ? 1f : 0f);
            if (x != 0f) f.Steer.x = x;
            if (RawInput.Held(Key2.W)) { f.PushHeld = true; f.Steer.y = 1f; }
            if (RawInput.Pressed(Key2.W)) f.PushPressed = true;
            if (RawInput.Held(Key2.S)) { f.Brake = true; f.Steer.y = -1f; }

            // Arrow keys work like a controller's right stick: down, then up = ollie.
            Vector2 k = new Vector2(
                (RawInput.Held(Key2.Right) ? 1f : 0f) - (RawInput.Held(Key2.Left) ? 1f : 0f),
                (RawInput.Held(Key2.Up) ? 1f : 0f) - (RawInput.Held(Key2.Down) ? 1f : 0f));
            keyStickTimer = k != Vector2.zero ? 0f : keyStickTimer + Time.unscaledDeltaTime;
            if (keyStickTimer < 0.7f && !f.FlickActive && !f.FlickReleased)
            {
                f.FlickActive = true;
                f.Flick = k == Vector2.zero ? Vector2.zero : k.normalized;
                f.Board = false;
            }

            if (RawInput.Pressed(Key2.Space)) f.DirectTrick = (int)TrickId.Ollie;
            if (RawInput.Pressed(Key2.J)) f.DirectTrick = (int)TrickId.Kickflip;
            if (RawInput.Pressed(Key2.L)) f.DirectTrick = (int)TrickId.Heelflip;
            if (RawInput.Pressed(Key2.K)) f.DirectTrick = (int)TrickId.BSShove;
            if (RawInput.Pressed(Key2.I)) f.DirectTrick = (int)TrickId.FSShove;
            if (RawInput.Pressed(Key2.U)) f.DirectTrick = (int)TrickId.VarialKickflip;
            if (RawInput.Pressed(Key2.O)) f.DirectTrick = (int)TrickId.VarialHeelflip;
            if (RawInput.Pressed(Key2.N)) f.DirectTrick = (int)TrickId.TreFlip;
            if (RawInput.Pressed(Key2.M)) f.DirectTrick = (int)TrickId.LaserFlip;
            if (RawInput.Pressed(Key2.G)) f.DirectTrick = (int)TrickId.Hardflip;
            if (RawInput.Pressed(Key2.V)) f.DirectTrick = (int)TrickId.InwardHeelflip;
            if (RawInput.Pressed(Key2.B)) f.DirectTrick = (int)TrickId.Impossible;
            if (RawInput.Pressed(Key2.Y)) f.DirectTrick = (int)TrickId.DoubleKickflip;
            if (RawInput.Pressed(Key2.P)) f.DirectTrick = (int)TrickId.BS360Shove;
            f.NollieKey = RawInput.Held(Key2.LeftCtrl);

            if (RawInput.Held(Key2.E)) f.GrabKey = 1;
            else if (RawInput.Held(Key2.Q)) f.GrabKey = 2;
            else if (RawInput.Held(Key2.LeftShift)) f.GrabKey = 3;
            else if (RawInput.Held(Key2.F)) f.GrabKey = 4;
            if (RawInput.Held(Key2.Z)) f.ManualKey = 1;
            else if (RawInput.Held(Key2.X)) f.ManualKey = 2;
            if (RawInput.Held(Key2.Comma)) f.PrimoKey = -1;
            else if (RawInput.Held(Key2.Period)) f.PrimoKey = 1;
            if (RawInput.Pressed(Key2.LeftAlt)) f.Switch = true;
            if (RawInput.Pressed(Key2.Digit1)) f.MarkSet = true;
            if (RawInput.Pressed(Key2.Digit2)) f.MarkGo = true;
            if (RawInput.Pressed(Key2.Digit3)) f.Replay = true;
            if (RawInput.Pressed(Key2.Digit4)) f.Drop = true;

            if (RawInput.Pressed(Key2.R)) f.Reset = true;
            if (RawInput.Pressed(Key2.C)) f.CameraToggle = true;
            if (RawInput.Pressed(Key2.T)) f.NextSpot = true;
            if (RawInput.Pressed(Key2.H) || RawInput.Pressed(Key2.F1)) f.Help = true;
            if (RawInput.Pressed(Key2.Escape)) f.Menu = true;
            if (RawInput.Pressed(Key2.F2)) f.GraphicsToggle = true;
            if (RawInput.Pressed(Key2.Tab)) f.Customize = true;
            if (RawInput.Pressed(Key2.Space) || RawInput.Pressed(Key2.W)) f.AnyPress = true;
        }

        void ReadPad(ref ControlFrame f)
        {
            RawInput.PadState p = RawInput.Pad();
            if (!p.Present) return;
            if (Mathf.Abs(p.Left.x) > 0.15f) f.Steer.x = p.Left.x;
            // forward / back on the left stick (in the air: frontflips and backflips; in a manual, leaning to balance it,
            // so it's read from a small push)
            if (Mathf.Abs(p.Left.y) > 0.15f && Mathf.Abs(f.Steer.y) < 0.01f) f.Steer.y = p.Left.y;
            if (p.Push) { f.PushHeld = true; f.Steer.y = 1f; }
            if (p.Brake || p.Left.y < -0.7f) f.Brake = true;
            if (!f.FlickActive && !f.FlickReleased)
            {
                f.FlickActive = true;
                f.Flick = Vector2.ClampMagnitude(p.Right, 1f);
                f.Board = false;
            }
            if (f.GrabKey == 0)
            {
                if (p.RightTrigger > 0.5f) f.GrabKey = 1;
                else if (p.LeftTrigger > 0.5f) f.GrabKey = 2;
            }
            f.Reset |= p.Reset;
            f.Switch |= p.Switch;
            f.CameraToggle |= p.Camera;
            f.NextSpot |= p.NextSpot;
            f.Menu |= p.Help;   // Start
            f.Customize |= p.Customize;
            f.AnyPress |= p.Any;
        }

        // ---------- drawing (called from Hud.OnGUI) ----------

        public void DrawGUI()
        {
            EnsureTextures();
            float r = StickRadius;
            bool help = hud != null && hud.HelpVisible;
            if (BoardMode && !help) DrawBoard();
            if (leftId >= 0) DrawStick(leftOrigin, leftPos, r, new Color(1f, 1f, 1f, 0.35f));
            if (rightId >= 0 && !BoardMode) DrawStick(rightOrigin, rightPos, r, new Color(1f, 0.82f, 0.3f, 0.5f));
            if (mouseStick) DrawStick(mouseOrigin, mousePos, r, new Color(1f, 0.82f, 0.3f, 0.5f));

            if (TouchMode && hud != null && !help)
            {
                if (leftId < 0)
                    DrawHint(SteerSpot, r, Loc.T(TiltSteering ? "Tilt to steer\ntap / up = push" : "Steer\nup = push"));
                if (rightId < 0 && !BoardMode) DrawHint(StickSpot, r, Loc.T("Trick stick\npull back, flick"));
            }
        }

        // The board, brighter while a finger's on it, with a gold dot where the move started and one following the finger.
        void DrawBoard()
        {
            Rect br = BoardGuiRect;
            bool touching = rightId >= 0;
            GUI.color = new Color(1f, 1f, 1f, touching ? 0.95f : 0.8f);
            GUI.DrawTexture(br, boardTex);
            if (touching)
            {
                float d = board.Width * 0.3f;
                Vector2 start = Gui(board.ScreenOf(board.StartStick));
                Vector2 now = Gui(rightPos);
                GUI.color = new Color(1f, 0.82f, 0.3f, 0.55f);
                GUI.DrawTexture(new Rect(start.x - d * 0.35f, start.y - d * 0.35f, d * 0.7f, d * 0.7f), dot);
                GUI.color = new Color(1f, 0.82f, 0.3f, 0.9f);
                GUI.DrawTexture(new Rect(now.x - d * 0.5f, now.y - d * 0.5f, d, d), dot);
            }
            else if (hud != null)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.55f);
                float w = board.Width * 2.4f;
                float lx = LeftHanded ? br.xMax + board.Width * 0.3f : br.x - w - board.Width * 0.3f;   // on the inner side
                Ui.Label(new Rect(lx, br.center.y - board.Width * 0.5f, w, board.Width),
                    Loc.T("Tricks: swipe up\nfrom the tail"), hud.SmallCentered);
            }
            GUI.color = Color.white;
        }

        static Vector2 Gui(Vector2 screen) => new Vector2(screen.x, Screen.height - screen.y);

        void DrawStick(Vector2 origin, Vector2 pos, float r, Color c)
        {
            Vector2 o = new Vector2(origin.x, Screen.height - origin.y);
            Vector2 d = Vector2.ClampMagnitude(pos - origin, r);
            Vector2 k = o + new Vector2(d.x, -d.y);
            GUI.color = c;
            GUI.DrawTexture(new Rect(o.x - r, o.y - r, r * 2f, r * 2f), ring);
            GUI.DrawTexture(new Rect(k.x - r * 0.42f, k.y - r * 0.42f, r * 0.84f, r * 0.84f), dot);
            GUI.color = Color.white;
        }

        void DrawHint(Vector2 center, float r, string label)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.16f);
            GUI.DrawTexture(new Rect(center.x - r, center.y - r, r * 2f, r * 2f), ring);
            GUI.color = new Color(1f, 1f, 1f, 0.55f);
            var style = hud != null ? hud.SmallCentered : GUI.skin.label;
            Ui.Label(new Rect(center.x - r * 1.5f, center.y - r * 0.5f, r * 3f, r), label, style);
            GUI.color = Color.white;
        }

        void EnsureTextures()
        {
            if (ring != null) return;
            ring = Circle(128, 0.80f, 0.97f);
            dot = Circle(128, 0f, 0.97f);
            boardTex = BoardTexture(96, 282);
        }

        // A soft-edged white disc (inner = 0) or ring.
        internal static Texture2D Circle(int size, float inner, float outer)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float half = size * 0.5f, edge = 2f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude / half;
                    float a = Mathf.Clamp01((outer - d) / edge);
                    if (inner > 0f) a *= Mathf.Clamp01((d - inner) / edge);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// A deck seen from above, nose up: dark grip with a light outline, faint lines where the tail and nose kick up,
        /// the two trucks' bolts, and a small chevron on the nose so you can tell which end is which. The grip is nearly
        /// solid: the UI blends in linear colour, which makes a see-through dark fill wash out to nothing over bright
        /// ground (light concrete, sand), leaving only the outline.
        /// </summary>
        static Texture2D BoardTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            float hw = w * 0.5f - 1.5f, hh = h * 0.5f - 1.5f, round = hw, straight = hh - round;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float cx = x + 0.5f - w * 0.5f, cy = y + 0.5f - h * 0.5f;   // texture y runs up the board (row 0 is the tail)
                    float dist = new Vector2(cx, Mathf.Max(0f, Mathf.Abs(cy) - straight)).magnitude - round;   // < 0 inside
                    float inside = Mathf.Clamp01(0.5f - dist);
                    if (inside <= 0f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    float line = Mathf.Clamp01(1.6f - Mathf.Abs(dist + 2.2f));                         // the outline
                    float along = cy / hh;                                                             // -1 tail .. 1 nose
                    float kick = Mathf.Max(Mathf.Clamp01(1.2f - Mathf.Abs(along - 0.64f) * hh), Mathf.Clamp01(1.2f - Mathf.Abs(along + 0.64f) * hh));
                    float bolts = 0f;
                    for (int t = -1; t <= 1; t += 2)
                        for (int i = -1; i <= 1; i += 2)
                            for (int j = -1; j <= 1; j += 2)
                            {
                                var b = new Vector2(i * w * 0.13f, (t * 0.42f * hh) + j * h * 0.022f);
                                bolts = Mathf.Max(bolts, Mathf.Clamp01(2.6f - (new Vector2(cx, cy) - b).magnitude));
                            }
                    // the nose's chevron: two short strokes meeting at a point near the end
                    float tipY = hh * 0.86f, armX = w * 0.16f, armY = h * 0.035f;
                    float chev = Mathf.Clamp01(1.4f - Mathf.Min(SegDist(cx, cy, 0f, tipY, -armX, tipY - armY), SegDist(cx, cy, 0f, tipY, armX, tipY - armY)));
                    float light = Mathf.Max(line, Mathf.Max(kick * 0.45f, Mathf.Max(bolts * 0.7f, chev * 0.8f)));
                    Color c = Color.Lerp(new Color(0.06f, 0.06f, 0.07f, 0.9f), new Color(0.95f, 0.95f, 0.95f, 1f), light);
                    c.a *= inside;
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            Vector2 p = new Vector2(px, py), a = new Vector2(ax, ay), ab = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return (p - (a + ab * t)).magnitude;
        }
    }
}
