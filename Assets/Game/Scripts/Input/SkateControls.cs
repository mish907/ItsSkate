using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>Everything the player asked for this frame, from any device.</summary>
    public struct ControlFrame
    {
        public Vector2 Steer;          // x: left/right (spin in the air), y: up = push, down = brake
        public bool PushHeld, PushPressed, Brake;
        public Vector2 Flick;          // trick stick, inside the unit circle
        public bool FlickActive;       // a finger / mouse / stick is on the trick stick
        public bool FlickReleased;     // it was let go this frame (Flick = where it was)
        public int DirectTrick;        // keyboard shortcut (TrickId), -1 = none
        public bool NollieKey;
        public int GrabKey;            // 0 none, 1 indy, 2 melon, 3 tail grab, 4 nose grab
        public int ManualKey;          // 0 none, 1 manual, 2 nose manual
        public bool Switch;            // turn round to ride switch (or back)
        public bool Reset, CameraToggle, NextSpot, Help, GraphicsToggle, Customize, Menu, AnyPress;
    }

    /// <summary>
    /// Phone: left side of the screen = steering pad (drag up to push, down to brake, tap to push),
    /// right side = trick stick (pull back, then flick). PC: keyboard and mouse. Also game controllers.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class SkateControls : MonoBehaviour
    {
        public ControlFrame Current;
        public Hud hud;
        public CustomizeMenu menu;   // while it's open, it reads the input itself
        public GameMenu gameMenu;    // the same
        public bool TouchMode { get; private set; }

        int leftId = -1, rightId = -1;
        Vector2 leftOrigin, leftPos, rightOrigin, rightPos;
        float leftStart;
        bool leftMoved;
        bool mouseStick;
        Vector2 mouseOrigin, mousePos;
        float keyStickTimer = 99f;
        readonly List<TouchPoint> touches = new List<TouchPoint>();
        Texture2D ring, dot;

        public float StickRadius
        {
            get
            {
                if (!TouchMode) return Screen.height * 0.1f;
                float dpi = Screen.dpi > 1f ? Screen.dpi : 160f;
                return Mathf.Clamp(dpi * 0.42f, Screen.height * 0.09f, Screen.height * 0.2f);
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
            Steer = f.Steer, PushHeld = f.PushHeld, PushPressed = f.PushPressed, Brake = f.Brake, Flick = f.Flick,
            FlickActive = f.FlickActive, FlickReleased = f.FlickReleased, DirectTrick = f.DirectTrick, NollieKey = f.NollieKey,
            GrabKey = f.GrabKey, ManualKey = f.ManualKey, Switch = f.Switch, AnyPress = f.AnyPress,
        };

        void Update()
        {
            if (External) return;
            var f = new ControlFrame { DirectTrick = -1 };
            if ((menu != null && menu.Visible) || (gameMenu != null && gameMenu.Visible))
            {
                RawInput.GetTouches(touches);
                if (touches.Count > 0) TouchMode = true;
                leftId = rightId = -1;
                mouseStick = false;
                Raw = Current = f;
                return;
            }
            ReadTouches(ref f);
            ReadMouse(ref f);
            ReadKeyboard(ref f);
            ReadPad(ref f);
            f.Steer = Vector2.ClampMagnitude(f.Steer, 1f);
            Raw = f;
            if (SkateLocked)
            {
                f = new ControlFrame
                {
                    DirectTrick = -1, Reset = f.Reset, CameraToggle = f.CameraToggle, Help = f.Help, GraphicsToggle = f.GraphicsToggle,
                    Customize = f.Customize, Menu = f.Menu, AnyPress = f.AnyPress,
                };
            }
            Current = f;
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
                    if (t.Pos.x < Screen.width * 0.42f)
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
                        f.Flick = Vector2.ClampMagnitude((rightPos - rightOrigin) / r, 1f);
                        rightId = -1;
                    }
                }
            }

            // touches can vanish without an "ended" event when the app loses focus
            if (leftId >= 0 && !StillDown(leftId)) leftId = -1;
            if (rightId >= 0 && !StillDown(rightId)) { rightId = -1; f.FlickReleased = true; }

            if (leftId >= 0)
            {
                Vector2 v = Vector2.ClampMagnitude((leftPos - leftOrigin) / r, 1f);
                f.Steer = new Vector2(Mathf.Abs(v.x) < 0.12f ? 0f : v.x, v.y);
                if (v.y > 0.5f) f.PushHeld = true;
                if (v.y < -0.5f) f.Brake = true;   // fast, that's a powerslide
            }
            if (rightId >= 0)
            {
                f.FlickActive = true;
                f.Flick = Vector2.ClampMagnitude((rightPos - rightOrigin) / r, 1f);
            }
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
            if (RawInput.Pressed(Key2.LeftAlt)) f.Switch = true;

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
            if (p.Push) { f.PushHeld = true; f.Steer.y = 1f; }
            if (p.Brake || p.Left.y < -0.7f) f.Brake = true;
            if (!f.FlickActive && !f.FlickReleased)
            {
                f.FlickActive = true;
                f.Flick = Vector2.ClampMagnitude(p.Right, 1f);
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
            if (leftId >= 0) DrawStick(leftOrigin, leftPos, r, new Color(1f, 1f, 1f, 0.35f));
            if (rightId >= 0) DrawStick(rightOrigin, rightPos, r, new Color(1f, 0.82f, 0.3f, 0.5f));
            if (mouseStick) DrawStick(mouseOrigin, mousePos, r, new Color(1f, 0.82f, 0.3f, 0.5f));

            if (TouchMode && hud != null && !hud.HelpVisible)
            {
                Rect safe = Hud.SafeGuiRect();
                float y = safe.yMax - r * 1.35f;
                if (leftId < 0) DrawHint(new Vector2(safe.x + r * 1.5f, y), r, "Steer\nup = push");
                if (rightId < 0) DrawHint(new Vector2(safe.xMax - r * 1.6f, y), r, "Trick stick\npull back, flick");
            }
        }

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
            GUI.Label(new Rect(center.x - r * 1.5f, center.y - r * 0.5f, r * 3f, r), label, style);
            GUI.color = Color.white;
        }

        void EnsureTextures()
        {
            if (ring != null) return;
            ring = Circle(128, 0.80f, 0.97f);
            dot = Circle(128, 0f, 0.97f);
        }

        // A soft-edged white disc (inner = 0) or ring.
        static Texture2D Circle(int size, float inner, float outer)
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
    }
}
