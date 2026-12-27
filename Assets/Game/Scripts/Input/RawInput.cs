using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using ETouch = UnityEngine.InputSystem.EnhancedTouch;
#endif

namespace FlickCity
{
    public struct TouchPoint
    {
        public int Id;
        public Vector2 Pos;   // screen pixels, origin bottom-left
        public bool Began, Ended;
    }

    public enum Key2
    {
        W, A, S, D, Up, Down, Left, Right, Space, LeftShift, LeftCtrl,
        Q, E, F, Z, X, R, C, T, H, F1, Escape, J, L, K, I, U, O, N, M,
        B, G, P, V, Y, F2, Tab, Enter, LeftAlt,
        Digit1, Digit2, Delete, Backspace, Digit3, Digit4,
        Comma, Period,
    }

    /// <summary>
    /// The one place that talks to Unity's input APIs. Works with the new Input System
    /// package and with the old Input Manager, whichever the project has switched on.
    /// </summary>
    public static class RawInput
    {
#if ENABLE_INPUT_SYSTEM
        public static bool HasKeyboard => Keyboard.current != null;
        public static bool HasMouse => Mouse.current != null;
        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        public static bool MouseHeld(int button)
        {
            var m = Mouse.current;
            return m != null && Button(m, button).isPressed;
        }

        public static bool MouseDown(int button)
        {
            var m = Mouse.current;
            return m != null && Button(m, button).wasPressedThisFrame;
        }

        /// <summary>The mouse wheel this frame: positive rolled away from you (up), in notches.</summary>
        public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;

        static ButtonControl Button(Mouse m, int b) => b == 0 ? m.leftButton : b == 1 ? m.rightButton : m.middleButton;

        public static bool Held(Key2 k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[Map(k)].isPressed;
        }

        public static bool Pressed(Key2 k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[Map(k)].wasPressedThisFrame;
        }

        public static void GetTouches(List<TouchPoint> list)
        {
            list.Clear();
            if (Touchscreen.current == null) return;
            if (!ETouch.EnhancedTouchSupport.enabled) ETouch.EnhancedTouchSupport.Enable();
            foreach (var t in ETouch.Touch.activeTouches)
            {
                var ph = t.phase;
                list.Add(new TouchPoint
                {
                    Id = t.touchId,
                    Pos = t.screenPosition,
                    Began = ph == UnityEngine.InputSystem.TouchPhase.Began,
                    Ended = ph == UnityEngine.InputSystem.TouchPhase.Ended || ph == UnityEngine.InputSystem.TouchPhase.Canceled,
                });
            }
        }

        /// <summary>
        /// Which way is down, for tilt steering: gravity in screen space (x to the screen's right, y up it, z out of
        /// it), in g, turned for how the screen is held. The gravity sensor if the phone has one (no bumps in it), else
        /// the accelerometer. False when there's no sensor (a PC) or it hasn't sent anything yet.
        /// </summary>
        public static bool Tilt(out Vector3 down)
        {
            down = Vector3.zero;
            InputDevice dev = GravitySensor.current;
            if (dev == null) dev = Accelerometer.current;
            if (dev == null) return false;
            if (!dev.enabled) InputSystem.EnableDevice(dev);
            down = dev is GravitySensor gs ? gs.gravity.ReadValue() : ((Accelerometer)dev).acceleration.ReadValue();
            return down.sqrMagnitude > 0.04f;
        }

        public struct PadState
        {
            public bool Present;
            public Vector2 Left, Right;
            public bool Push, Brake, Reset, Camera, NextSpot, Help, Any, Customize, Switch;
            public bool PadUp, PadDown, PadLeft, PadRight, Confirm, Cancel, PrevTab, NextTab;   // pressed this frame (menus)
            public float LeftTrigger, RightTrigger;
        }

