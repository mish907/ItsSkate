using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace FlickCity
{
    public enum MusicSource { Off, MyMusic, Spotify, YouTubeMusic }

    /// <summary>
    /// Music while you skate (main menu → Music). Three ways:
    /// <list type="bullet">
    /// <item>My music: songs (MP3, OGG, WAV) from a folder on the phone or computer. The folders that have songs in them
    /// are found under Music and Download (three levels down) and picked with ‹ ›; "All music" plays every one. Played
    /// here, streamed from the file, in order or shuffled, at Settings → Sound → Music's volume, and heard in recordings.
    /// On Android it asks to read the phone's audio first (READ_MEDIA_AUDIO, or READ_EXTERNAL_STORAGE before Android 13;
    /// both in the manifest, RecorderManifest).</item>
    /// <item>Spotify or YouTube Music: there's no way to play those inside another app without their own SDKs and keys,
    /// so the menu opens the app (or its web player on a computer) to pick a playlist, and the game plays alongside
    /// it (the game doesn't take the phone's audio focus: Mute Other Audio Sources is off). Play / pause, next and
    /// previous send the media keys, so they work on whatever app is playing.</item>
    /// </list>
    /// Saved in PlayerPrefs: "musicSrc", "musicFolder" (a path, or "" for all), "musicShuffle".
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        public static readonly string[] SourceNames = { "OFF", "MY MUSIC", "SPOTIFY", "YOUTUBE MUSIC" };
        /// <summary>The apps' own names, for sentences ("Pick a playlist in Spotify").</summary>
        public static readonly string[] AppNames = { null, null, "Spotify", "YouTube Music" };
        static readonly string[] Packages = { null, null, "com.spotify.music", "com.google.android.apps.youtube.music" };
        static readonly string[] WebPlayers = { null, null, "https://open.spotify.com", "https://music.youtube.com" };
        static readonly string[] Extensions = { ".mp3", ".ogg", ".wav" };
        const int MaxDepth = 3, MaxFolders = 80, MaxFiles = 3000;

        public class Folder
        {
            public string Path, Name;
            public List<string> Files = new List<string>();
        }

        public MusicSource Source { get; private set; }
        public bool Shuffle { get; private set; }
        /// <summary>The folders with songs, "All music" first; empty until scanned (or with no songs).</summary>
        public readonly List<Folder> Folders = new List<Folder>();
        public int FolderIndex { get; private set; }
        public bool Scanning { get; private set; }
        public bool Scanned { get; private set; }
        public bool NoPermission { get; private set; }
        /// <summary>The song playing (or paused), without its extension; null when none.</summary>
        public string NowPlaying { get; private set; }
        public bool Paused { get; private set; }
        /// <summary>Goes up whenever something the menu shows changes (a scan ends, a song starts).</summary>
        public int Version { get; private set; }

        Hud hud;
        AudioSource audioSource;
        UnityWebRequest request;   // kept until the next song: the clip streams from it
        readonly List<string> queue = new List<string>();
        int queueAt = -1;
        bool loading;
        float toast;
        GUIStyle toastStyle;
        int toastFor;
        Task<List<Folder>> scan;
        string savedFolder;

        public void Init(Hud h)
        {
            hud = h;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
            audioSource.priority = 0;   // never the voice that gets dropped
            audioSource.ignoreListenerPause = true;
            Source = (MusicSource)Mathf.Clamp(PlayerPrefs.GetInt("musicSrc", 0), 0, SourceNames.Length - 1);
            Shuffle = PlayerPrefs.GetInt("musicShuffle", 1) == 1;
            savedFolder = PlayerPrefs.GetString("musicFolder", "");
            if (Source == MusicSource.MyMusic) Rescan(true);
        }

        // ------------------------------------------------------------------ the menu's controls

        public void CycleSource(int d)
        {
            int n = SourceNames.Length;
            SetSource((MusicSource)(((int)Source + (d == 0 ? 1 : d) + n) % n));
        }

        public void SetSource(MusicSource s)
        {
            if (s == Source) return;
            Source = s;
            PlayerPrefs.SetInt("musicSrc", (int)s);
            PlayerPrefs.Save();
            StopLocal();
            if (s == MusicSource.MyMusic) Rescan(true);
            Version++;
        }

        public void CycleFolder(int d)
        {
            if (Folders.Count == 0) return;
            FolderIndex = (FolderIndex + (d == 0 ? 1 : d) + Folders.Count) % Folders.Count;
            savedFolder = Folders[FolderIndex].Path;
            PlayerPrefs.SetString("musicFolder", savedFolder);
            PlayerPrefs.Save();
            StartFolder();
        }

        public void ToggleShuffle()
        {
            Shuffle = !Shuffle;
            PlayerPrefs.SetInt("musicShuffle", Shuffle ? 1 : 0);
            PlayerPrefs.Save();
            if (Source == MusicSource.MyMusic && Folders.Count > 0) StartFolder();
        }

        public void PlayPause()
        {
            if (Source == MusicSource.MyMusic)
            {
                if (NowPlaying == null) StartFolder();
                else if (Paused)
                {
                    audioSource.UnPause();
                    Paused = false;
                }
                else
                {
                    audioSource.Pause();
                    Paused = true;
                }
                Version++;
            }
            else if (Source != MusicSource.Off) MediaKey(MediaKeys.PlayPause);
        }

        public void Next()
        {
            if (Source == MusicSource.MyMusic) PlayAt(queueAt + 1);
            else if (Source != MusicSource.Off) MediaKey(MediaKeys.Next);
        }

        public void Previous()
        {
            if (Source == MusicSource.MyMusic)
            {
                // a few seconds in, back to the start of this song; else the one before
                // (played again rather than rewound: a streamed clip can't always seek)
                PlayAt(audioSource.clip != null && audioSource.time > 4f ? queueAt : queueAt - 1);
            }
            else if (Source != MusicSource.Off) MediaKey(MediaKeys.Previous);
        }

        /// <summary>Opens Spotify or YouTube Music (the app on a phone, the web player on a computer).</summary>
        public void OpenApp()
        {
            int s = (int)Source;
            if (Packages[s] == null) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaObject activity = UnityEngine.Android.AndroidApplication.currentActivity;
                using (AndroidJavaObject pm = activity.Call<AndroidJavaObject>("getPackageManager"))
                using (AndroidJavaObject intent = pm.Call<AndroidJavaObject>("getLaunchIntentForPackage", Packages[s]))
                {
                    if (intent != null)
                    {
                        activity.Call("startActivity", intent);
                        return;
                    }
                }
                // not installed: its page in the Play Store
                Application.OpenURL("https://play.google.com/store/apps/details?id=" + Packages[s]);
                return;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Flick City] Music: couldn't open the app: " + e.Message);
            }
