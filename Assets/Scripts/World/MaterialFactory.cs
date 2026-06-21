using UnityEngine;

namespace Platformer.World
{
    public static class MaterialFactory
    {
        private static Shader _litShader;
        private static Shader _unlitShader;

        private static Shader LitShader => _litShader != null ? _litShader :
            (_litShader = Shader.Find("Universal Render Pipeline/Lit")
                          ?? Shader.Find("HDRP/Lit")
                          ?? Shader.Find("Standard")
                          ?? Shader.Find("Sprites/Default"));

        private static Shader UnlitShader => _unlitShader != null ? _unlitShader :
            (_unlitShader = Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Unlit/Color")
                            ?? Shader.Find("Sprites/Default"));

        public static Material Create(Color color, float smoothness = 0.5f, float metallic = 0f)
        {
            var mat = new Material(LitShader) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        public static Material CreateEmissive(Color color, Color emissionColor, float emissionIntensity = 1f,
            float smoothness = 0.6f)
        {
            var mat = Create(color, smoothness);
            mat.EnableKeyword("_EMISSION");
            Color emission = emissionColor * emissionIntensity;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return mat;
        }

        public static Material CreateUnlit(Color color)
        {
            var mat = new Material(UnlitShader) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            return mat;
        }

        public static Material CreateTransparent(Color color, float smoothness = 0.4f)
        {
            var mat = Create(color, smoothness);
            SetTransparent(mat);
            return mat;
        }

        private static void SetTransparent(Material mat)
        {
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
            }

            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        }
    }
}
