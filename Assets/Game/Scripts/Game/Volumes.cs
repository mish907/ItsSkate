using UnityEngine;

namespace FlickCity
{
    public enum SoundKind { Master, Board, City, Music }

    /// <summary>
    /// How loud each kind of sound is, set in Settings → Sound: everything (AudioListener.volume), the board (SkateAudio:
    /// wheels, pops, grinds, the other skaters' boards too), the city around you (Ambience) and the music (MusicPlayer).
    /// Each is 0 to 10 steps, saved in PlayerPrefs ("vol0".."vol3"). Unity has no mixer made in code, so the board, the
    /// city and the music multiply their own volumes by <see cref="Get"/>.
    /// </summary>
    public static class Volumes
    {
        public const int Steps = 10;
        static readonly int[] Defaults = { 10, 10, 8, 6 };

        static int[] levels;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => levels = null;

        static int[] Levels
        {
            get
            {
                if (levels == null)
                {
                    levels = new int[Defaults.Length];
                    for (int i = 0; i < levels.Length; i++) levels[i] = Mathf.Clamp(PlayerPrefs.GetInt("vol" + i, Defaults[i]), 0, Steps);
                    // the old on / off switch: off stays off
                    if (!PlayerPrefs.HasKey("vol0") && PlayerPrefs.GetInt("sound", 1) == 0) levels[0] = 0;
                }
                return levels;
            }
        }

        public static int Level(SoundKind k) => Levels[(int)k];

        /// <summary>0 to 1, on a curve so the low steps are still quiet (ears hear loudness roughly by the square).</summary>
        public static float Get(SoundKind k)
        {
            float t = Level(k) / (float)Steps;
            return t * t;
        }

        public static void Step(SoundKind k, int d)
        {
            int[] l = Levels;
            l[(int)k] = Mathf.Clamp(l[(int)k] + d, 0, Steps);
            PlayerPrefs.SetInt("vol" + (int)k, l[(int)k]);
            PlayerPrefs.Save();
            Apply();
        }

        /// <summary>Sets the master volume; the others are read by their players every frame.</summary>
        public static void Apply() => AudioListener.volume = Get(SoundKind.Master);

        /// <summary>The level as a percentage, for the menu.</summary>
        public static string Percent(SoundKind k) => Level(k) * 100 / Steps + "%";
    }
}