        public static PadState Pad()
        {
            var p = new PadState();
            var g = Gamepad.current;
            if (g == null) return p;
            p.Present = true;
            p.Left = g.leftStick.ReadValue();
            p.Right = g.rightStick.ReadValue();
            p.Push = g.buttonSouth.isPressed;
            p.Brake = g.buttonEast.isPressed;
            p.Reset = g.selectButton.wasPressedThisFrame;
            p.Camera = g.buttonNorth.wasPressedThisFrame;
            p.Switch = g.buttonWest.wasPressedThisFrame;
            p.NextSpot = g.dpad.right.wasPressedThisFrame;
            p.Help = g.startButton.wasPressedThisFrame;
            p.LeftTrigger = g.leftTrigger.ReadValue();
            p.RightTrigger = g.rightTrigger.ReadValue();
            p.Any = g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame;
            p.Customize = g.leftShoulder.wasPressedThisFrame;
            p.PadUp = g.dpad.up.wasPressedThisFrame;
            p.PadDown = g.dpad.down.wasPressedThisFrame;
            p.PadLeft = g.dpad.left.wasPressedThisFrame;
            p.PadRight = g.dpad.right.wasPressedThisFrame;
            p.Confirm = g.buttonSouth.wasPressedThisFrame;
            p.Cancel = g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame;
            p.PrevTab = g.leftShoulder.wasPressedThisFrame;
            p.NextTab = g.rightShoulder.wasPressedThisFrame;
            return p;
        }

        static Key Map(Key2 k)
        {
            switch (k)
            {
                case Key2.W: return Key.W;
                case Key2.A: return Key.A;
                case Key2.S: return Key.S;
                case Key2.D: return Key.D;
                case Key2.Up: return Key.UpArrow;
                case Key2.Down: return Key.DownArrow;
                case Key2.Left: return Key.LeftArrow;
                case Key2.Right: return Key.RightArrow;
                case Key2.Space: return Key.Space;
                case Key2.LeftShift: return Key.LeftShift;
                case Key2.LeftCtrl: return Key.LeftCtrl;
                case Key2.Q: return Key.Q;
                case Key2.E: return Key.E;
                case Key2.F: return Key.F;
                case Key2.Z: return Key.Z;
                case Key2.X: return Key.X;
                case Key2.R: return Key.R;
                case Key2.C: return Key.C;
                case Key2.T: return Key.T;
                case Key2.H: return Key.H;
                case Key2.F1: return Key.F1;
                case Key2.Escape: return Key.Escape;
                case Key2.J: return Key.J;
                case Key2.L: return Key.L;
                case Key2.K: return Key.K;
                case Key2.I: return Key.I;
                case Key2.U: return Key.U;
                case Key2.O: return Key.O;
                case Key2.N: return Key.N;
                case Key2.B: return Key.B;
                case Key2.G: return Key.G;
                case Key2.P: return Key.P;
                case Key2.V: return Key.V;
                case Key2.Y: return Key.Y;
                case Key2.F2: return Key.F2;
                case Key2.Tab: return Key.Tab;
                case Key2.Enter: return Key.Enter;
                case Key2.LeftAlt: return Key.LeftAlt;
                case Key2.Digit1: return Key.Digit1;
                case Key2.Digit2: return Key.Digit2;
                case Key2.Delete: return Key.Delete;
                case Key2.Backspace: return Key.Backspace;
                case Key2.Digit3: return Key.Digit3;
                case Key2.Digit4: return Key.Digit4;
                case Key2.Comma: return Key.Comma;
                case Key2.Period: return Key.Period;
                default: return Key.M;
            }
        }
#else
        public static bool HasKeyboard => !Application.isMobilePlatform;
        public static bool HasMouse => Input.mousePresent && !Application.isMobilePlatform;
        public static Vector2 MousePosition => Input.mousePosition;
        public static bool MouseHeld(int button) => Input.GetMouseButton(button);
        public static bool MouseDown(int button) => Input.GetMouseButtonDown(button);
        public static float Scroll => Input.mouseScrollDelta.y;
        public static bool Held(Key2 k) => Input.GetKey(Map(k));
        public static bool Pressed(Key2 k) => Input.GetKeyDown(Map(k));

