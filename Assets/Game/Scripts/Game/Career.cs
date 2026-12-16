using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The career: the player's name, their rank and XP, and a few bests. XP is worked out from what's already saved
    /// (lessons done, spot goals done on every map) plus the games won against the computer (more for a harder one),
    /// so nothing done before the career existed is lost. Ranks go Rookie → Legend; reaching one flashes on the HUD.
    /// Saved in PlayerPrefs: "playerName", "careerRank" (the last rank shown), "wins0".."wins2" (games won against
    /// each computer level), "games" (games played against the computer), "bestCombo", "bestGrind" (metres),
    /// "bestManual" (seconds). GoalTracker keeps "goalTotal&lt;map&gt;", each map's number of goals, for the totals.
    /// </summary>
    public class Career : MonoBehaviour
    {
        public const int MaxName = 16;
        public const int LessonXp = 150, GoalXp = 100;
        public static readonly int[] WinXp = { 150, 300, 600 };

        public static readonly string[] Ranks = { "ROOKIE", "LOCAL", "AM", "SPONSORED", "PRO", "LEGEND" };
        static readonly int[] RankXp = { 0, 800, 2400, 5000, 9000, 14000 };

        Hud hud;
        Skater skater;
        static bool dirty = true;
        float nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => dirty = true;

        public void Init(Hud h, Skater s, ScoreKeeper score)
        {
            hud = h;
            skater = s;
            score.Banked += (value, text) => { if (Counts && value > BestCombo) PlayerPrefs.SetString("bestCombo", value.ToString()); };
            skater.GrindEnded += (rail, name, metres) => { if (Counts && rail != null) Best("bestGrind", metres); };
            skater.ManualEnded += (seconds, a, b) => { if (Counts) Best("bestManual", seconds); };
            // progress made before the career existed counts, without a rank-up flash for it
            if (!PlayerPrefs.HasKey("careerRank"))
            {
                PlayerPrefs.SetInt("careerRank", Rank);
                PlayerPrefs.Save();
            }
        }

        bool Counts => skater != null && !skater.Npc && skater.Showroom == 0;

        // ------------------------------------------------------------------ the name

        /// <summary>The player's name as they typed it ("" until they do).</summary>
        public static string Name
        {
            get => PlayerPrefs.GetString("playerName", "");
            set
            {
                PlayerPrefs.SetString("playerName", Clean(value));
                PlayerPrefs.Save();
            }
        }

        public static bool HasName => Name.Length > 0;

        /// <summary>Letters (any alphabet), digits, spaces and - _ . ' only, one space at a time, at most MaxName.</summary>
        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in s)
            {
                if (sb.Length >= MaxName) break;
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == '\'') sb.Append(c);
                else if (char.IsWhiteSpace(c) && sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
            }
            return sb.ToString().Trim();
        }

        public static bool Allowed(char c) => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.' || c == '\'';

        // ------------------------------------------------------------------ XP and rank

        public static int Wins(int level) => PlayerPrefs.GetInt("wins" + level, 0);
        public static int WinCount => Wins(0) + Wins(1) + Wins(2);
        public static int Games => PlayerPrefs.GetInt("games", 0);

        /// <summary>Spot goals done on every map, and how many there are on the maps played so far.</summary>
        public static void GoalCounts(out int done, out int total)
        {
            done = total = 0;
            for (int m = 0; m < Game.MapNames.Length; m++)
            {
                string saved = PlayerPrefs.GetString("goals" + m, "");
                int d = 0;
                foreach (string id in saved.Split('\n')) if (id.Length > 0) d++;
                done += d;
                total += Mathf.Max(d, PlayerPrefs.GetInt("goalTotal" + m, 0));
            }
        }

        public static int Xp
        {
            get
            {
                GoalCounts(out int goals, out _);
                int xp = Tutorial.DoneCount * LessonXp + goals * GoalXp;
                for (int l = 0; l < WinXp.Length; l++) xp += Wins(l) * WinXp[l];
                return xp;
            }
        }

        public static int RankOf(int xp)
        {
            int r = 0;
            for (int i = 0; i < RankXp.Length; i++) if (xp >= RankXp[i]) r = i;
            return r;
        }

        public static int Rank => RankOf(Xp);
        public static string RankName(int r) => Loc.T(Ranks[Mathf.Clamp(r, 0, Ranks.Length - 1)]);

        /// <summary>How far through this rank toward the next (1 at the top rank), and the XP the next one needs.</summary>
        public static float RankProgress(int xp, out int nextXp)
        {
            int r = RankOf(xp);
            if (r >= RankXp.Length - 1)
            {
                nextXp = RankXp[r];
                return 1f;
            }
            nextXp = RankXp[r + 1];
            return Mathf.Clamp01((xp - RankXp[r]) / (float)(RankXp[r + 1] - RankXp[r]));
        }

        // ------------------------------------------------------------------ bests

        public static long BestCombo => long.TryParse(PlayerPrefs.GetString("bestCombo", "0"), out long v) ? v : 0;
        public static float BestGrind => PlayerPrefs.GetFloat("bestGrind", 0f);
        public static float BestManual => PlayerPrefs.GetFloat("bestManual", 0f);

        static void Best(string key, float value)
        {
            if (value <= PlayerPrefs.GetFloat(key, 0f)) return;
            PlayerPrefs.SetFloat(key, value);
        }

        // ------------------------------------------------------------------ events

        /// <summary>A game against the computer ended (level 0-2: easy, medium, hard).</summary>
        public static void GameEnded(int level, bool won)
        {
            PlayerPrefs.SetInt("games", Games + 1);
            if (won && level >= 0 && level < WinXp.Length) PlayerPrefs.SetInt("wins" + level, Wins(level) + 1);
            PlayerPrefs.Save();
            dirty = true;
        }

        /// <summary>Something that counts toward the rank was saved (a lesson, a goal): look for a rank-up.</summary>
        public static void Changed() => dirty = true;

        void Update()
        {
            if (!dirty || hud == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            if (hud.Flashing) return;   // after the goal's own message
            dirty = false;
            int xp = Xp, rank = RankOf(xp), shown = PlayerPrefs.GetInt("careerRank", 0);
            if (rank <= shown) return;
            PlayerPrefs.SetInt("careerRank", rank);
            PlayerPrefs.Save();
            hud.Flash(Loc.T("Rank up!"), RankName(rank) + "  ·  " + xp.ToString("N0") + " XP", Ui.Accent);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }
    }
}
