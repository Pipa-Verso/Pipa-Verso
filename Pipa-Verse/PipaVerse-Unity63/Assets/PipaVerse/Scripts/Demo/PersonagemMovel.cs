using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Personagem que o roteiro move (o Digo correndo para a praça, o NPC
    /// correndo atrás da pipa): anda pela malha de navegação (escadas, rampas
    /// e ruas do cenário), anima andar/correr pela velocidade e vira para o alvo.
    /// </summary>
    public class PersonagemMovel : MonoBehaviour
    {
        public Personagem personagem;
        public NavMeshAgent agente;
        public string animAndar = "andar", animCorrer = "correr", animParado = "idle_peso";
        public System.Action aoChegar;
        /// <summary>Quando o roteiro quer outra animação parada (acenar, empinar), não força o idle.</summary>
        public bool travaAnim;
        float yaw;
        bool indo;

        public bool Andando => indo;
        /// <summary>25/11/2026 (ordem do dono: ninguém desliza): acima desta velocidade do corpo (m/s) as pernas andam; abaixo, parado. Era 0,3.</summary>
        public static float VEL_ANDA = 0.15f;
        /// <summary>07/12/2026 (npcs4): a caminho (Ir), acima disto (m/s) as pernas andam no ritmo do deslocamento; ≈ RITMO_MIN × v_natural da criança
        /// (0,08 × 0,73 = 0,06): abaixo, nem o ritmo mínimo acompanha e o corpo está praticamente parado.</summary>
        public static float VEL_PE = 0.05f;
        /// <summary>Ritmo mínimo do clipe de andar (velocidade do corpo ÷ velocidade natural do clipe). Era 0,3: abaixo disso o pé andava mais que o corpo.</summary>
        public static float RITMO_MIN = 0.08f;
        /// <summary>26/11/2026 (ANDAR_NPCS): ritmo do clipe de correr na faixa em que o jogador o usa (Jogador.cs:771). Era 0,7…1,6.</summary>
        public static float RITMO_CORRER_MIN = 0.6f, RITMO_CORRER_MAX = 2.2f;
        /// <summary>26/11/2026 (ANDAR_NPCS): quem corre não vai mais rápido do que o clipe de correr aguenta no teto do ritmo (+10 %): acima disso
        /// as pernas não acompanham e o pé desliza. Ex.: empinador atrás de pipa pedia 5,4 m/s; com o corpo dele dá ~4,7 m/s.</summary>
        /// 04/12/2026 (5b do avaliador): LIGADO e sem folga (1,0): teto = max(3,3; 2,2 × v_nat_correr) — acima disso nem o ritmo máximo
        /// acompanha o corpo. Digo (meta 1,895): 2,2 × 1,895 = 4,17 m/s; NPC Genies: 2,2 × 6,2 × escala = 13,6 × escala (nunca limita na
        /// prática). Só vale no Ir do PersonagemMovel (NPC de roteiro); o jogador não passa por aqui.
        public static bool LIMITAR_VEL_AO_CLIPE = true; public static float FOLGA_VEL_CLIPE = 1.0f;

        // ---------------------------------------------------------------- 01/12/2026 (bug 7, Eduardo no vídeo da Vila: a molecada que empina no
        // terrão DESLIZA parada na pose da pipa, sem mexer as pernas). Achado: a caminhada só tocava quando o roteiro pedia (indo) e pela
        // velocidade do NavMeshAgent, nunca pelo deslocamento de verdade do corpo. Parada (travaAnim) a criança era empurrada pelo desvio entre
        // agentes (quem corre atrás de pipa a 5,4 m/s, o cachorro, pedestres) com a velocidade do agente ~0 e o Update saía antes de animar.
        //  • a velocidade REAL do corpo (deslocamento por quadro, filtrado e suavizado) entra na escolha andar/correr: max(real, agente);
        //  • parada com o roteiro no controle (!indo && travaAnim) o agente continua no mundo (os outros desviam dele) mas não mexe mais no
        //    corpo (updatePosition desligado; o agente volta para o corpo a cada quadro): ninguém empurra quem está empinando;
        //  • se mesmo assim o corpo sai do lugar numa animação de ficar em pé, as pernas andam no ritmo do deslocamento.
        float vReal, vQuadroAnt; Vector3 posAnt; bool temPosAnt;
        /// <summary>Onde o corpo estava no último quadro estacionado (para saber se foi um roteiro que mexeu nele ou no agente).</summary>
        Vector3 posParado;
        /// <summary>A caminhada foi pedida pelo deslocamento (sem caminho do roteiro): ao parar volta para <see cref="animParado"/>.</summary>
        bool andandoPeloCorpo;
        /// <summary>Salto do agente (m) acima do qual a diferença entre agente e corpo é um Warp de roteiro, não um empurrão.</summary>
        const float TELEPORTE = 0.5f;
        /// <summary>01/12/2026: velocidade horizontal real do corpo (m/s), pelo deslocamento (suavizada; teleportes e saltos de 1 quadro não contam).</summary>
        public float VelocidadeReal => vReal;
        /// <summary>01/12/2026: este componente está tocando andar/correr agora (a caminho, empurrado ou carregado).</summary>
        public bool PernasAndando { get; private set; }
        /// <summary>01/12/2026: parado com o roteiro no controle, o agente não move o corpo (não é empurrado pelos outros).</summary>
        public bool Estacionado => agente != null && agente.enabled && !agente.updatePosition;
        /// <summary>01/12/2026: diagnóstico do deslize (DESLIGADO por padrão): 1 linha por segundo por personagem a até <see cref="DIAG_RAIO"/> m
        /// da câmera, com velocidade real, velocidade do agente, clipe, Andando/travaAnim e peso da pose da pipa nas pernas. Liga pelo menu
        /// PipaVerse/Diagnóstico/Deslize dos NPCs (no Play) ou pondo true aqui. Vale também para os pedestres (NavegacaoNpc).</summary>
        public static bool DIAG_DESLIZE = false;
        public static float DIAG_RAIO = 40f;
        float proxDiag;
#if UNITY_EDITOR
        [UnityEditor.MenuItem("PipaVerse/Diagnóstico/Deslize dos NPCs (liga e desliga)")]
        static void AlternarDiagDeslize() { DIAG_DESLIZE = !DIAG_DESLIZE; Debug.Log("[DESLIZE] diagnóstico " + (DIAG_DESLIZE ? "LIGADO" : "desligado")); }
#endif

        void OnEnable()
        {
            temPosAnt = false; vReal = 0f; vQuadroAnt = 0f; andandoPeloCorpo = false;
            if (TryGetComponent<Personagem>(out var pg)) pg.NovoDono();   // 04/12/2026 (N5): a guarda do Personagem passa a ver este dono
            posParado = transform.position;   // religado, o agente volta no lugar do corpo: diferença grande depois disso é Warp de roteiro
        }

        void OnDisable()
        {
            // desligado estacionado (SetActive(false) da ida para casa): o agente volta a mover o corpo quando religar
            if (agente != null && agente.enabled && agente.isOnNavMesh && !agente.updatePosition) agente.updatePosition = true;
        }

        /// <summary>
        /// 01/12/2026 (bug 7): velocidade real pelo deslocamento horizontal do corpo. Um salto de um quadro só (Warp de ajuste, SetActive,
        /// teleporte do roteiro) não conta: vale o menor de dois quadros seguidos e nada acima de 12 m/s.
        /// </summary>
        void MedirVelocidadeReal(float dt)
        {
            var p = transform.position;
            if (!temPosAnt || dt <= 1e-5f) { posAnt = p; temPosAnt = true; return; }
            var d = p - posAnt; d.y = 0f; posAnt = p;
            float vq = d.magnitude / dt;
            if (vq > 12f) vq = 0f;
            float filtrada = Mathf.Min(vq, vQuadroAnt);
            vQuadroAnt = vq;
            // 04/12/2026 (item 4 do avaliador): sem a suavização exponencial (constante 0,1 s): ao parar de 1,3 m/s o pé seguia andando
            // 1,3 × 0,1 = 0,13 m com o corpo parado. O menor de dois quadros já tira o salto de um quadro; o ritmo fica o deslocamento real.
            vReal = filtrada;
            if (vReal < 0.01f) vReal = 0f;
        }
        /// <summary>04/12/2026: quadros seguidos abaixo de VEL_ANDA para parar a caminhada pelo corpo (ParadoComRoteiro).</summary>
        public static int QUADROS_PARA = 3;
        int quadrosParado;
        /// <summary>07/12/2026 (npcs3, criança quase parada a 0,06 m/s com 1–7 passos/s): além dos QUADROS_PARA quadros, a caminhada só para depois
        /// de PARA_S s seguidos abaixo de VEL_ANDA. Em quadros, 3 = 0,05 s a 60 fps e 0,2 s a 15 fps: um agente travado/empurrado (vReal pulando em
        /// volta de 0,15) entrava e saía do andar várias vezes por segundo, e cada entrada recomeça o clipe do quadro 0 (um "passo" novo). Na
        /// parada curta as pernas seguem no ritmo do deslocamento (≥ RITMO_MIN: quase paradas), sem recomeçar.</summary>
        public static float PARA_S = 0.3f;
        float tAbaixo;
        bool AindaAnda(float vel, float dt) { tAbaixo += dt; return ++quadrosParado < QUADROS_PARA || tAbaixo < PARA_S; }

        // ---------------------------------------------------------------- 07/12/2026 (npcs3): o pé de apoio não roda com o corpo
        // Medido no Play (07/12): crianças andando a 0,2–0,45 m/s arrastam o pé plantado 8–40 cm (a 0,65–0,8 m/s, 1,4–2 cm; às vezes 26–48 cm).
        // Conta do clipe andar_natural (curvas RootT/LeftFootT/RightFootT do .anim): o pé no apoio recua 1,02–1,53 humanScale/s contra o corpo a
        // 1,12 (média); o que sobra por apoio é 0,027–0,046 humanScale = 2–3 cm na criança, e NÃO depende do ritmo (o pé e o corpo escalam
        // juntos) — é o 1,4–2 cm medido a 0,65–0,8 m/s. O que cresce é o GIRO: aqui o corpo vira para a direção do agente (DampAngle 10/s) e
        // o pé de apoio, a r = 0,06–0,35 m da raiz (lateral 0,074–0,12 hs, frente/trás −0,52…+0,25 hs), roda junto: arrasto = r × ângulo.
        // O passo de giro do Rival (até 60° num passo de 0,4 m) e o começo do passeio (virar até 180°) são lentos e com giro grande:
        // 60° × 0,1–0,35 m = 10–37 cm. Agora, enquanto as pernas andam, cada giro do corpo é feito EM VOLTA do pé de apoio (o mais baixo):
        // a raiz anda r − R(Δ)·r e o pé fica onde estava. O deslocamento do pivô não entra na velocidade medida (não acelera o ritmo).
        /// <summary>Liga o giro em volta do pé de apoio (false = como antes: o corpo gira na raiz).</summary>
        public static bool GIRO_NO_PE = true;
        /// <summary>m: maior deslocamento da raiz por quadro pelo pivô (acima disso é troca de pose/remontagem: não mexe).</summary>
        public static float PIVO_MAX = 0.12f;
        void GirarNoPe(float yawAntes, float yawDepois)
        {
            if (!GIRO_NO_PE || !PernasAndando || personagem == null || agente == null) return;
            if (Mathf.Abs(Mathf.DeltaAngle(yawAntes * Mathf.Rad2Deg, yawDepois * Mathf.Rad2Deg)) < 0.05f) return;
            var an = personagem.Animator; if (an == null || !an.isHuman || !an.gameObject.activeInHierarchy) return;
            var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot); var pd = an.GetBoneTransform(HumanBodyBones.RightFoot);
            if (pe == null || pd == null) return;
            var apoio = pe.position.y <= pd.position.y ? pe.position : pd.position;   // pose do quadro anterior = onde o pé está no chão
            var r = apoio - transform.position; r.y = 0f;
            var delta = Tri.Rot(yawDepois) * Quaternion.Inverse(Tri.Rot(yawAntes));
            var off = r - delta * r; off.y = 0f;
            if (off.sqrMagnitude < 1e-8f || off.sqrMagnitude > PIVO_MAX * PIVO_MAX) return;
            if (agente.enabled && agente.isOnNavMesh && agente.updatePosition) agente.Move(off); else transform.position += off;
            posAnt += off;   // a velocidade medida no próximo quadro é só a do agente
        }

        /// <summary>
        /// 01/12/2026 (bug 7): estaciona/solta o agente. Estacionado (parado com o roteiro no controle) o agente fica no mundo — quem anda
        /// desvia dele — mas não move o corpo (updatePosition desligado): o empurrão do desvio só desloca o agente, que volta para o corpo a
        /// cada quadro. Um roteiro que mexe no corpo leva o agente junto; um roteiro que dá Warp no agente leva o corpo junto.
        /// </summary>
        bool buscouEmp, souEmp;
        void Estacionar(bool sim)
        {
            if (agente == null || !agente.enabled || !agente.isOnNavMesh) return;
            var corpo = transform.position;
            if (sim)
            {
                if (agente.updatePosition) { agente.updatePosition = false; posParado = corpo; return; }
                var dc = corpo - posParado; dc.y = 0f;
                var da = agente.nextPosition - corpo; da.y = 0f;
                if (dc.sqrMagnitude > 1e-6f)
                {
                    // um roteiro mexeu no corpo (transform.position): o agente vai junto
                    if (dc.sqrMagnitude > TELEPORTE * TELEPORTE) agente.Warp(corpo); else agente.nextPosition = corpo;
                }
                else if (da.sqrMagnitude > TELEPORTE * TELEPORTE) agente.updatePosition = true;   // Warp de roteiro: o corpo vai para o agente (estaciona de novo no próximo quadro)
                else if (da.sqrMagnitude > 0.0004f) agente.nextPosition = corpo;                   // empurrão de outro agente: o corpo fica, o agente volta
                posParado = transform.position;
            }
            else if (!agente.updatePosition)
            {
                var dc = corpo - posParado; dc.y = 0f;
                var da = agente.nextPosition - corpo; da.y = 0f;
                // Warp de roteiro enquanto estacionado (o corpo não mexeu e o agente está longe): vale a posição do agente
                bool warp = dc.sqrMagnitude <= 1e-6f && da.sqrMagnitude > TELEPORTE * TELEPORTE;
                if (!warp) agente.nextPosition = corpo;   // sem o empurrão acumulado: o agente sai de onde o corpo está
                agente.updatePosition = true;
            }
        }

        /// <summary>
        /// 01/12/2026: estacionado, confere de novo depois das corrotinas do quadro (rodam entre o Update e o LateUpdate): um roteiro que
        /// deu Warp ou soltou o travaAnim numa corrotina (tropeço da 2.4: Warp para onde o clipe terminou + idle no mesmo quadro) leva o
        /// corpo junto já neste quadro, antes da cópia de pose do Digo (EspelhoHumanoide, LateUpdate 10000) — sem um quadro no lugar velho.
        /// </summary>
        void LateUpdate()
        {
            if (agente != null && agente.enabled && !agente.updatePosition && agente.isOnNavMesh) Estacionar(!indo && (travaAnim || souEmp));
        }

        /// <summary>Toca andar/correr (ou escada) no ritmo de <paramref name="vel"/> m/s.
        /// 04/12/2026: pelo caminho único do Personagem (TocarLocomocao): correr com histerese entre 0,6 × v_nat_correr e 2,2 × v_nat_andar do
        /// clipe que este personagem tem (adulto: entra 4,12 / sai 3,72 m/s; criança 0,83: 3,6 / 3,2; Digo: 1,443 / 1,137), escolha
        /// andar_natural/andar_jogador pela mesma velocidade do ritmo, ritmo = vel / v_natural × (escala na v_natural).</summary>
        void TocarLocomocao(float vel, float vy) => personagem.TocarLocomocao(vel, vy, animAndar, animCorrer, 3.2f, 0.3f, 0.25f);

        /// <summary>Animações de ficar em pé parado (espera e as da pipa): só por cima delas o deslocamento põe as pernas para andar —
        /// nunca por cima de um clipe do roteiro (acenar, falar, pegar do chão, tropeço, sentado…).</summary>
        bool ParadoEmPe(string a) => a != null && (a == animParado || a == "idle_peso" || a == "idle" || a == "pipa_parado" || a == "puxar_linha" || a == "recolher");

        /// <summary>
        /// 01/12/2026 (bug 7): parado com o roteiro no controle. Antes saía sem animar; agora, se o corpo está de fato saindo do lugar
        /// (estacionado ninguém empurra, mas um roteiro pode carregar o corpo) numa animação de ficar em pé, as pernas andam; ao parar,
        /// volta para a espera do roteiro (<see cref="animParado"/>).
        /// </summary>
        void ParadoComRoteiro(float vy)
        {
            // 04/12/2026: no NPC Genies o rótulo pedido ("falar", "acenar", "espera_b") vira idle_peso na classificação — o que toca de
            // fato (ClipeReal) é ficar em pé, e o corpo carregado pelo roteiro tem que andar também
            bool emPe = andandoPeloCorpo || ParadoEmPe(personagem.Animacao) || (personagem.npcGenies && ParadoEmPe(personagem.ClipeReal));
            // 04/12/2026 (item 4): já andando pelo corpo, segue enquanto não houver QUADROS_PARA quadros seguidos abaixo de VEL_ANDA (um
            // quadro sem deslocamento não troca o clipe); o ritmo é o do deslocamento do quadro (vReal sem suavização, ver MedirVelocidadeReal)
            if (andandoPeloCorpo && vReal <= VEL_ANDA && AindaAnda(vReal, Time.deltaTime) && !personagem.Ocupado) { TocarLocomocao(vReal, vy); return; }
            if (vReal > VEL_ANDA && emPe && !personagem.Ocupado)
            {
                quadrosParado = 0; tAbaixo = 0f;
                TocarLocomocao(vReal, vy);
                andandoPeloCorpo = true; PernasAndando = true;
                return;
            }
            quadrosParado = 0; tAbaixo = 0f;
            PernasAndando = false;
            if (andandoPeloCorpo)
            {
                andandoPeloCorpo = false;
                if (!personagem.Ocupado) personagem.Tocar(animParado, 0.3f);
            }
        }

        /// <summary>01/12/2026: 1 linha por segundo (só com <see cref="DIAG_DESLIZE"/>) — "DESLIZANDO" = corpo andando sem clipe de andar
        /// por baixo nem pernas livres da pose da pipa.</summary>
        void Diagnostico(float vAgente)
        {
            if (!DIAG_DESLIZE || Time.time < proxDiag) return;
            proxDiag = Time.time + 1f;
            var cam = Camera.main;
            if (cam != null && (cam.transform.position - transform.position).sqrMagnitude > DIAG_RAIO * DIAG_RAIO) return;
            string pedido = personagem != null ? personagem.Animacao : null, real = personagem != null ? personagem.ClipeReal : null;
            bool clipeAnda = real != null && (real.StartsWith("andar") || real.StartsWith("correr") || real.StartsWith("escada") || real.StartsWith("descer") || real.StartsWith("subir"));
            var emp = GetComponent<EmpinarComoJogador>();
            float pernasPose = emp != null && emp.PoseAtiva ? emp.PosePesoPernas : 0f;
            bool desliza = vReal > VEL_ANDA && (!clipeAnda || pernasPose > 0.5f);
            Debug.Log($"[DESLIZE]{(desliza ? " DESLIZANDO" : "")} {name}: vReal={vReal:0.00} vAgente={vAgente:0.00} clipe={pedido}/{real} Andando={indo} travaAnim={travaAnim} " +
                      $"estacionado={Estacionado} pernasAndando={PernasAndando} posePernas={pernasPose:0.00} ocupado={(personagem != null && personagem.Ocupado)}");
        }

        public void Configurar()
        {
            personagem = GetComponent<Personagem>();
            var cc = GetComponent<CharacterController>();
            if (cc != null) Destroy(cc);
            // corpo sólido: o jogador não atravessa quem anda pelo roteiro
            if (GetComponent<CapsuleCollider>() == null)
            {
                var col = gameObject.AddComponent<CapsuleCollider>();
                col.radius = 0.3f;
                col.height = 1.7f;
                col.center = new Vector3(0, 0.85f, 0);
            }
            agente = GetComponent<NavMeshAgent>();
            if (agente == null) agente = gameObject.AddComponent<NavMeshAgent>();
            if (!agente.updatePosition) agente.updatePosition = true;   // 01/12/2026: reconfigurado estacionado: o Warp abaixo leva o corpo junto
            agente.radius = 0.36f;
            agente.height = 1.8f;
            agente.speed = 4.5f;
            agente.acceleration = 30f;
            agente.angularSpeed = 720f;
            agente.stoppingDistance = 0.4f;
            agente.updateRotation = false;
            agente.autoBraking = true;
            agente.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            yaw = Tri.YawDe(transform);
            if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas)) agente.Warp(hit.position);
        }

        /// <summary>m/s até onde o Ir anda sem a freada automática do agente (ver Ir).</summary>
        public static float SEM_FREIO_ATE = 1.0f;

        public void Ir(Vector3 destino, float velocidade, System.Action aoChegar = null)
        {
            this.aoChegar = aoChegar;
            Estacionar(false);   // 01/12/2026: estacionado, o agente volta a levar o corpo antes do caminho novo
            if (LIMITAR_VEL_AO_CLIPE && velocidade > 3.2f && personagem != null) { float nat = personagem.VelocidadeNatural(animCorrer) ?? 0f; if (nat > 0.05f) velocidade = Mathf.Min(velocidade, Mathf.Max(3.3f, FOLGA_VEL_CLIPE * RITMO_CORRER_MAX * nat)); }   // 26/11 ANDAR_NPCS
            velocidade = VelocidadeQueOClipeCobre(velocidade);   // 07/12/2026 (npcs6): nem andar acima do que o andar cobre
            vAlvo = velocidade;
            // 07/12/2026 (npcs6): saindo do parado, a raiz acelera junto com o peso das pernas do andar (Update, partida)
            if (!PernasAndando && vReal < VEL_ANDA && PARTIDA_NA_MISTURA) { partida = true; tPartida = 0f; agente.speed = Mathf.Max(0.01f, velocidade * PARTIDA_W_MIN); }
            else agente.speed = velocidade;
            // 07/12/2026 (npcs3): andando (até SEM_FREIO_ATE m/s) sem a freada automática do agente: ela tirava a velocidade aos poucos perto do
            // destino (passeio de 1,5 m da molecada, passo de giro de 0,4 m do Rival: quase todo o trajeto dentro da freada) e a criança andava a
            // 0,2–0,45 m/s — passada inteira do clipe em 2–4× mais tempo, e todo giro/erro de velocidade somado no apoio longo. Sem ela o corpo vai
            // na velocidade pedida até o "chegou" (remainingDistance ≤ stoppingDistance + 0,05: a 1 m/s e 15 fps anda 7 cm por quadro, dentro
            // da janela). Correndo continua com a freada (a 4 m/s um quadro passa da janela).
            agente.autoBraking = velocidade > SEM_FREIO_ATE;
            agente.isStopped = false;
            if (NavMesh.SamplePosition(destino, out var hit, 4f, NavMesh.AllAreas)) destino = hit.position;
            agente.SetDestination(destino);
            indo = true;
        }

        // ---------------------------------------------------------------- 07/12/2026 (npcs6, medido no Play com o npcs_passos2_0712.cs)
        // PARTIDA: Davi E 17,1 cm (t 0,12–0,32 s, raiz 0,74 m/s, pipa_parado→andar), Ana E 26,6, Gui E 21,0, Yasmin E 21,6, Lívia E 17,0 — a raiz
        // saía já na velocidade cheia (aceleração do agente 30 m/s²) enquanto as pernas da pose de empinar/parado ainda saíam (0,2 s): o pé da pose
        // vai com a raiz. Conta: pé = (1 − W)·v_raiz (W = peso das pernas no andar; o andar no ritmo da raiz deixa o pé dele parado). Raiz na
        // velocidade cheia: ∫(1 − W)·V dt = V·T/2 = 0,74 × 0,25/2 = 9 cm, mais o começo antes de o andar ser pedido. Agora v_raiz = V·W²:
        // ∫(1 − W)·W²·V dt = V·T/12 = 1,5 cm (0,91 m/s: 1,9 cm) — e o pé que encosta fica preso no chão durante a mistura (PesNoChaoNpc.travaTransicao).
        // PARADA: Enzo E 10,7 cm, Lívia E 7,8, Bela 5,2/5,2 — raiz 0 m/s seca (sem freada até 1 m/s) e a mistura para a pose parada arrastando o pé.
        // Agora a raiz desacelera nos últimos FREIO_M (v = V·√(resto/FREIO_M), nunca abaixo de FREIO_V_MIN·V) com o andar no ritmo dela, e os pés
        // ficam presos durante a mistura para a pose (PARADA_TRAVA_S); depois cada pé volta à pose num passo curto (um por vez), sem arrastar.
        // CORRER/ANDAR: Sofia a 2,40 m/s com o clipe andar (27 cm): acima de ANDAR_RITMO_MAX × v_natural do andar, ou corre (velocidade de entrada
        // do correr) ou anda no máximo — o que ficar mais perto do pedido (VelocidadeQueOClipeCobre).
        /// <summary>Liga a partida na mistura (false = como antes: velocidade cheia na hora).</summary>
        public static bool PARTIDA_NA_MISTURA = true;
        /// <summary>Fração mínima da velocidade na partida (o agente precisa de alguma velocidade para o caminho andar); s máximos de partida.</summary>
        public static float PARTIDA_W_MIN = 0.02f, PARTIDA_MAX_S = 1.0f;
        /// <summary>m finais em que a raiz desacelera; fração mínima da velocidade na freada; s em que os pés ficam presos depois de chegar.</summary>
        public static float FREIO_M = 0.3f, FREIO_V_MIN = 0.3f, PARADA_TRAVA_S = 0.45f;
        /// <summary>Ritmo máximo do andar (velocidade ÷ v_natural do andar) que o andar cobre sem o pé escorregar.</summary>
        public static float ANDAR_RITMO_MAX = 1.5f;
        bool partida; float tPartida, vAlvo, tParou = -10f;
        Avatares.PesNoChaoNpc pesTrava; bool buscouPesTrava;

        /// <summary>Velocidade pedida levada para dentro do que o clipe cobre: até ANDAR_RITMO_MAX × v_natural do andar anda; a partir da entrada
        /// do correr (Personagem.LimitesCorrer) corre; no meio, vai para a ponta mais perto (em proporção).</summary>
        float VelocidadeQueOClipeCobre(float v)
        {
            if (personagem == null) return v;
            float na = personagem.VelocidadeNatural(animAndar) ?? 0f; if (na <= 0.05f) return v;
            float andarMax = ANDAR_RITMO_MAX * na; if (v <= andarMax) return v;
            personagem.LimitesCorrer(animAndar, animCorrer, 3.2f, out _, out float entra);
            if (entra == float.MaxValue || entra <= andarMax || v >= entra) return v;
            return v / andarMax <= entra / v ? andarMax : entra + 0.02f;
        }

        /// <summary>Peso (0…1) das pernas no clipe de deslocamento que toca: peso do clipe no mixer × (1 − peso das pernas da pose de empinar).</summary>
        float PesoPernasAndando()
        {
            if (personagem == null) return 1f;
            string r = personagem.ClipeReal; if (string.IsNullOrEmpty(r)) return 0f;
            float w = r.StartsWith("andar") || r.StartsWith("correr") || r.StartsWith("escada") ? personagem.PesoDoClipe(r) : 0f;
            var emp = GetComponent<EmpinarComoJogador>();
            if (emp != null && emp.PoseAtiva) w *= 1f - Mathf.Clamp01(emp.PosePesoPernas);
            return Mathf.Clamp01(w);
        }

        void LigarTrava(bool sim)
        {
            if (!buscouPesTrava) { buscouPesTrava = true; pesTrava = GetComponent<Avatares.PesNoChaoNpc>(); }
            if (pesTrava == null) { buscouPesTrava = false; return; }
            pesTrava.travaTransicao = sim;
        }

        public void Parar()
        {
            indo = false;
            if (agente.isOnNavMesh) { agente.isStopped = true; agente.ResetPath(); }
        }

        public void OlharPara(Vector3 p)
        {
            var d = p - transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 1e-4f) yaw = Tri.YawDe(d);
            transform.rotation = Tri.Rot(yaw);
        }

        // 17/10/2026: pés no chão de verdade. A malha de navegação fica alguns centímetros acima/abaixo do chão desenhado
        // (no quintal do Digo: navegação −0,02, grama −0,08 → ele "flutuava" 6–10 cm); o corpo desce/sobe até o chão visível.
        float chaoT;
        void AjustarAoChao(float dt)
        {
            chaoT -= dt;
            if (chaoT > 0f) return;
            chaoT = 0.25f;
            // altura da malha de navegação = posição do corpo menos o ajuste atual
            var p = transform.position; float navY = p.y - agente.baseOffset;
            if (Physics.Raycast(new Vector3(p.x, navY + 0.6f, p.z), Vector3.down, out var h, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                agente.baseOffset = Mathf.Clamp(h.point.y - navY, -0.25f, 0.25f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            MedirVelocidadeReal(dt);   // 01/12/2026 (bug 7): o deslocamento de verdade, antes de qualquer saída
            if (agente == null || !agente.isOnNavMesh)
            {
                // 20/10/2026: sem malha de navegação (o Digo posto direto na posição, ou nunca configurado ao "Continuar"), ninguém
                // mais devolvia a espera: ele ficava no último clipe (o "falar" em laço da pergunta do fim do Prólogo, ou um clipe de uma vez
                // parado no último quadro). Parado e sem roteiro no controle, volta para a espera como na malha.
                if (personagem == null) personagem = GetComponent<Personagem>();
                if (personagem != null && personagem.isActiveAndEnabled && !indo && !travaAnim && !personagem.Ocupado && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
                PernasAndando = false;
                Diagnostico(0f);
                return;
            }
            // 01/12/2026 (bug 7): parado com o roteiro no controle = estacionado (o desvio dos outros agentes não empurra mais o corpo)
            // 07/12/2026 (sessão 0f182f76, medido no Play: crianças da pipa PARADAS — indo=False — com o agente a 0,4–0,5 m/s levando o corpo na
            // pose da pipa, sem passo: o desvio das outras crianças empurrava quem não tinha travaAnim): criança da pipa parada também estaciona.
            if (!buscouEmp) { buscouEmp = true; souEmp = GetComponent<EmpinarComoJogador>() != null; }
            bool parado = !indo && (travaAnim || souEmp);
            Estacionar(parado);
            if (!parado) AjustarAoChao(dt);   // estacionado o agente não mexe no corpo (a altura fica a de quando parou)
            var v = agente.velocity;
            float vAgente = new Vector2(v.x, v.z).magnitude;
            // 01/12/2026 (bug 7): o que o corpo de fato anda também decide andar/correr (empurrado, o agente diz ~0 e o corpo escorrega)
            // 07/12/2026 (npcs_passos, medido no Play: Empinador_Léo 0,00 m/s com 2,4 passos/s; Davi 0,22 m/s com 2,4 passos/s; Sofia 0,26 m/s com
            // 1,0 passo/s e arrasto de 24 cm): o ritmo era max(vAgente, vReal) — o agente diz 0,8 m/s (PASSEIO_VEL) parado/travado ou mais devagar
            // e as pernas andavam a 0,8 com o corpo a 0,0–0,26 (marcha no lugar, pé de apoio escorregando para trás). Agora só o deslocamento REAL
            // do corpo (vReal: o mesmo que o agente produz quando anda livre, e o que um empurrão produz): passada × passos/s = velocidade do corpo;
            // abaixo de VEL_ANDA, pés parados (espera do roteiro). O giro pela direção do agente também só com o corpo andando de verdade.
            float speedNow = vReal;
            if (!parado && vAgente > 0.2f && vReal > VEL_ANDA)
            {
                float yawAntes = yaw;
                yaw = Tri.DampAngle(yaw, Tri.YawDe(new Vector3(v.x, 0, v.z)), 10f, dt);
                GirarNoPe(yawAntes, yaw);   // 07/12/2026 (npcs3): o pé de apoio fica no chão enquanto o corpo vira
                transform.rotation = Tri.Rot(yaw);
            }
            else yaw = Tri.YawDe(transform); // parado: quem gira é o roteiro (empinando, olhando)
            if (indo && !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.05f)
            {
                indo = false;
                // chegou: para de verdade (sem a frenagem residual do agente trocar a animação)
                agente.isStopped = true;
                agente.velocity = Vector3.zero;
                agente.ResetPath();
                vReal = 0f; vQuadroAnt = 0f; PernasAndando = false; andandoPeloCorpo = false;   // 01/12: o corpo parou junto (a suavização não estende a caminhada)
                partida = false; tParou = Time.time; LigarTrava(true);   // npcs6: pés presos durante a mistura para a pose parada
                var cb = aoChegar;
                aoChegar = null;
                cb?.Invoke();
                return; // o roteiro pode ter pedido outra animação (acenar)
            }
            if (personagem == null) return;
            // 07/12/2026 (npcs6): partida (raiz acelera com o peso das pernas no andar), freada final e trava dos pés na transição
            bool naPartida = false;
            if (indo && partida)
            {
                tPartida += dt; float w = PesoPernasAndando();
                if (w >= 0.98f || tPartida >= PARTIDA_MAX_S) { partida = false; agente.speed = vAlvo; }
                else { agente.speed = Mathf.Max(0.01f, vAlvo * Mathf.Max(PARTIDA_W_MIN, w * w)); naPartida = true; }
            }
            else if (indo && vAlvo > 0f && !agente.pathPending)
            {
                float resto = agente.remainingDistance - agente.stoppingDistance;
                agente.speed = resto < FREIO_M ? vAlvo * Mathf.Max(FREIO_V_MIN, Mathf.Sqrt(Mathf.Max(0f, resto) / FREIO_M)) : vAlvo;
            }
            LigarTrava(naPartida || (!indo && Time.time - tParou < PARADA_TRAVA_S));
            if (naPartida && !personagem.Ocupado) { TocarLocomocao(speedNow, v.y); PernasAndando = true; Diagnostico(vAgente); return; }
            Diagnostico(vAgente);
            // sem caminho em andamento e com o roteiro no controle (acenando, falando, empinando): não mexe — 01/12/2026: a menos que o corpo
            // esteja saindo do lugar numa animação de ficar em pé (aí as pernas andam; ParadoComRoteiro)
            if (parado) { ParadoComRoteiro(v.y); return; }
            andandoPeloCorpo = false;
            // 07/12/2026 (npcs_passos): com o ritmo pelo deslocamento real, um quadro sem deslocamento (o filtro de 2 quadros) não troca o clipe:
            // já andando, só para depois de QUADROS_PARA quadros seguidos abaixo de VEL_ANDA (como o ParadoComRoteiro e a guarda do Personagem)
            if (speedNow > VEL_ANDA) { quadrosParado = 0; tAbaixo = 0f; }
            else if (PernasAndando && AindaAnda(speedNow, dt) && !personagem.Ocupado) { TocarLocomocao(speedNow, v.y); return; }
            // a caminho mas sem sair do lugar (caminho sendo calculado, bloqueado): espera parado, não corre no ar
            // 07/12/2026 (npcs4): a caminho e saindo do lugar devagar (VEL_PE…VEL_ANDA: freada, desvio, empurra-empurra da molecada) as pernas
            // ANDAM no ritmo do deslocamento (ritmo ≥ RITMO_MIN); antes tocava o parado e o corpo levava os pés parados (Lara 0,10 m/s: 20 cm).
            if (indo && speedNow <= VEL_PE)
            {
                PernasAndando = false;
                if (!personagem.Ocupado && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
                return;
            }
            if (speedNow > VEL_ANDA || (indo && speedNow > VEL_PE)) { TocarLocomocao(speedNow, v.y); PernasAndando = true; }
            else
            {
                PernasAndando = false;
                if (!personagem.Ocupado && !indo && !travaAnim && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
            }
        }
    }
}
