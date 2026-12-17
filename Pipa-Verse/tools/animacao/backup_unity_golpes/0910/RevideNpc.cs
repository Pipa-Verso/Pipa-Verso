using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PipaVerse
{
    /// <summary>
    /// Revide do morador (08/10/2026, Eduardo: "quando ele leva um golpe ele precisa vir violentamente pra cima do jogador").
    /// Depois do cambalear (ou de levantar da queda) o morador fica com raiva: CORRE até o jogador (corrida do jogador,
    /// AnimacoesJogadorGenies/correr, no avatar Genies visível, fase pela distância percorrida), e ao alcance BATE com os golpes
    /// aprovados no Blender (pose_kb_*: jab, direto, gancho, uppercut e às vezes o teep), em guarda viva entre um e outro.
    /// O golpe que acerta faz o jogador cambalear (<see cref="Golpes.Apanhar"/>). Se o jogador bater de novo, a ReacaoNpc
    /// assume (cambaleia/cai) e o revide continua quando ela termina. Desiste depois de <see cref="RAIVA_S"/> s sem acertar
    /// nem apanhar, se o jogador fugir para longe (<see cref="DESISTE_M"/> m) ou ficar fora do chão alcançável.
    /// </summary>
    [DefaultExecutionOrder(10002)] // depois da cópia de pose (EspelhoHumanoide 10000) e do AndarGenies; antes da pose calculada (20000)
    public class RevideNpc : MonoBehaviour, IFontePose
    {
        static readonly string[] GOLPES = { "pose_kb_jab", "pose_kb_direto", "pose_kb_gancho", "pose_kb_uppercut", "pose_kb_direto", "pose_kb_teep" };
        const string GUARDA = "pose_kb_guarda";
        const float VEL_CORRIDA = 4.6f;   // m/s (vem com tudo)
        const float ACEL = 9f;            // m/s² na arrancada e na freada
        const float ALCANCE = 0.95f;      // distância (centro a centro) em que para e bate
        const float SOLTA_M = 1.3f;       // jogador se afastou disso: volta a correr (fora do alcance do soco)
        const float DESISTE_M = 35f;
        const float RAIVA_S = 14f;
        const float MISTURA_S = 0.12f;
        const float GRAVIDADE = 22f;

        Morador morador; Personagem motor; ReacaoNpc reacao; CharacterController cc;
        Avatares.AvatarJogador av; PoseCalculadaGenies poseNpc;
        Jogador alvo;
        PlayableGraph graph; AnimationClipPlayable correr; HumanPoseHandler handler; HumanPose poseMotor, poseCorrida;
        Quaternion corrGuinada = Quaternion.identity;
        UnityEngine.Avatar avatarUsado; Transform quadrilUsado;   // esqueleto que o leitor de pose conhece (o Genies pode remontar)   // guinada média do clipe (importado com a orientação original) descontada
        Animator animVisivel; float durCorrida, passoCorrida, fase, escala = 1f, alturaQuadril;
        bool ativo, rotaAntes; int estado;   // 1 correndo, 2 golpe, 3 guarda
        float vel, vy, raiva, tEstado, pesoPose, proximaGuarda; int idxGolpe; bool acertou;
        string clipe; float quadro; Vector3 origem; Quaternion rot = Quaternion.identity;

        public bool Ativo => ativo;
        /// <summary>1 correndo, 2 golpe, 3 guarda (0 parado). Para testes.</summary>
        public int Estado => estado;

        // ------------------------------------------------ IFontePose (lido pelo PoseCalculadaGenies do avatar visível)
        public bool PoseAtiva => ativo && clipe != null && pesoPose > 0.001f && (reacao == null || !reacao.Ativo);
        public string PoseClipe => clipe;
        public float PosePeso => pesoPose;
        public float PoseQuadro => quadro;
        public Vector3 PoseOrigem => origem;
        public Quaternion PoseRot => rot;
        public string PoseClipe2 => null;
        public float PoseMistura => 0f;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => false;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => 0f;
        public Vector3 PoseOrigem2 => Vector3.zero;
        public Quaternion PoseRot2 => Quaternion.identity;
        public float PoseEscala => escala;

        void Awake()
        {
            morador = GetComponent<Morador>(); motor = GetComponent<Personagem>(); reacao = GetComponent<ReacaoNpc>();
            cc = GetComponent<CharacterController>(); av = GetComponent<Avatares.AvatarJogador>();
        }

        /// <summary>Começa (ou renova) o revide contra o jogador. Chamado pela ReacaoNpc quando o morador termina de pé.</summary>
        public void Comecar(Jogador jogador)
        {
            if (jogador == null || morador == null || av == null || !av.Pronto || av.AnimatorVisivel == null) return;
            alvo = jogador; raiva = 0f;
            if (ativo) { if (motor != null) motor.Pausar(); MudarEstado(1); return; }   // a reação religou o Personagem
            if (!Montar()) return;
            rotaAntes = morador.rotaPropria; morador.rotaPropria = true;
            if (motor != null) motor.Pausar();   // o Personagem anima o mesmo esqueleto Genies: quem manda agora é o revide
            ativo = true; vel = 0f; vy = 0f; pesoPose = 0f; clipe = null; idxGolpe = Random.Range(0, 2);
            MudarEstado(1);
        }

        bool Montar()
        {
            animVisivel = av.AnimatorVisivel;
            var clipCorrer = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/correr");
            if (clipCorrer == null || !clipCorrer.humanMotion || animVisivel.avatar == null || !animVisivel.avatar.isHuman) return false;
            var quadril = animVisivel.GetBoneTransform(HumanBodyBones.Hips);
            alturaQuadril = quadril != null ? quadril.position.y - transform.position.y : 0.87f;
            const float hClip = 0.725f;   // quadril EM PÉ do esqueleto Genies no Blender (1º quadro das reações; a guarda é agachada)
            escala = hClip > 0.3f && alturaQuadril > 0.3f ? Mathf.Clamp(alturaQuadril / hClip, 0.55f, 1.6f) : 1f;
            if (graph.IsValid()) graph.Destroy();
            graph = PlayableGraph.Create(name + "_revide");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            correr = AnimationClipPlayable.Create(graph, clipCorrer);
            correr.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(graph, "correr", animVisivel).SetSourcePlayable(correr);
            handler = new HumanPoseHandler(animVisivel.avatar, animVisivel.transform);
            avatarUsado = animVisivel.avatar; quadrilUsado = animVisivel.GetBoneTransform(HumanBodyBones.Hips);
            durCorrida = clipCorrer.length;
            float passoClip = clipCorrer.averageSpeed.magnitude * clipCorrer.length;
            passoCorrida = (passoClip > 0.8f ? passoClip : 2.4f) * (alturaQuadril > 0.3f ? alturaQuadril / 0.869f : 1f);
            // a corrida é importada com KeepOriginalOrientation: mede a guinada média do corpo no ciclo e desconta (senão corre de lado)
            var soma = Vector3.zero; var hp = new HumanPose();
            for (int i = 0; i < 8; i++)
            {
                correr.SetTime(durCorrida * i / 8f); graph.Evaluate(0f); handler.GetHumanPose(ref hp);
                var f = hp.bodyRotation * Vector3.forward; f.y = 0f; if (f.sqrMagnitude > 1e-6f) soma += f.normalized;
            }
            corrGuinada = soma.sqrMagnitude > 1e-6f ? Quaternion.Inverse(Quaternion.LookRotation(soma.normalized, Vector3.up)) : Quaternion.identity;
            poseNpc = av.Raiz.GetComponent<PoseCalculadaGenies>();
            if (poseNpc == null) poseNpc = av.Raiz.gameObject.AddComponent<PoseCalculadaGenies>();
            poseNpc.enabled = true;
            poseNpc.Configurar(this, av.Raiz);
            return true;
        }

        void MudarEstado(int e) { estado = e; tEstado = 0f; }

        void Update()
        {
            if (!ativo) return;
            float dt = Time.deltaTime;
            if (reacao != null && reacao.Ativo) { vel = 0f; pesoPose = 0f; clipe = null; return; }   // apanhando: a ReacaoNpc manda
            if (alvo == null || !av.Pronto) { Parar(); return; }
            var p = transform.position; var pa = alvo.transform.position;
            var d = pa - p; float dy = d.y; d.y = 0f; float dist = d.magnitude;
            raiva += dt;
            if (dist > DESISTE_M || raiva > RAIVA_S || Mathf.Abs(dy) > 2.5f) { Parar(); return; }
            var dir = dist > 0.01f ? d / dist : transform.forward;

            if (estado == 1)
            {
                // corre na direção do jogador (freia chegando no alcance) e vira de frente para ele
                float alvoVel = dist > ALCANCE + 0.6f ? VEL_CORRIDA : Mathf.Lerp(0f, VEL_CORRIDA, (dist - ALCANCE) / 0.6f);
                vel = Mathf.MoveTowards(vel, Mathf.Max(0f, alvoVel), ACEL * dt);
                pesoPose = Mathf.MoveTowards(pesoPose, 0f, dt / MISTURA_S);
                Mover(dir * Mathf.Min(vel * dt, Mathf.Max(0f, dist - ALCANCE)), dt, Tri.YawDe(dir));   // nunca passa do alcance
                if (dist <= ALCANCE + 0.05f) ProximoGolpe();
                return;
            }
            vel = 0f;
            Mover(Vector3.zero, dt, Tri.YawDe(dir));
            tEstado += dt;
            if (estado == 3)
            {
                // guarda viva curta entre os golpes; o jogador se afastou: volta a correr
                pesoPose = Mathf.MoveTowards(pesoPose, 1f, dt / MISTURA_S);
                clipe = GUARDA; origem = transform.position; rot = Tri.Rot(Tri.YawDe(dir));
                quadro = Mathf.Repeat(tEstado * 30f, PoseCalculadaGenies.Quadros(GUARDA));
                if (dist > SOLTA_M) { MudarEstado(1); return; }
                if (tEstado >= proximaGuarda) ProximoGolpe();
                return;
            }
            // golpe: corpo inteiro no lugar onde começou, virado para onde o jogador estava
            pesoPose = Mathf.MoveTowards(pesoPose, 1f, dt / MISTURA_S);
            int n = PoseCalculadaGenies.Quadros(clipe);
            quadro = Mathf.Min(tEstado * 30f, n - 1);
            if (!acertou && quadro >= Impacto(clipe))
            {
                acertou = true;
                var frente = rot * Vector3.forward;
                if (dist < ALCANCE * Mathf.Max(1f, escala) + 0.45f && Vector3.Angle(frente, d) < 60f && alvo.GetComponent<Golpes>() is Golpes g
                    && g.Apanhar(transform.position)) raiva = 0f;
            }
            if (quadro >= n - 1) { MudarEstado(3); proximaGuarda = 0.25f + Random.value * 0.45f; clipe = GUARDA; }
        }

        static float Impacto(string c) => c == "pose_kb_uppercut" ? 7f : c == "pose_kb_teep" ? 9f : 6f;

        void ProximoGolpe()
        {
            clipe = GOLPES[idxGolpe % GOLPES.Length]; idxGolpe += Random.value < 0.25f ? 2 : 1;
            if (PoseCalculadaGenies.Quadros(clipe) == 0) { Parar(); return; }
            var d = alvo.transform.position - transform.position; d.y = 0f;
            rot = Tri.Rot(d.sqrMagnitude > 1e-4f ? Tri.YawDe(d) : Tri.YawDe(transform));
            origem = transform.position; acertou = false;
            MudarEstado(2);
        }

        /// <summary>Anda com o CharacterController (colide com paredes, cai com a gravidade) e guarda posição/giro no morador.</summary>
        void Mover(Vector3 passo, float dt, float yaw)
        {
            float yawAtual = Tri.YawDe(transform);
            yaw = Mathf.LerpAngle(yawAtual * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 1f - Mathf.Exp(-14f * dt)) * Mathf.Deg2Rad;
            if (cc != null && cc.enabled)
            {
                vy = cc.isGrounded ? -0.4f / Mathf.Max(dt, 1e-4f) : vy - GRAVIDADE * dt;
                cc.Move(passo + Vector3.up * vy * dt);
            }
            else transform.position += passo;
            morador.Reposicionar(transform.position, yaw);
            fase = Mathf.Repeat(fase + passo.magnitude / Mathf.Max(0.1f, passoCorrida), 1f);
        }

        /// <summary>Corrida no avatar visível (só enquanto corre; o golpe e a guarda vêm da pose calculada por cima).</summary>
        void LateUpdate()
        {
            if (!ativo || estado != 1 || !graph.IsValid() || handler == null || animVisivel == null) return;
            if (reacao != null && reacao.Ativo) return;
            // esqueleto remontado pelo Genies: ler a pose com ossos destruídos derruba o Unity (crash nativo) — encerra o revide
            if (animVisivel.avatar != avatarUsado || quadrilUsado == null || animVisivel.GetBoneTransform(HumanBodyBones.Hips) != quadrilUsado) { Parar(); return; }
            handler.GetHumanPose(ref poseMotor);
            correr.SetTime(fase * durCorrida);
            graph.Evaluate(0f);
            handler.GetHumanPose(ref poseCorrida);
            // quem anda é a raiz do morador: o quadril fica no lugar do motor (sem o avanço do clipe)
            var corpo = poseMotor.bodyPosition; corpo.y = poseCorrida.bodyPosition.y;
            poseCorrida.bodyPosition = corpo;
            poseCorrida.bodyRotation = corrGuinada * poseCorrida.bodyRotation;
            handler.SetHumanPose(ref poseCorrida);
        }

        /// <summary>Fim do revide: volta ao que fazia.</summary>
        public void Parar()
        {
            if (!ativo) return;
            ativo = false; clipe = null; pesoPose = 0f; estado = 0;
            if (graph.IsValid()) graph.Destroy();
            handler?.Dispose(); handler = null;
            if (morador != null && (reacao == null || !reacao.Ativo))
            {
                morador.rotaPropria = rotaAntes;
                var info = morador.info;
                if (motor != null) { motor.enabled = true; motor.Preparar(); motor.TocarAgora(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : motor.animacaoInicial); }
            }
        }

        void OnDisable() => Parar();
        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); handler?.Dispose(); }
    }
}
