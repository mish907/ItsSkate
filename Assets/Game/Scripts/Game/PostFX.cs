using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FlickCity
{
    /// <summary>
    /// The camera's look, as a URP post-processing volume made in code, graded like a photo of a sunny city rather
    /// than a poster of one: filmic (ACES) tone mapping so the sunlit concrete and the sky round the sun roll off
    /// softly instead of clipping, exposed for the sunlit street (so the shade is darker than the sun, as it is),
    /// colours left close to how they are, a touch of warmth in the light and cool in the shadows, a little bloom
    /// round the sun and bright highlights, and a light vignette. The low board cam's wide lens bends a little at the
    /// edges, like a filmer's fisheye. On the Skater screen a shallow depth of field keeps the rider sharp and softens
    /// the street behind. (No motion blur: URP's camera blur would smear the rider the camera follows.)
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PostFX : MonoBehaviour
    {
        public float exposure = -0.3f;         // stops, before tone mapping
        public float bloomThreshold = 1.1f;
        public float bloomIntensity = 0.3f;
        public float contrast = 14f;          // -100 .. 100
        public float saturation = 0f;         // -100 .. 100 (ACES already deepens the colours)
        public float temperature = 3f;        // a touch warm, but the concrete stays grey
        public float vignette = 0.18f;
        public float fisheye = -0.2f;         // lens distortion on the low camera (negative bulges, like a fisheye)

        /// <summary>Follows the game camera: the fisheye goes with the low camera, the depth of field with the Skater screen.</summary>
        public SkateCamera follow;

        VolumeProfile profile;
        Bloom bloom;
        LensDistortion lens;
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

            // shadows lean blue (lit by the sky), highlights a little warm (lit by the sun)
            ShadowsMidtonesHighlights smh = profile.Add<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.94f, 0.98f, 1.08f, 0f));
            smh.highlights.Override(new Vector4(1.04f, 1.01f, 0.96f, 0f));

            bloom = profile.Add<Bloom>();
            bloom.threshold.Override(bloomThreshold);
            bloom.intensity.Override(bloomIntensity);
            bloom.scatter.Override(0.65f);

            Vignette v = profile.Add<Vignette>();
            v.intensity.Override(vignette);
            v.smoothness.Override(0.45f);

            lens = profile.Add<LensDistortion>();
            lens.intensity.Override(fisheye);
            lens.scale.Override(1f);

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

        /// <summary>Low graphics keeps the bloom cheap.</summary>
        public void SetHigh(bool on)
        {
            high = on;
            if (profile == null) return;
            bloom.highQualityFiltering.Override(on);
            bloom.downscale.Override(on ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
        }

        void LateUpdate()
        {
            // a replay picks its own lens
            if (follow != null && follow.replaying)
            {
                lens.active = follow.replayFisheye && fisheye != 0f;
                dof.mode.Override(DepthOfFieldMode.Off);
                return;
            }
            // the Skater screen and the menu: a portrait of the rider
            bool showroom = follow != null && (follow.showroom || follow.attract) && follow.target != null && follow.target.Rig != null;
            // (no fisheye over the park editor's view)
            lens.active = follow != null && follow.lowMode && !showroom && !follow.editing && fisheye != 0f;
            if (!showroom)
            {
                dof.mode.Override(DepthOfFieldMode.Off);
                return;
            }
            float focus = Vector3.Distance(transform.position, follow.target.Rig.FocusPoint(follow.showroom ? follow.showFocus : 0));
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
