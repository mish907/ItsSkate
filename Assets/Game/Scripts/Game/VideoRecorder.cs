using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Records a video of the game on the phone: the REC button at the top right starts it (Android asks once each time
    /// whether the game may record the screen), and pressing it again stops it and saves the video, with the game's
    /// sound, to the phone's gallery under Movies / Flick City. The recording itself is done by the Android plugin in
    /// Assets/Game/Plugins/Android (ScreenRecorder.java and the rest); this side starts and stops it, feeds it the
    /// game's sound (<see cref="AudioTap"/> on the audio listener), and tells the player how it went. Going out of the
    /// game while recording stops it, so nothing but the game ends up in the video.
    /// On a PC the button only says that recording is a phone feature.
    /// </summary>
    public class VideoRecorder : MonoBehaviour
    {
        public enum State { Idle, Asking, Recording, Saving }

        public State Current { get; private set; }
        /// <summary>How long the recording has been going, in seconds.</summary>
        public float Seconds { get; private set; }

        public static bool Supported => Application.platform == RuntimePlatform.Android;

        const string PluginClass = "flickcity.recorder.ScreenRecorder";

        Hud hud;
        AudioTap tap;
        int lastSerial;
        float pollTimer;
        short[] pcm = new short[4096];
        sbyte[] bytes = new sbyte[8192];
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaClass plugin;
        AndroidJavaClass Plugin => plugin ??= new AndroidJavaClass(PluginClass);
#endif

        public void Init(Hud h) => hud = h;

        /// <summary>
        /// What it tells the player ("Video saved"), for a screen that hides the HUD (the replay): while anything listens,
        /// it says it there instead of on the HUD.
        /// </summary>
        public event System.Action<string, string, Color> Spoke;

        void Say(string big, string small, Color color)
        {
            // the replay shows them itself while it's up (the HUD is hidden then, and would show them late)
            if (Spoke != null) Spoke(big, small, color);
            else hud.Flash(big, small, color);
        }

        /// <summary>The REC button: start recording, or stop and save.</summary>
        public void Toggle()
        {
            if (!Supported)
            {
                Say(Loc.T("Recording works on the phone"), "", Color.white);
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (Current == State.Recording)
                {
                    Plugin.CallStatic("stop");
                    Current = State.Saving;
                    return;
                }
                if (Current != State.Idle) return;
                EnsureTap();
                lastSerial = Plugin.CallStatic<int>("getMessageSerial");
                AndroidJavaObject activity = UnityEngine.Android.AndroidApplication.currentActivity;
                if (Plugin.CallStatic<bool>("start", activity, AudioSettings.outputSampleRate, tap.Channels))
                {
                    Current = State.Asking;
                    Seconds = 0f;
                }
                else Poll();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Flick City] Recording: " + e.Message);
                Current = State.Idle;
                Say(Loc.T("Couldn't record"), "", Ui.BailRed);
            }
#endif
        }

        // the game's sound comes from whatever is listening (the camera)
        void EnsureTap()
        {
            if (tap != null) return;
            AudioListener listener = FindAnyObjectByType<AudioListener>();
            GameObject host = listener != null ? listener.gameObject : gameObject;
            tap = host.GetComponent<AudioTap>();
            if (tap == null) tap = host.AddComponent<AudioTap>();
        }

        void Update()
        {
            if (Current == State.Idle) return;
            pollTimer -= Time.unscaledDeltaTime;
            if (pollTimer <= 0f)
            {
                pollTimer = 0.1f;
                Poll();
            }
            if (tap == null) return;
            tap.Capturing = Current == State.Recording;
            if (Current == State.Recording) SendSound();
        }

        void Poll()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                int state = Plugin.CallStatic<int>("getState");
                Seconds = Plugin.CallStatic<float>("getSeconds");
                if (Current != State.Saving || state != 2)
                    Current = state == 1 ? State.Asking : state == 2 ? State.Recording : state == 3 ? State.Saving : State.Idle;
                int serial = Plugin.CallStatic<int>("getMessageSerial");
                if (serial != lastSerial)
                {
                    lastSerial = serial;
                    Report(Plugin.CallStatic<string>("getMessage"));
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Flick City] Recording: " + e.Message);
                Current = State.Idle;
            }
#endif
        }

        void Report(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (message.StartsWith("saved:")) Say(Loc.T("Video saved"), Loc.T("in Movies / Flick City"), Ui.Accent);
            else if (message == "denied") Say(Loc.T("Not recording"), "", Color.white);
            else if (message == "short") Say(Loc.T("Too short to save"), "", Color.white);
            else
            {
                Debug.LogWarning("[Flick City] Recording failed: " + message);
                Say(Loc.T("Couldn't record"), "", Ui.BailRed);
            }
            if (tap != null) tap.Capturing = false;
        }

        // What the game played since the last frame, as 16-bit PCM, to the plugin's sound encoder.
        void SendSound()
        {
            int n = tap.Take(ref pcm);
            if (n <= 0) return;
            if (bytes.Length < n * 2) bytes = new sbyte[n * 2];
            for (int i = 0; i < n; i++)
            {
                short v = pcm[i];
                bytes[i * 2] = (sbyte)(v & 0xff);
                bytes[i * 2 + 1] = (sbyte)(v >> 8);
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            try { Plugin.CallStatic("writeAudio", bytes, n * 2); }
            catch (System.Exception e) { Debug.LogWarning("[Flick City] Recording sound: " + e.Message); }
#endif
        }

        // Leaving the game (home, another app) stops the recording: the screen capture would go on recording that too.
        void OnApplicationPause(bool paused)
        {
            if (paused && Current == State.Recording) Toggle();
        }
    }

    /// <summary>
    /// Sits on the audio listener and copies what the game plays (the mix, after everything) for the video recorder,
    /// as 16-bit samples, at most two channels. Runs on the audio thread; <see cref="Take"/> collects it on the main one.
    /// </summary>
    public class AudioTap : MonoBehaviour
    {
        readonly object gate = new object();
        readonly short[] ring = new short[48000 * 2 * 2];   // two seconds of stereo: plenty between two frames
        int count;
        volatile bool capturing;
        volatile int channels = 2;

        public int Channels => channels;

        public bool Capturing
        {
            get => capturing;
            set
            {
                if (capturing == value) return;
                capturing = value;
                lock (gate) count = 0;
            }
        }

        void OnAudioFilterRead(float[] data, int ch)
        {
            int outCh = ch >= 2 ? 2 : 1;
            channels = outCh;
            if (!capturing || ch <= 0) return;
            int frames = data.Length / ch;
            lock (gate)
            {
                for (int i = 0; i < frames && count + outCh <= ring.Length; i++)
                    for (int c = 0; c < outCh; c++)
                    {
                        float v = data[i * ch + c];
                        v = v > 1f ? 1f : v < -1f ? -1f : v;
                        ring[count++] = (short)(v * 32767f);
                    }
            }
        }

        /// <summary>Moves what has been collected into <paramref name="into"/> (grown if need be); returns how many samples.</summary>
        public int Take(ref short[] into)
        {
            lock (gate)
            {
                if (count == 0) return 0;
                if (into.Length < count) into = new short[count * 2];
                System.Array.Copy(ring, into, count);
                int n = count;
                count = 0;
                return n;
            }
        }
    }
}
