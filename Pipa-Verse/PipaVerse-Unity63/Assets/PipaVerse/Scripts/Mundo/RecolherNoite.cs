using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// 12/11/2026 (t15, Eduardo no vídeo "NPCs a noite", Campão da Praça do Vento cheio de molecada empinando e famílias de
    /// piquenique de noite: "essa galera tem que pegar e ir pra casa, ficar um ou dois só e esvaziar aqui… algum animal só andando
    /// por ali"). Quem anda já ia para casa (AgendaNpc + ReguladorPedestres/PopCiclo); ficavam a molecada da Missao (empinadores) e
    /// os moradores PARADOS (piquenique, chafariz, amarelinha, ponto…), que não têm agenda.
    ///
    /// Pela hora do jogo (<see cref="CicloDiaNoite.Hora"/>, faixas em <see cref="AjustesNoitePopulacao"/>):
    ///  • cada área (lugar de empinar da Missao — Praça do Vento, Pracinha da Vila, Arena, Laje Nova — ou um quadrado de cidade)
    ///    fica com no máximo 1–2 pessoas paradas/empinando à noite; quem sai é sempre o mesmo (sorteio fixo por pessoa) e sai no seu
    ///    tempo;
    ///  • a molecada recolhe a pipa e vai andando até uma porta de casa (Missao.RecolherEmpinadores chama <see cref="VaiParaCasa"/>);
    ///  • o morador parado levanta (se está sentado), anda pelo NavMesh até uma porta de casa e entra; se sai da vista antes, some ali
    ///    mesmo. Ninguém some na frente do jogador (só na porta ou fora da vista, a mais de <c>distanciaSumir</c> m);
    ///  • de manhã voltam aos poucos, cada um no seu lugar, aparecendo só fora da vista; cadeira e toalha somem/voltam com a família;
    ///  • nos lugares que esvaziaram andam alguns cães (<c>animaisPorLugar</c>), que nascem e somem fora da vista.
    /// Em cena, Prólogo, diálogo ou fora do jogo tudo fica congelado (rodada 2: missão da campanha NÃO congela — ver Bloqueado).
    /// </summary>
    public class RecolherNoite : MonoBehaviour
    {
        public static RecolherNoite Instancia { get; private set; }
        /// <summary>Para teste: quantos estão fora agora (empinadores / parados) e cães da noite nos lugares.</summary>
        public static int EmpinadoresFora, ParadosFora, CaesNosLugares;
        public static float Fracao;
        /// <summary>Desliga tudo (teste antes/depois): ninguém sai, quem saiu volta fora da vista, sem cães a mais.</summary>
        public static bool Ativo = true;

        static AjustesNoitePopulacao A => AjustesNoitePopulacao.Atual;
        public static float VelocidadeAndar => A.velocidadeAndar;

        // 1 vez em cada carga da ReeloCity (como o NoiteCidade)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("RecolherNoite.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity" || FindFirstObjectByType<RecolherNoite>() != null) return;
            new GameObject("RecolherNoite").AddComponent<RecolherNoite>();
        }

        enum Estado { Ficando, Esperando, Levantando, Andando, Sumido }

        class Pessoa
        {
            public GameObject go; public Morador m;   // m == null: empinador da Missao
            public Vector3 casa; public float yawCasa; public int grupo = -1;
            public float sorteio; public int area; public bool deveIr;
            public Estado estado; public float t, tSair, dur; public Vector3[] caminho; public int trecho; public Vector3 pos; public float yaw;
            public Vector3 emPe; public float tMist = -1f;   // 04/12/2026 (ep. 6): fim do levantar com mistura (pos → emPe pelo peso do mixer)
            public readonly List<Renderer> objetos = new List<Renderer>();   // cadeira (escondida junto)
            public string anda; public float ritmo;   // 01/12/2026 (bug 7): clipe de andar e ritmo da ida para casa (pedidos de novo a cada quadro)
        }

        readonly Dictionary<GameObject, Pessoa> empinadores = new Dictionary<GameObject, Pessoa>();
        readonly List<Pessoa> parados = new List<Pessoa>();
        readonly List<(Renderer r, Vector3 p)> toalhas = new List<(Renderer, Vector3)>();
        readonly Dictionary<int, List<Pessoa>> porArea = new Dictionary<int, List<Pessoa>>();
        readonly Dictionary<int, Vector3> centroArea = new Dictionary<int, Vector3>();
        readonly Dictionary<int, List<GameObject>> caesArea = new Dictionary<int, List<GameObject>>();
        readonly System.Random rnd = new System.Random(1511);
        float proximoOrcamento, proximaBusca;
        const float STAND = 0.42f;   // recuo do corpo à frente da cadeira ao levantar (Morador.STAND)

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        // 12/11/2026 rodada 2 (t15, Fase B: fração 0,00 das 23h às 5h): era o Bloqueado da chuva (saiu em 26/11, T14), que inclui
        // MotorHistoria.EmMissao (apagado em 12/12/2026 com o Modo História) — e a campanha ficava "em missão" quase o tempo todo (save do Eduardo: cap01/1.2 "Caiu!", passo
        // "mandado", andando livre pela cidade; a missão seguinte começa direto), então à noite ninguém saía. Agora só congela em cena,
        // Prólogo, diálogo e fora do jogo: Jogo.MundoLivreParaCaes, a mesma regra dos cães de rua ("vale também durante missão").
        static global::PipaVerse.Jogo jogoAtual; static float proximaBuscaJogo;
        static bool Bloqueado
        {
            get
            {
                if (Jogo.EmCena) return true;
                if (jogoAtual == null && Time.unscaledTime >= proximaBuscaJogo) { proximaBuscaJogo = Time.unscaledTime + 2f; jogoAtual = FindFirstObjectByType<global::PipaVerse.Jogo>(); }
                return jogoAtual == null || !jogoAtual.MundoLivreParaCaes;
            }
        }
        /// <summary>Para teste: congelado agora (cena, Prólogo, diálogo, fora do jogo)? Ninguém sai nem volta enquanto true.</summary>
        public static bool Congelado => Bloqueado;
        static bool Escondido(Vector3 p) => GTA4.VistaCamera.Escondido(p, A.distanciaSumir);

        // ------------------------------------------------------------ empinadores (Missao)

        /// <summary>Número estável 0–1 por objeto (quem sai primeiro, quanto espera…) — sem Random, sem piscar.
        /// (Era ChuvaPopulacao.Sorteio; 26/11/2026, T14: a chuva saiu e a conta veio para cá, igual.)</summary>
        public static float Sorteio(int id, int sal)
        {
            unchecked
            {
                uint h = (uint)id * 2654435761u ^ (uint)sal * 2246822519u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>Missao.RecolherEmpinadores, a cada passo: esta criança deve recolher a pipa e ir para casa agora?</summary>
        public static bool VaiParaCasa(GameObject go, Vector3 posto, int grupo)
        {
            var i = Instancia; if (i == null || go == null) return false;
            if (!i.empinadores.TryGetValue(go, out var p))
            {
                p = new Pessoa { go = go, casa = posto, grupo = grupo, sorteio = Sorteio(go.GetInstanceID(), 1511) };
                i.empinadores[go] = p; i.proximoOrcamento = 0f;
            }
            return p.deveIr;   // rodada 2: congelado = o Orcamento não muda deveIr (quem saiu não volta no meio da cena)
        }

        /// <summary>Porta de casa (LugaresCidade) para onde ir andando, perto de <paramref name="de"/>.</summary>
        public static bool Porta(Vector3 de, out Vector3 porta)
        {
            porta = default;
            var lc = LugaresCidade.Instancia; if (lc == null || !lc.Pronto || Instancia == null) return false;
            var l = lc.Escolher(LugaresCidade.Tipo.Porta, de, A.raioCasa, Instancia.rnd);
            if (l == null) return false;
            porta = l.chegada; return true;
        }

        // ------------------------------------------------------------ laço

        void Update()
        {
            float agora = Time.time;
            if (agora >= proximaBusca) { proximaBusca = agora + 10f; Buscar(); }
            if (agora >= proximoOrcamento) { proximoOrcamento = agora + 1f; Orcamento(); Caes(); }
            float dt = Time.deltaTime;
            int fora = 0;
            foreach (var p in parados) { if (p.go == null || p.m == null) continue; Passo(p, dt); if (p.estado != Estado.Ficando) fora++; }
            ParadosFora = fora;
            int ef = 0; foreach (var e in empinadores.Values) if (e.go != null && !e.go.activeSelf) ef++;
            EmpinadoresFora = ef;
            // toalha: some quando a família toda sumiu e ela está fora da vista; volta quando alguém voltou
            foreach (var (r, tp) in toalhas)
            {
                if (r == null) continue;
                bool alguem = false;
                foreach (var p in parados) if (p.estado != Estado.Sumido && (p.casa - tp).sqrMagnitude < 16f) { alguem = true; break; }
                if (r.enabled != alguem && Escondido(tp)) r.enabled = alguem;
            }
        }

        /// <summary>Moradores parados da cena (sem rota própria: o gari da praça e quem varre ficam de fora) e as toalhas.</summary>
        void Buscar()
        {
            var ja = new HashSet<Morador>(); foreach (var p in parados) if (p.m != null) ja.Add(p.m);
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                if (ja.Contains(m) || m.info == null || !m.Parado || m.rotaPropria || m.GetComponent<Jogador>() != null) continue;
                if (m.GetComponent<Varredor>() != null || m.GetComponent<VarredorPraca>() != null) continue;
                bool fica = false; foreach (var n in A.nomesQueFicam) if (!string.IsNullOrEmpty(n) && m.name.Contains(n)) fica = true;
                if (fica) continue;
                var p = new Pessoa { go = m.gameObject, m = m, casa = m.BasePos, yawCasa = m.Guinada, sorteio = Sorteio(m.GetInstanceID(), 1511) };
                foreach (var o in m.props) if (o != null && o.prop == "banquinho" && o.pivot != null) p.objetos.AddRange(o.pivot.GetComponentsInChildren<Renderer>(true));
                parados.Add(p);
            }
            if (!buscouToalhas && parados.Count > 0)
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    foreach (var n in A.objetosDoLugar) if (r.name == n) toalhas.Add((r, r.transform.position));
            if (parados.Count > 0) buscouToalhas = true;
        }
        bool buscouToalhas;

        /// <summary>Área de cada pessoa e quem deve sair agora (os primeiros do sorteio, até sobrar o que fica).</summary>
        void Orcamento()
        {
            var a = A;
            if (Ativo && Bloqueado) return;   // rodada 2: cena/diálogo congela (antes zerava a fração e todo mundo voltava)
            Fracao = !Ativo ? 0f : a.FracaoFora(CicloDiaNoite.Hora);
            // centros dos lugares de empinar (grupos 0–3 da Missao) = média dos postos
            var soma = new Vector3[4]; var n = new int[4];
            foreach (var e in empinadores.Values) if (e.grupo >= 0 && e.grupo < 4) { soma[e.grupo] += e.casa; n[e.grupo]++; }
            foreach (var l in porArea.Values) l.Clear();
            centroArea.Clear();
            for (int g = 0; g < 4; g++) if (n[g] > 0) centroArea[g] = soma[g] / n[g];
            float r2 = a.raioLugarEmpinar * a.raioLugarEmpinar;
            int AreaDe(Pessoa p)
            {
                if (p.grupo >= 0 && p.grupo < 4) return p.grupo;
                for (int g = 0; g < 4; g++)
                    if (n[g] > 0) { var d = p.casa - centroArea[g]; d.y = 0f; if (d.sqrMagnitude < r2) return g; }
                int ix = Mathf.FloorToInt(p.casa.x / a.tamanhoArea), iz = Mathf.FloorToInt(p.casa.z / a.tamanhoArea);
                return 100 + (ix + 500) * 1000 + (iz + 500);
            }
            void Por(Pessoa p)
            {
                if (p.go == null) return;
                p.area = AreaDe(p);
                if (!porArea.TryGetValue(p.area, out var l)) porArea[p.area] = l = new List<Pessoa>();
                l.Add(p);
            }
            foreach (var e in empinadores.Values) Por(e);
            foreach (var p in parados) Por(p);
            foreach (var kv in porArea)
            {
                var l = kv.Value; if (l.Count == 0) continue;
                if (!centroArea.ContainsKey(kv.Key)) { var c = Vector3.zero; foreach (var p in l) c += p.casa; centroArea[kv.Key] = c / l.Count; }
                // quem fica: os de sorteio mais alto; o resto sai na ordem do sorteio (o mais baixo primeiro)
                l.Sort((x, y) => y.sorteio.CompareTo(x.sorteio));
                int fica = Mathf.Min(l.Count, l.Count >= a.gentePraLugar ? a.ficamPorLugar : a.ficamPorRua);
                int naRua = Mathf.RoundToInt(Mathf.Lerp(l.Count, fica, Fracao));
                for (int i = 0; i < l.Count; i++) l[i].deveIr = i >= naRua;
            }
        }

        // ------------------------------------------------------------ morador parado: levantar, andar até a porta, entrar

        void Passo(Pessoa p, float dt)
        {
            var m = p.m; float agora = Time.time;
            bool ir = p.deveIr, cong = Ativo && Bloqueado;   // rodada 2: congelado = ninguém começa a sair nem volta
            switch (p.estado)
            {
                case Estado.Ficando:
                    if (!ir || cong) break;
                    p.estado = Estado.Esperando; p.tSair = agora + p.sorteio * A.esperaSairMax;
                    break;
                case Estado.Esperando:
                    if (!ir) { p.estado = Estado.Ficando; break; }
                    if (agora < p.tSair || cong) break;
                    p.pos = m.transform.position; p.yaw = m.Yaw;
                    if (Escondido(p.pos)) { Sumir(p); break; }       // ninguém vê: não precisa da caminhada
                    m.rotaPropria = true;                              // daqui em diante quem anima e move é este componente
                    bool sentado = m.model != null && m.model.Animacao != null && m.model.Animacao.Contains("sentado") && m.model.Tem("levantar");
                    if (sentado) { p.estado = Estado.Levantando; p.t = 0f; p.dur = Mathf.Max(0.5f, m.model.Duracao(AssentoNpc.Nome(m.model, "levantar"))); m.model.Tocar(AssentoNpc.Nome(m.model, "levantar"), 0.2f);
                                   if (AssentoNpc.Clipes(m.model)) m.Reposicionar(m.transform.position, p.yaw); }   // v3: a raiz do sentado passa a ser a base (não volta ao ponto antigo)
                    else ComecarAndar(p);
                    break;
                case Estado.Levantando:
                {
                    p.t += dt;
                    float k = Tri.Smooth(Mathf.Clamp01(p.t / (p.dur * 0.8f)));
                    var pes = m.GetComponent<Avatares.PesNoChaoNpc>();
                    if (pes != null) { pes.elevacao = Mathf.MoveTowards(pes.elevacao, 0f, dt * 0.6f); pes.suspenso = false; }
                    bool cc = AssentoNpc.Clipes(m.model);
                    if (!cc) m.Reposicionar(p.pos + Tri.Frente(p.yaw) * (STAND * k), p.yaw);   // v3: com os clipes de cadeira a raiz fica; o passo é do clipe
                    // 04/12/2026 (ep. 6): idle_peso com mistura MISTURA_TROCA e a raiz levada junto até onde o idle põe os pés onde o levantar os deixou
                    if (p.tMist >= 0f)
                    {
                        p.tMist += dt;
                        m.model.RaizNaMistura();
                        m.Reposicionar(Vector3.Lerp(p.pos, p.emPe, m.model.PesoMistura), p.yaw);
                        if (p.tMist >= AssentoNpc.MISTURA_TROCA) { m.Reposicionar(p.emPe, p.yaw); p.tMist = -1f; p.pos = p.emPe; ComecarAndar(p); }
                        break;
                    }
                    if (p.t >= p.dur)
                    {
                        if (cc)
                        {
                            var res = AssentoNpc.EmPe(m.transform.position, p.yaw, m.model);
                            p.pos = m.transform.position; p.emPe = AssentoNpc.RaizPelosPes(m.model, "idle_peso", p.yaw, p.pos.y, new Vector3(res.x, p.pos.y, res.z));
                            m.model.Tocar("idle_peso", AssentoNpc.MISTURA_TROCA); p.tMist = 0f; break;
                        }
                        p.pos = m.transform.position; ComecarAndar(p);
                    }
                    break;
                }
                case Estado.Andando:
                    Andar(p, dt);
                    break;
                case Estado.Sumido:
                    foreach (var r in p.objetos) if (r != null && r.enabled && Escondido(r.transform.position)) r.enabled = false;   // a cadeira vai junto (fora da vista)
                    // de manhã (ou se o lugar voltou a ter vaga): volta ao lugar dele, só com ele e o lugar fora da vista
                    if (ir || cong || agora < p.tSair) break;
                    // rodada 3 (Fase C: às 10h ainda 4 parados fora): quem sumiu está invisível — só o lugar dele precisa estar fora da
                    // vista. Exigir também o ponto onde sumiu (porta de casa, muitas vezes na frente da câmera) travava a volta.
                    if (!Escondido(p.casa)) break;
                    Voltar(p);
                    break;
            }
        }

        void ComecarAndar(Pessoa p)
        {
            p.tMist = -1f;   // 04/12/2026 (ep. 6)
            var pes = p.m.GetComponent<Avatares.PesNoChaoNpc>(); if (pes != null) { pes.elevacao = 0f; pes.suspenso = false; }
            p.caminho = null; p.trecho = 1;
            if (Porta(p.pos, out var porta))
            {
                var path = new NavMeshPath();
                if (NavMesh.SamplePosition(p.pos, out var de, 3f, NavMeshPatrulha) && NavMesh.SamplePosition(porta, out var ate, 4f, NavMeshPatrulha)
                    && NavMesh.CalculatePath(de.position, ate.position, NavMeshPatrulha, path) && path.status != NavMeshPathStatus.PathInvalid && path.corners.Length >= 2)
                    p.caminho = path.corners;
            }
            p.estado = Estado.Andando; p.t = 0f;
            var mo = p.m.model;
            if (p.caminho == null) { mo?.Tocar("idle_peso", 0.3f); return; }   // sem caminho: espera em pé e some quando sair da vista
            string anda = !string.IsNullOrEmpty(p.m.info.andar) && mo != null && mo.Tem(p.m.info.andar) ? p.m.info.andar : "andar";
            float nat = mo != null ? mo.VelocidadeNatural(anda) ?? 1.3f : 1.3f;
            p.anda = anda; p.ritmo = Mathf.Clamp(A.velocidadeAndar / nat, PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX);   // 26/11/2026 (deslize): limites do jogador; com 0,6 o pé ia a 0,6·2,6 = 1,56 m/s e o corpo a 1,15 (0,41 m/s de escorregão)
            mo?.Tocar(anda, 0.35f, p.ritmo);
        }

        static int NavMeshPatrulha => NavegacaoNpc.MascaraPedestre;

        void Andar(Pessoa p, float dt)
        {
            var m = p.m;
            if (Escondido(m.transform.position)) { Sumir(p); return; }   // saiu da vista no caminho
            if (p.caminho == null) return;
            if (p.trecho >= p.caminho.Length) { Sumir(p); return; }       // chegou na porta: entrou em casa
            var alvo = p.caminho[p.trecho];
            var d = alvo - p.pos; var dh = new Vector3(d.x, 0f, d.z);
            float passo = A.velocidadeAndar * dt;
            if (dh.magnitude <= passo) { p.pos = alvo; p.trecho++; }
            else p.pos += d * (passo / dh.magnitude);
            if (dh.sqrMagnitude > 1e-4f) p.yaw = Tri.DampAngle(p.yaw, Tri.YawDe(dh), 8f, dt);
            var q = p.pos;
            if (Physics.Raycast(q + Vector3.up * 0.8f, Vector3.down, out var h, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) q.y = h.point.y;
            m.Reposicionar(q, p.yaw);
            // 01/12/2026 (bug 7, ninguém desliza): o andar era pedido uma vez só (ComecarAndar) e o corpo seguia andando aqui todo quadro —
            // qualquer outro pedido no caminho (espera, gesto, remontagem do corpo Genies) deixava o morador escorregando parado até a porta.
            // Agora o andar volta a ser pedido sempre que não é ele que está tocando (o mesmo clipe não reinicia: só acerta o ritmo).
            var mo = m.model;
            if (mo != null && p.anda != null && (mo.Animacao != p.anda || mo.ClipeReal == null)) mo.Tocar(p.anda, 0.35f, p.ritmo);
        }

        void Sumir(Pessoa p)
        {
            p.tMist = -1f;   // 04/12/2026 (ep. 6)
            var m = p.m;
            if (m.GetComponent<GTA4.ControleMorador.Recolhido>() == null) { GTA4.ControleMorador.Visivel(m, false); m.gameObject.AddComponent<GTA4.ControleMorador.Recolhido>().desde = Time.time; }
            m.model?.Tocar(m.info.espera, 0f);
            p.estado = Estado.Sumido; p.tSair = Time.time + 5f + p.sorteio * A.esperaSairMax;   // de manhã, cada um no seu tempo
            p.caminho = null;
            foreach (var r in p.objetos) if (r != null && Escondido(r.transform.position)) r.enabled = false;
        }

        void Voltar(Pessoa p)
        {
            var m = p.m;
            m.Reposicionar(p.casa, p.yawCasa);
            m.rotaPropria = false;
            var rc = m.GetComponent<GTA4.ControleMorador.Recolhido>(); if (rc != null) Destroy(rc);
            GTA4.ControleMorador.Visivel(m, true);
            m.model?.Tocar(m.info.espera, 0f);
            foreach (var r in p.objetos) if (r != null) r.enabled = true;
            p.estado = Estado.Ficando;
        }

        // ------------------------------------------------------------ cães nos lugares que esvaziaram

        static readonly (string nome, AnimaisCidade.Raca r)[] RACAS =
        {
            ("cur", new AnimaisCidade.Raca { nome = "cur", escMin = 1.00f, escMax = 1.20f, vAndar = 0.11f, vTrote = 0.37f, vCorrer = 0.38f }),
            ("germanshepherd", new AnimaisCidade.Raca { nome = "germanshepherd", escMin = 0.92f, escMax = 1.05f, vAndar = 0.37f, vTrote = 0.735f, vCorrer = 0.96f }),
            ("corgi", new AnimaisCidade.Raca { nome = "corgi", escMin = 0.95f, escMax = 1.05f, vAndar = 0.17f, vTrote = 0.49f, vCorrer = 0.84f }),
        };

        void Caes()
        {
            int total = 0;
            foreach (var kv in porArea)
            {
                bool lugar = kv.Value.Count >= A.gentePraLugar;
                int alvo = lugar && Fracao >= 0.6f ? A.animaisPorLugar : 0;
                if (!caesArea.TryGetValue(kv.Key, out var l)) caesArea[kv.Key] = l = new List<GameObject>();
                l.RemoveAll(g => g == null);
                if (l.Count > alvo) { for (int i = l.Count - 1; i >= 0 && l.Count > alvo; i--) if (Escondido(l[i].transform.position)) { Destroy(l[i]); l.RemoveAt(i); } }
                else if (l.Count < alvo && centroArea.TryGetValue(kv.Key, out var c))
                {
                    for (int t = 0; t < 6 && l.Count < alvo; t++)
                    {
                        var ang = (float)rnd.NextDouble() * Mathf.PI * 2f; float rr = 8f + (float)rnd.NextDouble() * 32f;
                        var q = c + new Vector3(Mathf.Cos(ang) * rr, 0f, Mathf.Sin(ang) * rr);
                        if (!NavMesh.SamplePosition(q, out var h, 3f, NavMeshPatrulha) || !Escondido(h.position)) continue;
                        var go = NovoCao(h.position); if (go != null) l.Add(go);
                    }
                }
                total += l.Count;
            }
            CaesNosLugares = total;
        }

        GameObject NovoCao(Vector3 p)
        {
            var (nome, r) = RACAS[rnd.Next(RACAS.Length)];
            var pf = Resources.Load<GameObject>("Animais/Caes/" + nome);
            if (pf == null) return null;
            var go = new GameObject("CaoNoiteLugar_" + nome);
            go.transform.SetParent(transform);
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0));
            var visual = Instantiate(pf, go.transform); visual.name = "visual";
            float esc = Mathf.Lerp(r.escMin, r.escMax, (float)rnd.NextDouble());
            go.transform.localScale = Vector3.one * esc;
            go.AddComponent<CaoDeRua>().Configurar(r, esc, visual.GetComponent<Animator>());
            return go;
        }
    }
}
