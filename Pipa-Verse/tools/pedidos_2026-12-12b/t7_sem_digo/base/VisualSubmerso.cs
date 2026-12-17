using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Visual embaixo d'água (missões do lago): com o jogador submerso a câmera fica abaixo da superfície (senão ela ficava
    /// por cima olhando o espelho d'água e o fundo do lago, o carretel etc. não apareciam); com a câmera dentro d'água entra
    /// a névoa verde-azulada de lago (some ao sair, a névoa da cena volta como estava). Roda depois do CameraRig (LateUpdate).
    /// </summary>
    public class VisualSubmerso : MonoBehaviour
    {
        /// <summary>Cor e densidade (exp²) da água do lago; a câmera fica pelo menos FOLGA abaixo da superfície.</summary>
        public Color cor = new Color(0.10f, 0.30f, 0.30f);
        public float densidade = 0.16f;
        const float FOLGA = 0.25f;

        Mergulho mergulho;
        bool dentro;
        bool fogAntes; Color corAntes; FogMode modoAntes; float densAntes, iniAntes, fimAntes;

        void LateUpdate()
        {
            // 05/11/2026 (agente FF, ativação travada): o 1º LateUpdate montava a grade do lago/riacho (malhas inteiras, 189 ms) no
            // quadro da ativação da cidade. Enquanto a FilaCarga trabalha (tela de carregamento) a grade é montada por ela.
            if (AguaMundo.EsperarFila()) return;
            if (mergulho == null) mergulho = FindFirstObjectByType<Mergulho>();
            var p = transform.position;
            float? nivel = AguaMundo.Nivel(p);
            // jogador submerso: câmera embaixo d'água junto com ele
            if (mergulho != null && mergulho.Submerso && nivel.HasValue && p.y > nivel.Value - FOLGA)
            {
                p.y = nivel.Value - FOLGA;
                transform.position = p;
            }
            bool agora = nivel.HasValue && p.y < nivel.Value - 0.02f;
            if (agora == dentro) return;
            dentro = agora;
            if (dentro)
            {
                fogAntes = RenderSettings.fog; corAntes = RenderSettings.fogColor; modoAntes = RenderSettings.fogMode;
                densAntes = RenderSettings.fogDensity; iniAntes = RenderSettings.fogStartDistance; fimAntes = RenderSettings.fogEndDistance;
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = cor; RenderSettings.fogDensity = densidade;
            }
            else
            {
                RenderSettings.fog = fogAntes; RenderSettings.fogColor = corAntes; RenderSettings.fogMode = modoAntes;
                RenderSettings.fogDensity = densAntes; RenderSettings.fogStartDistance = iniAntes; RenderSettings.fogEndDistance = fimAntes;
            }
        }

        void OnDisable()
        {
            if (!dentro) return;
            dentro = false;
            RenderSettings.fog = fogAntes; RenderSettings.fogColor = corAntes; RenderSettings.fogMode = modoAntes;
            RenderSettings.fogDensity = densAntes; RenderSettings.fogStartDistance = iniAntes; RenderSettings.fogEndDistance = fimAntes;
        }
    }
}
