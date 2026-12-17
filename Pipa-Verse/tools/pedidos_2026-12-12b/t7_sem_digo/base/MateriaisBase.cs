using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Materiais criados em tempo de jogo partem de modelos em
    /// Resources/MatBase (criados pelo editor). Assim os shaders e as variantes
    /// usadas (transparente, aditivo, emissão) entram na build Web — com
    /// Shader.Find a Unity removia o shader e o jogo travava no navegador.
    /// </summary>
    public static class MateriaisBase
    {
        static Material Base(string nome)
        {
            var m = Resources.Load<Material>("MatBase/" + nome);
            if (m == null) { Debug.LogError("Material base ausente: " + nome); return new Material(Shader.Find("Hidden/InternalErrorShader")); }
            return new Material(m);
        }

        /// <summary>URP Lit, dois lados; com emissão opcional (branca, intensidade <paramref name="emissao"/>).</summary>
        public static Material Lit(Color c, float smooth = 0.45f, float emissao = 0f)
        {
            var m = Base(emissao > 0f ? "LitEmissivo" : "LitOpaco");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            if (emissao > 0f) m.SetColor("_EmissionColor", Color.white * emissao);
            return m;
        }

        /// <summary>URP Unlit: opaco, transparente (alfa) ou aditivo.</summary>
        public static Material Unlit(Color c, bool transparente, bool aditivo = false)
        {
            var m = Base(aditivo ? "UnlitAditivo" : transparente ? "UnlitTransparente" : "UnlitOpaco");
            m.SetColor("_BaseColor", c);
            return m;
        }
    }
}