        public static void GetTouches(List<TouchPoint> list)
        {
            list.Clear();
            Input.simulateMouseWithTouches = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                list.Add(new TouchPoint
                {
                    Id = t.fingerId,
                    Pos = t.position,
                    Began = t.phase == TouchPhase.Began,
                    Ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled,
                });
            }
        }

        /// <summary>Gravity in screen space (x right, y up, z out of the screen), in g; false without a sensor.</summary>
        public static bool Tilt(out Vector3 down)
        {
            Vector3 a = Input.acceleration;   // the device's own axes, as held upright in portrait
            switch (Screen.orientation)
            {
                case ScreenOrientation.LandscapeLeft: down = new Vector3(-a.y, a.x, a.z); break;
                case ScreenOrientation.LandscapeRight: down = new Vector3(a.y, -a.x, a.z); break;
                case ScreenOrientation.PortraitUpsideDown: down = new Vector3(-a.x, -a.y, a.z); break;
                default: down = a; break;
            }
            return SystemInfo.supportsAccelerometer && down.sqrMagnitude > 0.04f;
        }

        public struct PadState
        {
            public bool Present;
            public Vector2 Left, Right;
            public bool Push, Brake, Reset, Camera, NextSpot, Help, Any, Customize, Switch;
            public bool PadUp, PadDown, PadLeft, PadRight, Confirm, Cancel, PrevTab, NextTab;   // pressed this frame (menus)
            public float LeftTrigger, RightTrigger;
        }

        // Controllers need the Input System package; the old Input Manager has no right-stick axes by default.
        public static PadState Pad() => new PadState();

        static KeyCode Map(Key2 k)
        {
            switch (k)
            {
                case Key2.W: return KeyCode.W;
                case Key2.A: return KeyCode.A;
                case Key2.S: return KeyCode.S;
                case Key2.D: return KeyCode.D;
                case Key2.Up: return KeyCode.UpArrow;
                case Key2.Down: return KeyCode.DownArrow;
                case Key2.Left: return KeyCode.LeftArrow;
                case Key2.Right: return KeyCode.RightArrow;
                case Key2.Space: return KeyCode.Space;
                case Key2.LeftShift: return KeyCode.LeftShift;
                case Key2.LeftCtrl: return KeyCode.LeftControl;
                case Key2.Q: return KeyCode.Q;
                case Key2.E: return KeyCode.E;
                case Key2.F: return KeyCode.F;
                case Key2.Z: return KeyCode.Z;
                case Key2.X: return KeyCode.X;
                case Key2.R: return KeyCode.R;
                case Key2.C: return KeyCode.C;
                case Key2.T: return KeyCode.T;
                case Key2.H: return KeyCode.H;
                case Key2.F1: return KeyCode.F1;
                case Key2.Escape: return KeyCode.Escape;
                case Key2.J: return KeyCode.J;
                case Key2.L: return KeyCode.L;
                case Key2.K: return KeyCode.K;
                case Key2.I: return KeyCode.I;
                case Key2.U: return KeyCode.U;
                case Key2.O: return KeyCode.O;
                case Key2.N: return KeyCode.N;
                case Key2.B: return KeyCode.B;
                case Key2.G: return KeyCode.G;
                case Key2.P: return KeyCode.P;
                case Key2.V: return KeyCode.V;
                case Key2.Y: return KeyCode.Y;
                case Key2.F2: return KeyCode.F2;
                case Key2.Tab: return KeyCode.Tab;
                case Key2.Enter: return KeyCode.Return;
                case Key2.LeftAlt: return KeyCode.LeftAlt;
                case Key2.Digit1: return KeyCode.Alpha1;
                case Key2.Digit2: return KeyCode.Alpha2;
                case Key2.Delete: return KeyCode.Delete;
                case Key2.Backspace: return KeyCode.Backspace;
                case Key2.Digit3: return KeyCode.Alpha3;
                case Key2.Digit4: return KeyCode.Alpha4;
                case Key2.Comma: return KeyCode.Comma;
                case Key2.Period: return KeyCode.Period;
                default: return KeyCode.M;
            }
        }
#endif
    }
}
