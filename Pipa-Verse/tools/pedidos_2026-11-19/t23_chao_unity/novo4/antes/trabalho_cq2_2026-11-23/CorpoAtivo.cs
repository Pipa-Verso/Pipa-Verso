using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace PipaVerse.GTA4
{
    // EXE-16: equivalente viável do euphoria (NaturalMotion) no Unity — ragdoll ATIVO misto (animação + física).
    // Um esqueleto de sombra (16 corpos rígidos + ConfigurableJoint) segue a pose animada por molas (slerpDrive, como o setStiffness
    // do NM) e, quando algo acontece, a física assume e devolve a pose aos ossos visíveis com um peso de mistura (BlendFromNM 2117).
    // "Queda na rua" igual ao GTA IV (15/10): atropelamento (pelo vetor e velocidade do carro, com capô), golpe forte/nocaute,
    // empurrão/esbarrão (cambaleia com passos de recuperação), tropeço no meio-fio, queda de altura (moinho + pedalar + catchFall)
    // e queda de bicicleta (NMJumpRollFromRoadVehicle). Depois LEVANTA: posição no chão pela pelve/peito → raiz alinhada →
    // mistura da pose do ragdoll para o 1º quadro do clipe (0,4 s) → clipe (CorpoAtivo.Levantar.cs).
    // LEI DE BIOMECÂNICA: toda junta tem limite anatômico (LimitesAnatomicos) na ConfigurableJoint E a pose escrita nos ossos
    // visíveis é presa nos mesmos limites (referencial F) e depois no espaço de músculos do Humanoid (ProtecaoMusculos).
    // 15/10 — CONSERTO DO ATROPELAMENTO (Eduardo reprovou: corpo distorcido, colisão atrasada, travando):
    //  • junta física com a torção do PhysX EM VOLTA DO OSSO (a mesma decomposição da lei) e cone de balanço centrado no meio da
    //    faixa de flexão — antes o eixo de torção do PhysX era o de flexão e a pose visível era presa CONTRA a física;
    //  • esqueleto físico PRÉ-MONTADO (cinemático, dormindo), no máximo 1 por quadro — nunca no quadro do impacto;
    //  • zero alocação por quadro (buffers fixos), avisos 1× por junta por sessão (sem stack trace) e contador no relatório;
    //  • CPU por quadro medida (ms) e, no teste medido, bytes alocados por quadro.
    // DESEMPENHO: só quem está a menos de 30 m da câmera vira físico, com teto de corpos físicos simultâneos (o jogador sempre entra);
    // quem é recusado devolve false e o chamador usa a reação animada antiga (ReacaoNpc).
    // Montado em tempo de jogo pelo esqueleto Humanoid (os avatares Genies/AvatarProprio são montados em Play; não há prefab).
    [DefaultExecutionOrder(10000)]
    public partial class CorpoAtivo : MonoBehaviour, IReceptorImpacto   // IReceptorImpacto = GTA4\Luta\TiposLuta.cs
    {
        [SerializeField] Animator animator;                 // vazio = AvatarJogador.AnimatorVisivel ou o 1º Animator humanoide abaixo
        [SerializeField] ParametrosQueda parametros;         // vazio = ParametrosQueda.Padrao
        [SerializeField] int camadaCorpo = 13;              // camada "CorpoAtivo" (ver 06_corpo_policia.md)
        [SerializeField] MonoBehaviour[] pausarAoCair;      // IA/locomoção extras desligadas enquanto o corpo está no chão
        [SerializeField] bool detectarQuedaAlta = true;     // NMHighFall automático ao cair de altura
        [SerializeField] bool medirJuntas = true;           // registra o pior ângulo de cada junta (teste da lei)
        [SerializeField] bool protegerPorMusculos = true;   // 2ª camada da lei na pose visível (espaço de músculos do Humanoid)
        [SerializeField] float dormirApos = 3f;             // s parado e animado → física desligada (custo zero)

        public event Action<CorpoAtivo> AoCair, AoLevantar;
        public event Action<Vector3> AoPedirPasso;          // configureBalance: a locomoção pode dar o passo com a animação existente

        public EstadoCorpo Estado { get; private set; } = EstadoCorpo.Animado;
        public TarefaNM TarefaAtual { get; private set; } = TarefaNM.Controlador;
        public VarianteNM VarianteAtual { get; private set; }
        public TipoQueda TipoQuedaAtual { get; private set; }
        public bool Montado => partes != null;
        public bool NoChao => Estado == EstadoCorpo.Caido || Estado == EstadoCorpo.QuedaAlta;
        /// <summary>O corpo físico está cuidando desta pessoa (a reação animada antiga não deve começar).</summary>
        public bool Ocupado => acordado && (Estado != EstadoCorpo.Animado || peso > 0.05f);
        public bool EhJogador => jog != null;
        public bool Acordado => acordado;
        public int Camada => camadaCorpo;
        public ParametrosQueda P => parametros != null ? parametros : ParametrosQueda.Padrao;
        public Animator AnimatorVisivel => animator;

        // ------------------------------------------------------------------ definição das partes
        enum Mov { Frente, Tras, Baixo, Palma }
        struct Def
        {
            public ParteCorpo id; public HumanBodyBones osso, alt, filho, filhoAlt; public int pai; public Mov mov; public float massa, raio;
            public Def(ParteCorpo i, HumanBodyBones o, HumanBodyBones a, int p, HumanBodyBones f, HumanBodyBones fa, Mov m, float ms, float r)
            { id = i; osso = o; alt = a; pai = p; filho = f; filhoAlt = fa; mov = m; massa = ms; raio = r; }
        }
        const HumanBodyBones NADA = HumanBodyBones.LastBone;
        static readonly Def[] Defs =
        {
            new Def(ParteCorpo.Quadril,    HumanBodyBones.Hips,          NADA, -1, HumanBodyBones.Spine,       NADA, Mov.Frente, 0.16f, 0.12f),
            new Def(ParteCorpo.Lombar,     HumanBodyBones.Spine,         NADA, 0,  HumanBodyBones.UpperChest,  HumanBodyBones.Chest, Mov.Frente, 0.15f, 0.11f),
            new Def(ParteCorpo.Peito,      HumanBodyBones.UpperChest,    HumanBodyBones.Chest, 1, HumanBodyBones.Neck, HumanBodyBones.Head, Mov.Frente, 0.19f, 0.12f),
            new Def(ParteCorpo.Cabeca,     HumanBodyBones.Head,          NADA, 2,  NADA,                       NADA, Mov.Frente, 0.08f, 0.10f),
            new Def(ParteCorpo.CoxaE,      HumanBodyBones.LeftUpperLeg,  NADA, 0,  HumanBodyBones.LeftLowerLeg, NADA, Mov.Frente, 0.10f, 0.075f),
            new Def(ParteCorpo.CanelaE,    HumanBodyBones.LeftLowerLeg,  NADA, 4,  HumanBodyBones.LeftFoot,    NADA, Mov.Tras,   0.045f, 0.055f),
            new Def(ParteCorpo.PeE,        HumanBodyBones.LeftFoot,      NADA, 5,  HumanBodyBones.LeftToes,    NADA, Mov.Baixo,  0.015f, 0.045f),
            new Def(ParteCorpo.CoxaD,      HumanBodyBones.RightUpperLeg, NADA, 0,  HumanBodyBones.RightLowerLeg, NADA, Mov.Frente, 0.10f, 0.075f),
            new Def(ParteCorpo.CanelaD,    HumanBodyBones.RightLowerLeg, NADA, 7,  HumanBodyBones.RightFoot,   NADA, Mov.Tras,   0.045f, 0.055f),
            new Def(ParteCorpo.PeD,        HumanBodyBones.RightFoot,     NADA, 8,  HumanBodyBones.RightToes,   NADA, Mov.Baixo,  0.015f, 0.045f),
            new Def(ParteCorpo.BracoE,     HumanBodyBones.LeftUpperArm,  NADA, 2,  HumanBodyBones.LeftLowerArm, NADA, Mov.Frente, 0.028f, 0.048f),
            new Def(ParteCorpo.AntebracoE, HumanBodyBones.LeftLowerArm,  NADA, 10, HumanBodyBones.LeftHand,    NADA, Mov.Frente, 0.016f, 0.042f),
            new Def(ParteCorpo.MaoE,       HumanBodyBones.LeftHand,      NADA, 11, HumanBodyBones.LeftMiddleProximal, NADA, Mov.Palma, 0.006f, 0.035f),
            new Def(ParteCorpo.BracoD,     HumanBodyBones.RightUpperArm, NADA, 2,  HumanBodyBones.RightLowerArm, NADA, Mov.Frente, 0.028f, 0.048f),
            new Def(ParteCorpo.AntebracoD, HumanBodyBones.RightLowerArm, NADA, 13, HumanBodyBones.RightHand,   NADA, Mov.Frente, 0.016f, 0.042f),
            new Def(ParteCorpo.MaoD,       HumanBodyBones.RightHand,     NADA, 14, HumanBodyBones.RightMiddleProximal, NADA, Mov.Palma, 0.006f, 0.035f),
        };

        class Parte
        {
            public ParteCorpo id; public int pai; public Transform osso; public HumanBodyBones humano; public Rigidbody rb; public ConfigurableJoint junta; public Collider col;
            public Quaternion r0;          // rotação de repouso (pose T) relativa ao pai — zero da LEI
            public Quaternion r0j;         // rotação relativa no zero da JUNTA (centro da faixa: Dc · r0)
            public Quaternion F;           // referencial anatômico no espaço do pai (x = eixo de flexão, y = osso, z = sentido da flexão)
            public Quaternion espJunta;    // worldToJointSpace (espaço local do filho)
            public LimitesAnatomicos.LimiteFisico lf;   // limites que foram para a ConfigurableJoint
            public Quaternion animRot; public Vector3 animPos, animPosAnt;
            public float massa, raio, rigidez = 11f, mult = 1f, multAlvo = 1f, extraPeso;
            public float amortPassivo;     // N·m·s/rad: freio passivo da junta (músculo relaxado), ver AmortecimentoPassivo
            public bool temAlvo; public Quaternion alvoLocal;   // alvo procedural (braços no CatchFall, moinho no HighFall…)
            public float sinalBaixo = 1f;  // +1 se 'lado' positivo leva o osso para baixo (braços: os dois lados iguais)
            public Vector3 piorFisica, piorVisivel; public int foraFisica, foraVisivel;
        }

        Parte[] partes;
        Quaternion[] finalRot;         // buffer fixo do Escrever (antes: new Quaternion[] a cada LateUpdate)
        Collider[] colisores = Array.Empty<Collider>();
        Transform sombra;
        ProtecaoMusculos protecao;
        Vector3 cimaMundo = Vector3.up, frenteLocalPeito;
        float escala = 1f, peso, pesoAlvo, velPeso = 6f, massaCorpo = 70f, alturaQuadrilEmPe = 0.95f;
        float tEstado, tParado, tDormir, suporte, dtAnim = 1f / 60f;
        bool acordado, cinematico = true, rolando, congeladoPose;
        Vector3 direcaoQueda;
        ParametrosQueda pq;
        PBodyBalance bb; PConfigureBalance cb; PCatchFall cf; PHighFall hf; PRollDownStairs rd; PShot sh; PBrace br; PJumpRoll jr; PFlinch fl;
        float fimEstado;              // s em que o estado temporário (flinch/cambalear/apoio) acaba
        int maoAlcance = -1; Vector3 feridaLocal; int parteFerida = -1; float tAlcance, fimAlcance;
        int pernaCede = -1; float tPernaCede;
        float fimDorColuna, fimSolto, fimBracos;
        readonly List<Collider> colisoresDono = new List<Collider>();
        int mascaraChao;              // cenário sem as camadas de gente e SEM a própria camada do corpo (o raio não pode bater no próprio quadril)

        // dono (jogador ou morador): quem é pausado e quem é movido junto com o corpo
        PipaVerse.Jogador jog; Morador mor; Personagem per; CharacterController cc; Transform raizDono;
        Planador plan; Pedalar pedal; Skate skt; Rolamento rolam;     // guardados 1× (nada de GetComponent no quadro)
        bool donoPausado, congeladoAntes, rotaAntes, ccAntes; string poseFixaAntes; bool[] pausadosAntes;

        // ------------------------------------------------------------------ registro e desempenho
        static readonly List<CorpoAtivo> ativos = new List<CorpoAtivo>();
        public static IReadOnlyList<CorpoAtivo> Ativos => ativos;
        void OnEnable() { if (!ativos.Contains(this)) ativos.Add(this); }
        void OnDisable() { ativos.Remove(this); filaMontagem.Remove(this); }
        void OnDestroy() { DesregistrarContatos(); if (sombra != null) Destroy(sombra.gameObject); protecao?.Dispose(); DestruirGrafoLevantar(); }

        /// <summary>Quantos NPCs estão com a física ligada agora (o jogador não conta no teto).</summary>
        public static int FisicosNpc { get { int n = 0; for (int i = 0; i < ativos.Count; i++) { var c = ativos[i]; if (c != null && !c.cinematico && !c.EhJogador) n++; } return n; } }
        public static int PreMontadosNpc { get { int n = 0; for (int i = 0; i < ativos.Count; i++) { var c = ativos[i]; if (c != null && c.partes != null && !c.EhJogador) n++; } return n; } }

        static Vector3 PontoDeVista()
        {
            var cam = Camera.main;
            if (cam != null) return cam.transform.position;
            return PipaVerse.TrafegoCidade.Olho;
        }

        // ------------------------------------------------------------------ pré-montagem (no máximo 1 por quadro)
        static readonly List<CorpoAtivo> filaMontagem = new List<CorpoAtivo>();
        static int quadroMontagem = -1, quadroCalibracao = -1;
        /// <summary>Quantos esqueletos foram montados FORA da fila (no quadro de um evento) — tem de ficar 0 com a pré-montagem.</summary>
        public static int MontagensNoEvento { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarSessao()
        {
            ativos.Clear(); filaMontagem.Clear(); quadroMontagem = quadroCalibracao = -1; MontagensNoEvento = 0;
            for (int i = 0; i < avisouJunta.Length; i++) { avisouJunta[i] = false; contAvisos[i] = 0; }
        }

        /// <summary>Põe na fila de pré-montagem (cinemático, dormindo). prioridade = jogador / carro vindo.</summary>
        public void PedirMontagem(bool prioridade = false)
        {
            if (partes != null || filaMontagem.Contains(this)) return;
            if (prioridade) filaMontagem.Insert(0, this); else filaMontagem.Add(this);
        }

        /// <summary>Monta no máximo UM esqueleto da fila neste quadro (chamado pelo MontagemCorpo a cada quadro).</summary>
        public static void ProcessarFilaMontagem()
        {
            if (quadroMontagem == Time.frameCount) return;
            while (filaMontagem.Count > 0)
            {
                var c = filaMontagem[0]; filaMontagem.RemoveAt(0);
                if (c == null || !c.isActiveAndEnabled || c.partes != null) continue;
                quadroMontagem = Time.frameCount;
                c.MontarAgora();
                return;
            }
        }

        /// <summary>Pode virar físico agora? Jogador sempre; NPC só perto da câmera (≤ 30 m) e com vaga no teto.</summary>
        public bool Admitir()
        {
            if (!Montar()) return false;
            if (EhJogador || !cinematico) return true;
            var d = P.desempenho;
            if ((partes[0].osso.position - PontoDeVista()).sqrMagnitude > d.distanciaFisica * d.distanciaFisica) return false;
            return FisicosNpc < d.maxSimultaneos;
        }

        // Corpo ativo de quem tem este GameObject (procura no pai/filhos). 'criar' = adiciona se tiver esqueleto humanoide.
        public static CorpoAtivo De(GameObject go, bool criar = true)
        {
            if (go == null) return null;
            var c = go.GetComponentInParent<CorpoAtivo>();
            if (c == null) c = go.GetComponentInChildren<CorpoAtivo>();
            if (c != null || !criar) return c;
            // dono = o Jogador ou o Morador (a raiz que anda); senão o AvatarJogador; senão o próprio objeto
            var jg = go.GetComponentInParent<PipaVerse.Jogador>();
            var mr = jg == null ? go.GetComponentInParent<Morador>() : null;
            var av = go.GetComponentInParent<Avatares.AvatarJogador>();
            var dono = jg != null ? jg.gameObject : mr != null ? mr.gameObject : av != null ? av.gameObject : go;
            Animator anim = null;
            if (jg != null && jg.personagem != null && jg.personagem.Animator != null) anim = jg.personagem.Animator;
            if (anim == null && av != null && av.AnimatorVisivel != null) anim = av.AnimatorVisivel;
            if (anim == null) foreach (var a in dono.GetComponentsInChildren<Animator>()) if (a.isHuman) { anim = a; break; }
            if (anim == null || !anim.isHuman) return null;
            c = dono.AddComponent<CorpoAtivo>();
            c.animator = anim;
            return c;
        }

        // ------------------------------------------------------------------ montagem
        Animator AcharAnimator()
        {
            var j = GetComponent<PipaVerse.Jogador>();
            if (j != null && j.personagem != null && j.personagem.Animator != null && j.personagem.Animator.isHuman) return j.personagem.Animator;
            var av = GetComponent<Avatares.AvatarJogador>();
            if (av != null && av.AnimatorVisivel != null) return av.AnimatorVisivel;
            foreach (var a in GetComponentsInChildren<Animator>(true)) if (a.isHuman) return a;
            return null;
        }

        void AcharDono()
        {
            jog = GetComponentInParent<PipaVerse.Jogador>();
            mor = jog == null ? GetComponentInParent<Morador>() : null;
            per = jog != null ? jog.personagem : mor != null && mor.model != null ? mor.model : GetComponentInParent<Personagem>();
            raizDono = jog != null ? jog.transform : mor != null ? mor.transform : transform;
            cc = raizDono.GetComponent<CharacterController>();
            if (jog != null) { plan = jog.GetComponent<Planador>(); pedal = jog.GetComponent<Pedalar>(); skt = jog.GetComponent<Skate>(); rolam = jog.GetComponent<Rolamento>(); }
        }

        static Quaternion RotDe(Matrix4x4 m) => Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));
        static Vector3 PosDe(Matrix4x4 m) => m.GetColumn(3);

        /// <summary>Garante o esqueleto físico. Se não foi pré-montado, monta agora (conta em MontagensNoEvento).</summary>
        public bool Montar()
        {
            if (partes != null) return true;
            filaMontagem.Remove(this);
            MontagensNoEvento++;
            return MontarAgora();
        }

        // Monta o esqueleto físico. Zero da LEI = pose T montada da bindpose (igual ao EsqueletoHumano).
        bool MontarAgora()
        {
            if (partes != null) return true;
            if (animator == null || !animator.isHuman) animator = AcharAnimator();
            if (animator == null || !animator.isHuman) { Debug.LogFormat(LogType.Warning, LogOption.NoStacktrace, this, "CorpoAtivo: {0} sem Animator humanoide", name); return false; }
            pq = P; pq.ValidarAjustes();
            AcharDono();
            mascaraChao = Tri.MascaraCenario & ~(1 << camadaCorpo);
            var raiz = animator.transform;

            // repouso de cada osso pela bindpose; quem não tem pele herda do pai
            var repouso = new Dictionary<Transform, Matrix4x4>();
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bp = smr.sharedMesh.bindposes; var bs = smr.bones; var malha = smr.transform.localToWorldMatrix;
                for (int i = 0; i < bs.Length && i < bp.Length; i++) if (bs[i] != null && !repouso.ContainsKey(bs[i])) repouso[bs[i]] = malha * bp[i].inverse;
            }
            var W = new Dictionary<Transform, Matrix4x4>();
            Matrix4x4 Mundo(Transform t)
            {
                if (W.TryGetValue(t, out var m)) return m;
                if (repouso.TryGetValue(t, out m)) { }
                else if (t == raiz || t.parent == null) m = t.localToWorldMatrix;
                else m = Mundo(t.parent) * Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
                W[t] = m; return m;
            }
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) Mundo(t);
            Transform B(HumanBodyBones h) => h == NADA ? null : animator.GetBoneTransform(h);
            Vector3 Pw(Transform t) => PosDe(W[t]);

            cimaMundo = raiz.up;
            var coxaE = B(HumanBodyBones.LeftUpperLeg); var coxaD = B(HumanBodyBones.RightUpperLeg);
            if (coxaE == null || coxaD == null || B(HumanBodyBones.Hips) == null) return false;
            var esq = Pw(coxaE) - Pw(coxaD); esq = Vector3.ProjectOnPlane(esq, cimaMundo).normalized;
            var direita = -esq;
            var frente = Vector3.Cross(direita, cimaMundo).normalized;

            // pose T: pernas retas para baixo, braços na horizontal (só na descrição do zero — não mexe nos ossos visíveis)
            void Alinhar(HumanBodyBones o, HumanBodyBones f, Vector3 alvo)
            {
                var b = B(o); var c = B(f); if (b == null || c == null) return;
                var dir = Pw(c) - Pw(b); if (dir.sqrMagnitude < 1e-10f) return;
                var piv = Pw(b);
                var m = Matrix4x4.Translate(piv) * Matrix4x4.Rotate(Quaternion.FromToRotation(dir.normalized, alvo)) * Matrix4x4.Translate(-piv);
                foreach (var d in b.GetComponentsInChildren<Transform>(true)) if (W.ContainsKey(d)) W[d] = m * W[d];
            }
            Alinhar(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, esq); Alinhar(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, esq);
            Alinhar(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, direita); Alinhar(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, direita);
            Alinhar(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, -cimaMundo); Alinhar(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, -cimaMundo);
            Alinhar(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, -cimaMundo); Alinhar(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, -cimaMundo);

            // escala pelo comprimento da perna (adulto ≈ 0,85 m de quadril ao tornozelo)
            var canE = B(HumanBodyBones.LeftLowerLeg); var peE = B(HumanBodyBones.LeftFoot);
            float perna = canE != null && peE != null ? (Pw(canE) - Pw(coxaE)).magnitude + (Pw(peE) - Pw(canE)).magnitude : 0.85f;
            escala = Mathf.Clamp(perna / 0.85f, 0.5f, 1.4f);
            alturaQuadrilEmPe = perna + 0.08f * escala;
            massaCorpo = pq.massaTotal * escala * escala * escala;
            var D = pq.desempenho;

            var go = new GameObject("CorpoAtivo_" + name);
            sombra = go.transform;
            var lista = new Parte[Defs.Length];
            var restPos = new Vector3[Defs.Length]; var restRot = new Quaternion[Defs.Length];
            for (int i = 0; i < Defs.Length; i++)
            {
                var d = Defs[i];
                var osso = B(d.osso); var humano = d.osso;
                if (osso == null) { osso = B(d.alt); humano = d.alt; }
                if (osso == null) { Debug.LogFormat(LogType.Warning, LogOption.NoStacktrace, this, "CorpoAtivo: {0} sem osso {1}", name, d.osso); Destroy(go); return false; }
                var p = new Parte { id = d.id, pai = d.pai, osso = osso, humano = humano, massa = massaCorpo * d.massa, raio = d.raio * escala };
                restPos[i] = Pw(osso); restRot[i] = RotDe(W[osso]);
                var filho = B(d.filho); if (filho == null || filho == osso) filho = B(d.filhoAlt);
                Vector3 ponta;
                if (filho != null && filho != osso) ponta = Pw(filho);
                else if (d.id == ParteCorpo.Cabeca) ponta = restPos[i] + cimaMundo * 0.2f * escala;
                else if (d.id == ParteCorpo.PeE || d.id == ParteCorpo.PeD) ponta = restPos[i] + frente * 0.14f * escala - cimaMundo * 0.07f * escala;
                else ponta = restPos[i] + (restPos[i] - restPos[Mathf.Max(0, d.pai)]).normalized * 0.09f * escala;
                var osDir = (ponta - restPos[i]); float comp = Mathf.Max(osDir.magnitude, 0.03f); osDir /= comp;

                // referencial anatômico pelas POSIÇÕES das juntas e pela frente do corpo (não pelos eixos locais do osso):
                // x = eixo de flexão, y = osso, z = para onde a flexão leva a ponta
                Vector3 eixo;
                if (d.mov == Mov.Palma)
                {
                    bool e = d.id == ParteCorpo.MaoE;
                    var ind = B(e ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
                    var min = B(e ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
                    var atr = ind != null && min != null ? Pw(ind) - Pw(min) : frente;
                    eixo = Vector3.ProjectOnPlane(atr, osDir).normalized;
                    if (eixo.sqrMagnitude < 0.5f) eixo = Vector3.ProjectOnPlane(frente, osDir).normalized;
                    // flexão (+) = para o lado da palma (T-pose de palma para baixo): os dois punhos com o mesmo sentido
                    if (Vector3.Dot(Vector3.Cross(eixo, osDir), -cimaMundo) < 0f) eixo = -eixo;
                }
                else
                {
                    var m = d.mov == Mov.Frente ? frente : d.mov == Mov.Tras ? -frente : -cimaMundo;
                    m = Vector3.ProjectOnPlane(m, osDir);
                    if (m.sqrMagnitude < 1e-4f) m = Vector3.ProjectOnPlane(frente, osDir);
                    eixo = Vector3.Cross(osDir, m.normalized).normalized;
                }
                var zf = Vector3.Cross(eixo, osDir).normalized;
                var Fw = Quaternion.LookRotation(zf, osDir);
                p.sinalBaixo = Vector3.Dot(-eixo, -cimaMundo) >= 0f ? 1f : -1f;

                var t = new GameObject("CA_" + d.id).transform;
                t.SetParent(sombra, false); t.SetPositionAndRotation(restPos[i], restRot[i]);
                t.gameObject.layer = camadaCorpo;
                var rb = t.gameObject.AddComponent<Rigidbody>();
                rb.mass = Mathf.Max(0.3f, p.massa); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.maxAngularVelocity = 25f;
                rb.linearDamping = 0.05f; rb.angularDamping = 0.5f; rb.detectCollisions = false;
                rb.solverIterations = Mathf.Max(Physics.defaultSolverIterations, D.solverIteracoes);                    // só neste corpo
                rb.solverVelocityIterations = Mathf.Max(Physics.defaultSolverVelocityIterations, D.solverIteracoesVelocidade);
                rb.maxDepenetrationVelocity = 3f;   // capô que aparece encostado na perna não "explode" o corpo
                p.rb = rb;
                p.col = CriarColisor(t, d, restPos[i], ponta, osDir, frente, comp, B, Pw);

                if (d.pai >= 0)
                {
                    var pai = lista[d.pai];
                    p.r0 = Quaternion.Inverse(restRot[d.pai]) * restRot[i];
                    p.F = Quaternion.Inverse(restRot[d.pai]) * Fw;
                    p.lf = LimitesAnatomicos.Fisico(i, p.sinalBaixo);
                    var Dc = p.F * p.lf.centro * Quaternion.Inverse(p.F);           // centro da faixa, no espaço do pai
                    p.r0j = Dc * p.r0;
                    // O zero da ConfigurableJoint é a pose relativa no momento em que a junta é configurada: o filho vai para o
                    // centro da faixa, a junta é configurada e ele volta (o pai está em repouso). Eixos no espaço local do filho
                    // (constantes): axis = OSSO (torção do PhysX = torção da lei), secondaryAxis = eixo de flexão.
                    var rotCentro = restRot[d.pai] * p.r0j;
                    t.rotation = rotCentro; rb.rotation = rotCentro;
                    var j = t.gameObject.AddComponent<ConfigurableJoint>();
                    j.autoConfigureConnectedAnchor = false;
                    j.anchor = Vector3.zero;
                    j.axis = Quaternion.Inverse(restRot[i]) * osDir;
                    j.secondaryAxis = Quaternion.Inverse(restRot[i]) * eixo;
                    j.connectedBody = pai.rb;
                    j.connectedAnchor = pai.rb.transform.InverseTransformPoint(restPos[i]);
                    j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
                    j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
                    j.lowAngularXLimit = new SoftJointLimit { limit = -p.lf.torcao };
                    j.highAngularXLimit = new SoftJointLimit { limit = p.lf.torcao };
                    j.angularYLimit = new SoftJointLimit { limit = p.lf.meiaFlex };
                    j.angularZLimit = new SoftJointLimit { limit = p.lf.meiaLado };
                    j.enableCollision = false; j.enablePreprocessing = false;
                    j.rotationDriveMode = RotationDriveMode.Slerp;
                    var right = j.axis.normalized; var fwd = Vector3.Cross(j.axis, j.secondaryAxis).normalized; var up = Vector3.Cross(fwd, right).normalized;
                    p.espJunta = Quaternion.LookRotation(fwd, up);
                    p.junta = j;
                    t.rotation = restRot[i]; rb.rotation = restRot[i];
                }
                lista[i] = p;
            }
            partes = lista;
            finalRot = new Quaternion[partes.Length];
            colisores = new Collider[partes.Length];
            for (int i = 0; i < partes.Length; i++) colisores[i] = partes[i].col;
            RegistrarContatos();          // 20/10 (T2): teto de impulso no contato com carro/objetos com Rigidbody (ver Quedas)
            frenteLocalPeito = Quaternion.Inverse(restRot[(int)ParteCorpo.Peito]) * frente;

            // colisões: nada com o próprio dono (CharacterController/cápsula) nem com as camadas de personagem/pipa/câmera
            colisoresDono.Clear();
            foreach (var c in raizDono.GetComponentsInChildren<Collider>(true)) if (!c.transform.IsChildOf(sombra)) colisoresDono.Add(c);
            foreach (var p in partes) foreach (var c in colisoresDono) if (p.col != null && c != null) Physics.IgnoreCollision(p.col, c, true);
            if (camadaCorpo >= 0 && camadaCorpo < 32)
            {
                Physics.IgnoreLayerCollision(camadaCorpo, Tri.CamadaMoradores, true); Physics.IgnoreLayerCollision(camadaCorpo, Tri.CamadaJogador, true);
                Physics.IgnoreLayerCollision(camadaCorpo, Tri.CamadaPipa, true); Physics.IgnoreLayerCollision(camadaCorpo, Tri.CamadaPanorama, true);
                Physics.IgnoreLayerCollision(camadaCorpo, Tri.CamadaSoCamera, true);
            }

            // 2ª camada da lei (músculos do Humanoid): calibra depois, em vários quadros, com o corpo dormindo
            if (protegerPorMusculos)
            {
                var infos = new ProtecaoMusculos.ParteInfo[partes.Length];
                for (int i = 1; i < partes.Length; i++)
                {
                    var p = partes[i]; var pai = partes[p.pai];
                    infos[i] = new ProtecaoMusculos.ParteInfo { osso = p.osso, ossoPai = pai.osso, humano = p.humano, humanoPai = pai.humano, r0 = p.r0, F = p.F, indiceTabela = i };
                }
                protecao = new ProtecaoMusculos(animator, infos);
            }

            // sai da pose de repouso (as juntas já guardaram o zero) para a pose animada atual — direto no corpo rígido
            // (cinemático): sem Physics.SyncTransforms global
            Capturar();
            foreach (var p in partes) { PorNaPose(p); p.animPosAnt = p.animPos; }
            return true;
        }

        static void PorNaPose(Parte p)
        {
            p.rb.transform.SetPositionAndRotation(p.animPos, p.animRot);
            p.rb.position = p.animPos; p.rb.rotation = p.animRot;
        }

        Collider CriarColisor(Transform t, Def d, Vector3 pos, Vector3 ponta, Vector3 osDir, Vector3 frente, float comp, Func<HumanBodyBones, Transform> B, Func<Transform, Vector3> Pw)
        {
            var f = new GameObject("forma").transform; f.SetParent(t, false); f.gameObject.layer = camadaCorpo;
            var perp = Vector3.ProjectOnPlane(frente, osDir); if (perp.sqrMagnitude < 1e-4f) perp = Vector3.ProjectOnPlane(cimaMundo, osDir);
            float s = escala;
            switch (d.id)
            {
                case ParteCorpo.Cabeca:
                {
                    f.position = pos + cimaMundo * 0.08f * s;
                    var c = f.gameObject.AddComponent<SphereCollider>(); c.radius = 0.1f * s; return c;
                }
                case ParteCorpo.Quadril:
                case ParteCorpo.Lombar:
                case ParteCorpo.Peito:
                {
                    float largura = 0.28f * s;
                    if (d.id == ParteCorpo.Quadril) { var e = B(HumanBodyBones.LeftUpperLeg); var r = B(HumanBodyBones.RightUpperLeg); largura = (Pw(e) - Pw(r)).magnitude + 0.14f * s; }
                    if (d.id == ParteCorpo.Peito) { var e = B(HumanBodyBones.LeftUpperArm); var r = B(HumanBodyBones.RightUpperArm); if (e != null && r != null) largura = (Pw(e) - Pw(r)).magnitude * 0.8f; }
                    float alt = d.id == ParteCorpo.Quadril ? 0.18f * s : Mathf.Max(comp, 0.1f * s);
                    f.SetPositionAndRotation(d.id == ParteCorpo.Quadril ? pos : (pos + ponta) * 0.5f, Quaternion.LookRotation(perp.normalized, osDir));
                    var c = f.gameObject.AddComponent<BoxCollider>(); c.size = new Vector3(largura, alt, (d.id == ParteCorpo.Peito ? 0.21f : 0.18f) * s); return c;
                }
                default:
                {
                    float r = d.raio * s;
                    float h = comp + (d.id == ParteCorpo.MaoE || d.id == ParteCorpo.MaoD ? comp : 0f);
                    f.SetPositionAndRotation(pos + osDir * h * 0.5f, Quaternion.LookRotation(perp.normalized, osDir));
                    var c = f.gameObject.AddComponent<CapsuleCollider>(); c.direction = 1; c.radius = r; c.height = Mathf.Max(h, 2f * r + 0.01f); return c;
                }
            }
        }

        /// <summary>Os colisores do corpo físico (array fixo; vazio se não montado). Para ignorar/ligar colisão com o carro.</summary>
        public Collider[] Colisores() => colisores;

        /// <summary>Quantas partes (16) e o osso visível/raio de cada uma — para o detector de contato do carro (sem alocação).</summary>
        public int NumPartes => partes != null ? partes.Length : 0;
        public Transform OssoDaParte(int i) => partes[i].osso;
        public float RaioDaParte(int i) => partes[i].raio;

        // ------------------------------------------------------------------ laço
        void Capturar()
        {
            for (int i = 0; i < partes.Length; i++) { var p = partes[i]; p.animRot = p.osso.rotation; p.animPos = p.osso.position; }
        }

        // medição de custo (ms de CPU dos scripts do corpo por quadro) e, no teste, bytes alocados por quadro
        long ticksQuadro, bytesQuadro; bool medindoGC;
        public bool MedirAlocacao { get; set; }
        public float MsUltimoQuadro { get; private set; }
        public float MsMax { get; private set; }
        public float MsMedio => quadrosMedidos > 0 ? (float)(msSoma / quadrosMedidos) : 0f;
        public int QuadrosMedidos => quadrosMedidos;
        public int QuadrosAcimaDoOrcamento { get; private set; }
        public long BytesMax { get; private set; }
        public long BytesUltimoQuadro { get; private set; }
        int quadrosMedidos; double msSoma;
        static readonly double MsPorTick = 1000.0 / Stopwatch.Frequency;

        // 16/10: custo por etapa no quadro (para achar o pico do teste medido); o pior quadro guarda a divisão
        static readonly string[] NomesEtapa = { "fixo(molas+comportamentos)", "seguir raiz", "clipe levantar", "capturar", "vigias", "medir queda", "escrever(lei)", "músculos+lei", "medir juntas", "passo levantar", "Atropelar/impacto" };
        readonly long[] ticksEtapa = new long[11]; long marcaEtapa;
        public string PiorQuadroEtapas { get; private set; } = "—";
        void Etapa(int k) { long t = Stopwatch.GetTimestamp(); ticksEtapa[k] += t - marcaEtapa; marcaEtapa = t; }
        /// <summary>Soma ao quadro o custo de uma chamada externa (ex.: Atropelar vindo do carro).</summary>
        public void SomarEtapaExterna(int k, long ticks) { ticksEtapa[k] += ticks; ticksQuadro += ticks; }

        long InicioMedida() { if (MedirAlocacao) { medindoGC = true; bytesQuadro -= GC.GetAllocatedBytesForCurrentThread(); } return Stopwatch.GetTimestamp(); }
        void FimMedida(long t0) { ticksQuadro += Stopwatch.GetTimestamp() - t0; if (medindoGC) { bytesQuadro += GC.GetAllocatedBytesForCurrentThread(); medindoGC = false; } }

        void FecharQuadroMedido()
        {
            float ms = (float)(ticksQuadro * MsPorTick);
            MsUltimoQuadro = ms; BytesUltimoQuadro = bytesQuadro;
            if (ticksQuadro > 0)
            {
                quadrosMedidos++; msSoma += ms;
                if (ms > MsMax)
                {
                    MsMax = ms;
                    var sbE = new System.Text.StringBuilder();
                    for (int k = 0; k < ticksEtapa.Length; k++) if (ticksEtapa[k] > 0) sbE.Append($"{NomesEtapa[k]} {ticksEtapa[k] * MsPorTick:F2} · ");
                    PiorQuadroEtapas = $"quadro {Time.frameCount} ({Estado}): " + sbE.ToString();
                }
                if (ms > P.desempenho.msMaxPorCorpo) QuadrosAcimaDoOrcamento++;
                if (bytesQuadro > BytesMax) BytesMax = bytesQuadro;
            }
            ticksQuadro = 0; bytesQuadro = 0;
            for (int k = 0; k < ticksEtapa.Length; k++) ticksEtapa[k] = 0;
        }

        /// <summary>Zera os piores ângulos, contadores e medidas de custo (início do teste medido).</summary>
        public void ZerarMedicoes()
        {
            if (partes != null) foreach (var p in partes) { p.piorFisica = p.piorVisivel = Vector3.zero; p.foraFisica = p.foraVisivel = 0; }
            quadrosMedidos = 0; msSoma = 0; MsMax = 0f; PiorQuadroEtapas = "—"; QuadrosAcimaDoOrcamento = 0; BytesMax = 0; ticksQuadro = 0; bytesQuadro = 0;
        }

        void FixedUpdate()
        {
            if (partes == null || !acordado || congeladoPose) return;
            long t0 = InicioMedida();
            float dt = Time.fixedDeltaTime;
            if (cinematico)
            {
                for (int i = 0; i < partes.Length; i++) { var p = partes[i]; p.rb.MovePosition(p.animPos); p.rb.MoveRotation(p.animRot); }
                FimMedida(t0);
                return;
            }
            Comportamentos(dt);
            for (int i = 1; i < partes.Length; i++)
            {
                var p = partes[i];
                p.mult = Mathf.MoveTowards(p.mult, p.multAlvo, dt * 2f);
                var alvo = p.temAlvo ? p.alvoLocal : Quaternion.Inverse(partes[p.pai].animRot) * p.animRot;
                // o alvo também respeita a lei (nunca pedir à mola uma pose fora do anatômico)
                var D = alvo * Quaternion.Inverse(p.r0); LimitesAnatomicos.Prender(ref D, p.F, LimitesAnatomicos.Tabela[i]); alvo = D * p.r0;
                // alvo relativo ao zero da JUNTA (centro da faixa): targetRotation = J⁻¹ · alvo⁻¹ · zeroJunta · J
                p.junta.targetRotation = Quaternion.Inverse(p.espJunta) * Quaternion.Inverse(alvo) * p.r0j * p.espJunta;
                float k = Mathf.Pow(Mathf.Max(0f, p.rigidez * p.mult) / 10f, 2f) * pq.molaPorKg * p.massa;
                // 29/10/2026 (T06, "chicote" de 11–14 m/s nos membros na queda): com a mola fraca da queda o amortecimento (6 % da
                // mola) ia a quase zero e braço/perna/cabeça giravam soltos. Músculo e tecido de verdade freiam a junta mesmo
                // relaxados: amortecimento passivo mínimo = inércia da parte em torno da junta / TAU_PASSIVO.
                if (p.amortPassivo <= 0f) p.amortPassivo = AmortecimentoPassivo(p);
                p.junta.slerpDrive = new JointDrive { positionSpring = k, positionDamper = Mathf.Max(k * pq.amortecimento, p.amortPassivo), maximumForce = float.MaxValue };
            }
            if (suporte > 0.001f) Sustentar(dt);
            LimitarVelocidades();
            FimMedida(t0); ticksEtapa[0] += Stopwatch.GetTimestamp() - t0;
        }

        /// <summary>Tempo (s) em que o freio passivo para o giro livre de um membro em torno da junta.</summary>
        public const float TAU_PASSIVO = 0.12f;

        /// <summary>Inércia da parte em torno da própria junta (tensor + m·d², d = junta → centro de massa) dividida por TAU_PASSIVO.</summary>
        static float AmortecimentoPassivo(Parte p)
        {
            var I = p.rb.inertiaTensor; float d = Vector3.Distance(p.rb.worldCenterOfMass, p.rb.position);
            return (Mathf.Max(I.x, Mathf.Max(I.y, I.z)) + p.rb.mass * d * d) / TAU_PASSIVO;
        }

        // DBMPelvisControl + DBMFootPlacement: "mão invisível" no quadril (força = uprightStiffness) e pés plantados/passo de recuperação
        void Sustentar(float dt)
        {
            var q = partes[0];
            float k = pq.suporteQuadril * suporte, c = 2f * Mathf.Sqrt(Mathf.Max(k, 1e-3f));
            var alvoQ = AlvoQuadril();
            q.rb.AddForce((alvoQ - q.rb.position) * k - q.rb.linearVelocity * c, ForceMode.Acceleration);
            (q.animRot * Quaternion.Inverse(q.rb.rotation)).ToAngleAxis(out float ang, out Vector3 ax);
            if (ang > 180f) ang -= 360f;
            float kr = k * 1.25f, cr = 2f * Mathf.Sqrt(Mathf.Max(kr, 1e-3f));
            if (ax.sqrMagnitude > 0.5f) q.rb.AddTorque(ax * (ang * Mathf.Deg2Rad * kr) - q.rb.angularVelocity * cr, ForceMode.Acceleration);
            for (int s = 0; s < 2; s++)
            {
                var pe = partes[s == 0 ? (int)ParteCorpo.PeE : (int)ParteCorpo.PeD];
                var alvoPe = AlvoPe(s);
                float kp = k * 2f, cp = 2f * Mathf.Sqrt(Mathf.Max(kp, 1e-3f));
                pe.rb.AddForce((alvoPe - pe.rb.position) * kp - pe.rb.linearVelocity * cp, ForceMode.Acceleration);
            }
        }

        void Start()
        {
            if (raizDono == null) AcharDono();
            if (mascaraChao == 0) mascaraChao = Tri.MascaraCenario & ~(1 << camadaCorpo);
            if (EhJogador) PedirMontagem(true);          // o jogador é pré-montado logo ao carregar
        }

        // sem corpo montado (custo zero): só as vigias de queda alta e tropeço, pelos ossos do Animator
        void VigiasSemCorpo(float dt)
        {
            if (animator == null || !animator.isHuman) { animator = AcharAnimator(); if (animator == null) return; }
            if (raizDono == null) AcharDono();
            if (detectarQuedaAlta) VigiarQuedaAlta(dt);
            VigiarTropeco(dt);
        }

        Transform OssoQuadril => partes != null ? partes[0].osso : animator != null ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
        Transform OssoPe(int s) => partes != null ? partes[s == 0 ? (int)ParteCorpo.PeE : (int)ParteCorpo.PeD].osso
                                 : animator != null ? animator.GetBoneTransform(s == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot) : null;

        float tChecaLonge;
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (partes == null) { VigiasSemCorpo(dt); return; }
            if (partes[0].osso == null) { Desmontar(); return; }   // avatar trocado: remonta pela fila
            if (dt > 1e-5f) dtAnim = dt;
            for (int i = 0; i < partes.Length; i++) partes[i].animPosAnt = partes[i].animPos;
            if (!acordado)
            {
                Capturar();
                if (detectarQuedaAlta) VigiarQuedaAlta(dt);
                VigiarTropeco(dt);
                // calibração dos músculos (1 corpo por quadro, no máximo 3 músculos) — com o corpo dormindo, pose devolvida
                if (protecao != null && protecao.Valido && !protecao.Pronto && quadroCalibracao != Time.frameCount)
                { quadroCalibracao = Time.frameCount; protecao.PassoCalibracao(); }
                // NPC dormindo e longe: desfaz o esqueleto físico (memória); volta pela fila quando chegar perto
                if (!EhJogador && (tChecaLonge += dt) > 1f)
                {
                    tChecaLonge = 0f; float lim = P.desempenho.distanciaDesmontar;
                    if ((partes[0].osso.position - PontoDeVista()).sqrMagnitude > lim * lim) Desmontar();
                }
                FecharQuadroMedido();
                return;
            }
            long t0 = InicioMedida(); marcaEtapa = t0;
            if (NoChao) SeguirRaiz();
            Etapa(1);
            AvaliarClipeLevantar(dt);           // o clipe de levantar (NPC) é avaliado antes de capturar a pose animada
            Etapa(2);
            Capturar();
            Etapa(3);
            if (Estado == EstadoCorpo.Animado)
            {
                if (detectarQuedaAlta) VigiarQuedaAlta(dt);
                VigiarTropeco(dt);
            }
            Etapa(4);
            if (NoChao && !EhJogador)
            {
                float lim = P.desempenho.distanciaLevantarLonge;
                if ((partes[0].rb.position - PontoDeVista()).sqrMagnitude > lim * lim) { LevantarImediato(); FimMedida(t0); FecharQuadroMedido(); return; }
            }
            peso = Mathf.MoveTowards(peso, pesoAlvo, dt * velPeso);
            tEstado += dt;
            MedirQueda();
            Etapa(5);
            if (Estado == EstadoCorpo.Animado && peso <= 0.001f && cinematico)
            {
                tDormir += dt; if (tDormir > dormirApos) Dormir();
                FimMedida(t0); FecharQuadroMedido();
                return;
            }
            Escrever();
            if (Estado == EstadoCorpo.Levantando) PassoLevantar(dt);
            Etapa(9);
            FimMedida(t0);
            FecharQuadroMedido();
        }

        void Update()
        {
            // segura o 1º quadro do levantar no Personagem do jogador durante a mistura (antes do Animator avaliar)
            if (Estado == EstadoCorpo.Levantando) SegurarQuadroJogador();
            // 23/11/2026 (T23 novo4): morador caído (corpo físico) — mapa da malha para o chute/pisão montado por partes, antes do golpe.
            // No Update os ossos ainda estão como o LateUpdate do quadro anterior deixou (Escrever); o preparo só anda com a pose parada.
            if (Estado == EstadoCorpo.Caido && mor != null && PipaVerse.Jogador.Atual != null) PipaVerse.CorpoLuta.PrepararDeitado(PipaVerse.CorpoLuta.Anim(mor), PipaVerse.Jogador.Atual.transform.position);
        }

        // escreve a mistura animação ↔ física nos ossos visíveis, pai antes de filho:
        //  1ª camada: cada junta presa na tabela da lei no referencial F (o MESMO da junta física → não luta contra a física);
        //  2ª camada: espaço de músculos do Humanoid (ProtecaoMusculos), só os ossos que passaram.
        // Só rotações (e a posição do quadril, que a raiz segue). Nenhuma escala muda.
        void Escrever()
        {
            bool escreveu = false;
            for (int i = 0; i < partes.Length; i++)
            {
                var p = partes[i];
                float w = Mathf.Clamp01(peso + p.extraPeso);
                if (w <= 0.001f) { finalRot[i] = p.osso.rotation; continue; }
                escreveu = true;
                var rot = Quaternion.Slerp(p.animRot, p.rb.rotation, w);
                if (i == 0) p.osso.position = Vector3.Lerp(p.animPos, p.rb.position, w);
                else
                {
                    var D = Quaternion.Inverse(finalRot[p.pai]) * rot * Quaternion.Inverse(p.r0);
                    if (LimitesAnatomicos.Prender(ref D, p.F, LimitesAnatomicos.Tabela[i])) rot = finalRot[p.pai] * D * p.r0;
                }
                p.osso.rotation = rot;
                finalRot[i] = rot;
            }
            // 16/10 — CONSERTO (teste medido: canela com torção 35°, antebraço 178°, mão/pé fora DEPOIS das duas camadas): a calibração
            // dos músculos é linear em 5 amostras, então a 2ª camada às vezes "corrige" um músculo de uma pose já legal e troca a
            // rotação do osso pela reconstrução do Humanoid (outros eixos) — era ela que tirava a pose da lei. A lei tem a última
            // palavra: depois dela, a tabela é reaplicada nos ossos já escritos, pai antes de filho.
            Etapa(6);
            if (escreveu && protecao != null && protecao.Aplicar()) ReaplicarLei();
            Etapa(7);
            if (!medirJuntas) return;
            for (int i = 1; i < partes.Length; i++)
            {
                var p = partes[i];
                var L = LimitesAnatomicos.Tabela[i];
                var af = LimitesAnatomicos.Angulos(Quaternion.Inverse(partes[p.pai].rb.rotation) * p.rb.rotation * Quaternion.Inverse(p.r0), p.F, L.ombro);
                // visível = o que ficou nos ossos depois das duas camadas
                var av = LimitesAnatomicos.Angulos(Quaternion.Inverse(partes[p.pai].osso.rotation) * p.osso.rotation * Quaternion.Inverse(p.r0), p.F, L.ombro);
                if (!cinematico) Pior(ref p.piorFisica, af);
                Pior(ref p.piorVisivel, av);
                if (!cinematico && !L.Dentro(af, 3f))
                {
                    p.foraFisica++; contAvisos[i]++;
                    if (!avisouJunta[i])
                    {
                        avisouJunta[i] = true;   // 1× por junta por sessão, sem stack trace; o resto vai para o contador do relatório
                        Debug.LogFormat(LogType.Warning, LogOption.NoStacktrace, this, "CorpoAtivo {0}: física de {1} passou do limite (flex {2:F0}, torção {3:F0}, lado {4:F0}) — pose visível presa; próximos casos só no relatório",
                            name, p.id, af.x, af.y, af.z);
                    }
                }
                if (!L.Dentro(av, 0.6f)) p.foraVisivel++;
            }
            Etapa(8);
        }

        // prende de novo cada junta visível na tabela da lei (referencial F), pai antes de filho; só rotações
        void ReaplicarLei()
        {
            for (int i = 1; i < partes.Length; i++)
            {
                var p = partes[i];
                var rp = partes[p.pai].osso.rotation;
                var D = Quaternion.Inverse(rp) * p.osso.rotation * Quaternion.Inverse(p.r0);
                if (LimitesAnatomicos.Prender(ref D, p.F, LimitesAnatomicos.Tabela[i])) p.osso.rotation = rp * D * p.r0;
            }
        }

        static readonly bool[] avisouJunta = new bool[16];
        static readonly int[] contAvisos = new int[16];

        static void Pior(ref Vector3 pior, Vector3 a)
        {
            if (Mathf.Abs(a.x) > Mathf.Abs(pior.x)) pior.x = a.x;
            if (Mathf.Abs(a.y) > Mathf.Abs(pior.y)) pior.y = a.y;
            if (Mathf.Abs(a.z) > Mathf.Abs(pior.z)) pior.z = a.z;
        }

        /// <summary>Pior ângulo (flex, torção, lado) medido na física e na pose visível desde o último ZerarMedicoes.</summary>
        public Vector3 PiorFisica(int i) => partes[i].piorFisica;
        public Vector3 PiorVisivel(int i) => partes[i].piorVisivel;
        public int ForaFisica(int i) => partes[i].foraFisica;
        public int ForaVisivel(int i) => partes[i].foraVisivel;
        public string RelatorioMusculos() => protecao != null ? protecao.Relatorio() : "  proteção por músculos: desligada";
        public bool MusculosProntos => protecao == null || !protecao.Valido || protecao.Pronto;

        public string RelatorioJuntas()
        {
            if (partes == null) return "CorpoAtivo: não montado";
            var sb = new StringBuilder($"CorpoAtivo {name} — pior ângulo por junta (flex / torção / lado) e limite:\n");
            for (int i = 1; i < partes.Length; i++)
            {
                var p = partes[i]; var L = LimitesAnatomicos.Tabela[i];
                string lim = L.ombro ? $"cone: atrás ≤{LimitesAnatomicos.OMBRO_TRAS}, cruza ≤{LimitesAnatomicos.OMBRO_CRUZA}, ±{L.torcao}" : $"{L.flexMin}…{L.flexMax} ±{L.torcao} ±{L.lateral}";
                sb.AppendLine($"{p.id,-11} física {p.piorFisica.x,6:F1} {p.piorFisica.y,6:F1} {p.piorFisica.z,6:F1} | visível {p.piorVisivel.x,6:F1} {p.piorVisivel.y,6:F1} {p.piorVisivel.z,6:F1} | limite {lim} | quadros fora: física {p.foraFisica}, visível {p.foraVisivel} (avisos na sessão: {contAvisos[i]})");
            }
            sb.AppendLine($"CPU dos scripts do corpo: médio {MsMedio:F3} ms, máx {MsMax:F3} ms por quadro ({quadrosMedidos} quadros acordado, {QuadrosAcimaDoOrcamento} acima de {P.desempenho.msMaxPorCorpo} ms)");
            sb.AppendLine(RelatorioMusculos());
            sb.AppendLine(RelatorioQueda());
            return sb.ToString();
        }

        /// <summary>Confere se as ConfigurableJoint montadas têm os limites calculados da lei (cone centrado, torção no osso).</summary>
        public string ConferirJuntasMontadas()
        {
            if (partes == null) return "não montado";
            var sb = new StringBuilder();
            for (int i = 1; i < partes.Length; i++)
            {
                var p = partes[i]; var j = p.junta;
                if (j == null) { sb.AppendLine($"{p.id}: sem junta"); continue; }
                bool ok = Mathf.Approximately(j.lowAngularXLimit.limit, -p.lf.torcao) && Mathf.Approximately(j.highAngularXLimit.limit, p.lf.torcao)
                          && Mathf.Approximately(j.angularYLimit.limit, p.lf.meiaFlex) && Mathf.Approximately(j.angularZLimit.limit, p.lf.meiaLado)
                          && j.angularXMotion == ConfigurableJointMotion.Limited && j.angularYMotion == ConfigurableJointMotion.Limited && j.angularZMotion == ConfigurableJointMotion.Limited;
                if (!ok) sb.AppendLine($"{p.id}: junta diferente do limite calculado da lei");
            }
            return sb.Length == 0 ? "juntas montadas = limites da lei (cone centrado, torção no osso, todas limitadas)" : sb.ToString();
        }

        [ContextMenu("Mostrar relatório das juntas")] void LogRelatorio() => Debug.Log(RelatorioJuntas());

        // ------------------------------------------------------------------ estados
        void Acordar()
        {
            if (!Montar()) return;
            tDormir = 0f;
            if (Estado == EstadoCorpo.Levantando) AbortarLevantar();   // apanhou de novo levantando: volta ao chão
            if (acordado) return;
            acordado = true;
            // direto nos corpos rígidos (cinemáticos) — sem Physics.SyncTransforms global no quadro do impacto
            for (int i = 0; i < partes.Length; i++) { var p = partes[i]; p.rb.detectCollisions = true; PorNaPose(p); }
        }

        void Dormir()
        {
            acordado = false; tDormir = 0f;
            foreach (var p in partes) { p.rb.isKinematic = true; p.rb.detectCollisions = false; }
            cinematico = true;
        }

        void FicarDinamico()
        {
            if (congeladoPose) { congeladoPose = false; foreach (var p in partes) p.rb.isKinematic = false; }
            if (!cinematico) return;
            cinematico = false;
            float dt = Mathf.Max(dtAnim, 1e-3f);          // passo da ANIMAÇÃO (a pose é capturada no LateUpdate), não o fixo
            foreach (var p in partes)
            {
                p.rb.isKinematic = false;
                p.rb.linearVelocity = LimitarHerdada((p.animPos - p.animPosAnt) / dt);   // herda o movimento da animação
                p.rb.angularVelocity = Vector3.zero;
                p.rigidez = sh != null ? sh.bodyStiffness : 12f; p.mult = p.multAlvo = 1f; p.temAlvo = false; p.extraPeso = 0f;
            }
        }

        /// <summary>
        /// 20/10 (T2, "atropelado a 13 m/s o corpo saiu a 138 m/s e deslizou", medido em Play): a velocidade "herdada da animação"
        /// é a diferença da pose entre dois quadros. Quando o CharacterController é empurrado para fora da caixa do carro
        /// (depenetração) ou a raiz é reposicionada, a pose pula 1–2 m num quadro → 60–140 m/s herdados pelo corpo físico.
        /// Nenhum movimento animado de gente passa de ~10 m/s na horizontal (corrida; bike/skate saem pelo CairDaBicicleta, que
        /// define a velocidade); na vertical a queda livre de altura é legítima. Limite: horizontal ≤ 12 m/s, vertical −30…+6 m/s.
        /// </summary>
        public const float VelHerdadaMaxH = 12f, VelHerdadaMaxSobe = 6f, VelHerdadaMaxDesce = 30f;
        static Vector3 LimitarHerdada(Vector3 v)
        {
            var h = new Vector3(v.x, 0f, v.z);
            if (h.sqrMagnitude > VelHerdadaMaxH * VelHerdadaMaxH) h = h.normalized * VelHerdadaMaxH;
            return h + Vector3.up * Mathf.Clamp(v.y, -VelHerdadaMaxDesce, VelHerdadaMaxSobe);
        }

        void FicarCinematico()
        {
            cinematico = true; suporte = 0f; rolando = false; congeladoPose = false; passoPe = -1;
            foreach (var p in partes) { p.rb.isKinematic = true; p.temAlvo = false; p.extraPeso = 0f; p.mult = p.multAlvo = 1f; }
            tDormir = 0f;
        }

        // congela a pose do ragdoll (snapshot) para misturar com o 1º quadro do levantar
        void CongelarPose()
        {
            foreach (var p in partes) { if (!p.rb.isKinematic) { p.rb.linearVelocity = Vector3.zero; p.rb.angularVelocity = Vector3.zero; } p.rb.isKinematic = true; }
            congeladoPose = true; suporte = 0f;
        }

        void Resolver(TarefaNM t, VarianteNM v)
        {
            pq = P; TarefaAtual = t; VarianteAtual = v;
            sh = pq.Resolver(pq.shot, v, TarefaNM.Tiro, t);
            bb = pq.Resolver(pq.bodyBalance, v, TarefaNM.Equilibrio, t);
            cb = pq.Resolver(pq.configureBalance, v, TarefaNM.Equilibrio, t);
            cf = pq.Resolver(pq.catchFall, v, TarefaNM.Cair, t);
            hf = pq.Resolver(pq.highFall, v, TarefaNM.QuedaAlta, t);
            rd = pq.Resolver(pq.rollDownStairs, v, TarefaNM.RolarEscada, t);
            br = pq.Resolver(pq.brace, v, TarefaNM.Apoiar, t);
            jr = pq.Resolver(pq.jumpRoll, v, TarefaNM.PularDoVeiculo, t);
            fl = pq.Resolver(pq.flinch, v, TarefaNM.Encolher, t);
        }

        // ------------------------------------------------------------------ dono: pausar, mover junto, devolver
        void PausarDono()
        {
            if (donoPausado)
            {
                // 20/10 (T2, "bati no carro de bike/skate e o avatar travou para sempre", medido em Play): alguém SOLTOU o dono no
                // meio da pausa — o GatilhosCorpo.TirarDaBike (Pedalar/Skate.Desmontar zera congelado/poseFixa) depois de a pausa já
                // ter guardado o "antes" de quem estava montado (congelado=true, poseFixa=idle). O DevolverDono devolvia esse estado
                // de montado sem bike nem skate → congelado=true para sempre (andou 0,00 m em 2 s). Agora o "antes" passa a ser o
                // estado novo (a pé) e o dono volta a ficar parado enquanto o corpo é físico.
                if (jog != null && !jog.congelado) { congeladoAntes = false; poseFixaAntes = jog.poseFixa; jog.congelado = true; jog.poseFixa = "idle"; }
                return;
            }
            donoPausado = true;
            if (jog != null) { congeladoAntes = jog.congelado; poseFixaAntes = jog.poseFixa; jog.congelado = true; jog.poseFixa = "idle"; }
            // morador: para de andar e o alvo das pernas vira o idle aprovado (senão as molas seguiriam o ciclo de andar no lugar)
            if (mor != null) { rotaAntes = mor.rotaPropria; mor.rotaPropria = true; if (per != null && per.enabled) per.Tocar("idle_peso", 0.2f); }
            if (cc != null) { ccAntes = cc.enabled; cc.enabled = false; } else ccAntes = false;
            if (pausarAoCair != null)
            {
                if (pausadosAntes == null || pausadosAntes.Length != pausarAoCair.Length) pausadosAntes = new bool[pausarAoCair.Length];
                for (int i = 0; i < pausarAoCair.Length; i++) if (pausarAoCair[i] != null) { pausadosAntes[i] = pausarAoCair[i].enabled; pausarAoCair[i].enabled = false; }
            }
        }

        /// <summary>
        /// 20/10 (T2): o dono foi tirado da bike/skate (GatilhosCorpo.TirarDaBike) — se o corpo já estava com o dono pausado, o
        /// estado guardado passa a ser o de quem está a pé (ver PausarDono). Sem pausa ativa não faz nada.
        /// </summary>
        public void DonoDesceuDoVeiculo() { if (donoPausado) PausarDono(); }

        void DevolverDono()
        {
            if (!donoPausado) return;
            donoPausado = false;
            if (jog != null) { jog.congelado = congeladoAntes; jog.poseFixa = poseFixaAntes; }
            if (mor != null) mor.rotaPropria = rotaAntes;
            if (cc != null && ccAntes) cc.enabled = true;
            if (pausarAoCair != null && pausadosAntes != null)
                for (int i = 0; i < pausarAoCair.Length && i < pausadosAntes.Length; i++) if (pausarAoCair[i] != null) pausarAoCair[i].enabled = pausadosAntes[i];
        }

        float ChaoEm(Vector3 p, float padrao)
        {
            return Physics.Raycast(p + cimaMundo * 0.6f, -cimaMundo, out var hit, 3f, mascaraChao, QueryTriggerInteraction.Ignore) ? hit.point.y : padrao;
        }

        // Leva a raiz do dono (e a câmera do jogador) para o chão embaixo do quadril enquanto o corpo voa/está caído.
        void SeguirRaiz()
        {
            var q = partes[0].rb.position;
            var alvo = new Vector3(q.x, ChaoEm(q, raizDono.position.y), q.z);
            MoverRaiz(alvo, null);
        }

        // Move a raiz do dono (posição e, se pedido, para onde olha) do jeito que cada dono aceita.
        void MoverRaiz(Vector3 pos, Vector3? frente)
        {
            if (jog != null)
            {
                bool on = cc != null && cc.enabled; if (cc != null) cc.enabled = false;
                raizDono.position = pos;
                if (frente.HasValue && frente.Value.sqrMagnitude > 1e-4f) { jog.facing = Tri.YawDe(frente.Value.normalized); raizDono.rotation = Tri.Rot(jog.facing); }
                if (cc != null) cc.enabled = on;
            }
            else if (mor != null)
                mor.Reposicionar(pos, frente.HasValue && frente.Value.sqrMagnitude > 1e-4f ? Tri.YawDe(frente.Value.normalized) : mor.Guinada);
            else
            {
                raizDono.position = pos;
                if (frente.HasValue && frente.Value.sqrMagnitude > 1e-4f) raizDono.rotation = Quaternion.LookRotation(frente.Value.normalized, cimaMundo);
            }
        }

        // alvo procedural pelo ângulo anatômico (flex, torção, lado; lado + = osso para baixo) — preso nos limites antes de virar alvo da mola
        void AlvoAnat(ParteCorpo id, float flex, float torcao, float lado)
        {
            int i = (int)id; var p = partes[i];
            var L = LimitesAnatomicos.Tabela[i];
            var qc = LimitesAnatomicos.RotAnat(Mathf.Clamp(flex, L.flexMin, L.flexMax), Mathf.Clamp(lado * p.sinalBaixo, -L.lateral, L.lateral), Mathf.Clamp(torcao, -L.torcao, L.torcao));
            var D = p.F * qc * Quaternion.Inverse(p.F);
            LimitesAnatomicos.Prender(ref D, p.F, L);          // ombro: cone anatômico
            p.alvoLocal = D * p.r0; p.temAlvo = true;
        }

        void SoltarAlvos() { foreach (var p in partes) p.temAlvo = false; }

        Vector3 CentroDeMassa()
        {
            Vector3 cm = Vector3.zero; float m = 0f;
            foreach (var p in partes) { cm += p.rb.worldCenterOfMass * p.rb.mass; m += p.rb.mass; }
            return cm / Mathf.Max(m, 1e-3f);
        }

        float MassaFisica() { float m = 0f; foreach (var p in partes) m += p.rb.mass; return m; }

        static bool EhPerna(int i) => i >= (int)ParteCorpo.CoxaE && i <= (int)ParteCorpo.PeD;
        static bool EhBraco(int i) => i >= (int)ParteCorpo.BracoE;
        static bool EhCabecaOuBraco(int i) => i == (int)ParteCorpo.Cabeca || EhBraco(i);
        static Vector3 Plano(Vector3 v) { v.y = 0f; return v; }

        void Desmontar()
        {
            DesregistrarContatos();
            DestruirGrafoLevantar();
            DevolverDono();
            if (sombra != null) Destroy(sombra.gameObject);
            protecao?.Dispose(); protecao = null;
            partes = null; finalRot = null; colisores = Array.Empty<Collider>();
            acordado = false; cinematico = true; congeladoPose = false; Estado = EstadoCorpo.Animado; peso = pesoAlvo = 0f;
        }

        // ------------------------------------------------------------------ medição (comparar com as fichas do GTA IV)
        float tInicioQueda = -1f, tAteChaoMedido = -1f, tCambaleioMedido = -1f; int passosMedidos;
        void MedirQueda()
        {
            if (tInicioQueda < 0f || tAteChaoMedido >= 0f || partes == null || cinematico) return;
            // 16/10: só o chão de verdade conta (como no TrafegoCidade: chão = sem Rigidbody). Antes o capô/teto do carro que atropelou
            // virava "chão" e o relatório dava o quadril no chão em 0,2 s com o corpo em cima do carro.
            var q = partes[0].rb.position;
            if (!Physics.Raycast(q + cimaMundo * 0.6f, -cimaMundo, out var hit, 3f, mascaraChao, QueryTriggerInteraction.Ignore) || hit.collider.attachedRigidbody != null) return;
            if (q.y - hit.point.y < 0.3f * escala) tAteChaoMedido = Time.time - tInicioQueda;
        }
        void MarcarInicio(TipoQueda t) { TipoQuedaAtual = t; tInicioQueda = Time.time; tAteChaoMedido = -1f; tCambaleioMedido = -1f; passosMedidos = 0; }
        public float TempoAteChaoMedido => tAteChaoMedido;

        public string RelatorioQueda()
        {
            var T = P.tempos;
            string ate = tAteChaoMedido >= 0f ? $"{tAteChaoMedido:F2} s" : "—";
            string camb = tCambaleioMedido >= 0f ? $"{tCambaleioMedido:F2} s" : "—";
            // 16/10: o ko_* é o nocaute de golpe; o atropelamento não tem ficha de tempo no IV (com capô o corpo sobe e é carregado)
            string refChao = TipoQuedaAtual == TipoQueda.Atropelamento ? "GTA IV: sem ficha de tempo para atropelamento — sem capô cai na hora, com capô é carregado"
                                                                       : $"GTA IV ko_*: {T.tempoAteChaoNocaute.min:F2}–{T.tempoAteChaoNocaute.max:F2} s";
            return $"Última queda: {TipoQuedaAtual} · quadril no chão em {ate} ({refChao}) · " +
                   $"cambaleou {camb} com {passosMedidos} passo(s) (GTA IV shoved_b/l/r {T.cambalearEmpurrao.min:F2}–{T.cambalearEmpurrao.max:F2} s, shoved_f {T.cambalearEmpurraoFrente:F2} s)";
        }
    }
}
