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
        /// <summary>P04 SENTAR (para a prova): congelado, deslocamento aplicado (m) e a última pelve → tampo medida (mm).</summary>
        public bool SentarResolvido => sentarResolvido;
        public Vector3 SentarAplicado => sentarAplicado;
        public float SentarPelveMm { get; private set; } = float.NaN;
        // 26/11/2026 (P04 SENTAR v3): com os clipes de cadeira do jogador, a RAIZ é posta uma vez no assento e congelada
        /// <summary>O morador da cadeira toca os clipes de cadeira do jogador (cadeira_sentar/_sentado/_levantar), se o corpo os tiver.</summary>
        public static bool USAR_CLIPES_CADEIRA = true;
        /// <summary>Distância (× humanScale) entre a origem do referencial da cadeira e onde o clipe cadeira_levantar deixa o corpo em pé
        /// (RootT.z 0,772 no clipe menos −0,039 do idle_peso, lidos dos .anim).</summary>
        public static float CADEIRA_CLIPE_FRENTE = 0.811f;
        /// <summary>Ângulo da coxa com a vertical (°) a partir do qual o corpo conta como sentado de verdade.</summary>
        public static float SENTAR_COXA_SOLTA = 60f;
        /// <summary>Mãos sobre as coxas: fração do caminho quadril→joelho, altura (× humanScale) acima do osso da coxa e m que a dica do cotovelo fica para fora do corpo.</summary>
        public static float MAO_NA_COXA = 0.60f, MAO_ACIMA_COXA = 0.085f, COTOVELO_FORA = 0.30f;
        bool usaClipesCadeira, sentarCongelado, temRaizSentada; Vector3 raizSentada; float cotoveloFora = 0.30f;
        /// <summary>Para a prova: a raiz do sentado está congelada; onde.</summary>
        public bool SentarCongelado => sentarCongelado;
        public Vector3 RaizSentada => raizSentada;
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
                transform.position = RaizDaCadeira();   // 26/11/2026 (P04 SENTAR v3): a raiz congelada do sentado (ou o ponto de sempre)
            }
            transform.rotation = Tri.Rot(yaw);
            foreach (var p in props) Objetos.SeguirPes(p, this);
        }

        /// <summary>Onde a raiz fica: sem os clipes de cadeira ou antes da 1ª medida, o ponto de sempre; com eles, a raiz do referencial da cadeira
        /// (sentar, sentado, levantar: o passo é do clipe) e, em pé, onde o clipe cadeira_levantar deixa o corpo.</summary>
        Vector3 RaizDaCadeira()
        {
            if (!usaClipesCadeira || !temRaizSentada) return basePos;
            if (seatPhase != "de_pe") return raizSentada;
            float hs = model != null && model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;
            var p = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs);
            return new Vector3(p.x, basePos.y, p.z);
        }

        void AtualizarCadeira(float dt)
        {
            var m = model;
            bool cc = USAR_CLIPES_CADEIRA && m.Duracao("cadeira_sentar") > 0.1f && m.Duracao("cadeira_levantar") > 0.1f && m.Tem("cadeira_sentado");
            usaClipesCadeira = cc;
            if (seatPhase == null) { seatPhase = "sentado"; seatT = 0f; seatNext = 14f + Random.value * 10f; }
            seatT += dt;
            if (seatPhase == "sentado")
            {
                pesoSentado = 1f;
                // no meio do tempo sentado, conversa um pouco (se tiver a animação)
                bool conversa = m.Tem("sentado_conversando") && seatT > seatNext * 0.3f && seatT < seatNext * 0.75f;
                if (cc) m.Tocar("cadeira_sentado", 0.3f); else m.Tocar(conversa ? "sentado_conversando" : "sentado", 0.5f);
                if (seatT > seatNext) { seatPhase = "levantar"; seatT = 0f; }
            }
            else if (seatPhase == "levantar")
            {
                // 25/11/2026 (P04 SENTAR): a raiz fica onde os pés estão; o quadril volta do assento para cima dos pés junto com o clipe
                string cl = cc ? "cadeira_levantar" : "levantar"; float d = m.Duracao(cl);
                m.Tocar(cl, 0.2f);
                pesoSentado = 1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));
                if (seatT >= d) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; }
            }
            else if (seatPhase == "de_pe")
            {
                pesoSentado = 0f;
                m.Tocar("idle_peso", cc ? 0f : 0.3f);   // com os clipes de cadeira a raiz muda de referencial aqui: troca sem mistura (sem deslizar)
                if (seatT > seatNext) { seatPhase = "sentar"; seatT = 0f; }
            }
            else
            {
                string cl = cc ? "cadeira_sentar" : "sentar"; float d = m.Duracao(cl);
                m.Tocar(cl, cc ? 0f : 0.2f);   // idem: a raiz volta ao referencial da cadeira, sem mistura
                pesoSentado = Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));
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
        ///  1) a cadeira é fixada uma vez (tamanho real, borda da frente atrás de onde ele fica em pé) — CadeiraConferida.Fixar;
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
            if (!cadeiraFixada) cadeiraFixada = CadeiraConferida.Fixar(cadeira, basePos, yaw);
            if (pes == null) { pes = GetComponent<Avatares.PesNoChaoNpc>(); if (pes == null) return; }
            bool poseSentada = model.Animacao != null && model.Animacao.Contains("sentado");
            bool sentado = (seatPhase == null || seatPhase == "sentado") && poseSentada;
            if (seatPhase == null) pesoSentado = poseSentada ? 1f : 0f;
            sentadoHa = sentado ? sentadoHa + dt : 0f;
            if (usaClipesCadeira) { RaizCongelada(cadeira, sentado, longe); return; }   // v3: daqui para baixo é só o caminho antigo (clipes genéricos)
            if (cadeiraFixada && sentado && !sentarResolvido && cadeira.raizVisual != null && Time.time >= sentarProx)
            {
                // o que já está nos ossos (quadro anterior) + o que falta = alvo: a medida não depende de quanto já foi aplicado
                var ja = pes.FrenteAplicada + Vector3.up * pes.ElevacaoAplicada;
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
                        bool pronto = sentarPassos >= 2 && falta.magnitude < 0.001f && maoFunda[0] <= 0f && maoFunda[1] <= 0f;
                        if (pronto || sentarPassos >= SENTAR_PASSOS_MAX) sentarResolvido = true;
                        Debug.Log($"[Sentar] {name}: passo {sentarPassos}{(sentarResolvido ? " CONGELADO" : "")}: pelve {pelve:F1} mm do tampo, falta {falta.x * 1000f:F0}/{falta.y * 1000f:F0}/{falta.z * 1000f:F0} mm, mãos sobem {maoAlvo[0] * 1000f:F0}/{maoAlvo[1] * 1000f:F0} mm -> quadril {sentarAlvo.x:F3}/{sentarAlvo.y:F3}/{sentarAlvo.z:F3} m");
                    }
                }
            }
            sentarAplicado = Vector3.MoveTowards(sentarAplicado, sentarAlvo, SENTAR_VEL * dt);
            var a = sentarAplicado * pesoSentado;
            pes.elevacao = a.y; pes.frente = new Vector3(a.x, 0f, a.z);
            // pés soltos e altura só pela medida enquanto sentado de vez; no sentar/levantar os pés seguem o chão
            pes.suspenso = sentado; pes.alturaPelaMalha = sentado; pes.coxaAlto = 0f;
            pes.maoSobe[0] = sentado ? maoAlvo[0] : 0f; pes.maoSobe[1] = sentado ? maoAlvo[1] : 0f;
        }

        /// <summary>
        /// 26/11/2026 (P04 SENTAR v3, fonte única): com os clipes de cadeira do jogador, NADA mexe no quadril por fora do clipe e a cadeira não se
        /// move. Sentado, com a pose real sentada, a RAIZ é posta uma vez: primeiro pela estimativa dos ossos (sem assar a malha), depois — com a
        /// pose sentada há SENTAR_ESPERA s — por UMA medida na malha (quadril no meio do tampo, pelve/coxas a +2 mm), e fica CONGELADA até o
        /// avatar ser remontado.
        /// </summary>
        void RaizCongelada(Objetos.ObjetoPreso cadeira, bool sentado, bool longe)
        {
            // os ifs do "nada mexe": sem elevação, sem ida à frente, sem coxa alta, sem mão subindo pelo PesNoChaoNpc
            pes.elevacao = 0f; pes.frente = Vector3.zero; pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f;
            float coxa = CadeiraConferida.CoxaGraus(cadeira); bool real = float.IsNaN(coxa) || coxa >= SENTAR_COXA_SOLTA;
            pes.suspenso = sentado && real; pes.alturaPelaMalha = sentado && real;   // sentado: a altura é a da raiz + clipe; nas trocas os pés seguem o chão
            if (sentarCongelado || !sentado || !real || !cadeiraFixada || cadeira.raizVisual == null) return;   // congelado: não mede nem mexe mais
            bool naMalha = sentadoHa >= SENTAR_ESPERA && !longe && pes.Assentado;
            if (!naMalha && temRaizSentada) return;   // a estimativa já foi posta: espera a medida na malha
            if (!CadeiraConferida.Resolver(cadeira, naMalha, out var falta, maoFunda, out float pelve, out _)) return;
            raizSentada = transform.position + falta; temRaizSentada = true;
            if (naMalha)
            {
                sentarCongelado = true; sentarResolvido = true; SentarPelveMm = pelve;
                cotoveloFora = CadeiraConferida.NoBraco > 0 ? 0f : COTOVELO_FORA;   // antebraço no braço da cadeira: cotovelo junto do tronco, de uma vez
                Debug.Log($"[Sentar] {name}: RAIZ CONGELADA em {raizSentada.x:F3}/{raizSentada.y:F3}/{raizSentada.z:F3} (pelve estava a {pelve:F1} mm do tampo; moveu {falta.x * 1000f:F0}/{falta.y * 1000f:F0}/{falta.z * 1000f:F0} mm; no braço da cadeira {CadeiraConferida.NoBraco} vértices, cotovelo {cotoveloFora * 100f:F0} cm)");
            }
            SincronizarVisual();
        }

        /// <summary>Sentado: cada mão vai, pelo ombro e pelo cotovelo (IK de dois ossos, alvo calculado dos ossos, sem iteração), para cima da coxa do mesmo lado; a mão guarda o giro do clipe.</summary>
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
            sentarResolvido = false; sentarPassos = 0; sentarProx = 0f; maoAlvo[0] = maoAlvo[1] = 0f;
            sentarCongelado = false; cotoveloFora = COTOVELO_FORA;   // corpo novo: a raiz fica onde está (vale como estimativa) e é medida de novo na malha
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
            // 26/11/2026 (P04 SENTAR v3): sentado de verdade nos clipes de cadeira, as mãos pousam sobre as coxas (antes do PesNoChaoNpc 10050)
            if (usaClipesCadeira && pes != null && pes.suspenso && model != null && model.Animator != null && model.Animator.isHuman) MaosNasCoxas(model.Animator);
            foreach (var p in props) Objetos.AtualizarObjeto(p, this);
        }
    }
}
