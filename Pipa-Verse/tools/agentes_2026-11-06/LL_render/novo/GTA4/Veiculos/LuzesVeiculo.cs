using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// VEI-24 / MUN-10: luzes dos veículos com os valores do visualSettings.dat do GTA IV.
    ///  • emissivo: farol 10 aceso / 0,05 apagado, lanterna 9, freio e ré 12, pisca 12 (laranja 1/0,5/0);
    ///  • farol acende pela noite do CicloDiaNoite; freio pelo Motorista/DinamicaTrafego/CarroDirigivel; pisca na conversão;
    ///  • Light real (spot 20/50°, 20 m, inclinado −0,20 ≈ 11°) só nos carros mais perto da câmera (≤ 30 m) — <see cref="GerenteFarois"/>;
    ///  • sirene: vermelho (1/0,2/0) e azul (0/1/2) alternando, intensidade 18, alcance 14 m, cone 30–60°; anuncia SireneLigada.
    /// Peças de luz: renderers com farol/headlight, lanterna/tail, freio/brake, re/reverse, pisca/seta/blinker, sirene no nome.
    /// Se o modelo não tiver, cria plaquinhas emissivas nos cantos do BoxCollider (criarPontosSeFaltar).
    /// </summary>
    [DisallowMultipleComponent]
    public class LuzesVeiculo : MonoBehaviour
    {
        public enum Tipo { Farol, Lanterna, Freio, Re, PiscaEsq, PiscaDir, Sirene }

        [Header("VEI-24: emissivo (GTA IV visualSettings.dat)")]
        public float emissivoFarol = 10f, emissivoFarolApagado = 0.05f, emissivoLanterna = 9f, emissivoFreio = 12f, emissivoPisca = 12f;
        public Color corFarol = new Color(1f, 1f, 0.8f);
        public Color corLanterna = Color.red;
        public Color corPisca = new Color(1f, 0.5f, 0f);
        [Tooltip("Escala do emissivo do GTA para o HDR do URP (calibrar com o bloom)")] public float escalaEmissivo = 0.4f;
        [Tooltip("Noite (CicloDiaNoite.Noite) a partir da qual o farol acende")] [Range(0, 1)] public float noiteAcende = 0.35f;
        [Tooltip("Pisca: períodos por segundo")] public float frequenciaPisca = 1.5f;

        [Header("MUN-10: sirene (viatura/ambulância)")]
        public bool sirene;
        public Color sireneVermelha = new Color(1f, 0.2f, 0f);
        public Color sireneAzul = new Color(0f, 1f, 2f);
        public float sireneIntensidade = 18f, sireneAlcance = 14f;
        [Tooltip("Troca de cor por segundo")] public float sireneRitmo = 3f;

        public bool criarPontosSeFaltar = true;

        // estado pedido de fora (opcional: se ninguém pedir, é calculado sozinho)
        [System.NonSerialized] public bool? forcarFarol, forcarFreio, forcarRe; [System.NonSerialized] public int forcarPisca;   // −1 esq, +1 dir

        public bool FarolAceso { get; private set; }
        public bool FreioAceso { get; private set; }
        public Vector3 PontoFarol { get; private set; }     // local, para o spot real

        class Peca { public Renderer r; public Tipo tipo; public Material[] originais; }
        readonly List<Peca> pecas = new List<Peca>();
        // 06/11/2026 (agente LL, CPU do render): o aceso/apagado ia por MaterialPropertyBlock, que tira a peça do GPU Resident Drawer.
        // Agora cada estado (material original, emissivo, cor base) é um material próprio guardado num cache estático e dividido
        // por todos os carros — os estados são poucos (farol aceso/apagado, lanterna, freio, ré, pisca, sirene). Mesmo visual.
        static readonly Dictionary<(int, Color, Color, bool), Material> estados = new Dictionary<(int, Color, Color, bool), Material>();
        static readonly HashSet<Material> nossos = new HashSet<Material>();
        static Material Estado(Material orig, Color e, Color baseCor, bool comBase)
        {
            if (orig == null) return null;
            var k = (orig.GetInstanceID(), e, comBase ? baseCor : Color.clear, comBase);
            if (estados.TryGetValue(k, out var m)) return m;
            m = new Material(orig) { name = orig.name };   // mesmo nome (o GerenteFarois procura "Foco_aceso_")
            m.SetColor(idEmissao, e); m.SetColor(idEmissivo, e);
            if (comBase) m.SetColor(idBase, baseCor);
            estados[k] = m; nossos.Add(m);
            return m;
        }
        DinamicaTrafego din; CarroDirigivel carro; PipaVerse.Motorista mot;
        Light sirL1, sirL2; float proxSirene; float vAnt;
        float proxPisca; int piscaAtual; int estadoAnt = -1;
        static readonly System.Reflection.PropertyInfo propAtual = typeof(PipaVerse.Motorista).GetProperty("Atual");
        static System.Reflection.FieldInfo campoConexao, campoTipo;
        static Material matPonto;
        static readonly int idEmissao = Shader.PropertyToID("_EmissionColor"), idEmissivo = Shader.PropertyToID("emissiveFactor"), idBase = Shader.PropertyToID("_BaseColor");

        void Start()
        {
            din = GetComponent<DinamicaTrafego>(); carro = GetComponent<CarroDirigivel>(); mot = GetComponent<PipaVerse.Motorista>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var n = r.name.ToLowerInvariant();
                Tipo? t = n.Contains("sirene") || n.Contains("siren") ? Tipo.Sirene
                        : n.Contains("freio") && !n.Contains("disco") && !n.Contains("pastilha") || n.Contains("brakelight") ? Tipo.Freio
                        : n.Contains("lanterna") || n.Contains("tail") || n.Contains("tlights") ? Tipo.Lanterna
                        : n.Contains("farol") || n.Contains("faróis") || n.Contains("farois") || n.Contains("headlight") || n.Contains("smd_lights") || n.StartsWith("lights") ? Tipo.Farol
                        : n.Contains("_re_") || n.EndsWith("_re") || n.Contains("reverse") ? Tipo.Re
                        : (n.Contains("pisca") || n.Contains("seta") || n.Contains("blinker")) ? (n.Contains("esq") || n.Contains("_l") ? Tipo.PiscaEsq : Tipo.PiscaDir)
                        : (Tipo?)null;
                if (t != null) pecas.Add(new Peca { r = r, tipo = t.Value, originais = r.sharedMaterials });
            }
            var bc = GetComponent<BoxCollider>();
            if (bc != null) PontoFarol = bc.center + new Vector3(0f, -bc.size.y * 0.15f, bc.size.z * 0.5f);
            if (pecas.Count == 0 && criarPontosSeFaltar && bc != null) CriarPontos(bc);
            if (sirene) CriarSirene(bc);
            GerenteFarois.Registrar(this);
        }

        void OnDestroy() { GerenteFarois.Remover(this); }

        void CriarPontos(BoxCollider bc)
        {
            if (matPonto == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                matPonto = new Material(sh != null ? sh : Shader.Find("Unlit/Color")) { name = "LuzVeiculo_GTA4" };
            }
            Vector3 c = bc.center, s = bc.size;
            float y = c.y - s.y * 0.15f, x = s.x * 0.5f - 0.18f;
            void Ponto(string nome, Tipo t, float px, float pz, float girar)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = nome; q.transform.SetParent(transform, false);
                q.transform.localPosition = new Vector3(px, y, pz);
                q.transform.localRotation = Quaternion.Euler(0f, girar, 0f);
                q.transform.localScale = new Vector3(0.18f, 0.1f, 1f);
                var r = q.GetComponent<Renderer>(); r.sharedMaterial = matPonto; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pecas.Add(new Peca { r = r, tipo = t, originais = r.sharedMaterials });
            }
            float zf = c.z + s.z * 0.5f + 0.01f, zt = c.z - s.z * 0.5f - 0.01f;
            Ponto("Luz_Farol_E", Tipo.Farol, c.x - x, zf, 180f); Ponto("Luz_Farol_D", Tipo.Farol, c.x + x, zf, 180f);
            Ponto("Luz_Lanterna_E", Tipo.Lanterna, c.x - x, zt, 0f); Ponto("Luz_Lanterna_D", Tipo.Lanterna, c.x + x, zt, 0f);
        }

        void CriarSirene(BoxCollider bc)
        {
            float topo = bc != null ? bc.center.y + bc.size.y * 0.5f + 0.1f : 1.6f;
            sirL1 = NovaLuz("Luz_Sirene_1", new Vector3(-0.3f, topo, 0f));
            sirL2 = NovaLuz("Luz_Sirene_2", new Vector3(0.3f, topo, 0f));
        }

        Light NovaLuz(string n, Vector3 local)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); go.transform.localPosition = local;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.range = sireneAlcance; l.intensity = sireneIntensidade * escalaEmissivo; l.shadows = LightShadows.None;
            return l;
        }

        void Update()
        {
            float d2 = (transform.position - Olho()).sqrMagnitude;
            if (d2 > 200f * 200f) return;                                                   // longe: ninguém vê
            float noite = PipaVerse.CicloDiaNoite.Noite;
            FarolAceso = forcarFarol ?? (noite >= noiteAcende || sirene);
            float v = carro != null ? carro.Velocidade : mot != null ? mot.v : 0f;
            bool freando = forcarFreio ?? (carro != null ? carro.Freando : din != null ? din.Freando : (v < vAnt - 0.02f && v > 0.05f) || (mot != null && v < 0.2f));
            vAnt = v; FreioAceso = freando;
            bool re = forcarRe ?? (carro != null && carro.Re);
            int pisca = forcarPisca != 0 ? forcarPisca : PiscaDoTrafego();
            bool piscaLiga = Mathf.Repeat(Time.time * frequenciaPisca, 1f) < 0.5f;
            bool faseSirene = Mathf.Repeat(Time.time * sireneRitmo, 1f) < 0.5f;
            // só reescreve os blocos de propriedade quando algo muda (200 carros)
            int estado = (FarolAceso ? 1 : 0) | (freando ? 2 : 0) | (re ? 4 : 0) | (pisca < 0 && piscaLiga ? 8 : 0) | (pisca > 0 && piscaLiga ? 16 : 0) | (sirene && faseSirene ? 32 : 0);
            bool mudou = estado != estadoAnt; estadoAnt = estado;

            if (mudou) foreach (var p in pecas)
            {
                if (p.r == null) continue;
                Color e; Color baseCor;
                switch (p.tipo)
                {
                    case Tipo.Farol: baseCor = corFarol; e = corFarol * (FarolAceso ? emissivoFarol : emissivoFarolApagado); break;
                    case Tipo.Lanterna:
                        baseCor = corLanterna;
                        // lanterna 9 de noite; freio 12 (a mesma peça faz as duas quando o carro não tem peça de freio)
                        e = corLanterna * (freando ? emissivoFreio : FarolAceso ? emissivoLanterna : 0f); break;
                    case Tipo.Freio: baseCor = corLanterna; e = corLanterna * (freando ? emissivoFreio : 0f); break;
                    case Tipo.Re: baseCor = Color.white; e = Color.white * (re ? emissivoFreio : 0f); break;
                    case Tipo.PiscaEsq: baseCor = corPisca; e = corPisca * (pisca < 0 && piscaLiga ? emissivoPisca : 0f); break;
                    case Tipo.PiscaDir: baseCor = corPisca; e = corPisca * (pisca > 0 && piscaLiga ? emissivoPisca : 0f); break;
                    default: { bool a = Mathf.Repeat(Time.time * sireneRitmo, 1f) < 0.5f; baseCor = a ? sireneVermelha : sireneAzul; e = sirene ? baseCor * emissivoFreio : Color.black; break; }
                }
                e *= escalaEmissivo;
                // original = o que estiver no renderizador e não for nosso (a pintura da PaletaVeiculo pode ter vindo depois)
                var atuais = p.r.sharedMaterials;
                if (p.originais == null || p.originais.Length != atuais.Length) p.originais = (Material[])atuais.Clone();
                for (int i = 0; i < atuais.Length; i++) if (atuais[i] != null && !nossos.Contains(atuais[i])) p.originais[i] = atuais[i];
                var orig = p.originais;
                if (orig.Length == 0) continue;
                bool ponto = orig[0] == matPonto && matPonto != null;
                var cb = e.maxColorComponent > 0.01f ? e : baseCor * 0.15f;
                var novos = atuais; bool troca = false;
                for (int i = 0; i < orig.Length; i++)
                {
                    var m = Estado(orig[i], e, cb, ponto);
                    if (novos[i] != m) { novos[i] = m; troca = true; }
                }
                if (troca) p.r.sharedMaterials = novos;
            }

            if (sirene && sirL1 != null)
            {
                bool a = Mathf.Repeat(Time.time * sireneRitmo, 1f) < 0.5f;
                sirL1.color = a ? sireneVermelha : sireneAzul; sirL2.color = a ? sireneAzul : sireneVermelha;
                sirL1.enabled = sirL2.enabled = d2 < 60f * 60f;
                if (Time.time > proxSirene) { EventosUrbanos.Anunciar(TipoEvento.SireneLigada, transform.position, gameObject); proxSirene = Time.time + 5f; }
            }
        }

        /// <summary>Pisca do trânsito: conversão em andamento (tipo da conexão do Motorista).</summary>
        int PiscaDoTrafego()
        {
            if (mot == null) return 0;
            if (Time.time < proxPisca) return piscaAtual;
            proxPisca = Time.time + 0.3f; piscaAtual = 0;
            // Trecho lido por reflexão (o checador de staging não resolve o tipo; no Unity é o mesmo campo público)
            var t = propAtual.GetValue(mot); if (t == null) return 0;
            campoConexao ??= t.GetType().GetField("conexao"); campoTipo ??= t.GetType().GetField("tipo");
            if (campoConexao == null || campoTipo == null || !(bool)campoConexao.GetValue(t)) return 0;
            var n = (campoTipo.GetValue(t) as string ?? "").ToLowerInvariant();
            piscaAtual = n.StartsWith("esq") || n == "retorno" ? -1 : n.StartsWith("dir") ? 1 : 0;
            return piscaAtual;
        }

        static Vector3 Olho()
        {
            var o = PipaVerse.TrafegoCidade.Olho;
            if (o != Vector3.zero) return o;
            var c = Camera.main; return c != null ? c.transform.position : Vector3.zero;
        }
    }

    /// <summary>
    /// VEI-24: só os carros mais perto da câmera ganham Light real nos faróis (spot interno 20° / externo 50°, alcance 20 m,
    /// cor 1/1/0,8, intensidade 3 do GTA × escala, inclinado −0,20 ≈ 11,3° para baixo). Os outros ficam só no emissivo.
    /// MUN-10: LOD de luz/sombra a 20 m (alto) e 80 m (baixo): além de 80 m o carro não projeta sombra.
    /// </summary>
    public class GerenteFarois : MonoBehaviour
    {
        public static int MaxSpots = 6;                 // VEI-24: "só 1 Light real nos carros perto" — pool pequeno
        public static float Alcance = 20f, ConeInterno = 20f, ConeExterno = 50f, IntensidadeGTA = 3f, EscalaIntensidade = 4f;
        public static float InclinacaoGTA = -0.20f;     // ≈ 11,3°
        public static float DistanciaSpot = 30f;        // VEI-24
        public static float LodAlto = 20f, LodBaixo = 80f;   // MUN-10

        static readonly List<LuzesVeiculo> todos = new List<LuzesVeiculo>();
        static GerenteFarois inst;
        readonly List<Light> pool = new List<Light>();
        readonly List<LuzesVeiculo> escolhidos = new List<LuzesVeiculo>();
        readonly Dictionary<LuzesVeiculo, Renderer[]> rends = new Dictionary<LuzesVeiculo, Renderer[]>();
        float prox;

        public static void Registrar(LuzesVeiculo l)
        {
            todos.Add(l);
            if (inst == null) { var go = new GameObject("GerenteFarois_GTA4"); inst = go.AddComponent<GerenteFarois>(); }
        }
        public static void Remover(LuzesVeiculo l) { todos.Remove(l); if (inst != null) inst.rends.Remove(l); }

        void LateUpdate()
        {
            if (Time.time < prox) { Seguir(); return; }
            prox = Time.time + 0.25f;
            var cam = Camera.main; if (cam == null) return;
            var o = cam.transform.position;
            escolhidos.Clear();
            foreach (var l in todos)
            {
                if (l == null) continue;
                float d = (l.transform.position - o).magnitude;
                Sombra(l, d < LodBaixo);
                if (!l.FarolAceso || d > DistanciaSpot) continue;
                escolhidos.Add(l);
            }
            escolhidos.Sort((a, b) => (a.transform.position - o).sqrMagnitude.CompareTo((b.transform.position - o).sqrMagnitude));
            if (escolhidos.Count > MaxSpots) escolhidos.RemoveRange(MaxSpots, escolhidos.Count - MaxSpots);
            while (pool.Count < escolhidos.Count) pool.Add(NovoSpot());
            Seguir();
        }

        void Seguir()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                bool usa = i < escolhidos.Count && escolhidos[i] != null;
                pool[i].enabled = usa;
                if (!usa) continue;
                var t = escolhidos[i].transform;
                pool[i].transform.SetPositionAndRotation(t.TransformPoint(escolhidos[i].PontoFarol),
                    t.rotation * Quaternion.Euler(-Mathf.Atan(InclinacaoGTA) * Mathf.Rad2Deg, 0f, 0f));
            }
        }

        Light NovoSpot()
        {
            var go = new GameObject("Farol_GTA4"); go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot; l.range = Alcance; l.spotAngle = ConeExterno; l.innerSpotAngle = ConeInterno;
            l.color = new Color(1f, 1f, 0.8f); l.intensity = IntensidadeGTA * EscalaIntensidade; l.shadows = LightShadows.None;
            return l;
        }

        void Sombra(LuzesVeiculo l, bool liga)
        {
            if (!rends.TryGetValue(l, out var rs)) { rs = l.GetComponentsInChildren<Renderer>(true); rends[l] = rs; }
            var modo = liga ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var r in rs) if (r != null && r.shadowCastingMode != modo && !r.name.StartsWith("Luz_")) r.shadowCastingMode = modo;
        }
    }

    /// <summary>
    /// MUN-10: luz de verdade nos semáforos perto da câmera à noite (vermelho 1/0,1/0, amarelo 1/0,3/0, verde 0,1/0,4/0,1;
    /// intensidade 20, alcance 14 m, cone 25–90°). Lê qual foco está aceso pelo material que o Semaforos trocou
    /// ("Foco_aceso_0/1/2") — não altera o Semaforos.cs. Pôr no mesmo objeto do TrafegoCidade/Semaforos (ou em qualquer um).
    /// </summary>
    public class LuzesSemaforo : MonoBehaviour
    {
        public Color vermelho = new Color(1f, 0.1f, 0f), amarelo = new Color(1f, 0.3f, 0f), verde = new Color(0.1f, 0.4f, 0.1f);
        public float intensidadeGTA = 20f, escalaIntensidade = 0.3f, alcance = 14f, coneInterno = 25f, coneExterno = 90f;
        [Tooltip("Quantas luzes reais no máximo")] public int maximo = 8;
        public float distancia = 60f;
        [Range(0, 1)] public float noiteAcende = 0.35f;

        class Foco { public Renderer r; public Transform poste; }
        readonly List<Foco> focos = new List<Foco>();
        readonly List<Light> pool = new List<Light>();
        readonly List<(Foco f, int cor, float d)> cand = new List<(Foco, int, float)>();
        float prox;

        void Coletar()
        {
            var s = PipaVerse.Semaforos.Instancia; if (s == null) return;
            foreach (var r in s.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.Contains("Foco_")) continue;
                var t = r.transform; while (t.parent != null && t.parent != s.transform) t = t.parent;
                focos.Add(new Foco { r = r, poste = t });
            }
        }

        void LateUpdate()
        {
            if (Time.time < prox) return; prox = Time.time + 0.2f;
            if (focos.Count == 0) { Coletar(); if (focos.Count == 0) return; }
            var cam = Camera.main; bool noite = PipaVerse.CicloDiaNoite.Noite >= noiteAcende;
            cand.Clear();
            if (cam != null && noite)
                foreach (var f in focos)
                {
                    if (f.r == null) continue;
                    var m = f.r.sharedMaterial; if (m == null || !m.name.StartsWith("Foco_aceso_")) continue;
                    float d = (f.r.bounds.center - cam.transform.position).magnitude; if (d > distancia) continue;
                    int cor = m.name.EndsWith("0") ? 0 : m.name.EndsWith("1") ? 1 : 2;
                    cand.Add((f, cor, d));
                }
            cand.Sort((a, b) => a.d.CompareTo(b.d));
            int n = Mathf.Min(maximo, cand.Count);
            while (pool.Count < n) { var go = new GameObject("LuzSemaforo_GTA4"); go.transform.SetParent(transform, false); var l = go.AddComponent<Light>(); l.type = LightType.Spot; l.shadows = LightShadows.None; pool.Add(l); }
            for (int i = 0; i < pool.Count; i++)
            {
                var l = pool[i]; l.enabled = i < n; if (i >= n) continue;
                var c = cand[i];
                l.color = c.cor == 0 ? vermelho : c.cor == 1 ? amarelo : verde;
                l.intensity = intensidadeGTA * escalaIntensidade; l.range = alcance; l.spotAngle = coneExterno; l.innerSpotAngle = coneInterno;
                l.transform.SetPositionAndRotation(c.f.r.bounds.center + c.f.poste.forward * 0.15f, Quaternion.LookRotation(c.f.poste.forward, Vector3.up));
            }
        }
    }
}
