using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Trânsito da Reelo City por FAIXAS (07/10/2026, Eduardo: "carro andando em cima da calçada, sem rota nenhuma, desaparecendo
    /// do nada quando a câmera perde o foco deles, nada realista"). Dados: Resources/Trafego/rede_trafego.json (tools/malha/
    /// rede_trafego.py, feito do traçado aprovado): faixas da mão direita com a largura do padrão, conversões curvas dentro dos
    /// cruzamentos, rotatórias anti-horárias. Cada veículo:
    ///  • anda sempre dentro da faixa e, em cada cruzamento, escolhe a próxima (reto/direita/esquerda) — circula sem fim, nunca some;
    ///  • velocidade da via (avenida 60, coletora 40, local 30 km/h), reduz nas conversões (a lateral ≤ 2,5 m/s²);
    ///  • semáforo: para na linha de retenção no vermelho (e no amarelo se ainda dá para parar);
    ///  • PARE: para na linha, espera o cruzamento livre e segue; rotatória: dá a preferência a quem já está no anel;
    ///  • distância do carro da frente (2 s + 3 m) e para para pedestre/jogador na frente;
    ///  • altura pelo asfalto (pontos da faixa medidos no chão uma vez) e inclinação pelos dois eixos.
    /// O motorista visível (MotoristaVeiculo) lê <see cref="Motorista.v"/>.
    /// 08/10/2026 (Eduardo #7: "uns 200 carros transitando"): 200 veículos. Cada carro só olha os vizinhos pela grade espacial
    /// (<see cref="Vizinhos"/>, células de <see cref="CELULA"/> m refeitas a cada quadro, antes dos motoristas) em vez de todos os
    /// outros; carro longe da câmera (&gt; <see cref="LONGE"/> m) decide a cada 3 quadros (o movimento continua suave pelo dt somado).
    /// 09/10/2026 (Eduardo: "estão passando dentro dos carros parados… precisam desviar dos objetos parados, dos jogadores e npcs"):
    /// carros estacionados ganham colisão no formato real (uma casca convexa por peça); o motorista enxerga o que está parado na
    /// faixa e contorna (pela esquerda, olhando a contramão) ou para atrás; prevê pedestres/jogador com tempo de reação humano e
    /// desvia quando não dá para frear; um carro nunca entra no outro.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class TrafegoCidade : MonoBehaviour
    {
        public static bool Ativo = true;
        public static TrafegoCidade Instancia;
        /// <summary>Acelerações (m/s²): arrancada, freada normal, freada de emergência (ABS em asfalto seco ≈ 0,75 g), lateral nas curvas.</summary>
        public const float ALong = 1.8f, AFreio = 3.0f, AEmerg = 7.5f, ALateral = 2.5f;
        /// <summary>Quantos veículos circulam (todos ao mesmo tempo, sempre).</summary>
        public int Quantidade = 200;
        public const float CELULA = 64f, LONGE = 300f;
        readonly Dictionary<long, List<Motorista>> grade = new Dictionary<long, List<Motorista>>();
        readonly Stack<List<Motorista>> listasLivres = new Stack<List<Motorista>>();
        public static Vector3 Olho;
        /// <summary>Planos da câmera do jogo (o isVisible do Renderer conta também a janela Scene do editor).</summary>
        public static readonly Plane[] PlanosCamera = new Plane[6];
        public static int Quadro;

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        /// <summary>Refaz a grade espacial (antes dos motoristas, que rodam depois por ordem de execução).</summary>
        void Update()
        {
            foreach (var l in grade.Values) { l.Clear(); listasLivres.Push(l); }
            grade.Clear();
            foreach (var m in motoristas)
            {
                // 09/10/2026 (e1, NoiteCidade): à noite carros fora da vista são desligados (SetActive false) — fora da grade, senão os
                // outros freiam (e a trava de colisão para) diante de um carro invisível
                if (m == null || !m.isActiveAndEnabled) continue;
                var k = Chave(Mathf.FloorToInt(m.pos.x / CELULA), Mathf.FloorToInt(m.pos.z / CELULA));
                if (!grade.TryGetValue(k, out var l)) { l = listasLivres.Count > 0 ? listasLivres.Pop() : new List<Motorista>(); grade[k] = l; }
                l.Add(m);
            }
            var cam = Camera.main; if (cam != null) { Olho = cam.transform.position; GeometryUtility.CalculateFrustumPlanes(cam, PlanosCamera); }
            Quadro = Time.frameCount;
        }

        /// <summary>Motoristas nas 9 células em volta de p (até ~CELULA m em qualquer direção).</summary>
        public void Vizinhos(Vector3 p, List<Motorista> saida)
        {
            saida.Clear();
            int cx = Mathf.FloorToInt(p.x / CELULA), cz = Mathf.FloorToInt(p.z / CELULA);
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (grade.TryGetValue(Chave(cx + dx, cz + dz), out var l)) saida.AddRange(l);
        }

        [System.Serializable] class FaixaJ { public int id; public float[][] pts; public string classe; public int lado; public int? no_ini, no_fim; public float vmax; public bool pare; public int grupo; public bool preferencia; }
        [System.Serializable] class ConJ { public int de, para; public float[][] pts; public string tipo; public int? no; }
        [System.Serializable] public class NoJ { public int id; public float[] p; public float raio; public float? rot; public bool semaforo; }
        [System.Serializable] public class PosteJ { public float[] p; public float[] olha; public int no, grupo; public string tipo; }
        [System.Serializable] class RedeJ { public FaixaJ[] faixas; public ConJ[] conexoes; public NoJ[] nos; public PosteJ[] postes; }

        public class Trecho
        {
            public int id; public bool conexao; public string classe, tipo;
            public Vector3[] p; public float[] s; public float L, vmax;
            public int noFim = -1, grupo = -1; public bool pare, preferencia;
            public readonly List<Trecho> saidas = new List<Trecho>();
            public Vector3 Ponto(float d)
            {
                d = Mathf.Clamp(d, 0f, L);
                int lo = 0, hi = s.Length - 1;
                while (hi - lo > 1) { int m = (lo + hi) / 2; if (s[m] <= d) lo = m; else hi = m; }
                float t = (d - s[lo]) / Mathf.Max(1e-4f, s[hi] - s[lo]);
                return Vector3.Lerp(p[lo], p[hi], t);
            }
        }

        public readonly List<Trecho> faixas = new List<Trecho>();
        public readonly List<Trecho> conexoes = new List<Trecho>();
        public readonly Dictionary<int, Vector3> nos = new Dictionary<int, Vector3>();
        public readonly Dictionary<int, float> raioNo = new Dictionary<int, float>();
        readonly List<Motorista> motoristas = new List<Motorista>();
        public IReadOnlyList<Motorista> Motoristas => motoristas;
        static readonly string[] Carros = { "Chevette", "Kia", "Fusca", "Chevette", "Kia", "Fusca" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("TrafegoCidade").AddComponent<TrafegoCidade>();
        }

        void Awake() { Instancia = this; }

        /// <param name="continuar">true: o piso mais perto de <paramref name="padrao"/> (altura do ponto anterior da faixa) — numa rua
        /// que passa por baixo de um viaduto o mais alto era o tabuleiro de cima (08/10/2026); false: o mais alto.</param>
        static float AlturaChao(float x, float z, float padrao, bool continuar = false)
        {
            var hs = Physics.RaycastAll(new Vector3(x, 200f, z), Vector3.down, 400f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = float.MinValue, dmin = float.MaxValue;
            foreach (var h in hs)
            {
                if (h.collider.attachedRigidbody != null) continue; if (h.normal.y < 0.7f || h.point.y >= 40f) continue;
                if (continuar) { float d = Mathf.Abs(h.point.y - padrao); if (d < dmin) { dmin = d; melhor = h.point.y; } }
                else if (h.point.y > melhor) melhor = h.point.y;
            }
            return melhor > float.MinValue ? melhor : padrao;
        }

        static Trecho Montar(float[][] pts, int id, bool conexao)
        {
            var t = new Trecho { id = id, conexao = conexao, p = new Vector3[pts.Length], s = new float[pts.Length] };
            for (int i = 0; i < pts.Length; i++) t.p[i] = new Vector3(pts[i][0], 0f, pts[i][1]);
            return t;
        }

        void Start()
        {
            var ta = Resources.Load<TextAsset>("Trafego/rede_trafego");
            if (ta == null) { Debug.LogWarning("[Trafego] sem rede_trafego"); return; }
            var R = Newtonsoft.Json.JsonConvert.DeserializeObject<RedeJ>(ta.text);
            var porId = new Dictionary<int, Trecho>();
            Physics.SyncTransforms();
            foreach (var n in R.nos) { nos[n.id] = new Vector3(n.p[0], 0f, n.p[1]); raioNo[n.id] = n.raio; }
            foreach (var f in R.faixas)
            {
                var t = Montar(f.pts, f.id, false); t.classe = f.classe; t.vmax = f.vmax; t.noFim = f.no_fim ?? -1; t.pare = f.pare; t.grupo = f.grupo; t.preferencia = f.preferencia;
                faixas.Add(t); porId[f.id] = t;
            }
            foreach (var c in R.conexoes)
            {
                if (!porId.TryGetValue(c.de, out var de) || !porId.TryGetValue(c.para, out var para)) continue;
                var t = Montar(c.pts, 100000 + conexoes.Count, true); t.tipo = c.tipo; t.classe = para.classe; t.noFim = -1;
                t.saidas.Add(para); de.saidas.Add(t); conexoes.Add(t);
            }
            // altura de cada ponto pelo asfalto (uma vez) e comprimentos
            foreach (var t in faixas) Medir(t);
            foreach (var t in conexoes)
            {
                Medir(t);
                // curva: raio ≈ comprimento / ângulo; v = √(a_lat · R)
                var d0 = t.p[1] - t.p[0]; var d1 = t.p[t.p.Length - 1] - t.p[t.p.Length - 2]; d0.y = d1.y = 0f;
                float ang = Vector3.Angle(d0, d1) * Mathf.Deg2Rad;
                float raio = ang > 0.05f ? t.L / ang : 999f;
                t.vmax = Mathf.Clamp(Mathf.Sqrt(ALateral * raio), 3.5f, t.saidas.Count > 0 ? t.saidas[0].vmax : 11f);
                if (t.tipo == "rot") t.vmax = Mathf.Min(t.vmax, 7f);
            }
            gameObject.AddComponent<Semaforos>().Carregar(R.nos, R.postes);
            TirarEstacionadosDasFaixas();
            EncostarNoMeioFio();
            ColisaoEstacionados();
            Povoar();
        }

        static void Medir(Trecho t)
        {
            // 08/10/2026: faixa reta vinha só com as 2 pontas; em rampa (paredão da Laje Nova) a altura interpolada em linha reta
            // passava até 1,6 m por cima ou 0,9 m por dentro do tabuleiro curvo. Pontos a cada 3 m antes de medir o chão.
            var dens = new List<Vector3> { t.p[0] };
            for (int i = 1; i < t.p.Length; i++)
            {
                var a = t.p[i - 1]; var b = t.p[i]; int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 3f));
                for (int k = 1; k <= n; k++) dens.Add(Vector3.Lerp(a, b, k / (float)n));
            }
            if (dens.Count != t.p.Length) { t.p = dens.ToArray(); t.s = new float[t.p.Length]; }
            for (int i = 0; i < t.p.Length; i++) t.p[i].y = AlturaChao(t.p[i].x, t.p[i].z, i > 0 ? t.p[i - 1].y : 0.05f, i > 0);
            for (int i = 1; i < t.p.Length; i++) t.s[i] = t.s[i - 1] + Vector3.Distance(t.p[i - 1], t.p[i]);
            t.L = t.s[t.p.Length - 1];
        }

        void Povoar()
        {
            var rnd = new System.Random(17);
            float total = 0f; foreach (var f in faixas) total += f.L;
            var postos = new List<Vector3>();
            int criados = 0, tent = 0;
            while (criados < Quantidade && tent++ < Quantidade * 40)
            {
                // faixa sorteada pelo comprimento
                float x = (float)rnd.NextDouble() * total; Trecho f = faixas[0];
                foreach (var g in faixas) { if (x < g.L) { f = g; break; } x -= g.L; }
                if (f.L < 25f) continue;
                bool onibus = criados % 8 == 0 && (f.classe == "avenida" || f.classe == "coletora" || f.classe == "coletora2");
                string modelo = onibus ? "Onibus" : Carros[criados % Carros.Length];
                float s0 = 6f + (float)rnd.NextDouble() * (f.L - 12f);
                var pos = f.Ponto(s0);
                bool perto = false; foreach (var q in postos) if ((q - pos).sqrMagnitude < 14f * 14f) { perto = true; break; }
                if (perto) continue;
                // 09/10/2026: nunca nasce dentro de algo parado na faixa (carro estacionado, objeto)
                var dirF = f.Ponto(Mathf.Min(f.L, s0 + 1f)) - f.Ponto(Mathf.Max(0f, s0 - 1f)); dirF.y = 0f;
                if (dirF.sqrMagnitude > 1e-6f && Physics.CheckBox(pos + Vector3.up * 0.95f, new Vector3(1.4f, 0.6f, onibus ? 7f : 3f), Quaternion.LookRotation(dirF.normalized), Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                var pf = Resources.Load<GameObject>("Trafego/Veiculos/" + modelo); if (pf == null) continue;
                var go = Instantiate(pf, transform); go.name = $"Trafego_{modelo}_{criados:00}";
                var m = go.AddComponent<Motorista>(); m.Configurar(this, f, s0, onibus, rnd.Next());
                motoristas.Add(m); postos.Add(pos); criados++;
#if GENIES_SDK
                if (MotoristaVeiculo.Tem(modelo)) go.AddComponent<MotoristaVeiculo>().Configurar(m, modelo);
#endif
            }
            Debug.Log($"[Trafego] {criados} veículos circulando em {faixas.Count} faixas e {conexoes.Count} conversões");
        }

        /// <summary>Carros estacionados (PovoarCidade) em cima de uma faixa de rolamento atrapalham o trânsito: saem.</summary>
        void TirarEstacionadosDasFaixas()
        {
            var pov = GameObject.Find("PovoamentoCidade"); if (pov == null) return;
            int n = 0;
            foreach (Transform c in pov.GetComponentsInChildren<Transform>(true))
            {
                if (c == null || !c.name.StartsWith("carro_")) continue;
                bool fora = false;
                var q = new Vector2(c.position.x, c.position.z);
                foreach (var f in faixas.Concat(conexoes))
                {
                    for (int i = 1; i < f.p.Length && !fora; i++)
                    {
                        var a = new Vector2(f.p[i - 1].x, f.p[i - 1].z); var b = new Vector2(f.p[i].x, f.p[i].z); var ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                        if ((a + ab * t - q).sqrMagnitude < 2.6f * 2.6f) fora = true;
                    }
                    if (fora) break;
                }
                if (fora) { Destroy(c.gameObject); n++; }
            }
            if (n > 0) Debug.Log($"[Trafego] {n} carros estacionados tirados de cima das faixas");
        }

        /// <summary>
        /// 11/10/2026 (Eduardo: "pode"): os 6 carros parados de ModelosCenario estavam no MEIO da faixa (0–0,5 m do eixo) — o trânsito
        /// precisava de ~2 m de desvio e um ônibus esperando a contramão travava a rua do começo do jogo. Cada um vai para a direita da
        /// faixa mais perto, alinhado com ela, com o lado a 35 cm da guia (como se estaciona), na mesma altura.
        /// </summary>
        void EncostarNoMeioFio()
        {
            var raiz = GameObject.Find("ModelosCenario"); if (raiz == null) return;
            int n = 0;
            foreach (Transform c in raiz.transform)
            {
                if (!c.name.StartsWith("carro_")) continue;
                var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                // faixa mais perto do centro do carro
                var q = b.center; float melhor = float.MaxValue; Vector3 pl = q, dir = Vector3.forward;
                foreach (var f in faixas)
                    for (int i = 1; i < f.p.Length; i++)
                    {
                        var a = f.p[i - 1]; var ab = f.p[i] - a; ab.y = 0f; if (ab.sqrMagnitude < 1e-6f) continue;
                        float t = Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude);
                        var pp = a + ab * t; var d = q - pp; d.y = 0f;
                        if (d.sqrMagnitude < melhor) { melhor = d.sqrMagnitude; pl = pp; dir = ab.normalized; }
                    }
                if (melhor > 4f * 4f) continue;
                var direita = new Vector3(dir.z, 0f, -dir.x);
                // guia: primeiro chão mais alto que o asfalto à direita da faixa
                float guia = -1f;
                for (float x = 0f; x <= 6f; x += 0.1f)
                {
                    // 11/10/2026: só chão plano 8–40 cm acima do asfalto é guia (a pedra de uma casa acima da rua contava e empurrou o Fusca
                    // 1,2 m para o lado errado)
                    var o = pl + direita * x + Vector3.up * 3f; bool achou = false;
                    foreach (var h in Physics.RaycastAll(o, Vector3.down, 6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                        if (h.collider.attachedRigidbody == null && !h.collider.transform.IsChildOf(raiz.transform) && h.normal.y > 0.9f
                            && h.point.y > pl.y + 0.08f && h.point.y < pl.y + 0.4f) { achou = true; break; }
                    if (achou) { guia = x; break; }
                }
                if (guia < 0f) continue;
                // eixo comprido do carro → direção da faixa (o sentido mais perto do atual)
                var longo = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
                var localLongo = c.InverseTransformDirection(longo); var mundoLongo = c.TransformDirection(localLongo); mundoLongo.y = 0f;
                float meiaL = Mathf.Min(b.extents.x, b.extents.z);
                if (Vector3.Dot(mundoLongo, dir) < 0f) dir = -dir;
                float giro = Vector3.SignedAngle(mundoLongo, dir, Vector3.up);
                var centroNovo = pl + direita * (guia - 0.35f - meiaL); centroNovo.y = q.y;
                c.RotateAround(q, Vector3.up, giro);
                c.position += centroNovo - q;
                n++;
            }
            if (n > 0) Debug.Log($"[Trafego] {n} carros parados encostados no meio-fio");
        }

        /// <summary>
        /// 09/10/2026: os carros parados da rua (ModelosCenario/carro_* e os estacionados do PovoarCidade) não tinham colisor
        /// nenhum — o trânsito, o jogador e os moradores passavam por dentro. Cada peça (lataria, rodas, vidros, para-choques) ganha
        /// uma casca convexa da própria malha: a colisão segue o formato real do carro, não uma caixa.
        /// </summary>
        void ColisaoEstacionados()
        {
            int pecas = 0, carros = 0;
            foreach (var nome in new[] { "ModelosCenario", "PovoamentoCidade" })
            {
                var raiz = GameObject.Find(nome); if (raiz == null) continue;
                foreach (Transform c in raiz.GetComponentsInChildren<Transform>(true))
                {
                    if (c == null || !c.name.StartsWith("carro_") || c.GetComponentInChildren<Collider>() != null) continue;
                    int antes = pecas;
                    foreach (var mf in c.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var m = mf.sharedMesh; if (m == null || !m.isReadable) continue;
                        var b = mf.GetComponent<Renderer>() is Renderer r ? r.bounds : new Bounds(mf.transform.position, Vector3.zero);
                        if (b.size.x + b.size.y + b.size.z < 0.3f) continue;          // parafuso, emblema: não muda o contorno
                        var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = m;
                        pecas++;
                    }
                    if (pecas > antes) carros++;
                }
            }
            if (carros > 0) Debug.Log($"[Trafego] colisão no formato real em {carros} carros parados ({pecas} peças)");
        }
    }

    /// <summary>Dirige um veículo pela rede de faixas (ver TrafegoCidade).</summary>
    public class Motorista : MonoBehaviour
    {
        TrafegoCidade rede;
        /// <summary>Caminho à frente: o trecho atual e os próximos já escolhidos.</summary>
        readonly List<TrafegoCidade.Trecho> plano = new List<TrafegoCidade.Trecho>();
        public float s, v;
        float meioEntreEixos = 1.2f, meioComprimento = 2f, meiaLargura = 0.9f;
        bool onibus; System.Random rnd;
        int noLiberado = -1; float parado;
        static readonly int MascaraGente = (1 << Tri.CamadaMoradores) | (1 << Tri.CamadaJogador);
        public TrafegoCidade.Trecho Atual => plano.Count > 0 ? plano[0] : null;
        /// <summary>Posição e eixos do veículo (guardados no Posicionar: ler o transform de 200 carros por carro custava caro).</summary>
        [System.NonSerialized] public Vector3 pos, frenteV = Vector3.forward, direitaV = Vector3.right;
        readonly List<Motorista> viz = new List<Motorista>(), vizA = new List<Motorista>();
        float alvoG, aG = TrafegoCidade.AFreio; int idLod;
        /// <summary>Quanto subir a origem para a base do pneu ficar no asfalto (m).</summary>
        float alturaRoda;

        // ---- 09/10/2026: desviar do que está parado, prever pedestres, nunca entrar em outro carro
        /// <summary>Deslocamento lateral do eixo dianteiro em relação ao eixo da faixa (m, + = esquerda).</summary>
        [System.NonSerialized] public float desvio;
        float desvioAlvo, sAbs, proxVarredura, proxGente, bloqueioAbs = float.MaxValue, limGente = float.MaxValue, gapGente = float.MaxValue, travaAte = float.MinValue;
        float tReacao, perigoDesde = -1f, ultimoPerigo = -99f, re, proxRe, latMax = 1.3f;
        bool emergencia;
        /// <summary>Carro do trânsito que impediu o último passo (Bate).</summary>
        Motorista barrado;
        float recuoEspera;
        BoxCollider bc;
        /// <summary>Por onde o eixo dianteiro passou: (distância andada, desvio) — o traseiro segue o mesmo traço (bicicleta).</summary>
        readonly List<Vector2> rastro = new List<Vector2>();
        static readonly Collider[] bufObst = new Collider[16], bufGente = new Collider[24];
        /// <summary>Amostragem do corredor (m), base e altura da caixa de busca acima do asfalto (a guia tem 13–20 cm: não conta).</summary>
        const float PASSO = 2f, BASE_CAIXA = 0.35f, ALT_CAIXA = 1.2f, MEIO_CAIXA = 1.1f;
        /// <summary>Até onde contorna para a esquerda (≈ uma faixa) e para a direita (só ajeitar dentro da própria).</summary>
        const float ESQ_MAX = 4.5f, DIR_MAX = 1.5f;
        /// <summary>Velocidade máxima contornando algo parado (≈ 25 km/h).</summary>
        const float V_CONTORNO = 7f;

        public void Configurar(TrafegoCidade r, TrafegoCidade.Trecho f, float s0, bool eOnibus, int semente)
        {
            rede = r; onibus = eOnibus; rnd = new System.Random(semente); idLod = semente & 3;
            // tempo de percepção e reação de um motorista atento: 0,7–1,2 s (cada um o seu)
            tReacao = 0.7f + (float)rnd.NextDouble() * 0.5f;
            plano.Add(f); s = s0; v = Mathf.Min(f.vmax, 6f);
            var vr = GetComponent<VeiculoRodas>();
            if (vr != null && vr.rodas != null && vr.rodas.Length > 0)
            {
                float zmin = float.MaxValue, zmax = float.MinValue;
                foreach (var w in vr.rodas) { var l = transform.InverseTransformPoint(w.roda.position); zmin = Mathf.Min(zmin, l.z); zmax = Mathf.Max(zmax, l.z); }
                meioEntreEixos = (zmax - zmin) / 2f;
            }
            var bc = GetComponent<BoxCollider>();
            if (bc != null) { meioComprimento = bc.size.z / 2f; meiaLargura = bc.size.x / 2f; }
            // 08/10/2026 (Eduardo: "nada pode entrar no chão"): as rodas ficavam 4–13 cm dentro do asfalto — a origem dos modelos
            // não é a base do pneu. Mede, com o carro ainda na pose do modelo, quanto o ponto mais baixo das rodas fica abaixo da
            // origem e sobe isso ao posicionar (a altura da faixa é o topo do asfalto).
            float baixo = float.MaxValue;
            foreach (var rr in GetComponentsInChildren<Renderer>(true))
            {
                var nm = rr.name.ToLowerInvariant();
                if (nm.Contains("roda") || nm.Contains("wheel") || nm.Contains("pneu") || nm.Contains("tire")) baixo = Mathf.Min(baixo, rr.bounds.min.y - transform.position.y);
            }
            if (baixo == float.MaxValue) foreach (var rr in GetComponentsInChildren<Renderer>(true)) baixo = Mathf.Min(baixo, rr.bounds.min.y - transform.position.y);
            alturaRoda = baixo < 0.5f && baixo > -1f ? -baixo : 0f;
            Planejar(120f);
            Posicionar(true);
        }

        TrafegoCidade.Trecho Escolher(TrafegoCidade.Trecho t)
        {
            if (t.saidas.Count == 0) return null;
            if (t.conexao) return t.saidas[0];
            // pesos: reto 4, direita 2, esquerda 2, rotatória 3, retorno só se não houver outra
            float tot = 0f; var w = new float[t.saidas.Count];
            for (int i = 0; i < w.Length; i++)
            {
                var c = t.saidas[i];
                float p = c.tipo == "reto" ? 4f : c.tipo == "rot" ? 3f : c.tipo == "retorno" ? 0.001f : 2f;
                var destino = c.saidas.Count > 0 ? c.saidas[0] : null;
                if (onibus && destino != null && destino.classe != "avenida" && destino.classe != "coletora" && destino.classe != "coletora2") p *= 0.02f;   // ônibus fica nas vias largas
                if (onibus && c.tipo == "rot") p *= 0.02f;   // 11/10/2026: ônibus de 12 m embolava no anel pequeno — segue reto (se houver outra saída)
                if (destino != null && destino.saidas.Count == 0) p *= 0.01f;
                w[i] = p; tot += p;
            }
            float x = (float)rnd.NextDouble() * tot;
            for (int i = 0; i < w.Length; i++) { if (x < w[i]) return t.saidas[i]; x -= w[i]; }
            return t.saidas[w.Length - 1];
        }

        void Planejar(float ate)
        {
            float soma = plano[0].L - s;
            for (int i = 1; i < plano.Count; i++) soma += plano[i].L;
            while (soma < ate)
            {
                var n = Escolher(plano[plano.Count - 1]); if (n == null) break;
                plano.Add(n); soma += n.L;
            }
        }

        /// <summary>Ponto a d metros do início do trecho atual (pode passar para os próximos).</summary>
        Vector3 Ponto(float d)
        {
            if (d < 0f) { var t0 = plano[0]; var a = t0.Ponto(0f); var b = t0.Ponto(1f); return a + (a - b).normalized * (-d); }
            for (int i = 0; i < plano.Count; i++)
            {
                if (d <= plano[i].L || i == plano.Count - 1) return plano[i].Ponto(d);
                d -= plano[i].L;
            }
            return plano[0].Ponto(0f);
        }

        /// <summary>Esquerda da faixa no ponto d (horizontal, unitária).</summary>
        Vector3 Esquerda(float d)
        {
            var f = Ponto(d + 1f) - Ponto(d - 1f); f.y = 0f;
            if (f.sqrMagnitude < 1e-6f) return -direitaV;
            f.Normalize(); return new Vector3(-f.z, 0f, f.x);
        }

        /// <summary>Ponto da faixa a d m, deslocado off m para a esquerda.</summary>
        Vector3 PontoD(float d, float off) => off == 0f ? Ponto(d) : Ponto(d) + Esquerda(d) * off;

        void Update()
        {
            if (plano.Count == 0) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            // longe da câmera: decide a cada 3 quadros; nos outros só anda com a última decisão (o movimento continua a cada quadro)
            bool longe = (pos - TrafegoCidade.Olho).sqrMagnitude > TrafegoCidade.LONGE * TrafegoCidade.LONGE;
            if (longe && (TrafegoCidade.Quadro + idLod) % 3 != 0)
            {
                v = Mathf.MoveTowards(v, Mathf.Max(0f, alvoG), aG * dt);
                Andar(dt, longe);
                return;
            }
            Planejar(v * v / (2f * TrafegoCidade.AFreio) + 60f);
            float olhar = v * v / (2f * TrafegoCidade.AFreio) + meioComprimento + 4f;
            // velocidade-alvo: limite dos trechos à frente, com espaço para frear até eles
            float alvo = plano[0].vmax, acum = plano[0].L - s;
            for (int i = 1; i < plano.Count && acum < olhar + 20f; i++) { alvo = Mathf.Min(alvo, Mathf.Sqrt(plano[i].vmax * plano[i].vmax + 2f * TrafegoCidade.AFreio * Mathf.Max(0f, acum - meioComprimento))); acum += plano[i].L; }
            alvo = Mathf.Min(alvo, Regras(olhar));
            // veículo à frente (mesmo sentido, ou atravessando bem na frente)
            float lim = float.MaxValue;
            rede.Vizinhos(pos, viz);
            // 11/10/2026: carro sólido (previsão de cruzamento, trava, ré) só NA VISTA da câmera (≤ 120 m). Fora dela o trânsito original,
            // que nunca engarrafa (medido: original 5–18 parados de 200 em 5 min; sólido em todo lugar passava de 100, nós a 450 m)
            bool ver = Visivel();
            bool noFora = parado > 15f && !ver;
            foreach (var o in viz)
            {
                if (o == this) continue;
                // 11/10/2026: nó parado há mais de 15 s fora da vista (anel de rotatória cheio, cada um esperando o da frente): desfaz
                if (noFora && o.parado > 15f && !o.Visivel()) continue;
                // fora da vista, parado há mais de 30 s (fila que nunca acha brecha num cruzamento cheio): segue — ninguém vê
                if (!ver && parado > 30f && !o.Visivel()) continue;
                // desempate (08/10/2026: ônibus reto x carro virando, os dois parados no meio de um cruzamento sem semáforo, cada um
                // esperando o outro, e uma fila de 36 atrás; também na boca do cruzamento, nas faixas): os dois parados há mais de 3 s, perto
                // um do outro — o de id maior segue (ignora o outro no planejamento; mesmo assim nunca entra nele: ver Bate) e o de id
                // menor continua esperando e, se for preciso, dá ré (Re)
                if (parado > 3f && o.parado > 3f && GetInstanceID() > o.GetInstanceID()
                    && (o.pos - pos).sqrMagnitude < 12f * 12f && Vector3.Dot(o.frenteV, frenteV) < 0.7f) continue;   // só trajetórias que se cruzam (fila normal não)
                // no mesmo caminho (trecho do meu plano): distância pelo trajeto — em curva (anel da rotatória) o carro da frente
                // fica de lado na reta e o teste geométrico não o via (batida por trás)
                var oa = o.Atual; float pelo = -1f;
                // 09/10/2026: um dos dois contornando (desvio lateral diferente, em outra "faixa"): não é fila no mesmo caminho — passa ao
                // lado (antes o que ultrapassava parava atrás do que esperava, e este esperava aquele: travavam os dois)
                bool ladoALado = Mathf.Abs(o.desvio - desvio) > meiaLargura + o.meiaLargura + 0.2f;
                if (oa != null && !ladoALado) { float ac2 = -s; for (int k = 0; k < plano.Count && ac2 < 60f; k++) { if (plano[k] == oa) { pelo = ac2 + o.s; break; } ac2 += plano[k].L; } }
                // colados (entraram juntos na mesma faixa): quem está atrás espera o da frente abrir espaço (09/10/2026: antes o de id
                // maior "ignorava" o outro e passava por dentro dele)
                if (oa != null && pelo != -1f && Mathf.Abs(pelo) < meioComprimento + o.meioComprimento)
                {
                    if (ver || o.Visivel()) { if (pelo > 0f || (pelo == 0f && GetInstanceID() < o.GetInstanceID())) lim = 0f; }
                    else if (GetInstanceID() < o.GetInstanceID()) lim = 0f;                     // fora da vista: regra original
                    continue;
                }
                if (pelo > 0f && pelo < 60f)
                {
                    float folga2 = pelo - meioComprimento - o.meioComprimento - (3f + 1.2f * v);
                    lim = Mathf.Min(lim, Mathf.Sqrt(Mathf.Max(0f, o.v * o.v + 2f * TrafegoCidade.AFreio * Mathf.Max(0f, folga2))));
                    continue;
                }
                var d = o.pos - pos; d.y = 0f;
                float frente = Vector3.Dot(d, frenteV);
                float lado = Mathf.Abs(Vector3.Dot(d, direitaV));
                bool mesmoSentido = Vector3.Dot(o.frenteV, frenteV) > 0.3f;
                // um dentro do outro pela geometria (mesmo sentido): quem está atrás espera
                if (mesmoSentido && Mathf.Abs(frente) < meioComprimento + o.meioComprimento && lado < meiaLargura + o.meiaLargura)
                {
                    if (ver || o.Visivel()) { if (frente > 0f || (frente == 0f && GetInstanceID() < o.GetInstanceID())) lim = 0f; }
                    else if (GetInstanceID() < o.GetInstanceID()) lim = 0f;                      // fora da vista: regra original
                    continue;
                }
                if (frente <= 0f || frente > 45f) continue;
                if (ladoALado && mesmoSentido && lado > meiaLargura + o.meiaLargura + 0.1f) continue;      // passando ao lado
                if (mesmoSentido ? lado > (frente < 7f ? 2.4f : 1.5f) : (lado > meiaLargura + o.meiaLargura + 0.6f || frente > 12f)) continue;
                float folga = frente - meioComprimento - o.meioComprimento - (mesmoSentido ? 3f + 1.2f * v : 2f);
                float vo = mesmoSentido ? o.v : 0f;
                lim = Mathf.Min(lim, Mathf.Sqrt(Mathf.Max(0f, vo * vo + 2f * TrafegoCidade.AFreio * Mathf.Max(0f, folga))));
            }
            alvo = Mathf.Min(alvo, lim);
            if (ver) alvo = Mathf.Min(alvo, Cruzamento());
            // o que está parado na faixa (carro estacionado, objeto, bike largada, gente parada): contorna ou para atrás
            if (Time.time >= proxVarredura) { Varrer(); proxVarredura = Time.time + (longe ? 1f : 0.15f) + 0.03f * idLod; }
            if (bloqueioAbs < float.MaxValue)
                alvo = Mathf.Min(alvo, Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, bloqueioAbs - sAbs - (MEIO_CAIXA - 0.2f) - 1.5f - recuoEspera - meioComprimento)));
            if (Mathf.Abs(desvio) > 0.6f || Mathf.Abs(desvioAlvo - desvio) > 0.3f) alvo = Mathf.Min(alvo, emergencia ? float.MaxValue : V_CONTORNO);
            // pedestres e jogador (previsão + tempo de reação + desvio de emergência)
            if (!longe && Time.time >= proxGente) { limGente = Gente(); proxGente = Time.time + 0.08f; }
            else if (longe) limGente = float.MaxValue;
            alvo = Mathf.Min(alvo, limGente);
            // freada: normal, ou de emergência quando a normal não basta para parar antes do perigo
            float a = alvo > v ? TrafegoCidade.ALong : TrafegoCidade.AFreio;
            if (alvo < v && limGente < v) a = Mathf.Clamp(v * v / (2f * Mathf.Max(0.05f, gapGente)), TrafegoCidade.AFreio, TrafegoCidade.AEmerg);
            if (alvo < v && bloqueioAbs < float.MaxValue)
            {
                float gap = bloqueioAbs - sAbs - MEIO_CAIXA - meioComprimento;
                if (gap > 0.1f && v * v / (2f * gap) > TrafegoCidade.AFreio) a = Mathf.Min(TrafegoCidade.AEmerg, v * v / (2f * gap));
            }
            v = Mathf.MoveTowards(v, Mathf.Max(0f, alvo), a * dt);
            alvoG = alvo; aG = a;
            Re(dt);
            Andar(dt, longe);
        }

        // ------------------------------------------------------------------ o que está parado na faixa

        /// <summary>Algo parado no corpo do carro com o centro a d m da faixa e desvio off (cenário, carro estacionado, bike largada,
        /// pessoa parada). Carros do trânsito não contam (são tratados pela distância de seguimento); a guia da calçada fica abaixo.</summary>
        bool Ocupado(float d, float off, float folgaLado)
        {
            var c = PontoD(d, off);
            var f = Ponto(d + 1f) - Ponto(d - 1f); f.y = 0f; if (f.sqrMagnitude < 1e-6f) f = frenteV;
            var rot = Quaternion.LookRotation(f.normalized, Vector3.up);
            var meia = new Vector3(meiaLargura + folgaLado, ALT_CAIXA / 2f, MEIO_CAIXA);
            var centro = c + Vector3.up * (BASE_CAIXA + ALT_CAIXA / 2f);
            int n = Physics.OverlapBoxNonAlloc(centro, meia, bufObst, rot, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var k = bufObst[i]; var rb = k.attachedRigidbody;
                if (rb != null && rb.GetComponent<Motorista>() != null) continue;
                var bike = k.GetComponentInParent<Bicicleta>(); if (bike != null && bike.Montada) continue;   // bike andando: é gente
                if (Mathf.Abs(off) < 0.3f && DoMapa(k)) continue;
                return true;
            }
            // gente parada no meio da rua conta como obstáculo (contorna devagar, com folga); quem anda é previsto em Gente()
            meia.x += 0.3f;
            n = Physics.OverlapBoxNonAlloc(centro, meia, bufObst, rot, MascaraGente, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (bufObst[i].GetComponentInParent<Motorista>() == null && VelocidadeDe(bufObst[i]).sqrMagnitude < 0.35f * 0.35f) return true;
            return false;
        }

        /// <summary>
        /// Estrutura fixa do mapa (asfalto, calçada, guarda-corpo, escadaria). 10/10/2026: na própria faixa ela não é obstáculo — as faixas
        /// foram traçadas dentro do asfalto, mas em 3 pontos (viaduto e rampa da Laje Nova, escadaria leste) o guarda-corpo encosta na
        /// caixa do carro e todos paravam ali para sempre; em rampa a caixa encostava no próprio asfalto. Fora da faixa (contornando) conta.
        /// </summary>
        static bool DoMapa(Collider k) => k.transform.root.name == "ReeloCityBairros";

        /// <summary>Asfalto (sem degrau) sob as duas bordas do carro deslocado off: não sobe na calçada nem no canteiro, não sai do viaduto.</summary>
        bool Pista(float d, float off)
        {
            var c = Ponto(d); var esq = Esquerda(d);
            for (int k = -1; k <= 1; k += 2)
            {
                var p = c + esq * (off + k * (meiaLargura + 0.15f));
                int n = Physics.RaycastNonAlloc(new Vector3(p.x, c.y + 0.8f, p.z), Vector3.down, raios, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                float dmin = float.MaxValue;
                for (int i = 0; i < n; i++) { var h = raios[i]; if (h.collider.attachedRigidbody != null || h.normal.y < 0.9f) continue; dmin = Mathf.Min(dmin, Mathf.Abs(h.point.y - c.y)); }
                if (dmin > 0.09f) return false;
            }
            return true;
        }

        /// <summary>Desvio do traço que leva de <see cref="desvio"/> até alvo: o carro só anda de lado andando para a frente
        /// (esterço ≤ ~20°: 2,5 m para cada metro de lado, e não mais que latMax m/s de lado).</summary>
        float DesvioEm(float d, float alvo)
        {
            float delta = alvo - desvio; if (Mathf.Abs(delta) < 1e-3f) return alvo;
            float trans = Mathf.Abs(delta) * Mathf.Max(2.5f, Mathf.Max(v, 2f) / latMax);
            return desvio + delta * Mathf.Clamp01((d - (s + meioEntreEixos)) / trans);
        }

        /// <summary>
        /// Algum carro do trânsito (parado ou devagar) no traço que leva até alvo? Só para trocar de "faixa" — voltando do contorno ou
        /// saindo para ultrapassar (09/10/2026: o ônibus voltou para a faixa em cima de um Fusca que esperava atrás do estacionado).
        /// </summary>
        bool CarroNoTraco(float d0, float d1, float alvo)
        {
            rede.Vizinhos(pos, vizA);
            for (float d = d0 - meioComprimento - meioEntreEixos; d <= d1; d += PASSO)
            {
                float off = DesvioEm(d, alvo);
                var p = PontoD(d, off); var f3 = Ponto(d + 1f) - Ponto(d - 1f); var f = new Vector2(f3.x, f3.z);
                if (f.sqrMagnitude < 1e-6f) continue; f.Normalize();
                foreach (var o in vizA)
                {
                    if (o == this || (o.pos - p).sqrMagnitude > 20f * 20f) continue;
                    // 11/10/2026: quem vem atrás de mim no mesmo sentido me segue, não está no caminho (o Kia não contornava o caminhão
                    // estacionado por causa do ônibus atrás dele: 272 s parado)
                    if (Vector3.Dot(o.pos - pos, frenteV) + o.meioComprimento < 0f) continue;   // a frente dele está atrás do meu meio: ele que espere
                    // quem anda é tratado pela brecha (Conflito); aqui só parado/lento (fluxo contínuo na faixa ao lado travava para sempre)
                    if (o.v > 1f) continue;
                    // onde ele estará quando eu chegar nessa amostra
                    float tt = Mathf.Max(0f, d - s) / Mathf.Max(v, 2f);
                    var po = o.pos + o.frenteV * (o.v * Mathf.Min(tt, 3f));
                    if (Sobrepoe(new Vector2(p.x, p.z), f, meiaLargura + 0.3f, MEIO_CAIXA + 0.3f, new Vector2(po.x, po.z), new Vector2(o.frenteV.x, o.frenteV.z).normalized, o.meiaLargura, o.meioComprimento) > 0f) return true;
                }
            }
            return false;
        }

        /// <summary>Primeira amostra (distância pela faixa) bloqueada no traço até alvo, de d0 a d1; MaxValue se livre.</summary>
        float Bloqueio(float d0, float d1, float alvo, float folga)
        {
            for (float d = d0; d <= d1; d += PASSO)
            {
                float off = DesvioEm(d, alvo);
                if (Ocupado(d, off, folga)) return d;
                if (Mathf.Abs(off) > 0.3f && !Pista(d, off)) return d;
            }
            return float.MaxValue;
        }

        /// <summary>
        /// Olha a faixa à frente (distância de frenagem + 16 m): se algo parado ocupa o caminho, escolhe por onde passar — o menor
        /// desvio livre, primeiro pela esquerda (como se ultrapassa no Brasil), depois um ajuste para a direita; invadindo outra faixa,
        /// só se não vier ninguém (<see cref="Conflito"/>). Sem passagem: para atrás (bloqueioAbs). Volta para a faixa quando ela está
        /// livre e a traseira já passou.
        /// </summary>
        void Varrer()
        {
            float alcance = Mathf.Max(20f, v * v / (2f * TrafegoCidade.AFreio) + meioComprimento + 16f);
            float ini = s + meioEntreEixos + 0.5f, fim = s + alcance;
            float melhorAlvo = desvioAlvo, melhorB = -1f, cEspera = 0f;
            bool travado = sAbs < travaAte;                                   // desvio de emergência em curso: não volta ainda
            // 11/10/2026: a contramão só precisa estar livre pelo tempo de passar o obstáculo (onde ele acaba + o carro + folga), não por
            // tudo o que o motorista enxerga — antes exigia ~150 m livres e a fila atrás do caminhão parado nunca andava
            float ateConf = fim, b0 = Bloqueio(ini, fim, 0f, 0.3f);
            if (b0 < float.MaxValue)
            {
                float fo = b0; while (fo < b0 + 30f && Ocupado(fo, 0f, 0.3f)) fo += PASSO;
                ateConf = Mathf.Min(fim, fo + meioComprimento + 3f);
            }
            // candidatos: faixa (0), o desvio atual, depois a esquerda e a direita em passos de 0,5 m
            for (int i = 0; i < 2 + 9 + 3; i++)
            {
                float c = i == 0 ? 0f : i == 1 ? desvioAlvo : i < 11 ? 0.5f * (i - 1) : -0.5f * (i - 10);
                if (i == 0 && travado) continue;
                if (i == 1 && desvioAlvo == 0f) continue;
                if (i > 1 && Mathf.Abs(c - desvioAlvo) < 0.01f) continue;
                if (c > ESQ_MAX || c < -DIR_MAX) continue;
                float b = Bloqueio(ini, fim, c, 0.3f);
                bool jaNaManobra = Mathf.Abs(desvio) > 1f && Mathf.Sign(desvio) == Mathf.Sign(c) && Mathf.Abs(c) >= Mathf.Abs(desvio) - 0.3f;   // começou: termina
                bool vem = b == float.MaxValue && !jaNaManobra && Conflito(c, ateConf);
                if (vem && cEspera == 0f) cEspera = Mathf.Abs(c - desvio);
                bool livre = b == float.MaxValue && !vem && (Mathf.Abs(c - desvio) < 0.3f || !CarroNoTraco(ini, fim, c));
                if (livre) { melhorAlvo = c; melhorB = float.MaxValue; break; }
                if (b != float.MaxValue && b > melhorB && (i <= 1)) { melhorB = b; melhorAlvo = c; }
            }
            // sem caminho livre: fica onde está (na faixa ou no desvio atual) e para antes do que bloqueia
            desvioAlvo = melhorAlvo;
            // esperando a contramão abrir para contornar: para mais atrás, com espaço para esterçar depois (≈ 2,5 m por metro de lado)
            recuoEspera = melhorB == float.MaxValue ? 0f : 2.5f * Mathf.Max(cEspera, 2f);
            if (melhorB == float.MaxValue) bloqueioAbs = float.MaxValue;
            else
            {
                float b = Bloqueio(ini, fim, desvioAlvo, 0.3f);
                bloqueioAbs = b == float.MaxValue ? float.MaxValue : sAbs + (b - s);
            }
            if (!emergencia) latMax = 1.3f;
        }

        /// <summary>
        /// Quem vem pela outra faixa (contramão ou mesmo sentido) no trecho que o desvio ocupa fora da minha faixa, até "ate":
        /// a contramão precisa estar longe o bastante para eu passar o obstáculo e voltar antes de ela chegar.
        /// </summary>
        bool Conflito(float alvo, float ate)
        {
            if (Mathf.Abs(alvo) < 0.6f) return false;
            var esq = -direitaV;
            float lo = alvo > 0f ? 1.0f : alvo - meiaLargura - 0.6f, hi = alvo > 0f ? alvo + meiaLargura + 0.6f : -1.0f;
            float distPassar = ate - s + meioComprimento + 4f;
            // tempo para passar: andando, pela velocidade de contorno; parado, arrancando (d = a·t²/2) até V_CONTORNO
            float vc = Mathf.Min(v, V_CONTORNO);
            float tPassar = vc > 2f ? distPassar / vc : Mathf.Sqrt(2f * distPassar / TrafegoCidade.ALong) + 0.5f;
            rede.Vizinhos(pos, vizA);
            foreach (var o in vizA)
            {
                if (o == this) continue;
                var d = o.pos - pos; d.y = 0f;
                float fr = Vector3.Dot(d, frenteV), la = Vector3.Dot(d, esq) + desvio;
                if (fr < -40f || fr > distPassar + 80f) continue;
                if (la + o.meiaLargura < lo || la - o.meiaLargura > hi) continue;
                float sentido = Vector3.Dot(o.frenteV, frenteV);
                // 11/10/2026: a contramão PARADA (esperando eu terminar a manobra) não impede — se estiver no caminho, CarroNoTraco/Bate
                // seguram; antes um esperava o outro para sempre (ônibus meio na contramão, 216 s parado)
                if (sentido < -0.3f && o.v < 0.5f) continue;
                if (sentido < -0.3f)
                {
                    // paciência (11/10/2026): esperando há mais de 8 s, vai quando quem vem consegue frear com folga antes do ponto da
                    // manobra (como na rua: o outro reduz e deixa) — a previsão de cruzamento dele cede a vez a quem já está nela
                    if (parado > 8f) { if (fr > -(meioComprimento + o.meioComprimento) && fr < distPassar + o.v * o.v / (2f * TrafegoCidade.AFreio) + 8f) return true; continue; }
                    if (fr > -(meioComprimento + o.meioComprimento) && fr - o.v * tPassar < distPassar + o.meioComprimento + 6f) return true;
                }
                else if (sentido > 0.3f)
                {
                    if (o.v < 0.5f) continue;     // 11/10/2026: parado na outra faixa (fila de sinal) não vem — se estiver no caminho, CarroNoTraco segura
                    if (fr > -(meioComprimento + o.meioComprimento + 2f + o.v * 1.5f) && fr < distPassar) return true;
                }
                else if (Mathf.Abs(fr) < 25f) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ pedestres e jogador

        static Vector3 VelocidadeDe(Collider k)
        {
            var ag = k.GetComponent<NavMeshAgent>();
            if (ag != null && ag.enabled && ag.isOnNavMesh && ag.velocity.sqrMagnitude > 0.0001f) return ag.velocity;
            if (k is CharacterController cc) return cc.velocity;
            return k.attachedRigidbody != null ? k.attachedRigidbody.linearVelocity : Vector3.zero;
        }

        /// <summary>
        /// Pedestres e jogador à frente: onde cada um vai estar (pela velocidade atual) quando o carro chegar. Em rota de colisão, o
        /// motorista só reage depois do tempo de percepção dele (0,7–1,2 s, como gente de verdade); aí freia — normal se dá, de
        /// emergência (ABS ≈ 0,75 g) se não dá — e, se nem assim para a tempo, joga o carro para o lado livre (sem subir na
        /// calçada, olhando a contramão). Quem pula na frente de um carro rápido pode ser atingido, como na rua.
        /// Devolve o limite de velocidade.
        /// </summary>
        float Gente()
        {
            float frenagem = v * v / (2f * TrafegoCidade.AFreio);
            float alcance = Mathf.Max(14f, frenagem + meioComprimento + 12f);
            var esq = -direitaV;
            int n = Physics.OverlapSphereNonAlloc(pos + frenteV * (alcance * 0.5f), alcance * 0.5f + 4f, bufGente, MascaraGente, QueryTriggerInteraction.Ignore);
            float lim = float.MaxValue; bool perigo = false; float pior = float.MaxValue, laPior = 0f, frPior = 0f;
            float latV = Mathf.Min(latMax, 0.4f * v);
            for (int i = 0; i < n; i++)
            {
                var k = bufGente[i];
                if (!(k is CharacterController) && k.GetComponent<CharacterController>() == null && k.attachedRigidbody == null) continue;
                if (k.GetComponentInParent<Motorista>() != null) continue;                 // motorista sentado num carro
                var d = k.transform.position - pos; d.y = 0f;
                var vp = VelocidadeDe(k); vp.y = 0f;
                float fr = Vector3.Dot(d, frenteV), la = Vector3.Dot(d, esq);
                if (fr < -meioComprimento) continue;                                   // já ficou para trás
                const float raio = 0.35f;
                float meia = meiaLargura + raio + 0.4f;                                // folga de quem dirige com cuidado
                float vf = Vector3.Dot(vp, frenteV), vl = Vector3.Dot(vp, esq);
                float vRel = Mathf.Max(0.5f, v - vf);
                float tCheg = Mathf.Max(0f, (fr - meioComprimento - raio) / vRel);
                float laF = la + vl * Mathf.Min(tCheg, 4f);                            // de lado, quando o carro chegar
                // onde o carro vai estar de lado (desvio em curso)
                float laCarro = Mathf.Clamp(desvioAlvo - desvio, -latV * tCheg, latV * tCheg);
                bool parada = vp.sqrMagnitude < 0.35f * 0.35f;
                bool cruza = Mathf.Abs(laF - laCarro) < meia || (Mathf.Abs(la - laCarro) < meia && fr < meioComprimento + raio + 1.5f);
                // quem atravessa: se no tempo de chegar ele já passou do corredor, não é perigo
                if (!cruza) continue;
                if (parada && Mathf.Abs(desvioAlvo - desvio) > 0.2f && Mathf.Abs(la - (desvioAlvo - desvio)) >= meia) { lim = Mathf.Min(lim, 4f); continue; }   // passa ao lado devagar (≈ 15 km/h)
                perigo = true;
                float gap = fr - meioComprimento - raio - 1.0f;                        // para 1 m antes
                if (gap < pior) { pior = gap; laPior = laF; frPior = fr; }
            }
            if (!perigo)
            {
                gapGente = float.MaxValue;
                if (Time.time - ultimoPerigo > 1f) perigoDesde = -1f;
                if (emergencia && sAbs >= travaAte) emergencia = false;
                return lim;
            }
            ultimoPerigo = Time.time; gapGente = pior;
            if (perigoDesde < 0f) perigoDesde = Time.time;
            // percebeu o perigo agora: ainda não reagiu (o pé só sai do acelerador depois do tempo de reação)
            if (Time.time - perigoDesde < tReacao && pior > 0.5f) return lim;
            lim = Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, pior));
            // não para a tempo nem com ABS: desvia, se houver para onde
            float precisa = pior > 0.05f ? v * v / (2f * pior) : float.MaxValue;
            if (precisa > TrafegoCidade.AEmerg && v > 3f && !emergencia)
            {
                float meia = meiaLargura + 0.35f + 0.5f;
                float melhor = float.NaN;
                // lado oposto ao da pessoa primeiro
                float sinal = laPior >= 0f ? -1f : 1f;
                for (int t = 0; t < 2 && float.IsNaN(melhor); t++, sinal = -sinal)
                    for (float off = 0.5f; off <= 3.5f; off += 0.5f)
                    {
                        float alvoOff = desvio + sinal * off;
                        if (Mathf.Abs(alvoOff - (laPior + desvio)) < meia) continue;
                        if (alvoOff > ESQ_MAX || alvoOff < -DIR_MAX - 0.5f) continue;
                        latMax = 3.0f;                                                 // esterço brusco
                        float fimD = s + frPior + meioComprimento + 2f;
                        if (Bloqueio(s + meioEntreEixos + 0.5f, fimD, alvoOff, 0.2f) != float.MaxValue || Conflito(alvoOff, fimD)) { latMax = 1.3f; continue; }
                        melhor = alvoOff; break;
                    }
                if (!float.IsNaN(melhor))
                {
                    desvioAlvo = melhor; emergencia = true; travaAte = sAbs + frPior + meioComprimento * 2f;
                    proxVarredura = Time.time + 0.5f;
                }
            }
            return lim;
        }

        // ------------------------------------------------------------------ andar sem nunca entrar em outro carro

        /// <summary>Quanto dois retângulos (planta dos carros) se sobrepõem: a menor sobreposição entre os 4 eixos (≤ 0 = separados).</summary>
        static float Sobrepoe(Vector2 ca, Vector2 fa, float wa, float la, Vector2 cb, Vector2 fb, float wb, float lb)
        {
            var ra = new Vector2(fa.y, -fa.x); var rb = new Vector2(fb.y, -fb.x); var d = cb - ca;
            float Eixo(Vector2 u) => wa * Mathf.Abs(Vector2.Dot(ra, u)) + la * Mathf.Abs(Vector2.Dot(fa, u)) + wb * Mathf.Abs(Vector2.Dot(rb, u)) + lb * Mathf.Abs(Vector2.Dot(fb, u)) - Mathf.Abs(Vector2.Dot(d, u));
            return Mathf.Min(Mathf.Min(Eixo(fa), Eixo(ra)), Mathf.Min(Eixo(fb), Eixo(rb)));
        }

        /// <summary>Andar ds pela faixa faria o carro entrar (mais) em outro carro do trânsito?</summary>
        bool Bate(float ds, float desvioNovo, bool sempre = false)
        {
            barrado = null;
            var c0 = new Vector2(pos.x, pos.z); var f0 = new Vector2(frenteV.x, frenteV.z).normalized;
            var p1 = Ponto(s + ds); var e1 = Esquerda(s + ds) * desvioNovo;
            var c1 = new Vector2(p1.x + e1.x, p1.z + e1.z);
            var df = Ponto(s + ds + 1f) - Ponto(s + ds - 1f); var f1 = new Vector2(df.x, df.z); f1 = f1.sqrMagnitude > 1e-6f ? f1.normalized : f0;
            rede.Vizinhos(pos, vizA);
            foreach (var o in vizA)
            {
                if (o == this || (o.pos - pos).sqrMagnitude > 14f * 14f) continue;
                var co = new Vector2(o.pos.x, o.pos.z); var fo = new Vector2(o.frenteV.x, o.frenteV.z).normalized;
                float antes = Sobrepoe(c0, f0, meiaLargura, meioComprimento, co, fo, o.meiaLargura, o.meioComprimento);
                float depois = Sobrepoe(c1, f1, meiaLargura, meioComprimento, co, fo, o.meiaLargura, o.meioComprimento);
                if (depois <= 0.02f || depois <= antes + 1e-4f) continue;
                // na vista da câmera nunca entra mais no outro (presos um no outro, quem cede dá ré — Re); fora da vista, regra original
                if (!sempre && !Visivel() && !o.Visivel()) continue;
                barrado = o; return true;
            }
            return false;
        }

        /// <summary>
        /// O corpo do carro (o BoxCollider dele: da altura do para-choque, 35 cm, até o teto — a guia da calçada fica abaixo), deslocado
        /// por "passo", entraria mais em algo parado (carro estacionado, muro, poste, bike largada)? Mede a penetração antes e depois.
        /// </summary>
        bool BateParado(Vector3 passo)
        {
            if (bc == null) { bc = GetComponent<BoxCollider>(); if (bc == null) return false; }
            var rot = transform.rotation; var p0 = transform.position; var p1 = p0 + passo;
            var meia = Vector3.Scale(bc.size * 0.5f, transform.lossyScale);
            int n = Physics.OverlapBoxNonAlloc(p1 + rot * Vector3.Scale(bc.center, transform.lossyScale), meia, bufObst, rot, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var k = bufObst[i];
                if (k == bc || k.transform.IsChildOf(transform)) continue;
                var rb = k.attachedRigidbody; if (rb != null && rb.GetComponent<Motorista>() != null) continue;   // trânsito: Bate()
                var bike = k.GetComponentInParent<Bicicleta>(); if (bike != null && bike.Montada) continue;
                if (DoMapa(k)) continue;
                if (!Physics.ComputePenetration(bc, p1, rot, k, k.transform.position, k.transform.rotation, out _, out var d1) || d1 < 0.01f) continue;
                Physics.ComputePenetration(bc, p0, rot, k, k.transform.position, k.transform.rotation, out _, out var d0);
                if (d1 > d0 + 1e-4f) return true;
            }
            return false;
        }

        /// <summary>
        /// Trajetórias que se cruzam (conversões, entradas na mesma faixa, cruzamento sem semáforo): onde vou estar nos próximos metros
        /// (pela minha faixa) bate onde o outro vai estar no mesmo instante (pela faixa dele, na velocidade dele)? Então freia para
        /// parar antes do ponto de conflito. Devolve o limite de velocidade.
        /// </summary>
        float Cruzamento()
        {
            float alcance = Mathf.Max(6f, v * v / (2f * TrafegoCidade.AFreio) + meioComprimento + 3f);
            float lim = float.MaxValue;
            foreach (var o in viz)
            {
                if (o == this || o.plano.Count == 0 || (o.pos - pos).sqrMagnitude > (alcance + 25f) * (alcance + 25f)) continue;
                var d = o.pos - pos; d.y = 0f;
                if (Vector3.Dot(d, frenteV) < -meioComprimento) continue;                                   // atrás de mim: ele que cuide
                if (parado > 3f && o.parado > 3f && GetInstanceID() > o.GetInstanceID() && d.sqrMagnitude < 144f && Vector3.Dot(o.frenteV, frenteV) < 0.7f) continue;   // desempate (ver Update)
                for (float dd = 1.5f; dd <= alcance; dd += 1.5f)
                {
                    float tt = v > 1f ? dd / v : Mathf.Sqrt(2f * dd / TrafegoCidade.ALong);
                    var pm = PontoD(s + dd, desvio); var fm3 = Ponto(s + dd + 1f) - Ponto(s + dd - 1f);
                    float so = o.s + o.v * Mathf.Min(tt, 4f);
                    var po = o.PontoD(so, o.desvio); var fo3 = o.Ponto(so + 1f) - o.Ponto(so - 1f);
                    var fm = new Vector2(fm3.x, fm3.z); var fo = new Vector2(fo3.x, fo3.z);
                    if (fm.sqrMagnitude < 1e-6f || fo.sqrMagnitude < 1e-6f) continue;
                    if (Sobrepoe(new Vector2(pm.x, pm.z), fm.normalized, meiaLargura + 0.25f, meioComprimento + 0.5f, new Vector2(po.x, po.z), fo.normalized, o.meiaLargura, o.meioComprimento) > 0f)
                    {
                        // 09/10/2026 (Eduardo: "todos os carros estão parados"): os dois cediam a vez um ao outro e ninguém andava. Só cede
                        // quem chega DEPOIS ao ponto de encontro (o outro está mais perto dele); empate: o de id menor
                        var dpo = pm - o.pos; dpo.y = 0f; float dOutro = dpo.magnitude;
                        bool euPrimeiro = dd < dOutro - 0.5f || (Mathf.Abs(dd - dOutro) <= 0.5f && GetInstanceID() > o.GetInstanceID());
                        if (euPrimeiro) break;
                        lim = Mathf.Min(lim, Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, dd - 1.5f)));
                        break;
                    }
                }
            }
            return lim;
        }

        /// <summary>
        /// Ré (09/10/2026): parado há mais de 4 s cara a cara com outro carro parado (trajetórias que se cruzam) e sendo o que cede (id
        /// menor), ou parado colado demais num obstáculo que dá para contornar se recuar — recua até 3 m devagar, se atrás estiver livre.
        /// </summary>
        void Re(float dt)
        {
            if (re > 0f)
            {
                re -= dt;
                if (TrasLivre(0.5f) && !BateParado(-frenteV * (1.0f * dt)) && !Bate(-1.0f * dt, desvio, true)) { s -= 1.0f * dt; sAbs -= 1.0f * dt; } else re = 0f;   // ré também nunca entra em outro carro
                v = 0f;
                return;
            }
            if (parado < 4f || Time.time < proxRe) return;
            bool cede = false;
            foreach (var o in viz)
            {
                if (o == this || o.parado < 3f || GetInstanceID() > o.GetInstanceID()) continue;
                if ((o.pos - pos).sqrMagnitude < 9f * 9f && Vector3.Dot(o.frenteV, frenteV) < 0.7f) { cede = true; break; }
            }
            // 10/10/2026: presos um no outro (cada um barrado pelo outro): o de id menor recua 2 m para abrir espaço
            if (barrado != null && barrado.parado > 2f && (barrado.barrado == this || barrado.v < 0.2f) && GetInstanceID() < barrado.GetInstanceID()) cede = true;
            if (barrado != null && barrado.barrado == this && parado > 8f) cede = true;     // o outro não conseguiu recuar: recuo eu
            // 11/10/2026: parado mais perto do obstáculo do que precisa para esterçar e sair (ao lado livre, mas sem espaço): recua
            bool coladoNoObstaculo = bloqueioAbs < float.MaxValue && bloqueioAbs - sAbs - meioComprimento < Mathf.Max(2.5f, 1.5f + recuoEspera);
            if ((cede || coladoNoObstaculo) && TrasLivre(0.8f)) { re = 3f; proxRe = Time.time + 12f; }
        }

        Renderer rendVis;
        /// <summary>Alguma câmera está vendo o carro?</summary>
        bool Visivel()
        {
            if (rendVis == null) { foreach (var r in GetComponentsInChildren<Renderer>()) if (rendVis == null || r.bounds.size.sqrMagnitude > rendVis.bounds.size.sqrMagnitude) rendVis = r; }
            if (rendVis == null || (pos - TrafegoCidade.Olho).sqrMagnitude > 120f * 120f) return false;
            return GeometryUtility.TestPlanesAABB(TrafegoCidade.PlanosCamera, rendVis.bounds);
        }

        bool TrasLivre(float folga)
        {
            foreach (var o in viz)
            {
                if (o == this) continue;
                var d = o.pos - pos; d.y = 0f;
                float fr = Vector3.Dot(d, frenteV), la = Mathf.Abs(Vector3.Dot(d, direitaV));
                if (fr < 0f && -fr < meioComprimento + o.meioComprimento + folga && la < meiaLargura + o.meiaLargura + 0.3f) return false;
            }
            // gente ou objeto logo atrás
            var c = pos - frenteV * (meioComprimento + folga * 0.5f) + Vector3.up * (BASE_CAIXA + ALT_CAIXA / 2f);
            return !Physics.CheckBox(c, new Vector3(meiaLargura, ALT_CAIXA / 2f, folga * 0.5f), transform.rotation, MascaraGente, QueryTriggerInteraction.Ignore);
        }

        void Andar(float dt, bool longe)
        {
            parado = v < 0.2f ? parado + dt : 0f;
            float ds = v * dt;
            // de lado só andando para a frente (o carro não anda de lado parado)
            float latV = Mathf.Min(latMax, 0.4f * Mathf.Max(v, 0f));
            float desvioNovo = Mathf.MoveTowards(desvio, desvioAlvo, latV * dt);
            // 09/10/2026 (Eduardo: "os carros tem que ser sólidos, tá parecendo carro fantasma"): nunca entra em nada — outro carro do
            // trânsito, carro estacionado, muro, poste. Se o passo entraria, o carro para ali (bateu), em todos os carros, perto ou longe
            if ((ds > 0f || desvioNovo != desvio) && (Bate(ds, desvioNovo) || BateParado(frenteV * ds + direitaV * -(desvioNovo - desvio)))) { v = 0f; ds = 0f; desvioNovo = desvio; }
            // 10/10/2026: confere a pose REAL depois do passo (na curva o carro gira um pouco atrasado e a previsão de Bate errava alguns cm
            // por quadro — um Fusca entrou 0,6 m num Chevette em 10 s). Se entrou mais em algum carro, desfaz o passo
            float sA = s, sAbsA = sAbs, desvioA = desvio; var tpA = transform.position; var trA = transform.rotation; var posA = pos; var fA = frenteV; var dA = direitaV;
            float antes = longe ? 0f : PiorContato(out _);
            s += ds; sAbs += ds;
            desvio = desvioNovo;
            Posicionar(false);
            if (!longe && (ds != 0f || desvio != desvioA) && PiorContato(out var com) > Mathf.Max(0.02f, antes + 1e-3f))
            {
                s = sA; sAbs = sAbsA; desvio = desvioA; transform.SetPositionAndRotation(tpA, trA); pos = posA; frenteV = fA; direitaV = dA;
                v = 0f; barrado = com;
            }
            if (rastro.Count == 0 || sAbs + meioEntreEixos - rastro[rastro.Count - 1].x > 0.25f || Mathf.Abs(desvio - rastro[rastro.Count - 1].y) > 0.05f)
                rastro.Add(new Vector2(sAbs + meioEntreEixos, desvio));
            while (rastro.Count > 2 && rastro[1].x < sAbs - meioEntreEixos - 1f) rastro.RemoveAt(0);
            while (plano.Count > 1 && s > plano[0].L) { s -= plano[0].L; plano.RemoveAt(0); }
            if (plano.Count == 1 && s > plano[0].L) s = plano[0].L;
        }

        /// <summary>Maior sobreposição (planta, m) da pose atual com um carro do trânsito com que a trava vale (ver Bate).</summary>
        float PiorContato(out Motorista com)
        {
            com = null; float pior = 0f;
            var c0 = new Vector2(pos.x, pos.z); var f0 = new Vector2(frenteV.x, frenteV.z).normalized;
            rede.Vizinhos(pos, vizA);
            foreach (var o in vizA)
            {
                if (o == this || (o.pos - pos).sqrMagnitude > 14f * 14f) continue;
                var co = new Vector2(o.pos.x, o.pos.z); var fo = new Vector2(o.frenteV.x, o.frenteV.z).normalized;
                float sob = Sobrepoe(c0, f0, meiaLargura, meioComprimento, co, fo, o.meiaLargura, o.meioComprimento);
                if (sob <= pior) continue;
                if (!Visivel() && !o.Visivel()) continue;
                pior = sob; com = o;
            }
            return pior;
        }

        /// <summary>Desvio que o eixo dianteiro tinha ao passar pela distância x (o traseiro passa pelo mesmo traço).</summary>
        float DesvioNoRastro(float x)
        {
            if (rastro.Count == 0) return desvio;
            if (x <= rastro[0].x) return rastro[0].y;
            for (int i = 1; i < rastro.Count; i++)
                if (x <= rastro[i].x) return Mathf.Lerp(rastro[i - 1].y, rastro[i].y, (x - rastro[i - 1].x) / Mathf.Max(1e-4f, rastro[i].x - rastro[i - 1].x));
            return rastro[rastro.Count - 1].y;
        }

        /// <summary>Limite de velocidade pelas regras do próximo fim de faixa: semáforo, PARE, preferência na rotatória.</summary>
        float Regras(float olhar)
        {
            float acum = -s;
            for (int i = 0; i < plano.Count; i++)
            {
                var t = plano[i]; acum += t.L;
                if (t.conexao) continue;
                float d = acum - meioComprimento - 0.5f;                 // da frente do carro até a linha de retenção
                if (d < -1f) continue;
                if (d > olhar + 25f) break;
                if (t.grupo >= 0 && Semaforos.Instancia != null)
                {
                    var cor = Semaforos.Instancia.Estado(t.noFim, t.grupo);
                    if (cor == Semaforos.Cor.Verde) return float.MaxValue;
                    if (cor == Semaforos.Cor.Amarelo && d < v * v / (2f * TrafegoCidade.AFreio) * 0.9f) return float.MaxValue;
                    return Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, d));
                }
                if (t.pare || t.preferencia)
                {
                    if (noLiberado == t.noFim) return float.MaxValue;
                    bool naLinha = d < 1.5f;
                    var entrada = t.p[t.p.Length - 1];
                    if (naLinha && (t.preferencia || parado > 1.0f) && Livre(t.noFim, t.preferencia, entrada)) { noLiberado = t.noFim; return float.MaxValue; }
                    if (t.preferencia && d < 12f && Livre(t.noFim, true, entrada)) { noLiberado = t.noFim; return float.MaxValue; }   // rotatória vazia: entra sem parar
                    return Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, d));
                }
                return float.MaxValue;
            }
            return float.MaxValue;
        }

        /// <summary>Cruzamento livre: nenhum outro veículo dentro dele nem chegando pela preferencial a menos de 25 m.</summary>
        bool Livre(int no, bool rotatoria, Vector3 entrada)
        {
            if (!rede.nos.TryGetValue(no, out var c)) return true;
            float r = rede.raioNo.TryGetValue(no, out var rr) ? rr + 4f : 14f;
            float alcance = parado > 8f ? 10f : 22f;                                          // paciência: depois de 8 s aceita brecha menor
            rede.Vizinhos(c, vizA);
            foreach (var o in vizA)
            {
                if (o == this) continue;
                var po = o.pos;
                if (rotatoria)
                {
                    // rotatória: quem está no anel chegando perto da minha entrada (até 12 m) tem a preferência
                    var at0 = o.Atual;
                    if (at0 != null && at0.conexao && at0.tipo == "rot" && (po - entrada).sqrMagnitude < 12f * 12f && o.v > 0.5f) return false;
                    if ((po - entrada).sqrMagnitude < 5f * 5f && o.v > 0.3f) return false;
                    continue;
                }
                var d = po - c; d.y = 0f; float dist = d.magnitude;
                if (dist < r && o.v > 0.3f) return false;                                     // alguém atravessando
                var at = o.Atual;
                if (at != null && !at.conexao && at.noFim == no && !at.pare && !at.preferencia && dist < r + alcance && o.v > 1f) return false;   // preferencial chegando
            }
            return true;
        }

        static readonly RaycastHit[] raios = new RaycastHit[8];

        /// <summary>
        /// Piso de verdade sob o ponto da faixa: entre os pisos (normal para cima, sem corpo rígido) a até 0,8 m da altura guardada
        /// na faixa, o MAIS PERTO dela (o mais alto pegava topo de muro/mureta na beira: traseira 1,57 m no ar). Sem piso, a faixa.
        /// </summary>
        static float ChaoReal(Vector3 p)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.8f, Vector3.down, raios, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = p.y, dmin = float.MaxValue;
            for (int i = 0; i < n; i++) { var h = raios[i]; if (h.collider.attachedRigidbody != null || h.normal.y < 0.6f) continue; float d = Mathf.Abs(h.point.y - p.y); if (d < dmin) { dmin = d; melhor = h.point.y; } }
            return melhor;
        }

        void Posicionar(bool inicio)
        {
            if (noLiberado >= 0 && plano.Count > 0 && plano[0].conexao == false && plano[0].noFim != noLiberado) noLiberado = -1;
            // 09/10/2026: cada eixo com o próprio desvio lateral — o dianteiro o atual, o traseiro o que o dianteiro tinha quando passou
            // ali (bicicleta): contornando, o carro aponta para onde vai em vez de escorregar de lado
            float offF = desvio, offT = inicio ? desvio : DesvioNoRastro(sAbs - meioEntreEixos);
            var tras = PontoD(s - meioEntreEixos, offT); var frente = PontoD(s + meioEntreEixos, offF);
            // 08/10/2026 ("nada pode entrar no chão"): a altura guardada nos pontos da faixa (medida uma vez, interpolada entre pontos
            // esparsos) errava em rampa, viaduto e passagem por baixo — rodas até 52 cm dentro do chão ou 62 cm no ar. Agora cada eixo
            // pisa o chão de verdade embaixo dele (raio curto a partir de 1 m acima da faixa: não pega o tabuleiro de um viaduto acima)
            tras.y = ChaoReal(tras); frente.y = ChaoReal(frente);
            var dir = frente - tras; if (dir.sqrMagnitude < 1e-6f) return;
            var pos = (frente + tras) / 2f + Vector3.up * alturaRoda;
            var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.SetPositionAndRotation(pos, inicio ? rot : Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-Time.deltaTime * 20f)));
            this.pos = pos; frenteV = transform.forward; direitaV = transform.right;
        }
    }
}
