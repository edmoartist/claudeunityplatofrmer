using UnityEngine;

namespace Platformer.World
{
    /// <summary>
    /// Creates simple coloured materials for the runtime greybox, working across
    /// render pipelines: prefers URP/Lit, then HDRP/Lit, then the built-in
    /// Standard shader, and finally any unlit fallback so geometry is always
    /// visible regardless of the active pipeline.
    /// </summary>
    public static class MaterialFactory
    {
        private static Shader _cached;

        private static Shader ResolveShader()
        {
            if (_cached != null) return _cached;
            _cached = Shader.Find("Universal Render Pipeline/Lit")
                      ?? Shader.Find("HDRP/Lit")
                      ?? Shader.Find("Standard")
                      ?? Shader.Find("Sprites/Default");
            return _cached;
        }

        public static Material Create(Color color)
        {
            var mat = new Material(ResolveShader()) { color = color };
            // URP uses "_BaseColor"; set both so the colour applies either way.
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            return mat;
        }
    }
}
