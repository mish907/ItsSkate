using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The camera's look: soft bloom on bright things, filmic tone mapping (so the sunlit
    /// city doesn't clip), a little contrast and warmth, and a vignette. Bloom is skipped
    /// on low graphics. Uses the Hidden/FlickCity/Post shader, which a material in Resources
    /// keeps in the build.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PostFX : MonoBehaviour
    {
        public bool bloom = true;
        public float exposure = 0.85f;
        public float bloomThreshold = 1.8f;
        public float bloomIntensity = 0.25f;
        public float contrast = 1.06f;
        public float saturation = 1.08f;
        public float vignette = 0.55f;
        public Color tint = new Color(1f, 0.985f, 0.96f);

        const int Levels = 4;
        static readonly int ThresholdId = Shader.PropertyToID("_Threshold");
        static readonly int KneeId = Shader.PropertyToID("_Knee");
        static readonly int BloomTexId = Shader.PropertyToID("_BloomTex");
        static readonly int BloomIntensityId = Shader.PropertyToID("_BloomIntensity");
        static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        static readonly int ContrastId = Shader.PropertyToID("_Contrast");
        static readonly int SaturationId = Shader.PropertyToID("_Saturation");
        static readonly int VignetteId = Shader.PropertyToID("_Vignette");
        static readonly int TintId = Shader.PropertyToID("_Tint");

        Material mat;
        readonly RenderTexture[] chain = new RenderTexture[Levels];

        void Awake()
        {
            var source = Resources.Load<Material>("FlickCity_Post");
            Shader s = source != null ? source.shader : Shader.Find("Hidden/FlickCity/Post");
            if (s != null && s.isSupported) mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            else enabled = false;
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null)
            {
                Graphics.Blit(src, dst);
                return;
            }
            mat.SetFloat(ExposureId, exposure);
            mat.SetFloat(ContrastId, contrast);
            mat.SetFloat(SaturationId, saturation);
            mat.SetFloat(VignetteId, vignette);
            mat.SetColor(TintId, tint);

            RenderTexture bloomTex = null;
            if (bloom)
            {
                // bright parts at half size, blurred down a few levels and added back up
                mat.SetFloat(ThresholdId, bloomThreshold);
                mat.SetFloat(KneeId, bloomThreshold * 0.5f);
                int w = src.width / 2, h = src.height / 2;
                RenderTextureFormat fmt = src.format;
                int n = 0;
                for (; n < Levels && w >= 8 && h >= 8; n++, w /= 2, h /= 2)
                {
                    chain[n] = RenderTexture.GetTemporary(w, h, 0, fmt);
                    chain[n].filterMode = FilterMode.Bilinear;
                    Graphics.Blit(n == 0 ? src : chain[n - 1], chain[n], mat, n == 0 ? 0 : 1);
                }
                for (int i = n - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], mat, 2);
                bloomTex = n > 0 ? chain[0] : null;
                for (int i = 1; i < n; i++)
                {
                    RenderTexture.ReleaseTemporary(chain[i]);
                    chain[i] = null;
                }
            }
            mat.SetTexture(BloomTexId, bloomTex != null ? (Texture)bloomTex : Texture2D.blackTexture);
            mat.SetFloat(BloomIntensityId, bloomTex != null ? bloomIntensity : 0f);
            Graphics.Blit(src, dst, mat, 3);
            if (bloomTex != null)
            {
                RenderTexture.ReleaseTemporary(bloomTex);
                chain[0] = null;
            }
        }
    }
}
