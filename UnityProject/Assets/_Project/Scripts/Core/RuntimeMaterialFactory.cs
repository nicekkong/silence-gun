using UnityEngine;

namespace SilenceGun.Core
{
    public static class RuntimeMaterialFactory
    {
        public static Material CreateSafeMaterial(
            string resourcesMaterialName,
            string primaryShaderName,
            string fallbackShaderName,
            Color color)
        {
            Material mat = null;

            if (!string.IsNullOrEmpty(resourcesMaterialName))
            {
                Material resMat = Resources.Load<Material>(resourcesMaterialName);
                if (resMat != null)
                {
                    mat = new Material(resMat);
                }
            }

            if (mat == null)
            {
                Shader shader = !string.IsNullOrEmpty(primaryShaderName) ? Shader.Find(primaryShaderName) : null;
                if (shader == null && !string.IsNullOrEmpty(fallbackShaderName))
                {
                    shader = Shader.Find(fallbackShaderName);
                }
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader != null)
                {
                    mat = new Material(shader);
                }
            }

            if (mat != null)
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                mat.color = color;
            }

            return mat;
        }
    }
}
