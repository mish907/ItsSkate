using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The frame-rate readout for playtesting (Settings → Show FPS, off by default): the frames per second over the
    /// last half second, and the slowest frame in that time as a rate too, so a hitch shows even when the average
    /// looks fine. Counted in real time, so it keeps counting while the game is paused (the menu, the park editor).
    /// The game asks for 60 frames a second (Game), so 60 is the most it shows. The HUD ticks it every frame and draws
    /// it under the speed; the park editor draws it under its piece count.
    /// </summary>
    public static class FrameRate
    {
        const float Window = 0.5f;

        static float elapsed, slowest;
        static int frames, average, lastFrame = -1;
        static string text = "";
        static int shown = -1;   // -1: not read from PlayerPrefs yet

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            elapsed = slowest = 0f;
            frames = average = 0;
            lastFrame = shown = -1;
            text = "";
        }

        public static bool Shown
        {
            get
            {
                if (shown < 0) shown = PlayerPrefs.GetInt("fps", 0) == 1 ? 1 : 0;
                return shown == 1;
            }
            set
            {
                shown = value ? 1 : 0;
                PlayerPrefs.SetInt("fps", shown);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Counts this frame. Safe to call more than once a frame.</summary>
        public static void Tick()
        {
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            frames++;
            slowest = Mathf.Max(slowest, dt);
            if (elapsed < Window) return;
            average = Mathf.RoundToInt(frames / elapsed);
            int worst = Mathf.RoundToInt(1f / Mathf.Max(slowest, 1e-4f));
            text = average + " FPS  ·  WORST " + worst;   // made here, not in OnGUI, so drawing makes no garbage
            elapsed = slowest = 0f;
            frames = 0;
        }

        /// <summary>White when smooth (50 or more), gold when it drops, red under 30.</summary>
        public static void Draw(Rect r, GUIStyle style, float scale)
        {
            if (!Shown || text.Length == 0) return;
            Color c = average >= 50 ? new Color(1f, 1f, 1f, 0.85f) : average >= 30 ? Ui.Accent : Ui.BailRed;
            Ui.Text(r, text, style, c, scale);
        }
    }
}
