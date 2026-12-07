using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The "Skater" screen: change the rider (body, skin, face, hair, stance), the clothes and the board.
    /// The game pauses, the skater stands beside the board and the camera circles them (drag to turn).
    /// Drawn with IMGUI; taps and clicks are read directly, like the HUD's buttons, so it works the same
    /// with a finger, a mouse, the keyboard (arrows, Q/E, R, Esc) or a controller (d-pad, bumpers, B).
    /// </summary>
    public class CustomizeMenu : MonoBehaviour
    {
        public bool Visible { get; private set; }
        public event Action Closed;

        // Where the camera looks (SkaterRig.FocusPoint): whole body, head, top, legs, shoes, board.
        const int Full = 0, FHead = 1, FTop = 2, FLegs = 3, FShoes = 4, FBoard = 5;

        class Row
        {
            public string Label;
            public int Focus;
            public int Count;
            public Func<SkaterLook, int> Get;
            public Action<SkaterLook, int> Set;
            public Func<int, string> Name;
            public Func<int, Color> Swatch;          // null: no colour chip
            public Func<SkaterLook, bool> Shown;     // null: always
            public Func<SkaterLook, string> Tip;     // null: no note when it changes
            public bool Stance;
        }

        static readonly string[] TabNames = { "Rider", "Clothes", "Board" };

        Skater skater;
        SkateCamera cam;
        SkaterLook look;
        List<Row>[] tabs;
        readonly List<Row> rows = new List<Row>();   // the current tab's visible rows
        int tab, selected, openedFrame;
        float stanceTimer, toastTimer;
        string toast = "";

        // layout (GUI space, y down)
        Rect panel, randomRect, doneRect, noteRect;
        readonly Rect[] tabRects = new Rect[3];
        readonly List<Rect> rowLeft = new List<Rect>(), rowMid = new List<Rect>(), rowRight = new List<Rect>(), rowAll = new List<Rect>();
        float rowH;

        // input
        readonly List<TouchPoint> touches = new List<TouchPoint>();
        int dragId = -1;
        float dragX, mouseX;
        bool mouseDrag;

        GUIStyle label, value, button, tabStyle, small;
        int styledFor = -1;
        Texture2D white;

        public void Init(Skater s, SkateCamera c, SkaterLook l)
        {
            skater = s;
            cam = c;
            look = l;
            BuildRows();
        }

        public void Open()
        {
            Visible = true;
            openedFrame = Time.frameCount;
            skater.EnterShowroom();
            cam.showroom = true;
            cam.Snap();
            SelectTab(tab);
        }

        public void Close()
        {
            if (!Visible) return;
            Visible = false;
            look.Save();
            stanceTimer = 0f;
            skater.ExitShowroom();
            cam.showroom = false;
            cam.Snap();
            Closed?.Invoke();
        }

        // ------------------------------------------------------------------ the options

        static Row Pick(string label, int focus, string[] names, Func<SkaterLook, int> get, Action<SkaterLook, int> set,
            Func<SkaterLook, bool> shown = null)
        {
            return new Row { Label = label, Focus = focus, Count = names.Length, Get = get, Set = set, Name = i => names[i], Shown = shown };
        }

        static Row Colour(string label, int focus, Wardrobe.Swatch[] list, Func<SkaterLook, int> get, Action<SkaterLook, int> set,
            Func<SkaterLook, bool> shown = null)
        {
            return new Row
            {
                Label = label, Focus = focus, Count = list.Length, Get = get, Set = set, Name = i => list[i].Name,
                Swatch = i => list[i].Color, Shown = shown,
            };
        }

        void BuildRows()
        {
            Wardrobe.Swatch[] cols = Wardrobe.Colors;
            // a real person comes as they are: the body, face and clothes rows are for building your own
            Func<SkaterLook, bool> own = l => l.Person == 0;
            var rider = new List<Row>
            {
                Pick("Person", Full, Wardrobe.People, l => l.Person, (l, i) => l.Person = i),
                Pick("Body", Full, Wardrobe.Bodies, l => l.Body, (l, i) => l.Body = i, own),
                Pick("Height", Full, Wardrobe.Heights, l => l.Height, (l, i) => l.Height = i),
                Pick("Build", Full, Wardrobe.Builds, l => l.Build, (l, i) => l.Build = i, own),
                Colour("Skin", FHead, Wardrobe.SkinTones, l => l.Skin, (l, i) => l.Skin = i, own),
                Colour("Eyes", FHead, Wardrobe.EyeColors, l => l.Eyes, (l, i) => l.Eyes = i, own),
                Pick("Hair", FHead, Wardrobe.HairStyles, l => l.Hair, (l, i) => l.Hair = i, own),
                Colour("Hair colour", FHead, Wardrobe.HairColors, l => l.HairColor, (l, i) => l.HairColor = i, own),
                Pick("Facial hair", FHead, Wardrobe.FacialHair, l => l.FacialHair, (l, i) => l.FacialHair = i, l => l.Person == 0 && !l.Female),
                new Row
                {
                    Label = "Stance", Focus = Full, Count = Wardrobe.Stances.Length, Get = l => l.Stance, Set = (l, i) => l.Stance = i,
                    Name = i => Loc.T(i == 0 ? "Regular · left foot fwd" : "Goofy · right foot fwd"), Stance = true,
                },
                // named by the foot itself, since that's the foot that pushes riding switch or fakie too
                new Row
                {
                    Label = "Push with", Focus = Full, Count = Wardrobe.PushFeet.Length, Get = l => l.Push, Set = (l, i) => l.Push = i,
                    Name = i => Loc.T(look.Goofy != (i == 1) ? "Left foot" : "Right foot") + (i == 1 ? " · " + Loc.T("mongo") : ""),
                    Tip = l => Loc.T(l.PushesLeft ? "You push with your left foot, riding switch and fakie too."
                        : "You push with your right foot, riding switch and fakie too."),
                },
            };
            var clothes = new List<Row>
            {
                Pick("Headwear", FHead, Wardrobe.Headwear, l => l.Headwear, (l, i) => l.Headwear = i, own),
                Colour("Hat colour", FHead, cols, l => l.HatColor, (l, i) => l.HatColor = i, l => l.Person == 0 && l.Headwear != 0),
                Pick("Top", FTop, Wardrobe.Tops, l => l.Top, (l, i) => l.Top = i, own),
                Colour("Top colour", FTop, cols, l => l.TopColor, (l, i) => l.TopColor = i, own),
                Colour("Trim colour", FTop, cols, l => l.TopAccent, (l, i) => l.TopAccent = i, own),
                Pick("Bottoms", FLegs, Wardrobe.Bottoms, l => l.Bottom, (l, i) => l.Bottom = i, own),
                Colour("Bottoms colour", FLegs, cols, l => l.BottomColor, (l, i) => l.BottomColor = i, own),
                Colour("Socks", FShoes, cols, l => l.Socks, (l, i) => l.Socks = i, l => l.Person == 0 && l.Bottom == 3),
                Pick("Shoes", FShoes, Wardrobe.Shoes, l => l.Shoes, (l, i) => l.Shoes = i, own),
                Colour("Shoe colour", FShoes, cols, l => l.ShoeColor, (l, i) => l.ShoeColor = i, own),
                Colour("Soles", FShoes, Wardrobe.Soles, l => l.Sole, (l, i) => l.Sole = i, own),
            };
            var board = new List<Row>
            {
                Pick("Graphic", FBoard, Wardrobe.Graphics, l => l.Graphic, (l, i) => l.Graphic = i),
                Colour("Deck colour", FBoard, cols, l => l.DeckColor, (l, i) => l.DeckColor = i),
                Colour("Second colour", FBoard, cols, l => l.DeckColor2, (l, i) => l.DeckColor2 = i, l => l.Graphic != 0),
                Pick("Width", FBoard, Wardrobe.DeckWidths, l => l.DeckWidth, (l, i) => l.DeckWidth = i),
                Pick("Grip tape", FBoard, Wardrobe.Grips, l => l.Grip, (l, i) => l.Grip = i),
                Colour("Grip colour", FBoard, cols, l => l.GripColor, (l, i) => l.GripColor = i, l => l.Grip == 2),
                Colour("Trucks", FBoard, Wardrobe.TruckFinishes, l => l.Trucks, (l, i) => l.Trucks = i),
                Colour("Bushings", FBoard, Wardrobe.BushingColors, l => l.Bushings, (l, i) => l.Bushings = i),
                Colour("Wheels", FBoard, Wardrobe.WheelColors, l => l.Wheels, (l, i) => l.Wheels = i),
                Pick("Wheel size", FBoard, Wardrobe.WheelSizes, l => l.WheelSize, (l, i) => l.WheelSize = i),
            };
            tabs = new[] { rider, clothes, board };
        }

        void RefreshRows()
        {
            rows.Clear();
            foreach (Row r in tabs[tab])
                if (r.Shown == null || r.Shown(look)) rows.Add(r);
            selected = Mathf.Clamp(selected, 0, rows.Count - 1);
        }

        // moves the selection up or down the rows, round the ends (a tab can be empty for a real person)
        void Step(int d)
        {
            if (rows.Count > 0) selected = (selected + d + rows.Count) % rows.Count;
        }

        void SelectTab(int t)
        {
            tab = (t + tabs.Length) % tabs.Length;
            selected = 0;
            RefreshRows();
            // the board stands on the front-hand side: swing round to it on the board tab
            cam.orbit = tab == 2 ? -24f : 28f;
            cam.showFocus = tab == 2 ? FBoard : Full;
        }

        void Change(int index, int delta)
        {
            if (index < 0 || index >= rows.Count) return;
            Row r = rows[index];
            selected = index;
            r.Set(look, (r.Get(look) + delta + r.Count) % r.Count);
            look.Clamp();
            skater.ApplyLook(look);
            cam.showFocus = r.Focus;
            if (r.Stance)
            {
                // hop on the board for a moment to show the stance
                skater.SetShowroom(2);
                stanceTimer = 2.8f;
                cam.showFocus = Full;
                Toast(Loc.T(look.Goofy ? "Goofy: right foot forward. Tricks and grinds turn the other way." : "Regular: left foot forward."));
            }
            if (r.Tip != null) Toast(r.Tip(look));
            int keep = selected;
            RefreshRows();
            selected = Mathf.Min(keep, rows.Count - 1);
        }

        void Randomize()
        {
            look.Randomize();
            look.Clamp();
            skater.ApplyLook(look);
            RefreshRows();
            cam.showFocus = tab == 2 ? FBoard : Full;
        }

        void Toast(string text)
        {
            toast = text;
            toastTimer = 3f;
        }

        // ------------------------------------------------------------------ input

        void Update()
        {
            if (!Visible) return;
            float dt = Time.unscaledDeltaTime;
            toastTimer -= dt;
            if (stanceTimer > 0f)
            {
                stanceTimer -= dt;
                if (stanceTimer <= 0f) skater.SetShowroom(1);
            }
            if (Time.frameCount == openedFrame) return;   // the press that opened it
            Layout();
            float dragScale = 260f / Mathf.Max(1f, Screen.width);

            RawInput.GetTouches(touches);
            foreach (TouchPoint t in touches)
            {
                if (t.Began && !Press(new Vector2(t.Pos.x, Screen.height - t.Pos.y)) && dragId < 0)
                {
                    dragId = t.Id;
                    dragX = t.Pos.x;
                }
                if (t.Id == dragId)
                {
                    cam.orbit -= (t.Pos.x - dragX) * dragScale;
                    dragX = t.Pos.x;
                    if (t.Ended) dragId = -1;
                }
            }
            if (dragId >= 0 && !touches.Exists(t => t.Id == dragId)) dragId = -1;

            if (touches.Count == 0 && RawInput.HasMouse)
            {
                Vector2 m = RawInput.MousePosition;
                if (RawInput.MouseDown(0) && !Press(new Vector2(m.x, Screen.height - m.y)))
                {
                    mouseDrag = true;
                    mouseX = m.x;
                }
                if (mouseDrag)
                {
                    if (RawInput.MouseHeld(0))
                    {
                        cam.orbit -= (m.x - mouseX) * dragScale;
                        mouseX = m.x;
                    }
                    else mouseDrag = false;
                }
            }

            if (RawInput.HasKeyboard)
            {
                if (RawInput.Pressed(Key2.Escape) || RawInput.Pressed(Key2.Tab) || RawInput.Pressed(Key2.Enter)) { Close(); return; }
                if (RawInput.Pressed(Key2.Up)) Step(-1);
                if (RawInput.Pressed(Key2.Down)) Step(1);
                if (RawInput.Pressed(Key2.Left)) Change(selected, -1);
                if (RawInput.Pressed(Key2.Right)) Change(selected, 1);
                if (RawInput.Pressed(Key2.Q)) SelectTab(tab - 1);
                if (RawInput.Pressed(Key2.E)) SelectTab(tab + 1);
                if (RawInput.Pressed(Key2.R)) Randomize();
                if (RawInput.Held(Key2.A)) cam.orbit += 90f * dt;
                if (RawInput.Held(Key2.D)) cam.orbit -= 90f * dt;
            }

            RawInput.PadState p = RawInput.Pad();
            if (p.Present)
            {
                if (p.Cancel) { Close(); return; }
                if (p.PadUp) Step(-1);
                if (p.PadDown) Step(1);
                if (p.PadLeft) Change(selected, -1);
                if (p.PadRight || p.Confirm) Change(selected, 1);
                if (p.PrevTab) SelectTab(tab - 1);
                if (p.NextTab) SelectTab(tab + 1);
                if (Mathf.Abs(p.Right.x) > 0.3f) cam.orbit -= p.Right.x * 120f * dt;
            }
        }

        // A tap or click: true if it hit the menu (anything else turns the skater).
        bool Press(Vector2 gui)
        {
            for (int i = 0; i < tabRects.Length; i++)
                if (tabRects[i].Contains(gui))
                {
                    SelectTab(i);
                    return true;
                }
            for (int i = 0; i < rows.Count && i < rowAll.Count; i++)
            {
                if (rowLeft[i].Contains(gui)) { Change(i, -1); return true; }
                if (rowRight[i].Contains(gui) || rowMid[i].Contains(gui)) { Change(i, 1); return true; }
                if (rowAll[i].Contains(gui))
                {
                    selected = i;
                    cam.showFocus = rows[i].Focus;
                    return true;
                }
            }
            if (randomRect.Contains(gui)) { Randomize(); return true; }
            if (doneRect.Contains(gui)) { Close(); return true; }
            return panel.Contains(gui);
        }

        // ------------------------------------------------------------------ layout and drawing

        static float Unit => Screen.height / 20f;

        void Layout()
        {
            Rect safe = Hud.SafeGuiRect();
            float u = Unit, pad = u * 0.3f;
            float pw = Mathf.Min(safe.width * 0.47f, u * 15.5f);
            panel = new Rect(safe.x + u * 0.35f, safe.y + u * 0.35f, pw, safe.height - u * 0.7f);
            float tabH = u * 1.25f, footH = u * 1.3f;
            float tw = (panel.width - pad * 2f) / tabRects.Length;
            for (int i = 0; i < tabRects.Length; i++)
                tabRects[i] = new Rect(panel.x + pad + tw * i, panel.y + pad, tw - u * 0.1f, tabH);

            float top = panel.y + pad + tabH + pad;
            float avail = panel.yMax - pad - footH - pad - top;
            rowH = Mathf.Min(u * 1.2f, avail / Mathf.Max(rows.Count, 8));
            rowLeft.Clear(); rowMid.Clear(); rowRight.Clear(); rowAll.Clear();
            float x = panel.x + pad, w = panel.width - pad * 2f;
            float labelW = w * 0.36f, arrow = Mathf.Min(rowH * 1.15f, w * 0.12f);
            for (int i = 0; i < rows.Count; i++)
            {
                float y = top + i * rowH;
                rowAll.Add(new Rect(x, y, w, rowH - u * 0.06f));
                rowLeft.Add(new Rect(x + labelW, y, arrow, rowH - u * 0.06f));
                rowMid.Add(new Rect(x + labelW + arrow, y, w - labelW - arrow * 2f, rowH - u * 0.06f));
                rowRight.Add(new Rect(x + w - arrow, y, arrow, rowH - u * 0.06f));
            }
            noteRect = new Rect(x, top, w, rowH * 3f);
            float bw = (w - u * 0.2f) * 0.5f;
            randomRect = new Rect(x, panel.yMax - pad - footH, bw, footH);
            doneRect = new Rect(x + bw + u * 0.2f, panel.yMax - pad - footH, bw, footH);
        }

        void EnsureStyles()
        {
            if (white == null)
            {
                white = new Texture2D(1, 1);
                white.SetPixel(0, 0, Color.white);
                white.Apply();
            }
            int key = Screen.height * 1000 + Mathf.RoundToInt(rowH);
            if (styledFor == key && label != null) return;
            styledFor = key;
            float u = Unit;
            label = Style(Mathf.RoundToInt(Mathf.Min(rowH * 0.42f, u * 0.55f)), TextAnchor.MiddleLeft, FontStyle.Normal);
            value = Style(Mathf.RoundToInt(Mathf.Min(rowH * 0.42f, u * 0.55f)), TextAnchor.MiddleCenter, FontStyle.Bold);
            button = Style(Mathf.RoundToInt(u * 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            tabStyle = Style(Mathf.RoundToInt(u * 0.58f), TextAnchor.MiddleCenter, FontStyle.Bold);
            small = Style(Mathf.RoundToInt(u * 0.45f), TextAnchor.LowerRight, FontStyle.Normal);
            small.wordWrap = true;
        }

        static GUIStyle Style(int size, TextAnchor anchor, FontStyle fs)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, size), alignment = anchor, fontStyle = fs, wordWrap = false, clipping = TextClipping.Clip };
            s.normal.textColor = Color.white;
            return s;
        }

        void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = Color.white;
        }

        void Text(Rect r, string text, GUIStyle style, Color color)
        {
            int size = style.fontSize;
            if (!style.wordWrap && !string.IsNullOrEmpty(text))
            {
                fitContent.text = text;
                float need = style.CalcSize(fitContent).x, room = r.width * 0.96f;
                if (need > room) style.fontSize = Mathf.Max(Mathf.RoundToInt(size * 0.6f), Mathf.FloorToInt(size * room / need));
            }
            text = Ui.BeginRtl(text, style, r.width, out Ui.RtlState rtl);
            Color old = style.normal.textColor;
            float o = Mathf.Max(1f, style.fontSize * 0.06f);
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.6f);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
            Ui.EndRtl(style, rtl);
            style.fontSize = size;
        }

        static readonly GUIContent fitContent = new GUIContent();

        void OnGUI()
        {
            if (!Visible) return;
            Layout();
            EnsureStyles();
            float u = Unit;
            Color gold = new Color(1f, 0.82f, 0.3f);

            Fill(panel, new Color(0.04f, 0.05f, 0.07f, 0.84f));
            for (int i = 0; i < tabRects.Length; i++)
            {
                bool on = i == tab;
                Fill(tabRects[i], on ? new Color(gold.r, gold.g, gold.b, 0.95f) : new Color(1f, 1f, 1f, 0.1f));
                Text(tabRects[i], Loc.T(TabNames[i]), tabStyle, on ? new Color(0.08f, 0.08f, 0.1f) : Color.white);
            }

            for (int i = 0; i < rows.Count && i < rowAll.Count; i++)
            {
                Row r = rows[i];
                Rect all = rowAll[i];
                if (i == selected) Fill(all, new Color(1f, 1f, 1f, 0.08f));
                Text(new Rect(all.x + u * 0.2f, all.y, rowLeft[i].x - all.x - u * 0.2f, all.height), Loc.T(r.Label), label, new Color(1f, 1f, 1f, 0.75f));
                Fill(rowLeft[i], new Color(1f, 1f, 1f, 0.12f));
                Fill(rowRight[i], new Color(1f, 1f, 1f, 0.12f));
                Text(rowLeft[i], "‹", button, Color.white);
                Text(rowRight[i], "›", button, Color.white);

                int idx = Mathf.Clamp(r.Get(look), 0, r.Count - 1);
                Rect mid = rowMid[i];
                string name = r.Stance || r.Tip != null ? r.Name(idx) : Loc.T(r.Name(idx), r.Label);
                if (r.Swatch != null)
                {
                    float s = all.height * 0.62f;
                    var chip = new Rect(mid.x + u * 0.25f, mid.y + (mid.height - s) * 0.5f, s, s);
                    Fill(new Rect(chip.x - 1f, chip.y - 1f, chip.width + 2f, chip.height + 2f), new Color(1f, 1f, 1f, 0.6f));
                    Fill(chip, r.Swatch(idx));
                    Text(new Rect(chip.xMax + u * 0.15f, mid.y, mid.xMax - chip.xMax - u * 0.2f, mid.height), name, value, Color.white);
                }
                else Text(mid, name, value, Color.white);
            }
            if (rows.Count == 0)
            {
                Rect note = noteRect;
                small.wordWrap = true;
                small.alignment = TextAnchor.UpperLeft;
                Text(note, Loc.T("This skater wears their own clothes.\nPick \"Build your own\" under Person (Rider) to dress your own."),
                    small, new Color(1f, 1f, 1f, 0.75f));
                small.wordWrap = false;
                small.alignment = TextAnchor.LowerRight;
            }

            Fill(randomRect, new Color(1f, 1f, 1f, 0.14f));
            Text(randomRect, Loc.T("Random"), button, Color.white);
            Fill(doneRect, new Color(gold.r, gold.g, gold.b, 0.95f));
            Text(doneRect, Loc.T("Done"), button, new Color(0.08f, 0.08f, 0.1f));

            Rect safe = Hud.SafeGuiRect();
            var hint = new Rect(panel.xMax + u, safe.yMax - u * 2.2f, safe.xMax - panel.xMax - u * 1.4f, u * 1.8f);
            string keys = RawInput.HasKeyboard && !Application.isMobilePlatform ? "\n" + Loc.T("Arrows choose · Q/E tabs · R random · Esc done") : "";
            Text(hint, Loc.T("Drag to turn the skater") + keys, small, new Color(1f, 1f, 1f, 0.65f));
            if (toastTimer > 0f)
            {
                var tr = new Rect(panel.xMax + u, safe.y + u * 0.5f, safe.xMax - panel.xMax - u * 1.4f, u * 1.2f);
                small.alignment = TextAnchor.UpperRight;
                Text(tr, toast, small, new Color(1f, 0.9f, 0.6f, Mathf.Clamp01(toastTimer / 0.4f)));
                small.alignment = TextAnchor.LowerRight;
            }
        }
    }
}
