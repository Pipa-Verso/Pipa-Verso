using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Lugares de atividade da cidade (08/10/2026, design/gdd/npcs-reelo-city.md §3.3): gerados uma vez no início do jogo, pela
    /// geometria da cena e pelo NavMesh (depois que o PovoarCidade carrega o dos bairros).
    ///  • banco: lado do encosto medido por raios (assento 0,3–0,6 m, encosto &gt; 0,65 m); lugares a cada 0,65 m; a pessoa senta
    ///    de costas para o encosto;
    ///  • porta: só porta de térreo, com o lado de fora achado no NavMesh (casa = onde o morador "entra e some");
    ///  • vitrine / barraca / quiosque: ponto de quem olha/compra, do lado da calçada, de frente para o objeto;
    ///  • campinho: área de brincar.
    /// Cada lugar tem capacidade; quem vai reserva e devolve.
    /// </summary>
    public class LugaresCidade : MonoBehaviour
    {
        public enum Tipo { Banco, Porta, Vitrine, Barraca, Campinho }

        public class Lugar
        {
            public Tipo tipo; public Vector3 pos; public Vector3 olhar; public Vector3 chegada; public int cap = 1, ocupado; public string nome;
            public bool Livre => ocupado < cap;
            /// <summary>23/11/2026 (T29 etapa 5): banco — borda da frente do assento medida (NaN = não medida), topo do assento (y do
            /// mundo) medido 3 cm atrás dela e m até o encosto (NaN = não medido).</summary>
            public Vector3 borda = new Vector3(float.NaN, float.NaN, float.NaN);
            public float alturaAssento = float.NaN, encosto = float.NaN;
        }

        public static LugaresCidade Instancia;
        public readonly List<Lugar> lugares = new List<Lugar>();
        /// <summary>23/11/2026 (T29 etapa 5): bancos tirados INTEIROS da lista ("nome#lugar: motivo"): assento fora de 0,42…0,50 m do
        /// chão real ou chegada do NavMesh fora do chão.</summary>
        public static readonly List<string> BancosRejeitados = new List<string>();
        /// <summary>23/11/2026 (T29 etapa 5): m da borda da frente até o quadril (medido no Banco_026, onde a animação de sentar passa).</summary>
        const float BANCO_RECUO = 0.187f;
        const float BANCO_CHEGADA_CHAO = 0.20f;   // 25/11/2026 (P04 patch 7): era 0,08 — o NavMesh fica 10–18 cm acima do chão real (17 lugares saíam)
        /// <summary>Altura de assento aceita (m acima do chão real da chegada). Vem de Resources/bancos_cidade.json (altMin/altMax),
        /// para acompanhar o modelo do banco sem mexer no código; sem a tabela vale 0,40…0,52.</summary>
        static float BANCO_ALT_MIN = 0.40f, BANCO_ALT_MAX = 0.52f;
        /// <summary>23/11/2026 (T29 etapa 5, revisão): banco medido na MALHA fora do Play (Resources/bancos_cidade.json, gerado por
        /// tools/pedidos_2026-11-22/t29_banco_npc/etapa5/geometria/tabela.py): meio da borda da frente do assento (bx, bz), frente
        /// (fx, fz; para fora do encosto), y do topo do assento, comprimento e fundo do assento. 47 dos 67 bancos da cidade estão
        /// girados (2,5–45°) e a caixa alinhada aos eixos punha o quadril no encosto, na quina ou torto.</summary>
        [System.Serializable] class BancoMedido { public string nome; public float bx, bz, fx, fz, topo, comp, fundo; }
        [System.Serializable] class BancosMedidos { public BancoMedido[] bancos; public float altMin, altMax; }
        static Dictionary<string, BancoMedido> bancosMedidos;
        /// <summary>Quantos bancos usaram a medida da malha e quantos caíram na caixa alinhada (fora da tabela) — para a prova.</summary>
        public static int BancosPelaMalha, BancosPelaCaixa;
        static BancoMedido BancoMedidoDe(string nome)
        {
            if (bancosMedidos == null)
            {
                bancosMedidos = new Dictionary<string, BancoMedido>();
                var ta = Resources.Load<TextAsset>("bancos_cidade");
                if (ta != null)
                {
                    var js = JsonUtility.FromJson<BancosMedidos>(ta.text); Resources.UnloadAsset(ta);
                    if (js != null && js.altMax > js.altMin && js.altMin > 0.05f) { BANCO_ALT_MIN = js.altMin; BANCO_ALT_MAX = js.altMax; }
                    if (js != null && js.bancos != null) foreach (var bj in js.bancos) if (bj != null && !string.IsNullOrEmpty(bj.nome)) bancosMedidos[bj.nome] = bj;
                }
            }
            return bancosMedidos.TryGetValue(nome, out var m) ? m : null;
        }
        public bool Pronto { get; private set; }

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("LugaresCidade.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            BancosRejeitados.Clear(); BancosPelaMalha = 0; BancosPelaCaixa = 0;
            new GameObject("LugaresCidade").AddComponent<LugaresCidade>();
        }

        void Awake() { Instancia = this; }

        System.Collections.IEnumerator Start()
        {
            yield return null; yield return null;          // o NavMesh dos bairros entra no AfterSceneLoad do PovoarCidade
            Physics.SyncTransforms();
            int nb = 0, np = 0, nv = 0, nbr = 0, nc = 0;
            var vistos = new HashSet<Transform>();
            float tFatia = Time.realtimeSinceStartup;
            // 06/11/2026 (agente SS): cidade por partes. Os objetos que o pipeline das cenas de setor já mediu (o visual pode estar numa
            // cena de setor que nem carregou) vêm do pacote — nome, caixa das malhas e eixos —; raio e NavMesh são na hora, como sempre
            // (o chão e os colisores ficam no núcleo). A varredura só olha o que ficou fora do pacote (DadosSetoresCidade.Ignorar).
            var pacote = PipaVerse.Mundo.DadosSetoresCidade.Atual;
            if (pacote != null && pacote.lugares != null)
                foreach (var c in pacote.lugares)
                {
                    if ((Time.realtimeSinceStartup - tFatia) * 1000f > 25f) { yield return null; tFatia = Time.realtimeSinceStartup; Physics.SyncTransforms(); }
                    Examinar(c.nome, c.nome.ToLowerInvariant(), c.temCaixa ? c.caixa : (Bounds?)null, c.frente, c.direita, ref nb, ref np, ref nv, ref nbr, ref nc);
                }
            // 05/11/2026 (agente FF, ativação travada): a varredura era um passo só (536 ms no editor, barra parada); agora em fatias
            // de ~25 ms, mesma ordem e mesmo resultado (os objetos que sumirem no meio são pulados)
            var todos = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int it = 0; it < todos.Length; it++)
            {
                if ((Time.realtimeSinceStartup - tFatia) * 1000f > 25f) { yield return null; tFatia = Time.realtimeSinceStartup; Physics.SyncTransforms(); }
                var t = todos[it];
                if (t == null) continue;
                var n = t.name.ToLowerInvariant();
                if (!Candidato(n) || PipaVerse.Mundo.DadosSetoresCidade.Ignorar(t)) continue;
                Examinar(t.name, n, Caixa(t), t.forward, t.right, ref nb, ref np, ref nv, ref nbr, ref nc);
            }
            // 15/11/2026 (agente O12K): portas achadas pela MALHA dos modelos (casas da Vila postas pelo O12I na Praça, que vêm do .glb
            // sem nó "_porta"): o pé da porta e o lado de fora foram medidos na malha, fora do Play (tools/ue/rs/o12k_portas_json.cs),
            // e ficam em Resources/portas_casas_vila.json. Mesmo teste de sempre (chão do lado, NavMesh, nada no caminho) + não pode ser bolsão.
            int npj = 0, npjTot = 0;
            var ta = Resources.Load<TextAsset>("portas_casas_vila");
            if (ta != null)
            {
                var js = JsonUtility.FromJson<PortasModelo>(ta.text);
                Resources.UnloadAsset(ta);
                if (js != null && js.portas != null)
                    foreach (var pm in js.portas)
                    {
                        if ((Time.realtimeSinceStartup - tFatia) * 1000f > 25f) { yield return null; tFatia = Time.realtimeSinceStartup; Physics.SyncTransforms(); }
                        npjTot++;
                        if (PortaModeloNoLado(pm.nome, pm.p, pm.f)) { np++; npj++; }
                    }
            }
            PortasModeloAchadas = npj; PortasModeloTotal = npjTot;
            Pronto = true;
            Debug.Log($"[Lugares] bancos {nb} ({Contar(Tipo.Banco)} lugares), portas {np} (pela malha das casas da Vila: {npj} de {npjTot}), vitrines {nv}, barracas {nbr}, campinho {nc}");
        }

        /// <summary>O nome (minúsculo) é de algo que o LugaresCidade examina (banco, porta, vitrine, barraca/quiosque, campinho).</summary>
        public static bool Candidato(string n) =>
            (n.StartsWith("banco") && !n.Contains("_pe"))
            || ((n.Contains("_porta") || n.EndsWith("porta")) && !n.Contains("sacada") && !n.Contains("loja_porta"))
            || n.Contains("vitrine")
            || (n.StartsWith("barraca_") && !n.Contains("cobertura") && !n.Contains("mesa") && !n.Contains("corpo")) || n == "quiosque_praca_corpo"
            || (n.Contains("campinho") && !n.Contains("bmx") && !n.Contains("adolescente"));

        /// <summary>Um objeto (da cena ou do pacote do pipeline): a mesma cadeia de testes de sempre, pelo nome minúsculo <paramref name="n"/>.</summary>
        void Examinar(string nome, string n, Bounds? caixa, Vector3 frente, Vector3 direita, ref int nb, ref int np, ref int nv, ref int nbr, ref int nc)
        {
            if (n.StartsWith("banco") && !n.Contains("_pe") && Banco(nome, caixa)) nb++;
            else if ((n.Contains("_porta") || n.EndsWith("porta")) && !n.Contains("sacada") && !n.Contains("loja_porta") && Porta(nome, caixa, frente, direita)) np++;
            else if (n.Contains("vitrine") && Ponto(nome, caixa, Tipo.Vitrine, 1.0f)) nv++;
            else if ((n.StartsWith("barraca_") && !n.Contains("cobertura") && !n.Contains("mesa") && !n.Contains("corpo")) || n == "quiosque_praca_corpo") { if (Ponto(nome, caixa, Tipo.Barraca, 1.3f)) nbr++; }
            else if (n.Contains("campinho") && !n.Contains("bmx") && !n.Contains("adolescente") && Campinho(nome, caixa)) nc++;
        }

        int Contar(Tipo t) { int c = 0; foreach (var l in lugares) if (l.tipo == t) c += l.cap; return c; }

        /// <summary>Caixa de todas as malhas ligadas do objeto (null = nenhuma).</summary>
        public static Bounds? Caixa(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return null;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static float Chao(Vector3 p, float acima = 1.5f)
        {
            return Physics.Raycast(p + Vector3.up * acima, Vector3.down, out var h, acima + 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
        }

        static bool NoNavMesh(Vector3 p, out Vector3 q, float raio = 0.5f)
        {
            if (NavMesh.SamplePosition(p, out var h, raio, NavMesh.AllAreas)) { q = h.position; return true; }
            q = p; return false;
        }

        bool Banco(string nome, Bounds? bb)
        {
            if (bb == null) return false; var b = bb.Value;
            if (b.size.y < 0.3f || b.size.y > 1.4f) return false;
            // eixo comprido = onde se senta lado a lado
            bool emX = b.size.x >= b.size.z; float comp = emX ? b.size.x : b.size.z; float larg = emX ? b.size.z : b.size.x;
            if (comp < 0.8f || comp > 6f || larg > 1.4f) return false;
            var eixo = emX ? Vector3.right : Vector3.forward; var lado = emX ? Vector3.forward : Vector3.right;
            // chão medido ao lado do banco (o raio no meio pegaria o próprio assento)
            float chao = Chao(b.center + lado * (larg * 0.5f + 0.4f) + Vector3.up * 0.5f, 1.5f);
            if (float.IsNaN(chao) || Mathf.Abs(chao - b.min.y) > 0.4f) chao = b.min.y;
            // perfil transversal: alturas do topo em 5 pontos do lado
            float[] h = new float[5];
            for (int i = 0; i < 5; i++)
            {
                var q = b.center + lado * ((i - 2) / 4f * larg * 0.9f);
                h[i] = Physics.Raycast(new Vector3(q.x, b.max.y + 0.2f, q.z), Vector3.down, out var hit, b.size.y + 0.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hit.point.y - chao : 0f;
            }
            float assento = 0f; int na = 0; for (int i = 0; i < 5; i++) if (h[i] > 0.3f && h[i] < 0.62f) { assento += h[i]; na++; }
            if (na == 0) return false;
            assento /= na;
            bool encostoMenos = h[0] > 0.65f || h[1] > 0.65f, encostoMais = h[3] > 0.65f || h[4] > 0.65f;
            Vector3 frente;
            if (encostoMenos && !encostoMais) frente = lado; else if (encostoMais && !encostoMenos) frente = -lado;
            else
            {
                // sem encosto: senta virado para o lado com mais calçada (NavMesh)
                bool a = NoNavMesh(b.center + lado * (larg * 0.5f + 0.6f), out _), c = NoNavMesh(b.center - lado * (larg * 0.5f + 0.6f), out _);
                frente = a || !c ? lado : -lado;
            }
            int cap = Mathf.Clamp(Mathf.FloorToInt(comp / 0.65f), 1, 4);
            // 23/11/2026 (T29 etapa 5, revisão): banco da tabela medida na malha -> frente, eixo e borda REAIS (banco girado)
            var bm = BancoMedidoDe(nome);
            if (bm != null)
            {
                frente = new Vector3(bm.fx, 0f, bm.fz).normalized; eixo = new Vector3(frente.z, 0f, -frente.x);
                comp = bm.comp; cap = Mathf.Clamp(Mathf.FloorToInt(comp / 0.65f), 1, 4); BancosPelaMalha++;
            }
            else BancosPelaCaixa++;
            for (int k = 0; k < cap; k++)
            {
                Lugar lb;
                if (bm != null)
                {
                    // borda da frente do assento neste lugar; quadril BANCO_RECUO atrás dela (o mesmo ponto de hoje nos bancos alinhados)
                    var bk = new Vector3(bm.bx, bm.topo, bm.bz) + eixo * ((k + 0.5f) / cap - 0.5f) * comp * 0.85f;
                    var chegadaM = new Vector3(bk.x, chao, bk.z) + frente * 0.45f;
                    if (!NoNavMesh(chegadaM, out var cqm, 0.8f)) continue;
                    lb = new Lugar { tipo = Tipo.Banco, pos = bk - frente * BANCO_RECUO, olhar = frente, chegada = cqm, nome = nome, borda = bk, alturaAssento = bm.topo, encosto = bm.fundo };
                }
                else
                {
                    var s = b.center + eixo * ((k + 0.5f) / cap - 0.5f) * comp * 0.85f;
                    var pos = new Vector3(s.x, chao, s.z) + frente * 0.05f;
                    var chegada = pos + frente * (larg * 0.5f + 0.45f);
                    if (!NoNavMesh(chegada, out var cq, 0.8f)) continue;
                    lb = new Lugar { tipo = Tipo.Banco, pos = pos + Vector3.up * assento, olhar = frente, chegada = cq, nome = nome };
                }
                // chegada no chão real e assento a altura de sentar sobre ele; senão ESTE lugar sai (Banco_025: chegada 0,31 m acima do chão)
                float chaoReal = Chao(lb.chegada, 0.6f);
                if (float.IsNaN(chaoReal) || Mathf.Abs(lb.chegada.y - chaoReal) > BANCO_CHEGADA_CHAO)
                { RejeitarBanco($"{nome}#{k}: chegada do NavMesh a {(float.IsNaN(chaoReal) ? "?" : ((lb.chegada.y - chaoReal) * 100f).ToString("0"))} cm do chão real"); continue; }
                float alt = lb.pos.y - chaoReal;
                if (alt < BANCO_ALT_MIN || alt > BANCO_ALT_MAX)
                { RejeitarBanco($"{nome}#{k}: assento {alt:0.000} m acima do chão real (fora de {BANCO_ALT_MIN:0.00}…{BANCO_ALT_MAX:0.00})"); continue; }
                lugares.Add(lb);
            }
            ObstaculoBanco(nome, b);
            return true;
        }

        /// <summary>23/11/2026 (T29 etapa 5): lugar de banco tirado da lista do jogo, com o motivo (lido pela prova).</summary>
        static void RejeitarBanco(string motivo)
        {
            BancosRejeitados.Add(motivo); Debug.Log("[Lugares] lugar de banco fora da lista: " + motivo);
        }

        /// <summary>
        /// 12/11/2026 (t16, Eduardo: "os cara em pé em cima do banco"): o NavMesh dos bairros é assado com degrau de 0,45 m e o assento
        /// dos bancos (0,36–0,48 m) entrava como calçada — medido no Play: NavMesh em cima do assento em 23 de 108 lugares; o pedestre
        /// subia e andava por cima do banco. Cada banco vira obstáculo recortado do NavMesh (caixa das malhas; parado, recorta uma vez).
        /// Quem senta continua chegando pela frente: a chegada fica 0,45 m à frente do banco.
        /// </summary>
        void ObstaculoBanco(string nome, Bounds b)
        {
            var go = new GameObject("ObstaculoNav_" + nome);
            go.transform.SetParent(transform, false);
            go.transform.position = b.center;
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box;
            o.size = b.size;
            o.carving = true; o.carveOnlyStationary = true;
        }

        bool Porta(string nome, Bounds? bb, Vector3 frenteT, Vector3 direitaT)
        {
            if (bb == null) return false; var b = bb.Value;
            if (b.size.y < 1.6f || b.size.y > 3.2f) return false;
            foreach (var dir in new[] { frenteT, -frenteT, direitaT, -direitaT })
                if (PortaNoLado(nome, new Vector3(b.center.x, b.min.y, b.center.z), dir)) return true;
            return false;
        }

        /// <summary>Porta de térreo com o pé em <paramref name="pe"/>: o lado <paramref name="dir"/> tem chão, NavMesh e nada no caminho.</summary>
        bool PortaNoLado(string nome, Vector3 pe, Vector3 dir)
        {
            var d = dir; d.y = 0f; if (d.sqrMagnitude < 0.1f) return false; d.Normalize();
            var fora0 = pe + d * 0.9f;
            float chao = Chao(fora0 + Vector3.up * 0.6f, 1.2f);
            if (float.IsNaN(chao) || Mathf.Abs(chao - pe.y) > 0.6f) return false;           // só porta de térreo, com chão do lado
            var fora = new Vector3(fora0.x, chao, fora0.z);
            if (!NoNavMesh(fora, out var q, 0.35f)) return false;
            if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.6f, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            lugares.Add(new Lugar { tipo = Tipo.Porta, pos = q, chegada = q, olhar = -d, nome = nome, cap = 3 });
            return true;
        }

        /// <summary>
        /// Porta medida na malha (O12K, 15/11/2026): o ponto de chegada fica a 0,9 m da porta; se ali o NavMesh for um bolsão fechado
        /// (pátio murado do portão da Vila_Casa3, recuo entre muro e poste — medido no Play: 68 de 189 portas), tenta 2,0 e 3,2 m para
        /// fora (frente do lote). Só entra se o ponto ligar por caminho completo a algum ponto a 18–30 m: assim o morador nunca escolhe
        /// uma porta onde não consegue chegar (antes ele trocava de porta a cada 1 s, parado).
        /// </summary>
        bool PortaModeloNoLado(string nome, Vector3 pe, Vector3 dir)
        {
            var d = dir; d.y = 0f; if (d.sqrMagnitude < 0.1f) return false; d.Normalize();
            foreach (float af in new[] { 0.9f, 2.0f, 3.2f })
            {
                var fora0 = pe + d * af;
                float chao = Chao(fora0 + Vector3.up * 0.6f, 1.2f);
                if (float.IsNaN(chao) || Mathf.Abs(chao - pe.y) > 0.6f) continue;
                var fora = new Vector3(fora0.x, chao, fora0.z);
                if (!NoNavMesh(fora, out var q, 0.35f)) continue;
                if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.6f, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                if (!IlhaGrande(q)) continue;
                lugares.Add(new Lugar { tipo = Tipo.Porta, pos = q, chegada = q, olhar = -d, nome = nome, cap = 3 });
                return true;
            }
            return false;
        }

        static NavMeshPath caminhoIlha;
        /// <summary>O ponto <paramref name="q"/> do NavMesh liga por caminho completo a algum ponto a 18–30 m (não é bolsão fechado).</summary>
        static bool IlhaGrande(Vector3 q)
        {
            if (caminhoIlha == null) caminhoIlha = new NavMeshPath();
            for (int k = 0; k < 8; k++)
            {
                var dd = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                if (!NavMesh.SamplePosition(q + dd * 25f, out var h, 5f, NavMesh.AllAreas) || (h.position - q).magnitude < 18f) continue;
                if (NavMesh.CalculatePath(q, h.position, NavMesh.AllAreas, caminhoIlha) && caminhoIlha.status == NavMeshPathStatus.PathComplete) return true;
            }
            return false;
        }

        /// <summary>Portas medidas na malha dos modelos (Resources/portas_casas_vila.json, O12K): pé da porta e lado de fora.</summary>
        [System.Serializable] class PortaModelo { public string nome; public Vector3 p; public Vector3 f; }
        [System.Serializable] class PortasModelo { public PortaModelo[] portas; }
        /// <summary>Quantas portas do json passaram no teste (chão/NavMesh/caminho livre) e quantas havia — para a prova no Play.</summary>
        public static int PortasModeloAchadas, PortasModeloTotal;

        bool Ponto(string nome, Bounds? bb, Tipo tipo, float afastar)
        {
            if (bb == null) return false; var b = bb.Value;
            Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            foreach (var d in dirs)
            {
                float ext = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(d.x), 0, Mathf.Abs(d.z))));
                var fora0 = new Vector3(b.center.x, b.min.y, b.center.z) + d * (ext + afastar);
                float chao = Chao(fora0 + Vector3.up * 1.0f, 2.5f);
                if (float.IsNaN(chao) || b.min.y - chao > 1.2f || chao - b.min.y > 0.5f) continue;
                var fora = new Vector3(fora0.x, chao, fora0.z);
                if (!NoNavMesh(fora, out var q, 0.4f)) continue;
                if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.6f, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                lugares.Add(new Lugar { tipo = tipo, pos = q, chegada = q, olhar = -d, nome = nome, cap = tipo == Tipo.Barraca ? 3 : 2 });
                return true;
            }
            return false;
        }

        bool Campinho(string nome, Bounds? bb)
        {
            if (bb == null) return false; var b = bb.Value;
            int n = 0;
            for (int i = 0; i < 6; i++)
            {
                var q = b.center + new Vector3(Random.Range(-b.extents.x, b.extents.x) * 0.7f, 0f, Random.Range(-b.extents.z, b.extents.z) * 0.7f);
                if (!NoNavMesh(q, out var p, 1f)) continue;
                lugares.Add(new Lugar { tipo = Tipo.Campinho, pos = p, chegada = p, olhar = (b.center - p).normalized, nome = nome, cap = 2 }); n++;
            }
            return n > 0;
        }

        /// <summary>Melhor lugar livre do tipo, perto (até <paramref name="raio"/> m), com sorteio entre os mais perto.</summary>
        public Lugar Escolher(Tipo tipo, Vector3 de, float raio, System.Random rnd)
        {
            Lugar melhor = null; float mel = float.MaxValue; float r2 = raio * raio;
            foreach (var l in lugares)
            {
                if (l.tipo != tipo || !l.Livre) continue;
                float d = (l.pos - de).sqrMagnitude; if (d > r2 || d < 4f) continue;
                float nota = d * (0.6f + (float)rnd.NextDouble() * 0.8f);   // perto ganha, mas não sempre o mesmo
                if (nota < mel) { mel = nota; melhor = l; }
            }
            return melhor;
        }
    }
}
