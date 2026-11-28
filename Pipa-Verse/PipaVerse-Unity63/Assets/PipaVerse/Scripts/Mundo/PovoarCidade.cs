using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Cidade mais viva (05/10/2026, pedido do Eduardo): mais moradores, cães e carros
    /// estacionados pelos 6 bairros da Reelo City.
    ///
    /// Roda logo depois do carregamento da cena (Awake feito, Start ainda não):
    ///  • carrega o NavMesh dos bairros novos (Resources/NavMeshBairros, gerado por
    ///    Editor/NavMeshBairros) — o da cena só cobre a Vila;
    ///  • cria moradores extras como cópias dos pedestres da cena (MoradorInfo), com rota
    ///    ao longo da calçada. Como o Jogo.Start ainda não rodou, eles entram no laço
    ///    normal dos moradores (Morador, AndarGenies, avatar Genies "Morador da cidade NN");
    ///  • estaciona carros (cópias de ModelosCenario/carro_*) junto ao meio-fio, alinhados à rua;
    ///  • solta mais cães (CaoDeRua) nas calçadas de cada bairro.
    /// A rua e a calçada são achadas sondando o chão (nome do colisor), sem planta à parte.
    /// </summary>
    public static class PovoarCidade
    {
        // 05/11/2026 (agente H, RAM do menu depois do reinício): medido na build de 05/11 (memoria_menu_2), o menu leve depois de
        // voltar da cidade ainda tinha 871 MB alocados pela Unity (o 1º menu: 135) — 415 texturas (206 MB) e 1186 malhas (153 MB),
        // quase todas de pipas, carros e materiais guardados em dicionários estáticos (o UnloadUnusedAssets não solta o que um
        // estático segura). Ao sair da cidade este cache é zerado; na próxima carga ele se refaz sozinho (carga preguiçosa).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => CargaCidade.AoSair("PovoarCidade.carros", () => modelosCarro = null);   // prefabs de Resources/Povoamento/Carros

        public static bool Ativo = true;

        struct Bairro { public string nome; public Vector3 centro; public Vector2 meia; public int moradores, carros, caes, novos; }

        static readonly Bairro[] Bairros =
        {
            new Bairro { nome = "Vila",     centro = new Vector3(0f, 0f, -50f),  meia = new Vector2(150f, 180f), moradores = 6, carros = 10, caes = 0, novos = 4 },
            new Bairro { nome = "LajeNova", centro = new Vector3(-10f, 0f, 323f), meia = new Vector2(165f, 125f), moradores = 6, carros = 10, caes = 4, novos = 5 },
            new Bairro { nome = "Arena",    centro = new Vector3(371f, 0f, 49f),  meia = new Vector2(168f, 150f), moradores = 6, carros = 14, caes = 4, novos = 7 },
            new Bairro { nome = "Centro",   centro = new Vector3(371f, 0f, 371.5f), meia = new Vector2(160f, 157f), moradores = 6, carros = 18, caes = 4, novos = 32 },   // 10/11: 12 → 32 (o mais cheio)
            new Bairro { nome = "Parque",   centro = new Vector3(778f, 0f, 354f), meia = new Vector2(190f, 142f), moradores = 6, carros = 12, caes = 4, novos = 6 },
            new Bairro { nome = "Praca",    centro = new Vector3(771f, 0f, 40f), meia = new Vector2(184f, 124f), moradores = 6, carros = 12, caes = 4, novos = 6 },
        };

        // modelos que servem de "motor" das animações dos extras (pedestres com andar)
        static readonly string[] BasesAdultoM = { "Pedestre apressado", "Malandro da praça" };
        static readonly string[] BasesAdultoF = { "Moradora alegre", "Passeante da praça" };
        static readonly string[] BasesCrianca = { "Adolescente do campinho", "Jovem descolado" };

        enum Piso { Nada, Rua, Calcada }

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() => CargaCidade.Sempre("PovoarCidade", Povoar);

        static void Povoar()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity") return;
            var t0 = Time.realtimeSinceStartup;
            RaiosEmLote = !FilaCarga.EntradaComoAntes;   // 06/11/2026 (agente JJ): A/B -entrada-antes = um a um, como antes
            Random.InitState(9173);
            // 04/11/2026: os modelos de morador são os da carga ATUAL — o dicionário da carga anterior só tinha objetos destruídos
            // (na recarga saía "[Povoar] 0 moradores")
            bases = null;
            pisoPorColisor.Clear();
            CarregarNavMesh();
            float tNav = Time.realtimeSinceStartup;
            var raiz = new GameObject("PovoamentoCidade").transform;
            int nm = 0, nc = 0, nd = 0, extra = 0;
            float sCarros = 0f, sMoradores = 0f;
            var carrosPostos = new List<Vector3>();
            foreach (var b in Bairros)
            {
                float ta = Time.realtimeSinceStartup;
                nc += Carros(b, raiz, carrosPostos);
                float tb = Time.realtimeSinceStartup; sCarros += tb - ta;
                nm += Moradores(b, ref extra, b.moradores);
                sMoradores += Time.realtimeSinceStartup - tb;
            }
            // 09/10/2026: +40 moradores numa 2ª rodada (os 36 de antes ficam idênticos: mesmo sorteio, mesmo lugar, mesma ficha)
            float tm = Time.realtimeSinceStartup;
            foreach (var b in Bairros) nm += Moradores(b, ref extra, b.novos);
            // 10/11/2026 (Eduardo: "no centro é o lugar onde mais deveria ter NPCs"; na build as fotos do Centro mostravam 1–3 pessoas
            // por vista — 38 moradores espalhados em ~100 mil m²): 3ª rodada, depois de todos os bairros (os de antes ficam iguais),
            // com +CENTRO_NUCLEO moradores na calçada a até NUCLEO_R m do miolo do Centro (lojas e avenida)
            foreach (var b in Bairros) if (b.nome == "Centro")
            {
                nucleo = new Vector2(b.centro.x, b.centro.z);
                nm += Moradores(b, ref extra, CENTRO_NUCLEO);
                nucleo = null;
            }
            sMoradores += Time.realtimeSinceStartup - tm;
            Debug.Log($"[Povoar] {nm} moradores, {nc} carros em {Time.realtimeSinceStartup - t0:F1}s");
            float tr = Time.realtimeSinceStartup;
            RotasForaDaRua();
            // 05/11/2026 (agente K): tempo de cada parte (o Povoar roda dentro do quadro da ativação da cidade)
            Debug.Log($"[Povoar] partes: navmesh {(tNav - t0) * 1000f:F0} ms, carros {sCarros * 1000f:F0} ms, moradores {sMoradores * 1000f:F0} ms, " +
                      $"rotas {(Time.realtimeSinceStartup - tr) * 1000f:F0} ms; {pisoPorColisor.Count} colisores sondados");
            bases = null;   // não segura os moradores da cena depois de copiar
            SoltarLote();
            raiz.gameObject.AddComponent<CaesDosBairros>().raiz = raiz;
            if (raiz.GetComponentInChildren<CarroEstacionado>(true) != null) raiz.gameObject.AddComponent<EstacionadosPerto>();   // 12/11 (o12c)
            // 06/11/2026 (agente JJ): impressão digital do resultado (carros e moradores: posições, giros, rotas) - antes e depois de
            // mexer no Povoar o número tem que sair igual
            if (Conferir) Debug.Log($"[Povoar] conferência: {Conferencia(raiz)} (raios {(RaiosEmLote ? "em lote" : "um a um")})");
        }

        /// <summary>06/11/2026 (agente JJ): escreve a <see cref="Conferencia"/> no log (uma linha, < 1 ms; false = calado).</summary>
        public static bool Conferir = true;

        /// <summary>Soma das posições/giros dos carros postos e das posições/rotas de todos os moradores (conferência antes x depois).</summary>
        static string Conferencia(Transform raiz)
        {
            double sc = 0; int nc = 0;
            foreach (Transform c in raiz) { var q = c.position; var r = c.rotation; sc += q.x * 1.3 + q.y * 1.7 + q.z * 1.1 + r.x + r.y * 2 + r.z * 3 + r.w * 5; nc++; }
            double sm = 0; int nm = 0, np = 0;
            foreach (var info in Object.FindObjectsByType<MoradorInfo>(FindObjectsSortMode.None))
            {
                var q = info.transform.position; sm += q.x * 1.3 + q.y * 1.7 + q.z * 1.1; nm++;
                if (info.rota != null) foreach (var v in info.rota) { sm += v.x * 0.7 + v.y * 0.3 + v.z * 0.9; np++; }
            }
            return $"{nc} carros S={sc:F4}, {nm} moradores S={sm:F4} ({np} pontos de rota)";
        }

        /// <summary>
        /// Os cães escolhem destino em AnimaisCidade.pontosRua, que o AnimaisCidade só monta
        /// no Start dele (e limpa antes): os dos bairros nascem depois disso, e os pontos de
        /// calçada de cada bairro entram na mesma lista.
        /// </summary>
        class CaesDosBairros : MonoBehaviour
        {
            public Transform raiz;
            System.Collections.IEnumerator Start()
            {
                // 04/11/2026: espera o AnimaisCidade DESTA carga (Prontos); a contagem não serve: na recarga a lista ainda
                // podia ter os pontos da carga anterior
                float t = 0f;
                while (!AnimaisCidade.Prontos && t < 10f) { t += Time.deltaTime; yield return null; }
                int nd = 0;
                foreach (var b in Bairros)
                {
                    if (b.caes <= 0) continue;
                    for (int i = 0; i < 120; i++)
                        if (Sortear(b, Piso.Calcada, out var hit, 4) && NavMesh.SamplePosition(hit.point, out var nh, 1.2f, NavMesh.AllAreas))
                            AnimaisCidade.pontosRua.Add(nh.position);
                    nd += Caes(b, raiz);
                }
                Debug.Log($"[Povoar] {nd} cães nos bairros, {AnimaisCidade.pontosRua.Count} pontos de rua");
                pisoPorColisor.Clear();
            }
        }

        // ------------------------------------------------------------ chão
        // 05/11/2026 (agente K, ativação travada): o Povoar faz dezenas de milhares de sondagens no quadro da ativação da cidade e
        // cada uma lia o nome do colisor (string nova vinda do motor) e o passava para minúsculas — boa parte do tempo e do lixo
        // (GC) do sceneLoaded. O piso só depende do nome do colisor, que não muda: guardado por colisor (mesmo resultado).
        static readonly Dictionary<int, Piso> pisoPorColisor = new Dictionary<int, Piso>();

        static Piso Sondar(Vector3 xz, out RaycastHit hit)
        {
            if (!Physics.Raycast(new Vector3(xz.x, 250f, xz.z), Vector3.down, out hit, 400f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                return Piso.Nada;
            var c = hit.collider;
            int id = c.GetInstanceID();
            if (pisoPorColisor.TryGetValue(id, out var piso)) return piso;
            piso = PisoDoNome(c.name.ToLowerInvariant());
            pisoPorColisor[id] = piso;
            return piso;
        }

        static Piso PisoDoNome(string n)
        {
            if (n.Contains("arvore") || n.Contains("tracejado")) return Piso.Nada;
            if (n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda")) return Piso.Calcada;
            if (n.StartsWith("rua") || n.Contains("asfalt") || n.Contains("avenida") || n.Contains("estrada")) return Piso.Rua;
            return Piso.Nada;
        }

        static Piso Tipo(Vector3 p) => Sondar(p, out _);

        /// <summary>
        /// 08/10/2026 (foto: morador andando no meio da pista): rota de pedestre com algum trecho sobre o asfalto (amostrado a cada
        /// 2 m) vira a volta de quarteirão pela calçada mais perto do começo dela (a mesma dos moradores extras). Sem volta perto,
        /// o morador fica parado no ponto inicial.
        /// </summary>
        static void RotasForaDaRua()
        {
            int trocadas = 0, paradas = 0;
            foreach (var info in Object.FindObjectsByType<MoradorInfo>(FindObjectsSortMode.None))
            {
                if (info.kind != "pedestre" || info.rota == null || info.rota.Count < 2) continue;
                bool naRua = false;
                if (RaiosEmLote) naRua = RotaNaRuaLote(info.rota);
                else
                for (int i = 0; i < info.rota.Count && !naRua; i++)
                {
                    var a = info.rota[i]; var b = info.rota[(i + 1) % info.rota.Count];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 2f));
                    for (int k = 0; k <= n && !naRua; k++) if (Tipo(Vector3.Lerp(a, b, k / (float)n)) == Piso.Rua) naRua = true;
                }
                if (!naRua) continue;
                var volta = VoltaPerto(info.rota[0], 40f);
                if (volta != null) { info.rota = volta; trocadas++; }
                else { info.rota = new List<Vector3> { info.rota[0] }; paradas++; }
            }
            Debug.Log($"[Povoar] rotas que passavam pela pista: {trocadas} trocadas pela calçada, {paradas} paradas");
        }

        /// <summary>Quantos metros dá para andar a partir de p na direção d sem sair do piso.</summary>
        static float Corrida(Vector3 p, Vector3 d, Piso piso, float max, float passo = 1f)
        {
            float s = 0f;
            while (s < max && Tipo(p + d * (s + passo)) == piso) s += passo;
            return s;
        }

        /// <summary>Direção em que o piso é mais comprido (eixo da rua/calçada) e o quanto dá para cada lado.</summary>
        static Vector3 Eixo(Vector3 p, Piso piso, float max, out float frente, out float tras)
        {
            if (RaiosEmLote) return EixoLote(p, piso, max, out frente, out tras);
            Vector3 melhor = Vector3.forward; frente = tras = 0f; float total = -1f;
            for (int k = 0; k < 12; k++)
            {
                float a = k * 15f * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float f = Corrida(p, d, piso, max), t = Corrida(p, -d, piso, max);
                if (f + t > total) { total = f + t; melhor = d; frente = f; tras = t; }
            }
            return melhor;
        }

        // ------------------------------------------------------------ sondagens em lote
        // 06/11/2026 (agente JJ, quadro da ativação de 2,9 s na build 05/11g: PovoarCidade 474 ms, ~70 mil Physics.Raycast um a um).
        // As corridas do Eixo (12 direções x 2 sentidos x até 20-25 m), as das bordas da rua e os pontos de cada rota não dependem
        // uns dos outros: vão todos de uma vez num RaycastCommand (jobs da física, nos núcleos livres) e o resultado é lido na MESMA
        // ordem e com a MESMA regra do Corrida/Tipo (para no 1º ponto que sai do piso). Mesmos pontos, mesmo raio (de y 250 para
        // baixo, 400 m, máscara do cenário, sem gatilhos, sem face de trás - o queriesHitBackfaces do projeto é 0) -> mesmo piso,
        // mesmo resultado. O sorteio (Sortear) continua um a um: em lote ele gastaria outros números do Random.
        /// <summary>false = sondagens um a um, como antes de 06/11/2026 (comparação; o resultado tem que ser o mesmo).</summary>
        public static bool RaiosEmLote = true;
        static NativeArray<RaycastCommand> lCmd;
        static NativeArray<RaycastHit> lHit;
        static readonly List<float> lOffs = new List<float>();
        static readonly Vector3[] lDirs = new Vector3[24];
        static readonly float[] lRes = new float[24];

        static void GarantirLote(int n)
        {
            if (lCmd.IsCreated && lCmd.Length >= n) return;
            SoltarLote();
            int cap = Mathf.Max(n, 1024);
            lCmd = new NativeArray<RaycastCommand>(cap, Allocator.Persistent);
            lHit = new NativeArray<RaycastHit>(cap, Allocator.Persistent);
        }

        static void SoltarLote()
        {
            if (lCmd.IsCreated) lCmd.Dispose();
            if (lHit.IsCreated) lHit.Dispose();
        }

        static Piso PisoDe(RaycastHit hit)
        {
            var c = hit.collider;
            if (c == null) return Piso.Nada;
            int id = c.GetInstanceID();
            if (pisoPorColisor.TryGetValue(id, out var piso)) return piso;
            piso = PisoDoNome(c.name.ToLowerInvariant());
            pisoPorColisor[id] = piso;
            return piso;
        }

        static void Comando(int i, Vector3 xz, QueryParameters qp) => lCmd[i] = new RaycastCommand(new Vector3(xz.x, 250f, xz.z), Vector3.down, qp, 400f);

        static void RodarLote(int n)
        {
            if (n <= 0) return;
            RaycastCommand.ScheduleBatch(lCmd.GetSubArray(0, n), lHit.GetSubArray(0, n), 32, 1).Complete();
        }

        /// <summary>
        /// <see cref="Corrida"/> de <paramref name="nd"/> direções (lDirs) a partir de p num lote só: lRes[i] = metros na direção i.
        /// Os pontos de cada direção são os do laço do Corrida (s soma o passo do mesmo jeito, em float).
        /// </summary>
        static void CorridasLote(Vector3 p, int nd, Piso piso, float max, float passo)
        {
            lOffs.Clear();
            for (float s = 0f; s < max; s += passo) lOffs.Add(s + passo);
            int m = lOffs.Count, n = nd * m;
            GarantirLote(n);
            var qp = new QueryParameters(Tri.MascaraCenario, false, QueryTriggerInteraction.Ignore, false);
            for (int i = 0; i < nd; i++)
            {
                var d = lDirs[i];
                for (int j = 0; j < m; j++) Comando(i * m + j, p + d * lOffs[j], qp);
            }
            RodarLote(n);
            for (int i = 0; i < nd; i++)
            {
                float s = 0f; int j = 0;
                while (s < max && PisoDe(lHit[i * m + j]) == piso) { s += passo; j++; }
                lRes[i] = s;
            }
        }

        static Vector3 EixoLote(Vector3 p, Piso piso, float max, out float frente, out float tras)
        {
            for (int k = 0; k < 12; k++)
            {
                float a = k * 15f * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                lDirs[2 * k] = d; lDirs[2 * k + 1] = -d;
            }
            CorridasLote(p, 24, piso, max, 1f);
            Vector3 melhor = Vector3.forward; frente = tras = 0f; float total = -1f;
            for (int k = 0; k < 12; k++)
            {
                float f = lRes[2 * k], t = lRes[2 * k + 1];
                if (f + t > total) { total = f + t; melhor = lDirs[2 * k]; frente = f; tras = t; }
            }
            return melhor;
        }

        /// <summary>Algum ponto da rota (a cada 2 m, como no RotasForaDaRua) cai no asfalto? Todos os pontos num lote só.</summary>
        static bool RotaNaRuaLote(List<Vector3> rota)
        {
            int n = 0;
            for (int i = 0; i < rota.Count; i++)
            {
                var a = rota[i]; var b = rota[(i + 1) % rota.Count];
                n += Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 2f)) + 1;
            }
            GarantirLote(n);
            var qp = new QueryParameters(Tri.MascaraCenario, false, QueryTriggerInteraction.Ignore, false);
            int c = 0;
            for (int i = 0; i < rota.Count; i++)
            {
                var a = rota[i]; var b = rota[(i + 1) % rota.Count];
                int m = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 2f));
                for (int k = 0; k <= m; k++) Comando(c++, Vector3.Lerp(a, b, k / (float)m), qp);
            }
            RodarLote(c);
            for (int i = 0; i < c; i++) if (PisoDe(lHit[i]) == Piso.Rua) return true;
            return false;
        }

        // ------------------------------------------------------------ pontos de calçada livres (10/11/2026)
        // Eduardo: "desde a build 9 não vejo NPC no Centro". Na build os colisores dos prédios só chegam com a célula de 50 m; na
        // partida o raio de cima para baixo atravessava o prédio que ainda não existia e achava a calçada que fica DEBAIXO dele
        // (no editor, no Centro, 1014 de 2152 pontos de calçada sorteados estão embaixo de outra coisa) — o morador nascia dentro do
        // prédio. Agora os pontos de calçada livres (o raio bate PRIMEIRO na calçada, com a cidade inteira carregada) são medidos
        // no editor (GerarPontosCalcada) e guardados em Resources/povoar_pontos_calcada; o sorteio da calçada usa só eles.
        const string ARQ_PONTOS = "povoar_pontos_calcada";
        [System.Serializable] class ArqPontos { public string[] bairros; public int[] inicio; public float[] xz; }
        static Dictionary<string, List<Vector2>> pontosLivres; static bool pontosLidos;

        static List<Vector2> PontosLivres(Bairro b)
        {
            if (!pontosLidos)
            {
                pontosLidos = true;
                var ta = Resources.Load<TextAsset>(ARQ_PONTOS);
                if (ta != null)
                {
                    var a = JsonUtility.FromJson<ArqPontos>(ta.text);
                    pontosLivres = new Dictionary<string, List<Vector2>>();
                    for (int i = 0; i < a.bairros.Length; i++)
                    {
                        int ini = a.inicio[i], fim = i + 1 < a.inicio.Length ? a.inicio[i + 1] : a.xz.Length / 2;
                        var l = new List<Vector2>(fim - ini);
                        for (int k = ini; k < fim; k++) l.Add(new Vector2(a.xz[2 * k], a.xz[2 * k + 1]));
                        pontosLivres[a.bairros[i]] = l;
                    }
                    Debug.Log("[Povoar] pontos de calçada livres: " + string.Join(", ", pontosLivres.Select(kv => kv.Key + " " + kv.Value.Count)));
                }
                else Debug.Log("[Povoar] sem " + ARQ_PONTOS + ": calçada pelo raio (só certo com os prédios carregados)");
            }
            return pontosLivres != null && pontosLivres.TryGetValue(b.nome, out var lp) && lp.Count > 0 ? lp : null;
        }

        /// <summary>Pontos descartados na última <see cref="GerarPontosCalcada"/> por estarem cercados de parede.</summary>
        public static int cercados;

        /// <summary>
        /// 10/11/2026 noite (build: 4 moradores dentro de "Terreo_lojas_elev.001", a parede escondia — o térreo das lojas não tem teto
        /// de colisão, então o raio de cima achava a calçada lá dentro): ponto com parede em 7 ou mais de 8 direções, a 1 m de altura e
        /// até 12 m, é de dentro de prédio (na calçada entre prédios batem 2–4).
        /// </summary>
        public static bool Cercado(Vector3 p)
        {
            int paredes = 0; var o = p + Vector3.up * 1f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                if (Physics.Raycast(o, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), 12f, ~0, QueryTriggerInteraction.Ignore)) paredes++;
            }
            return paredes >= 7;
        }

        /// <summary>
        /// 10/11/2026: mede, com a cidade INTEIRA carregada (editor), até <paramref name="porBairro"/> pontos de calçada livre por
        /// bairro — o raio de cima bate primeiro na calçada (nada de prédio, toldo ou árvore em cima) — e devolve o JSON de
        /// Resources/povoar_pontos_calcada. Rodar de novo quando o mapa mudar.
        /// </summary>
        public static string GerarPontosCalcada(int porBairro)
        {
            pisoPorColisor.Clear(); cercados = 0;
            var rnd = new System.Random(20261110);
            var nomes = new List<string>(); var inicio = new List<int>(); var xz = new List<float>();
            foreach (var b in Bairros)
            {
                nomes.Add(b.nome); inicio.Add(xz.Count / 2);
                int achados = 0;
                for (int t = 0; t < porBairro * 40 && achados < porBairro; t++)
                {
                    var q = b.centro + new Vector3(((float)rnd.NextDouble() * 2f - 1f) * b.meia.x, 0f, ((float)rnd.NextDouble() * 2f - 1f) * b.meia.y);
                    if (Sondar(q, out var h) != Piso.Calcada) continue;
                    if (!NavMesh.SamplePosition(h.point, out _, 1.2f, NavMesh.AllAreas)) continue;
                    if (Cercado(h.point)) { cercados++; continue; }
                    xz.Add(q.x); xz.Add(q.z); achados++;
                }
            }
            pisoPorColisor.Clear();
            return JsonUtility.ToJson(new ArqPontos { bairros = nomes.ToArray(), inicio = inicio.ToArray(), xz = xz.ToArray() });
        }

        /// <summary>10/11/2026: moradores a mais no miolo do Centro (3ª rodada do Povoar).</summary>
        public const int CENTRO_NUCLEO = 40;
        /// <summary>Raio (m) do miolo do Centro onde esses moradores nascem.</summary>
        const float NUCLEO_R = 95f;
        static Vector2? nucleo;

        static bool Sortear(Bairro b, Piso piso, out RaycastHit hit, int tentativas = 60)
        {
            var livres = piso == Piso.Calcada ? PontosLivres(b) : null;
            if (livres != null && nucleo.HasValue)
            {
                var c = nucleo.Value; var perto = livres.FindAll(v => (v - c).sqrMagnitude < NUCLEO_R * NUCLEO_R);
                if (perto.Count > 0) livres = perto;
            }
            if (livres != null)
            {
                for (int i = 0; i < tentativas; i++)
                {
                    var p = livres[Random.Range(0, livres.Count)];
                    if (Sondar(new Vector3(p.x, 0f, p.y), out hit) == piso) return true;
                }
                hit = default;
                return false;
            }
            for (int i = 0; i < tentativas; i++)
            {
                var q = b.centro + new Vector3(Random.Range(-b.meia.x, b.meia.x), 0f, Random.Range(-b.meia.y, b.meia.y));
                if (Sondar(q, out hit) == piso) return true;
            }
            hit = default;
            return false;
        }

        // ------------------------------------------------------------ navmesh
        // 04/11/2026: o NavMesh posto por código NÃO sai com a cena — a cada recarga entrava mais uma cópia (GTA4/Calçada medido:
        // 103704 → 151547 triângulos). Agora guarda as instâncias, tira ao descarregar a cidade e antes de pôr de novo.
        static readonly List<NavMeshDataInstance> navBairros = new List<NavMeshDataInstance>();
        static int navCarga;

        static void CarregarNavMesh()
        {
            TirarNavMesh();
            var nomes = new HashSet<string>();
            foreach (var d in Resources.LoadAll<NavMeshData>("NavMeshBairros"))
            { navBairros.Add(NavMesh.AddNavMeshData(d)); nomes.Add(d.name); }
            // 11/11/2026 (item 8): a Vila e a Praça do Vento passaram a ser assadas com as áreas de pista/faixa (Editor/NavMeshBairros);
            // o NavMesh da cena por cima delas (sem áreas) faria o pedestre de lá atravessar em qualquer lugar
            foreach (var s in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None))
                // 23/11/2026 (P09): o CreateAsset dá ao NavMeshData o nome do arquivo ("Vila"), nunca "NavMesh_Vila" — a da cena nunca saía (2 NavMesh sobrepostos)
                if ((s.name == "Navegacao" && (nomes.Contains("Vila") || nomes.Contains("NavMesh_Vila"))) || (s.name == "Navegacao_PracaVento" && (nomes.Contains("PracaVento") || nomes.Contains("NavMesh_PracaVento"))))
                    s.RemoveData();
            navCarga = SceneManager.GetActiveScene().handle;
            SceneManager.sceneUnloaded -= AoDescarregar; SceneManager.sceneUnloaded += AoDescarregar;
        }

        static void AoDescarregar(Scene s) { if (s.handle == navCarga) TirarNavMesh(); }

        static void TirarNavMesh()
        {
            foreach (var i in navBairros) if (i.valid) NavMesh.RemoveNavMeshData(i);
            navBairros.Clear();
        }

        // ------------------------------------------------------------ carros
        struct ModeloCarro { public GameObject prefab; public string nome; public float comprimento, largura; public bool grande; public Quaternion paraZ; }
        static ModeloCarro[] modelosCarro;

        /// <summary>
        /// 12/11/2026 (o12c): true = os estacionados nascem só como lugar (<see cref="CarroEstacionado"/>) e o modelo é carregado sob
        /// demanda perto do jogador (<see cref="EstacionadosPerto"/>); as medidas vêm de Resources/Povoamento/carros_medidas.json e o
        /// sorteio/posição saem iguais (mesma conferência). false = como antes (os 13 modelos carregados e instanciados na partida).
        /// </summary>
        public static bool CarrosSobDemanda = true;

        /// <summary>
        /// Prefabs normalizados dos modelos originais (Editor/PrefabsCarros). Não copia os
        /// carros da cena: lá a malha está combinada pelo static batching e a cópia se desmonta.
        /// </summary>
        static void CarregarCarros()
        {
            var l = new List<ModeloCarro>();
            // 12/11/2026 (o12c): só as medidas (nenhum modelo carregado aqui), na ordem do LoadAll de antes
            var med = CarrosSobDemanda ? MedidasCarros.Todos : null;
            if (med != null && med.Count > 0)
            {
                IEnumerable<MedidasCarros.Modelo> sel = med;
                if (PipaVerse.Demo.MenuInicial.MaquinaFraca)
                    sel = new[] { "fusca", "chevette", "kia", "hatch95", "onibus" }.Select(MedidasCarros.De).Where(x => x != null);
                foreach (var md in sel)
                    l.Add(new ModeloCarro
                    {
                        nome = md.nome,
                        comprimento = md.comprimento,
                        largura = md.largura,
                        grande = md.nome.Contains("onibus") || md.nome.Contains("caminhao"),
                        paraZ = md.aoLongoDeX ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.identity,
                    });
                modelosCarro = l.ToArray();
                return;
            }
            // 06/11/2026 (agente QQ; TT mediu 706 MB sempre vivos com os 13 modelos): na máquina fraca só 5 modelos, carregados pelo
            // nome (o LoadAll trazia os 13 para a memória de uma vez)
            GameObject[] lista;
            if (PipaVerse.Demo.MenuInicial.MaquinaFraca)
            {
                var nomes = new[] { "fusca", "chevette", "kia", "hatch95", "onibus" };
                var ls = new List<GameObject>(); foreach (var n in nomes) { var g = Resources.Load<GameObject>("Povoamento/Carros/" + n); if (g != null) ls.Add(g); }
                lista = ls.ToArray();
            }
            else lista = Resources.LoadAll<GameObject>("Povoamento/Carros");
            foreach (var pf in lista)
            {
                var tmp = Object.Instantiate(pf);
                var b = new Bounds(tmp.transform.position, Vector3.zero); bool primeiro = true;
                foreach (var r in tmp.GetComponentsInChildren<Renderer>()) { if (primeiro) { b = r.bounds; primeiro = false; } else b.Encapsulate(r.bounds); }
                Object.Destroy(tmp);
                bool aoLongoDeX = b.size.x > b.size.z;
                l.Add(new ModeloCarro
                {
                    prefab = pf,
                    nome = pf.name,
                    comprimento = Mathf.Max(b.size.x, b.size.z),
                    largura = Mathf.Min(b.size.x, b.size.z),
                    grande = pf.name.Contains("onibus") || pf.name.Contains("caminhao"),
                    paraZ = aoLongoDeX ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.identity,
                });
            }
            modelosCarro = l.ToArray();
        }

        /// <summary>As quatro rodas no asfalto e na mesma altura (sem calçada, grama ou degrau).</summary>
        static bool RodasNoAsfalto(Vector3 centro, Vector3 frente, Vector3 lado, float meioCompr, float meiaLarg, out float alturaChao)
        {
            alturaChao = 0f;
            float min = float.MaxValue, max = float.MinValue;
            foreach (var sf in new[] { 1f, -1f })
                foreach (var sl in new[] { 1f, -1f })
                {
                    var q = centro + frente * (meioCompr * 0.85f * sf) + lado * (meiaLarg * 0.9f * sl);
                    if (Sondar(q, out var h) != Piso.Rua) return false;
                    min = Mathf.Min(min, h.point.y); max = Mathf.Max(max, h.point.y);
                }
            if (Sondar(centro, out var hc) != Piso.Rua) return false;
            min = Mathf.Min(min, hc.point.y); max = Mathf.Max(max, hc.point.y);
            alturaChao = hc.point.y;
            return max - min < 0.12f;
        }

        static int Carros(Bairro b, Transform raiz, List<Vector3> postos)
        {
            if (modelosCarro == null) CarregarCarros();
            if (modelosCarro.Length == 0) return 0;
            int n = 0;
            for (int tent = 0; tent < b.carros * 15 && n < b.carros; tent++)
            {
                if (!Sortear(b, Piso.Rua, out var hit, 8)) continue;
                var p = hit.point;
                var d = Eixo(p, Piso.Rua, 20f, out var fr, out var tr);
                if (fr + tr < 14f) continue;                         // cruzamento ou pedaço curto
                var lado = Vector3.Cross(Vector3.up, d) * (Random.value < 0.5f ? 1f : -1f);
                float borda, outra;
                if (RaiosEmLote) { lDirs[0] = lado; lDirs[1] = -lado; CorridasLote(p, 2, Piso.Rua, 14f, 0.25f); borda = lRes[0]; outra = lRes[1]; }
                else { borda = Corrida(p, lado, Piso.Rua, 14f, 0.25f); outra = Corrida(p, -lado, Piso.Rua, 14f, 0.25f); }
                if (borda + outra < 6.5f) continue;                  // rua estreita: não estaciona
                // ônibus e caminhão bem menos
                ModeloCarro m;
                var pequenos = System.Array.FindAll(modelosCarro, x => !x.grande);
                var grandes = System.Array.FindAll(modelosCarro, x => x.grande);
                m = grandes.Length > 0 && Random.value < 0.1f ? grandes[Random.Range(0, grandes.Length)] : pequenos[Random.Range(0, pequenos.Length)];
                var pos = p + lado * (borda - 0.35f - m.largura / 2f); // a 35 cm do meio-fio
                pos.y = p.y;
                if (!RodasNoAsfalto(pos, d, lado, m.comprimento / 2f, m.largura / 2f, out var yChao)) continue;
                bool perto = false;
                float folga = m.comprimento + 2.5f;
                foreach (var q in postos) if ((q - pos).sqrMagnitude < folga * folga) { perto = true; break; }
                if (perto) continue;
                var rot = Quaternion.LookRotation(d * (Random.value < 0.5f ? 1f : -1f));
                pos.y = yChao;
                if (Physics.CheckBox(pos + Vector3.up * 1.0f, new Vector3(m.largura / 2f, 0.6f, m.comprimento / 2f), rot, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                GameObject c;
                if (m.prefab != null) c = Object.Instantiate(m.prefab, raiz);
                else
                {
                    // 12/11/2026 (o12c): só o lugar; o modelo vem do EstacionadosPerto quando o jogador chega perto
                    c = new GameObject(); c.transform.SetParent(raiz, false);
                    var ce = c.AddComponent<CarroEstacionado>(); ce.modelo = m.nome;
                    EstacionadosPerto.Registrar(ce);
                }
                c.name = "carro_" + b.nome + "_" + n;
                c.transform.SetPositionAndRotation(pos, rot * m.paraZ);
                postos.Add(pos);
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------ moradores
        static Dictionary<string, MoradorInfo> bases;

        static MoradorInfo Base(string nome)
        {
            if (bases == null)
            {
                bases = new Dictionary<string, MoradorInfo>();
                foreach (var m in Object.FindObjectsByType<MoradorInfo>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (!bases.ContainsKey(m.name)) bases[m.name] = m;
            }
            return bases.TryGetValue(nome, out var x) ? x : null;
        }

        // voltas de quarteirão pela calçada (tools/malha/rotas_pedestres.py): quem anda dá a volta no quarteirão em vez de ir e
        // voltar entre 2 pontos (07/10/2026, Eduardo: "coisas coerentes com a cena, não vagar aleatoriamente")
        [System.Serializable] class RotaJ { public float[][] p; public float L; }
        static List<Vector2[]> voltas;
        static List<Vector3> VoltaPerto(Vector3 p, float max)
        {
            if (voltas == null)
            {
                voltas = new List<Vector2[]>();
                var ta = Resources.Load<TextAsset>("Pedestres/rotas_calcada");
                if (ta != null)
                    foreach (var r in Newtonsoft.Json.JsonConvert.DeserializeObject<RotaJ[]>(ta.text))
                        voltas.Add(r.p.Select(q => new Vector2(q[0], q[1])).ToArray());
            }
            Vector2[] melhor = null; int im = 0; float dm = max * max; var q2 = new Vector2(p.x, p.z);
            foreach (var v in voltas) for (int i = 0; i < v.Length; i++) { float d = (v[i] - q2).sqrMagnitude; if (d < dm) { dm = d; melhor = v; im = i; } }
            if (melhor == null) return null;
            bool volta = Random.value < 0.5f; var rota = new List<Vector3>(melhor.Length);
            for (int k = 0; k < melhor.Length; k++) { int i = volta ? (im - k + melhor.Length * 2) % melhor.Length : (im + k) % melhor.Length; rota.Add(new Vector3(melhor[i].x, p.y, melhor[i].y)); }
            return rota;
        }

        static int Moradores(Bairro b, ref int extra, int quantos)
        {
            int n = 0;
#if GENIES_SDK
            var specs = Avatares.NpcsGenies.Extras;
#endif
            // 12/10: o corte para 30 em placa fraca esvaziava Centro/Parque/Praça (os extras acabavam nos primeiros bairros): desfeito;
            // agora os Genies dos moradores montam por proximidade (NpcsGenies.RAIO), então todos podem existir
            int limite = Mundo.OrcamentoVideo.MoradoresExtras(Avatares.NpcsGenies.QtdExtras);   // 06/11 (RR): perfil mínimo, 30
            for (int k = 0; k < quantos && extra < limite; k++)
            {
                if (!Sortear(b, Piso.Calcada, out var hit)) continue;
                var p = hit.point;
                var d = Eixo(p, Piso.Calcada, 25f, out var fr, out var tr);
                string nome = Avatares.NpcsGenies.NomeExtra(extra);
                bool crianca = false, mulher = false;
#if GENIES_SDK
                var sp = specs[extra];
                crianca = sp.altura < 1.5f; mulher = sp.genero.ToString() == "Female";
#endif
                var lista = crianca ? BasesCrianca : mulher ? BasesAdultoF : BasesAdultoM;
                MoradorInfo modelo = null;
                foreach (var nb in lista) { modelo = Base(nb); if (modelo != null) break; }
                if (modelo == null) modelo = Base("Pedestre apressado");
                if (modelo == null) break;
                extra++;
                var go = Object.Instantiate(modelo.gameObject, modelo.transform.parent);
                go.name = nome;
                go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d));
                var info = go.GetComponent<MoradorInfo>();
                info.props = new List<string>();
                info.rota = new List<Vector3>();
                var volta = Random.value < 0.75f ? VoltaPerto(p, 8f) : null;
                bool anda = volta != null || (fr + tr >= 10f && Random.value < 0.6f);
                if (volta != null)
                {
                    info.kind = "pedestre";
                    info.andar = "andar";
                    info.espera = "espera";
                    info.velocidade = Random.Range(0.95f, 1.4f) * (crianca ? 1.1f : 1f);    // passo de quem passeia (≈ 1,2 m/s)
                    if (Physics.Raycast(volta[0] + Vector3.up * 30f, Vector3.down, out var hv, 60f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) volta[0] = hv.point;
                    go.transform.SetPositionAndRotation(volta[0], Quaternion.LookRotation(new Vector3(volta[1].x - volta[0].x, 0f, volta[1].z - volta[0].z)));
                    info.rota = volta;
                }
                else if (anda)
                {
                    info.kind = "pedestre";
                    info.andar = "andar";
                    info.espera = "espera";
                    info.velocidade = Random.Range(0.85f, 1.35f) * (crianca ? 1.1f : 1f);
                    float a = Mathf.Min(fr, Random.Range(6f, 22f)), t = Mathf.Min(tr, Random.Range(6f, 22f));
                    info.rota.Add(p + d * a);
                    info.rota.Add(p - d * t);
                }
                else
                {
                    info.kind = "parado";
                    info.espera = "espera"; // as cópias só têm os clipes assados do modelo de origem
                }
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------ cães
        static readonly AnimaisCidade.Raca[] Racas =
        {
            new AnimaisCidade.Raca { nome = "cur",            escMin = 1.00f, escMax = 1.20f, vAndar = 0.11f, vTrote = 0.37f,  vCorrer = 0.38f },
            new AnimaisCidade.Raca { nome = "germanshepherd", escMin = 0.92f, escMax = 1.05f, vAndar = 0.37f, vTrote = 0.735f, vCorrer = 0.96f },
            new AnimaisCidade.Raca { nome = "pug",            escMin = 0.92f, escMax = 1.05f, vAndar = 0.16f, vTrote = 0.46f,  vCorrer = 0.77f },
            new AnimaisCidade.Raca { nome = "chihuahua",      escMin = 0.95f, escMax = 1.10f, vAndar = 0.13f, vTrote = 0.34f,  vCorrer = 0.38f },
            new AnimaisCidade.Raca { nome = "corgi",          escMin = 0.95f, escMax = 1.05f, vAndar = 0.17f, vTrote = 0.49f,  vCorrer = 0.84f },
        };

        static int Caes(Bairro b, Transform raiz)
        {
            int n = 0;
            for (int k = 0; k < b.caes; k++)
            {
                if (!Sortear(b, Piso.Calcada, out var hit)) continue;
                if (!NavMesh.SamplePosition(hit.point, out var nh, 1.2f, NavMesh.AllAreas)) continue;
                var r = Racas[Random.Range(0, Racas.Length)];
                var pf = Resources.Load<GameObject>("Animais/Caes/" + r.nome);
                if (pf == null) continue;
                var go = new GameObject($"Cao_{b.nome}_{r.nome}_{k}");
                go.transform.SetParent(raiz);
                go.transform.SetPositionAndRotation(nh.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                var visual = Object.Instantiate(pf, go.transform);
                visual.name = "visual";
                float esc = Random.Range(r.escMin, r.escMax);
                go.transform.localScale = Vector3.one * esc;
                var cao = go.AddComponent<CaoDeRua>();
                cao.Configurar(r, esc, visual.GetComponent<Animator>());
                AnimaisCidade.caes.Add(cao);
                n++;
            }
            return n;
        }
    }
}
