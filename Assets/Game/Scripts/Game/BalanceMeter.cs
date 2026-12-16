using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The balance meter (drawn by the HUD while a manual or a grind is being balanced, see <see cref="Skater.Balance"/>):
    /// a spirit level by the rider, a bubble to keep in the middle of its vial. On a rail it lies across above the head
    /// (lean left / right); in a manual it stands up beside the rider (lean forward / back), its far end, the one that
    /// throws you, marked red, the other end only putting the wheels down. The bubble warms from white through gold to
    /// red as it nears an end.
    /// </summary>
    public static class BalanceMeter
    {
        static readonly Color Vial = new Color(0f, 0f, 0f, 0.5f);
        static readonly Color Rim = new Color(1f, 1f, 1f, 0.55f);
        static readonly Color Danger = new Color(0.95f, 0.22f, 0.16f, 0.6f);
        static readonly Color Safe = new Color(1f, 1f, 1f, 0.18f);
        static readonly Color Notch = new Color(1f, 1f, 1f, 0.75f);

        // its last moment: kept so it can fade out where it was instead of vanishing
        static int lastKind;
        static float lastBalance, gone = 9f;
        static Rect lastRect;
        static int lastFallSide;

        public static void Draw(Skater skater, Rect safe, float u)
        {
            if (skater == null) return;
            int kind = skater.BalanceKind;
            float alpha = 1f;
            Rect vial;
            float b;
            int fall;
            if (kind != 0)
            {
                b = Mathf.Clamp(skater.Balance, -1f, 1f);
                fall = skater.BalanceFallSide;
                vial = Place(skater, kind, safe, u);
                lastKind = kind;
                lastBalance = b;
                lastRect = vial;
                lastFallSide = fall;
                gone = 0f;
            }
            else
            {
                // just ended: hold where it was a moment and fade (a fall shows the bubble at the end it went over)
                if (lastKind == 0) return;
                gone += Time.unscaledDeltaTime;
                if (gone > 0.45f)
                {
                    lastKind = 0;
                    return;
                }
                kind = lastKind;
                b = lastBalance;
                vial = lastRect;
                fall = lastFallSide;
                alpha = 1f - gone / 0.45f;
            }

            bool across = kind == 2;
            float len = across ? vial.width : vial.height;
            float thick = across ? vial.height : vial.width;

            Ui.Round(vial, Mult(Vial, alpha), thick * 0.5f);
            // the ends: on a rail both throw you; in a manual only one does
            float end = len * 0.2f;
            if (across)
            {
                Ui.Round(new Rect(vial.x, vial.y, end + thick * 0.5f, thick), Mult(Danger, alpha), thick * 0.5f);
                Ui.Round(new Rect(vial.xMax - end - thick * 0.5f, vial.y, end + thick * 0.5f, thick), Mult(Danger, alpha), thick * 0.5f);
            }
            else
            {
                Rect top = new Rect(vial.x, vial.y, thick, end + thick * 0.5f);
                Rect bottom = new Rect(vial.x, vial.yMax - end - thick * 0.5f, thick, end + thick * 0.5f);
                // forward (+) is up the screen
                Ui.Round(fall > 0 ? top : bottom, Mult(Danger, alpha), thick * 0.5f);
                Ui.Round(fall > 0 ? bottom : top, Mult(Safe, alpha), thick * 0.5f);
            }
            Ui.Ring(vial, Mult(Rim, alpha), Mathf.Max(1f, u * 0.05f), thick * 0.5f);

            // the two marks either side of the middle, where the bubble belongs
            float gap = thick * 0.75f, w = Mathf.Max(1f, u * 0.06f);
            Vector2 c = vial.center;
            if (across)
            {
                Ui.Fill(new Rect(c.x - gap - w * 0.5f, vial.y + thick * 0.2f, w, thick * 0.6f), Mult(Notch, alpha));
                Ui.Fill(new Rect(c.x + gap - w * 0.5f, vial.y + thick * 0.2f, w, thick * 0.6f), Mult(Notch, alpha));
            }
            else
            {
                Ui.Fill(new Rect(vial.x + thick * 0.2f, c.y - gap - w * 0.5f, thick * 0.6f, w), Mult(Notch, alpha));
                Ui.Fill(new Rect(vial.x + thick * 0.2f, c.y + gap - w * 0.5f, thick * 0.6f, w), Mult(Notch, alpha));
            }

            // the bubble
            float travel = len * 0.5f - thick * 0.5f;
            float d = thick * 0.82f;
            Vector2 at = across ? new Vector2(c.x + b * travel, c.y) : new Vector2(c.x, c.y - b * travel);
            float off = Mathf.Abs(b);
            Color col = off < 0.45f ? Color.white
                : off < 0.75f ? Color.Lerp(Color.white, Ui.Accent, (off - 0.45f) / 0.3f)
                : Color.Lerp(Ui.Accent, new Color(1f, 0.25f, 0.18f), (off - 0.75f) / 0.25f);
            Rect bubble = new Rect(at.x - d * 0.5f, at.y - d * 0.5f, d, d);
            Ui.Round(new Rect(bubble.x - 1f, bubble.y - 1f, d + 2f, d + 2f), new Color(0f, 0f, 0f, 0.5f * alpha), d * 0.5f + 1f);
            Ui.Round(bubble, Mult(col, alpha), d * 0.5f);
        }

        // Where the vial goes: by the rider as the camera sees them, kept inside the screen.
        static Rect Place(Skater skater, int kind, Rect safe, float u)
        {
            bool across = kind == 2;
            float len = u * (across ? 4.2f : 3.2f), thick = u * 0.46f;
            Vector2 c = new Vector2(safe.center.x, safe.y + safe.height * 0.42f);
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 p = skater.transform.position;
                Vector3 s = cam.WorldToScreenPoint(across ? p + Vector3.up * 2.05f : p + Vector3.up * 1.0f);
                if (s.z > 0.5f)
                {
                    c = new Vector2(s.x, Screen.height - s.y);
                    if (across) c.y -= thick * 0.5f;
                    else c.x += u * 1.9f;   // beside the body, to its right
                }
            }
            float w = across ? len : thick, h = across ? thick : len;
            c.x = Mathf.Clamp(c.x, safe.x + w * 0.5f + u * 0.3f, safe.xMax - w * 0.5f - u * 0.3f);
            c.y = Mathf.Clamp(c.y, safe.y + h * 0.5f + u * 2f, safe.yMax - h * 0.5f - u * 3f);
            return new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
        }

        static Color Mult(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
    }
}
