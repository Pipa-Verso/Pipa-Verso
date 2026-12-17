using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Morador de ambiente (AmbientNpcs.ts): pedestre que anda pela rota
    /// (para quando o jogador está na frente, contorna obstáculos) ou parado
    /// numa atividade (varrer, beber, telefone, sentado com ciclo de levantar).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class Morador : MonoBehaviour, IPoseVisual
    {
        const float ANIMATE_DIST = 45f;
        const float SHADOW_DIST = 45f; // sombra some longe o bastante para não "piscar" perto da câmera
        /// <summary>11/11/2026 (item 4): a cadeira é medida no Genies até esta distância da câmera (na tela a pose é copiada até
        /// LodPersonagens.Medio = 90 m). Era ANIMATE_DIST (45 m): ao chegar perto, o morador ficava ~3 s com as pernas dentro da
        /// cadeira até a medida, e a desmontagem por distância (06/11) refaz a medida a cada volta.</summary>
        const float MEDIR_CADEIRA_DIST = 85f;
        const float RAIO = 0.36f;
        const float MEIA_ALTURA = 0.55f;
        const float GRAVIDADE = 22f;

        public MoradorInfo info;
        public Personagem model;
        public readonly List<Objetos.ObjetoPreso> props = new List<Objetos.ObjetoPreso>();
        /// <summary>Outro componente (VarredorPraca) move e anima este morador.</summary>
        [System.NonSerialized] public bool rotaPropria;

        CharacterController cc;
        float centerToFeet;
        int leg = 1, legDir = 1, tries;
        float pause, yielding, stuck, avoid, avoidSign = 1f, vy, speedNow, yaw, farAccum;
        bool grounded = true;
        string seatPhase;
        float seatT, seatNext;
        float sentadoHa;   // s na pose sentada, já na fase "sentado"
        // 25/11/2026 (P04 SENTAR, fonte única): a cadeira é fixada UMA vez (CadeiraConferida.Fixar) e o corpo sentado recebe UM
        // deslocamento do quadril (mundo: XZ + altura), medido na malha contra o tampo e congelado até o avatar ser remontado
        float pesoSentado;                 // 0 em pé … 1 sentado (segue o clipe sentar/levantar)
        Vector3 sentarAlvo, sentarAplicado; bool sentarResolvido, cadeiraFixada; int sentarPassos; float sentarProx, sentarAviso;
        readonly float[] maoFunda = new float[2], maoAlvo = new float[2];
        /// <summary>P04 SENTAR: s sentado antes da medida na malha (mistura do clipe terminada), s entre as conferências, passos no máximo.</summary>
        public static float SENTAR_ESPERA = 1.0f, SENTAR_INTERVALO = 0.3f; public static int SENTAR_PASSOS_MAX = 6;
        /// <summary>P04 SENTAR: m que a mão pode subir pelo braço para sair do tampo; m/s com que o deslocamento medido entra.</summary>
        public static float SENTAR_MAO_MAX = 0.10f, SENTAR_VEL = 0.5f;
        /// <summary>P04 SENTAR (transição): ângulo da coxa com a vertical (°) em que o deslocamento para o assento começa a entrar e em que entra inteiro;
        /// abaixo de SENTAR_COXA_SOLTA o corpo não é tratado como sentado (pés no chão, sem a altura pela malha).</summary>
        public static float SENTAR_COXA_ENTRA = 35f, SENTAR_COXA_INTEIRO = 70f, SENTAR_COXA_SOLTA = 60f;
        /// <summary>P04 SENTAR (para a prova): congelado, deslocamento aplicado (m) e a última pelve → tampo medida (mm).</summary>
        public bool SentarResolvido => sentarResolvido;
        public Vector3 SentarAplicado => sentarAplicado;
        public float SentarPelveMm { get; private set; } = float.NaN;
        Avatares.PesNoChaoNpc pes;
        Vector3 basePos;

        public float Yaw => yaw;
        bool Varrendo => info != null && info.props.Contains("vassoura");
        public bool Parado => info != null && info.kind == "parado" && !Varrendo;
        /// <summary>Morador do banco (senta e levanta de tempos em tempos): não reage a golpe.</summary>
        public bool NoBanco => (info != null && info.espera == "sentado") || (seatPhase != null && seatPhase != "de_pe");

        public void Configurar(System.Func<float> rand)
        {
            info = GetComponent<MoradorInfo>();
            model = GetComponent<Personagem>();
            gameObject.layer = Tri.CamadaMoradores;
            float s = transform.localScale.x * (0.93f + rand() * 0.12f);
            transform.localScale = Vector3.one * s;
            float r = RAIO * s;
            float hh = MEIA_ALTURA * s;
            centerToFeet = hh + r;
            yaw = Tri.YawDe(transform);
            basePos = transform.position;
            if (Varrendo)
            {
                if (string.IsNullOrEmpty(info.andar)) info.andar = model.Tem("andar") ? "andar" : info.espera;
                info.velocidade = 0.7f;
                if (info.rota.Count < 2)
                {
                    info.rota.Clear();
                    info.rota.Add(basePos);
                    info.rota.Add(basePos + transform.forward * 4f);
                }
            }

            if (Parado)
            {
                var col = gameObject.AddComponent<CapsuleCollider>();
                col.radius = r / s;
                col.height = 2f * centerToFeet / s;
                col.center = new Vector3(0, centerToFeet / s, 0);
                model.Tocar(info.espera, 0f);
                model.DefinirTempo(rand() * 6f);
            }
            else
            {
                cc = gameObject.AddComponent<CharacterController>();
                cc.radius = r / s;
                cc.height = 2f * centerToFeet / s;
                cc.center = new Vector3(0, centerToFeet / s, 0);
                cc.stepOffset = 0.35f / s;
                cc.slopeLimit = 50f;
                cc.skinWidth = 0.02f;
                cc.minMoveDistance = 0f;
                pause = Varrendo ? 0f : rand() * 2f;
            }
        }

        int passoCada = 1, passoConta; float passoSomado;

        /// <summary>Movimento com física (passo fixo).</summary>
        public void PassoFixo(float dt, Vector3 player)
        {
            if (Parado || cc == null || rotaPropria) return;
            // 12/10 (desempenho, como nos jogos grandes): longe da câmera o passo de física roda menos vezes com o tempo somado
            // (até 40 m: 60/s; até 120 m: 30/s; além: 15/s). O CharacterController.Move de 93 moradores a 60/s era o maior gasto do Jogo.Update.
            passoSomado += dt;
            if (++passoConta < passoCada) return;
            passoConta = 0; dt = passoSomado; passoSomado = 0f;
            var pos = transform.position;
            speedNow = 0f;
            vy = grounded ? 0f : vy - GRAVIDADE * dt;

            float moveX = 0f, moveZ = 0f;
            var rota = info.rota;
            if (pause > 0f)
            {
                pause -= dt;
            }
            else if (rota.Count > 1)
            {
                var wp = rota[leg];
                var dir = new Vector3(wp.x - pos.x, 0f, wp.z - pos.z);
                float dist = dir.magnitude;
                if (dist < 0.4f)
                {
                    AvancarTrecho(rota.Count);
                    // ida e volta (2 pontos): para às vezes no fim; volta no quarteirão (muitos pontos): parada rara, olhando em volta
                    float chance = rota.Count > 2 ? 0.05f : 0.5f;
                    pause = Varrendo ? 0.05f : Random.value < chance ? 1.5f + Random.value * 3f : 0f;
                }
                else
                {
                    dir /= dist;
                    var toPlayer = new Vector3(player.x - pos.x, 0f, player.z - pos.z);
                    float pd = toPlayer.magnitude;
                    bool inFront = pd < 1.8f && Vector3.Dot(toPlayer, dir) > pd * 0.5f;
                    yielding = inFront && Mathf.Abs(player.y - pos.y) < 1.5f ? 0.4f : Mathf.Max(0f, yielding - dt);
                    if (yielding <= 0f)
                    {
                        if (avoid > 0f)
                        {
                            avoid -= dt;
                            // gira a direção 1,1 rad para o lado (mesmo sentido visual do Three: X espelhado)
                            float a = -avoidSign * 1.1f;
                            float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                            dir = new Vector3(dir.x * cs - dir.z * sn, 0f, dir.x * sn + dir.z * cs);
                        }
                        float step = Mathf.Min(dist, info.velocidade * dt);
                        moveX = dir.x * step;
                        moveZ = dir.z * step;
                    }
                }
            }

            var desired = new Vector3(moveX, vy * dt, moveZ);
            if (grounded && vy <= 0f) desired.y = -0.4f;
            cc.Move(desired);
            var moved = transform.position - pos;
            grounded = cc.isGrounded;

            float wanted = new Vector2(moveX, moveZ).magnitude;
            float got = new Vector2(moved.x, moved.z).magnitude;
            speedNow = got / dt;
            // subida suavizada (degraus: o controlador sobe aos trancos)
            subidaNow = Mathf.Lerp(subidaNow, moved.y / dt, 1f - Mathf.Exp(-8f * dt));
            if (got > 1e-4f)
            {
                yaw = Tri.DampAngle(yaw, Tri.YawDe(new Vector3(moved.x, 0f, moved.z)), 8f, dt);
            }
            if (wanted > 1e-4f && got < wanted * 0.3f)
            {
                stuck += dt;
                if (stuck > 0.5f)
                {
                    stuck = 0f;
                    tries++;
                    avoidSign = tries % 2 == 1 ? 1f : -1f;
                    avoid = 0.9f;
                    if (tries > 3)
                    {
                        tries = 0;
                        avoid = 0f;
                        legDir = -legDir;
                        AvancarTrecho(rota.Count);
                    }
                }
            }
            else if (wanted > 1e-4f)
            {
                stuck = Mathf.Max(0f, stuck - dt);
                if (avoid <= 0f) tries = 0;
            }
        }

        void AvancarTrecho(int n)
        {
            if (n <= 2) { leg = leg == 0 ? 1 : 0; return; }
            leg = (leg + legDir + n) % n;
        }

        /// <summary>Posição base e guinada (Three) de quem fica parado.</summary>
        public Vector3 BasePos => basePos;
        public float Guinada => yaw;

        /// <summary>Leva o morador para outro lugar (o vendedor que vai para trás do balcão).</summary>
        public void Reposicionar(Vector3 pos, float guinada)
        {
            var c = GetComponent<CharacterController>();
            bool on = c != null && c.enabled;
            if (c != null) c.enabled = false;
            basePos = pos;
            yaw = guinada;
            transform.position = pos;
            SincronizarVisual();
            if (c != null) c.enabled = on;
        }

        /// <summary>Copia a física para o visual (giro e objetos de chão).</summary>
        public void SincronizarVisual()
        {
            if (Parado)
            {
                transform.position = basePos;   // 25/11/2026 (P04 SENTAR): a raiz não anda no sentar/levantar; quem vai ao assento é o quadril (ElevarNaCadeira)
            }
            transform.rotation = Tri.Rot(yaw);
            foreach (var p in props) Objetos.SeguirPes(p, this);
        }

        /// <summary>P04 SENTAR: o morador da cadeira toca os clipes de cadeira do jogador (cadeira_sentar/_sentado/_levantar), se o corpo os tiver.</summary>
        public static bool USAR_CLIPES_CADEIRA = true;
        /// <summary>P04 SENTAR: distância (em humanScale) entre onde o idle fica e onde o clipe cadeira_sentar começa em pé (RootT.z 0,772 − (−0,039), lido dos .anim).</summary>
        public static float CADEIRA_CLIPE_FRENTE = 0.811f;
        Vector3 clipeFrenteUlt; bool cadeiraComClipes;
        /// <summary>P04 SENTAR: fração do clipe cadeira_sentar a partir da qual o corpo desce para o tampo, e do cadeira_levantar até a qual ele sobe.</summary>
        // medidos no clipe (sentar/medir_offline.py): cadeira_sentar tem o corpo sobre o assento a partir de 78 %; cadeira_levantar sai de cima aos 24 %
        public static float CADEIRA_DESCE_DE = 0.78f, CADEIRA_SOBE_ATE = 0.24f;


        void AtualizarCadeira(float dt)
        {
            var m = model;
            bool cc = USAR_CLIPES_CADEIRA && m.Duracao("cadeira_sentar") > 0.1f && m.Duracao("cadeira_levantar") > 0.1f && m.Tem("cadeira_sentado");
            cadeiraComClipes = cc;
            if (seatPhase == null) { seatPhase = "sentado"; seatT = 0f; seatNext = 14f + Random.value * 10f; }
            seatT += dt;
            if (seatPhase == "sentado")
            {
                pesoSentado = 1f;
                // no meio do tempo sentado, conversa um pouco (se tiver a animação)
                bool conversa = m.Tem("sentado_conversando") && seatT > seatNext * 0.3f && seatT < seatNext * 0.75f;
                m.Tocar(cc ? "cadeira_sentado" : conversa ? "sentado_conversando" : "sentado", 0.5f);
                if (seatT > seatNext) { seatPhase = "levantar"; seatT = 0f; }
            }
            else if (seatPhase == "levantar")
            {
                // 25/11/2026 (P04 SENTAR): a raiz fica onde os pés estão; o quadril volta do assento para cima dos pés junto com o clipe
                string cl = cc ? "cadeira_levantar" : "levantar"; float d = m.Duracao(cl);
                m.Tocar(cl, 0.2f);
                pesoSentado = cc ? 1f - Tri.SmoothStep(m.Progresso, 0f, CADEIRA_SOBE_ATE) : 1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));
                if (seatT >= d) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; }
            }
            else if (seatPhase == "de_pe")
            {
                pesoSentado = 0f;
                m.Tocar("idle_peso", 0.3f);
                if (seatT > seatNext) { seatPhase = "sentar"; seatT = 0f; }
            }
            else
            {
                string cl = cc ? "cadeira_sentar" : "sentar"; float d = m.Duracao(cl);
                m.Tocar(cl, 0.2f);
                pesoSentado = cc ? Tri.SmoothStep(m.Progresso, CADEIRA_DESCE_DE, 1f) : Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));
                if (seatT >= d) { seatPhase = "sentado"; seatT = 0f; seatNext = 18f + Random.value * 12f; }
            }
            SincronizarVisual();
        }

        // variação da espera: de tempos em tempos a pessoa parada faz outra coisa e volta
        float subidaNow;
        float varT, varProx = -1f;
        bool naVariacao;

        /// <summary>Animação alternativa para a espera deste morador (null se não houver).</summary>
        string Alternativa()
        {
            switch (info.espera)
            {
                case "espera_forte":
                case "espera_elegante": return "conversar";
                case "sentado": return "sentado_conversando";
                case "espera_adolescente": return Parado ? "dancar" : "espera_b"; // agachar descola a mochila das costas
                case "espera":
                case "espera_idoso":
                case "olhar": return "espera_b";
            }
            return null;
        }

        /// <summary>Animação de espera deste momento (a normal ou a alternativa).</summary>
        string EsperaAtual()
        {
            var alt = Alternativa();
            return naVariacao && alt != null && model.Tem(alt) ? alt : info.espera;
        }

        /// <param name="tocar">parado de vez: troca a animação aqui; andando: quem toca é Atualizar</param>
        void VariarEspera(float dt, bool tocar)
        {
            var alt = Alternativa();
            if (alt == null || !model.Tem(alt)) return;
            if (varProx < 0f) varProx = 8f + Random.value * 10f;
            varT += dt;
            if (varT < varProx) return;
            varT = 0f;
            naVariacao = !naVariacao;
            // na variação fica menos tempo; na espera normal, mais
            varProx = naVariacao ? 5f + Random.value * 5f : 10f + Random.value * 12f;
            if (tocar) model.Tocar(naVariacao ? alt : info.espera, 0.6f);
        }

        /// <summary>Animação (a cada quadro).</summary>
        public void Atualizar(float dt, Vector3 camera, Vector3 player)
        {
            var m = model;
            float camDist = Vector3.Distance(transform.position, camera);
            passoCada = camDist < 40f ? 1 : camDist < 120f ? 2 : 4;
            bool far = camDist > ANIMATE_DIST;
            m.Sombra(camDist < SHADOW_DIST);
            if (rotaPropria) return;
            bool near = Vector3.Distance(transform.position, player) < 4f;
            var look = new Vector3(player.x, player.y + 1.6f, player.z);

            if (Parado)
            {
                m.alvoOlhar = near ? look : (Vector3?)null;
                if (info.espera == "sentado" && m.Tem("levantar") && m.Tem("sentar")) AtualizarCadeira(dt);
                else VariarEspera(dt, true);
                ElevarNaCadeira(dt, camDist > MEDIR_CADEIRA_DIST);
            }
            else if (speedNow > 0.15f)
            {
                string a = subidaNow > speedNow * 0.3f && m.Tem("escada") ? "escada" : info.andar;
                float natural = m.VelocidadeNatural(a) ?? 1.5f;
                m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 1.8f));   // 25/11 (ordem do dono): era 0,6
                m.alvoOlhar = null;
            }
            else
            {
                VariarEspera(dt, false);
                m.Tocar(yielding > 0f ? "espera" : EsperaAtual(), 0.4f);
                m.alvoOlhar = yielding > 0f || near ? look : (Vector3?)null;
            }
        }

        /// <summary>
        /// 25/11/2026 (P04 SENTAR, fonte única). Sentado na cadeira, quem decide onde o corpo fica é só isto:
        ///  1) a cadeira é fixada uma vez (tamanho real, embaixo do corpo já sentado) — CadeiraConferida.FixarNoCorpo;
        ///  2) na fase "sentado", com a pose sentada há SENTAR_ESPERA s, o deslocamento do quadril é medido na malha (osso do quadril
        ///     no meio do tampo, pelve/coxas a +2 mm do tampo) e CONGELADO; mão/antebraço abaixo do tampo sobem pelo braço o que foi medido;
        ///  3) o PesNoChaoNpc só soma esse deslocamento ao quadril do clipe (alturaPelaMalha: sem ajuste dos pés, sem LimitarSentado).
        /// No sentar/levantar o deslocamento entra e sai com pesoSentado (o quadril vai ao assento e volta para cima dos pés; a raiz não anda).
        /// Antes da 1ª medida vale a estimativa pelos ossos. Avatar remontado (UsarVisual/VoltarAoMotor): mede de novo.
        /// </summary>
        void ElevarNaCadeira(float dt, bool longe)
        {
            Objetos.ObjetoPreso cadeira = null;
            foreach (var p in props) if (p.prop == "banquinho") { cadeira = p; break; }
            if (cadeira == null) return;
            if (pes == null) { pes = GetComponent<Avatares.PesNoChaoNpc>(); if (pes == null) return; }
            bool poseSentada = model.Animacao != null && model.Animacao.Contains("sentado");
            bool sentado = (seatPhase == null || seatPhase == "sentado") && poseSentada;
            if (seatPhase == null) pesoSentado = poseSentada ? 1f : 0f;
            sentadoHa = sentado ? sentadoHa + dt : 0f;
            // a cadeira vai UMA vez para baixo do corpo sentado (pose do clipe, mistura terminada); a raiz e o quadril não viajam no plano
            if (!cadeiraFixada && sentado && sentadoHa >= SENTAR_ESPERA && !longe && pes.Assentado)
                cadeiraFixada = CadeiraConferida.FixarNoCorpo(cadeira, yaw, basePos.y, pes.FrenteAplicada - clipeFrenteUlt);
            if (cadeiraFixada && sentado && !sentarResolvido && cadeira.raizVisual != null && Time.time >= sentarProx)
            {
                // o que já está nos ossos (quadro anterior) + o que falta = alvo: a medida não depende de quanto já foi aplicado
                var ja = pes.FrenteAplicada - clipeFrenteUlt + Vector3.up * pes.ElevacaoAplicada;   // sem o recuo do referencial do clipe
                bool naMalha = sentadoHa >= SENTAR_ESPERA && !longe && pes.Assentado;
                if (CadeiraConferida.Resolver(cadeira, naMalha, out var falta, maoFunda, out float pelve, out float coxa))
                {
                    if (coxa < 60f)
                    {
                        // fase e clipe dizem sentado e o corpo está de pé: não mede em cima disso (registro para achar quem põe a pose)
                        if (Time.time >= sentarAviso) { sentarAviso = Time.time + 2f; Debug.Log($"[Sentar] {name}: fase {seatPhase ?? "nula"} clipe {model.Animacao} t {model.Tempo:F2} há {sentadoHa:F1} s e a coxa está a {coxa:F0}° da vertical (de pé) | Personagem ligado {model.enabled}, Animator {(model.Animator != null ? model.Animator.name + " ligado " + model.Animator.enabled + " grafo " + model.Animator.hasBoundPlayables + " ativo " + model.Animator.gameObject.activeInHierarchy : "nulo")}, pes suspenso {pes.suspenso} elev {pes.ElevacaoAplicada:F3} | {Componentes()}"); }
                    }
                    else if (!naMalha) sentarAlvo = ja + falta;
                    else if ((sentarAplicado - sentarAlvo).sqrMagnitude < 1e-8f)   // só mede com o alvo anterior já todo aplicado
                    {
                        sentarAlvo = ja + falta; sentarPassos++; sentarProx = Time.time + SENTAR_INTERVALO; SentarPelveMm = pelve;
                        for (int k = 0; k < 2; k++) maoAlvo[k] = Mathf.Min(SENTAR_MAO_MAX, maoAlvo[k] + maoFunda[k]);
                        // congela só quando DUAS medidas seguidas concordam (a 1ª pode cair na mistura do clipe, com o quadril ainda descendo)
                        if (CadeiraConferida.NoBraco > 0) cotoveloFora = Mathf.Max(0f, cotoveloFora - 0.10f);   // antebraço no braço da cadeira: fecha o cotovelo o mínimo
                        bool pronto = sentarPassos >= 2 && falta.magnitude < 0.001f && maoFunda[0] <= 0f && maoFunda[1] <= 0f && CadeiraConferida.NoBraco == 0;
                        if (pronto || sentarPassos >= SENTAR_PASSOS_MAX) sentarResolvido = true;
                        if (sentarResolvido) ApoioDosPes();
                        Debug.Log($"[Sentar] {name}: passo {sentarPassos}{(sentarResolvido ? " CONGELADO" : "")}: pelve {pelve:F1} mm do tampo, falta {falta.x * 1000f:F0}/{falta.y * 1000f:F0}/{falta.z * 1000f:F0} mm, mãos sobem {maoAlvo[0] * 1000f:F0}/{maoAlvo[1] * 1000f:F0} mm -> quadril {sentarAlvo.x:F3}/{sentarAlvo.y:F3}/{sentarAlvo.z:F3} m");
                    }
                }
            }
            sentarAplicado = Vector3.MoveTowards(sentarAplicado, sentarAlvo, SENTAR_VEL * dt);
            // o deslocamento segue a fase E a pose real: corpo ainda de pé (avatar recém-montado, começo do sentar, fim do levantar) não vai para dentro da cadeira
            float coxaAgora = CadeiraConferida.CoxaGraus(cadeira);
            float pesoPose = float.IsNaN(coxaAgora) ? 1f : Mathf.Clamp01((coxaAgora - SENTAR_COXA_ENTRA) / Mathf.Max(1f, SENTAR_COXA_INTEIRO - SENTAR_COXA_ENTRA));
            bool poseSentadaReal = float.IsNaN(coxaAgora) || coxaAgora >= SENTAR_COXA_SOLTA;
            var a = sentarAplicado * Mathf.Min(pesoSentado, pesoPose);
            // o recuo do referencial do clipe é posto no LateUpdate, com o peso real do mixer deste quadro (aqui vai o do quadro anterior)
            pes.elevacao = a.y; pes.frente = new Vector3(a.x, 0f, a.z) + clipeFrenteUlt;
            // pés soltos e altura só pela medida enquanto sentado de vez; no sentar/levantar os pés seguem o chão
            pes.suspenso = sentado && poseSentadaReal; pes.alturaPelaMalha = sentado && poseSentadaReal; pes.coxaAlto = 0f;
            pes.maoSobe[0] = sentado ? maoAlvo[0] : 0f; pes.maoSobe[1] = sentado ? maoAlvo[1] : 0f;
        }

        /// <summary>26/11/2026 (P04 SENTAR): pés de quem senta apoiados (LEI do contato ≤ 8 mm) sem escalar a cadeira: um apoio baixo, gerado por
        /// código, com o topo APOIO_PES_FOLGA abaixo da sola medida na malha. Largura e fundo do apoio em metros.</summary>
        public static bool APOIO_PES = true;
        public static float APOIO_PES_FOLGA = 0.002f, APOIO_PES_LARGURA = 0.36f, APOIO_PES_FUNDO = 0.30f, APOIO_PES_MIN = 0.008f;
        GameObject apoioPes;

        void ApoioDosPes()
        {
            if (!APOIO_PES || float.IsNaN(CadeiraConferida.SolaY)) return;
            float h = CadeiraConferida.SolaY - APOIO_PES_FOLGA - basePos.y;
            if (h < APOIO_PES_MIN) { if (apoioPes != null) apoioPes.SetActive(false); return; }   // a sola já está no chão
            if (apoioPes == null)
            {
                apoioPes = GameObject.CreatePrimitive(PrimitiveType.Cube); apoioPes.name = "ApoioPes_" + name;
                var col = apoioPes.GetComponent<Collider>(); if (col != null) Destroy(col);
                apoioPes.transform.SetParent(transform.parent, true);
                var rd = apoioPes.GetComponent<Renderer>(); if (rd != null) rd.material.color = new Color(0.36f, 0.25f, 0.16f);
            }
            apoioPes.SetActive(true);
            var c = CadeiraConferida.SolaCentro;
            apoioPes.transform.SetPositionAndRotation(new Vector3(c.x, basePos.y + h * 0.5f, c.z), Tri.Rot(yaw));
            apoioPes.transform.localScale = new Vector3(APOIO_PES_LARGURA, h, APOIO_PES_FUNDO);
            Debug.Log($"[Sentar] {name}: apoio de pés de {h * 1000f:F0} mm (sola a {(CadeiraConferida.SolaY - basePos.y) * 1000f:F0} mm do chão)");
        }

        /// <summary>26/11/2026 (P04 SENTAR): mãos sobre as coxas — fração do caminho quadril→joelho onde a mão pousa, e altura (× humanScale) acima do osso da coxa.</summary>
        public static float MAO_NA_COXA = 0.60f, MAO_ACIMA_COXA = 0.085f;
        float cotoveloFora = 0.30f;   // m que a dica do cotovelo fica para fora do corpo; fecha se o antebraço cruza o braço da cadeira

        /// <summary>Sentado: cada mão vai, pelo ombro e pelo cotovelo (IK de dois ossos), para cima da coxa do mesmo lado; a mão guarda o giro do clipe.</summary>
        void MaosNasCoxas(Animator an)
        {
            float hs = an.humanScale; var fr = Tri.Frente(yaw); var direita = Vector3.Cross(Vector3.up, fr);
            for (int k = 0; k < 2; k++)
            {
                var a = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var b = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var c = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                var cx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var jx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                if (a == null || b == null || c == null || cx == null || jx == null) continue;
                var alvo = Vector3.Lerp(cx.position, jx.position, MAO_NA_COXA) + Vector3.up * (MAO_ACIMA_COXA * hs);
                var fora = direita * (k == 0 ? -1f : 1f);
                var giro = c.rotation;
                IK.DoisOssos(a, b, c, alvo, b.position + fora * cotoveloFora - fr * 0.25f, 1f);
                c.rotation = giro;
            }
        }

        string Componentes()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in GetComponents<MonoBehaviour>()) if (c != null && c.enabled) sb.Append(c.GetType().Name).Append(' ');
            return sb.ToString();
        }

        /// <summary>P04 SENTAR: corpo novo (avatar montado/desmontado) — o deslocamento do sentado é medido de novo; a cadeira fica.</summary>
        void EsquecerSentar()
        {
            cotoveloFora = 0.30f;
            sentarResolvido = false; sentarPassos = 0; sentarProx = 0f; maoAlvo[0] = maoAlvo[1] = 0f;
            sentadoHa = 0f;   // o corpo novo começa em pé e mistura até o clipe sentado: espera SENTAR_ESPERA de novo antes de medir
        }

        /// <summary>Lata e celular passam para a mão do avatar visível (Genies), atualizados depois da cópia de pose.</summary>
        public void UsarVisual(Transform raizVisual)
        {
            if (raizVisual == null) return;
            foreach (var p in props) if (p != null && p.prop == "banquinho") p.raizVisual = raizVisual;   // 25/11/2026 (P04 SENTAR): a cadeira não é mais medida/movida no Genies
            EsquecerSentar();
            foreach (var p in props)
            {
                if (p.mao == null) continue;
                if (!maoDoMotor.ContainsKey(p)) maoDoMotor[p] = p.mao;   // 06/11/2026 (VV): a mão de antes, para a desmontagem

                var m = Mao.Medir(raizVisual, p.prop == "lata" ? "LeftHand" : "RightHand");
                if (m != null) p.mao = m;
            }
            var ov = GetComponent<ObjetosNoVisual>();
            if (ov == null) ov = gameObject.AddComponent<ObjetosNoVisual>();
            ov.morador = this;
        }

        /// <summary>Mão do motor (modelo antigo) de cada objeto, de antes do <see cref="UsarVisual"/>.</summary>
        readonly Dictionary<Objetos.ObjetoPreso, Mao> maoDoMotor = new Dictionary<Objetos.ObjetoPreso, Mao>();

        /// <summary>
        /// 06/11/2026 (agente VV): o avatar visível foi desmontado (morador longe): lata/celular voltam para a mão do motor e a
        /// cadeira deixa de apontar para a malha que saiu (é medida de novo quando o avatar voltar, pelo <see cref="UsarVisual"/>).
        /// </summary>
        public void VoltarAoMotor()
        {
            foreach (var p in props)
            {
                if (p == null) continue;
                if (maoDoMotor.TryGetValue(p, out var m0)) p.mao = m0;
                if (p.prop == "banquinho") p.raizVisual = null;
            }
            EsquecerSentar();
        }

        /// <summary>Objetos na mão acompanham a pose já animada deste quadro.</summary>
        void LateUpdate()
        {
            // 26/11/2026 (P04 SENTAR): sentado de vez, com a pose real sentada, as mãos pousam sobre as coxas (antes do PesNoChaoNpc, que só translada o corpo)
            if (pes != null && pes.suspenso && model != null && model.Animator != null && model.Animator.isHuman) MaosNasCoxas(model.Animator);
            // 26/11/2026 (P04 SENTAR): recuo do referencial dos clipes cadeira_* pelo peso REAL deles no mixer (depois do Personagem.Update,
            // antes do PesNoChaoNpc 10050): o corpo não salta na troca idle <-> cadeira_sentar/cadeira_levantar
            if (pes != null && (cadeiraComClipes || clipeFrenteUlt != Vector3.zero) && model != null)
            {
                float hs = model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;
                var novo = -Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs * (cadeiraComClipes ? model.PesoDoClipe("cadeira_") : 0f));
                pes.frente += novo - clipeFrenteUlt; clipeFrenteUlt = novo;
            }
            foreach (var p in props) Objetos.AtualizarObjeto(p, this);
        }
    }
}
