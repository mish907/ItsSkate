using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Combo scoring: every trick, grind, manual and grab you link adds to the combo.
    /// Combo score = points × number of elements. Rolling away normally banks it; bailing loses it.
    /// </summary>
    public class ScoreKeeper
    {
        public long Total { get; private set; }
        public long BestCombo { get; private set; }
        public int BestSlam;

        public event Action<long, string> Banked;
        public event Action<string> Lost;

        readonly List<string> parts = new List<string>();
        readonly List<float> partPoints = new List<float>();
        float points;
        int count;
        bool holding;
        string holdName;
        float holdPoints, holdRate, holdElapsed;
        float rollTimer;

        public bool HasCombo => count > 0 || holding;
        public string HoldName => holding ? holdName : null;

        public long ComboValue
        {
            get
            {
                float p = points + (holding ? holdPoints : 0f);
                int n = count + (holding ? 1 : 0);
                return (long)Mathf.Round(p) * n;
            }
        }

        public int ComboCount => count + (holding ? 1 : 0);

        public string ComboText
        {
            get
            {
                var sb = new StringBuilder();
                int start = Mathf.Max(0, parts.Count - 5);
                if (start > 0) sb.Append("... + ");
                for (int i = start; i < parts.Count; i++)
                {
                    if (i > start) sb.Append(" + ");
                    sb.Append(parts[i]);
                }
                if (holding)
                {
                    if (parts.Count > 0) sb.Append(" + ");
                    sb.Append(holdName);
                }
                return sb.ToString();
            }
        }

        /// <summary>Every part of the combo, not just the last few (to compare two tricks in a challenge).</summary>
        public string FullText
        {
            get
            {
                var sb = new StringBuilder();
                for (int i = 0; i < parts.Count; i++)
                {
                    if (i > 0) sb.Append(" + ");
                    sb.Append(parts[i]);
                }
                if (holding)
                {
                    if (parts.Count > 0) sb.Append(" + ");
                    sb.Append(holdName);
                }
                return sb.ToString();
            }
        }

        /// <summary>The whole of the last combo that was banked or lost.</summary>
        public string LastFullText { get; private set; } = "";

        /// <returns>The part's index in this combo, for <see cref="ReplacePart"/> and <see cref="MergePart"/>.</returns>
        public int Add(string name, float pts)
        {
            parts.Add(name);
            partPoints.Add(pts);
            points += pts;
            count++;
            rollTimer = 0f;
            return parts.Count - 1;
        }

        /// <summary>Swaps a trick for a bigger one (a kickflip that became a double kickflip).</summary>
        public void ReplacePart(int index, string name, float pts)
        {
            if (index < 0 || index >= parts.Count) return;
            points += pts - partPoints[index];
            parts[index] = name;
            partPoints[index] = pts;
        }

        /// <summary>
        /// Folds another element into an existing part under a new name ("Kickflip" + "BS 180" = "BS Flip").
        /// It still counts as two elements for the multiplier.
        /// </summary>
        public bool MergePart(int index, string name, float extraPts)
        {
            if (index < 0 || index >= parts.Count) return false;
            parts[index] = name;
            partPoints[index] += extraPts;
            points += extraPts;
            count++;
            rollTimer = 0f;
            return true;
        }

        public int PartCount => parts.Count;

        public void BeginHold(string name, float basePoints, float perSecond)
        {
            EndHold();
            holding = true;
            holdName = name;
            holdPoints = basePoints;
            holdRate = perSecond;
            holdElapsed = 0f;
            rollTimer = 0f;
        }

        public void RenameHold(string name, float perSecond)
        {
            if (!holding || name == holdName) return;
            holdName = name;
            holdRate = perSecond;
        }

        public void EndHold()
        {
            if (!holding) return;
            holding = false;
            Add(holdName, holdPoints);
        }

        public float HoldSeconds => holding && holdRate > 0f ? holdElapsed : 0f;

        /// <summary>Drops the current hold without scoring it (a manual that was only a wobble).</summary>
        public void CancelHold() => holding = false;

        public void Landed() => rollTimer = 0f;

        /// <param name="rollingNormally">On the ground, not manualling or grinding.</param>
        public void Tick(float dt, bool rollingNormally)
        {
            if (holding)
            {
                holdPoints += holdRate * dt;
                holdElapsed += dt;
            }
            if (!HasCombo || holding) return;
            if (!rollingNormally) { rollTimer = 0f; return; }
            rollTimer += dt;
            if (rollTimer > 0.85f) Bank();
        }

        void Bank()
        {
            long value = ComboValue;
            string text = ComboText;
            LastFullText = FullText;
            Total += value;
            if (value > BestCombo) BestCombo = value;
            Clear();
            Banked?.Invoke(value, text);
        }

        public void Bail()
        {
            LastFullText = FullText;
            if (HasCombo) Lost?.Invoke(ComboText);
            Clear();
        }

        public void Clear()
        {
            parts.Clear();
            partPoints.Clear();
            points = 0f;
            count = 0;
            holding = false;
            rollTimer = 0f;
        }
    }
}
