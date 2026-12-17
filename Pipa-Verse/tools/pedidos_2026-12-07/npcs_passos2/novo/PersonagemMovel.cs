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

        /// <summary>
        /// 01/12/2026 (bug 7): estaciona/solta o agente. Estacionado (parado com o roteiro no controle) o agente fica no mundo — quem anda
        /// desvia dele — mas não move o corpo (updatePosition desligado): o empurrão do desvio só desloca o agente, que volta para o corpo a
        /// cada quadro. Um roteiro que mexe no corpo leva o agente junto; um roteiro que dá Warp no agente leva o corpo junto.
        /// </summary>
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
            if (agente != null && agente.enabled && !agente.updatePosition && agente.isOnNavMesh) Estacionar(!indo && travaAnim);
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
            if (andandoPeloCorpo && vReal <= VEL_ANDA && ++quadrosParado < QUADROS_PARA && !personagem.Ocupado) { TocarLocomocao(vReal, vy); return; }
            if (vReal > VEL_ANDA && emPe && !personagem.Ocupado)
            {
                quadrosParado = 0;
                TocarLocomocao(vReal, vy);
                andandoPeloCorpo = true; PernasAndando = true;
                return;
            }
            quadrosParado = 0;
            PernasAndando = false;
            if (andandoPeloCorpo)
            {
                andandoPeloCorpo = false;
                if (!personagem.Ocupado) personagem.Tocar(animParado, 0.3f);
            }
            // 07/12/2026 (npcs_passos2, Empinador_Enzo parado com 3,4 passos/s): estacionado, corpo parado e um clipe de passos ainda tocando
            // (sobrou de um Ir, de um roteiro, da guarda) = marcha no lugar → a espera do roteiro
            else if (vReal <= VEL_ANDA && !personagem.Ocupado && PassosNoClipe()) personagem.Tocar(animParado, 0.3f);
        }

        /// <summary>07/12/2026 (npcs_passos2): o clipe que toca agora dá passos (andar*, correr*, escada*).</summary>
        bool PassosNoClipe()
        {
            var r = personagem.npcGenies ? personagem.ClipeReal : personagem.Animacao;
            return r != null && (r.StartsWith("andar", System.StringComparison.Ordinal) || r.StartsWith("correr", System.StringComparison.Ordinal) || r.StartsWith("escada", System.StringComparison.Ordinal));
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

        public void Ir(Vector3 destino, float velocidade, System.Action aoChegar = null)
        {
            fechando = false;   // 07/12/2026 (npcs_passos2): caminho novo no meio do passo final: segue andando
            this.aoChegar = aoChegar;
            Estacionar(false);   // 01/12/2026: estacionado, o agente volta a levar o corpo antes do caminho novo
            if (LIMITAR_VEL_AO_CLIPE && velocidade > 3.2f && personagem != null) { float nat = personagem.VelocidadeNatural(animCorrer) ?? 0f; if (nat > 0.05f) velocidade = Mathf.Min(velocidade, Mathf.Max(3.3f, FOLGA_VEL_CLIPE * RITMO_CORRER_MAX * nat)); }   // 26/11 ANDAR_NPCS
            agente.speed = velocidade;
            agente.isStopped = false;
            if (NavMesh.SamplePosition(destino, out var hit, 4f, NavMesh.AllAreas)) destino = hit.position;
            agente.SetDestination(destino);
            indo = true;
        }

        public void Parar()
        {
            fechando = false;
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
            if (fechando) { FecharPasso(dt); return; }   // 07/12/2026 (npcs_passos2)
            // 01/12/2026 (bug 7): parado com o roteiro no controle = estacionado (o desvio dos outros agentes não empurra mais o corpo)
            bool parado = !indo && travaAnim;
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
            // 07/12/2026 (npcs_passos2): saindo de parado as pernas entram no 1º quadro em que o agente leva o corpo (deslocamento cru do quadro;
            // o menor-de-2-quadros atrasava 2 quadros com o corpo andando sem passo). Conta: troca.py, ATRASO_Q = 1.
            if (indo && !PernasAndando && vQuadroAnt < 12f) speedNow = Mathf.Max(speedNow, vQuadroAnt);
            if (!parado && vAgente > 0.2f && vReal > VEL_ANDA)
            {
                yaw = Tri.DampAngle(yaw, Tri.YawDe(new Vector3(v.x, 0, v.z)), 10f, dt);
                transform.rotation = Tri.Rot(yaw);
            }
            else yaw = Tri.YawDe(transform); // parado: quem gira é o roteiro (empinando, olhando)
            if (indo && !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.05f)
            {
                if (PrecisaFecharPasso()) { ComecarFecharPasso(true); return; }   // 07/12/2026 (npcs_passos2): para só com o pé no apoio
                indo = false;
                // chegou: para de verdade (sem a frenagem residual do agente trocar a animação)
                agente.isStopped = true;
                agente.velocity = Vector3.zero;
                agente.ResetPath();
                vReal = 0f; vQuadroAnt = 0f; PernasAndando = false; andandoPeloCorpo = false;   // 01/12: o corpo parou junto (a suavização não estende a caminhada)
                var cb = aoChegar;
                aoChegar = null;
                cb?.Invoke();
                // 07/12/2026 (npcs_passos2): chegou e o roteiro não pediu outro clipe — o andar sai NESTE quadro (antes, estacionado, ninguém
                // trocava: o ParadoComRoteiro só olhava clipes de ficar em pé e o andar seguia no último ritmo com o corpo parado)
                if (!indo && personagem != null && !personagem.Ocupado && PassosNoClipe()) personagem.Tocar(animParado, 0.3f);
                return; // o roteiro pode ter pedido outra animação (acenar)
            }
            if (personagem == null) return;
            Diagnostico(vAgente);
            // sem caminho em andamento e com o roteiro no controle (acenando, falando, empinando): não mexe — 01/12/2026: a menos que o corpo
            // esteja saindo do lugar numa animação de ficar em pé (aí as pernas andam; ParadoComRoteiro)
            if (parado) { ParadoComRoteiro(v.y); return; }
            andandoPeloCorpo = false;
            // 07/12/2026 (npcs_passos): com o ritmo pelo deslocamento real, um quadro sem deslocamento (o filtro de 2 quadros) não troca o clipe:
            // já andando, só para depois de QUADROS_PARA quadros seguidos abaixo de VEL_ANDA (como o ParadoComRoteiro e a guarda do Personagem)
            if (speedNow > VEL_ANDA) quadrosParado = 0;
            else if (PernasAndando && ++quadrosParado < QUADROS_PARA && !personagem.Ocupado) { TocarLocomocao(speedNow, v.y); return; }
            // a caminho mas sem sair do lugar (caminho sendo calculado, bloqueado): espera parado, não corre no ar
            if (indo && speedNow <= VEL_ANDA)
            {
                if (PrecisaFecharPasso()) { ComecarFecharPasso(false); return; }   // 07/12/2026 (npcs_passos2)
                PernasAndando = false;
                if (!personagem.Ocupado && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
                return;
            }
            if (speedNow > VEL_ANDA) { TocarLocomocao(speedNow, v.y); PernasAndando = true; vUltPasso = speedNow; }
            else
            {
                PernasAndando = false;
                if (!personagem.Ocupado && !indo && !travaAnim && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
            }
        }

        // ---------------------------------------------------------------- 07/12/2026 (npcs_passos2): PASSO FINAL — parar só com o pé no apoio
        // Conta (tools/pedidos_2026-12-07/npcs_passos2/conta/troca.py e janelas.py): ao parar, o andar_natural sai congelado (Personagem.Tocar) e
        // a mistura leva os pés da pose do andar à do idle_peso. Parando numa fase qualquer o pé plantado anda até 34 cm (escala 0,79) / 43 cm
        // (1,0); nas frações Personagem.PARAR_A0…A1 e PARAR_B0…B1 do ciclo, ≤ 4,1 cm nas escalas 0,70–1,0. Então, quando o NPC tem de parar
        // (chegou, ou o corpo travou) fora dessas fases, o corpo termina o passo: segue reto a vFecha (≥ VEL_FECHA_MIN; o ritmo por fase acompanha
        // o pé de apoio) até a fase de parar — no máximo meio passo — e só então para. O aoChegar é chamado depois do passo final.
        bool fechando, fechandoChegada; float tFecha, vFecha, vUltPasso; Vector3 dirFecha;
        /// <summary>Velocidade mínima (m/s) do passo final e o tempo máximo dele (s).</summary>
        public static float VEL_FECHA_MIN = 0.3f, FECHA_MAX_S = 3f;
        /// <summary>Diagnóstico: passos finais dados e os interrompidos (corpo não andou: borda da malha).</summary>
        public static int PassosFinais, PassosFinaisInterrompidos;

        bool PrecisaFecharPasso() => personagem != null && PernasAndando && !personagem.Ocupado && personagem.AndandoNatural && !personagem.FaseDeParar
                                     && agente != null && agente.isOnNavMesh && agente.updatePosition;

        void ComecarFecharPasso(bool chegada)
        {
            fechando = true; fechandoChegada = chegada; tFecha = 0f; PassosFinais++;
            vFecha = Mathf.Max(vUltPasso, VEL_FECHA_MIN);
            dirFecha = transform.forward; dirFecha.y = 0f; dirFecha = dirFecha.sqrMagnitude > 1e-6f ? dirFecha.normalized : Vector3.forward;
            agente.isStopped = true; agente.velocity = Vector3.zero; agente.ResetPath();
        }

        void FecharPasso(float dt)
        {
            tFecha += dt;
            agente.Move(dirFecha * (vFecha * dt));   // move o corpo junto (updatePosition) e respeita a borda da malha
            // o corpo não anda (borda da malha): parar já — passo no lugar seria a marcha que esta regra existe para evitar
            bool travou = tFecha > 0.1f && vReal < VEL_ANDA * 0.5f;
            if (travou || personagem == null || personagem.Ocupado || !personagem.AndandoNatural || personagem.FaseDeParar || tFecha > FECHA_MAX_S)
            {
                if (travou) PassosFinaisInterrompidos++;
                fechando = false; PernasAndando = false; vReal = 0f; vQuadroAnt = 0f;
                if (personagem != null && !personagem.Ocupado && PassosNoClipe()) personagem.Tocar(animParado, 0.3f);
                if (fechandoChegada)
                {
                    indo = false;
                    var cb = aoChegar; aoChegar = null;
                    cb?.Invoke();
                }
                return;
            }
            TocarLocomocao(vFecha, 0f);
            PernasAndando = true;
        }
    }
}
