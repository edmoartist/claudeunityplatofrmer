using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Platformer.Rendering
{
    public static class PostProcessSetup
    {
        public static void ConfigureCamera(Camera cam)
        {
            var urpData = cam.GetUniversalAdditionalCameraData();
            if (urpData != null)
            {
                urpData.renderPostProcessing = true;
                urpData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                urpData.antialiasingQuality = AntialiasingQuality.High;
            }
        }

        public static Volume CreateGlobalVolume()
        {
            var go = new GameObject("PostProcessVolume");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;

            var profile = vol.profile;

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.35f;
            bloom.intensity.overrideState = true;
            bloom.threshold.value = 1.1f;
            bloom.threshold.overrideState = true;
            bloom.scatter.value = 0.65f;
            bloom.scatter.overrideState = true;

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.contrast.value = 8f;
            colorAdj.contrast.overrideState = true;
            colorAdj.saturation.value = 12f;
            colorAdj.saturation.overrideState = true;

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.value = TonemappingMode.ACES;
            tonemapping.mode.overrideState = true;

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.22f;
            vignette.intensity.overrideState = true;
            vignette.smoothness.value = 0.35f;
            vignette.smoothness.overrideState = true;

            return vol;
        }
    }
}
