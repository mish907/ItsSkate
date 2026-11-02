using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FlickCity
{
    /// <summary>
    /// The camera's look, as a URP post-processing volume made in code: filmic (ACES) tone mapping so the sunlit
    /// city doesn't clip, soft bloom, a touch of warmth and contrast, and a vignette, like a real camera. High
    /// graphics adds fine film grain. On the Skater screen a shallow depth of field keeps the rider sharp and
    /// softens the street behind. (No motion blur: URP's camera blur would smear the rider the camera follows.)
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PostFX : MonoBehaviour
    {
        public float exposure = 0.25f;        // stops, before tone mapping
        public float bloomThreshold = 1.1f;
        public float bloomIntensity = 0.35f;
        public float contrast = 8f;           // -100 .. 100
        public float saturation = 4f;         // -100 .. 100
        public float temperature = 7f;        // warm afternoon light
        public float vignette = 0.24f;
        public float grain = 0.14f;

        /// <summary>Follows the Skater screen's camera to focus the depth of field on the rider.</summary>
        public SkateCamera follow;

        VolumeProfile profile;
        Bloom bloom;
        FilmGrain film;
        DepthOfField dof;
        bool high = true;

        void Awake()
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Flick City look";
            profile.hideFlags = HideFlags.DontSave;

            Tonemapping tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);

            ColorAdjustments color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(exposure);
            color.contrast.Override(contrast);
            color.saturation.Override(saturation);

            WhiteBalance white = profile.Add<WhiteBalance>();
            white.temperature.Override(temperature);

            bloom = profile.Add<Bloom>();
            bloom.threshold.Override(bloomThreshold);
            bloom.intensity.Override(bloomIntensity);
            bloom.scatter.Override(0.65f);

            Vignette v = profile.Add<Vignette>();
            v.intensity.Override(vignette);
            v.smoothness.Override(0.45f);

            film = profile.Add<FilmGrain>();
            film.type.Override(FilmGrainLookup.Thin1);
            film.intensity.Override(grain);
            film.response.Override(0.85f);

            dof = profile.Add<DepthOfField>();
            dof.mode.Override(DepthOfFieldMode.Off);
            dof.focalLength.Override(70f);
            dof.aperture.Override(2.8f);

            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
            SetHigh(high);
        }

        void OnDestroy()
        {
            if (profile != null) Destroy(profile);
        }

        /// <summary>Low graphics drops the grain and keeps the bloom cheap.</summary>
        public void SetHigh(bool on)
        {
            high = on;
            if (profile == null) return;
            bloom.highQualityFiltering.Override(on);
            bloom.downscale.Override(on ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
            film.active = on;
        }

        void LateUpdate()
        {
            bool showroom = follow != null && follow.showroom && follow.target != null && follow.target.Rig != null;
            if (!showroom)
            {
                dof.mode.Override(DepthOfFieldMode.Off);
                return;
            }
            // the Skater screen: the rider in focus
            float focus = Vector3.Distance(transform.position, follow.target.Rig.FocusPoint(follow.showFocus));
            if (high)
            {
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(focus);
            }
            else
            {
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(focus + 1.5f);
                dof.gaussianEnd.Override(focus + 12f);
            }
        }
    }
}
