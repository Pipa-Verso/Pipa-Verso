using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva etapa 4 — um morador na chuva (Ambient.dat do GTA IV: guarda-chuva ~50 %, jornal/gola na cabeça, passo apressado).
    /// Toca as animações APROVADAS no Blender (golpes_genies_TODAS_GTA4_APROVADO_2026-10-18.blend) pelo PoseCalculadaGenies, como os
    /// gestos: andar_guarda_chuva (laço de 72 q), parado_guarda_chuva (150 q) e chuva/gola (laço de 60 q). Corpo inteiro andando;
    /// parado ou sentado só da cintura para cima (as pernas seguem a animação normal). O guarda-chuva vai na mão DIREITA pelo
    /// referencial anatômico da mão (punho→médio, mindinho→indicador, palma), POR QUADRO, exatamente como o gerador do lote 6 o
    /// encaixou no oco da mão (Resources/Chuva/objeto_*.json, mão×cabo ≤ 0,1 mm medido na exportação).
    /// O objeto só aparece ou some com o morador FORA DA VISTA (sem pop): quem está à vista e "vai" usar guarda-chuva anda de
    /// gola até sair da vista; quem está à vista com guarda-chuva quando a chuva para fica com ele até sair da vista.
    /// Briga/reação (ReacaoNpc/RevideNpc) têm prioridade: o guarda-chuva cai no chão (física) e a pose sai na hora.
    /// Quem decide o modo de cada um é o ChuvaPedestres.
    /// </summary>
    [DefaultExecutionOrder(21010)]
    public class ChuvaNoNpc : MonoBehaviour, IFontePose, IFontePosePernas
    {
        public enum Modo { Nenhum, GuardaChuva, Gola, Apressado }

        public const string CLIPE_ANDAR_GC = "pose_chuva_andar_guarda_chuva", CLIPE_PARADO_GC = "pose_chuva_parado_guarda_chuva", CLIPE_GOLA = "pose_chuva_gola";
        // medidas da exportação (tools/chuva/etapa4/export/relatorio_export.json): velocidade do pé de apoio no esqueleto do Blender
        const float VNAT_ANDAR_GC = 0.60f, VNAT_GOLA = 0.80f;
        const float PERNA_BLENDER = 0.66783f;          // coxa 0,35829 + canela 0,30954 (esqueleto Genies do Blender)
        const float APRESSADO = 1.35f;

        /// <summary>O que o ChuvaPedestres quer para este morador.</summary>
        [System.NonSerialized] public Modo pedido = Modo.Nenhum;
        /// <summary>Largou o guarda-chuva nesta chuva (briga): não ganha outro até secar.</summary>
        [System.NonSerialized] public bool largou;
        /// <summary>O que está valendo agora (pode esperar sair da vista para trocar).</summary>
        public Modo Atual => atual;

        Modo atual = Modo.Nenhum, pose = Modo.Nenhum;      // pose: o modo cuja pose está na tela (sai misturando)
        Avatares.AvatarJogador av; Morador m; NavegacaoNpc nav; GestosNpc gestos; ReacaoNpc reacao; RevideNpc revide; AgendaNpc agenda;
        PoseCalculadaGenies poseNpc; bool souFonte;
        // 19/10/2026 (teste final): a fonte de verdade do PoseCalculadaGenies (um gesto pode ter pegado a vez e largado)
        static readonly System.Reflection.FieldInfo fiFonte = typeof(PoseCalculadaGenies).GetField("jogador", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        bool FonteMinha => poseNpc != null && poseNpc.enabled && (fiFonte == null || ReferenceEquals(fiFonte.GetValue(poseNpc), this));
        float peso, mistura /* 1 = andando */, pesoPernas, quadroA, quadroB, escala = -1f;
        bool mexeuVelocidade; float velAntes;
        GameObject guarda; Renderer[] rGuarda; SkinnedMeshRenderer corpo;

        // ---------------------------------------------------------------- dados (uma vez por jogo)
        [System.Serializable] class QuadroGc { public float[] c, z, y; public float s; }
        [System.Serializable] class ObjetoGc { public string objeto; public int quadros; public QuadroGc[] quadro; }
        static ObjetoGc encAndar, encParado; static bool leuEnc; static GameObject pfGuarda; static bool leuPf;
        static readonly Dictionary<string, Vector3> centros = new Dictionary<string, Vector3>();

        static void LerDados()
        {
            if (leuEnc) return; leuEnc = true;
            var a = Resources.Load<TextAsset>("Chuva/objeto_andar_guarda_chuva"); if (a != null) encAndar = JsonUtility.FromJson<ObjetoGc>(a.text);
            var p = Resources.Load<TextAsset>("Chuva/objeto_parado_guarda_chuva"); if (p != null) encParado = JsonUtility.FromJson<ObjetoGc>(p.text);
            if (encAndar == null || encParado == null) Debug.LogWarning("[Chuva etapa 4] faltam Resources/Chuva/objeto_*_guarda_chuva.json");
        }

        /// <summary>Animações e guarda-chuva instalados (sem eles, o ChuvaPedestres usa só "passo apressado").</summary>
        public static bool Pronto
        {
            get
            {
                LerDados();
                return encAndar != null && encParado != null && PoseCalculadaGenies.Quadros(CLIPE_ANDAR_GC) > 1
                       && PoseCalculadaGenies.Quadros(CLIPE_PARADO_GC) > 1 && PoseCalculadaGenies.Quadros(CLIPE_GOLA) > 1 && Prefab() != null;
            }
        }

        static GameObject Prefab()
        {
            if (!leuPf) { leuPf = true; pfGuarda = Resources.Load<GameObject>("Chuva/GuardaChuva"); if (pfGuarda == null) Debug.LogWarning("[Chuva etapa 4] falta Resources/Chuva/GuardaChuva.glb"); }
            return pfGuarda;
        }

        /// <summary>Quadril médio no chão (x, z) do clipe: a animação foi feita parada no lugar com o quadril 12 cm atrás da origem;
        /// o corpo é centrado no agente do NavMesh.</summary>
        static Vector3 Centro(string clipe)
        {
            if (centros.TryGetValue(clipe, out var c)) return c;
            int n = PoseCalculadaGenies.Quadros(clipe); var s = Vector3.zero;
            for (int i = 0; i < n; i++) s += PoseCalculadaGenies.QuadrilEm(clipe, i);
            if (n > 0) s /= n; s.y = 0f;
            centros[clipe] = s; return s;
        }

        // ---------------------------------------------------------------- IFontePose
        static bool ComPose(Modo md) => md == Modo.GuardaChuva || md == Modo.Gola;
        public bool PoseAtiva => ComPose(pose) && peso > 0.001f && souFonte && !Prioridade;
        public string PoseClipe => pose == Modo.Gola ? CLIPE_GOLA : (mistura > 0.001f ? CLIPE_ANDAR_GC : CLIPE_PARADO_GC);
        public float PosePeso => peso;
        public float PoseQuadro => pose == Modo.GuardaChuva && mistura <= 0.001f ? quadroB : quadroA;
        public Vector3 PoseOrigem => transform.position - PoseRot * (Centro(PoseClipe) * Esc);
        public Quaternion PoseRot => Tri.Rot(m != null ? m.Yaw : Tri.YawDe(transform));
        // guarda-chuva: andar ↔ parado misturados (os dois em laço, cada um no seu quadro)
        bool Transicao => pose == Modo.GuardaChuva && mistura > 0.001f && mistura < 0.999f;
        public string PoseClipe2 => Transicao ? CLIPE_PARADO_GC : null;
        public float PoseMistura => Transicao ? 1f - mistura : 0f;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => Transicao;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => quadroB;
        public Vector3 PoseOrigem2 => transform.position - PoseRot * (Centro(CLIPE_PARADO_GC) * Esc);
        public Quaternion PoseRot2 => PoseRot;
        public float PoseEscala => Esc;
        public float PosePesoPernas => pesoPernas;
        float Esc => escala > 0f ? escala : 1f;

        bool Prioridade
        {
            get
            {
                if (reacao == null) reacao = GetComponent<ReacaoNpc>();
                if (revide == null) revide = GetComponent<RevideNpc>();
                return (reacao != null && reacao.Ativo) || (revide != null && revide.Ativo);
            }
        }

        void Awake()
        {
            av = GetComponent<Avatares.AvatarJogador>(); m = GetComponent<Morador>(); nav = GetComponent<NavegacaoNpc>();
            gestos = GetComponent<GestosNpc>(); agenda = GetComponent<AgendaNpc>();
            LerDados();
        }

        /// <summary>Andando de pé na rua (não sentado/numa atividade da agenda que anima o corpo).</summary>
        bool Ocupado()
        {
            if (nav != null && (nav.AgendaAnima || !nav.Ativa)) return true;
            if (GetComponent<OcupanteCenario>() != null) return true;
            return false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Prioridade)
            {
                if (guarda != null) Largar();
                if (atual != Modo.Nenhum) { RestaurarVelocidade(); atual = Modo.Nenhum; }
                pose = Modo.Nenhum; peso = 0f; souFonte = false;
                return;
            }
            // troca de modo: o objeto só aparece/some fora da vista
            var quer = pedido;
            if (quer == Modo.GuardaChuva && (largou || !Pronto)) quer = Pronto ? Modo.Gola : Modo.Apressado;
            if (quer == Modo.Gola && !Pronto) quer = Modo.Apressado;
            bool escondido = VistaCamera.Escondido(transform.position, 30f);
            if (quer != atual)
            {
                bool tiraObjeto = atual == Modo.GuardaChuva, poeObjeto = quer == Modo.GuardaChuva;
                if ((tiraObjeto || poeObjeto) && !escondido)
                {
                    // à vista: quem vai pegar o guarda-chuva se protege com a gola por enquanto; quem tem, fica com ele
                    if (poeObjeto && atual != Modo.Gola && Pronto) Trocar(Modo.Gola);
                }
                else Trocar(quer);
            }

            // velocidade de caminhada
            bool emGrupo = GetComponent<GrupoNpc>() != null || (nav != null && ControleMorador.EhChefeDeGrupo(nav));
            if (nav != null && !emGrupo && nav.Ativa)
            {
                float v = atual == Modo.GuardaChuva ? VNAT_ANDAR_GC * Esc : atual == Modo.Gola ? VNAT_GOLA * Esc : atual == Modo.Apressado ? nav.VelocidadeBase * APRESSADO : -1f;
                if (v > 0f)
                {
                    if (!mexeuVelocidade) { mexeuVelocidade = true; velAntes = nav.VelocidadeBase; }
                    nav.DefinirVelocidade(Mathf.Clamp(v, 0.6f, 2.2f));
                }
            }
            if (atual == Modo.Nenhum) RestaurarVelocidade();
            if (guarda != null && atual != Modo.GuardaChuva && escondido) TirarObjeto();
            if (ComPose(atual)) pose = atual;
            if (!ComPose(pose)) { peso = 0f; return; }

            // pose: fonte do PoseCalculadaGenies (os gestos — celular, aceno — não tocam com guarda-chuva/gola na chuva)
            if (av == null || !av.Pronto || av.Raiz == null) return;
            if (escala < 0f) MedirEscala();
            if (gestos != null && gestos.Atual != GestosNpc.Gesto.Nenhum && ComPose(atual)) { gestos.Parar(); souFonte = false; }
            if (souFonte && !FonteMinha) souFonte = false;                     // outro (gesto) pegou e largou a fonte: retoma abaixo
            if (!souFonte && (gestos == null || gestos.Livre))
            {
                if (poseNpc == null) { poseNpc = av.Raiz.GetComponent<PoseCalculadaGenies>(); if (poseNpc == null) poseNpc = av.Raiz.gameObject.AddComponent<PoseCalculadaGenies>(); }
                poseNpc.enabled = true; poseNpc.Configurar(this, av.Raiz); souFonte = true;
            }
            var vel = nav != null ? nav.Velocidade : Vector3.zero; vel.y = 0f; float vm = vel.magnitude;
            bool ocupado = Ocupado();
            bool andando = !ocupado && vm > (mistura > 0.5f ? 0.12f : 0.25f);
            mistura = Mathf.MoveTowards(mistura, andando ? 1f : 0f, dt / 0.35f);
            pesoPernas = Mathf.MoveTowards(pesoPernas, ocupado ? 0f : (pose == Modo.Gola ? mistura : 1f), dt / 0.35f);
            // entra em 0,5 s; sai em 0,5 s (chuva parou / passou a só apressar o passo) e só então larga a fonte
            peso = Mathf.MoveTowards(peso, ComPose(atual) ? 1f : 0f, dt / 0.5f);
            if (peso <= 0.001f && !ComPose(atual)) { pose = Modo.Nenhum; return; }
            // quadros: o andar no ritmo da velocidade real (pé sem patinar), o parado em tempo real
            float vnat = (pose == Modo.Gola ? VNAT_GOLA : VNAT_ANDAR_GC) * Esc;
            string cA = pose == Modo.Gola ? CLIPE_GOLA : CLIPE_ANDAR_GC;
            int nA = PoseCalculadaGenies.Quadros(cA), nB = PoseCalculadaGenies.Quadros(CLIPE_PARADO_GC);
            if (nA > 1 && (andando || pose == Modo.GuardaChuva)) quadroA = Mathf.Repeat(quadroA + dt * 30f * (andando ? Mathf.Clamp(vm / Mathf.Max(0.2f, vnat), 0.6f, 1.5f) : 1f), nA);
            if (nB > 1) quadroB = Mathf.Repeat(quadroB + dt * 30f, nB);
        }

        void Trocar(Modo novo)
        {
            if (atual == Modo.GuardaChuva && novo != Modo.GuardaChuva) TirarObjeto();
            if (novo == Modo.GuardaChuva) PorObjeto();
            if ((pose == Modo.Gola && novo == Modo.GuardaChuva) || (pose == Modo.GuardaChuva && novo == Modo.Gola)) peso = Mathf.Min(peso, 0.5f);   // troca de pose (fora da vista)
            atual = novo;
            if (novo == Modo.Nenhum) RestaurarVelocidade();
        }

        void RestaurarVelocidade()
        {
            if (!mexeuVelocidade) return;
            mexeuVelocidade = false;
            if (nav != null && GetComponent<GrupoNpc>() == null) nav.DefinirVelocidade(velAntes > 0.1f ? velAntes : nav.VelocidadeBase);
        }

        void MedirEscala()
        {
            var an = av.AnimatorVisivel; if (an == null || !an.isHuman) return;
            var a = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var b = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var c = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (a == null || b == null || c == null) return;
            float perna = Vector3.Distance(a.position, b.position) + Vector3.Distance(b.position, c.position);
            escala = Mathf.Clamp(perna / PERNA_BLENDER, 0.7f, 1.8f);
        }

        // ---------------------------------------------------------------- guarda-chuva
        void PorObjeto()
        {
            if (guarda != null) return;
            var pf = Prefab(); if (pf == null) return;
            guarda = Instantiate(pf, transform);
            guarda.name = "GuardaChuva_npc";
            foreach (var c in guarda.GetComponentsInChildren<Collider>()) Destroy(c);
            rGuarda = guarda.GetComponentsInChildren<Renderer>();
            foreach (var r in rGuarda)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                // pano azul-marinho escuro como no Blender (o glb só levou a textura clara da trama)
                var ms = r.materials;
                foreach (var m in ms)
                    if (m != null && m.name.StartsWith("GC_nailon"))
                    {
                        var cor = new Color(0.018f, 0.032f, 0.078f).gamma;   // linear do Blender → cor de material (sRGB)
                        if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", cor);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
                    }
                r.materials = ms;
            }
            guarda.SetActive(false);
        }

        void TirarObjeto() { if (guarda != null) Destroy(guarda); guarda = null; rGuarda = null; }

        /// <summary>Briga: o guarda-chuva cai da mão (física leve) e some em 25 s.</summary>
        void Largar()
        {
            var g = guarda; guarda = null; rGuarda = null; largou = true;
            if (g == null) return;
            if (!g.activeSelf) { Destroy(g); return; }
            g.transform.SetParent(null, true);
            var col = g.AddComponent<CapsuleCollider>(); col.direction = 1; col.radius = 0.12f * g.transform.lossyScale.x; col.height = 0.85f; col.center = new Vector3(0f, 0.35f, 0f);
            var rb = g.AddComponent<Rigidbody>(); rb.mass = 0.45f; rb.linearDamping = 1.2f; rb.angularDamping = 0.8f;
            rb.AddForce(transform.forward * 0.6f + Vector3.up * 0.4f, ForceMode.VelocityChange);
            Destroy(g, 25f);
        }

        bool CorpoVisivel()
        {
            if (av == null || av.Raiz == null || !av.Raiz.gameObject.activeInHierarchy) return false;
            if (corpo == null) corpo = av.Raiz.GetComponentInChildren<SkinnedMeshRenderer>();
            return corpo != null && corpo.enabled && GetComponent<ControleMorador.Recolhido>() == null && (agenda == null || !agenda.Escondido);
        }

        void LateUpdate()
        {
            // depois do PoseCalculadaGenies (20000): os ossos já estão na pose final
            if (guarda == null) return;
            // só com a pose de chuva aplicada de verdade (senão o guarda-chuva fica pendurado na mão de braço caído)
            bool mostrar = atual == Modo.GuardaChuva && peso > 0.05f && PoseAtiva && FonteMinha && CorpoVisivel() && encAndar != null && encParado != null;
            if (guarda.activeSelf != mostrar) guarda.SetActive(mostrar);
            if (!mostrar) return;
            var an = av.AnimatorVisivel; if (an == null) return;
            var mao = an.GetBoneTransform(HumanBodyBones.RightHand); var med = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var ind = an.GetBoneTransform(HumanBodyBones.RightIndexProximal); var min = an.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (mao == null || med == null || ind == null || min == null) return;
            Colocar(an, mao, med, ind, min);
            if (!AjusteGuardaChuva) return;
            // escolhe inclinação/escala; a inclinação é aplicada no PULSO (a mão gira com o cabo dentro dela) e o objeto é recolocado
            Ajustar(an, out float th, out float k);
            if (th > 0.1f) { mao.RotateAround(mao.position, transform.forward, -th); Colocar(an, mao, med, ind, min); }
            guarda.transform.localScale *= k;
            var cab = an.GetBoneTransform(HumanBodyBones.Head);
            if (cab != null) { Medir(guarda.transform, cab, out var f, out var h); FolgaCabeloCm = f * 100f; HasteLadoCm = h * 100f; }
            InclinacaoGraus = th; DiametroCm = 2f * R_MOD * guarda.transform.lossyScale.x * 100f;
            DedosCaboMm = MedirDedos(an);
        }

        /// <summary>Menor distância (mm) dos ossos dos dedos da mão direita ao eixo do cabo, menos o raio do cabo (12 mm) — para o
        /// teste: igual com e sem inclinação = o cabo não gira dentro da mão.</summary>
        [System.NonSerialized] public float DedosCaboMm;
        float MedirDedos(Animator an)
        {
            var t = guarda.transform; float esc = t.lossyScale.x; float menor = 9f;
            var ossos = new[] { HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightThumbDistal };
            foreach (var o in ossos)
            {
                var b = an.GetBoneTransform(o); if (b == null) continue;
                var l = t.InverseTransformPoint(b.position);
                if (l.y < -0.16f || l.y > 0.10f) continue;                        // só na altura do cabo
                menor = Mathf.Min(menor, Mathf.Sqrt(l.x * l.x + l.z * l.z) * esc - 0.012f * esc);
            }
            return menor * 1000f;
        }

        void Colocar(Animator an, Transform mao, Transform med, Transform ind, Transform min)
        {
            var W = mao.position; var e = med.position - W; float Lm = e.magnitude; if (Lm < 1e-4f) return; e /= Lm;
            var lg = ind.position - min.position; lg = (lg - e * Vector3.Dot(lg, e)).normalized;
            var pa = Vector3.Cross(e, lg).normalized;                     // palma (espelho do Blender: lá −eixo×larg)
            Vector3 V(float[] c) => e * c[0] + lg * c[1] + pa * c[2];
            // encaixe do quadro atual (andar ↔ parado misturados como a pose)
            Enc(encAndar, quadroA, V, out var ca, out var za, out var ya, out var sa);
            Enc(encParado, quadroB, V, out var cb, out var zb, out var yb0, out var sb);
            float w = mistura;
            var centro = Vector3.Lerp(cb, ca, w);
            var haste = Vector3.Slerp(zb, za, w).normalized;
            var yb = Vector3.Slerp(yb0, ya, w).normalized;
            float s = Mathf.Lerp(sb, sa, w);
            // glTF → Unity: Z do Blender (haste) = +Y local; Y do Blender = −Z local
            guarda.transform.SetPositionAndRotation(W + centro * Lm, Quaternion.LookRotation(-yb, haste));
            float pai = guarda.transform.parent != null ? Mathf.Max(1e-4f, guarda.transform.parent.lossyScale.x) : 1f;
            guarda.transform.localScale = Vector3.one * (s * Lm / pai);
        }

        // ---------------------------------------------------------------- ajuste do guarda-chuva ao corpo (19/10/2026)
        /// <summary>Liga o ajuste (tamanho, inclinação para o lado, cor). Desligado = encaixe cru do Blender (para comparar).</summary>
        public static bool AjusteGuardaChuva = true;
        const float R_MOD = 0.50f, ARO_MOD = 0.465f;               // raio da cúpula e altura do aro sobre a pegada (unidades do glb)
        float topoCabelo = -1f;                                     // topo da malha da cabeça/cabelo acima do osso Head (m)
        /// <summary>Folga medida neste quadro entre o aro da cúpula e o topo do cabelo (cm) e diâmetro (cm) — para o teste.</summary>
        [System.NonSerialized] public float FolgaCabeloCm, DiametroCm, InclinacaoGraus, HasteLadoCm;

        // pontos da malha da cabeça/cabelo (topo e volta), no espaço do osso Head
        Vector3[] pontosCabeca;
        void MedirCabelo(Animator an, Transform cab)
        {
            topoCabelo = 0.14f;
            var assado = new Mesh(); var lista = new List<Vector3>(); float melhor = float.MinValue;
            foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || !smr.enabled) continue;
                smr.BakeMesh(assado, true);
                var v = assado.vertices; var M = smr.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length; i += 2)
                {
                    var w = M.MultiplyPoint3x4(v[i]);
                    var d = w - cab.position;
                    if (d.y < -0.02f || new Vector2(d.x, d.z).sqrMagnitude > 0.30f * 0.30f) continue;   // da altura do osso da cabeça para cima
                    if (w.y > melhor) melhor = w.y;
                    lista.Add(cab.InverseTransformPoint(w));
                }
            }
            Destroy(assado);
            if (melhor > cab.position.y) topoCabelo = melhor - cab.position.y;
            // fica com no máx. ~300 pontos (os mais altos e os da volta), para o teste por quadro ser barato
            lista.Sort((x, y) => y.y.CompareTo(x.y));
            if (lista.Count > 300) { var r = new List<Vector3>(); for (int i = 0; i < 300; i++) r.Add(lista[i * lista.Count / 300]); lista = r; }
            pontosCabeca = lista.ToArray();
        }

        // altura (no eixo do modelo) da parte de baixo do pano a uma distância r do eixo — mesmo perfil do gerador do Blender
        static float Perfil(float r) => (0.065f + 0.62f) - 0.22f * Mathf.Pow(Mathf.Clamp01(r / R_MOD), 1.8f) - 0.012f;

        // menor folga (m) entre o pano e os pontos do cabelo que ficam embaixo da cúpula; e menor distância (m) haste×cabelo
        void Medir(Transform t, Transform cab, out float folga, out float haste)
        {
            folga = 9f; haste = 9f; if (pontosCabeca == null) return;
            float esc = t.lossyScale.x; var inv = t.worldToLocalMatrix;
            foreach (var pl in pontosCabeca)
            {
                var w = cab.TransformPoint(pl); var l = inv.MultiplyPoint3x4(w);   // espaço do modelo (haste = +Y)
                float r = Mathf.Sqrt(l.x * l.x + l.z * l.z);
                if (r < R_MOD * 0.92f && l.y > 0f) folga = Mathf.Min(folga, (Perfil(r) - l.y) * esc);
                if (l.y > -0.05f && l.y < Perfil(r)) haste = Mathf.Min(haste, r * esc - 0.0055f * esc);
            }
        }

        void Ajustar(Animator an, out float thOut, out float kOut)
        {
            thOut = 0f; kOut = 1f;
            var cab = an.GetBoneTransform(HumanBodyBones.Head); if (cab == null) return;
            if (topoCabelo < 0f) MedirCabelo(an, cab);
            var t = guarda.transform;
            float esc0 = t.lossyScale.x;
            float topo = cab.position.y + topoCabelo;
            float alt = Mathf.Max(0.8f, topo - transform.position.y);
            float diam = Mathf.Clamp(alt * 0.68f, 0.85f, 1.05f);
            float k0 = Mathf.Clamp(diam / (2f * R_MOD * esc0), 0.7f, 1.8f);
            var rot0 = t.rotation; var esc0v = t.localScale; var fr = transform.forward;
            // procura: inclinação para fora 0–22° e escala até +12 %: a primeira que dá folga ≥ 9 cm e haste ≥ 3 cm fora do cabelo
            float melhorNota = float.MinValue; float melhorTh = 0f, melhorK = k0, mf = 0f, mh = 0f;
            float[] incl = { 0f, 6f, 12f, 17f, 22f }; float[] kk = { 1f, 1.06f, 1.12f };
            foreach (var km in kk)
                foreach (var th in incl)
                {
                    t.localScale = esc0v * (k0 * km); t.rotation = Quaternion.AngleAxis(-th, fr) * rot0;
                    Medir(t, cab, out var f, out var h);
                    bool ok = f >= 0.09f && h >= 0.03f;
                    float nota = (ok ? 100f : 0f) + Mathf.Min(f, 0.15f) * 10f + Mathf.Min(h, 0.08f) * 10f - th * 0.01f - km;
                    if (nota > melhorNota) { melhorNota = nota; melhorTh = th; melhorK = k0 * km; mf = f; mh = h; }
                    if (ok && km == 1f && th == 0f) break;
                }
            t.localScale = esc0v; t.rotation = rot0;           // a inclinação vai para o pulso (quem chama)
            // LEI objetos sólidos: aumentar o objeto engrossa o cabo dentro da mão (raio 12 mm do modelo). Só deixa crescer até o
            // cabo engrossar 1 mm — o encaixe mão×cabo aprovado no Blender (≤ 0,1 mm) continua sem dedo atravessando.
            float kMax = 1f + 0.001f / Mathf.Max(1e-4f, 0.012f * esc0);
            thOut = melhorTh; kOut = Mathf.Min(melhorK, kMax);
        }

        /// <summary>Encaixe no quadro fracionário q (laço): interpola entre o quadro de baixo e o de cima.</summary>
        static void Enc(ObjetoGc o, float q, System.Func<float[], Vector3> V, out Vector3 c, out Vector3 z, out Vector3 y, out float s)
        {
            int n = o.quadro.Length; int a = ((int)Mathf.Floor(q) % n + n) % n, b = (a + 1) % n; float t = q - Mathf.Floor(q);
            var A = o.quadro[a]; var B = o.quadro[b];
            c = Vector3.Lerp(V(A.c), V(B.c), t);
            z = Vector3.Slerp(V(A.z).normalized, V(B.z).normalized, t).normalized;
            y = Vector3.Slerp(V(A.y).normalized, V(B.y).normalized, t).normalized;
            s = Mathf.Lerp(A.s, B.s, t);
        }

        void OnDisable()
        {
            RestaurarVelocidade();
            if (guarda != null) guarda.SetActive(false);
            atual = pose = Modo.Nenhum; peso = 0f; souFonte = false;
        }

        void OnDestroy() { TirarObjeto(); }
    }
}
