using System.Collections.Generic;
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
    /// </summary>
    public class TrafegoCidade : MonoBehaviour
    {
        public static bool Ativo = true;
        public static TrafegoCidade Instancia;
        public const float ALong = 1.8f, AFreio = 3.0f, AEmerg = 6.5f, ALateral = 2.5f;
        /// <summary>Quantos veículos circulam (todos ao mesmo tempo, sempre).</summary>
        public int Quantidade = 64;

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

        static float AlturaChao(float x, float z, float padrao)
        {
            var hs = Physics.RaycastAll(new Vector3(x, 200f, z), Vector3.down, 400f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = float.MinValue;
            foreach (var h in hs) { if (h.collider.attachedRigidbody != null) continue; if (h.normal.y < 0.7f) continue; if (h.point.y > melhor && h.point.y < 40f) melhor = h.point.y; }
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
            for (int i = 0; i < t.p.Length; i++) t.p[i].y = AlturaChao(t.p[i].x, t.p[i].z, i > 0 ? t.p[i - 1].y : 0.05f);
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
                bool onibus = criados % 8 == 0 && (f.classe == "avenida" || f.classe == "coletora");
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
                foreach (var f in faixas) { foreach (var p in f.p) { var d = p - c.position; d.y = 0f; if (d.sqrMagnitude < 2.4f * 2.4f) { fora = true; break; } } if (fora) break; }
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

        public void Configurar(TrafegoCidade r, TrafegoCidade.Trecho f, float s0, bool eOnibus, int semente)
        {
            rede = r; onibus = eOnibus; rnd = new System.Random(semente);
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
                if (onibus && destino != null && destino.classe != "avenida" && destino.classe != "coletora") p *= 0.02f;   // ônibus fica nas vias largas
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
            Planejar(v * v / (2f * TrafegoCidade.AFreio) + 60f);
            float olhar = v * v / (2f * TrafegoCidade.AFreio) + meioComprimento + 4f;
            // velocidade-alvo: limite dos trechos à frente, com espaço para frear até eles
            float alvo = plano[0].vmax, acum = plano[0].L - s;
            for (int i = 1; i < plano.Count && acum < olhar + 20f; i++) { alvo = Mathf.Min(alvo, Mathf.Sqrt(plano[i].vmax * plano[i].vmax + 2f * TrafegoCidade.AFreio * Mathf.Max(0f, acum - meioComprimento))); acum += plano[i].L; }
            alvo = Mathf.Min(alvo, Regras(olhar));
            // veículo à frente (mesmo sentido, ou atravessando bem na frente)
            float lim = float.MaxValue;
            foreach (var o in rede.Motoristas)
            {
                if (o == this) continue;
                var d = o.transform.position - transform.position; d.y = 0f;
                float frente = Vector3.Dot(d, transform.forward); if (frente <= 0f || frente > 45f) continue;
                float lado = Mathf.Abs(Vector3.Dot(d, transform.right));
                bool mesmoSentido = Vector3.Dot(o.transform.forward, transform.forward) > 0.3f;
                if (mesmoSentido ? lado > 1.5f : (lado > meiaLargura + o.meiaLargura + 0.6f || frente > 12f)) continue;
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
                    if (naLinha && (t.preferencia || parado > 1.0f) && Livre(t.noFim)) { noLiberado = t.noFim; return float.MaxValue; }
                    if (t.preferencia && Livre(t.noFim) && d < 12f) { noLiberado = t.noFim; return float.MaxValue; }   // rotatória vazia: entra sem parar
                    return Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, d));
                }
                return float.MaxValue;
            }
            return float.MaxValue;
        }

        /// <summary>Cruzamento livre: nenhum outro veículo dentro dele nem chegando pela preferencial a menos de 25 m.</summary>
        bool Livre(int no)
        {
            if (!rede.nos.TryGetValue(no, out var c)) return true;
            float r = rede.raioNo.TryGetValue(no, out var rr) ? rr + 4f : 14f;
            foreach (var o in rede.Motoristas)
            {
                if (o == this) continue;
                var d = o.transform.position - c; d.y = 0f;
                float dist = d.magnitude;
                if (dist < r && o.v > 0.3f) return false;                                     // alguém atravessando
                var at = o.Atual;
                if (at != null && !at.conexao && at.noFim == no && !at.pare && !at.preferencia && dist < r + 25f && o.v > 1f) return false;   // preferencial chegando
            }
            return true;
        }

        void Posicionar(bool inicio)
        {
            if (noLiberado >= 0 && plano.Count > 0 && plano[0].conexao == false && plano[0].noFim != noLiberado) noLiberado = -1;
            var tras = Ponto(s - meioEntreEixos); var frente = Ponto(s + meioEntreEixos);
            var dir = frente - tras; if (dir.sqrMagnitude < 1e-6f) return;
            var pos = (frente + tras) / 2f;
            var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.SetPositionAndRotation(pos, inicio ? rot : Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-Time.deltaTime * 20f)));
        }
    }
}
