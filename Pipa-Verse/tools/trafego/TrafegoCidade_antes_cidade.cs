using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Carros andando nas ruas (05/10/2026, pedido do Eduardo — rodas animadas aprovadas no Blender, tools/carros).
    /// Começa pela Laje Nova: rotas de Resources/Trafego/rotas_laje_nova.json (tools/carros/rotas_laje_nova.py, mão direita;
    /// Rua Baixa e Rua Alta nos dois sentidos, Rua Média <-> Rua Baixa e Rua Alta -> rampa em S (alça na Rua Média, mão única de descida) -> Rua Baixa),
    /// veículos de Resources/Trafego/Veiculos (Fusca, Chevette, Kia, Onibus; prefabs com VeiculoRodas).
    ///  • cada veículo segue a rota pelo eixo: o centro fica entre um ponto da rota meio entre-eixos atrás e outro meio
    ///    entre-eixos à frente (o carro "corta" a curva como um carro de verdade);
    ///  • velocidade: até a máxima de cada trecho (curva: √(a_lateral/curvatura)), acelera 1,8 m/s², freia 3 m/s² e
    ///    olha à frente o bastante para frear a tempo;
    ///  • guarda distância de qualquer veículo à frente na mesma faixa (2 s + 3 m) e para para pedestre/jogador na frente;
    ///  • altura e inclinação pelo chão (raio no eixo dianteiro e no traseiro) — sobe/desce a rampa inclinado;
    ///  • no fim da rota para; some (e reaparece no começo) só quando ninguém está olhando e a saída está livre;
    ///  • carros estacionados (PovoarCidade) em cima das faixas saem.
    /// </summary>
    public class TrafegoCidade : MonoBehaviour
    {
        public static bool Ativo = true;

        [System.Serializable] class RotaJson { public string nome; public float[] p; public float[] vmax; }
        [System.Serializable] class RotasJson { public RotaJson[] rotas; }

        public class Rota
        {
            public string nome; public Vector3[] p; public float[] v; public float[] s; public float comprimento;
            public Vector3 Ponto(float d, out int i)
            {
                d = Mathf.Clamp(d, 0f, comprimento);
                int lo = 0, hi = s.Length - 1;
                while (hi - lo > 1) { int m = (lo + hi) / 2; if (s[m] <= d) lo = m; else hi = m; }
                i = lo; float t = (d - s[lo]) / Mathf.Max(1e-4f, s[hi] - s[lo]);
                return Vector3.Lerp(p[lo], p[hi], t);
            }
            public float VMax(float d) { Ponto(d, out var i); return v[i]; }
        }

        // (rota, modelo, posição inicial 0..1)
        static readonly (string rota, string modelo, float ini)[] Plano =
        {
            // ônibus só nas retas da Rua Baixa (as conversões da Rua Média e o U da rampa são fechados demais para 4,8 m de entre-eixos)
            ("Baixa_leste", "Onibus", 0.10f), ("Baixa_oeste", "Onibus", 0.60f),
            ("Media_desce", "Chevette", 0.15f), ("Baixa_media_sobe", "Fusca", 0.35f),
            ("Alta_leste", "Kia", 0.20f), ("Alta_oeste", "Chevette", 0.40f),
            ("Alta_rampa_desce", "Fusca", 0.10f), ("Alta_rampa_desce", "Kia", 0.55f),   // alça da rampa: mão única de descida
        };

        public const float ALong = 1.8f, AFreio = 3.0f, AEmerg = 6.0f;
        readonly List<Motorista> motoristas = new List<Motorista>();
        public static TrafegoCidade Instancia;
        public IReadOnlyList<Motorista> Motoristas => motoristas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("TrafegoCidade").AddComponent<TrafegoCidade>();
        }

        void Awake() { Instancia = this; }

        void Start()
        {
            var txt = Resources.Load<TextAsset>("Trafego/rotas_laje_nova");
            if (txt == null) { Debug.LogWarning("[Trafego] sem rotas"); return; }
            var rj = JsonUtility.FromJson<RotasJson>(txt.text);
            var rotas = new Dictionary<string, Rota>();
            foreach (var r in rj.rotas)
            {
                int n = r.p.Length / 3; var ro = new Rota { nome = r.nome, p = new Vector3[n], v = r.vmax, s = new float[n] };
                for (int i = 0; i < n; i++) ro.p[i] = new Vector3(r.p[3 * i], r.p[3 * i + 1], r.p[3 * i + 2]);
                for (int i = 1; i < n; i++) ro.s[i] = ro.s[i - 1] + Vector3.Distance(ro.p[i - 1], ro.p[i]);
                ro.comprimento = ro.s[n - 1]; rotas[r.nome] = ro;
            }
            TirarEstacionadosDasFaixas(rotas.Values);
            int criados = 0;
            foreach (var (rota, modelo, ini) in Plano)
            {
                if (!rotas.TryGetValue(rota, out var ro)) continue;
                var pf = Resources.Load<GameObject>("Trafego/Veiculos/" + modelo);
                if (pf == null) { Debug.LogWarning("[Trafego] sem prefab " + modelo); continue; }
                var go = Instantiate(pf, transform); go.name = $"Trafego_{modelo}_{rota}";
                var m = go.AddComponent<Motorista>(); m.Configurar(this, ro, ini * ro.comprimento);
                motoristas.Add(m); criados++;
#if GENIES_SDK
                if (MotoristaVeiculo.Tem(modelo)) go.AddComponent<MotoristaVeiculo>().Configurar(m, modelo);   // 06/10: motorista ao volante
#endif
            }
            Debug.Log($"[Trafego] {criados} veículos em {rotas.Count} rotas (Laje Nova)");
        }

        /// <summary>Carros estacionados (PovoarCidade) a menos de 2,6 m de uma faixa de rolamento atrapalham o trânsito: saem.</summary>
        static void TirarEstacionadosDasFaixas(IEnumerable<Rota> rotas)
        {
            var pov = GameObject.Find("PovoamentoCidade"); if (pov == null) return;
            int n = 0;
            foreach (Transform c in pov.GetComponentsInChildren<Transform>(true))
            {
                if (c == null || !c.name.StartsWith("carro_")) continue;
                bool fora = false;
                foreach (var r in rotas)
                {
                    foreach (var p in r.p) { var d = p - c.position; d.y = 0f; if (d.sqrMagnitude < 2.6f * 2.6f) { fora = true; break; } }
                    if (fora) break;
                }
                if (fora) { Destroy(c.gameObject); n++; }
            }
            if (n > 0) Debug.Log($"[Trafego] {n} carros estacionados tirados de cima das faixas");
        }
    }

    /// <summary>Dirige um veículo ao longo de uma rota (ver TrafegoCidade).</summary>
    public class Motorista : MonoBehaviour
    {
        TrafegoCidade.Rota rota; TrafegoCidade dono;
        public float s, v; float meioEntreEixos = 1.2f, meioComprimento = 2f, meiaLargura = 0.9f;
        float esperaReaparecer; bool ativo = true;
        static readonly int MascaraGente = (1 << Tri.CamadaMoradores) | (1 << Tri.CamadaJogador);
        readonly Collider[] buf = new Collider[8];

        public void Configurar(TrafegoCidade d, TrafegoCidade.Rota r, float s0)
        {
            dono = d; rota = r; s = s0; v = Mathf.Min(r.VMax(s0), 5f);
            var vr = GetComponent<VeiculoRodas>();
            if (vr != null && vr.rodas != null && vr.rodas.Length > 0)
            {
                float zmin = float.MaxValue, zmax = float.MinValue;
                foreach (var w in vr.rodas) { var l = transform.InverseTransformPoint(w.roda.position); zmin = Mathf.Min(zmin, l.z); zmax = Mathf.Max(zmax, l.z); }
                meioEntreEixos = (zmax - zmin) / 2f;
            }
            var bc = GetComponent<BoxCollider>();
            if (bc != null) { meioComprimento = bc.size.z / 2f; meiaLargura = bc.size.x / 2f; }
            Posicionar(true);
        }

        void Update()
        {
            if (rota == null) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (!ativo) { Reaparecer(dt); return; }
            // velocidade-alvo: máxima dos trechos à frente, considerando o espaço para frear até eles
            float alvo = rota.VMax(s);
            float olhar = v * v / (2f * TrafegoCidade.AFreio) + meioComprimento + 2f;
            for (float d = 1f; d <= olhar; d += 1f) alvo = Mathf.Min(alvo, Mathf.Sqrt(rota.VMax(s + d) * rota.VMax(s + d) + 2f * TrafegoCidade.AFreio * d));
            // veículo à frente na mesma faixa
            float lim = float.MaxValue;
            foreach (var o in dono.Motoristas)
            {
                if (o == this || !o.ativo) continue;
                var d = o.transform.position - transform.position; d.y = 0f;
                float frente = Vector3.Dot(d, transform.forward), lado = Mathf.Abs(Vector3.Dot(d, transform.right));
                if (frente <= 0f || frente > 40f || lado > 1.6f) continue;
                if (Vector3.Dot(o.transform.forward, transform.forward) < 0.5f) continue;            // contramão / cruzando: não é fila
                float folga = frente - meioComprimento - o.meioComprimento - (3f + 2f * v);
                lim = Mathf.Min(lim, Mathf.Sqrt(Mathf.Max(0f, o.v * o.v + 2f * TrafegoCidade.AFreio * Mathf.Max(0f, folga))));
            }
            alvo = Mathf.Min(alvo, lim);
            // gente na frente (pedestre, jogador): caixa do tamanho do carro até a distância de frenagem
            float alcance = v * v / (2f * TrafegoCidade.AFreio) + 3f;
            var centro = transform.position + transform.forward * (meioComprimento + alcance / 2f) + Vector3.up * 1f;
            int ng = Physics.OverlapBoxNonAlloc(centro, new Vector3(meiaLargura + 0.4f, 1f, alcance / 2f), buf, transform.rotation, MascaraGente, QueryTriggerInteraction.Ignore);
            bool gente = ng > 0;
            if (gente) alvo = 0f;
            float a = alvo > v ? TrafegoCidade.ALong : (gente ? TrafegoCidade.AEmerg : TrafegoCidade.AFreio);
            // fim da rota: freia até parar no último metro; só some quando ninguém está vendo
            float resta = rota.comprimento - 0.5f - s;
            alvo = Mathf.Min(alvo, Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, resta)));
            v = Mathf.MoveTowards(v, alvo, a * dt);
            s = Mathf.Min(s + v * dt, rota.comprimento - 0.5f);
            if (resta <= 0.3f && v < 0.3f && !Visivel(transform.position)) { Sumir(); return; }
            Posicionar(false);
        }

        static bool Visivel(Vector3 p)
        {
            var cam = Camera.main; if (cam == null) return false;
            var vp = cam.WorldToViewportPoint(p);
            return vp.z > 0f && vp.z < 70f && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f;
        }

        /// <summary>Centro entre o ponto da rota meio entre-eixos atrás e o meio entre-eixos à frente; altura/inclinação pelo chão.</summary>
        void Posicionar(bool inicio)
        {
            var tras = rota.Ponto(s - meioEntreEixos, out _); var frente = rota.Ponto(s + meioEntreEixos, out _);
            tras.y = Chao(tras, tras.y); frente.y = Chao(frente, frente.y);
            var dir = frente - tras; if (dir.sqrMagnitude < 1e-6f) return;
            var pos = (frente + tras) / 2f;
            var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.SetPositionAndRotation(pos, inicio ? rot : Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-Time.deltaTime * 20f)));
        }

        float Chao(Vector3 p, float padrao)
        {
            if (Physics.Raycast(p + Vector3.up * 2.5f, Vector3.down, out var h, 6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                && h.collider.attachedRigidbody == null) return h.point.y;
            return padrao;
        }

        void Sumir()
        {
            ativo = false; esperaReaparecer = Random.Range(3f, 9f);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        void Reaparecer(float dt)
        {
            esperaReaparecer -= dt; if (esperaReaparecer > 0f) return;
            var ini = rota.Ponto(0f, out _);
            if (Visivel(ini)) { esperaReaparecer = 1f; return; }
            foreach (var o in dono.Motoristas)
                if (o != this && o.ativo && (o.transform.position - ini).sqrMagnitude < 15f * 15f) { esperaReaparecer = 1f; return; }
            s = 0f; v = Mathf.Min(rota.VMax(0f), 6f); ativo = true;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            Posicionar(true);
        }
    }
}
