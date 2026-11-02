using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The sky, like the console skate games' sunny city: the FlickCity/Sky material (kept in Resources so the
    /// shader ships) with clouds from a noise texture made here, pointed at the scene's sun, and the fog set to
    /// the horizon haze so the far end of the city fades into the sky.
    /// </summary>
    public static class Sky
    {
        public static readonly Color Zenith = new Color(0.25f, 0.50f, 0.86f);
        public static readonly Color Horizon = new Color(0.74f, 0.82f, 0.90f);

        /// <returns>The sky material made for this game (destroy it with the game), or null if the sky shader is missing.</returns>
        public static Material Setup(Light sun)
        {
            RenderSettings.fogColor = Horizon;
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
