using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 03/11/2026 (vídeos Bike_caiu e Bike_recuperar do Eduardo): números ajustáveis da bike que tomba na batida, do corpo que
    /// nunca fica dentro de objeto e da recuperação paga da bike. Para ajustar sem mexer no código: criar o asset
    /// (Create ▸ PipaVerse ▸ Parâmetros da queda de bike) em Resources/ParametrosBikeQueda; sem asset valem os padrões abaixo.
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/Parâmetros da queda de bike", fileName = "ParametrosBikeQueda")]
    public class ParametrosBikeQueda : ScriptableObject
    {
        [Header("Bike que tomba na batida (BikeTombada)")]
        [Tooltip("kg — BMX aro 20 de aço")] public float massaBike = 11f;
        [Tooltip("rad/s em volta do eixo da bike no começo do tombo (a batida desequilibra a bike para o lado)")] public float giroInicial = 2.2f;
        [Tooltip("fração da velocidade do ciclista que a bike leva ao cair (o resto fica no obstáculo)")] public float fracaoVelocidade = 0.35f;
        [Tooltip("m/s — teto da velocidade da bike largada")] public float velocidadeMaxBike = 6f;
        [Tooltip("atrito das peças da bike com o chão (0…1)")] public float atrito = 0.8f;
        [Tooltip("m/s e rad/s abaixo dos quais a bike conta como parada")] public float repousoVel = 0.05f, repousoGiro = 0.15f;
        [Tooltip("s parada até virar estática")] public float repousoTempo = 0.4f;
        [Tooltip("s — tempo máximo da bike física (depois congela onde está)")] public float tempoMax = 5f;
        [Tooltip("m — peça menor que isto não ganha colisor próprio")] public float pecaMinima = 0.015f;
        [Tooltip("m — se a bike descer mais que isto abaixo de onde caiu, atravessou o chão: volta em pé no lugar")] public float quedaMaxAbaixo = 3f;

        [Header("Corpo nunca dentro de objeto (DesencaixeCorpo) — LEI: ≤ 1 mm")]
        [Tooltip("m — penetração aceita do corpo físico no cenário (LEI do Eduardo: 1 mm)")] public float toleranciaPenetracao = 0.001f;
        [Tooltip("m — o quanto uma parte do corpo pode ser empurrada para fora num passo de física")] public float empurraoMaxPorPasso = 0.25f;
        [Tooltip("camadas que o corpo nunca pode atravessar (inclui MeshCollider de rampa, caixote, muro)")]
        public LayerMask camadasSolidas = ~((1 << Tri.CamadaMoradores) | (1 << Tri.CamadaJogador) | (1 << Tri.CamadaPipa) | (1 << Tri.CamadaPanorama) | (1 << Tri.CamadaSoCamera) | (1 << 13));
        [Tooltip("m — a cápsula do jogador é testada esta altura acima do chão (o chão embaixo não conta como obstáculo)")] public float folgaChao = 0.03f;
        [Tooltip("m entre os anéis da busca de lugar livre")] public float buscaPasso = 0.25f;
        [Tooltip("m — raio máximo da busca de lugar livre")] public float buscaRaioMax = 5f;
        [Tooltip("direções por anel da busca")] public int buscaDirecoes = 12;
        [Tooltip("m — de que altura acima do ponto o raio procura o chão (pega o topo da rampa também)")] public float buscaAltura = 2.5f;

        [Header("Recuperar a bike (RecuperarBike / Jogo.RecuperarBikePaga)")]
        [Tooltip("Reelo Coins — taxa da recuperação (fala do Eduardo, 03/11: \"pago uma tachinha e retira a bike\")")] public int taxaRecuperar = 30;
        [Tooltip("m — a bike só conta como perdida longe disto do jogador")] public float distanciaMinRecuperar = 25f;
        [Tooltip("onde aparece a opção na casa: deslocamento a partir do portão da garagem (por fora)")] public Vector3 casaOpcaoDesloc = new Vector3(2.4f, 0f, 0.8f);
        [Tooltip("m — alcance da opção na casa")] public float casaOpcaoAlcance = 1.6f;
        [Tooltip("onde a bike devolvida na casa é estacionada: deslocamento a partir do portão (quando não é a bike da garagem)")] public Vector3 casaBikeDesloc = new Vector3(1.6f, 0f, 1.6f);

        static ParametrosBikeQueda padrao;
        /// <summary>O asset de Resources/ParametrosBikeQueda, ou os valores padrão.</summary>
        public static ParametrosBikeQueda Padrao
        {
            get
            {
                if (padrao == null) padrao = Resources.Load<ParametrosBikeQueda>("ParametrosBikeQueda");
                if (padrao == null) { padrao = CreateInstance<ParametrosBikeQueda>(); padrao.name = "ParametrosBikeQueda_padrao"; }
                return padrao;
            }
        }
    }
}