#endif
            Application.OpenURL(WebPlayers[s]);
        }

        public string FolderName => Folders.Count == 0 ? null : FolderIndex == 0 ? Loc.T("ALL MUSIC") : Folders[FolderIndex].Name;
        public int SongCount => Folders.Count == 0 ? 0 : Folders[FolderIndex].Files.Count;

        // ------------------------------------------------------------------ finding the songs

        /// <summary>Looks for folders with songs again (on Android, asking to read the phone's audio first).</summary>
        public void Rescan(bool play)
        {
            if (Scanning) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            string perm = AndroidSdk >= 33 ? "android.permission.READ_MEDIA_AUDIO" : UnityEngine.Android.Permission.ExternalStorageRead;
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(perm))
            {
                var cb = new UnityEngine.Android.PermissionCallbacks();
                cb.PermissionGranted += _ => { NoPermission = false; StartScan(play); };
                cb.PermissionDenied += _ => { NoPermission = true; Scanned = true; Version++; };
                cb.PermissionDeniedAndDontAskAgain += _ => { NoPermission = true; Scanned = true; Version++; };
                UnityEngine.Android.Permission.RequestUserPermission(perm, cb);
                return;
            }
#endif
            NoPermission = false;
            StartScan(play);
        }

        bool playAfterScan;

        void StartScan(bool play)
        {
            Scanning = true;
            playAfterScan = play;
            List<string> roots = Roots();
            scan = Task.Run(() => Scan(roots));
            Version++;
        }

        static List<string> Roots()
        {
            var roots = new List<string>();
#if UNITY_ANDROID && !UNITY_EDITOR
            string storage = "/storage/emulated/0";
            try
            {
                using (var env = new AndroidJavaClass("android.os.Environment"))
                using (AndroidJavaObject dir = env.CallStatic<AndroidJavaObject>("getExternalStorageDirectory"))
                    storage = dir.Call<string>("getAbsolutePath");
            }
            catch (Exception) { }
            foreach (string d in new[] { "Music", "Download", "Downloads", "Audio", "Podcasts" }) roots.Add(Path.Combine(storage, d));
            roots.Add(Path.Combine(Application.persistentDataPath, "Music"));
#else
            roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(home)) roots.Add(Path.Combine(home, "Downloads"));
            roots.Add(Path.Combine(Application.persistentDataPath, "Music"));
