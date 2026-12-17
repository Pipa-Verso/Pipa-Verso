using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Perfil de render por nível de qualidade (0 Baixa/leve, 1 Média, 2 Alta) no asset URP — 04/11/2026, plano de otimização,
    /// etapa 4: aplicado ANTES de a cidade carregar (<see cref="AntesDoMundo"/>, com o nível de <see cref="Demo.QualidadeAuto"/>)
    /// e de novo a cada troca de nível (JogoDemo.Qualidade). Leve: render interno de até 720p (FSR reconstrói), sombra principal
    /// curta de 1024 em 1 cascata, sem MSAA. Antes o asset abria na Alta (sombra 4096, MSAA 4×, 100%) e só baixava depois da cidade.
    /// </summary>
    public static class PerfilGrafico
    {
        /// <summary>Altura máxima do render interno no perfil leve (px).</summary>
        public const int ALTURA_LEVE = 720;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AntesDoMundo()
        {
            int q = Demo.QualidadeAuto.NivelInicial();
            AplicarUrp(q);
            Debug.Log($"[PerfilGrafico] antes do mundo: nível {q} ({Demo.QualidadeAuto.Descricao})");
        }

        /// <summary>Escala do render interno para o nível <paramref name="q"/>.</summary>
        public static float EscalaRender(int q)
        {
            if (q > 0) return 1f;   // média e alta: resolução da tela (Web incluída, 27/10/2026)
            float teto = Screen.height > 0 ? Mathf.Min(1f, (float)ALTURA_LEVE / Screen.height) : 1f;
            return Mathf.Min(Demo.MenuInicial.MaquinaFraca ? 0.7f : 0.8f, teto);
        }

        public static void AplicarUrp(int q)
        {
            if (!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return;
            urp.renderScale = EscalaRender(q);
            urp.upscalingFilter = UpscalingFilterSelection.FSR;
            // Sombras: a câmera fica a 5,5 m (até 10 m) do jogador; a primeira cascata cobre 12 m para ele estar sempre na mais
            // nítida. 20/10/2026 (60 fps): cada cascata redesenha todos os objetos com sombra; alta 4→2 cascatas (90→70 m), média 3→2
            urp.shadowDistance = q == 0 ? 35f : q == 1 ? 50f : 70f;
            urp.shadowCascadeCount = q == 0 ? 1 : 2;
            urp.cascade2Split = 15f / (q == 1 ? 50f : 70f);
            urp.cascade3Split = new Vector2(12f / 60f, 30f / 60f);
            urp.cascade4Split = new Vector3(12f / 90f, 30f / 90f, 55f / 90f);
            urp.cascadeBorder = 0.15f;
            urp.mainLightShadowmapResolution = q == 0 ? 1024 : q == 1 ? 2048 : 4096;
            // 03/11/2026 (faixas e anéis na sombra da laje no fim da tarde): 0,25/0,3 dava acne com o sol baixo
            urp.shadowDepthBias = q == 0 ? 1.0f : 0.8f;
            urp.shadowNormalBias = q == 0 ? 1.0f : 0.7f;
            urp.msaaSampleCount = q == 2 ? 4 : 1;
        }
    }
}
