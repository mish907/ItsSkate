using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Spot goals: watches what the player's skater does (landings, grinds, manuals, banked combos, speed) and ticks
    /// off the current map's goals (<see cref="Goal"/>). Done goals are saved on the phone, per map.
    /// </summary>
    public class GoalTracker : MonoBehaviour
    {
        Game game;
        Skater skater;
        ScoreKeeper score;
        Hud hud;
        City city;
        int map;
        readonly HashSet<string> done = new HashSet<string>();

        public IReadOnlyList<Goal> Goals => city != null ? city.Goals : (IReadOnlyList<Goal>)new List<Goal>();
        public bool IsDone(Goal g) => done.Contains(g.Id);
        public int DoneCount
        {
            get
            {
                int n = 0;
                if (city != null) foreach (Goal g in city.Goals) if (done.Contains(g.Id)) n++;
                return n;
            }
        }

        public void Init(Game g, Skater s, ScoreKeeper sc, Hud h)
        {
            game = g;
            skater = s;
            score = sc;
            hud = h;
            skater.AirLanded += OnAir;
            skater.GrindEnded += OnGrind;
            skater.ManualEnded += OnManual;
            score.Banked += OnBanked;
        }

        /// <summary>The map changed: its goals, and which of them are done.</summary>
        public void SetMap(City c, int m)
        {
            city = c;
            map = m;
            done.Clear();
            string saved = PlayerPrefs.GetString("goals" + m, "");
            foreach (string id in saved.Split('\n'))
                if (id.Length > 0) done.Add(id);
            // how many goals this map has, for the career's totals
            if (c != null && PlayerPrefs.GetInt("goalTotal" + m, -1) != c.Goals.Count)
            {
                PlayerPrefs.SetInt("goalTotal" + m, c.Goals.Count);
                PlayerPrefs.Save();
            }
        }

        /// <summary>"2 of 4 goals here" for a spot, or null if it has none.</summary>
        public string SpotSummary(string spot)
        {
            if (city == null) return null;
            int n = 0, d = 0;
            foreach (Goal g in city.Goals)
                if (g.Spot == spot)
                {
                    n++;
                    if (done.Contains(g.Id)) d++;
                }
            if (n == 0) return null;
            return d == n ? Loc.F("ALL {0} GOALS DONE", n) : Loc.F("{0} OF {1} GOALS DONE", d, n);
        }

        bool Active => city != null && skater != null && !skater.Npc && skater.Showroom == 0;

        void Complete(Goal g)
        {
            if (done.Contains(g.Id)) return;
            done.Add(g.Id);
            PlayerPrefs.SetString("goals" + map, string.Join("\n", done));
            PlayerPrefs.Save();
            Career.Changed();
            int total = city.Goals.Count, n = DoneCount;
            hud.Flash(Loc.T("Goal!"), Loc.T(g.Text) + "  ·  " + n + " / " + total, Ui.Accent);
        }

        void OnAir(AirRecord r)
        {
            if (!Active) return;
            foreach (Goal g in city.Goals)
            {
                if (done.Contains(g.Id)) continue;
                switch (g.Kind)
                {
                    case GoalKind.Trick:
                        if (!r.Popped && !r.HasTrick) break;
                        if (!g.AnyTrick && !(r.HasTrick && r.Trick == g.Trick) && !(r.HasLate && r.Late == g.Trick)) break;
                        if (!g.A.Contains(r.Takeoff)) break;
                        if (g.HasB && !g.B.Contains(r.Landing)) break;
                        if (r.Drop < g.Min) break;
                        Complete(g);
                        break;
                    case GoalKind.Gap:
                        if ((g.A.Contains(r.Takeoff) && g.B.Contains(r.Landing)) || (g.B.Contains(r.Takeoff) && g.A.Contains(r.Landing)))
                            Complete(g);
                        break;
                    case GoalKind.Air:
                        if (g.A.Contains(r.Takeoff) && r.Peak >= g.Min) Complete(g);
                        break;
                }
            }
        }

        void OnGrind(GrindRail rail, string name, float metres)
        {
            if (!Active || rail == null) return;
            Vector3 mid = (rail.A + rail.B) * 0.5f;
            foreach (Goal g in city.Goals)
            {
                if (done.Contains(g.Id) || g.Kind != GoalKind.Grind) continue;
                if (metres < g.Min) continue;
                if (!g.A.Contains(mid) && !g.A.Contains(skater.transform.position)) continue;
                if (g.Grind != null && name.IndexOf(g.Grind, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                Complete(g);
            }
        }

        void OnManual(float seconds, Vector3 start, Vector3 end)
        {
            if (!Active) return;
            foreach (Goal g in city.Goals)
            {
                if (done.Contains(g.Id) || g.Kind != GoalKind.Manual) continue;
                if (g.A.Contains(start) && g.A.Contains(end) && Vector3.Distance(start, end) >= g.Min) Complete(g);
            }
        }

        void OnBanked(long value, string text)
        {
            if (!Active) return;
            Vector3 p = skater.transform.position;
            foreach (Goal g in city.Goals)
            {
                if (done.Contains(g.Id) || g.Kind != GoalKind.Combo) continue;
                if (value >= g.Min && g.A.Contains(p)) Complete(g);
            }
        }

        void Update()
        {
            if (!Active || skater.State == SkaterState.Bail) return;
            Vector3 p = skater.transform.position;
            float v = skater.Speed;
            foreach (Goal g in city.Goals)
            {
                if (g.Kind != GoalKind.Speed || done.Contains(g.Id)) continue;
                if (v >= g.Min && g.A.Contains(p)) Complete(g);
            }
        }
    }
}