#endif
            return roots;
        }

        // on a worker thread: no Unity calls in here
        static List<Folder> Scan(List<string> roots)
        {
            var found = new List<Folder>();
            var all = new Folder { Path = "" };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !seen.Add(root)) continue;
                string parent = Path.GetDirectoryName(root.TrimEnd('/', '\\')) ?? "";
                Walk(root, parent, 0, found, all);
            }
            found.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            if (all.Files.Count > 0) found.Insert(0, all);
            return found;
        }

        static void Walk(string dir, string parent, int depth, List<Folder> found, Folder all)
        {
            if (found.Count >= MaxFolders || all.Files.Count >= MaxFiles) return;
            string[] files, dirs;
            try
            {
                if (!Directory.Exists(dir)) return;
                files = Directory.GetFiles(dir);
                dirs = depth < MaxDepth ? Directory.GetDirectories(dir) : new string[0];
            }
            catch (Exception)
            {
                return;   // not allowed to look in there
            }
            var here = new Folder { Path = dir, Name = Relative(dir, parent) };
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (string f in files)
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (Array.IndexOf(Extensions, ext) < 0) continue;
                here.Files.Add(f);
                if (all.Files.Count < MaxFiles) all.Files.Add(f);
            }
            if (here.Files.Count > 0) found.Add(here);
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
            foreach (string d in dirs)
            {
                string n = Path.GetFileName(d);
                if (n.StartsWith(".")) continue;   // hidden (thumbnails, app caches)
                Walk(d, parent, depth + 1, found, all);
            }
        }

        // "Music/Rock" from the storage root, with a slash either way round shown as " / "
        static string Relative(string dir, string parent)
        {
            string r = dir.Length > parent.Length && dir.StartsWith(parent, StringComparison.OrdinalIgnoreCase) ? dir.Substring(parent.Length) : dir;
            return r.Trim('/', '\\').Replace("\\", " / ").Replace("/", " / ");
        }

        // ------------------------------------------------------------------ playing

        void StartFolder()
        {
            if (Folders.Count == 0) return;
            queue.Clear();
            queue.AddRange(Folders[FolderIndex].Files);
            if (Shuffle)
                for (int i = queue.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (queue[i], queue[j]) = (queue[j], queue[i]);
                }
            PlayAt(0);
        }

        void PlayAt(int i)
        {
            if (queue.Count == 0)
            {
                StartFolder();
                if (queue.Count == 0) return;
            }
            queueAt = (i % queue.Count + queue.Count) % queue.Count;
            StopAllCoroutines();
            StartCoroutine(Load(queue[queueAt]));
        }

        static AudioType TypeOf(string file)
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            return ext == ".ogg" ? AudioType.OGGVORBIS : ext == ".wav" ? AudioType.WAV : AudioType.MPEG;
        }

        IEnumerator Load(string file)
        {
            loading = true;
            Paused = false;
            ReleaseClip();
            var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(file).AbsoluteUri, TypeOf(file));
            ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true;   // not decoded into memory all at once
            request = req;
            yield return req.SendWebRequest();
            loading = false;
            if (req != request) yield break;   // another song was picked meanwhile
            AudioClip clip = null;
            if (req.result == UnityWebRequest.Result.Success)
            {
                try { clip = DownloadHandlerAudioClip.GetContent(req); }
                catch (Exception e) { Debug.LogWarning("[Flick City] Music: " + e.Message); }
            }
            if (clip == null)
            {
                Debug.LogWarning("[Flick City] Music: couldn't play " + file + " (" + req.error + ")");
                skipped++;
                if (skipped < queue.Count) PlayAt(queueAt + 1);   // the next one, unless none of them play
                else NowPlaying = null;
                Version++;
                yield break;
            }
            skipped = 0;
            audioSource.clip = clip;
            audioSource.volume = Volumes.Get(SoundKind.Music);
            audioSource.Play();
            NowPlaying = Path.GetFileNameWithoutExtension(file);
            toast = 4f;
            Version++;
        }

        int skipped;

        void ReleaseClip()
        {
            if (audioSource.clip != null)
            {
                audioSource.Stop();
                AudioClip old = audioSource.clip;
                audioSource.clip = null;
                Destroy(old);
            }
            if (request != null)
            {
                request.Dispose();
                request = null;
            }
        }

        void StopLocal()
        {
            StopAllCoroutines();
            loading = false;
            ReleaseClip();
            NowPlaying = null;
            Paused = false;
            queue.Clear();
            queueAt = -1;
        }

        void Update()
        {
            if (scan != null && scan.IsCompleted)
            {
                Folders.Clear();
                if (scan.Status == TaskStatus.RanToCompletion) Folders.AddRange(scan.Result);
                scan = null;
                Scanning = false;
                Scanned = true;
                FolderIndex = Mathf.Max(0, Folders.FindIndex(f => f.Path == savedFolder));
                Version++;
                if (playAfterScan && Source == MusicSource.MyMusic && NowPlaying == null) StartFolder();
            }

            if (Source != MusicSource.MyMusic) return;
            audioSource.volume = Volumes.Get(SoundKind.Music);
            // the song ended: the next one (a paused song, or one still loading, hasn't)
            if (NowPlaying != null && !Paused && !loading && audioSource.clip != null && !audioSource.isPlaying && Application.isFocused)
                PlayAt(queueAt + 1);
            if (toast > 0f) toast -= Time.unscaledDeltaTime;
        }

        void OnDestroy() => ReleaseClip();

        // the song's name for a few seconds when it starts, under the score
        void OnGUI()
        {
            if (toast <= 0f || NowPlaying == null || hud == null || hud.MenuVisible || hud.HelpVisible) return;
            float u = Ui.Unit;
            if (toastStyle == null || toastFor != Screen.height)
            {
                toastFor = Screen.height;
                toastStyle = Ui.Style(Mathf.RoundToInt(u * 0.55f), TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            Rect safe = Ui.SafeRect();
            float a = Mathf.Clamp01(toast / 0.6f) * Mathf.Clamp01((4f - toast) / 0.3f);
            var r = new Rect(safe.x + u * 0.6f, safe.y + u * 2.25f, u * 12f, u * 0.6f);
            Ui.Text(r, "♪  " + NowPlaying, toastStyle, new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, a), Ui.Fit("♪  " + NowPlaying, toastStyle, r.width));
        }

        // ------------------------------------------------------------------ media keys (for the other apps)

        enum MediaKeys { PlayPause, Next, Previous }

#if UNITY_ANDROID && !UNITY_EDITOR
        static int AndroidSdk
        {
            get
            {
                try
                {
                    using (var v = new AndroidJavaClass("android.os.Build$VERSION")) return v.GetStatic<int>("SDK_INT");
                }
                catch (Exception) { return 33; }
            }
        }
#endif

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
#endif

        static void MediaKey(MediaKeys k)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // KeyEvent.KEYCODE_MEDIA_PLAY_PAUSE, _NEXT, _PREVIOUS, pressed and let go, through the AudioManager
            int code = k == MediaKeys.PlayPause ? 85 : k == MediaKeys.Next ? 87 : 88;
            try
            {
                AndroidJavaObject activity = UnityEngine.Android.AndroidApplication.currentActivity;
                using (AndroidJavaObject am = activity.Call<AndroidJavaObject>("getSystemService", "audio"))
                using (var down = new AndroidJavaObject("android.view.KeyEvent", 0, code))
                using (var up = new AndroidJavaObject("android.view.KeyEvent", 1, code))
                {
                    am.Call("dispatchMediaKeyEvent", down);
                    am.Call("dispatchMediaKeyEvent", up);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Flick City] Music: media key: " + e.Message);
            }
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // VK_MEDIA_PLAY_PAUSE, VK_MEDIA_NEXT_TRACK, VK_MEDIA_PREV_TRACK
            byte vk = (byte)(k == MediaKeys.PlayPause ? 0xB3 : k == MediaKeys.Next ? 0xB0 : 0xB1);
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, 2, UIntPtr.Zero);
#endif
        }
    }
}
