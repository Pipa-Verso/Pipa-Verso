using UnityEngine;

namespace PipaVerse.GTA4
{
    // CAM-03 — Ver mais longe quando a câmera sobe. Origem: GTA IV visualSettings.dat
    // misc.Multiplier.heightStart 100 / heightEnd 250 / farClipMultiplier 2 / nearFogMultiplier 0.5; corte padrão do timecyc 1 500 m.
    // A altura é medida em relação ao chão de referência (nível do mar do mapa), não ao chão sob a câmera.
    [DefaultExecutionOrder(820)]
    [RequireComponent(typeof(Camera))]
    public class VisaoPorAltura : MonoBehaviour
    {
        [Tooltip("Altura (m, Y do mundo) onde começa a aumentar. GTA: 100 m num mapa de ~6 km; na escala da Reelo City usamos 40 m (topo do morro/terraços).")]
        public float alturaInicio = 40f;
        [Tooltip("Altura onde chega ao máximo. GTA: 250 m; aqui 120 m (pipa planando, topo das torres).")]
        public float alturaFim = 120f;
        [Tooltip("Y do chão de referência (nível da rua principal).")]
        public float yReferencia = 0f;
        [Tooltip("farClipMultiplier do GTA IV.")]
        public float multiplicadorCorte = 2f;
        [Tooltip("nearFogMultiplier do GTA IV: a névoa perto cai pela metade → o início e o fim da névoa linear se afastam por 1/0,5.")]
        public float multiplicadorNevoaPerto = 0.5f;
        [Tooltip("Suavização (s) para não pular no elevador.")]
        public float suavizar = 0.8f;
        [Tooltip("Se não houver ClimaHorario na cena, este componente afasta a névoa linear sozinho.")]
        public bool controlarNevoaSemClima = true;

        /// <summary>0 = abaixo do início, 1 = acima do fim.</summary>
        public static float Fator { get; private set; }
        /// <summary>Multiplicador do plano de corte distante (1 → 2).</summary>
        public static float FatorCorte { get; private set; } = 1f;
        /// <summary>Multiplicador das distâncias de névoa (1 → 2): ClimaHorario usa isto.</summary>
        public static float FatorNevoa { get; private set; } = 1f;

        Camera cam; float corteBase; float nevoaIni0, nevoaFim0; bool nevoaGuardada;

        void Awake() { cam = GetComponent<Camera>(); corteBase = cam.farClipPlane; }

        void LateUpdate()
        {
            float alvo = Mathf.InverseLerp(alturaInicio, alturaFim, transform.position.y - yReferencia);
            Fator = Mathf.MoveTowards(Fator, alvo, Time.deltaTime / Mathf.Max(0.01f, suavizar));
            float f = Mathf.SmoothStep(0f, 1f, Fator);
            // 05/11/2026 (agente DD): com o Horizonte ligado o corte base e o máximo da subida vêm do perfil (antes: 1 200 m da cena × até 2)
            bool hz = PipaVerse.Mundo.Horizonte.Ligado;
            FatorCorte = Mathf.Lerp(1f, hz ? PipaVerse.Mundo.Horizonte.MultAltura : multiplicadorCorte, f);
            FatorNevoa = Mathf.Lerp(1f, 1f / Mathf.Max(0.05f, multiplicadorNevoaPerto), f);
            cam.farClipPlane = (hz ? PipaVerse.Mundo.Horizonte.Corte : corteBase) * FatorCorte;

            if (controlarNevoaSemClima && ClimaHorario.Instancia == null && RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear)
            {
                if (!nevoaGuardada) { nevoaIni0 = RenderSettings.fogStartDistance; nevoaFim0 = RenderSettings.fogEndDistance; nevoaGuardada = true; }
                float fim = PipaVerse.Mundo.Horizonte.LimitarFim(nevoaFim0 * FatorNevoa);
                RenderSettings.fogStartDistance = PipaVerse.Mundo.Horizonte.LimitarInicio(nevoaIni0 * FatorNevoa, fim);
                RenderSettings.fogEndDistance = fim;
            }
        }

        void OnDisable()
        {
            if (cam != null) cam.farClipPlane = PipaVerse.Mundo.Horizonte.Ligado ? PipaVerse.Mundo.Horizonte.Corte : corteBase;
            if (nevoaGuardada && RenderSettings.fogMode == FogMode.Linear) { RenderSettings.fogStartDistance = nevoaIni0; RenderSettings.fogEndDistance = nevoaFim0; }
            FatorCorte = FatorNevoa = 1f; Fator = 0f;
        }
    }
}
