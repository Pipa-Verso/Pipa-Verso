using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Editor
{
    /// <summary>Cria os materiais-modelo em Resources/MatBase (ver MateriaisBase).</summary>
    public static class CriarMateriaisBase
    {
        const string Pasta = "Assets/PipaVerse/Resources/MatBase";

        [MenuItem("Pipa Verse/Criar materiais base")]
        public static void Criar()
        {
            Directory.CreateDirectory(Pasta);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Salvar("LitOpaco", Lit(lit, false));
            Salvar("LitEmissivo", Lit(lit, true));
            Salvar("UnlitOpaco", Unlit(unlit, false, false));
            Salvar("UnlitTransparente", Unlit(unlit, true, false));
            Salvar("UnlitAditivo", Unlit(unlit, true, true));
            AssetDatabase.SaveAssets();
            Debug.Log("Materiais base criados");
        }

        static Material Lit(Shader s, bool emissao)
        {
            var m = new Material(s);
            m.SetFloat("_Cull", 0f); // dois lados (vela da pipa, laços)
            m.doubleSidedGI = true;
            if (emissao)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white * 0.3f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }

        static Material Unlit(Shader s, bool transparente, bool aditivo)
        {
            var m = new Material(s);
            if (transparente)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", aditivo ? 2f : 0f);
                m.SetFloat("_Cull", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)(aditivo ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            return m;
        }

        static void Salvar(string nome, Material m)
        {
            var path = $"{Pasta}/{nome}.mat";
            var existente = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existente != null) { existente.CopyPropertiesFromMaterial(m); existente.shaderKeywords = m.shaderKeywords; existente.renderQueue = m.renderQueue; existente.SetOverrideTag("RenderType", m.GetTag("RenderType", false)); EditorUtility.SetDirty(existente); }
            else AssetDatabase.CreateAsset(m, path);
        }
    }
}
