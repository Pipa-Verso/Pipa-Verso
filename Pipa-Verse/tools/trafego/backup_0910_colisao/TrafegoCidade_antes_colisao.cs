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
        readonly Collider[] buf = new Collider[8];
        public TrafegoCidade.Trecho Atual => plano.Count > 0 ? plano[0] : null;
        /// <summary>Posição e eixos do veículo (guardados no Posicionar: ler o transform de 200 carros por carro custava caro).</summary>
        [System.NonSerialized] public Vector3 pos, frenteV = Vector3.forward, direitaV = Vector3.right;
        readonly List<Motorista> viz = new List<Motorista>();
        float alvoG, aG = TrafegoCidade.AFreio; int idLod;
        /// <summary>Quanto subir a origem para a base do pneu ficar no asfalto (m).</summary>
        float alturaRoda;

        public void Configurar(TrafegoCidade r, TrafegoCidade.Trecho f, float s0, bool eOnibus, int semente)
        {
            rede = r; onibus = eOnibus; rnd = new System.Random(semente); idLod = semente & 3;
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

        void Update()
        {
            if (plano.Count == 0) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            // longe da câmera: decide a cada 3 quadros; nos outros só anda com a última decisão (o movimento continua a cada quadro)
            if ((pos - TrafegoCidade.Olho).sqrMagnitude > TrafegoCidade.LONGE * TrafegoCidade.LONGE && (TrafegoCidade.Quadro + idLod) % 3 != 0)
            {
                v = Mathf.MoveTowards(v, Mathf.Max(0f, alvoG), aG * dt);
                Andar(dt);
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
            foreach (var o in viz)
            {
                if (o == this) continue;
                // desempate (08/10/2026: ônibus reto x carro virando, os dois parados no meio de um cruzamento sem semáforo, cada um
                // esperando o outro, e uma fila de 36 atrás; também na boca do cruzamento, nas faixas): os dois parados há mais de 3 s, perto
                // um do outro — o de id maior segue (ignora o outro); o de id menor continua esperando
                if (parado > 3f && o.parado > 3f && GetInstanceID() > o.GetInstanceID()
                    && (o.pos - pos).sqrMagnitude < 12f * 12f && Vector3.Dot(o.frenteV, frenteV) < 0.7f) continue;   // só trajetórias que se cruzam (fila normal não)
                // no mesmo caminho (trecho do meu plano): distância pelo trajeto — em curva (anel da rotatória) o carro da frente
                // fica de lado na reta e o teste geométrico não o via (batida por trás)
                var oa = o.Atual; float pelo = -1f;
                if (oa != null) { float ac2 = -s; for (int k = 0; k < plano.Count && ac2 < 60f; k++) { if (plano[k] == oa) { pelo = ac2 + o.s; break; } ac2 += plano[k].L; } }
                // colados (entraram juntos na mesma faixa: ninguém via o outro "à frente"): o de id menor cede até abrir espaço
                if (oa != null && pelo > -(meioComprimento + o.meioComprimento) && pelo < meioComprimento + o.meioComprimento && pelo != -1f)
                {
                    if (GetInstanceID() < o.GetInstanceID()) lim = 0f;     // o de id maior ignora o outro e sai na frente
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
                // um dentro do outro pela geometria (mesmo sentido): o de id menor cede
                if (mesmoSentido && Mathf.Abs(frente) < meioComprimento + o.meioComprimento && lado < meiaLargura + o.meiaLargura)
                {
                    if (GetInstanceID() < o.GetInstanceID()) lim = 0f;
                    continue;
                }
                if (frente <= 0f || frente > 45f) continue;
                if (mesmoSentido ? lado > (frente < 7f ? 2.4f : 1.5f) : (lado > meiaLargura + o.meiaLargura + 0.6f || frente > 12f)) continue;
                float folga = frente - meioComprimento - o.meioComprimento - (mesmoSentido ? 3f + 1.2f * v : 2f);
                float vo = mesmoSentido ? o.v : 0f;
                lim = Mathf.Min(lim, Mathf.Sqrt(Mathf.Max(0f, vo * vo + 2f * TrafegoCidade.AFreio * Mathf.Max(0f, folga))));
            }
            alvo = Mathf.Min(alvo, lim);
            // gente na frente: caixa do tamanho do carro até a distância de frenagem
            float alcance = v * v / (2f * TrafegoCidade.AFreio) + 3f;
            var centro = transform.position + transform.forward * (meioComprimento + alcance / 2f) + Vector3.up * 1f;
            bool gente = Physics.OverlapBoxNonAlloc(centro, new Vector3(meiaLargura + 0.4f, 1f, alcance / 2f), buf, transform.rotation, MascaraGente, QueryTriggerInteraction.Ignore) > 0;
            if (gente) alvo = 0f;
            float a = alvo > v ? TrafegoCidade.ALong : (gente ? TrafegoCidade.AEmerg : TrafegoCidade.AFreio);
            v = Mathf.MoveTowards(v, Mathf.Max(0f, alvo), a * dt);
            alvoG = alvo; aG = a;
            Andar(dt);
        }

        void Andar(float dt)
        {
            parado = v < 0.2f ? parado + dt : 0f;
            s += v * dt;
            while (plano.Count > 1 && s > plano[0].L) { s -= plano[0].L; plano.RemoveAt(0); }
            if (plano.Count == 1 && s > plano[0].L) s = plano[0].L;
            Posicionar(false);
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
            rede.Vizinhos(c, viz);
            foreach (var o in viz)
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
            var tras = Ponto(s - meioEntreEixos); var frente = Ponto(s + meioEntreEixos);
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
