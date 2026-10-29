using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// Shared colour materials (one material per colour) so the whole city
    /// batches into a few draw calls. Everything in the game is coloured, not textured.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Asphalt = new Color(0.20f, 0.21f, 0.22f);
        public static readonly Color YellowLine = new Color(0.86f, 0.76f, 0.32f);
        public static readonly Color WhiteLine = new Color(0.88f, 0.88f, 0.85f);
        public static readonly Color Sidewalk = new Color(0.64f, 0.63f, 0.60f);
        public static readonly Color CurbEdge = new Color(0.52f, 0.51f, 0.49f);
        public static readonly Color Concrete = new Color(0.70f, 0.69f, 0.66f);
        public static readonly Color ParkConcrete = new Color(0.78f, 0.77f, 0.74f);
        public static readonly Color Ramp = new Color(0.60f, 0.58f, 0.55f);
        public static readonly Color RampDeck = new Color(0.45f, 0.44f, 0.42f);
        public static readonly Color Metal = new Color(0.72f, 0.74f, 0.77f);
        public static readonly Color DarkMetal = new Color(0.26f, 0.28f, 0.31f);
        public static readonly Color Granite = new Color(0.47f, 0.47f, 0.50f);
        public static readonly Color LightGranite = new Color(0.62f, 0.61f, 0.62f);
        public static readonly Color Brick = new Color(0.58f, 0.32f, 0.26f);
        public static readonly Color Grass = new Color(0.33f, 0.52f, 0.25f);
        public static readonly Color Leaves = new Color(0.24f, 0.44f, 0.21f);
        public static readonly Color Trunk = new Color(0.36f, 0.26f, 0.18f);
        public static readonly Color Window = new Color(0.20f, 0.28f, 0.36f);
        public static readonly Color Roof = new Color(0.33f, 0.30f, 0.29f);
        public static readonly Color Wood = new Color(0.55f, 0.40f, 0.26f);
        public static readonly Color Water = new Color(0.27f, 0.47f, 0.62f);
        public static readonly Color Lamp = new Color(1.00f, 0.93f, 0.70f);

        public static readonly Color[] Buildings =
        {
            new Color(0.78f, 0.70f, 0.58f), new Color(0.62f, 0.68f, 0.74f), new Color(0.84f, 0.81f, 0.74f),
            new Color(0.66f, 0.56f, 0.53f), new Color(0.56f, 0.64f, 0.58f), new Color(0.74f, 0.62f, 0.48f),
            new Color(0.52f, 0.54f, 0.60f), new Color(0.80f, 0.75f, 0.68f),
        };

        public static readonly Color[] Houses =
        {
            new Color(0.86f, 0.80f, 0.66f), new Color(0.70f, 0.78f, 0.82f), new Color(0.88f, 0.72f, 0.62f),
            new Color(0.74f, 0.82f, 0.68f), new Color(0.90f, 0.88f, 0.84f),
        };

        public static readonly Color[] Cars =
        {
            new Color(0.70f, 0.12f, 0.12f), new Color(0.15f, 0.30f, 0.60f), new Color(0.85f, 0.85f, 0.85f),
            new Color(0.12f, 0.12f, 0.13f), new Color(0.85f, 0.65f, 0.15f),
        };

        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();
        static Material template;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cache.Clear();
            template = null;
        }

        public static Material Get(Color color, float gloss = 0.1f, float metallic = 0f)
        {
            Color32 c = color;
            long key = ((long)c.r << 32) | ((long)c.g << 24) | ((long)c.b << 16)
                       | ((long)Mathf.RoundToInt(gloss * 100f) << 8) | (long)Mathf.RoundToInt(metallic * 100f);
            if (cache.TryGetValue(key, out Material m) && m != null) return m;

            m = new Material(Template()) { name = "Colour " + ColorUtility.ToHtmlStringRGB(color) };
            m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            cache[key] = m;
            return m;
        }

        // The editor setup saves a Standard-shader material in Resources so the
        // shader is always included in the Android build.
        static Material Template()
        {
            if (template != null) return template;
            template = Resources.Load<Material>("FlickCity_Base");
            if (template == null)
            {
                Shader s = Shader.Find("Standard");
                if (s == null) s = Shader.Find("Legacy Shaders/Diffuse");
                template = new Material(s);
            }
            return template;
        }
    }
}
