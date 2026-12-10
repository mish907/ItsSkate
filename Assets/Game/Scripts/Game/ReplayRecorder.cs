using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Keeps the last half minute of play for the replay (<see cref="ReplayEditor"/>). Every 60th of a second of game
    /// time it notes where the camera was and how every skater (you, a rival, a coach) stood: the rig's root in the
    /// world and each of its parts against its parent (a part takes room only once it has moved), how far the wheels
    /// have turned, the body's mesh (the built body swaps it for the other stance), the ragdoll of a bail, and the board's
    /// sound (the loops' state each sample, the one-shots as they play). Nothing is recorded while a menu, the Skater
    /// screen, the park editor or the replay itself is up: its clock stops, so the replay has no gaps, only a cut there.
    /// To show it, each skater's rig (and each ragdoll) is copied when its recording starts: meshes and bones only, no
    /// physics, no scripts, and materials of its own (a rival's go when it does, and the replay outlives it). <see cref="Pose"/> puts the copies where everything was at a moment, blending between the
    /// two samples either side, and <see cref="Show"/> hides the real skaters meanwhile.
    /// </summary>
    [DefaultExecutionOrder(10000)]   // after everything has moved for the frame, the camera too
    public class ReplayRecorder : MonoBehaviour
    {
        public const float Seconds = 30f;
        const float Step = 1f / 60f;
        const int Capacity = 1900;   // a little more than Seconds at 60 a second

        const byte Visible = 1, Cut = 2;

        // ---- per sample, at seq % Capacity
        readonly float[] times = new float[Capacity];
        readonly Vector3[] camPos = new Vector3[Capacity];
        readonly Quaternion[] camRot = new Quaternion[Capacity];
        readonly float[] camFov = new float[Capacity];
        readonly byte[] camFlags = new byte[Capacity];   // 1: the low camera (the fisheye), 2: a cut
        readonly Vector3[] focus = new Vector3[Capacity];    // what the camera followed: a skater, or their ragdoll
        readonly Vector3[] travel = new Vector3[Capacity];   // the way that skater was going, flat
        int newest = -1, oldest;

        // the recording's own clock: it runs with the game's, but stops while nothing is recorded
        float clock, rawLast;
        bool resume = true;

        readonly List<Actor> actors = new List<Actor>();
        readonly List<Track> tracks = new List<Track>();
        Transform shelf, hold;
        SkateCamera cam;
        Camera view;
        Skater main;
        bool showing;
        readonly List<(Renderer r, bool on)> hidden = new List<(Renderer, bool)>();
        readonly List<SkateAudio> muted = new List<SkateAudio>();

        /// <summary>While the replay is up: nothing is recorded.</summary>
        public bool Paused { get; set; }
        public bool HasSamples => newest >= 0;
        /// <summary>The recording's first and last moments, on its clock.</summary>
        public float Start => newest < 0 ? 0f : times[I(oldest)];
        public float End => newest < 0 ? 0f : times[I(newest)];
        public float Length => End - Start;

        static int I(int seq) => seq % Capacity;

        public void Init(SkateCamera c, Skater player)
        {
            cam = c;
            view = c.GetComponent<Camera>();
            main = player;
            shelf = new GameObject("Replay").transform;
            hold = new GameObject("Replay hold").transform;
            hold.gameObject.SetActive(false);
        }

        /// <summary>Forgets everything (a new map, a changed park, a new look).</summary>
        public void Clear()
        {
            foreach (Track t in tracks) t.Destroy();
            tracks.Clear();
            foreach (Actor a in actors) a.Destroy();
            actors.Clear();
            newest = -1;
            oldest = 0;
            resume = true;
        }

        void OnDestroy() => Clear();

        // ------------------------------------------------------------------ recording

        void LateUpdate()
        {
            if (cam == null) return;
            // menus and the like: nothing to record, and the next sample starts afresh
            if (Paused || cam.attract || cam.showroom || cam.editing || cam.replaying)
            {
                resume = true;
                return;
            }
            float now = Time.time;
            if (resume)
            {
                if (newest >= 0) clock += Step;
                rawLast = now;
                resume = false;
                Record(true);
                return;
            }
            float d = now - rawLast;
            if (d < Step * 0.9f) return;
            clock += d;
            rawLast = now;
            Record(false);
        }

        /// <summary>The clock a sound playing now gets: the next sample's.</summary>
        float Pending => clock + Mathf.Max(0f, Time.time - rawLast);

        void Record(bool cut)
        {
            // the player's new look: the old copies would show the wrong skater (and their meshes are gone)
            if (main != null && main.Rig != null)
            {
                Actor me = Find(main);
                if (me != null && me.RigVersion >= 0 && me.RigVersion != main.Rig.Version)
                {
                    Clear();
                    resume = false;
                    cut = true;
                }
            }

            int seq = newest + 1;
            int i = I(seq);
            times[i] = clock;
            Transform ct = cam.transform;
            bool jumped = newest >= 0 && (ct.position - camPos[I(newest)]).sqrMagnitude > 9f;
            camPos[i] = ct.position;
            camRot[i] = ct.rotation;
            camFov[i] = view != null ? view.fieldOfView : 60f;
            camFlags[i] = (byte)((cam.lowMode ? 1 : 0) | (cut || jumped ? 2 : 0));
            Skater followed = cam.target;
            focus[i] = followed != null ? followed.FocusPoint : ct.position;
            Vector3 tr = followed != null ? followed.TravelDirection : ct.forward;
            tr.y = 0f;
            travel[i] = tr.sqrMagnitude > 1e-4f ? tr.normalized : Vector3.forward;

            // skaters that came along since
            foreach (Skater s in Skater.All)
                if (s != null && s.Rig != null && Find(s) == null)
                    actors.Add(new Actor(s));

            foreach (Actor a in actors)
            {
                if (a.Gone) continue;
                if (a.Skater == null)
                {
                    // destroyed (a rival after the challenge): what's recorded stays until it's too old
                    a.Gone = true;
                    if (a.Rig != null) a.Rig.Live = false;
                    if (a.Rag != null) a.Rag.Live = false;
                    a.Rig = a.Rag = null;
                    continue;
                }
                SampleActor(a, seq, cut);
            }

            newest = seq;
            // keep Seconds of it, and no more than fits
            while (newest - oldest + 1 > Capacity || times[I(oldest)] < clock - Seconds) oldest++;
            Trim();
        }

        void SampleActor(Actor a, int seq, bool cut)
        {
            Skater s = a.Skater;
            SkaterRig rig = s.Rig;
            bool respawned = s.Respawns != a.Respawns;
            a.Respawns = s.Respawns;

            // a new look: the old copy goes (the old board's and body's meshes are gone), a new one starts once the old
            // parts are gone (the frame after)
            if (rig.Version != a.RigVersion)
            {
                if (a.Rig != null)
                {
                    tracks.Remove(a.Rig);
                    a.Rig.Destroy();
                }
                a.Rig = null;
                if (Time.frameCount > rig.BuiltFrame)
                {
                    a.RigVersion = rig.Version;
                    a.Rig = MakeTrack(a, rig.transform, seq, rig);
                }
            }
            if (a.Rig != null) a.Rig.Sample(seq, rig.gameObject.activeInHierarchy, cut || respawned);

            // a bail's ragdoll
            Ragdoll rd = s.CurrentRagdoll;
            if (rd == null) rd = null;   // one destroyed by the respawn counts as none (Unity's "== null" says so; ReferenceEquals doesn't)
            if (!ReferenceEquals(rd, a.Ragdoll))
            {
                if (a.Rag != null) a.Rag.Live = false;
                a.Rag = null;
                a.Ragdoll = rd;
                if (rd != null) a.Rag = MakeTrack(a, rd.transform, seq, null);
            }
            if (a.Rag != null) a.Rag.Sample(seq, rd != null && rd.gameObject.activeInHierarchy, cut);

            // the board's sound
            SkateAudio sfx = s.Sfx;
            if (sfx != null && !a.Listening)
            {
                a.Listening = true;
                a.Is3D = sfx.Is3D;
                sfx.Played += a.Listener = (shot, v) => a.Shots.Add(new Shot { Time = Pending, Kind = shot, Value = v });
            }
            if (sfx != null) a.Is3D = sfx.Is3D;
            a.Sound[I(seq)] = sfx != null && s.isActiveAndEnabled ? sfx.Now : default;
            if (a.From < 0) a.From = seq;
            a.To = seq;
        }

        Track MakeTrack(Actor owner, Transform root, int seq, SkaterRig rig)
        {
            GameObject copy = Copy(root.gameObject);
            var t = new Track(owner, root, copy, seq, rig, rig != null ? Capacity : 256);
            if (!t.Ok)
            {
                t.Destroy();
                return null;
            }
            tracks.Add(t);
            return t;
        }

        // A copy to show in replays: the meshes and bones only, made in an inactive holder so nothing in it wakes up
        // (no physics bodies, no scripts), then put away inactive.
        GameObject Copy(GameObject src)
        {
            GameObject go = Instantiate(src, hold, true);
            go.name = src.name + " (replay)";
            foreach (Joint j in go.GetComponentsInChildren<Joint>(true)) DestroyImmediate(j);
            foreach (MonoBehaviour m in go.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(m);
            foreach (Animator an in go.GetComponentsInChildren<Animator>(true)) DestroyImmediate(an);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (Rigidbody r in go.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(r);
            foreach (AudioSource a in go.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(a);
            // its own materials: a person's are made for them and destroyed with them, and the replay can outlive that
            var made = new Dictionary<Material, Material>();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                for (int k = 0; k < ms.Length; k++)
                {
                    if (ms[k] == null) continue;
                    if (!made.TryGetValue(ms[k], out Material m)) made[ms[k]] = m = new Material(ms[k]) { name = ms[k].name + " (replay)" };
                    ms[k] = m;
                }
                r.sharedMaterials = ms;
            }
            go.SetActive(false);
            go.transform.SetParent(shelf, true);
            return go;
        }

        Actor Find(Skater s)
        {
            foreach (Actor a in actors)
                if (!a.Gone && a.Skater == s) return a;
            return null;
        }

        // drops what's older than the recording keeps
        void Trim()
        {
            float first = times[I(oldest)];
            for (int k = tracks.Count - 1; k >= 0; k--)
            {
                Track t = tracks[k];
                if (t.Live || t.To >= oldest) continue;
                t.Destroy();
                tracks.RemoveAt(k);
            }
            for (int k = actors.Count - 1; k >= 0; k--)
            {
                Actor a = actors[k];
                int drop = 0;
                while (drop < a.Shots.Count && a.Shots[drop].Time < first) drop++;
                if (drop > 0) a.Shots.RemoveRange(0, drop);
                if (a.Gone && a.To < oldest)
                {
                    a.Destroy();
                    actors.RemoveAt(k);
                }
            }
        }

        // ------------------------------------------------------------------ playing back

        public struct View
        {
            public Vector3 Position, Focus, Travel;
            public Quaternion Rotation;
            public float Fov;
            public bool Fisheye;
        }

        // the two samples either side of t, and how far between them
        bool Between(float t, out int a, out int b, out float k)
        {
            a = b = -1;
            k = 0f;
            if (newest < 0) return false;
            t = Mathf.Clamp(t, Start, End);
            int lo = oldest, hi = newest;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (times[I(mid)] <= t) lo = mid;
                else hi = mid - 1;
            }
            a = lo;
            b = Mathf.Min(a + 1, newest);
            float ta = times[I(a)], tb = times[I(b)];
            k = tb > ta ? Mathf.Clamp01((t - ta) / (tb - ta)) : 0f;
            return true;
        }

        /// <summary>Where the game's camera was at t, and what it was following.</summary>
        public View ViewAt(float t)
        {
            var v = new View { Rotation = Quaternion.identity, Fov = 60f, Travel = Vector3.forward };
            if (!Between(t, out int a, out int b, out float k)) return v;
            if ((camFlags[I(b)] & 2) != 0) { b = a; k = 0f; }
            int ia = I(a), ib = I(b);
            v.Position = Vector3.LerpUnclamped(camPos[ia], camPos[ib], k);
            v.Rotation = Quaternion.Slerp(camRot[ia], camRot[ib], k);
            v.Fov = Mathf.Lerp(camFov[ia], camFov[ib], k);
            v.Fisheye = (camFlags[k < 0.5f ? ia : ib] & 1) != 0;
            v.Focus = Vector3.LerpUnclamped(focus[ia], focus[ib], k);
            Vector3 tr = Vector3.Slerp(travel[ia], travel[ib], k);
            v.Travel = tr.sqrMagnitude > 1e-4f ? tr.normalized : travel[ia];
            return v;
        }

        /// <summary>Whether the camera cut (a respawn, a menu) between two moments, going forward.</summary>
        public bool CutBetween(float from, float to)
        {
            if (to <= from || !Between(from, out int a, out _, out _) || !Between(to, out int b, out _, out _)) return false;
            for (int s = a + 1; s <= b; s++)
                if ((camFlags[I(s)] & 2) != 0) return true;
            return false;
        }

        /// <summary>Puts every copy where its skater (or ragdoll) was at t.</summary>
        public void Pose(float t)
        {
            if (!Between(t, out int a, out int b, out float k))
            {
                foreach (Track tr in tracks) tr.Hide();
                return;
            }
            foreach (Track tr in tracks) tr.Apply(a, b, k, oldest);
        }

        /// <summary>
        /// The board's sound from the recording: the loops as they were at <paramref name="to"/>, and the one-shots
        /// between the two moments when it's playing forward (<paramref name="on"/>). Slow motion pitches it down.
        /// </summary>
        public void Sound(float from, float to, float dt, float pitch, bool on)
        {
            bool any = Between(to, out int a, out int b, out float k);
            int near = k < 0.5f ? a : b;
            foreach (Actor ac in actors)
            {
                if (ac.Player == null)
                {
                    var go = new GameObject("Replay sound");
                    go.transform.SetParent(shelf, false);
                    ac.Player = go.AddComponent<SkateAudio>();
                    if (ac.Is3D) ac.Player.Make3D();
                }
                if (ac.PlayerMuted)
                {
                    ac.Player.Mute(false);
                    ac.PlayerMuted = false;
                }
                ac.Player.transform.position = ac.Where;
                ac.Player.Pitch = pitch;
                SkateAudio.State st = on && any && near >= ac.From && near <= ac.To && near >= oldest ? ac.Sound[I(near)] : default;
                ac.Player.Replay(st, dt);
                if (!on || to <= from) continue;
                foreach (Shot s in ac.Shots)
                    if (s.Time > from && s.Time <= to) ac.Player.Replay(s.Kind, s.Value);
            }
        }

        /// <summary>Where the pops (0) and bails (1) were, for the replay's time bar.</summary>
        public void Marks(List<Vector2> into)
        {
            into.Clear();
            float first = Start;
            foreach (Actor a in actors)
                foreach (Shot s in a.Shots)
                    if (s.Time >= first && (s.Kind == SkateAudio.Shot.Pop || s.Kind == SkateAudio.Shot.Bail))
                        into.Add(new Vector2(s.Time, s.Kind == SkateAudio.Shot.Bail ? 1f : 0f));
        }

        /// <summary>The replay is up (or gone again): the real skaters hide and go quiet, the copies take over.</summary>
        public void Show(bool on)
        {
            if (on == showing) return;
            showing = on;
            if (on)
            {
                hidden.Clear();
                muted.Clear();
                foreach (Skater s in Skater.All)
                {
                    if (s == null) continue;
                    foreach (Renderer r in s.GetComponentsInChildren<Renderer>(true)) Hide(r);
                    if (s.CurrentRagdoll != null)
                        foreach (Renderer r in s.CurrentRagdoll.GetComponentsInChildren<Renderer>(true)) Hide(r);
                    if (s.Sfx != null)
                    {
                        s.Sfx.Mute(true);
                        muted.Add(s.Sfx);
                    }
                }
                return;
            }
            foreach ((Renderer r, bool was) in hidden)
                if (r != null) r.enabled = was;
            hidden.Clear();
            foreach (SkateAudio a in muted)
                if (a != null) a.Mute(false);
            muted.Clear();
            foreach (Track t in tracks) t.Hide();
            foreach (Actor a in actors)
                if (a.Player != null && !a.PlayerMuted)
                {
                    a.Player.Mute(true);
                    a.PlayerMuted = true;
                }
        }

        void Hide(Renderer r)
        {
            hidden.Add((r, r.enabled));
            r.enabled = false;
        }

        // ------------------------------------------------------------------ the parts

        struct Shot
        {
            public float Time;
            public SkateAudio.Shot Kind;
            public float Value;
        }

        /// <summary>A skater the recording follows, for as long as it's in the recording (after it's gone, too).</summary>
        sealed class Actor
        {
            public Skater Skater;
            public bool Gone, Listening, Is3D, PlayerMuted;
            public int RigVersion = -1, Respawns;
            public Track Rig, Rag;
            public Ragdoll Ragdoll;
            public readonly SkateAudio.State[] Sound = new SkateAudio.State[Capacity];
            public int From = -1, To = -1;
            public readonly List<Shot> Shots = new List<Shot>();
            public System.Action<SkateAudio.Shot, float> Listener;
            public SkateAudio Player;
            public Vector3 Where;

            public Actor(Skater s)
            {
                Skater = s;
                Respawns = s.Respawns;
            }

            public void Destroy()
            {
                if (Listener != null && Skater != null && Skater.Sfx != null) Skater.Sfx.Played -= Listener;
                Listener = null;
                if (Player != null) Object.Destroy(Player.gameObject);
                Player = null;
            }
        }

        /// <summary>
        /// One copy and its recording: a skater's rig (from one look to the next) or a ragdoll (one bail). The root's
        /// pose in the world each sample, whether it was showing, and every part below it against its parent: a part
        /// that never moves keeps the pose it had when the copy was made.
        /// </summary>
        sealed class Track
        {
            public readonly Actor Owner;
            public readonly int From;
            public int To = -1;
            public bool Live = true;
            public readonly bool Ok;

            readonly Transform srcRoot;
            readonly Transform[] src, dst;
            readonly GameObject copy;
            readonly Vector3[] restPos;
            readonly Quaternion[] restRot;
            readonly Vector3[][] pos;
            readonly Quaternion[][] rot;
            readonly int[] movedFrom;
            readonly bool[] skip;
            Vector3[] rootPos;
            Quaternion[] rootRot;
            byte[] flags;
            int cap;
            Vector3 lastRoot;

            // the wheels spin too fast to blend between samples: their angle is kept as a number instead
            readonly SkaterRig rig;
            readonly int[] wheels;
            float[] wheelAngle, wheelStep;
            double lastTurn;

            // skinned meshes can swap their mesh (the built body, mirrored for the other stance)
            readonly SkinnedMeshRenderer[] srcSkins, dstSkins;
            readonly List<Mesh>[] meshes;
            readonly byte[][] meshAt;

            public Track(Actor owner, Transform root, GameObject copyOf, int from, SkaterRig rig, int startCap)
            {
                Owner = owner;
                From = from;
                srcRoot = root;
                copy = copyOf;
                this.rig = rig;
                src = root.GetComponentsInChildren<Transform>(true);
                dst = copy.GetComponentsInChildren<Transform>(true);
                srcSkins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                dstSkins = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Ok = src.Length == dst.Length && srcSkins.Length == dstSkins.Length;
                if (!Ok)
                {
                    Debug.LogWarning("[Flick City] Replay: the copy of " + root.name + " doesn't match it");
                    return;
                }
                cap = Mathf.Min(startCap, Capacity);
                int n = src.Length;
                restPos = new Vector3[n];
                restRot = new Quaternion[n];
                pos = new Vector3[n][];
                rot = new Quaternion[n][];
                movedFrom = new int[n];
                skip = new bool[n];
                for (int k = 0; k < n; k++) src[k].GetLocalPositionAndRotation(out restPos[k], out restRot[k]);
                rootPos = new Vector3[cap];
                rootRot = new Quaternion[cap];
                flags = new byte[cap];

                if (rig != null && rig.Wheels != null && rig.Wheels.Count > 0)
                {
                    var index = new Dictionary<Transform, int>();
                    for (int k = 0; k < n; k++) index[src[k]] = k;
                    var w = new List<int>();
                    foreach (Transform t in rig.Wheels)
                        if (t != null && index.TryGetValue(t, out int k))
                        {
                            w.Add(k);
                            skip[k] = true;
                        }
                    wheels = w.ToArray();
                    wheelAngle = new float[cap];
                    wheelStep = new float[cap];
                    lastTurn = rig.WheelTurn;
                }
                else wheels = new int[0];

                meshes = new List<Mesh>[srcSkins.Length];
                meshAt = new byte[srcSkins.Length][];
                for (int s = 0; s < srcSkins.Length; s++)
                {
                    meshes[s] = new List<Mesh> { srcSkins[s].sharedMesh };
                    meshAt[s] = new byte[cap];
                }
            }

            int Index(int seq) => (seq - From) % cap;

            // room for seq: grows (until it's a full ring) while it hasn't wrapped round yet
            void Ensure(int seq)
            {
                int need = seq - From + 1;
                if (need <= cap || cap >= Capacity) return;
                int n = Mathf.Min(Capacity, Mathf.Max(need, cap * 2));
                System.Array.Resize(ref rootPos, n);
                System.Array.Resize(ref rootRot, n);
                System.Array.Resize(ref flags, n);
                if (wheelAngle != null)
                {
                    System.Array.Resize(ref wheelAngle, n);
                    System.Array.Resize(ref wheelStep, n);
                }
                for (int s = 0; s < meshAt.Length; s++) System.Array.Resize(ref meshAt[s], n);
                for (int k = 0; k < pos.Length; k++)
                {
                    if (pos[k] == null) continue;
                    System.Array.Resize(ref pos[k], n);
                    System.Array.Resize(ref rot[k], n);
                }
                cap = n;
            }

            public void Sample(int seq, bool visible, bool cut)
            {
                if (srcRoot == null)
                {
                    Live = false;
                    return;
                }
                Ensure(seq);
                int i = Index(seq);
                Vector3 rp = srcRoot.position;
                // a jump no one could make in a 60th of a second is a teleport
                if (To >= 0 && (rp - lastRoot).sqrMagnitude > 25f) cut = true;
                lastRoot = rp;
                rootPos[i] = rp;
                rootRot[i] = srcRoot.rotation;
                flags[i] = (byte)((visible ? Visible : 0) | (cut || To < 0 ? Cut : 0));
                for (int k = 1; k < src.Length; k++)
                {
                    if (skip[k]) continue;
                    Transform t = src[k];
                    if (t == null) continue;
                    t.GetLocalPositionAndRotation(out Vector3 p, out Quaternion r);
                    Vector3[] ps = pos[k];
                    if (ps == null)
                    {
                        if (p == restPos[k] && r == restRot[k]) continue;
                        ps = pos[k] = new Vector3[cap];
                        rot[k] = new Quaternion[cap];
                        movedFrom[k] = seq;
                    }
                    ps[i] = p;
                    rot[k][i] = r;
                }
                if (wheels.Length > 0)
                {
                    double turn = rig != null ? rig.WheelTurn : lastTurn;
                    wheelStep[i] = (float)(turn - lastTurn);
                    wheelAngle[i] = (float)(turn % 360.0);
                    lastTurn = turn;
                }
                for (int s = 0; s < srcSkins.Length; s++)
                {
                    Mesh m = srcSkins[s] != null ? srcSkins[s].sharedMesh : null;
                    int at = meshes[s].IndexOf(m);
                    if (at < 0)
                    {
                        meshes[s].Add(m);
                        at = meshes[s].Count - 1;
                    }
                    meshAt[s][i] = (byte)Mathf.Min(at, 255);
                }
                To = seq;
            }

            public void Apply(int a, int b, float k, int oldest)
            {
                if (a < From || a > To || a < oldest)
                {
                    Hide();
                    return;
                }
                int ia = Index(a);
                if (b > To || b < From || (flags[Index(b)] & Cut) != 0)
                {
                    b = a;
                    k = 0f;
                }
                int ib = Index(b);
                bool vis = (flags[k < 0.5f ? ia : ib] & Visible) != 0;
                if (copy.activeSelf != vis) copy.SetActive(vis);
                if (!vis) return;

                Vector3 rp = Vector3.LerpUnclamped(rootPos[ia], rootPos[ib], k);
                dst[0].SetPositionAndRotation(rp, Quaternion.Slerp(rootRot[ia], rootRot[ib], k));
                Owner.Where = rp;
                for (int j = 1; j < dst.Length; j++)
                {
                    Vector3[] ps = pos[j];
                    if (ps == null) continue;
                    Quaternion[] rs = rot[j];
                    int m = movedFrom[j];
                    Vector3 pa = a >= m ? ps[ia] : restPos[j], pb = b >= m ? ps[ib] : restPos[j];
                    Quaternion ra = a >= m ? rs[ia] : restRot[j], rb = b >= m ? rs[ib] : restRot[j];
                    dst[j].SetLocalPositionAndRotation(Vector3.LerpUnclamped(pa, pb, k), Quaternion.Slerp(ra, rb, k));
                }
                if (wheels.Length > 0)
                {
                    float angle = wheelAngle[ia] + (b != a ? wheelStep[ib] * k : 0f);
                    Quaternion spin = Quaternion.Euler(angle, 0f, 0f);
                    foreach (int w in wheels) dst[w].localRotation = spin;
                }
                int near = k < 0.5f ? ia : ib;
                for (int s = 0; s < dstSkins.Length; s++)
                {
                    Mesh mesh = meshes[s][Mathf.Min(meshAt[s][near], meshes[s].Count - 1)];
                    if (dstSkins[s].sharedMesh != mesh) dstSkins[s].sharedMesh = mesh;
                }
            }

            public void Hide()
            {
                if (copy != null && copy.activeSelf) copy.SetActive(false);
            }

            public void Destroy()
            {
                if (copy == null) return;
                var mats = new HashSet<Material>();
                foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
                    foreach (Material m in r.sharedMaterials)
                        if (m != null) mats.Add(m);
                foreach (Material m in mats) Object.Destroy(m);
                Object.Destroy(copy);
            }
        }
    }
}
