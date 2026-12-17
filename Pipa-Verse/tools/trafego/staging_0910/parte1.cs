using System.Collections.Generic;
using System.Linq;
using UnityEngine;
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
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class TrafegoCidade : MonoBehaviour
    {
        public static bool Ativo = true;
        public static TrafegoCidade Instancia;
        public const float ALong = 1.8f, AFreio = 3.0f, AEmerg = 6.5f, ALateral = 2.5f;
        /// <summary>Quantos veículos circulam (todos ao mesmo tempo, sempre).</summary>
        public int Quantidade = 200;
        public const float CELULA = 64f, LONGE = 300f;
        readonly Dictionary<long, List<Motorista>> grade = new Dictionary<long, List<Motorista>>();
        readonly Stack<List<Motorista>> listasLivres = new Stack<List<Motorista>>();
        public static Vector3 Olho;
        public static int Quadro;

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        /// <summary>Refaz a grade espacial (antes dos motoristas, que rodam depois por ordem de execução).</summary>
        void Update()
        {
            foreach (var l in grade.Values) { l.Clear(); listasLivres.Push(l); }
            grade.Clear();
            foreach (var m in motoristas)
            {
                if (m == null) continue;
                var k = Chave(Mathf.FloorToInt(m.pos.x / CELULA), Mathf.FloorToInt(m.pos.z / CELULA));
                if (!grade.TryGetValue(k, out var l)) { l = listasLivres.Count > 0 ? listasLivres.Pop() : new List<Motorista>(); grade[k] = l; }
                l.Add(m);
            }
            var cam = Camera.main; if (cam != null) Olho = cam.transform.position;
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
    }

