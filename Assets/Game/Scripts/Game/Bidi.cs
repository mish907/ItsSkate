using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Right-to-left text for Hebrew. IMGUI draws a string's characters left to right as they come, so a Hebrew line
    /// is turned into the order it's seen in (the "visual" order) before it's drawn. This follows the Unicode bidi
    /// algorithm for a right-to-left line: Hebrew reads right to left, while English words (trick names) and numbers
    /// (8,000 · 50-50 · 40%) inside it keep reading left to right; spaces and punctuation take the side of what's
    /// around them, and brackets are mirrored. Rich text tags (&lt;b&gt;, &lt;color&gt;) stay round the same letters.
    /// A style that wraps can't be left to wrap a visual line (it would start from the end of the sentence), so the
    /// text is wrapped here, in reading order, and each line laid out on its own; wrapped Hebrew is right-aligned.
    /// Only lines with Hebrew letters in them are touched, so English text passes through unchanged.
    /// </summary>
    public static class Bidi
    {
        const byte N = 0, L = 1, R = 2, EN = 3, CS = 4, ES = 5, ET = 6;
        static readonly string[] NoTags = new string[0];

        struct Glyph
        {
            public char C;
            public string[] Tags;   // the rich text tags open round it, outermost first (shared between neighbours)
        }

        struct Key : IEquatable<Key>
        {
            public string Text;
            public int Width, Size;
            public byte Flags;

            public bool Equals(Key o) => Width == o.Width && Size == o.Size && Flags == o.Flags && string.Equals(Text, o.Text);
            public override bool Equals(object o) => o is Key k && Equals(k);
            public override int GetHashCode() => (Text.GetHashCode() * 397) ^ (Width * 31 + Size) ^ (Flags << 24);
        }

        static readonly Dictionary<Key, string> cache = new Dictionary<Key, string>();
        static readonly StringBuilder sb = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        public static bool IsHebrew(char c) => (c >= '֐' && c <= '׿') || (c >= 'יִ' && c <= 'ﭏ');

        public static bool HasHebrew(string s)
        {
            if (s == null) return false;
            for (int i = 0; i < s.Length; i++) if (IsHebrew(s[i])) return true;
            return false;
        }

        /// <summary>
        /// The text to hand to GUI.Label in a rect this wide (in the style's own space): Hebrew lines in visual order,
        /// wrapped here if the style wraps. <paramref name="rightAlign"/> says the caller should draw it right-aligned
        /// with the style's wrapping off (the lines already fit).
        /// </summary>
        public static string Prepare(string text, GUIStyle style, float width, out bool rightAlign)
        {
            rightAlign = false;
            if (!Loc.Rtl || !HasHebrew(text)) return text;
            bool wrap = style.wordWrap && width > 1f;
            rightAlign = wrap;
            var key = new Key
            {
                Text = text, Width = wrap ? Mathf.RoundToInt(width) : 0, Size = wrap ? style.fontSize : 0,
                Flags = (byte)((wrap ? 1 : 0) | (style.richText ? 2 : 0) | (wrap ? (int)style.fontStyle << 2 : 0)),
            };
            if (cache.TryGetValue(key, out string done)) return done;
            if (cache.Count > 1500) cache.Clear();
            done = Layout(text, style.richText, wrap ? style : null, width);
            cache[key] = done;
            return done;
        }

        /// <summary>One string (lines split at \n) in visual order, no wrapping: for the tests.</summary>
        public static string Visual(string text, bool rich) => Layout(text, rich, null, 0f);

        static string Layout(string text, bool rich, GUIStyle wrapStyle, float width)
        {
            var output = new StringBuilder(text.Length + 16);
            var glyphs = new List<Glyph>(text.Length);
            Parse(text, rich, glyphs);
            int start = 0;
            bool firstLine = true;
            for (int i = 0; i <= glyphs.Count; i++)
            {
                if (i < glyphs.Count && glyphs[i].C != '\n') continue;
                var para = glyphs.GetRange(start, i - start);
                start = i + 1;
                List<List<Glyph>> lines = wrapStyle != null ? Wrap(para, wrapStyle, width) : new List<List<Glyph>> { para };
                foreach (List<Glyph> line in lines)
                {
                    if (!firstLine) output.Append('\n');
                    firstLine = false;
                    output.Append(Serialize(HasHebrew(line) ? Reorder(line) : line));
                }
            }
            return output.ToString();
        }

        static bool HasHebrew(List<Glyph> line)
        {
            foreach (Glyph g in line) if (IsHebrew(g.C)) return true;
            return false;
        }

        // ------------------------------------------------------------------ rich text

        static string TagName(string inside)
        {
            int end = inside.IndexOfAny(new[] { '=', ' ' });
            return (end < 0 ? inside : inside.Substring(0, end)).ToLowerInvariant();
        }

        static bool Known(string name) => name == "b" || name == "i" || name == "color" || name == "size";

        static void Parse(string s, bool rich, List<Glyph> into)
        {
            var stack = new List<string>();
            string[] tags = NoTags;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (rich && c == '<')
                {
                    int close = s.IndexOf('>', i + 1);
                    if (close > i + 1)
                    {
                        string inside = s.Substring(i + 1, close - i - 1);
                        bool closing = inside.StartsWith("/");
                        string name = TagName(closing ? inside.Substring(1) : inside);
                        if (Known(name))
                        {
                            if (closing)
                            {
                                if (stack.Count > 0 && TagName(stack[stack.Count - 1]) == name) stack.RemoveAt(stack.Count - 1);
                            }
                            else stack.Add(inside);
                            tags = stack.Count == 0 ? NoTags : stack.ToArray();
                            i = close;
                            continue;
                        }
                    }
                }
                into.Add(new Glyph { C = c, Tags = tags });
            }
        }

        static string Serialize(List<Glyph> line)
        {
            sb.Length = 0;
            string[] open = NoTags;
            foreach (Glyph g in line)
            {
                if (!ReferenceEquals(g.Tags, open))
                {
                    for (int t = open.Length - 1; t >= 0; t--) sb.Append("</").Append(TagName(open[t])).Append('>');
                    open = g.Tags;
                    foreach (string t in open) sb.Append('<').Append(t).Append('>');
                }
                sb.Append(g.C);
            }
            for (int t = open.Length - 1; t >= 0; t--) sb.Append("</").Append(TagName(open[t])).Append('>');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ wrapping, in reading order

        static List<List<Glyph>> Wrap(List<Glyph> para, GUIStyle style, float width)
        {
            var lines = new List<List<Glyph>>();
            var line = new List<Glyph>();
            var content = new GUIContent();
            int i = 0;
            while (i < para.Count)
            {
                // the next word, with the spaces before it
                int j = i;
                while (j < para.Count && para[j].C == ' ') j++;
                while (j < para.Count && para[j].C != ' ') j++;
                int keep = line.Count;
                for (int k = i; k < j; k++) line.Add(para[k]);
                content.text = Serialize(line);
                if (keep > 0 && style.CalcSize(content).x > width)
                {
                    // doesn't fit: the line ends before this word, which starts the next (without its spaces)
                    line.RemoveRange(keep, line.Count - keep);
                    lines.Add(line);
                    line = new List<Glyph>();
                    int w = i;
                    while (w < j && para[w].C == ' ') w++;
                    for (int k = w; k < j; k++) line.Add(para[k]);
                }
                i = j;
            }
            lines.Add(line);
            return lines;
        }

        // ------------------------------------------------------------------ the bidi algorithm, for an RTL line

        static byte Class(char c)
        {
            if (IsHebrew(c)) return R;
            if (c >= '0' && c <= '9') return EN;
            if (c == ',' || c == '.' || c == ':' || c == '/' || c == ' ') return CS;
            if (c == '+' || c == '-' || c == '−') return ES;
            if (c == '%' || c == '°' || c == '#' || c == '$' || c == '€' || c == '₪' || c == '‰') return ET;
            if (char.IsLetter(c)) return L;
            return N;
        }

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '«': return '»';
                case '»': return '«';
                case '‹': return '›';
                case '›': return '‹';
                default: return c;
            }
        }

        static List<Glyph> Reorder(List<Glyph> line)
        {
            int n = line.Count;
            var t = new byte[n];
            for (int i = 0; i < n; i++) t[i] = Class(line[i].C);

            // W4: one separator between two numbers joins them (8,000 · 3.5 · 50-50)
            for (int i = 1; i < n - 1; i++)
                if ((t[i] == CS || t[i] == ES) && t[i - 1] == EN && t[i + 1] == EN) t[i] = EN;
            // W5: %, ° and the like next to a number go with it
            for (int i = 0; i < n; i++)
            {
                if (t[i] != ET) continue;
                int j = i;
                while (j < n && t[j] == ET) j++;
                if ((i > 0 && t[i - 1] == EN) || (j < n && t[j] == EN)) for (int k = i; k < j; k++) t[k] = EN;
                i = j - 1;
            }
            // W6: other separators are neutral
            for (int i = 0; i < n; i++) if (t[i] == CS || t[i] == ES || t[i] == ET) t[i] = N;
            // W7: a number after English text is part of it
            byte last = R;
            for (int i = 0; i < n; i++)
            {
                if (t[i] == L || t[i] == R) last = t[i];
                else if (t[i] == EN && last == L) t[i] = L;
            }
            // N1, N2: neutrals between two of the same side take that side, otherwise the line's (right to left);
            // numbers count as right to left here
            for (int i = 0; i < n; i++)
            {
                if (t[i] != N) continue;
                int j = i;
                while (j < n && t[j] == N) j++;
                byte before = i > 0 ? (t[i - 1] == L ? L : R) : R;
                byte after = j < n ? (t[j] == L ? L : R) : R;
                byte side = before == after ? before : R;
                for (int k = i; k < j; k++) t[k] = side;
                i = j - 1;
            }

            // levels: right to left 1, left to right (English, numbers) 2. Reverse each level-2 run, then the line.
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            for (int i = 0; i < n; i++)
            {
                if (t[i] == R) continue;
                int j = i;
                while (j < n && t[j] != R) j++;
                Array.Reverse(order, i, j - i);
                i = j - 1;
            }
            Array.Reverse(order);

            var visual = new List<Glyph>(n);
            for (int k = 0; k < n; k++)
            {
                Glyph g = line[order[k]];
                if (t[order[k]] == R) g.C = Mirror(g.C);
                visual.Add(g);
            }
            return visual;
        }
    }
}
