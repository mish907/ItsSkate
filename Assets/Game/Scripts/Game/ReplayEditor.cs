using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The replay: the last half minute again (<see cref="ReplayRecorder"/>), with the game paused behind it. It opens
    /// playing the last few seconds. Along the bottom: the time bar (drag it to move through the replay; white ticks are
    /// pops, red ones bails; the white handles at its ends trim the clip), BACK, the transport (to the clip's start, a
    /// frame back, play / pause, a frame forward: hold a frame button to creep), the speed (1×, ½×, ¼×, 2×), SET START,
    /// SET END and SAVE VIDEO. Top right, the camera: the game's own (as it was), a filmer riding alongside with a
    /// fisheye, an orbit round the skater (drag to turn round it, pinch to zoom) and a tripod that stays put and turns to
    /// follow (drag to move it, pinch to zoom the lens). Tap the picture to hide the controls, tap again for them back.
    /// SAVE VIDEO plays the clip (start to end, at the speed and camera chosen) with nothing on screen while the
    /// video recorder takes it into the phone's gallery, sound and all.
    /// Taps and clicks are read directly, like the menu, so it works with a finger, a mouse, the keyboard or a
    /// controller.
    /// </summary>
    public class ReplayEditor : MonoBehaviour
    {
        public enum Cam { Game, Filmer, Orbit, Tripod }

        static readonly float[] Speeds = { 1f, 0.5f, 0.25f, 2f };
        static readonly string[] SpeedNames = { "1×", "½×", "¼×", "2×" };
        static readonly string[] CamNames = { "GAME CAM", "FILMER", "ORBIT", "TRIPOD" };
        const float MinClip = 0.5f;
        const int WorldMask = ~(1 << 2);

        public bool Visible { get; private set; }
        public event Action Closed;

        ReplayRecorder rec;
        SkateCamera skateCam;
        Camera view;
        VideoRecorder video;
        int openedFrame;

        float t, inT, outT;
        bool playing;
        int speed;
        Cam mode;
        bool hideUi;
        float hiddenAt;
        readonly List<Vector2> marks = new List<Vector2>();

        // the cameras
        float orbitYaw, orbitPitch = 14f, orbitDist = 4.2f;
        Vector3 tripodPos;
        float tripodFov = 45f;
        Vector3 aim, aimVel, filmOff, filmVel;
        bool snap = true;
        float lastPosed;
        int camSet = -1;   // the camera the smoothing above belongs to

        // saving a clip
        enum Export { None, Asking, Lead, Playing, Stopping }
        Export export;
        float exportClock;

        string toastBig = "", toastSmall = "";
        Color toastColor = Color.white;
        float toastTimer;

        // ------------------------------------------------------------------ input state

        enum Grip { None, Bar, In, Out, Picture, StepBack, StepFwd }

        struct Pointer
        {
            public Grip Grip;
            public Vector2 Start, Last;
            public float Since;
            public bool Moved;
        }

        readonly Dictionary<int, Pointer> pointers = new Dictionary<int, Pointer>();
        readonly List<TouchPoint> touches = new List<TouchPoint>();
        readonly List<int> gone = new List<int>();
        bool mouseWasDown, wasPlaying;
        float pinchDist = -1f;
        float keyHeld;

        // ------------------------------------------------------------------ the layout

        enum Btn { Back, ToStart, StepBack, Play, StepFwd, Speed, SetIn, SetOut, Save, CamGame, CamFilmer, CamOrbit, CamTripod, Count }
        readonly Rect[] rects = new Rect[(int)Btn.Count];
        Rect bar, barHit;

        GUIStyle title, label, small, button, big, smallLeft;
        int styledFor = -1;

        public void Init(ReplayRecorder r, SkateCamera c, VideoRecorder v)
        {
            rec = r;
            skateCam = c;
            view = c.GetComponent<Camera>();
            video = v;
        }

        public void Open()
        {
            Visible = true;
            openedFrame = Time.frameCount;
            inT = rec.Start;
            outT = rec.End;
            t = Mathf.Max(inT, outT - 8f);
            playing = true;
            speed = 0;
            hideUi = false;
            export = Export.None;
            toastTimer = 0f;
            pointers.Clear();
            pinchDist = -1f;
            // a click that opened it (the HUD's REPLAY, the menu) isn't a press in here
            mouseWasDown = RawInput.HasMouse && RawInput.MouseHeld(0);
            snap = true;
            camSet = -1;
            rec.Marks(marks);
            rec.Show(true);
            skateCam.replaying = true;
            video.Spoke += Toast;
            // the orbit starts where the game's camera is
            StartCam(mode);
            Place(0f);
        }

        public void Close()
        {
            if (!Visible) return;
            if (export != Export.None && video.Current == VideoRecorder.State.Recording) video.Toggle();
            export = Export.None;
            Visible = false;
            video.Spoke -= Toast;
            rec.Sound(t, t, 1f, 1f, false);
            rec.Show(false);
            skateCam.replaying = false;
            skateCam.replayFisheye = false;
            Closed?.Invoke();
        }

        void Toast(string bigText, string smallText, Color color)
        {
            toastBig = bigText;
            toastSmall = smallText;
            toastColor = color;
            toastTimer = 2.4f;
        }

        // ------------------------------------------------------------------ playing

        void Update()
        {
            if (!Visible) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            toastTimer -= dt;
            float before = t;
            bool forward = false;

            if (export != Export.None) Exporting(dt, ref forward);
            else
            {
                if (Time.frameCount != openedFrame) ReadInput(dt);
                if (!Visible) return;   // BACK
                if (playing)
                {
                    t += dt * Speeds[speed];
                    forward = true;
                    if (t >= outT || t >= rec.End)
                    {
                        // round again from the clip's start
                        t = inT;
                        before = t;
                        snap = true;
                    }
                }
            }
            t = Mathf.Clamp(t, rec.Start, rec.End);
            rec.Pose(t);
            float pitch = Mathf.Clamp(Mathf.Sqrt(Speeds[speed]), 0.5f, 1.4f);
            rec.Sound(before, t, dt, pitch, forward && t > before);
        }

        void LateUpdate()
        {
            if (!Visible) return;
            Place(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        }

        // Saving a clip: ask to record, hold on its first frame a moment, play it through, stop.
        void Exporting(float dt, ref bool forward)
        {
            exportClock += dt;
            switch (export)
            {
                case Export.Asking:
                    t = inT;
                    if (video.Current == VideoRecorder.State.Recording)
                    {
                        export = Export.Lead;
                        exportClock = 0f;
                    }
                    else if (video.Current == VideoRecorder.State.Idle && exportClock > 0.6f) EndExport();   // said no, or failed
                    break;
                case Export.Lead:
                    t = inT;
                    snap = true;
                    if (exportClock > 0.4f) export = Export.Playing;
                    break;
                case Export.Playing:
                    t += dt * Speeds[speed];
                    forward = true;
                    if (t >= outT || video.Current != VideoRecorder.State.Recording)
                    {
                        t = Mathf.Min(t, outT);
                        if (video.Current == VideoRecorder.State.Recording) video.Toggle();
                        export = Export.Stopping;
                        exportClock = 0f;
                    }
                    break;
                case Export.Stopping:
                    if (video.Current == VideoRecorder.State.Idle || exportClock > 20f) EndExport();
                    break;
            }
            // a tap stops it early (what's recorded so far is kept)
            if (export == Export.Playing || export == Export.Lead)
            {
                RawInput.GetTouches(touches);
                bool tap = RawInput.HasMouse && RawInput.MouseDown(0);
                foreach (TouchPoint p in touches) tap |= p.Began;
                if (RawInput.HasKeyboard && RawInput.Pressed(Key2.Escape)) tap = true;
                if (tap && video.Current == VideoRecorder.State.Recording)
                {
                    video.Toggle();
                    export = Export.Stopping;
                    exportClock = 0f;
                }
            }
        }

        void SaveVideo()
        {
            if (!VideoRecorder.Supported)
            {
                video.Toggle();   // it says recording is a phone thing
                return;
            }
            if (video.Current != VideoRecorder.State.Idle)
            {
                Toast(Loc.T("Already recording"), Loc.T("stop REC first"), Color.white);
                return;
            }
            playing = false;
            t = inT;
            snap = true;
            export = Export.Asking;
            exportClock = 0f;
            pointers.Clear();
            video.Toggle();
            if (video.Current == VideoRecorder.State.Idle) EndExport();
        }

        void EndExport()
        {
            export = Export.None;
            t = inT;
            snap = true;
            pointers.Clear();
            mouseWasDown = RawInput.HasMouse && RawInput.MouseHeld(0);
        }

        void SetPlaying(bool on)
        {
            playing = on;
            if (on && t >= outT - 0.02f) t = inT;
        }

        void StepFrame(int dir)
        {
            playing = false;
            t = Mathf.Clamp(t + dir / 60f, rec.Start, rec.End);
        }

        // the next speed up (or down), by how fast it is: ¼× ½× 1× 2×
        void Faster(int d)
        {
            int best = speed;
            float now = Speeds[speed], gap = float.MaxValue;
            for (int i = 0; i < Speeds.Length; i++)
            {
                float diff = (Speeds[i] - now) * d;
                if (diff > 0f && diff < gap)
                {
                    gap = diff;
                    best = i;
                }
            }
            speed = best;
        }

        void SetIn()
        {
            inT = Mathf.Clamp(t, rec.Start, outT - MinClip);
            if (outT - inT < MinClip) inT = Mathf.Max(rec.Start, outT - MinClip);
        }

        void SetOut()
        {
            outT = Mathf.Clamp(t, inT + MinClip, rec.End);
        }

        void SetCam(Cam c)
        {
            if (c == mode) return;
            StartCam(c);
            mode = c;
        }

        // A camera picked up from wherever the view is now: the orbit turns round from there, the tripod stands there.
        void StartCam(Cam c)
        {
            Transform ct = view.transform;
            ReplayRecorder.View v = rec.ViewAt(t);
            Vector3 look = v.Focus + Vector3.up * 0.9f;
            Vector3 off = ct.position - look;
            if (c == Cam.Orbit)
            {
                Vector3 flat = new Vector3(off.x, 0f, off.z);
                if (flat.sqrMagnitude < 0.01f) flat = -v.Travel;
                orbitYaw = Mathf.Atan2(-flat.x, -flat.z) * Mathf.Rad2Deg;
                orbitPitch = Mathf.Clamp(Mathf.Atan2(off.y, flat.magnitude) * Mathf.Rad2Deg, -5f, 70f);
                orbitDist = Mathf.Clamp(off.magnitude, 1.5f, 10f);
            }
            if (c == Cam.Tripod)
            {
                // a little back and up from the view, so it's not on top of the skater
                tripodPos = off.magnitude < 3f ? look + off.normalized * 4f + Vector3.up * 0.5f : ct.position;
                tripodFov = 45f;
            }
            snap = true;
        }

        // ------------------------------------------------------------------ the cameras

        void Place(float dt)
        {
            ReplayRecorder.View v = rec.ViewAt(t);
            Transform ct = view.transform;
            // the smoothing runs on the replay's own time, so slow motion is slow for the camera too; a jump snaps it
            float played = Mathf.Abs(t - lastPosed);
            if (played > 0.3f || camSet != (int)mode || rec.CutBetween(Mathf.Min(lastPosed, t), Mathf.Max(lastPosed, t))) snap = true;
            lastPosed = t;
            camSet = (int)mode;
            Vector3 lookAt = v.Focus + Vector3.up * 0.9f;
            if (snap)
            {
                aim = lookAt;
                aimVel = Vector3.zero;
            }
            else aim = Vector3.SmoothDamp(aim, lookAt, ref aimVel, 0.06f, Mathf.Infinity, Mathf.Max(played, 1e-5f));

            switch (mode)
            {
                case Cam.Game:
                    ct.SetPositionAndRotation(v.Position, v.Rotation);
                    view.fieldOfView = v.Fov;
                    skateCam.replayFisheye = v.Fisheye;
                    break;

                case Cam.Filmer:
                {
                    // riding alongside, a little behind and to the right, low, with the fisheye
                    Vector3 dir = v.Travel;
                    Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                    // where it wants to be against the skater; smoothing that (not its place in the world) keeps up
                    // at any speed, and swings round slowly when they turn
                    Vector3 want = -dir * 2.2f + right * 1.4f + Vector3.up * (0.55f - 0.9f);
                    if (snap)
                    {
                        filmOff = want;
                        filmVel = Vector3.zero;
                    }
                    else filmOff = Vector3.SmoothDamp(filmOff, want, ref filmVel, 0.35f, Mathf.Infinity, Mathf.Max(played, 1e-5f));
                    Vector3 at = Clear(aim, aim + filmOff);
                    ct.position = at;
                    Vector3 look = aim - Vector3.up * 0.15f + dir * 0.5f - at;
                    if (look.sqrMagnitude > 1e-4f) ct.rotation = Quaternion.LookRotation(look, Vector3.up);
                    view.fieldOfView = Mathf.Min(78f, VerticalFov(112f, view.aspect));
                    skateCam.replayFisheye = true;
                    break;
                }

                case Cam.Orbit:
                {
                    Vector3 at = aim + Quaternion.Euler(orbitPitch, orbitYaw, 0f) * Vector3.back * orbitDist;
                    at = Clear(aim, at);
                    ct.position = at;
                    ct.rotation = Quaternion.LookRotation(aim - at, Vector3.up);
                    view.fieldOfView = 55f;
                    skateCam.replayFisheye = false;
                    break;
                }

                case Cam.Tripod:
                {
                    ct.position = tripodPos;
                    Vector3 look = aim - tripodPos;
                    if (look.sqrMagnitude > 1e-4f) ct.rotation = Quaternion.LookRotation(look, Vector3.up);
                    view.fieldOfView = tripodFov;
                    skateCam.replayFisheye = false;
                    break;
                }
            }
            snap = false;
        }

        // keeps a camera on this side of walls between it and what it's looking at
        static Vector3 Clear(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len > 0.01f && Physics.SphereCast(from, 0.2f, d / len, out RaycastHit hit, len, WorldMask, QueryTriggerInteraction.Ignore))
                return from + d / len * Mathf.Max(0.3f, hit.distance - 0.05f);
            return to;
        }

        static float VerticalFov(float horizontal, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(horizontal * 0.5f * Mathf.Deg2Rad) / Mathf.Max(aspect, 0.1f)) * Mathf.Rad2Deg;

        // dragging on the picture: the orbit turns round, the tripod moves round the skater
        void Turn(Vector2 delta)
        {
            float k = 180f / Mathf.Max(200f, Screen.height);
            if (mode == Cam.Orbit)
            {
                orbitYaw += delta.x * k;
                orbitPitch = Mathf.Clamp(orbitPitch - delta.y * k, -5f, 75f);
            }
            else if (mode == Cam.Tripod)
            {
                Vector3 off = tripodPos - aim;
                float dist = Mathf.Max(1f, off.magnitude);
                Vector3 flat = new Vector3(off.x, 0f, off.z);
                float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg + delta.x * k;
                float pitch = Mathf.Clamp(Mathf.Atan2(off.y, flat.magnitude) * Mathf.Rad2Deg - delta.y * k, -5f, 75f);
                Vector3 want = aim + Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward * dist;
                tripodPos = Clear(aim, want);
            }
        }

        void Zoom(float factor)
        {
            if (mode == Cam.Orbit) orbitDist = Mathf.Clamp(orbitDist * factor, 1.2f, 14f);
            else if (mode == Cam.Tripod) tripodFov = Mathf.Clamp(tripodFov * factor, 12f, 80f);
        }

        // ------------------------------------------------------------------ input

        void ReadInput(float dt)
        {
            Layout();
            RawInput.GetTouches(touches);
            gone.Clear();
            foreach (int id in pointers.Keys) gone.Add(id);
            foreach (TouchPoint p in touches)
            {
                var gui = new Vector2(p.Pos.x, Screen.height - p.Pos.y);
                gone.Remove(p.Id);
                if (p.Began && !pointers.ContainsKey(p.Id)) Down(p.Id, gui);
                else if (pointers.ContainsKey(p.Id)) Move(p.Id, gui, dt);
                if (p.Ended) Up(p.Id);
            }
            // the mouse, as pointer -1
            if (touches.Count == 0 && RawInput.HasMouse)
            {
                Vector2 m = RawInput.MousePosition;
                var gui = new Vector2(m.x, Screen.height - m.y);
                bool down = RawInput.MouseHeld(0);
                gone.Remove(-1);
                if (down && !mouseWasDown) Down(-1, gui);
                else if (down && pointers.ContainsKey(-1)) Move(-1, gui, dt);
                if (!down && mouseWasDown) Up(-1);
                mouseWasDown = down;
                float scroll = RawInput.Scroll;
                if (Mathf.Abs(scroll) > 0.01f) Zoom(Mathf.Pow(0.88f, scroll));
            }
            foreach (int id in gone) Up(id);
            Pinch();
            if (!Visible) return;

            // creeping a frame at a time while a frame button is held
            foreach (Pointer p in pointers.Values)
            {
                if (p.Grip != Grip.StepBack && p.Grip != Grip.StepFwd) continue;
                if (Time.unscaledTime - p.Since > 0.35f) t += (p.Grip == Grip.StepFwd ? 1f : -1f) * dt * 0.25f;
            }

            Keys(dt);
            if (Visible) Pad(dt);
        }

        void Down(int id, Vector2 gui)
        {
            var p = new Pointer { Start = gui, Last = gui, Since = Time.unscaledTime };
            if (hideUi)
            {
                p.Grip = Grip.Picture;
                pointers[id] = p;
                return;
            }
            float u = Ui.Unit;
            if (barHit.Contains(gui))
            {
                float xi = X(inT), xo = X(outT);
                float di = Mathf.Abs(gui.x - xi), dOut = Mathf.Abs(gui.x - xo);
                p.Grip = di < u * 0.6f && di <= dOut ? Grip.In : dOut < u * 0.6f ? Grip.Out : Grip.Bar;
                wasPlaying = playing;
                playing = false;
                pointers[id] = p;
                Drag(p.Grip, gui.x);
                return;
            }
            for (int b = 0; b < rects.Length; b++)
            {
                if (!rects[b].Contains(gui)) continue;
                p.Grip = Press((Btn)b);
                if (!Visible) return;
                if (p.Grip != Grip.None) pointers[id] = p;
                return;
            }
            p.Grip = Grip.Picture;
            pointers[id] = p;
        }

        void Move(int id, Vector2 gui, float dt)
        {
            Pointer p = pointers[id];
            Vector2 delta = gui - p.Last;
            p.Last = gui;
            if ((gui - p.Start).sqrMagnitude > Ui.Unit * Ui.Unit * 0.09f) p.Moved = true;
            pointers[id] = p;
            if (p.Grip == Grip.Bar || p.Grip == Grip.In || p.Grip == Grip.Out) Drag(p.Grip, gui.x);
            else if (p.Grip == Grip.Picture && p.Moved && CountPicture() == 1) Turn(delta);
        }

        void Up(int id)
        {
            if (!pointers.TryGetValue(id, out Pointer p)) return;
            pointers.Remove(id);
            if (p.Grip == Grip.Bar || p.Grip == Grip.In || p.Grip == Grip.Out) playing = wasPlaying && p.Grip == Grip.Bar;
            // a tap on the picture hides the controls (or brings them back)
            if (p.Grip == Grip.Picture && !p.Moved && Time.unscaledTime - p.Since < 0.4f)
            {
                hideUi = !hideUi;
                hiddenAt = Time.unscaledTime;
            }
        }

        int CountPicture()
        {
            int n = 0;
            foreach (Pointer p in pointers.Values)
                if (p.Grip == Grip.Picture) n++;
            return n;
        }

        // two fingers on the picture: pinch to zoom
        void Pinch()
        {
            Vector2 a = default, b = default;
            int n = 0;
            foreach (Pointer p in pointers.Values)
            {
                if (p.Grip != Grip.Picture) continue;
                if (n == 0) a = p.Last;
                else b = p.Last;
                n++;
            }
            if (n < 2)
            {
                pinchDist = -1f;
                return;
            }
            float d = Vector2.Distance(a, b);
            if (pinchDist > 0f && d > 1f) Zoom(pinchDist / d);
            pinchDist = d;
            // neither finger is a tap now
            foreach (int id in new List<int>(pointers.Keys))
            {
                Pointer p = pointers[id];
                p.Moved = true;
                pointers[id] = p;
            }
        }

        void Drag(Grip g, float x)
        {
            float at = TimeAt(x);
            if (g == Grip.Bar) t = at;
            else if (g == Grip.In)
            {
                inT = Mathf.Clamp(at, rec.Start, outT - MinClip);
                t = inT;
            }
            else
            {
                outT = Mathf.Clamp(at, inT + MinClip, rec.End);
                t = outT;
            }
        }

        Grip Press(Btn b)
        {
            switch (b)
            {
                case Btn.Back: Close(); break;
                case Btn.ToStart:
                    t = inT;
                    break;
                case Btn.StepBack:
                    StepFrame(-1);
                    return Grip.StepBack;
                case Btn.Play: SetPlaying(!playing); break;
                case Btn.StepFwd:
                    StepFrame(1);
                    return Grip.StepFwd;
                case Btn.Speed: speed = (speed + 1) % Speeds.Length; break;
                case Btn.SetIn: SetIn(); break;
                case Btn.SetOut: SetOut(); break;
                case Btn.Save: SaveVideo(); break;
                case Btn.CamGame: SetCam(Cam.Game); break;
                case Btn.CamFilmer: SetCam(Cam.Filmer); break;
                case Btn.CamOrbit: SetCam(Cam.Orbit); break;
                case Btn.CamTripod: SetCam(Cam.Tripod); break;
            }
            return Grip.None;
        }

        void Keys(float dt)
        {
            if (!RawInput.HasKeyboard) return;
            if (RawInput.Pressed(Key2.Escape) || RawInput.Pressed(Key2.Backspace))
            {
                Close();
                return;
            }
            if (RawInput.Pressed(Key2.Space) || RawInput.Pressed(Key2.Enter)) SetPlaying(!playing);
            // a frame each press; held, it creeps
            bool left = RawInput.Held(Key2.Left), right = RawInput.Held(Key2.Right);
            if (RawInput.Pressed(Key2.Left)) { StepFrame(-1); keyHeld = 0f; }
            else if (RawInput.Pressed(Key2.Right)) { StepFrame(1); keyHeld = 0f; }
            else if (left || right)
            {
                keyHeld += dt;
                if (keyHeld > 0.35f) t += (right ? 1f : -1f) * dt * 0.25f;
            }
            if (RawInput.Pressed(Key2.Up)) Faster(1);
            if (RawInput.Pressed(Key2.Down)) Faster(-1);
            if (RawInput.Pressed(Key2.C)) SetCam((Cam)(((int)mode + 1) % 4));
            if (RawInput.Pressed(Key2.I)) SetIn();
            if (RawInput.Pressed(Key2.O)) SetOut();
            if (RawInput.Pressed(Key2.H))
            {
                hideUi = !hideUi;
                hiddenAt = Time.unscaledTime;
            }
        }

        void Pad(float dt)
        {
            RawInput.PadState p = RawInput.Pad();
            if (!p.Present) return;
            if (p.Cancel)
            {
                Close();
                return;
            }
            if (p.Confirm) SetPlaying(!playing);
            if (p.PadLeft) StepFrame(-1);
            if (p.PadRight) StepFrame(1);
            if (p.PadUp) Faster(1);
            if (p.PadDown) Faster(-1);
            if (p.NextTab) SetCam((Cam)(((int)mode + 1) % 4));
            if (p.PrevTab) SetCam((Cam)(((int)mode + 3) % 4));
            // the left stick shuttles through it, the right one turns the camera, the triggers zoom
            if (Mathf.Abs(p.Left.x) > 0.25f)
            {
                playing = false;
                t += p.Left.x * dt * 1.5f;
            }
            if (p.Right.sqrMagnitude > 0.06f) Turn(new Vector2(p.Right.x, -p.Right.y) * dt * Screen.height * 0.6f);
            if (p.RightTrigger > 0.2f) Zoom(1f - p.RightTrigger * dt);
            if (p.LeftTrigger > 0.2f) Zoom(1f + p.LeftTrigger * dt);
        }

        float X(float time) => bar.x + bar.width * Mathf.InverseLerp(rec.Start, rec.End, time);
        float TimeAt(float x) => Mathf.Lerp(rec.Start, rec.End, Mathf.InverseLerp(bar.x, bar.xMax, x));

        // ------------------------------------------------------------------ layout and drawing

        void Layout()
        {
            Rect safe = Ui.SafeRect();
            float u = Ui.Unit;
            // the bottom row: BACK at the left; speed, set start, set end and save at the right; the transport between
            float rowH = u * 1.45f, y = safe.yMax - u * 2.25f, gap = u * 0.25f;
            float[] w = { 4.2f, 1.5f, 1.5f, 1.9f, 1.5f, 2.3f, 3.4f, 3.4f, 4.8f };
            float need = gap * 10f;
            foreach (float x in w) need += x * u;
            float room = safe.width - u * 1.6f;
            float s = need > room ? room / need : 1f;
            float left = safe.x + u * 0.8f, right = safe.xMax - u * 0.8f;
            rects[(int)Btn.Back] = new Rect(left, y, w[0] * u * s, rowH);
            float rx = right;
            for (int b = (int)Btn.Save; b >= (int)Btn.Speed; b--)
            {
                float bw = w[b] * u * s;
                rects[b] = new Rect(rx - bw, y, bw, rowH);
                rx -= bw + gap * s;
            }
            float tw = (w[1] + w[2] + w[3] + w[4]) * u * s + gap * s * 3f;
            float tx = (rects[(int)Btn.Back].xMax + rx) * 0.5f - tw * 0.5f;
            for (int b = (int)Btn.ToStart; b <= (int)Btn.StepFwd; b++)
            {
                float bw = w[b] * u * s;
                float bh = b == (int)Btn.Play ? rowH : rowH * 0.86f;
                rects[b] = new Rect(tx, y + (rowH - bh) * 0.5f, bw, bh);
                tx += bw + gap * s;
            }
            // the time bar above them
            bar = new Rect(safe.x + u * 0.9f, safe.yMax - u * 3.55f, safe.width - u * 1.8f, u * 0.34f);
            barHit = new Rect(bar.x - u * 0.5f, bar.y - u * 0.75f, bar.width + u, bar.height + u * 1.3f);
            // the cameras, top right
            float cw = u * 3.1f, ch = u * 1.15f, cx = safe.xMax - u * 0.8f - cw * 4f - gap * 3f;
            for (int c = 0; c < 4; c++) rects[(int)Btn.CamGame + c] = new Rect(cx + (cw + gap) * c, safe.y + u * 0.6f, cw, ch);
        }

        void EnsureStyles()
        {
            if (styledFor == Screen.height && title != null) return;
            styledFor = Screen.height;
            float u = Ui.Unit;
            title = Ui.Style(Mathf.RoundToInt(u * 1.5f), TextAnchor.MiddleLeft, FontStyle.Bold);
            big = Ui.Style(Mathf.RoundToInt(u * 1.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            label = Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleLeft, FontStyle.Bold);
            button = Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleCenter, FontStyle.Bold);
            small = Ui.Style(Mathf.RoundToInt(u * 0.48f), TextAnchor.MiddleCenter, FontStyle.Bold);
            smallLeft = Ui.Style(Mathf.RoundToInt(u * 0.48f), TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        void OnGUI()
        {
            if (!Visible) return;
            // saving a clip: nothing on screen, it's being recorded
            if (export != Export.None) return;
            EnsureStyles();
            Layout();
            Rect safe = Ui.SafeRect();
            float u = Ui.Unit;
            if (hideUi)
            {
                float a = 1f - Mathf.Clamp01((Time.unscaledTime - hiddenAt - 1.5f) / 0.5f);
                if (a > 0f)
                    Ui.Text(new Rect(safe.x, safe.yMax - u * 1.2f, safe.width, u * 0.8f),
                        Loc.T(TouchFirst ? "TAP TO SHOW THE CONTROLS" : "CLICK OR PRESS H TO SHOW THE CONTROLS"), small, new Color(1f, 1f, 1f, 0.7f * a));
                DrawToast(safe, u);
                return;
            }

            // a shade behind the controls, top and bottom, so they read over bright concrete
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.5f);
            GUI.DrawTexture(new Rect(0f, safe.yMax - u * 4.6f, Screen.width, Screen.height - (safe.yMax - u * 4.6f)), Ui.White);
            GUI.color = Color.white;
            Ui.Shade(new Rect(0f, 0f, safe.x + u * 16f, safe.y + u * 3.6f), 0.55f);

            // the title, with how far in and how fast
            var head = new Rect(safe.x + u * 0.8f, safe.y + u * 0.45f, u * 12f, u * 1.5f);
            Ui.Text(head, Loc.T("REPLAY"), title, Color.white);
            Ui.Fill(new Rect(head.x, head.yMax + u * 0.02f, u * 2.2f, u * 0.12f), Ui.Accent);
            string hint = Hint();
            Ui.Text(new Rect(head.x, head.yMax + u * 0.25f, Mathf.Max(u * 6f, rects[(int)Btn.CamGame].x - head.x - u), u * 0.6f), hint, smallLeft,
                new Color(1f, 1f, 1f, 0.75f), Ui.Fit(hint, smallLeft, Mathf.Max(u * 6f, rects[(int)Btn.CamGame].x - head.x - u)));

            for (int c = 0; c < 4; c++) Pill(rects[(int)Btn.CamGame + c], Loc.T(CamNames[c]), (int)mode == c);
            DrawBar(u);
            DrawRow(u);
            DrawToast(safe, u);
        }

        static bool TouchFirst => Application.isMobilePlatform || !RawInput.HasMouse;

        string Hint()
        {
            bool touch = TouchFirst;
            if (mode == Cam.Orbit) return Loc.T(touch ? "DRAG TO TURN ROUND · PINCH TO ZOOM" : "DRAG TO TURN ROUND · SCROLL TO ZOOM");
            if (mode == Cam.Tripod) return Loc.T(touch ? "DRAG TO MOVE THE CAMERA · PINCH TO ZOOM" : "DRAG TO MOVE THE CAMERA · SCROLL TO ZOOM");
            return Loc.T(touch ? "DRAG THE BAR TO MOVE THROUGH IT · TAP THE PICTURE TO HIDE THE CONTROLS"
                : "SPACE PLAY · ← → A FRAME · ↑ ↓ SPEED · I / O START / END · C CAMERA · H HIDE · ESC BACK");
        }

        void DrawBar(float u)
        {
            float r = bar.height * 0.5f;
            Ui.Round(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), new Color(0f, 0f, 0f, 0.5f), r + 2f);
            Ui.Round(bar, new Color(1f, 1f, 1f, 0.16f), r);
            float xi = X(inT), xo = X(outT), xt = X(t);
            // the clip, and how far into it
            Ui.Round(new Rect(xi, bar.y, Mathf.Max(bar.height, xo - xi), bar.height), new Color(1f, 1f, 1f, 0.38f), r);
            if (xt > xi) Ui.Round(new Rect(xi, bar.y, Mathf.Max(bar.height, Mathf.Min(xt, xo) - xi), bar.height), new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.9f), r);
            // pops and bails
            float mh = u * 0.32f;
            foreach (Vector2 m in marks)
            {
                float x = X(m.x);
                bool bail = m.y > 0.5f;
                Ui.Fill(new Rect(x - 1f, bar.y - mh - u * 0.08f, Mathf.Max(2f, u * 0.07f), mh),
                    bail ? Ui.BailRed : new Color(1f, 1f, 1f, 0.7f));
            }
            // the clip's ends: white handles
            Handle(xi, u);
            Handle(xo, u);
            // where it is
            float d = u * 0.62f;
            var knob = new Rect(xt - d * 0.5f, bar.center.y - d * 0.5f, d, d);
            Ui.Round(knob, Ui.Accent, d * 0.5f);
            Ui.Ring(knob, Color.white, Mathf.Max(1.5f, u * 0.07f), d * 0.5f);
            // the time, and the clip's length
            string now = Clock(t - rec.Start), len = Clock(outT - inT);
            Ui.Text(new Rect(bar.x, bar.yMax + u * 0.12f, u * 6f, u * 0.55f), now, smallLeft, Color.white);
            string clip = Loc.F("CLIP {0}", len);
            var cr = new Rect(bar.xMax - u * 8f, bar.yMax + u * 0.12f, u * 8f, u * 0.55f);
            GUIStyle st = small;
            TextAnchor keep = st.alignment;
            st.alignment = TextAnchor.MiddleRight;
            Ui.Text(cr, clip, st, new Color(1f, 1f, 1f, 0.8f));
            st.alignment = keep;
        }

        void Handle(float x, float u)
        {
            float w = Mathf.Max(3f, u * 0.16f), h = u * 0.95f;
            Ui.Round(new Rect(x - w * 0.5f, bar.center.y - h * 0.5f, w, h), Color.white, w * 0.5f);
        }

        static string Clock(float s)
        {
            s = Mathf.Max(0f, s);
            int m = Mathf.FloorToInt(s / 60f);
            float r = s - m * 60f;
            return m + ":" + r.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        void DrawRow(float u)
        {
            // BACK: the menu's gold pill
            Rect b = rects[(int)Btn.Back];
            Ui.Round(b, Ui.Accent, b.height * 0.5f);
            string back = "‹  " + Loc.T("BACK");
            Ui.Text(b, back, button, new Color(0.08f, 0.08f, 0.1f), Ui.Fit(back, button, b.width - u * 0.4f) * 1.1f, false);

            IconButton(Btn.ToStart, Icons.ToStart, false);
            IconButton(Btn.StepBack, Icons.StepBack, false);
            IconButton(Btn.Play, playing ? Icons.Pause : Icons.Play, true);
            IconButton(Btn.StepFwd, Icons.StepFwd, false);
            Pill(rects[(int)Btn.Speed], SpeedNames[speed], speed != 0);
            Pill(rects[(int)Btn.SetIn], Loc.T("SET START"), false);
            Pill(rects[(int)Btn.SetOut], Loc.T("SET END"), false);

            // SAVE VIDEO, with REC's red dot
            Rect s = rects[(int)Btn.Save];
            Ui.Pill(s, new Color(0.04f, 0.05f, 0.07f, 0.7f));
            Ui.Ring(s, new Color(1f, 1f, 1f, 0.5f), Mathf.Max(1.5f, u * 0.05f), s.height * 0.3f);
            float d = u * 0.32f;
            Ui.Round(new Rect(s.x + u * 0.42f, s.center.y - d * 0.5f, d, d), new Color(0.9f, 0.15f, 0.12f), d * 0.5f);
            var tr = new Rect(s.x + u * 0.6f, s.y, s.width - u * 0.6f, s.height);
            string save = Loc.T("SAVE VIDEO");
            Ui.Text(tr, save, button, Color.white, Ui.Fit(save, button, tr.width - u * 0.4f));
        }

        // a dark pill, or gold with dark text when it's the one on
        void Pill(Rect r, string text, bool on)
        {
            Ui.Pill(r, on ? new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.92f) : new Color(0.04f, 0.05f, 0.07f, 0.62f));
            Ui.Text(r, text, button, on ? new Color(0.08f, 0.08f, 0.1f) : Color.white, Ui.Fit(text, button, r.width - Ui.Unit * 0.4f), !on);
        }

        void IconButton(Btn b, Texture2D icon, bool gold)
        {
            Rect r = rects[(int)b];
            Ui.Round(r, gold ? Ui.Accent : new Color(0.04f, 0.05f, 0.07f, 0.62f), r.height * 0.5f);
            float s = r.height * 0.62f;
            var ir = new Rect(r.center.x - s * 0.5f, r.center.y - s * 0.5f, s, s);
            GUI.DrawTexture(ir, icon, ScaleMode.ScaleToFit, true, 0f, gold ? new Color(0.08f, 0.08f, 0.1f) : Color.white, 0f, 0f);
        }

        void DrawToast(Rect safe, float u)
        {
            if (toastTimer <= 0f) return;
            float a = Mathf.Clamp01(toastTimer / 0.4f);
            var c = new Color(toastColor.r, toastColor.g, toastColor.b, a);
            float y = safe.y + safe.height * 0.3f;
            Ui.Text(new Rect(safe.x, y, safe.width, u * 1.8f), toastBig.ToUpperInvariant(), big, c);
            if (!string.IsNullOrEmpty(toastSmall))
                Ui.Text(new Rect(safe.x, y + u * 1.7f, safe.width, u * 0.8f), toastSmall.ToUpperInvariant(), button, new Color(1f, 1f, 1f, a));
        }

        /// <summary>The transport's icons, drawn once in white (supersampled for smooth edges).</summary>
        static class Icons
        {
            static Texture2D play, pause, stepBack, stepFwd, toStart;

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
            static void Reset() => play = pause = stepBack = stepFwd = toStart = null;

            static readonly Vector2[] Tri = { new Vector2(0.24f, 0.14f), new Vector2(0.24f, 0.86f), new Vector2(0.86f, 0.5f) };

            public static Texture2D Play => play ??= Make(Tri);
            public static Texture2D Pause => pause ??= Make(Box(0.24f, 0.42f), Box(0.58f, 0.76f));
            public static Texture2D StepFwd => stepFwd ??= Make(Shift(Scale(Tri, 0.78f), -0.06f), Box(0.68f, 0.8f));
            public static Texture2D StepBack => stepBack ??= Make(Mirror(Shift(Scale(Tri, 0.78f), -0.06f)), Mirror(Box(0.68f, 0.8f)));
            public static Texture2D ToStart => toStart ??= Make(Mirror(Shift(Scale(Tri, 0.62f), 0.12f)), Mirror(Shift(Scale(Tri, 0.62f), -0.22f)), Mirror(Box(0.78f, 0.88f)));

            static Vector2[] Box(float x0, float x1) =>
                new[] { new Vector2(x0, 0.18f), new Vector2(x0, 0.82f), new Vector2(x1, 0.82f), new Vector2(x1, 0.18f) };

            static Vector2[] Scale(Vector2[] p, float k)
            {
                var o = new Vector2[p.Length];
                for (int i = 0; i < p.Length; i++) o[i] = new Vector2(0.5f, 0.5f) + (p[i] - new Vector2(0.5f, 0.5f)) * k;
                return o;
            }

            static Vector2[] Shift(Vector2[] p, float dx)
            {
                var o = new Vector2[p.Length];
                for (int i = 0; i < p.Length; i++) o[i] = p[i] + new Vector2(dx, 0f);
                return o;
            }

            static Vector2[] Mirror(Vector2[] p)
            {
                var o = new Vector2[p.Length];
                for (int i = 0; i < p.Length; i++) o[p.Length - 1 - i] = new Vector2(1f - p[i].x, p[i].y);
                return o;
            }

            // convex shapes, filled white, 4×4 samples a pixel
            static Texture2D Make(params Vector2[][] shapes)
            {
                const int N = 64, S = 4;
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < S; sy++)
                            for (int sx = 0; sx < S; sx++)
                            {
                                var q = new Vector2((x + (sx + 0.5f) / S) / N, (y + (sy + 0.5f) / S) / N);
                                foreach (Vector2[] s in shapes)
                                    if (Inside(s, q))
                                    {
                                        hits++;
                                        break;
                                    }
                            }
                        px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * hits / (S * S)));
                    }
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
                };
                tex.SetPixels32(px);
                tex.Apply(false, true);
                return tex;
            }

            // inside a convex polygon, whichever way round its corners go
            static bool Inside(Vector2[] p, Vector2 q)
            {
                int sign = 0;
                for (int i = 0; i < p.Length; i++)
                {
                    Vector2 a = p[i], b = p[(i + 1) % p.Length];
                    float c = (b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x);
                    int s = c > 0f ? 1 : c < 0f ? -1 : 0;
                    if (s == 0) continue;
                    if (sign == 0) sign = s;
                    else if (s != sign) return false;
                }
                return true;
            }
        }
    }
}
