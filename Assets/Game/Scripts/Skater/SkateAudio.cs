using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Skate sounds, from real recordings of skateboards (public domain, CC0, from Freesound: see
    /// Tools/sounds/CREDITS.md) in Resources/Sounds: wheels rolling (a slow skatepark layer and a fast street layer,
    /// blended by speed), pops, landings, metal rail clanks, grinds (metal and concrete), board slides,
    /// powerslides and bails. One-shots come in several takes, picked at random with a little pitch change so
    /// repeats don't sound copied. The push is a sneaker scraping concrete; the flick, the shoe on the griptape, is
    /// sandpaper on wood. Anything missing from the folder is made in code instead.
    /// </summary>
    public class SkateAudio : MonoBehaviour
    {
        const int Rate = 44100;
        const string Folder = "Sounds/";

        AudioSource rollSlow, rollFast, grindMetal, grindConcrete, slideWood, powerslide;
        AudioSource grind;   // whichever grind loop fits the rail and the trick
        AudioSource[] grindLoops;
        readonly AudioSource[] shots = new AudioSource[4];   // one-shots take turns, so a new pitch never bends one still ringing
        int nextShot;
        Takes pops, lands, clanks, bails, pushes, flicks;
        bool grinding, sliding;

        /// <summary>A one-shot sound, for the replay: what it was and its one number (a landing's impact; slide or not).</summary>
        public enum Shot : byte { Pop, Push, Land, Bail, Flick, Clank, GrindLand }

        /// <summary>What the loops were last told (the wheels, a grind, a powerslide), for the replay to play again.</summary>
        public struct State
        {
            public bool Grounded, Grinding, Sliding;
            public byte Loop;   // which grind loop: 0 metal, 1 concrete, 2 a board slide
            public float Speed, GrindSpeed;
        }

        /// <summary>Every one-shot as it plays (the replay records them).</summary>
        public event System.Action<Shot, float> Played;
        public State Now { get; private set; }
        /// <summary>Pitches everything up or down (the replay's slow motion).</summary>
        public float Pitch = 1f;
        public bool Is3D { get; private set; }

        /// <summary>A sound with several takes; never the same take twice in a row.</summary>
        class Takes
        {
            readonly AudioClip[] clips;
            int last = -1;

            public Takes(AudioClip[] clips) => this.clips = clips;

            public AudioClip Next()
            {
                if (clips.Length == 1) return clips[0];
                int i = Random.Range(0, clips.Length - 1);
                if (i >= last) i++;
                last = i;
                return clips[i];
            }
        }

        void Awake()
        {
            var rng = new System.Random(11);
            AudioClip roll = Recorded("roll_slow") ?? MakeRoll(rng);
            rollSlow = Loop(roll);
            rollFast = Loop(Recorded("roll_fast") ?? roll);
            grindMetal = Loop(Recorded("grind_metal") ?? MakeGrind(rng));
            grindConcrete = Loop(Recorded("grind_concrete") ?? MakeConcreteGrind(rng));
            slideWood = Loop(Recorded("slide") ?? MakeSlide(rng));
            powerslide = Loop(Recorded("powerslide") ?? MakePowerslide(rng));
            grind = grindMetal;
            grindLoops = new[] { grindMetal, grindConcrete, slideWood };
            pops = Load("pop", () => MakePop(rng));
            lands = Load("land", () => MakeLand(rng));
            clanks = Load("clank", () => null);
            bails = Load("bail", () => MakeBail(rng));
            pushes = Load("push", () => MakePush(rng));
            flicks = Load("flick", () => MakeFlick(rng));
            for (int i = 0; i < shots.Length; i++)
            {
                shots[i] = gameObject.AddComponent<AudioSource>();
                shots[i].playOnAwake = false;
                shots[i].spatialBlend = 0f;
            }
        }

        static AudioClip Recorded(string name) => Resources.Load<AudioClip>(Folder + name);

        // name_1, name_2, ... as long as they exist; the made-up sound if there are none
        static Takes Load(string name, System.Func<AudioClip> fallback)
        {
            var list = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; ; i++)
            {
                AudioClip c = Recorded(name + "_" + i);
                if (c == null) break;
                list.Add(c);
            }
            if (list.Count == 0)
            {
                AudioClip made = fallback();
                if (made == null) return null;
                list.Add(made);
            }
            return new Takes(list.ToArray());
        }

        /// <summary>Sounds from where the skater is (a second skater), fading with distance.</summary>
        public void Make3D()
        {
            Is3D = true;
            foreach (AudioSource s in GetComponents<AudioSource>())
            {
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 4f;
                s.maxDistance = 45f;
                s.dopplerLevel = 0f;
            }
        }

        AudioSource Loop(AudioClip clip)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            s.spatialBlend = 0f;
            s.playOnAwake = false;
            // start each loop somewhere different, so two skaters (or two loops from one recording) don't line up
            if (clip != null) s.timeSamples = Random.Range(0, clip.samples);
            s.Play();
            return s;
        }

        public void Tick(float dt, bool grounded, float speed, bool isGrinding, float grindSpeed)
        {
            Now = new State
            {
                Grounded = grounded, Grinding = isGrinding, Sliding = sliding, Speed = speed, GrindSpeed = grindSpeed,
                Loop = (byte)Mathf.Max(0, System.Array.IndexOf(grindLoops, grind)),
            };
            // Wheels: the smooth slow layer fades into the fast street layer (equal power, so the sum stays even),
            // and both rise a little in pitch with speed. In the air the wheels go quiet at once.
            float s = Mathf.Abs(speed);
            float k = Volumes.Get(SoundKind.Board);   // Settings → Sound → Skateboard
            float loud = grounded && !sliding ? Mathf.Pow(Mathf.Clamp01(s / 7f), 0.7f) * 0.6f * k : 0f;
            float fast = Mathf.Clamp01((s - 2.5f) / 6f);
            float fade = grounded ? 4f : 10f;
            rollSlow.volume = Mathf.MoveTowards(rollSlow.volume, loud * Mathf.Cos(fast * Mathf.PI * 0.5f), dt * fade);
            rollFast.volume = Mathf.MoveTowards(rollFast.volume, loud * Mathf.Sin(fast * Mathf.PI * 0.5f), dt * fade);
            rollSlow.pitch = Mathf.Lerp(0.88f, 1.12f, Mathf.Clamp01(s / 5f));
            rollFast.pitch = Mathf.Lerp(0.9f, 1.18f, Mathf.Clamp01((s - 3f) / 10f));

            float gv = isGrinding ? (0.35f + Mathf.Clamp01(grindSpeed / 10f) * 0.4f) * k : 0f;
            float gp = Mathf.Lerp(0.9f, 1.15f, Mathf.Clamp01(grindSpeed / 12f));
            foreach (AudioSource g in grindLoops)
            {
                g.volume = Mathf.MoveTowards(g.volume, g == grind ? gv : 0f, dt * 8f);
                g.pitch = gp;
            }
            float pv = sliding && grounded ? (0.25f + Mathf.Clamp01(s / 6f) * 0.5f) * k : 0f;
            powerslide.volume = Mathf.MoveTowards(powerslide.volume, pv, dt * 10f);
            powerslide.pitch = Mathf.Lerp(0.9f, 1.12f, Mathf.Clamp01(s / 10f));
            if (Pitch != 1f)
            {
                rollSlow.pitch *= Pitch;
                rollFast.pitch *= Pitch;
                powerslide.pitch *= Pitch;
                foreach (AudioSource g in grindLoops) g.pitch *= Pitch;
            }
        }

        /// <summary>The replay: the loops as they were at a moment of the recording (dt is the real time, for the fades).</summary>
        public void Replay(State st, float dt)
        {
            sliding = st.Sliding;
            grinding = st.Grinding;
            grind = grindLoops[Mathf.Clamp(st.Loop, 0, grindLoops.Length - 1)];
            Tick(dt, st.Grounded, st.Speed, st.Grinding, st.GrindSpeed);
        }

        /// <summary>The replay: a one-shot as it was recorded.</summary>
        public void Replay(Shot shot, float value)
        {
            switch (shot)
            {
                case Shot.Pop: Pop(); break;
                case Shot.Push: Push(); break;
                case Shot.Land: Land(value); break;
                case Shot.Bail: Bail(); break;
                case Shot.Flick: Flick(); break;
                case Shot.Clank: Clank(value > 0f); break;
                case Shot.GrindLand: GrindLand(value > 0f); break;
            }
        }

        /// <summary>Silences every sound of this skater (while a replay plays its own), or lets them be heard again.</summary>
        public void Mute(bool on)
        {
            foreach (AudioSource s in GetComponents<AudioSource>()) s.mute = on;
        }

        public void Pop()
        {
            Played?.Invoke(Shot.Pop, 0f);
            Play(pops, 0.85f, Random.Range(0.95f, 1.05f));
        }

        public void Push()
        {
            Played?.Invoke(Shot.Push, 0f);
            Play(pushes, 0.35f, Random.Range(0.92f, 1.08f));
        }

        // harder landings are louder and a touch deeper
        public void Land(float impact)
        {
            Played?.Invoke(Shot.Land, impact);
            Play(lands, Mathf.Clamp01(0.4f + impact / 7f), Random.Range(0.96f, 1.04f) * Mathf.Lerp(1.04f, 0.93f, Mathf.Clamp01(impact / 8f)));
        }

        public void Bail()
        {
            Played?.Invoke(Shot.Bail, 0f);
            Play(bails, 1f, Random.Range(0.96f, 1.04f));
        }

        public void Flick()
        {
            Played?.Invoke(Shot.Flick, 0f);
            Play(flicks, 0.28f, Random.Range(0.95f, 1.12f));
        }

        public void Powerslide(bool on) => sliding = on;

        /// <param name="kind">The GrindRail kind: "Rail" is metal, ledges and curbs are concrete.</param>
        public void GrindStart(string kind, bool slide)
        {
            bool metal = kind == "Rail";
            AudioSource next = slide ? slideWood : metal ? grindMetal : grindConcrete;
            if (!grinding)
            {
                // the trucks (or the deck) hitting the rail
                if (metal && clanks != null) Clank(slide);
                else GrindLand(slide);
            }
            grinding = true;
            grind = next;
        }

        void Clank(bool slide)
        {
            Played?.Invoke(Shot.Clank, slide ? 1f : 0f);
            Play(clanks, slide ? 0.45f : 0.7f, Random.Range(0.94f, 1.06f) * (slide ? 0.85f : 1f));
        }

        void GrindLand(bool slide)
        {
            Played?.Invoke(Shot.GrindLand, slide ? 1f : 0f);
            Play(lands, 0.45f, slide ? 1.05f : 1.15f);
        }

        public void GrindStop()
        {
            if (grinding && grind != null) grind.volume *= 0.5f;
            grinding = false;
        }

        void Play(Takes takes, float volume, float pitch)
        {
            AudioClip c = takes?.Next();
            if (c == null || shots[0] == null) return;
            AudioSource s = shots[nextShot];
            nextShot = (nextShot + 1) % shots.Length;
            s.pitch = pitch * Pitch;
            s.PlayOneShot(c, volume * Volumes.Get(SoundKind.Board));
        }

        // ---------- synthesis ----------

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        static AudioClip Clip(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        // Blend the end of a loop into its start so it repeats without a click.
        static float[] MakeLoopable(float[] d, int fade)
        {
            int n = d.Length - fade;
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < fade; i++)
            {
                float t = (float)i / fade;
                o[i] = d[i] * t + d[n + i] * (1f - t);
            }
            return o;
        }

        static AudioClip MakeRoll(System.Random r)
        {
            int n = Rate * 2;
            var d = new float[n + 4000];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                lp += (Noise(r) - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.15f;
                float t = (float)i / Rate;
                float cracks = Mathf.Repeat(t, 0.37f) < 0.012f ? Noise(r) * 0.25f : 0f;   // joints in the concrete
                d[i] = lp2 * 1.8f + cracks + Mathf.Sin(t * 2f * Mathf.PI * 55f) * 0.05f;
            }
            return Clip("Roll", MakeLoopable(d, 4000));
        }

        static AudioClip MakeGrind(System.Random r)
        {
            int n = Rate;
            var d = new float[n + 3000];
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float w = Noise(r);
                lp += (w - lp) * 0.3f;
                float hiss = (w - lp) * 0.5f;
                float ring = (Mathf.Sin(t * 2f * Mathf.PI * 1830f) + 0.6f * Mathf.Sin(t * 2f * Mathf.PI * 2710f)) * 0.08f * (0.6f + 0.4f * Noise(r));
                d[i] = hiss + ring;
            }
            return Clip("Grind", MakeLoopable(d, 3000));
        }

        static AudioClip MakeConcreteGrind(System.Random r)
        {
            int n = Rate;
            var d = new float[n + 3000];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float w = Noise(r);
                lp += (w - lp) * 0.35f;
                lp2 += (lp - lp2) * 0.2f;
                // grit: random crackles riding on a rough scrape
                float grit = r.NextDouble() < 0.004 ? Noise(r) * 0.8f : 0f;
                d[i] = (lp - lp2) * 1.1f + grit + Mathf.Sin(t * 2f * Mathf.PI * 140f) * 0.04f * (0.5f + 0.5f * Noise(r));
            }
            return Clip("Concrete grind", MakeLoopable(d, 3000));
        }

        static AudioClip MakeSlide(System.Random r)
        {
            int n = Rate;
            var d = new float[n + 3000];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                lp += (Noise(r) - lp) * 0.12f;
                lp2 += (lp - lp2) * 0.3f;
                // wood on a rail: a dull, slightly woody rasp with a slow wobble
                float wobble = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 7f);
                d[i] = (lp * 1.6f - lp2 * 0.6f) * wobble + Mathf.Sin(t * 2f * Mathf.PI * 330f) * 0.03f;
            }
            return Clip("Slide", MakeLoopable(d, 3000));
        }

        static AudioClip MakePowerslide(System.Random r)
        {
            int n = Rate;
            var d = new float[n + 3000];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                lp += (Noise(r) - lp) * 0.5f;
                lp2 += (lp - lp2) * 0.08f;
                // urethane scraping over the ground: a bright hiss
                d[i] = (lp - lp2) * 0.9f;
            }
            return Clip("Powerslide", MakeLoopable(d, 3000));
        }

        // the shoe flicking off the griptape
        static AudioClip MakeFlick(System.Random r)
        {
            int n = (int)(Rate * 0.09f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float w = Noise(r);
                lp += (w - lp) * 0.6f;
                d[i] = (w - lp) * Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 45f) * 1.2f;
            }
            return Clip("Flick", d);
        }

        static AudioClip MakePop(System.Random r)
        {
            int n = (int)(Rate * 0.18f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                d[i] = Noise(r) * Mathf.Exp(-t * 120f) * 0.8f
                       + Mathf.Sin(t * 2f * Mathf.PI * 190f) * Mathf.Exp(-t * 32f) * 0.8f
                       + Mathf.Sin(t * 2f * Mathf.PI * 95f) * Mathf.Exp(-t * 22f) * 0.4f;
            }
            return Clip("Pop", d);
        }

        static AudioClip MakeLand(System.Random r)
        {
            int n = (int)(Rate * 0.3f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                d[i] = Mathf.Sin(t * 2f * Mathf.PI * 70f) * Mathf.Exp(-t * 16f) * 0.9f
                       + Noise(r) * Mathf.Exp(-t * 45f) * 0.5f
                       + Mathf.Sin(t * 2f * Mathf.PI * 420f) * Mathf.Exp(-t * 60f) * 0.25f;
            }
            return Clip("Land", d);
        }

        static AudioClip MakePush(System.Random r)
        {
            int n = (int)(Rate * 0.22f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += (Noise(r) - lp) * 0.25f;
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 14f);
                d[i] = lp * env * 1.4f;
            }
            return Clip("Push", d);
        }

        static AudioClip MakeBail(System.Random r)
        {
            int n = (int)(Rate * 0.7f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float thud = Mathf.Sin(t * 2f * Mathf.PI * 60f) * Mathf.Exp(-t * 9f);
                float clatter = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float tk = t - 0.08f - k * 0.11f;
                    if (tk > 0f) clatter += Mathf.Sin(tk * 2f * Mathf.PI * (300f + k * 90f)) * Mathf.Exp(-tk * 40f) * 0.35f;
                }
                d[i] = thud * 0.9f + clatter + Noise(r) * Mathf.Exp(-t * 20f) * 0.4f;
            }
            return Clip("Bail", d);
        }
    }
}
