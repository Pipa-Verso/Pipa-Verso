using UnityEditor;
using UnityEngine;

namespace PipaVerse.GTA4.Editor
{
    /// <summary>
    /// 16/10/2026 (VEI-11 sem asset): cria Resources/GTA4/FumacaMotor.mat — partícula transparente (alpha blend) com o shader de
    /// partículas do URP (o mesmo do M_Fire do pacote BluBlu, para garantir que o shader está no projeto). A textura redonda é
    /// gerada pelo DanoVeiculo em tempo de jogo. Recusa em Play.
    /// </summary>
    public static class MaterialFumacaGTA4
    {
        const string Caminho = "Assets/PipaVerse/Resources/GTA4/FumacaMotor.mat";

        [MenuItem("Pipa Verse/GTA4/Criar material da fumaça")]
        public static void Criar()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[GTA4/Veículos] Criar material da fumaça: saia do Play primeiro."); return; }
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null)
            {
                var modelo = AssetDatabase.LoadAssetAtPath<Material>("Assets/BluBlu Games/Low Poly Forest Mini Pack/FX/FX_Materials/M_Fire.mat");
                if (modelo != null) sh = modelo.shader;
            }
            if (sh == null) { Debug.LogError("[GTA4/Veículos] shader de partículas do URP não encontrado"); return; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(Caminho);
            bool novo = m == null;
            if (novo) m = new Material(sh) { name = "FumacaMotor" }; else m.shader = sh;
            // transparente, alpha blend (URP: _Surface 1, _Blend 0), sem escrita de profundidade, fila Transparent
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f); m.SetFloat("_SoftParticlesEnabled", 0f);
            m.SetColor("_BaseColor", Color.white);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.DisableKeyword("_ALPHAMODULATE_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (novo)
            {
                System.IO.Directory.CreateDirectory("Assets/PipaVerse/Resources/GTA4");
                AssetDatabase.CreateAsset(m, Caminho);
            }
            else EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GTA4/Veículos] material da fumaça {(novo ? "criado" : "atualizado")}: {Caminho} (shader {sh.name})");
        }
    }
}
