using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Platformer.EditorTools
{
    public static class URPSetupMenu
    {
        [MenuItem("Tools/Platformer/Setup URP Pipeline", priority = 30)]
        public static void SetupURP()
        {
            const string dir = "Assets/Settings";
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets", "Settings");

            var pipeline = CreatePipelineAsset(dir);
            CreatePostProcessProfile(dir);

            SetGraphicsPipeline(pipeline);
            Debug.Log("[Platformer] URP configured.\n" +
                      $"  Pipeline: {dir}/PlatformerURP.asset\n" +
                      $"  Post-process: {dir}/PostProcessProfile.asset\n" +
                      "Use Tools > Platformer > Build Test Scene to play.");
        }

        private static UniversalRenderPipelineAsset CreatePipelineAsset(string dir)
        {
            string path = $"{dir}/PlatformerURP.asset";

            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (existing != null) return existing;

            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendererData.name = "PlatformerURP Renderer";

            string rendererPath = $"{dir}/PlatformerURP_Renderer.asset";
            AssetDatabase.CreateAsset(rendererData, rendererPath);

            var pipeline = UniversalRenderPipelineAsset.Create(rendererData);
            pipeline.name = "PlatformerURP";

            pipeline.renderScale = 1f;
            pipeline.msaaSampleCount = 4;
            pipeline.supportsHDR = true;
            pipeline.shadowDistance = 60f;

            AssetDatabase.CreateAsset(pipeline, path);
            AssetDatabase.SaveAssets();
            return pipeline;
        }

        private static void CreatePostProcessProfile(string dir)
        {
            string path = $"{dir}/PostProcessProfile.asset";

            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) return;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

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

            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
        }

        private static void SetGraphicsPipeline(RenderPipelineAsset pipeline)
        {
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }
    }
}
