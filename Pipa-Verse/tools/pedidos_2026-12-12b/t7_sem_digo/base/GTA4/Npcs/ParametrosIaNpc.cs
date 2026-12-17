using UnityEngine;

namespace PipaVerse.GTA4
{
    // Números de ajuste da IA dos NPCs, todos com o valor do GTA IV como padrão (origem em cada linha).
    // Crie um asset em Resources/GTA4/ParametrosIaNpc para mudar sem recompilar; sem asset, valem os padrões.
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Parâmetros da IA dos NPCs", fileName = "ParametrosIaNpc")]
    public class ParametrosIaNpc : ScriptableObject
    {
        [Header("Percepção (NPC-01, NPC-14)")]
        [Tooltip("s entre leituras de eventos (VidaNpc já usava 0,2 s)")] public float intervaloPercepcao = 0.2f;
        [Tooltip("graus do cone de visão (NPC-14: ≈120° à frente)")] public float campoVisao = 120f;
        [Tooltip("m — acima disso não faz raycast de visão (NPC-14: 30 m)")] public float distanciaMaxRaycast = 30f;
        [Tooltip("altura dos olhos (m)")] public float alturaOlhos = 1.55f;

        [Header("Tempos de reação (NPC-13, Ambient.dat SetTiming_*)")]
        [Tooltip("ShockEventHurryAway/Watch/GoTo (0,5 s)")] public float atrasoReacao = 0.5f;
        [Tooltip("SetTiming_Flee (0,25 s)")] public float atrasoFuga = 0.25f;
        [Tooltip("WatchMelee: intervalo (1,0 s)")] public float intervaloAssistirBriga = 1f;

        [Header("Choque / multidão (NPC-12, NPC-13)")]
        [Tooltip("m até onde vai o 'ir ver' (anel em volta do ponto)")] public Vector2 anelIrVer = new Vector2(2f, 4f);
        [Tooltip("m do anel em volta de um ferido (NPC-19: 1,5–2,5 m)")] public Vector2 anelFerido = new Vector2(1.5f, 2.5f);
        [Tooltip("m que anda ao sair apressado antes de voltar à agenda (NPC-13: 15–30 m)")] public Vector2 distanciaSairApressado = new Vector2(15f, 30f);
        [Tooltip("multiplicador da velocidade ao sair apressado (AMB@HURRY_WALK) [inferido]")] public float velocidadeApressado = 1.4f;
        [Tooltip("m que o fugitivo põe entre ele e o evento")] public float distanciaFuga = 22f;
        [Tooltip("s máximos fugindo")] public float tempoMaxFuga = 12f;
        [Tooltip("quem foge anuncia 'pânico' (ev 65) — no máximo 1 vez a cada N s (multidão em camadas)")] public float intervaloPanico = 8f;
        [Tooltip("chance de quem assiste e tem hábito de celular filmar (POL-03) [inferido]")] [Range(0, 1)] public float chanceFilmar = 0.35f;
        [Tooltip("s ao telefone denunciando (CTaskComplexMobileMakeCall) [inferido]")] public float tempoLigacao = 6f;

        [Header("Fuga em pânico (NPC-21 NMOnFire)")]
        [Tooltip("ms entre trocas de direção (normal 1500, WEAK 400)")] public Vector2 zigueZagueMs = new Vector2(400f, 1500f);
        [Tooltip("graus de variação (140° → ±70°)")] public float zigueZagueGraus = 140f;

        [Header("Desvio de veículo (NPC-17 NMBrace)")]
        [Tooltip("s de previsão do veículo (braceTargetPredictionTime 0,45)")] public float previsaoVeiculo = 0.45f;
        [Tooltip("m (braceDistance 0,65)")] public float distanciaBrace = 0.65f;
        [Tooltip("m de margem a mais além do brace (NPC-17: 0,65–1 m)")] public float margemDesvio = 0.35f;
        [Tooltip("m do passo para fora do caminho (603)")] public float passoLateral = 1.8f;
        [Tooltip("s de espera entre desvios")] public float intervaloDesvio = 1.5f;

        [Header("Ambiente (NPC-24 SetTiming_Wander(8,0; 0,1; 0,3))")]
        public float intervaloIdle = 8f;
        [Range(0, 1)] public float chancePararIdle = 0.1f;
        [Range(0, 1)] public float chanceAdereco = 0.3f;

        [Header("Susto (NPC-27 NMFlinch)")]
        [Tooltip("ms que a inclinação do susto dura (1000–2000)")] public Vector2 sustoMs = new Vector2(1000f, 2000f);
        [Tooltip("NMBalance: chance de olhar para o agressor — normal/fraco/agressivo (0,2 / 0,1 / 0,7)")] public Vector3 olharAgressor = new Vector3(0.2f, 0.1f, 0.7f);

        [Header("Travou (EXE-02: 516 afastar de obstáculo, 960 voltar à NavMesh)")]
        public float tempoTravado = 3f;

        static ParametrosIaNpc atual;
        public static ParametrosIaNpc Atual
        {
            get
            {
                if (atual == null)
                {
                    atual = Resources.Load<ParametrosIaNpc>("GTA4/ParametrosIaNpc");
                    if (atual == null) atual = CreateInstance<ParametrosIaNpc>();
                }
                return atual;
            }
        }
    }
}
