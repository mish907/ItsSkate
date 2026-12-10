using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Checks the languages without playing. Bidi: Hebrew lines come out in the order they're seen, with English words,
    /// numbers, tags and brackets the right way round. Tables: every text the game shows (read from the scripts and the
    /// data tables) has a Russian and a Hebrew translation with the same {0} placeholders, rich text tags and line
    /// breaks, and the two tables translate the same texts.
    /// Menu: Flick City → Test Languages. Command line (editor closed):
    ///   Unity.exe -batchmode -projectPath . -executeMethod FlickCity.EditorTools.LocTests.RunBatch -logFile loc.log
    /// </summary>
    public static class LocTests
    {
        const string Scripts = "Assets/Game/Scripts";

        [MenuItem("Flick City/Test Languages", priority = 34)]
        public static void RunFromMenu()
        {
            string report = Run(out int failed);
            if (failed == 0) Debug.Log(report);
            else Debug.LogError(report);
        }

        public static void RunBatch()
        {
            string report = Run(out int failed);
            Debug.Log(report);
            string outPath = Environment.GetEnvironmentVariable("FLICK_TEST_OUT");
            if (!string.IsNullOrEmpty(outPath)) File.WriteAllText(outPath, report);
            EditorApplication.Exit(failed == 0 ? 0 : 1);
        }

        static StringBuilder log;
        static int failed;

        static void Check(bool ok, string what)
        {
            if (!ok) failed++;
            log.AppendLine((ok ? "ok   " : "FAIL ") + what);
        }

        public static string Run(out int failedCount)
        {
            log = new StringBuilder();
            failed = 0;
            log.AppendLine("--- Bidi");
            BidiCases();
            log.AppendLine("--- Tables");
            var ru = Table(LangRussian.Pairs, "Russian");
            var he = Table(LangHebrew.Pairs, "Hebrew");
            Same(ru, he);
            log.AppendLine("--- Every text the game shows");
            HashSet<string> texts = GameTexts();
            log.AppendLine(texts.Count + " texts");
            Covered(texts, ru, "Russian", true);
            Covered(texts, he, "Hebrew", false);
            failedCount = failed;
            log.AppendLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
            return log.ToString();
        }

        // ------------------------------------------------------------------ Bidi

        static void Visual(string logical, string expected, bool rich = true)
        {
            string got = Bidi.Visual(logical, rich);
            Check(got == expected, "\"" + logical + "\" → \"" + got + "\"" + (got == expected ? "" : " (wanted \"" + expected + "\")"));
        }

        static void BidiCases()
        {
            Visual("שלום", "םולש");
            Visual("Kickflip לא", "אל Kickflip");
            Visual("יש 8,000 נקודות", "תודוקנ 8,000 שי");
            Visual("<b>שלום</b> עולם", "םלוע <b>םולש</b>");
            Visual("(שלום)", "(םולש)");
            Visual("ב-5°", "5°-ב");
            Visual("50-50 על", "לע 50-50");
            Visual("Ollie על Hollywood 16", "Hollywood 16 לע Ollie");
            Visual("באוויר: ימינה (BS) או", "וא (BS) הנימי :ריוואב");
            Visual("שלום\nabc", "םולש\nabc");
            Visual("Hello (x) 8,000", "Hello (x) 8,000");
            Visual("<color=#FFCC38><b>שלום</b></color>", "<color=#FFCC38><b>םולש</b></color>");
            Visual("a <b>b</b>", "a <b>b</b>", false);
        }

        // ------------------------------------------------------------------ the tables

        static readonly Regex Placeholder = new Regex(@"\{\d\}");
        static readonly Regex Tag = new Regex(@"</?(b|i|color|size)\b[^>]*>");

        static Dictionary<string, string> Table(string[] pairs, string name)
        {
            var t = new Dictionary<string, string>();
            Check(pairs.Length % 2 == 0, name + ": English and translation in pairs (" + pairs.Length / 2 + ")");
            var bad = new List<string>();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                string key = pairs[i], text = pairs[i + 1];
                if (t.ContainsKey(key)) bad.Add("twice: " + key);
                t[key] = text;
                string english = key.Contains("|") ? key.Substring(key.IndexOf('|') + 1) : key;
                if (string.IsNullOrEmpty(text)) bad.Add("empty: " + key);
                // a count's "one" form may say the number in words ("מתקן אחד")
                bool countOne = Placeholder.Matches(text).Count == 0 && (english == "{0} piece" || english == "{0} piece here" || english == "{0} spot");
                if (!countOne && Sorted(Placeholder, english) != Sorted(Placeholder, text)) bad.Add("placeholders: " + key);
                if (Sorted(Tag, english) != Sorted(Tag, text)) bad.Add("tags: " + key);
                if (english.Split('\n').Length != text.Split('\n').Length) bad.Add("line breaks: " + key);
            }
            foreach (string b in bad) log.AppendLine("     " + b);
            Check(bad.Count == 0, name + ": placeholders, tags and line breaks match the English, no text twice");
            return t;
        }

        static string Sorted(Regex r, string s)
        {
            var found = new List<string>();
            foreach (Match m in r.Matches(s)) found.Add(m.Value);
            found.Sort(StringComparer.Ordinal);
            return string.Join(" ", found);
        }

        static void Same(Dictionary<string, string> ru, Dictionary<string, string> he)
        {
            // context keys ("Socks|Red") differ between languages: one needs a form the other doesn't
            var only = new List<string>();
            foreach (string k in ru.Keys) if (!k.Contains("|") && !he.ContainsKey(k)) only.Add("not in Hebrew: " + k);
            foreach (string k in he.Keys) if (!k.Contains("|") && !ru.ContainsKey(k)) only.Add("not in Russian: " + k);
            foreach (string o in only) log.AppendLine("     " + o);
            Check(only.Count == 0, "Russian and Hebrew translate the same texts");
        }

        static void Covered(HashSet<string> texts, Dictionary<string, string> table, string name, bool few)
        {
            var missing = new List<string>();
            foreach (string s in texts)
            {
                if (s.StartsWith("few|") && !few) continue;
                if (!table.ContainsKey(s)) missing.Add(s);
            }
            missing.Sort(StringComparer.Ordinal);
            foreach (string m in missing) log.AppendLine("     missing: " + m);
            Check(missing.Count == 0, name + " has every text (" + (texts.Count - missing.Count) + ")");
        }

        // ------------------------------------------------------------------ the texts, from the scripts and data

        static readonly Regex Lit = new Regex(@"@?""((?:[^""\\]|\\.)*)""");

        static HashSet<string> GameTexts()
        {
            var texts = new HashSet<string>();
            void Add(string s)
            {
                if (string.IsNullOrEmpty(s) || s == "N0" || s == "N1" || s == "0.0") return;
                foreach (char c in s) if (char.IsLetter(c)) { texts.Add(s); return; }
            }

            foreach (string path in Directory.GetFiles(Scripts, "*.cs", SearchOption.AllDirectories))
            {
                string file = Path.GetFileName(path);
                if (file.StartsWith("Lang")) continue;
                string src = StripComments(File.ReadAllText(path).Replace("\r\n", "\n"));

                foreach (Match m in Regex.Matches(src, @"\b(Loc\.T|Loc\.F|Loc\.Count|Column|Head|Say|Cat)\s*\("))
                {
                    string call = m.Groups[1].Value;
                    if ((call == "Column" || call == "Head") && file != "Hud.cs") continue;
                    if (call == "Say" && file != "Challenges.cs" && file != "TrickList.cs") continue;
                    if (call == "Cat" && file != "TrickList.cs") continue;
                    string args = Args(src, m.Index + m.Length - 1);
                    if (call == "Loc.T")
                    {
                        Match ctx = Regex.Match(args, @",\s*""([a-z]+)""\s*$");   // Loc.T(text, "context")
                        foreach (string s in Strings(ctx.Success ? args.Substring(0, ctx.Index) : args)) Add(s);
                    }
                    else if (call == "Loc.Count")
                    {
                        List<string> forms = Strings(args);
                        foreach (string s in forms) Add(s);
                        if (forms.Count == 2) Add("few|" + forms[1]);
                    }
                    else if (call == "Say" && file == "Challenges.cs")
                    {
                        List<string> forms = Strings(args);   // the "you" and "other" templates, not the arguments
                        for (int i = 0; i < forms.Count && i < 2; i++) Add(forms[i]);
                    }
                    else
                    {
                        foreach (string s in Strings(args)) if (!s.StartsWith("<color")) Add(s);
                    }
                }

                // a goal's text: the literal after the transform and the spot
                foreach (Match m in Regex.Matches(src, @"\.(TrickGoal|TrickOffGoal|GapGoal|GrindGoal|ManualGoal|AirGoal|ComboGoal|SpeedGoal)\s*\("))
                {
                    string args = Args(src, m.Index + m.Length - 1);
                    int at = AfterCommas(args, 2);
                    Match text = Lit.Match(args, at);
                    if (text.Success) Add(Unescape(text.Groups[1].Value));
                }

                if (file == "CustomizeMenu.cs")
                {
                    foreach (Match m in Regex.Matches(src, @"\b(?:Pick|Colour)\(""([^""]+)""")) Add(m.Groups[1].Value);
                    foreach (Match m in Regex.Matches(src, @"Label = ""([^""]+)""")) Add(m.Groups[1].Value);
                }
            }

            // data the code shows through variables
            const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (FieldInfo f in typeof(Wardrobe).GetFields(Any))
            {
                if (f.GetValue(null) is string[] names) foreach (string s in names) Add(s);
                else if (f.GetValue(null) is Wardrobe.Swatch[] swatches) foreach (Wardrobe.Swatch w in swatches) Add(w.Name);
            }
            foreach (ParkKit.Info info in ParkKit.Catalogue) { Add(info.Name); Add(info.About); }
            foreach (string s in Game.MapNames) Add(s);
            foreach (string s in Challenges.Opponents) Add(s);
            foreach (string s in Challenges.ModeNames) Add(s);
            foreach (string s in Tutorial.Texts()) Add(s);
            foreach (string s in (string[])typeof(Challenges).GetField("RivalNames", Any).GetValue(null)) Add(s);
            foreach (string s in (string[])typeof(GameMenu).GetField("PageNames", Any).GetValue(null)) Add(s);
            foreach (string s in MusicPlayer.SourceNames) Add(s);
            foreach (string s in (string[])typeof(CustomizeMenu).GetField("TabNames", Any).GetValue(null)) Add(s);
            foreach (string s in new[] { "You", "Player 1", "Player 2", "NO TILT SENSOR" }) Add(s);
            return texts;
        }

        static string StripComments(string src)
        {
            var sb = new StringBuilder(src.Length);
            foreach (string line in src.Split('\n'))
            {
                bool inString = false;
                for (int i = 0; i < line.Length; i++)
                {
                    char c = line[i];
                    if (c == '"' && (i == 0 || line[i - 1] != '\\')) inString = !inString;
                    if (!inString && c == '/' && i + 1 < line.Length && line[i + 1] == '/') break;
                    sb.Append(c);
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>The text between the ( at <paramref name="open"/> and its matching ).</summary>
        static string Args(string src, int open)
        {
            int depth = 0;
            bool inString = false;
            for (int i = open; i < src.Length; i++)
            {
                char c = src[i];
                if (c == '"' && src[i - 1] != '\\') inString = !inString;
                else if (!inString && c == '(') depth++;
                else if (!inString && c == ')' && --depth == 0) return src.Substring(open + 1, i - open - 1);
            }
            return "";
        }

        /// <summary>Where the argument after the first <paramref name="n"/> top-level commas starts.</summary>
        static int AfterCommas(string args, int n)
        {
            int depth = 0, commas = 0, i = 0;
            bool inString = false;
            for (; i < args.Length && commas < n; i++)
            {
                char c = args[i];
                if (c == '"' && (i == 0 || args[i - 1] != '\\')) inString = !inString;
                else if (inString) continue;
                else if (c == '(' || c == '[' || c == '{') depth++;
                else if (c == ')' || c == ']' || c == '}') depth--;
                else if (c == ',' && depth == 0) commas++;
            }
            return i;
        }

        /// <summary>The string literals in an expression; literals joined only by + are one string.</summary>
        static List<string> Strings(string expr)
        {
            var found = new List<string>();
            string current = null;
            int lastEnd = -1;
            foreach (Match m in Lit.Matches(expr))
            {
                string text = Unescape(m.Groups[1].Value);
                if (current != null && Regex.IsMatch(expr.Substring(lastEnd, m.Index - lastEnd), @"^\s*\+\s*$")) current += text;
                else
                {
                    if (current != null) found.Add(current);
                    current = text;
                }
                lastEnd = m.Index + m.Length;
            }
            if (current != null) found.Add(current);
            return found;
        }

        static string Unescape(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char n = s[++i];
                    sb.Append(n == 'n' ? '\n' : n == 't' ? '\t' : n);
                }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }
}
