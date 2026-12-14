using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The sky, a clear afternoon: the FlickCity/Sky material (kept in Resources so the shader ships) with clouds from
    /// a noise texture made here, pointed at the scene's sun, and the air between the camera and the city (aerial
    /// perspective, FlickAtmosphere.hlsl): a haze in the horizon's colour, thicker low down, brighter and warmer
    /// looking toward the sun, that the far end of the city fades into.
    /// </summary>
    public static class Sky
    {
        public static readonly Color Zenith = new Color(0.50f, 0.67f, 0.91f);
        public static readonly Color Horizon = new Color(0.78f, 0.85f, 0.93f);

        // The haze: how dense it is at street level (per metre: about a seventh of the way to the horizon's colour
        // 100 m away, a third at 200 m), how fast it thins with height (per metre: half as dense 58 m up), the
        // clear air round the camera (m), and how much of the sun's colour it adds looking toward the sun.
        public const float HazeDensity = 0.002f, HazeFalloff = 0.012f, HazeClear = 20f, SunGlow = 0.55f;

        static readonly int AtmoSunId = Shader.PropertyToID("_FlickAtmoSun");
        static readonly int AtmoHazeId = Shader.PropertyToID("_FlickAtmoHaze");
        static readonly int AtmoGlowId = Shader.PropertyToID("_FlickAtmoGlow");
        static readonly int AtmoFogId = Shader.PropertyToID("_FlickAtmoFog");

        /// <param name="far">The camera's far clip: everything has faded into the haze just before it.</param>
        /// <returns>The sky material made for this game (destroy it with the game), or null if the sky shader is missing.</returns>
        public static Material Setup(Light sun, float far)
        {
            RenderSettings.fogColor = Horizon;
            SetAtmosphere(sun, far);
            var source = Resources.Load<Material>("FlickCity_Sky");
            if (source == null) return null;
            if (source.shader.name != "FlickCity/Sky")
            {
                RenderSettings.skybox = source;   // the project setup hasn't switched it yet
                return null;
            }
            var mat = new Material(source) { name = "Flick City sky", hideFlags = HideFlags.DontSave };
            mat.SetColor("_ZenithColor", Zenith);
            mat.SetColor("_HorizonColor", Horizon);
            mat.SetColor("_SunColor", sun.color);
            mat.SetVector("_SunDir", -sun.transform.forward);
            mat.SetTexture("_CloudTex", CloudNoise(256));
            RenderSettings.skybox = mat;
            return mat;
        }

        /// <summary>The haze's globals (linear colours), for the city's shaders and the sky's horizon.</summary>
        public static void SetAtmosphere(Light sun, float far)
        {
            Vector3 toSun = -sun.transform.forward;
            Color haze = Horizon.linear, glow = sun.color.linear * SunGlow;
            Shader.SetGlobalVector(AtmoSunId, new Vector4(toSun.x, toSun.y, toSun.z, 0f));
            Shader.SetGlobalVector(AtmoHazeId, new Vector4(haze.r, haze.g, haze.b, 1f));
            Shader.SetGlobalVector(AtmoGlowId, new Vector4(glow.r, glow.g, glow.b, 0f));
            Shader.SetGlobalVector(AtmoFogId, new Vector4(HazeDensity, HazeFalloff, HazeClear, far));
        }

        // Tileable fractal value noise, stretched to fill 0..1: R big cloud shapes, G finer detail.
        static Texture2D CloudNoise(int size)
        {
            var r = new float[size * size];
            var g = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    r[y * size + x] = Fbm(u, v, 5, 5, 11);
                    g[y * size + x] = Fbm(u, v, 12, 3, 57);
                }
            Stretch(r);
            Stretch(g);
            var px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32((byte)(r[i] * 255f), (byte)(g[i] * 255f), 0, 255);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "Cloud noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4,
                hideFlags = HideFlags.DontSave,
            };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        static void Stretch(float[] a)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (float f in a)
            {
                lo = Mathf.Min(lo, f);
                hi = Mathf.Max(hi, f);
            }
            float k = hi > lo ? 1f / (hi - lo) : 0f;
            for (int i = 0; i < a.Length; i++) a[i] = (a[i] - lo) * k;
        }

        static float Fbm(float u, float v, int cells, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += Value(u * cells, v * cells, cells, seed + o * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                cells *= 2;
            }
            return sum / norm;
        }

        // Smooth value noise on a lattice that wraps every `period` cells, so the texture tiles.
        static float Value(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = x0 % period, xb = (x0 + 1) % period, ya = y0 % period, yb = (y0 + 1) % period;
            float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }
    }
}
