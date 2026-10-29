using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Skate sounds made in code at startup: wheels rolling, the pop, landings,
    /// grinding, pushing and bails. No recorded audio is used.
    /// </summary>
    public class SkateAudio : MonoBehaviour
    {
        const int Rate = 44100;

        AudioSource roll, grind, shots;
        AudioClip popClip, landClip, pushClip, bailClip;
        bool grinding;

        void Awake()
        {
            var rng = new System.Random(11);
            roll = Loop(MakeRoll(rng));
            grind = Loop(MakeGrind(rng));
            popClip = MakePop(rng);
            landClip = MakeLand(rng);
            pushClip = MakePush(rng);
            bailClip = MakeBail(rng);
            shots = gameObject.AddComponent<AudioSource>();
            shots.playOnAwake = false;
            shots.spatialBlend = 0f;
        }

        AudioSource Loop(AudioClip clip)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            s.spatialBlend = 0f;
            s.playOnAwake = false;
            s.Play();
            return s;
        }

        public void Tick(float dt, bool grounded, float speed, bool isGrinding, float grindSpeed)
        {
            float rv = grounded ? Mathf.Clamp01(speed / 10f) * 0.55f : 0f;
            roll.volume = Mathf.MoveTowards(roll.volume, rv, dt * 3f);
            roll.pitch = 0.75f + Mathf.Clamp(speed, 0f, 20f) * 0.03f;
            float gv = isGrinding ? 0.25f + Mathf.Clamp01(grindSpeed / 10f) * 0.35f : 0f;
            grind.volume = Mathf.MoveTowards(grind.volume, gv, dt * 8f);
            grind.pitch = 0.85f + Mathf.Clamp(grindSpeed, 0f, 15f) * 0.025f;
        }

        public void Pop() => Play(popClip, 0.9f, 1f);
        public void Push() => Play(pushClip, 0.5f, Random.Range(0.92f, 1.08f));
        public void Land(float impact) => Play(landClip, Mathf.Clamp01(0.35f + impact / 12f), Random.Range(0.95f, 1.05f));
        public void Bail() => Play(bailClip, 1f, 1f);
        public void GrindStart() { grinding = true; Play(landClip, 0.4f, 1.4f); }
        public void GrindStop() { if (grinding && grind != null) grind.volume *= 0.5f; grinding = false; }

        void Play(AudioClip c, float volume, float pitch)
        {
            if (shots == null || c == null) return;
            shots.pitch = pitch;
            shots.PlayOneShot(c, volume);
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
