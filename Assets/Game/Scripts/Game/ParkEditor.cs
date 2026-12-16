using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The park editor (Menu → Park editor): build your own spot on the map with ramps, rails, ledges, stairs and
    /// walls (ParkKit), then skate it. A free camera looks down on a cursor in the middle of the screen, where new
    /// pieces go. Drag the ground to move round, pinch to zoom, twist two fingers to turn the view; press a piece to
    /// pick it and drag it to move it (on a 25 cm grid with SNAP on). Buttons turn, raise, lower, copy and delete the
    /// picked piece; UNDO steps back. Pieces sit on whatever is under them (the street, a curb, another piece).
    /// Each map keeps its own park, saved on the phone, and it's there whenever that map is played.
    /// The game is paused while it's open. Mouse and keys work too (see the hint line).
    /// </summary>
    public class ParkEditor : MonoBehaviour
    {
        public const int MaxPieces = 150;
        const int IgnoreLayer = 2;   // "Ignore Raycast": the skater, and a piece while it's being moved
        const int WorldMask = ~(1 << IgnoreLayer);
        const float Grid = 0.25f;

        [Serializable]
        struct PieceSave
        {
            public int k;
            public float x, y, z, r, l;
        }

        [Serializable]
        class ParkSave
        {
            public List<PieceSave> p = new List<PieceSave>();
        }

        enum Drag { None, Pan, Move }

        enum Btn { Menu, Skate, Undo, Snap, Add, TurnL, TurnR, Up, Down, Copy, Delete, Clear, Close, Count }

        public bool Visible { get; private set; }
        public int Count => pieces.Count;

        Game game;
        Transform root;
        int map = -1;
        readonly List<ParkPiece> pieces = new List<ParkPiece>();
        readonly List<string> undo = new List<string>();
        bool snap = true;
        ParkPiece selected, moving;
        bool catalogue, clearArmed;
        int openedFrame;
        string message = "";
        float messageTimer;

        // the view: orbiting the cursor on the ground
        Camera cam;
        Vector3 focus;
        float focusY, viewYaw, distance = 14f, tilt;

        // one finger (or the left mouse button)
        Drag drag;
        int dragId = int.MinValue;
        Vector2 dragStart, dragLast;
        bool dragMoved;
        float planeY;
        Vector3 grabOffset;
        string beforeMove;
        // two fingers
        bool pinching;
        float pinchDist, pinchAngle;
        Vector2 pinchMid;
        bool mouseWasDown, rightWasDown;
        Vector2 rightLast;
        readonly HashSet<int> uiTouches = new HashSet<int>();
        readonly List<TouchPoint> touches = new List<TouchPoint>();

        readonly Rect[] buttons = new Rect[(int)Btn.Count];
        readonly List<Rect> cards = new List<Rect>();
        Rect panel;
        GUIStyle title, small, buttonStyle, cardName, cardAbout;
        int styledFor = -1;

        public void Init(Game g) => game = g;

        // ------------------------------------------------------------------ the park on the map

        /// <summary>Takes down the last map's park and puts up this one's, as it was saved.</summary>
        public void SetMap(int m)
        {
            map = m;
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }
            pieces.Clear();
            undo.Clear();
            selected = null;
            root = new GameObject("Park").transform;
            Restore(PlayerPrefs.GetString(SaveKey, ""));
        }

        string SaveKey => "park" + map;

        string Serialize()
        {
            var s = new ParkSave();
            foreach (ParkPiece p in pieces)
            {
                Vector3 pos = p.transform.position;
                s.p.Add(new PieceSave { k = (int)p.Kind, x = pos.x, y = pos.y, z = pos.z, r = p.transform.eulerAngles.y, l = p.Lift });
            }
            return JsonUtility.ToJson(s);
        }

        void Restore(string json)
        {
            foreach (ParkPiece p in pieces)
            {
                p.gameObject.SetActive(false);
                Destroy(p.gameObject);
            }
            pieces.Clear();
            selected = null;
            if (string.IsNullOrEmpty(json)) return;
            ParkSave s;
            try { s = JsonUtility.FromJson<ParkSave>(json); }
            catch (Exception) { return; }
            if (s?.p == null) return;
            int kinds = Enum.GetValues(typeof(PieceKind)).Length;
            foreach (PieceSave ps in s.p)
            {
                if (ps.k < 0 || ps.k >= kinds || pieces.Count >= MaxPieces) continue;
                ParkPiece p = ParkKit.Build(root, (PieceKind)ps.k);
                p.Lift = ps.l;
                p.transform.SetPositionAndRotation(new Vector3(ps.x, ps.y, ps.z), Quaternion.Euler(0f, ps.r, 0f));
                p.SyncRails();
                pieces.Add(p);
            }
            Physics.SyncTransforms();
        }

        void Save() => PlayerPrefs.SetString(SaveKey, Serialize());

        void PushUndo(string state)
        {
            undo.Add(state);
            if (undo.Count > 60) undo.RemoveAt(0);
        }

        // ------------------------------------------------------------------ opening and closing

        public void Open(Vector3 near, float yaw)
        {
            Visible = true;
            openedFrame = Time.frameCount;
            cam = Camera.main;
            focus = new Vector3(near.x, 0f, near.z);
            focusY = GroundAt(focus.x, focus.z);
            viewYaw = yaw;
            distance = 14f;
            tilt = 0f;
            selected = null;
            catalogue = clearArmed = false;
            drag = Drag.None;
            dragId = int.MinValue;
            pinching = false;
            uiTouches.Clear();
            mouseWasDown = RawInput.MouseHeld(0);
            rightWasDown = RawInput.MouseHeld(1);
            Say(pieces.Count == 0 ? Loc.T("Tap ADD to put down your first piece") : Loc.Count(pieces.Count, "{0} piece here", "{0} pieces here"));
        }

        void Close(bool skate)
        {
            EndDrag();
            Visible = false;
            selected = null;
            catalogue = false;
            Save();
            PlayerPrefs.Save();
            Vector3 at = new Vector3(focus.x, GroundAt(focus.x, focus.z) + 0.08f, focus.z);
            game.CloseParkEditor(skate, at, viewYaw);
        }

        void Say(string text)
        {
            message = text;
            messageTimer = 2.4f;
        }

        // ------------------------------------------------------------------ the world under the cursor

        Vector3 Focus => new Vector3(focus.x, focusY, focus.z);

        static float GroundAt(float x, float z)
        {
            return Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out RaycastHit hit, 250f, WorldMask, QueryTriggerInteraction.Ignore)
                ? hit.point.y : 0f;
        }

        // The piece sits on whatever is under its middle (not itself), raised by its lift.
        void Place(ParkPiece p, float x, float z)
        {
            int keep = p.gameObject.layer;
            p.SetLayer(IgnoreLayer);
            Physics.SyncTransforms();
            float y = GroundAt(x, z) + p.Lift;
            if (keep != IgnoreLayer) p.SetLayer(keep);
            p.transform.position = new Vector3(x, y, z);
            p.SyncRails();
            Physics.SyncTransforms();
        }

        float Snapped(float v) => snap ? Mathf.Round(v / Grid) * Grid : v;

        Ray PointerRay(Vector2 screen) => cam.ScreenPointToRay(screen);

        bool RayToPlane(Vector2 screen, float y, out Vector3 point)
        {
            Ray r = PointerRay(screen);
            point = Vector3.zero;
            if (Mathf.Abs(r.direction.y) < 1e-4f) return false;
            float t = (y - r.origin.y) / r.direction.y;
            if (t <= 0f) return false;
            point = r.origin + r.direction * t;
            return true;
        }

        ParkPiece PickAt(Vector2 screen)
        {
            Physics.SyncTransforms();
            if (!Physics.Raycast(PointerRay(screen), out RaycastHit hit, 500f, WorldMask, QueryTriggerInteraction.Ignore)) return null;
            // only the park's own pieces (the spots' extra pieces are part of the map)
            ParkPiece p = hit.collider.GetComponentInParent<ParkPiece>();
            return p != null && pieces.Contains(p) ? p : null;
        }

        // ------------------------------------------------------------------ what the buttons do

        void Press(Btn b)
        {
            if (b != Btn.Clear) clearArmed = false;
            switch (b)
            {
                case Btn.Menu: Close(false); break;
                case Btn.Skate: Close(true); break;
                case Btn.Undo: Undo(); break;
                case Btn.Snap:
                    snap = !snap;
                    Say(Loc.T(snap ? "Snap on: 25 cm grid, 15° turns" : "Snap off: free placing, 5° turns"));
                    break;
                case Btn.Add: catalogue = !catalogue; break;
                case Btn.TurnL: Turn(-1); break;
                case Btn.TurnR: Turn(1); break;
                case Btn.Up: Lift(0.1f); break;
                case Btn.Down: Lift(-0.1f); break;
                case Btn.Copy: Copy(); break;
                case Btn.Delete: Delete(); break;
                case Btn.Clear:
                    if (pieces.Count == 0) break;
                    if (!clearArmed)
                    {
                        clearArmed = true;
                        Say(Loc.T("Tap CLEAR PARK again to take everything away"));
                        break;
                    }
                    clearArmed = false;
                    PushUndo(Serialize());
                    Restore("");
                    Save();
                    catalogue = false;
                    Say(Loc.T("Park cleared (UNDO brings it back)"));
                    break;
                case Btn.Close: catalogue = false; break;
            }
        }

        void Add(PieceKind kind)
        {
            catalogue = false;
            if (pieces.Count >= MaxPieces)
            {
                Say(Loc.F("That's the most pieces a park can have ({0})", MaxPieces));
                return;
            }
            PushUndo(Serialize());
            ParkPiece p = ParkKit.Build(root, kind);
            float yaw = snap ? Mathf.Round(viewYaw / 15f) * 15f : viewYaw;
            p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            PlaceFree(p, focus);
            pieces.Add(p);
            selected = p;
            Save();
            Say(Loc.F("{0}: drag it to move it", Loc.T(ParkKit.Catalogue[(int)kind].Name)));
        }

        // A new piece goes on clear ground: at start if nothing of the park is there, else the nearest free place
        // round it (so adding twice doesn't stack one piece on the other; dragging one onto another still does).
        void PlaceFree(ParkPiece p, Vector3 start)
        {
            Quaternion q = Quaternion.Euler(0f, viewYaw, 0f);
            Vector3 right = q * Vector3.right, fwd = q * Vector3.forward;
            Place(p, Snapped(start.x), Snapped(start.z));
            Bounds own = p.WorldBounds();
            float step = Mathf.Max(1f, Mathf.Min(own.size.x, own.size.z) * 0.5f);
            for (int ring = 1; ring <= 8 && Overlaps(p); ring++)
            {
                bool found = false;
                // round the ring, nearest first: right, left, ahead, behind, then the rest
                for (int j = 0; j <= ring && !found; j++)
                    for (int sj = 1; sj >= -1 && !found; sj -= 2)
                        for (int side = 0; side < 4 && !found; side++)
                        {
                            int a = (side & 1) == 0 ? ring : -ring, b = sj * j;
                            Vector2 o = side < 2 ? new Vector2(a, b) : new Vector2(b, a);
                            Vector3 at = start + (right * o.x + fwd * o.y) * step;
                            Place(p, Snapped(at.x), Snapped(at.z));
                            found = !Overlaps(p);
                        }
                if (found) return;
            }
            if (Overlaps(p)) Place(p, Snapped(start.x), Snapped(start.z));   // nowhere free near: back where it was asked for
        }

        bool Overlaps(ParkPiece p)
        {
            Bounds b = p.WorldBounds();
            b.Expand(-0.1f);
            foreach (ParkPiece o in pieces)
                if (o != p && o != null && b.Intersects(o.WorldBounds())) return true;
            return false;
        }

        void Turn(int dir)
        {
            if (selected == null) return;
            PushUndo(Serialize());
            float step = snap ? 15f : 5f;
            float yaw = selected.transform.eulerAngles.y + dir * step;
            if (snap) yaw = Mathf.Round(yaw / step) * step;
            selected.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 pos = selected.transform.position;
            Place(selected, pos.x, pos.z);
            Save();
        }

        void Lift(float d)
        {
            if (selected == null) return;
            PushUndo(Serialize());
            selected.Lift = Mathf.Clamp(Mathf.Round((selected.Lift + d) * 10f) / 10f, -1.5f, 3f);
            Vector3 pos = selected.transform.position;
            Place(selected, pos.x, pos.z);
            Save();
            Say(selected.Lift == 0f ? Loc.T("On the ground")
                : Loc.F(selected.Lift > 0f ? "Raised {0} m" : "Sunk {0} m", Mathf.Abs(selected.Lift).ToString("0.0")));
        }

        void Copy()
        {
            if (selected == null) return;
            if (pieces.Count >= MaxPieces)
            {
                Say(Loc.F("That's the most pieces a park can have ({0})", MaxPieces));
                return;
            }
            PushUndo(Serialize());
            // beside the original, to the right as you look at it
            Bounds b = selected.WorldBounds();
            Vector3 right = Quaternion.Euler(0f, viewYaw, 0f) * Vector3.right;
            float across = Mathf.Abs(right.x) * b.size.x + Mathf.Abs(right.z) * b.size.z + 0.5f;
            Vector3 pos = selected.transform.position + right * across;
            ParkPiece p = ParkKit.Build(root, selected.Kind);
            p.Lift = selected.Lift;
            p.transform.rotation = selected.transform.rotation;
            PlaceFree(p, pos);
            pieces.Add(p);
            selected = p;
            Save();
        }

        void Delete()
        {
            if (selected == null) return;
            PushUndo(Serialize());
            pieces.Remove(selected);
            selected.gameObject.SetActive(false);
            Destroy(selected.gameObject);
            selected = null;
            Save();
        }

        void Undo()
        {
            if (undo.Count == 0)
            {
                Say(Loc.T("Nothing to undo"));
                return;
            }
            string s = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            Restore(s);
            Save();
            Say(Loc.T("Undone"));
        }

        // ------------------------------------------------------------------ input

        void Update()
        {
            if (!Visible) return;
            messageTimer -= Time.unscaledDeltaTime;
            if (Time.frameCount == openedFrame) return;   // the press that opened it
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Layout();

            RawInput.GetTouches(touches);
            if (touches.Count > 0) Touches();
            else if (RawInput.HasMouse) Mouse();
            if (!Visible) return;   // a button closed it
            Keys();
            if (!Visible) return;
            Pad();
            if (!Visible) return;

            focus.x = Mathf.Clamp(focus.x, -260f, 260f);
            focus.z = Mathf.Clamp(focus.z, -260f, 260f);
            distance = Mathf.Clamp(distance, 4f, 80f);
            // the cursor follows the ground's height (onto a curb, up the hill)
            focusY = Mathf.Lerp(focusY, GroundAt(focus.x, focus.z), Mathf.Clamp01(Time.unscaledDeltaTime * 8f));
        }

        void LateUpdate()
        {
            if (!Visible || cam == null) return;
            // further out looks further down: close up it's a skater's eye view, far out it's a plan
            float pitch = Mathf.Clamp(Mathf.Lerp(30f, 68f, Mathf.InverseLerp(5f, 60f, distance)) + tilt, 12f, 88f);
            Quaternion rot = Quaternion.Euler(pitch, viewYaw, 0f);
            cam.transform.SetPositionAndRotation(Focus + rot * Vector3.back * distance, rot);
            cam.fieldOfView = 55f;
        }

        void Touches()
        {
            // fingers that started on a button do nothing else
            var free = new List<TouchPoint>();
            foreach (TouchPoint t in touches)
            {
                if (t.Began && !uiTouches.Contains(t.Id) && HitUi(t.Pos))
                {
                    uiTouches.Add(t.Id);
                    if (!Visible) return;
                }
                if (uiTouches.Contains(t.Id))
                {
                    if (t.Ended) uiTouches.Remove(t.Id);
                    continue;
                }
                if (!t.Ended) free.Add(t);
                else if (t.Id == dragId) PointerUp();
            }

            if (free.Count >= 2)
            {
                Vector2 a = free[0].Pos, b = free[1].Pos;
                float dist = Mathf.Max(1f, (a - b).magnitude), angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                Vector2 mid = (a + b) * 0.5f;
                if (!pinching)
                {
                    EndDrag();
                    pinching = true;
                }
                else
                {
                    distance *= pinchDist / dist;
                    viewYaw += Mathf.DeltaAngle(pinchAngle, angle);
                    Pan(mid - pinchMid);
                }
                pinchDist = dist;
                pinchAngle = angle;
                pinchMid = mid;
                return;
            }
            pinching = false;
            if (free.Count == 1)
            {
                TouchPoint t = free[0];
                if (dragId == int.MinValue)
                {
                    // a finger left on after a pinch carries on as a pan
                    if (t.Began) PointerDown(t.Id, t.Pos);
                    else
                    {
                        dragId = t.Id;
                        drag = Drag.Pan;
                        dragStart = dragLast = t.Pos;
                        dragMoved = true;
                    }
                }
                else if (t.Id == dragId) PointerHeld(t.Pos);
            }
        }

        void Mouse()
        {
            Vector2 m = RawInput.MousePosition;
            bool down = RawInput.MouseHeld(0);
            if (down && !mouseWasDown)
            {
                if (!HitUi(m)) PointerDown(-1, m);
                if (!Visible) return;
            }
            else if (down && dragId == -1) PointerHeld(m);
            else if (!down && mouseWasDown && dragId == -1) PointerUp();
            mouseWasDown = down;

            // right button: turn and tip the view
            bool right = RawInput.MouseHeld(1);
            if (right && rightWasDown)
            {
                Vector2 d = m - rightLast;
                viewYaw += d.x * 0.25f;
                tilt = Mathf.Clamp(tilt - d.y * 0.15f, -25f, 25f);
            }
            rightWasDown = right;
            rightLast = m;
            float wheel = RawInput.Scroll;
            if (Mathf.Abs(wheel) > 0.01f) distance *= Mathf.Pow(0.85f, wheel);
        }

        void Keys()
        {
            if (!RawInput.HasKeyboard) return;
            float dt = Time.unscaledDeltaTime;
            Vector2 move = Vector2.zero;
            if (RawInput.Held(Key2.W)) move.y += 1f;
            if (RawInput.Held(Key2.S)) move.y -= 1f;
            if (RawInput.Held(Key2.D)) move.x += 1f;
            if (RawInput.Held(Key2.A)) move.x -= 1f;
            if (move != Vector2.zero) Walk(move * (distance * 0.9f * dt));
            if (RawInput.Held(Key2.Left)) viewYaw -= 90f * dt;
            if (RawInput.Held(Key2.Right)) viewYaw += 90f * dt;
            if (RawInput.Held(Key2.Up)) distance *= Mathf.Pow(0.4f, dt);
            if (RawInput.Held(Key2.Down)) distance /= Mathf.Pow(0.4f, dt);

            if (RawInput.Pressed(Key2.Escape))
            {
                if (catalogue) catalogue = false;
                else Close(false);
                return;
            }
            if (RawInput.Pressed(Key2.Enter)) { Close(true); return; }
            if (RawInput.Pressed(Key2.Tab)) Press(Btn.Add);
            if (RawInput.Pressed(Key2.Z)) Press(Btn.Undo);
            if (RawInput.Pressed(Key2.G)) Press(Btn.Snap);
            if (RawInput.Pressed(Key2.Q)) Press(Btn.TurnL);
            if (RawInput.Pressed(Key2.E)) Press(Btn.TurnR);
            if (RawInput.Pressed(Key2.R)) Press(Btn.Up);
            if (RawInput.Pressed(Key2.F)) Press(Btn.Down);
            if (RawInput.Pressed(Key2.C)) Press(Btn.Copy);
            if (RawInput.Pressed(Key2.X) || RawInput.Pressed(Key2.Delete) || RawInput.Pressed(Key2.Backspace)) Press(Btn.Delete);
        }

        void Pad()
        {
            RawInput.PadState p = RawInput.Pad();
            if (!p.Present) return;
            float dt = Time.unscaledDeltaTime;
            if (p.Left.sqrMagnitude > 0.04f) Walk(p.Left * (distance * 0.9f * dt));
            if (Mathf.Abs(p.Right.x) > 0.2f) viewYaw += p.Right.x * 90f * dt;
            if (Mathf.Abs(p.Right.y) > 0.2f) distance *= Mathf.Pow(0.4f, p.Right.y * dt);
            if (p.Cancel)
            {
                if (catalogue) catalogue = false;
                else Close(false);
            }
        }

        // A tap or click on a button or the catalogue. True if it was one (or the catalogue swallowed it).
        bool HitUi(Vector2 screen)
        {
            Vector2 gui = new Vector2(screen.x, Screen.height - screen.y);
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i].width > 0f && buttons[i].Contains(gui))
                {
                    Press((Btn)i);
                    return true;
                }
            if (!catalogue) return false;
            for (int i = 0; i < cards.Count; i++)
                if (cards[i].Contains(gui))
                {
                    Add((PieceKind)i);
                    return true;
                }
            // anywhere else closes the catalogue
            if (!panel.Contains(gui)) catalogue = false;
            return true;
        }

        void PointerDown(int id, Vector2 pos)
        {
            dragId = id;
            dragStart = dragLast = pos;
            dragMoved = false;
            ParkPiece hit = PickAt(pos);
            if (hit != null)
            {
                selected = moving = hit;
                drag = Drag.Move;
                beforeMove = Serialize();
                planeY = hit.transform.position.y;
                Vector3 pos3 = hit.transform.position;
                grabOffset = RayToPlane(pos, planeY, out Vector3 p) ? new Vector3(pos3.x - p.x, 0f, pos3.z - p.z) : Vector3.zero;
                hit.SetLayer(IgnoreLayer);
            }
            else drag = Drag.Pan;
        }

        void PointerHeld(Vector2 pos)
        {
            Vector2 delta = pos - dragLast;
            dragLast = pos;
            if (!dragMoved && (pos - dragStart).magnitude > Screen.height * 0.012f) dragMoved = true;
            if (!dragMoved) return;
            if (drag == Drag.Pan) Pan(delta);
            else if (drag == Drag.Move && moving != null && RayToPlane(pos, planeY, out Vector3 p))
                Place(moving, Snapped(p.x + grabOffset.x), Snapped(p.z + grabOffset.z));
        }

        void PointerUp()
        {
            // a tap on the ground lets go of the picked piece
            if (drag == Drag.Pan && !dragMoved) selected = null;
            EndDrag();
        }

        void EndDrag()
        {
            // (the piece being dragged, even if another finger has since copied or picked another one)
            if (drag == Drag.Move && moving != null)
            {
                moving.SetLayer(0);
                if (dragMoved)
                {
                    PushUndo(beforeMove);
                    Save();
                }
            }
            drag = Drag.None;
            dragId = int.MinValue;
            moving = null;
        }

        // Dragging the ground: the world follows the finger.
        void Pan(Vector2 screenDelta)
        {
            float perPixel = distance * 1.4f / Mathf.Max(1f, Screen.height);
            Walk(-screenDelta * perPixel);
        }

        // Moves the cursor across the ground, relative to the view (x right, y away from you).
        void Walk(Vector2 d)
        {
            Quaternion q = Quaternion.Euler(0f, viewYaw, 0f);
            focus += q * new Vector3(d.x, 0f, d.y);
        }

        // ------------------------------------------------------------------ drawing

        void Layout()
        {
            for (int i = 0; i < buttons.Length; i++) buttons[i] = Rect.zero;
            cards.Clear();
            Rect safe = FlickCity.Ui.SafeRect();
            float u = FlickCity.Ui.Unit, h = u * 1.25f, gap = u * 0.25f;

            float x = safe.xMax - gap * 1.6f, y = safe.y + gap * 1.6f;
            Place(Btn.Menu, ref x, y, u * 2.6f, h, gap);
            Place(Btn.Skate, ref x, y, u * 2.6f, h, gap);
            Place(Btn.Undo, ref x, y, u * 2.4f, h, gap);
            Place(Btn.Snap, ref x, y, u * 3.4f, h, gap);

            float bh = u * 1.5f, by = safe.yMax - bh - u * 0.5f;
            buttons[(int)Btn.Add] = new Rect(safe.x + u * 0.6f, by, u * 3.6f, bh);
            if (catalogue)
            {
                float w = Mathf.Min(safe.width - u * 2f, u * 34f);
                panel = new Rect(safe.center.x - w * 0.5f, safe.y + u * 2.3f, w, safe.yMax - u * 2.6f - (safe.y + u * 2.3f));
                const int cols = 4;
                int rows = Mathf.CeilToInt(ParkKit.Catalogue.Length / (float)cols);
                float top = panel.y + u * 1.5f, bottom = panel.yMax - u * 1.8f;
                float cw = (panel.width - u * 0.8f) / cols, ch = (bottom - top) / rows;
                for (int i = 0; i < ParkKit.Catalogue.Length; i++)
                    cards.Add(new Rect(panel.x + u * 0.4f + cw * (i % cols), top + ch * (i / cols), cw - u * 0.2f, ch - u * 0.2f));
                buttons[(int)Btn.Clear] = new Rect(panel.x + u * 0.4f, panel.yMax - u * 1.5f, u * 4.6f, u * 1.15f);
                buttons[(int)Btn.Close] = new Rect(panel.xMax - u * 3.4f, panel.yMax - u * 1.5f, u * 3f, u * 1.15f);
            }
            else if (selected != null)
            {
                float rx = safe.xMax - gap * 1.6f;
                Place(Btn.Delete, ref rx, by, u * 2.9f, bh, gap);
                Place(Btn.Copy, ref rx, by, u * 2.5f, bh, gap);
                Place(Btn.Down, ref rx, by, u * 2.5f, bh, gap);
                Place(Btn.Up, ref rx, by, u * 2.1f, bh, gap);
                Place(Btn.TurnR, ref rx, by, u * 2.9f, bh, gap);
                Place(Btn.TurnL, ref rx, by, u * 2.9f, bh, gap);
            }
        }

        void Place(Btn b, ref float right, float y, float w, float h, float gap)
        {
            buttons[(int)b] = new Rect(right - w, y, w, h);
            right -= w + gap;
        }

        void EnsureStyles()
        {
            if (styledFor == Screen.height && title != null) return;
            styledFor = Screen.height;
            float u = FlickCity.Ui.Unit;
            title = FlickCity.Ui.Style(Mathf.RoundToInt(u * 1.2f), TextAnchor.MiddleLeft, FontStyle.Bold);
            small = FlickCity.Ui.Style(Mathf.RoundToInt(u * 0.5f), TextAnchor.MiddleLeft, FontStyle.Bold);
            buttonStyle = FlickCity.Ui.Style(Mathf.RoundToInt(u * 0.62f), TextAnchor.MiddleCenter, FontStyle.Bold);
            cardName = FlickCity.Ui.Style(Mathf.RoundToInt(u * 0.7f), TextAnchor.UpperLeft, FontStyle.Bold);
            cardAbout = FlickCity.Ui.Style(Mathf.RoundToInt(u * 0.46f), TextAnchor.UpperLeft, FontStyle.Normal);
            cardAbout.wordWrap = true;
        }

        void OnGUI()
        {
            if (!Visible || cam == null) return;
            EnsureStyles();
            Layout();
            Rect safe = FlickCity.Ui.SafeRect();
            float u = FlickCity.Ui.Unit;

            DrawCursor(u);
            if (selected != null) DrawSelection(u);

            // top left: what this is, and how full the park is
            float x = safe.x + u * 0.6f, y = safe.y + u * 0.35f;
            FlickCity.Ui.Text(new Rect(x, y, u * 14f, u * 1.3f), Loc.T("PARK EDITOR"), title, Color.white);
            FlickCity.Ui.Fill(new Rect(x, y + u * 1.3f, u * 2.2f, u * 0.12f), FlickCity.Ui.Accent);
            FlickCity.Ui.Text(new Rect(x + u * 2.5f, y + u * 1.05f, u * 14f, u * 0.6f),
                Loc.T(Game.MapNames[Mathf.Clamp(map, 0, Game.MapNames.Length - 1)]).ToUpperInvariant() + "  ·  " + Loc.F("{0} / {1} PIECES", pieces.Count, MaxPieces),
                small, FlickCity.Ui.Accent);
            // Settings → Show FPS: under the piece count, to see what a big park costs
            FlickCity.FrameRate.Draw(new Rect(x + u * 2.5f, y + u * 1.65f, u * 14f, u * 0.55f), small, 0.85f);

            DrawButton(Btn.Menu, Loc.T("MENU"));
            DrawButton(Btn.Skate, Loc.T("SKATE", "park"), true);
            DrawButton(Btn.Undo, Loc.T("UNDO"));
            DrawButton(Btn.Snap, Loc.T(snap ? "SNAP ON" : "SNAP OFF"), snap);
            DrawButton(Btn.Add, Loc.T("ADD") + (catalogue ? " ×" : " +"), !catalogue);
            if (selected != null && !catalogue)
            {
                DrawButton(Btn.TurnL, "‹ " + Loc.T("TURN"));
                DrawButton(Btn.TurnR, Loc.T("TURN") + " ›");
                DrawButton(Btn.Up, Loc.T("UP"));
                DrawButton(Btn.Down, Loc.T("DOWN"));
                DrawButton(Btn.Copy, Loc.T("COPY"));
                DrawButton(Btn.Delete, Loc.T("DELETE"));
            }
            if (catalogue) DrawCatalogue(u);

            // a message in the middle, or how it works along the bottom
            if (messageTimer > 0f && !catalogue)
            {
                float a = Mathf.Clamp01(messageTimer / 0.4f);
                buttonStyle.alignment = TextAnchor.MiddleCenter;
                FlickCity.Ui.Text(new Rect(safe.x, safe.y + u * 2.6f, safe.width, u), message.ToUpperInvariant(), buttonStyle, new Color(1f, 1f, 1f, a));
            }
            if (!catalogue)
            {
                bool keys = RawInput.HasKeyboard && !Application.isMobilePlatform;
                string hint = Loc.T(keys
                    ? "WASD MOVE · RIGHT DRAG / ARROWS TURN · WHEEL ZOOM · CLICK A PIECE, DRAG IT · Q/E TURN · R/F UP/DOWN · C COPY · X DELETE · Z UNDO · ENTER SKATE"
                    : "DRAG THE GROUND TO MOVE · PINCH TO ZOOM · TWIST TO TURN · PRESS A PIECE AND DRAG IT");
                var hr = new Rect(safe.x + u * 4.6f, safe.yMax - u * (selected != null ? 2.75f : 1.45f), safe.width - u * 5.2f, u * 0.7f);
                small.alignment = selected != null ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                float need = small.CalcSize(new GUIContent(hint)).x * FlickCity.Ui.Condense;
                FlickCity.Ui.Text(hr, hint, small, new Color(1f, 1f, 1f, 0.6f), Mathf.Min(1f, hr.width / Mathf.Max(1f, need)));
                small.alignment = TextAnchor.MiddleLeft;
            }
        }

        // where new pieces go: a gold cross on the ground in the middle
        void DrawCursor(float u)
        {
            Vector3 s = cam.WorldToScreenPoint(Focus);
            if (s.z <= 0f) return;
            Vector2 g = new Vector2(s.x, Screen.height - s.y);
            float len = u * 0.45f, th = Mathf.Max(2f, u * 0.08f);
            Color c = new Color(FlickCity.Ui.Accent.r, FlickCity.Ui.Accent.g, FlickCity.Ui.Accent.b, 0.85f);
            FlickCity.Ui.Fill(new Rect(g.x - len, g.y - th * 0.5f, len * 2f, th), c);
            FlickCity.Ui.Fill(new Rect(g.x - th * 0.5f, g.y - len, th, len * 2f), c);
        }

        // the picked piece: a gold frame round it and its name over it
        void DrawSelection(float u)
        {
            Bounds b = selected.WorldBounds();
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 s = cam.WorldToScreenPoint(corner);
                if (s.z <= 0f) return;
                Vector2 g = new Vector2(s.x, Screen.height - s.y);
                min = Vector2.Min(min, g);
                max = Vector2.Max(max, g);
            }
            float th = Mathf.Max(2f, u * 0.07f);
            Color c = FlickCity.Ui.Accent;
            FlickCity.Ui.Fill(new Rect(min.x, min.y, max.x - min.x, th), c);
            FlickCity.Ui.Fill(new Rect(min.x, max.y - th, max.x - min.x, th), c);
            FlickCity.Ui.Fill(new Rect(min.x, min.y, th, max.y - min.y), c);
            FlickCity.Ui.Fill(new Rect(max.x - th, min.y, th, max.y - min.y), c);
            buttonStyle.alignment = TextAnchor.MiddleCenter;
            FlickCity.Ui.Text(new Rect(min.x - u * 4f, min.y - u * 0.9f, max.x - min.x + u * 8f, u * 0.8f),
                Loc.T(ParkKit.Catalogue[(int)selected.Kind].Name).ToUpperInvariant(), buttonStyle, c);
        }

        void DrawCatalogue(float u)
        {
            FlickCity.Ui.Pill(panel, new Color(0.02f, 0.03f, 0.05f, 0.88f));
            FlickCity.Ui.Text(new Rect(panel.x + u * 0.5f, panel.y + u * 0.2f, panel.width, u * 1.1f), Loc.T("ADD A PIECE"), title, Color.white, 0.8f);
            for (int i = 0; i < cards.Count; i++)
            {
                Rect r = cards[i];
                FlickCity.Ui.Pill(r, new Color(1f, 1f, 1f, 0.08f));
                FlickCity.Ui.Fill(new Rect(r.x + u * 0.25f, r.y + u * 0.25f, u * 0.12f, r.height - u * 0.5f), FlickCity.Ui.Accent);
                string name = Loc.T(ParkKit.Catalogue[i].Name).ToUpperInvariant();
                float tw = r.width - u * 0.7f;
                float need = cardName.CalcSize(new GUIContent(name)).x * FlickCity.Ui.Condense;
                FlickCity.Ui.Text(new Rect(r.x + u * 0.55f, r.y + u * 0.15f, tw, u * 0.9f), name, cardName, Color.white, Mathf.Min(1f, tw / Mathf.Max(1f, need)));
                GUI.color = new Color(1f, 1f, 1f, 0.7f);
                FlickCity.Ui.Label(new Rect(r.x + u * 0.55f, r.y + u * 0.95f, tw, r.height - u * 1f), Loc.T(ParkKit.Catalogue[i].About), cardAbout);
                GUI.color = Color.white;
            }
            DrawButton(Btn.Clear, Loc.T(clearArmed ? "TAP AGAIN" : "CLEAR PARK"), false, clearArmed);
            DrawButton(Btn.Close, Loc.T("CLOSE"));
        }

        void DrawButton(Btn b, string text, bool gold = false, bool red = false)
        {
            Rect r = buttons[(int)b];
            if (r.width <= 0f) return;
            Color fill = red ? new Color(FlickCity.Ui.BailRed.r, FlickCity.Ui.BailRed.g, FlickCity.Ui.BailRed.b, 0.9f)
                : gold ? new Color(FlickCity.Ui.Accent.r, FlickCity.Ui.Accent.g, FlickCity.Ui.Accent.b, 0.92f)
                : new Color(0.04f, 0.05f, 0.07f, 0.62f);
            FlickCity.Ui.Pill(r, fill);
            buttonStyle.alignment = TextAnchor.MiddleCenter;
            FlickCity.Ui.Text(r, text, buttonStyle, gold ? new Color(0.08f, 0.08f, 0.1f) : Color.white,
                FlickCity.Ui.Fit(text, buttonStyle, r.width * 0.9f), !gold);
        }
    }
}
