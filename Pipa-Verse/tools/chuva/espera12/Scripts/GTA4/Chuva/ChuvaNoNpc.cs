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
            foreach (var r in rGuarda) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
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
