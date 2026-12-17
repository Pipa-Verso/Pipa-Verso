using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Diretor da população (POP-01/02/03/08, MUN-11, EXE-15, TRA-06/07/10): lê o PopCiclo UMA vez por meio segundo para a hora do
    /// jogo (CicloDiaNoite.Hora) e o dia da semana, e entrega a cada sistema a fração que vale agora em cada bairro.
    /// Quem obedece: ReguladorPedestres (moradores na rua), GerenteCenarios (orçamento de cenário), ReguladorTransito
    /// (carros acordados e estacionados), MultidaoCidade (se religada: FatorPedestres), LuzesDistantes.
    /// Criado sozinho na cena ReeloCity (como os outros sistemas do mundo); cada parte pode ser desligada pelos campos.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class DiretorPopulacao : MonoBehaviour
    {
        public static bool Ativo = true;
        public static DiretorPopulacao Instancia { get; private set; }

        [Tooltip("Tabela popcycle. Vazio = PopCiclo.Padrao (números do GTA IV adaptados aos bairros).")]
        public PopCiclo tabela;
        public ParametrosSpawn spawn = new ParametrosSpawn();

        [Header("Regra do Eduardo (09/10): rua quase vazia de carros à noite")]
        [Tooltip("Liga: à noite (CicloDiaNoite.Noite) a fração de carros desce até 'fracaoCarrosNoite', como o NoiteCidade fazia. Desliga: só a curva do GTA (0,76 de madrugada).")]
        public bool respeitarRuaVaziaNoite = true;
        public float fracaoCarrosNoite = 0.12f;      // FRACAO_CARROS_NOITE do NoiteCidade

        [Tooltip("Evento na Arena (jogo, show): multiplica pedestres/cenário da Arena.")]
        public float eventoArena = 1f;

        [Header("Partes (desligue para testar uma por vez)")]
        public bool regularPedestres = true, cenarios = true, ritmoAmbiente = true, lodIa = true, regularTransito = true,
                    luzesDistantes = true, placaRua = true, redeViaria = true, mapaServicos = true;

        public PopCiclo Tabela => tabela != null ? tabela : PopCiclo.Padrao;

        readonly LinhaPop[] linhas = new LinhaPop[6];
        readonly float[] fPed = new float[6], fCar = new float[6], fEst = new float[6], fCen = new float[6];
        float proximo;

        /// <summary>Fração (0–1) global de pedestres para a MultidaoCidade (média ponderada pela zona da câmera).</summary>
        public static float FatorPedestres => Instancia != null ? Instancia.fPed[(int)Instancia.BairroCamera] : 1f;
        public BairroPop BairroCamera { get; private set; }
        public float Hora => CicloDiaNoite.Hora;

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() => CargaCidade.Sempre("DiretorPopulacao", Criar);

        static void Criar()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity" || Instancia != null) return;
            new GameObject("DiretorPopulacao_GTA4").AddComponent<DiretorPopulacao>();
        }

        void Awake() { Instancia = this; Recalcular(); }

        void Start()
        {
            gameObject.AddComponent<SorteioCalcada>();
            if (regularPedestres) gameObject.AddComponent<ReguladorPedestres>();
            if (cenarios) gameObject.AddComponent<GerenteCenarios>();
            if (ritmoAmbiente) gameObject.AddComponent<RitmoAmbiente>();
            if (lodIa) gameObject.AddComponent<LodIaNpc>();
            if (mapaServicos) gameObject.AddComponent<MapaServicos>();
            if (redeViaria) gameObject.AddComponent<RedeViariaInfo>();
            if (regularTransito) gameObject.AddComponent<ReguladorTransito>();
            if (luzesDistantes) gameObject.AddComponent<LuzesDistantes>();
            if (placaRua) gameObject.AddComponent<PlacaRua>();
        }

        void Update()
        {
            SemanaJogo.Atualizar(CicloDiaNoite.Hora);
            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;
            Recalcular();
        }

        void Recalcular()
        {
            var t = Tabela; float h = CicloDiaNoite.Hora; bool fds = SemanaJogo.FimDeSemana;
            for (int i = 0; i < 6; i++)
            {
                var b = (BairroPop)i;
                var l = t.Amostra(b, h, fds);
                if (b == BairroPop.Arena && eventoArena != 1f) { l.pedestres *= eventoArena; l.cenario *= eventoArena; }
                linhas[i] = l;
                t.Picos(b, fds, out float pp, out float pc, out float pe);
                fPed[i] = Mathf.Clamp01(l.pedestres / pp) * ChuvaPopulacao.FatorRua;   // chuva etapa 4: menos gente na rua (recolhida fora da vista)
                fCen[i] = l.pedestres > 0.01f ? Mathf.Clamp01(l.cenario / l.pedestres) : 0f;
                float car = Mathf.Clamp01(l.carros / pc);
                if (respeitarRuaVaziaNoite) car = Mathf.Lerp(car, Mathf.Min(car, fracaoCarrosNoite), CicloDiaNoite.Noite);
                fCar[i] = car;
                fEst[i] = Mathf.Clamp01(l.estacionados / pe);
            }
            var cam = Camera.main;
            if (cam != null) BairroCamera = ZonasCidade.BairroEm(cam.transform.position);
        }

        public LinhaPop Linha(BairroPop b) => linhas[(int)b];
        /// <summary>POP-02: fração do pico de pedestres do bairro agora (curva "normalizado").</summary>
        public float FracaoPedestres(BairroPop b) => fPed[(int)b];
        /// <summary>POP-08: parte da população visível que fica PARADA em cenário (#Scenario / #Peds).</summary>
        public float FracaoCenario(BairroPop b) => fCen[(int)b];
        /// <summary>TRA-06: fração dos carros do bairro que ficam acordados.</summary>
        public float FracaoCarros(BairroPop b) => fCar[(int)b];
        /// <summary>TRA-07: fração das vagas ocupadas por estacionados.</summary>
        public float FracaoEstacionados(BairroPop b) => fEst[(int)b];

        /// <summary>Para teste: texto curto do estado.</summary>
        public string Resumo()
        {
            var b = BairroCamera; var l = Linha(b);
            return $"{SemanaJogo.Dia}{(SemanaJogo.FimDeSemana ? " fds" : "")} {Hora:00.0}h {b}: ped {l.pedestres:0} ({fPed[(int)b]:P0}) cen {l.cenario:0} car {l.carros:0} ({fCar[(int)b]:P0}) est {l.estacionados:0} viat {l.pctViatura:0}%";
        }
    }
}
