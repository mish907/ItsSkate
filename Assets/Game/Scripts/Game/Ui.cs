using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The look shared by the HUD and the menu, after the console skate games: bold capitals squeezed sideways
    /// (condensed, without needing a font asset), a dark outline and soft shadow so text reads on bright concrete,
    /// dark rounded boxes, and one gold accent. IMGUI, sized from the screen height.
    /// </summary>
    public static class Ui
    {
        public static readonly Color Accent = new Color(1f, 0.80f, 0.22f);
        public static readonly Color BailRed = new Color(1f, 0.36f, 0.30f);
        public const float Condense = 0.8f;

        static Texture2D white, fade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => white = fade = null;

        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                }
                return white;
            }
        }

        /// <summary>A twentieth of the screen's height: everything is sized in these.</summary>
        public static float Unit => Screen.height / 20f;

        /// <summary>The safe area (clear of notches) in GUI space (y down).</summary>
        public static Rect SafeRect()
        {
            Rect sa = Screen.safeArea;
            return new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
        }

        public static GUIStyle Style(int size, TextAnchor anchor, FontStyle fs)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, size), alignment = anchor, fontStyle = fs, wordWrap = false };
            s.normal.textColor = Color.white;
            return s;
        }

        /// <summary>
        /// Text condensed about the side it's anchored to (scale > 1 makes it bigger round the same point),
        /// with a dark outline and a soft drop shadow (left off for dark text on a light box).
        /// </summary>
        static readonly GUIContent fitContent = new GUIContent();

        /// <summary>
        /// The scale for <see cref="Text"/> that keeps one line of text inside a width: a longer translation (Russian)
        /// shrinks to fit, down to 60%. It's the scale given if the text fits, or the style wraps.
        /// </summary>
        public static float Fit(string text, GUIStyle style, float width, float scale = 1f)
        {
            if (string.IsNullOrEmpty(text) || style.wordWrap) return scale;
            fitContent.text = text;
            float need = style.CalcSize(fitContent).x * Condense * scale;
            return need > width ? scale * Mathf.Max(0.6f, width / need) : scale;
        }

        public static void Text(Rect r, string text, GUIStyle style, Color color, float scale = 1f, bool outline = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextAnchor a = style.alignment;
            float px = a == TextAnchor.UpperLeft || a == TextAnchor.MiddleLeft || a == TextAnchor.LowerLeft ? r.x
                : a == TextAnchor.UpperRight || a == TextAnchor.MiddleRight || a == TextAnchor.LowerRight ? r.xMax : r.center.x;
            Vector2 pivot = new Vector2(px, r.center.y);
            float sx = Condense * scale, sy = scale;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(pivot, Quaternion.identity, new Vector3(sx, sy, 1f)) *
                         Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
            // the rect in the squeezed space that lands back on r
            var lr = new Rect(pivot.x + (r.x - pivot.x) / sx, pivot.y + (r.y - pivot.y) / sy, r.width / sx, r.height / sy);
            text = BeginRtl(text, style, lr.width, out RtlState rtl);

            Color keep = style.normal.textColor;
            if (outline)
            {
                float o = Mathf.Max(1f, style.fontSize * 0.055f);
                style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.35f);
                GUI.Label(new Rect(lr.x + o * 1.2f, lr.y + o * 2.2f, lr.width, lr.height), text, style);
                style.normal.textColor = new Color(0.03f, 0.03f, 0.04f, color.a * 0.85f);
                GUI.Label(new Rect(lr.x - o, lr.y - o, lr.width, lr.height), text, style);
                GUI.Label(new Rect(lr.x + o, lr.y - o, lr.width, lr.height), text, style);
                GUI.Label(new Rect(lr.x - o, lr.y + o, lr.width, lr.height), text, style);
                GUI.Label(new Rect(lr.x + o, lr.y + o, lr.width, lr.height), text, style);
            }
            style.normal.textColor = color;
            GUI.Label(lr, text, style);
            style.normal.textColor = keep;
            EndRtl(style, rtl);
            GUI.matrix = old;
        }

        /// <summary>GUI.Label, with Hebrew laid out right to left (Bidi). For the plain small print.</summary>
        public static void Label(Rect r, string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return;
            text = BeginRtl(text, style, r.width, out RtlState rtl);
            GUI.Label(r, text, style);
            EndRtl(style, rtl);
        }

        public struct RtlState
        {
            public bool Changed, Wrap;
            public TextAnchor Anchor;
        }

        /// <summary>
        /// Hebrew text in the order it's drawn; wrapped Hebrew is wrapped by Bidi and drawn right-aligned, with the
        /// style's own wrapping off until EndRtl puts it back.
        /// </summary>
        public static string BeginRtl(string text, GUIStyle style, float width, out RtlState state)
        {
            state = default;
            if (!Loc.Rtl) return text;
            string shown = Bidi.Prepare(text, style, width, out bool right);
            if (right)
            {
                state = new RtlState { Changed = true, Wrap = style.wordWrap, Anchor = style.alignment };
                style.wordWrap = false;
                style.alignment = RightOf(style.alignment);
            }
            return shown;
        }

        public static void EndRtl(GUIStyle style, RtlState state)
        {
            if (!state.Changed) return;
            style.wordWrap = state.Wrap;
            style.alignment = state.Anchor;
        }

        static TextAnchor RightOf(TextAnchor a) =>
            a == TextAnchor.UpperLeft ? TextAnchor.UpperRight
            : a == TextAnchor.MiddleLeft ? TextAnchor.MiddleRight
            : a == TextAnchor.LowerLeft ? TextAnchor.LowerRight : a;

        public static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = Color.white;
        }

        /// <summary>A rounded box (IMGUI rounds the corners itself).</summary>
        public static void Pill(Rect r, Color c)
        {
            GUI.DrawTexture(r, White, ScaleMode.StretchToFill, true, 0f, c, 0f, r.height * 0.3f);
        }

        /// <summary>A box with corners rounded to a radius (half the height: a pill; half a square: a circle).</summary>
        public static void Round(Rect r, Color c, float radius)
        {
            GUI.DrawTexture(r, White, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
        }

        /// <summary>Just the outline of a rounded box, a width thick.</summary>
        public static void Ring(Rect r, Color c, float width, float radius)
        {
            GUI.DrawTexture(r, White, ScaleMode.StretchToFill, true, 0f, c, width, radius);
        }

        /// <summary>A panel that fades out to the right, to set text against the world behind it.</summary>
        public static void Shade(Rect r, float alpha)
        {
            if (fade == null)
            {
                // solid for the first half, then easing out to nothing
                fade = new Texture2D(64, 1, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
                };
                for (int x = 0; x < 64; x++)
                {
                    float t = Mathf.Clamp01((x / 63f - 0.5f) * 2f);
                    fade.SetPixel(x, 0, new Color(1f, 1f, 1f, 1f - t * t * (3f - 2f * t)));
                }
                fade.Apply();
            }
            GUI.color = new Color(0.02f, 0.03f, 0.05f, alpha);
            GUI.DrawTexture(r, fade, ScaleMode.StretchToFill);
            GUI.color = Color.white;
        }
    }
}
