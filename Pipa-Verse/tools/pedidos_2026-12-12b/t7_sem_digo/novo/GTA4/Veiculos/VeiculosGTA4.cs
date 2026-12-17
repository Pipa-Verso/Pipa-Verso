using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Montagem automática da frente de VEÍCULOS no trânsito existente, SEM editar o TrafegoCidade:
    /// a cada 1 s procura carros do trânsito (Motorista) ainda sem <see cref="VeiculoGTA"/> e põe nele a ficha, a dinâmica da
    /// carroceria, a lataria, o dano, as luzes, o atropelamento, os pontos de embarque/câmera e a paleta. Também põe as luzes
    /// reais nos semáforos (LuzesSemaforo). Desligar tudo: <see cref="Ligado"/> = false antes do Play (ou no objeto).
    /// </summary>
    public class VeiculosGTA4 : MonoBehaviour
    {
        /// <summary>Chave geral da frente (false = nada é montado; o trânsito fica exatamente como antes).</summary>
        public static bool Ligado = true;
        public static bool PintarComPaleta = true;          // VEI-14
        public static bool CarroceriaViva = true;           // VEI-05/08 (pivô visual da carroceria)

        static VeiculosGTA4 inst;
        float prox;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (!Ligado || inst != null) return;
            var go = new GameObject("VeiculosGTA4"); DontDestroyOnLoad(go);
            inst = go.AddComponent<VeiculosGTA4>();
        }

        void Update()
        {
            if (!Ligado || Time.time < prox) return;
            prox = Time.time + 1f;
            foreach (var m in FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None))
                if (m.GetComponent<VeiculoGTA>() == null) m.gameObject.AddComponent<VeiculoGTA>();
            var s = PipaVerse.Semaforos.Instancia;
            if (s != null && s.GetComponent<LuzesSemaforo>() == null) s.gameObject.AddComponent<LuzesSemaforo>();
        }
    }

    /// <summary>Junta os componentes da frente num carro (do trânsito ou dirigível). Pode ser posto à mão no prefab.</summary>
    [DisallowMultipleComponent]
    public class VeiculoGTA : MonoBehaviour
    {
        public string modelo;
        public FichaVeiculo ficha;
        [Tooltip("VEI-13: sujeira 0..1 (sorteada pela tabela de geração se < 0)")] public float sujeira = -1f;

        void Start()
        {
            if (string.IsNullOrEmpty(modelo)) modelo = TabelaHandling.ModeloDoNome(name);
            if (ficha == null) ficha = TabelaHandling.Ficha(modelo);
            var rnd = new System.Random(GetInstanceID());
            bool fisico = GetComponent<CarroDirigivel>() != null;

            Garantir<LatariaVeiculo>();                                                            // VEI-10
            var d = Garantir<DanoVeiculo>(); d.ficha = ficha;                                      // VEI-11
            if (!fisico) { var din = Garantir<DinamicaTrafego>(); din.ficha = ficha; din.criarPivo = VeiculosGTA4.CarroceriaViva; }   // VEI-02/04/05/07/08
            Garantir<LuzesVeiculo>();                                                              // VEI-24 / MUN-10
            Garantir<AtropelamentoTrafego>();                                                      // VEI-20
            Garantir<PontosEmbarque>();                                                            // VEI-23
            Garantir<PontosCamera>();                                                              // VEI-22

            if (sujeira < 0f)
            {
                LinhaGeracao linha = null;
                foreach (var l in GeracaoTrafego.Tabela) if (string.Equals(l.modelo, modelo, System.StringComparison.OrdinalIgnoreCase)) { linha = l; break; }
                sujeira = GeracaoTrafego.Sujeira(linha, rnd);
            }
            if (VeiculosGTA4.PintarComPaleta) PaletaVeiculo.Aplicar(gameObject, modelo, rnd, sujeira);   // VEI-14
        }

        T Garantir<T>() where T : Component { var c = GetComponent<T>(); return c != null ? c : gameObject.AddComponent<T>(); }
    }
}
