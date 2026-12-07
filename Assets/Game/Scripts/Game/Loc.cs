using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    public enum Language { English, Hebrew, Russian }

    /// <summary>
    /// The game's languages. Text is written in English in the code and looked up here by that English text when it's
    /// drawn (or composed): <c>Loc.T("SKATE")</c>, <c>Loc.F("{0} PIECES", n)</c>. The tables are LangRussian and
    /// LangHebrew, English → translation in pairs; anything missing stays English (and is logged once in the editor
    /// and development builds). <c>Loc.T(text, context)</c> looks up "context|text" first, for an English word that
    /// needs two translations (a short skater, short hair).
    /// Trick, grind and grab names, spot and city names and people's names stay English, the way skaters say them.
    /// Hebrew is drawn right to left by Bidi, from Ui.Text and Ui.Label.
    /// Settings → Language picks it (PlayerPrefs "lang"); until then it follows the phone's language.
    /// </summary>
    public static class Loc
    {
        public static readonly string[] LanguageNames = { "ENGLISH", "עברית", "РУССКИЙ" };

        static int current = -1;   // -1: not read yet
        static Dictionary<string, string> table;
        static int tableFor = -1;
        static HashSet<string> reported;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = tableFor = -1;
            table = null;
            reported = null;
        }

        /// <summary>Goes up by one every time the language changes, for anything that caches text.</summary>
        public static int Version { get; private set; }

        public static Language Current
        {
            get
            {
                if (current < 0)
                {
                    int saved = PlayerPrefs.GetInt("lang", -1);
                    current = saved >= 0 && saved <= 2 ? saved : (int)FromSystem();
                }
                return (Language)current;
            }
            set
            {
                current = (int)value;
                PlayerPrefs.SetInt("lang", current);
                PlayerPrefs.Save();
                Version++;
            }
        }

        static Language FromSystem() =>
            Application.systemLanguage == SystemLanguage.Hebrew ? Language.Hebrew
            : Application.systemLanguage == SystemLanguage.Russian ? Language.Russian
            : Language.English;

        /// <summary>Hebrew: lines with Hebrew in them are laid out right to left.</summary>
        public static bool Rtl => Current == Language.Hebrew;

        /// <summary>The next language round (for the Settings row).</summary>
        public static void Cycle(int d)
        {
            Current = (Language)(((int)Current + (d < 0 ? 2 : 1)) % 3);
        }

        static Dictionary<string, string> Table
        {
            get
            {
                int lang = (int)Current;
                if (tableFor == lang) return table;
                tableFor = lang;
                table = null;
                string[] pairs = Current == Language.Russian ? LangRussian.Pairs : Current == Language.Hebrew ? LangHebrew.Pairs : null;
                if (pairs == null) return null;
                table = new Dictionary<string, string>(pairs.Length / 2);
                for (int i = 0; i + 1 < pairs.Length; i += 2) table[pairs[i]] = pairs[i + 1];
                return table;
            }
        }

        /// <summary>The text in the current language (English as it is).</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            Dictionary<string, string> t = Table;
            if (t == null) return english;
            if (t.TryGetValue(english, out string s)) return s;
            if (HasLetter(english)) Missing(english);   // (numbers like 8.25" need nothing)
            return english;
        }

        static bool HasLetter(string s)
        {
            foreach (char c in s) if (char.IsLetter(c)) return true;
            return false;
        }

        /// <summary>The text for one meaning of an English word: "context|text" first, then the text alone.</summary>
        public static string T(string english, string context)
        {
            if (string.IsNullOrEmpty(english)) return english;
            Dictionary<string, string> t = Table;
            if (t == null) return english;
            if (t.TryGetValue(context + "|" + english, out string s)) return s;
            return T(english);
        }

        /// <summary>string.Format on the translated pattern.</summary>
        public static string F(string english, params object[] args) => string.Format(T(english), args);

        /// <summary>
        /// A count with its noun: <c>Count(n, "{0} piece", "{0} pieces")</c>. Russian has a third form for 2-4 (and
        /// 22-24 ...), looked up as "few|{0} pieces"; its "one" form is also used for 21, 31 ...
        /// </summary>
        public static string Count(int n, string one, string many)
        {
            if (Current != Language.Russian) return F(n == 1 ? one : many, n);
            int m10 = n % 10, m100 = n % 100;
            string pattern = m10 == 1 && m100 != 11 ? T(one)
                : m10 >= 2 && m10 <= 4 && (m100 < 12 || m100 > 14) ? T(many, "few") : T(many);
            return string.Format(pattern, n);
        }

        /// <summary>A whole table, for the tests: does it have this text?</summary>
        public static bool Has(Language lang, string english)
        {
            string[] pairs = lang == Language.Russian ? LangRussian.Pairs : lang == Language.Hebrew ? LangHebrew.Pairs : null;
            if (pairs == null) return true;
            for (int i = 0; i + 1 < pairs.Length; i += 2) if (pairs[i] == english) return true;
            return false;
        }

        static void Missing(string english)
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            reported ??= new HashSet<string>();
            if (reported.Add(Current + english)) Debug.LogWarning("[Loc] missing " + Current + ": " + english);
        }
    }
}
