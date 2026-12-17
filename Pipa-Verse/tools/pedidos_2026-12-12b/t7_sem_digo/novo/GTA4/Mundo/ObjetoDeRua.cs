using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.GTA4
{
    // MUN-08 — Objetos de rua: massa, "arrancar do chão" e tipo de reação. Origem: GTA IV common\data\object.dat (formato do SA):
    // massa, massa de giro, resistência do ar, elasticidade, % submerso (> 100 flutua), limite para arrancar, multiplicador de dano,
    // efeito do dano (0 nada, 1 troca modelo, 20 estilhaça, 200 quebrável, 202 quebra e não volta) e resposta especial
    // (1 poste, 2 caixa pequena, 3 caixa grande, 4 cerca, 6 porta vai-e-vem, 7 porta trancada, 8 pendurado).

    /// <summary>Quem recebe impacto (carro, BMX, golpe, encostada do jogador).</summary>
    public interface IRecebeImpacto
    {
        /// <param name="impulso">N·s (massa × variação de velocidade).</param>
        void Impacto(float impulso, Vector3 ponto, Vector3 direcao, GameObject autor);
    }

    public static class ImpactoMundo
    {
        /// <summary>
        /// true durante um impacto em que a física de verdade vai empurrar o objeto logo em seguida (carro com Rigidbody dinâmico,
        /// OnCollisionEnter): o objeto só solta/quebra, sem somar empurrão (senão o empurrão sai em dobro).
        /// </summary>
        public static bool SemEmpurrao;

        /// <summary>Entrega o impacto a todos os IRecebeImpacto do objeto atingido (procura no pai).</summary>
        public static bool Aplicar(Collider c, float impulso, Vector3 ponto, Vector3 direcao, GameObject autor = null)
        {
            if (c == null) return false;
            var alvos = c.GetComponentsInParent<IRecebeImpacto>();
            foreach (var a in alvos) a.Impacto(impulso, ponto, direcao, autor);
            return alvos.Length > 0;
        }

        /// <summary>Impacto em área (golpe, explosão): todo collider no raio recebe impulso que cai com a distância.</summary>
        public static void Area(Vector3 centro, float raio, float impulso, GameObject autor = null)
        {
            foreach (var c in Physics.OverlapSphere(centro, raio, ~0, QueryTriggerInteraction.Ignore))
            {
                var p = PipaVerse.Tri.PontoMaisPerto(c, centro); var d = p - centro; float k = 1f - Mathf.Clamp01(d.magnitude / raio);
                Aplicar(c, impulso * k, p, d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.up, autor);
            }
        }

        static readonly Collider[] bufGolpe = new Collider[32];
        /// <summary>Golpe (soco/chute) em objetos de rua: impulso na direção do golpe, uma vez por objeto. Devolve quantos acertou.</summary>
        public static int Golpe(Vector3 centro, float raio, float impulso, Vector3 direcao, GameObject autor)
        {
            int n = Physics.OverlapSphereNonAlloc(centro, raio, bufGolpe, ~0, QueryTriggerInteraction.Ignore), acertos = 0;
            var feitos = new HashSet<ObjetoDeRua>();
            for (int i = 0; i < n; i++)
            {
                var c = bufGolpe[i];
                var o = RegistroObjetosRua.Objeto(c);
                if (o == null || !feitos.Add(o)) continue;
                var p = PipaVerse.Tri.PontoMaisPerto(c, centro);
                float k = 1f - 0.5f * Mathf.Clamp01((p - centro).magnitude / raio);
                Aplicar(c, impulso * k, p, direcao.sqrMagnitude > 1e-4f ? direcao.normalized : Vector3.forward, autor);
                acertos++;
            }
            return acertos;
        }

        /// <summary>Impulso de um choque entre corpos de massa mA (batendo) e mB (parado), velocidade normal vn, restituição e:
        /// J = m_reduzida × vn × (1 + e), m_reduzida = mA·mB/(mA+mB).</summary>
        public static float ImpulsoChoque(float mA, float mB, float vn, float e)
        {
            float mr = mA * mB / Mathf.Max(0.001f, mA + mB);
            return mr * Mathf.Max(0f, vn) * (1f + e);
        }
    }

    public enum RespostaObjeto { Nenhuma = 0, Poste = 1, CaixaPequena = 2, CaixaGrande = 3, Cerca = 4, PortaVaiVem = 6, PortaTrancada = 7, Pendurado = 8 }
    public enum EfeitoDano { Nada = 0, TrocaModelo = 1, Estilhaca = 20, Quebravel = 200, QuebraNaoVolta = 202 }
    public enum PresetObjetoRua
    {
        Personalizado, Cone, LixeiraRua, Hidrante, CaixaCorreio, Parquimetro, PlacaRua, Poste, ArvoreRua, SacoLixo,
        CadeiraPlastico, Portao, Varal
    }

    /// <summary>
    /// Registro dos objetos de rua vivos (colisores + grade espacial de 8 m) para os sensores de impacto acharem rápido
    /// (93 moradores e 200 carros perguntam "tem objeto perto?" sem varrer a física à toa).
    /// </summary>
    public static class RegistroObjetosRua
    {
        public const float CELULA = 8f;
        static readonly Dictionary<Collider, ObjetoDeRua> porColisor = new Dictionary<Collider, ObjetoDeRua>();
        static readonly Dictionary<long, int> celulas = new Dictionary<long, int>();
        static readonly List<ObjetoDeRua> todos = new List<ObjetoDeRua>();
        public static IReadOnlyList<ObjetoDeRua> Todos => todos;
        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        public static void Entrar(ObjetoDeRua o, long celula)
        {
            if (o == null) return;
            todos.Add(o);
            foreach (var c in o.GetComponentsInChildren<Collider>(true)) porColisor[c] = o;
            celulas.TryGetValue(celula, out var n); celulas[celula] = n + 1;
        }
        public static void Sair(ObjetoDeRua o, long celula)
        {
            if (o == null) return;
            todos.Remove(o);
            foreach (var c in o.GetComponentsInChildren<Collider>(true)) porColisor.Remove(c);
            if (celulas.TryGetValue(celula, out var n)) { if (n <= 1) celulas.Remove(celula); else celulas[celula] = n - 1; }
        }
        public static long CelulaDe(Vector3 p) => Chave(Mathf.FloorToInt(p.x / CELULA), Mathf.FloorToInt(p.z / CELULA));

        /// <summary>Algum objeto de rua registrado nas células até <paramref name="raio"/> m de p?</summary>
        public static bool TemPerto(Vector3 p, float raio)
        {
            if (celulas.Count == 0) return false;
            int r = Mathf.CeilToInt(raio / CELULA), cx = Mathf.FloorToInt(p.x / CELULA), cz = Mathf.FloorToInt(p.z / CELULA);
            for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++) if (celulas.ContainsKey(Chave(cx + dx, cz + dz))) return true;
            return false;
        }
        public static ObjetoDeRua Objeto(Collider c) => c != null && porColisor.TryGetValue(c, out var o) && o != null ? o : null;
        public static void AdicionarColisor(Collider c, ObjetoDeRua o) { if (c != null && o != null) porColisor[c] = o; }
    }

    [RequireComponent(typeof(Rigidbody))]
    public class ObjetoDeRua : MonoBehaviour, IRecebeImpacto
    {
        public PresetObjetoRua preset = PresetObjetoRua.Personalizado;
        [Header("object.dat")]
        [Tooltip("Massa (kg).")] public float massa = 25f;
        [Tooltip("Resistência do ar (arrasto linear).")] public float resistenciaAr = 0.05f;
        [Tooltip("Elasticidade 0–1.")] public float elasticidade = 0.2f;
        [Tooltip("% submerso: > 100 flutua (lixeira 120, saco de lixo).")] public float percentSubmerso = 80f;
        [Tooltip("Limite para arrancar (unidade do object.dat). Impulso necessário = limite × escalaForca.")] public float limiteArrancar = 10f;
        [Tooltip("Multiplicador de dano.")] public float multDano = 1f;
        public EfeitoDano efeitoDano = EfeitoDano.Nada;
        public RespostaObjeto resposta = RespostaObjeto.Nenhuma;
        [Header("Conversão")]
        [Tooltip("N·s por unidade de força do object.dat. 10: cone cai com alguém andando (70 kg × 2 m/s = 140), poste (240) só com carro.")]
        public float escalaForca = 10f;
        [Header("Reações")]
        [Tooltip("Resposta 1 (poste): ângulo máximo que dobra na base (graus) antes de soltar.")] public float posteDobraMax = 35f;
        [Tooltip("Resposta 6 (vai-e-vem): mola que traz de volta.")] public float molaPorta = 40f;
        [Tooltip("Efeito 1 (troca modelo): modelo danificado (ativado no impacto).")] public GameObject modeloDanificado;
        [Tooltip("Árvore (object.dat): partícula de folhas a 3 m de altura quando batida.")] public ParticleSystem folhas;
        public float alturaFolhas = 3f;
        [Header("Depois de solto")]
        [Tooltip("Parado no chão, vira obstáculo do NavMesh (NPC contorna).")] public bool viraObstaculo = true;
        [Tooltip("Some (encolhendo) N s depois de derrubado. 0 = fica.")] public float sumirApos = 0f;
        [Tooltip("Sons da batida (vazio = pancada genérica do BancoSons).")] public AudioClip[] somBatida = new AudioClip[0];
        [Range(0.3f, 2f)] public float tomSom = 1f;

        /// <summary>Tipo da tabela (quando instalado pelo InstaladorObjetosRua).</summary>
        [System.NonSerialized] public FichaObjetoRua ficha;

        Rigidbody rb; bool solto; float tParado; NavMeshObstacle obst; long celula; bool registrado; float tSolto;
        public bool Solto => solto;

        static readonly Dictionary<int, PhysicsMaterial> materiais = new Dictionary<int, PhysicsMaterial>();
        static PhysicsMaterial MaterialDe(float elast)
        {
            int k = Mathf.RoundToInt(elast * 100f);
            if (!materiais.TryGetValue(k, out var m) || m == null)
                materiais[k] = m = new PhysicsMaterial("objeto_rua_" + k) { bounciness = elast, bounceCombine = PhysicsMaterialCombine.Maximum, dynamicFriction = 0.5f, staticFriction = 0.6f };
            return m;
        }

        void Reset() { AplicarPreset(); }
        void OnValidate() { if (preset != PresetObjetoRua.Personalizado) AplicarPreset(); }

        /// <summary>Valores do object.dat do GTA IV (tabela MUN-08); itens da favela por analogia (marcados).</summary>
        public void AplicarPreset()
        {
            switch (preset)
            {
                case PresetObjetoRua.Cone:         massa = 25;  limiteArrancar = 10;  efeitoDano = EfeitoDano.Estilhaca; resposta = RespostaObjeto.CaixaPequena; percentSubmerso = 80; break;
                case PresetObjetoRua.LixeiraRua:   massa = 10;  limiteArrancar = 10;  efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.CaixaPequena; percentSubmerso = 120; break;
                case PresetObjetoRua.Hidrante:     massa = 200; limiteArrancar = 100; efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.Nenhuma; percentSubmerso = 50; break;
                case PresetObjetoRua.CaixaCorreio: massa = 150; limiteArrancar = 100; efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.CaixaGrande; percentSubmerso = 50; break;
                case PresetObjetoRua.Parquimetro:  massa = 60;  limiteArrancar = 100; efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.Poste; percentSubmerso = 50; break;
                case PresetObjetoRua.PlacaRua:     massa = 30;  limiteArrancar = 50;  efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.Poste; percentSubmerso = 80; break;
                case PresetObjetoRua.Poste:        massa = 700; limiteArrancar = 240; efeitoDano = EfeitoDano.Quebravel; resposta = RespostaObjeto.Poste; percentSubmerso = 50; break;
                case PresetObjetoRua.ArvoreRua:    massa = 500; limiteArrancar = 201; efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.Poste; percentSubmerso = 90; alturaFolhas = 3f; break;
                case PresetObjetoRua.SacoLixo:     massa = 100; limiteArrancar = 0;   efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.CaixaPequena; percentSubmerso = 120; break;
                // favela (analogia, não está no object.dat): cadeira de bar ≈ caixa pequena leve; portão ≈ porta vai-e-vem; varal ≈ pendurado
                case PresetObjetoRua.CadeiraPlastico: massa = 3; limiteArrancar = 0;  efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.CaixaPequena; percentSubmerso = 150; break;
                case PresetObjetoRua.Portao:       massa = 40;  limiteArrancar = 0;   efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.PortaVaiVem; percentSubmerso = 80; break;
                case PresetObjetoRua.Varal:        massa = 2;   limiteArrancar = 0;   efeitoDano = EfeitoDano.Nada; resposta = RespostaObjeto.Pendurado; percentSubmerso = 150; break;
            }
        }

        /// <summary>Aplica a ficha da tabela (instalação em tempo de jogo). Pode chamar logo depois do AddComponent.</summary>
        public void Configurar(FichaObjetoRua f, TabelaObjetosRua tab)
        {
            ficha = f; preset = PresetObjetoRua.Personalizado;
            massa = f.massa; resistenciaAr = f.resistenciaAr; elasticidade = f.elasticidade; percentSubmerso = f.percentSubmerso;
            limiteArrancar = f.limiteArrancar; resposta = f.resposta; efeitoDano = f.quebra ? EfeitoDano.Quebravel : EfeitoDano.Nada;
            escalaForca = tab != null ? tab.escalaForca : 10f; viraObstaculo = f.viraObstaculo; sumirApos = f.sumirInteiroApos;
            somBatida = f.somBatida; tomSom = f.tomSom;
            Preparar();
        }

        void Awake() { Preparar(); }

        void Preparar()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = Mathf.Max(0.1f, massa);
            rb.linearDamping = resistenciaAr;
            rb.angularDamping = 0.05f;
            if (!solto) rb.isKinematic = true;          // parado até passar do limite
            rb.interpolation = solto ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;   // 600 corpos parados não pagam interpolação
            if (resposta == RespostaObjeto.PortaVaiVem || resposta == RespostaObjeto.Pendurado) { if (!solto) MontarDobradica(); }
            foreach (var c in GetComponentsInChildren<Collider>())
                if (c.sharedMaterial == null && elasticidade > 0f) c.sharedMaterial = MaterialDe(elasticidade);
        }

        void OnEnable()
        {
            celula = RegistroObjetosRua.CelulaDe(transform.position);
            RegistroObjetosRua.Entrar(this, celula); registrado = true;
        }
        void OnDisable() { if (registrado) { RegistroObjetosRua.Sair(this, celula); registrado = false; } }

        void MontarDobradica()
        {
            // porta vai-e-vem / pendurado: gira numa dobradiça e volta com mola (fica dinâmico desde o início)
            var j = gameObject.GetComponent<HingeJoint>(); if (j == null) j = gameObject.AddComponent<HingeJoint>();
            var b = Limites();
            if (resposta == RespostaObjeto.PortaVaiVem) { j.anchor = transform.InverseTransformPoint(new Vector3(b.min.x, b.center.y, b.center.z)); j.axis = Vector3.up; }
            else { j.anchor = transform.InverseTransformPoint(new Vector3(b.center.x, b.max.y, b.center.z)); j.axis = Vector3.right; }
            j.useSpring = true; j.spring = new JointSpring { spring = molaPorta, damper = molaPorta * 0.1f, targetPosition = 0f };
            j.useLimits = true; j.limits = new JointLimits { min = -100f, max = 100f };
            Convexos(); rb.isKinematic = false; rb.interpolation = RigidbodyInterpolation.Interpolate; solto = true;
            LigarPassoFisico();
        }

        public Bounds Limites()
        {
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(transform.position, Vector3.one);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        public void Impacto(float impulso, Vector3 ponto, Vector3 direcao, GameObject autor)
        {
            if (!isActiveAndEnabled) return;
            float f = impulso * multDano;
            if (resposta == RespostaObjeto.PortaTrancada && f < limiteArrancar * escalaForca * 3f) return;   // trancada aguenta 3×
            if (!solto && f < limiteArrancar * escalaForca) return;
            if (folhas != null) { folhas.transform.position = transform.position + Vector3.up * alturaFolhas; folhas.Play(); }
            bool soltouAgora = !solto;
            if (!solto) Soltar(autor);
            if (soltouAgora || f > massa * 2f) SomObjetoRua.Tocar(ponto, somBatida, tomSom * Mathf.Lerp(1.2f, 0.7f, Mathf.InverseLerp(5f, 300f, massa)), Mathf.Clamp01(f / (massa * 8f + 50f)));
            if (efeitoDano == EfeitoDano.TrocaModelo && modeloDanificado != null) { modeloDanificado.SetActive(true); foreach (var r in GetComponents<Renderer>()) r.enabled = false; }
            if (efeitoDano == EfeitoDano.Estilhaca || efeitoDano == EfeitoDano.Quebravel || efeitoDano == EfeitoDano.QuebraNaoVolta)
                if (TryGetComponent<ObjetoQuebravel>(out var q)) { q.Impacto(impulso, ponto, direcao, autor); return; }
            if (ImpactoMundo.SemEmpurrao) return;
            // o impulso que sobrou depois de arrancar vai para o objeto
            float sobra = Mathf.Max(0f, f - limiteArrancar * escalaForca * 0.5f);
            rb.AddForceAtPosition(direcao.normalized * sobra, ponto, ForceMode.Impulse);
        }

        /// <summary>MeshCollider côncavo não pode ir com Rigidbody dinâmico: vira convexo (a malha é legível) antes de soltar.</summary>
        void Convexos()
        {
            foreach (var mc in GetComponentsInChildren<MeshCollider>())
                if (!mc.convex)
                {
                    if (mc.sharedMesh != null && mc.sharedMesh.isReadable) mc.convex = true;
                    else { var b = mc.sharedMesh != null ? mc.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one); var bc = mc.gameObject.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size; bc.sharedMaterial = mc.sharedMaterial; mc.enabled = false; RegistroObjetosRua.AdicionarColisor(bc, this); }
                }
        }

        /// <summary>Renderer que entrou no static batching não se move com o transform: troca por uma cópia móvel (filha) com a malha original.</summary>
        void VisualMovel()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.isPartOfStaticBatch || !r.enabled) continue;
                var m = FraturaProcedural.MalhaOriginal(r); if (m == null) continue;
                var g = new GameObject(r.name + "_movel"); g.layer = r.gameObject.layer;
                g.transform.SetParent(r.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = m;
                var nr = g.AddComponent<MeshRenderer>();
                nr.sharedMaterials = r.sharedMaterials; nr.shadowCastingMode = r.shadowCastingMode; nr.receiveShadows = r.receiveShadows;
                nr.lightProbeUsage = r.lightProbeUsage; nr.reflectionProbeUsage = r.reflectionProbeUsage;
                r.enabled = false;
            }
        }

        void Soltar(GameObject autor)
        {
            solto = true; tSolto = Time.time;
            LigarPassoFisico();
            VisualMovel();
            Convexos();
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.WakeUp();
            if (resposta == RespostaObjeto.Poste)
            {
                // poste/placa dobra na base: junta presa ao chão com limite angular; passou do limite, quebra a junta
                var j = gameObject.AddComponent<ConfigurableJoint>();
                var b = Limites();
                j.anchor = transform.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
                j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
                j.angularXMotion = j.angularZMotion = ConfigurableJointMotion.Limited; j.angularYMotion = ConfigurableJointMotion.Locked;
                j.lowAngularXLimit = new SoftJointLimit { limit = -posteDobraMax }; j.highAngularXLimit = new SoftJointLimit { limit = posteDobraMax };
                j.angularZLimit = new SoftJointLimit { limit = posteDobraMax };
                j.breakForce = massa * 60f; j.breakTorque = massa * 60f;
            }
            // a quebra costuma vir logo depois: começa a fatiar em segundo plano
            if (TryGetComponent<ObjetoQuebravel>(out var q)) q.Preaquecer();
            EventosUrbanos.Anunciar(TipoEvento.ObjetoQuebrado, transform.position, autor, gameObject);
            if (sumirApos > 0f) GerentePedacos.Registrar(gameObject, sumirApos, true);
        }

        // 06/11/2026 (agente KK, 60 fps): o passo de física saiu do FixedUpdate deste componente (990 objetos chamados à toa a cada
        // passo) para o ObjetoDeRuaSolto, colocado só quando o objeto solta. O passo é o mesmo.
        void LigarPassoFisico()
        {
            if (!TryGetComponent<ObjetoDeRuaSolto>(out var s)) s = gameObject.AddComponent<ObjetoDeRuaSolto>();
            s.dono = this;
        }

        /// <summary>Passo de física do objeto solto (chamado pelo <see cref="ObjetoDeRuaSolto"/> no FixedUpdate).</summary>
        internal void PassoFisico()
        {
            if (!solto || rb.isKinematic) return;
            // parado no chão por 1 s: obstáculo do NavMesh (recorta só parado; se voltar a rolar, o recorte sai sozinho)
            if (viraObstaculo && obst == null)
            {
                tParado = rb.linearVelocity.sqrMagnitude < 0.01f && rb.angularVelocity.sqrMagnitude < 0.04f ? tParado + Time.fixedDeltaTime : 0f;
                if (tParado > 1f && Time.time - tSolto > 1.5f) CriarObstaculo();
            }
            // flutuação simples (% submerso > 100 boia): empuxo proporcional à parte abaixo d'água
            if (!NivelAgua(transform.position, out float nivel)) return;
            var b = Limites();
            float sub = Mathf.Clamp01((nivel - b.min.y) / Mathf.Max(0.05f, b.size.y));
            if (sub <= 0f) return;
            float empuxo = -Physics.gravity.y * massa * sub * (percentSubmerso / 100f);
            rb.AddForce(Vector3.up * empuxo, ForceMode.Force);
            rb.linearDamping = Mathf.Lerp(resistenciaAr, 2f, sub);
        }

        void CriarObstaculo()
        {
            var b = Limites();
            if (b.size.y < 0.25f && b.size.x * b.size.z < 0.3f) { viraObstaculo = false; return; }   // miúdo: NPC passa por cima
            obst = gameObject.AddComponent<NavMeshObstacle>();
            obst.shape = NavMeshObstacleShape.Box;
            obst.center = transform.InverseTransformPoint(b.center);
            var s = transform.lossyScale;
            var tam = transform.InverseTransformVector(b.size);
            obst.size = new Vector3(Mathf.Abs(tam.x), Mathf.Abs(tam.y), Mathf.Abs(tam.z)) * 0.9f;
            obst.carving = true; obst.carveOnlyStationary = true; obst.carvingMoveThreshold = 0.2f; obst.carvingTimeToStationary = 0.5f;
        }

        // AguaMundo.Nivel devolve float? — chamado por reflexão (uma vez resolvido) para o staging compilar fora do Unity
        static System.Reflection.MethodInfo nivelAgua; static bool nivelProcurado;
        static readonly object[] arg = new object[1];
        public static bool NivelAgua(Vector3 p, out float nivel)
        {
            nivel = 0f;
            if (!nivelProcurado) { nivelProcurado = true; nivelAgua = System.Type.GetType("PipaVerse.AguaMundo, Assembly-CSharp")?.GetMethod("Nivel"); }
            if (nivelAgua == null) return false;
            arg[0] = p;
            if (nivelAgua.Invoke(null, arg) is float f) { nivel = f; return true; }
            return false;
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.rigidbody == null) return;                          // chão/parede não arrancam
            if (c.rigidbody.isKinematic && rb.isKinematic) return;
            // a física já empurrou: só solta/quebra
            bool antes = ImpactoMundo.SemEmpurrao; ImpactoMundo.SemEmpurrao = true;
            try { Impacto(c.impulse.magnitude, c.GetContact(0).point, -c.GetContact(0).normal, c.gameObject); }
            finally { ImpactoMundo.SemEmpurrao = antes; }
        }
    }

    /// <summary>Som curto de batida/quebra no ponto (3D). Sem clipe próprio: a pancada genérica do BancoSons com tom mais grave.</summary>
    public static class SomObjetoRua
    {
        static float janela; static int naJanela;
        public static void Tocar(Vector3 onde, AudioClip[] clips, float tom, float volume)
        {
            if (volume <= 0.02f) return;
            if (Time.time - janela > 0.25f) { janela = Time.time; naJanela = 0; }
            if (++naJanela > 6) return;                               // engavetamento: no máximo 6 sons a cada 0,25 s
            AudioClip c = null;
            if (clips != null && clips.Length > 0) c = clips[Random.Range(0, clips.Length)];
            if (c == null) { var b = PipaVerse.Audio.BancoSons.Atual; if (b != null) c = PipaVerse.Audio.BancoSons.Um(b.acertoCorpo); tom *= 0.7f; }
            if (c == null) return;
            var g = new GameObject("som_objeto_rua"); g.transform.position = onde;
            var s = g.AddComponent<AudioSource>();
            s.clip = c; s.spatialBlend = 1f; s.minDistance = 2f; s.maxDistance = 40f; s.rolloffMode = AudioRolloffMode.Linear;
            s.volume = Mathf.Clamp01(volume); s.pitch = Mathf.Clamp(tom * Random.Range(0.94f, 1.06f), 0.3f, 2f); s.dopplerLevel = 0f;
            s.Play();
            Object.Destroy(g, c.length / Mathf.Max(0.3f, s.pitch) + 0.1f);
        }
    }
}
