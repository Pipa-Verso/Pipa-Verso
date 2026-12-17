using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Adversário controlado por código (RivalBot.ts): empina no mesmo mapa e
    /// tenta cruzar a linha com a do jogador.
    /// </summary>
    public class Rival
    {
        public readonly ControlesPipa controls = new ControlesPipa();
        public float aggression = 0.5f;
        /// <summary>Onde a pipa fica quando só está empinando: distância a favor do vento, altura, desvio lateral (m).</summary>
        public float alcance = 25f, altura = 20f, desvio = 0f;
        /// <summary>Fase do vaivém. 21/10/2026: a molecada recebe a fase da onda de vento (EspacoPipas.FaseOnda) — pipas vizinhas balançam quase juntas.</summary>
        public float fase = Random.value * 10f;
        public float assist = 11f;
        /// <summary>Quanto a pipa segura o lugar dela quando só está empinando (assistStrength). Padrão 6 (como sempre foi);
        /// 21/10/2026: só a molecada do Missao usa EspacoPipas.FIRMEZA.</summary>
        public float firmeza = 6f;
        /// <summary>Linha que sobra (m) antes de puxar, quando só está empinando. Padrão 3 (como sempre foi); 21/10/2026: a molecada
        /// do Missao usa EspacoPipas.SOBRA_LINHA (linha esticada, sem a barriga grande que encostava na linha do vizinho).</summary>
        public float sobraLinha = 3f;
        /// <summary>Vaivém pelo relógio do jogo (Time.time) em vez do relógio próprio (que zera no corte). Padrão false (como sempre
        /// foi); 21/10/2026: a molecada do Missao usa true — a onda de vento passa igual por pipas vizinhas.</summary>
        public bool relogioUnico;
        public Vector3 hand;
        public bool contact;
        /// <summary>30/10/2026: sem lugar no céu ainda (o Missao está calculando) ou sem nenhum lugar livre de prédio, árvore, poste e
        /// fio: não solta a pipa (fica olhando). Soltava num lugar sorteado e enroscava na fiação logo na subida.</summary>
        public bool esperarCeu;
        /// <summary>
        /// 03/11/2026 (Eduardo: "os NPCs precisam andar enquanto empinam"): andando em volta do posto (Missao.PassearEmpinadores).
        /// Andando, o Rival não vira o corpo para a pipa nem troca o clipe (o PersonagemMovel anda; o tronco fica na pose de empinar,
        /// EmpinarComoJogador).
        /// </summary>
        public bool andando;
        /// <summary>
        /// 03/11/2026: ponto (mão no posto) de onde sai o lugar da pipa no céu. null = a mão de agora (como sempre foi). A molecada
        /// do Missao usa a mão planejada pelo EspacoPipas: passeando em volta do posto, a pipa continua no lugar conferido (o
        /// espaçamento entre pipas não muda; só a linha encurta/alonga com o passeio).
        /// </summary>
        public Vector3? ancoraCeu;
        /// <summary>09/12/2026 (Demo.CerebroEmpinador): para onde a pipa vai, decidido pelo cérebro da criança (manobra ou relo). null = como
        /// antes (lugar fixo + vaivém). <see cref="cacaCerebro"/> = a pipa que ela caça agora (o ataque é o alvo acima); <see cref="firmezaCerebro"/>
        /// ≥ 0 troca a firmeza; <see cref="linhaCerebro"/> +1 dá linha (fugindo), 0 automático; <see cref="bicoNaVelocidade"/> = o bico segue
        /// o movimento (manobrando a pipa roda de verdade; parada fica em pé, t11).</summary>
        [System.NonSerialized] public Vector3? alvoCerebro;
        [System.NonSerialized] public Pipa cacaCerebro;
        [System.NonSerialized] public float firmezaCerebro = -1f;
        [System.NonSerialized] public int linhaCerebro;
        [System.NonSerialized] public bool bicoNaVelocidade;
        /// <summary>09/12/2026: o lugar dela no céu (sem vaivém): da âncora (ou da mão) a favor do vento, para o lado e na altura.</summary>
        public Vector3 LugarCeu(Vector3 windDir)
        {
            var lado = Tri.Cruz(Vector3.up, windDir).normalized;
            var baseCeu = ancoraCeu ?? hand;
            var p = baseCeu + windDir * alcance + lado * desvio; p.y = baseCeu.y + altura;
            return p;
        }

        float timer, relaunchAt, pullUntil;
        /// <summary>03/11/2026: jeito vivo da molecada (vaivém próprio, embicada, cabeçada, puxadinhas — Demo.EspacoPipas.VIVO_*).</summary>
        public bool vivo;
        float embicarAte = -1f, puxadaAte = -1f, proximaPuxada;
        /// <summary>Segundos que o empinador fica sem pipa depois de perder a dele no poste/fio.</summary>
        const float ESPERA_ENROSCOU = 15f;
        int phase, decisionTick = -1;
        /// <summary>
        /// 12/11/2026 (t11, Eduardo: "essa pipa bugadinha ali, ó, tremendo"): bico pedido quando só está empinando, suavizado. O bico
        /// seguia a direção da velocidade (atan2 lado/cima): com a pipa quase parada no lugar dela essa direção pula de um lado para o
        /// outro (e para baixo, a cada volta do vaivém) e o bico virava até de cabeça para baixo, sacudindo. Agora: viés BICO_V0 m/s
        /// para cima (devagar = bico em pé), limite ±BICO_MAX rad e suavização BICO_SUAVE /s. Caçando continua como era.
        /// </summary>
        float alvoBico;
        const float BICO_V0 = 2.5f, BICO_MAX = 1.2f, BICO_SUAVE = 3f;
        /// <summary>12/11/2026 (t11): ajuste de linha no lugar (sem caçar): a linha acompanha o lugar pedido a GANHO_LINHA /s, no máximo
        /// FOLGA_LINHA m além da distância da pipa. Antes era o "dar linha" do carretel (c.release), que liga o giro de soltar
        /// (5 rad/s) e a folga de 1,2 m (giro da linha frouxa): a pipa rodava ~75° a cada ajuste, várias vezes por minuto.</summary>
        const float GANHO_LINHA = 2f, FOLGA_LINHA = 0.3f;
        /// <summary>Só para teste (t11_prova.cs mede antes/depois no mesmo Play): true = bico e linha da molecada como antes de 12/11/2026.</summary>
        public static bool TremorAntigo;
        bool wantsHunt;
        Vector3 target;
        readonly Vector3[] pts = new Vector3[3];

        public readonly Personagem model;
        public readonly Pipa kite;
        readonly Vento wind;

        public Rival(Personagem model, Pipa kite, Vento wind)
        {
            this.model = model;
            this.kite = kite;
            this.wind = wind;
            kite.owner = "Rival";
            kite.donoNpc = true;   // 23/11/2026 (P07): a enroscada dele é ele quem tira do fio
            // toda pipa do bairro voa com rabiola; 28/10/2026: a pipa-modelo usa a cauda do próprio modelo (CaudaFisica), sem os laços
            // 11/11/2026 (Eduardo: "Coloca rabiola em todas"): a pipa-modelo sem cauda no modelo também leva a rabiola com física
            kite.tail = !kite.EhModeloRef || !PipasModelos.TemCauda(kite.ModeloAtual.Substring(4));
            kite.stability = 1.4f;
            kite.slackSpin = 1.6f;
            relaunchAt = 2f;
        }

        public Vector3 Position => model.transform.position;

        public void Update(float dt, Pipa playerKite)
        {
            timer += dt;
            var k = kite;
            var c = controls;
            c.pull = false;
            c.release = false;
            c.steer = 0f;

            ConferirPassos(dt);
            if (k.Active && !andando) VirarPara(k.position);   // 07/12/2026 (npcs_passos): era girar a raiz para a pipa todo quadro
            if (!model.PosicaoMaoDireita(out hand)) hand = Position + Vector3.up * 1.3f;

            // 23/11/2026 (P07, Eduardo: "se um NPC deixa a pipa grudar no fio ele precisa tirar ela de lá e voltar a empinar a pipa"):
            // a pipa enroscou no poste/fio — ele tira ESSA pipa de lá (puxando a linha) e só depois empina de novo, longe daquele fio.
            // Antes (30/10): lamentava ESPERA_ENROSCOU s e soltava "outra" no mesmo lugar; a enroscada ficava e o maço no fio crescia.
            if (k.EnroscouEm > enroscouVisto)
            {
                enroscouVisto = k.EnroscouEm;
                Enroscos++;
                desenroscando = k.UltimaEnroscada;
                desenroscoT = 0f;
                ganchoAtual = desenroscando != null && desenroscando.PontoPreso.HasValue ? desenroscando.PontoPreso.Value : k.position;
                UltimoGancho = ganchoAtual;
            }
            if (desenroscando != null && !k.InWorld) { PassoDesenroscar(dt); return; }
            desenroscando = null;
            if (esperarCeu)
            {
                // 12/12/2026 (T1, lei l.1202): cruzada com outra linha não guarda — o cruzamento termina em corte (CombateLinha)
                if (k.Active && !CombateLinha.Cruzando(k)) k.Guardar();
                if (!model.Ocupado) model.Tocar("idle");
                relaunchAt = timer + 0.5f;
                return;
            }
            if (!k.InWorld)
            {
                if (timer >= relaunchAt)
                {
                    k.Lancar(hand);
                    phase = 0;
                    relaunchAt = timer + 3.5f;
                }
                if (!model.Ocupado) model.Tocar("idle");
                return;
            }
            if (k.state == EstadoPipa.Cortada || k.state == EstadoPipa.Perdida)
            {
                // 06/12/2026 (item 4): a pipa caída só volta para a mão fora da vista (não some na frente do jogador)
                if (k.state == EstadoPipa.Perdida && timer >= relaunchAt && GTA4.VistaCamera.Escondido(k.position, 25f)) k.Pegar();
                if (model.Animacao != "frustrado") model.Tocar("frustrado");
                return;
            }

            float height = k.AlturaAcimaDaMao();
            var windDir = wind.DirecaoBase();

            if (phase == 0)
            {
                // 30/10/2026: a subida vai pelo corredor da mão até o lugar dela no céu (alcance/altura/desvio, que o EspacoPipas já
                // conferiu livre de prédio, árvore, poste e fio). Solta ao vento, a pipa subia baixa e atravessava a fiação da rua:
                // enroscava logo na subida e, 15 s depois, de novo (64 pipas em 90 s no teste em Play)
                var ladoSubida = Tri.Cruz(Vector3.up, windDir).normalized;
                var baseCeu = ancoraCeu ?? hand;
                var lugar = baseCeu + windDir * alcance + ladoSubida * desvio; lugar.y = baseCeu.y + altura;
                var corredor = lugar - hand; float L = corredor.magnitude;
                k.assistActive = true;
                k.assistTarget = hand + corredor / L * Mathf.Min(L, Mathf.Max(6f, k.lineLength + 4f));
                k.assistSpeed = assist;
                k.assistStrength = firmeza;
                c.release = k.lineLength < L;
                // caiu no telhado/chão logo na subida: uma puxada tira de lá
                if (k.state == EstadoPipa.Caida) { c.pull = true; c.release = false; }
                if (k.lineLength > Mathf.Min(24f, L - 2f) && height > Mathf.Min(12f, altura - 2f)) phase = 1;
            }
            else
            {
                bool hunting = false;
                // 09/12/2026 (CerebroEmpinador): o relo decidido pelo cérebro (alvo já calculado lá, conferido contra poste/fio)
                if (cacaCerebro != null && alvoCerebro.HasValue && cacaCerebro.Active) { hunting = true; playerKite = cacaCerebro; target = alvoCerebro.Value; }
                // 06/12/2026 (item 4, regra do Eduardo): só caça a pipa do jogador com ela acima do mínimo de linha do corte (30 m)
                else if (playerKite != null && playerKite.Active && CombateLinha.LinhaAcima(playerKite) && CombateLinha.LinhaAcima(k))
                {
                    bool near = (target - k.position).magnitude < 8f;
                    if (Mathf.FloorToInt(timer) != decisionTick && !(wantsHunt && (near || contact)))
                    {
                        decisionTick = Mathf.FloorToInt(timer);
                        wantsHunt = Random.value < aggression;
                    }
                    if (wantsHunt && playerKite.PontosLinha(pts) == 3)
                    {
                        var playerHand = pts[0];
                        var toT = playerHand - hand;
                        toT.y = 0f;
                        if (toT.sqrMagnitude < 1e-4f) toT = new Vector3(-1f, 0f, 0f);
                        toT.Normalize();
                        target = playerKite.position + toT * 5f;
                        // 22/11/2026 (T25): só corta na mesma altura (AjustesCorteLinha.difAlturaCorte): a caça desce no máximo metade
                        // disso abaixo da pipa alvo (antes 12 % da altura: a 45 m ficava 5,4 m abaixo e a criança nunca mais cortaria)
                        float desce = 0.12f * Mathf.Max(0f, playerKite.position.y - playerHand.y);
                        float limAlt = AjustesCorteLinha.Atual.difAlturaCorte;
                        if (limAlt > 0f) desce = Mathf.Min(desce, limAlt * 0.5f);
                        target.y -= desce;
                        hunting = Vector3.Distance(target, hand) < k.maxLine + 5f;
                        // 23/11/2026 (P07, medido: todo enrosco da rodada "antes" foi caçando): não caça por cima de poste/fio
                        if (hunting && EvitarFios && ObstaculosPipa.Toca(hand + (target - hand).normalized * 1.5f, target, MARGEM_FIO + 0.5f, out _, out _)) hunting = false;
                    }
                }
                k.cacando = hunting ? playerKite : null;   // 08/12/2026: só quem caça corta a rabiola da outra
                if (!hunting && alvoCerebro.HasValue) target = alvoCerebro.Value;   // 09/12/2026: a manobra do cérebro
                else if (!hunting)
                {
                    // cada empinador tem seu jeito: distância, altura e lado próprios, com um vaivém lento
                    var lado = Tri.Cruz(Vector3.up, windDir).normalized;
                    float onda = relogioUnico ? Time.time : timer;
                    float vai = Mathf.Sin(onda * 0.23f + fase) * 3.5f;
                    var baseCeu = ancoraCeu ?? hand;
                    target = baseCeu + windDir * alcance + lado * (desvio + vai);
                    target.y = baseCeu.y + altura + Mathf.Sin(onda * 0.31f + fase * 1.7f) * 2f;
                    if (vivo)
                    {
                        // por cima da onda comum (vizinhas juntas): o vaivém curto e a embicada de cada um
                        target += lado * (Mathf.Sin(timer * Demo.EspacoPipas.VIVO_FREQ + fase * 3.1f) * Demo.EspacoPipas.VIVO_LADO);
                        if (timer >= embicarAte && Random.value < Demo.EspacoPipas.EMBICAR_CHANCE * dt) embicarAte = timer + Demo.EspacoPipas.EMBICAR_DUR;
                        if (timer < embicarAte)
                        {
                            float u = 1f - (embicarAte - timer) / Demo.EspacoPipas.EMBICAR_DUR;
                            target.y -= Mathf.Sin(u * Mathf.PI) * Demo.EspacoPipas.EMBICAR_FUNDO;
                        }
                    }
                }

                if (EvitarFios && !contact) target = DesviarDoFio(target, k);   // 23/11/2026 (P07): vê o fio chegando e desvia
                float dist = (target - k.position).magnitude;
                k.assistActive = true;
                k.assistTarget = target;
                k.assistSpeed = alvoCerebro.HasValue ? Mathf.Max(assist, Demo.CerebroEmpinador.ASSIST) : assist;
                k.assistStrength = alvoCerebro.HasValue && firmezaCerebro >= 0f ? firmezaCerebro : hunting ? 25f : firmeza;

                float need = Vector3.Distance(target, hand);
                bool ajusteNoLugar = !TremorAntigo && !hunting && !contact && k.EngateEm == null && k.state == EstadoPipa.Voando;   // 12/11/2026 (t11)
                if (ajusteNoLugar && k.lineLength < need)
                {
                    float dist0 = Vector3.Distance(k.position, hand);
                    k.lineLength = Mathf.Max(k.lineLength, Mathf.Min(k.lineLength + Mathf.Min(k.releaseSpeed, (need - k.lineLength) * GANHO_LINHA) * dt, dist0 + FOLGA_LINHA));
                }
                else if (!ajusteNoLugar && k.lineLength < need - 1f) c.release = true;
                else if (k.lineLength > need + (hunting ? 3f : sobraLinha)) c.pull = true;
                if (hunting && dist < 6f && timer < pullUntil) c.pull = true;
                if (hunting && dist < 6f && timer >= pullUntil + 1.5f) pullUntil = timer + 0.8f;
                if (vivo && !hunting && (!alvoCerebro.HasValue || !bicoNaVelocidade))
                {
                    // puxadinhas ritmadas: quem empina não fica de braço parado
                    if (timer >= proximaPuxada) { puxadaAte = timer + Demo.EspacoPipas.PUXADA_DUR; proximaPuxada = timer + Random.Range(Demo.EspacoPipas.PUXADA_MIN, Demo.EspacoPipas.PUXADA_MAX); }
                    if (timer < puxadaAte) { c.pull = true; c.release = false; }
                }
                // 07/12/2026 (combate, Play): a criança com ritmo próprio (Pipa.ritmoAutomatico) serra pelos puxões do ritmo dela
                // (CombateLinha.PuxoesAgora) e SEGURA a linha no cruzamento; recolhendo sem parar (como antes) a linha dela descia de
                // 48 m para 29 m em 60 s de briga, abaixo do mínimo de 30 m, e o corte nunca saía
                if (alvoCerebro.HasValue && linhaCerebro > 0 && !contact) { c.release = true; c.pull = false; }   // 09/12/2026: fugindo, dá linha
                if (contact) { c.pull = !k.ritmoAutomatico; c.release = false; }
                if (k.lineLength < 10f) { c.pull = false; c.release = true; }
                if (k.lineLength > k.maxLine - 1f) c.release = false;
                if (k.state == EstadoPipa.Caida) c.pull = true;

                var lineDir = (k.position - hand).normalized;
                var up = (Vector3.up - lineDir * lineDir.y).normalized;
                var side = Tri.Cruz(lineDir, up).normalized;
                float vLado = Vector3.Dot(k.velocity, side), vCima = Vector3.Dot(k.velocity, up);
                float wantHeading;
                if (hunting || TremorAntigo || (alvoCerebro.HasValue && bicoNaVelocidade)) { wantHeading = Mathf.Atan2(vLado, vCima); alvoBico = k.heading; }
                else
                {
                    // 12/11/2026 (t11): bico em pé com a pipa devagar; vira para o lado só com velocidade de verdade, sem pulo
                    float pedido = Mathf.Clamp(Mathf.Atan2(vLado, vCima + BICO_V0), -BICO_MAX, BICO_MAX);
                    alvoBico = Tri.Wrap(alvoBico + Tri.Wrap(pedido - alvoBico) * Mathf.Min(1f, dt * BICO_SUAVE));
                    wantHeading = alvoBico;
                }
                float diff = wantHeading - k.heading;
                diff = Mathf.Atan2(Mathf.Sin(diff), Mathf.Cos(diff));
                c.steer = Mathf.Clamp(diff * 1.5f, -1f, 1f);
                if (vivo && !hunting && !alvoCerebro.HasValue) c.steer = Mathf.Clamp(c.steer + Mathf.Sin(timer * Demo.EspacoPipas.CABECADA_FREQ + fase) * Demo.EspacoPipas.CABECADA, -1f, 1f);
            }

            if (!model.Ocupado && !andando && !PassoDeGiro)
            {
                if (c.pull) model.Tocar("puxar_linha");
                else model.Tocar("pipa_parado");
            }
            model.alvoOlhar = k.position;
        }

        // ------------------------------------------------------------ 07/12/2026 (npcs_passos): virar para a pipa sem o pé escorregar
        // Medido no Play (Praça do Vento, 07/12): Empinador_Rafa a 0,06 m/s, pés sem levantar, pé plantado arrastando 11,5/12,2 cm em ~2 s — a raiz
        // girava para a pipa TODO quadro (o vaivém da pipa) e o pé, a ~0,1 m do eixo, ia junto (arrasto = ângulo × 0,1 m: 60° = 10 cm); no fim de
        // cada passeio a raiz pulava num quadro para a pipa. Agora (só com PersonagemMovel na malha — a molecada da Missao e as crianças do Cap. 2):
        //  • até GIRO_LIVRE graus entre o corpo e a pipa o corpo NÃO gira — quem cobre é o tronco/braços (a varredura da mão da linha vai até
        //    60°, EmpinarComoJogador.arcoVarredura) e o olhar; os pés ficam parados;
        //  • além disso, dá um passo de verdade: anda PASSO_GIRO m (PersonagemMovel, ritmo pelo deslocamento real) para o lado da pipa, no
        //    máximo GIRO_PASSO_MAX graus por passo; o corpo gira junto com a caminhada e para virado para a pipa. Sem chão livre para o passo
        //    (NavMesh.Raycast), espera ESPERA_GIRO s e tenta de novo;
        //  • passo ou passeio travado (agente andando, corpo parado > PRESO_S s) é encerrado: sem marcha no lugar.
        // Sem PersonagemMovel (o piloto de teste no corpo do jogador) fica como sempre foi.
        public const float GIRO_LIVRE = 40f, GIRO_PASSO_MAX = 60f, PASSO_GIRO = 0.4f, VEL_PASSO_GIRO = 0.6f, ESPERA_GIRO = 1.5f, PASSO_MAX_S = 2.5f, PRESO_S = 1f;
        Demo.PersonagemMovel movelGiro; bool buscouMovel, girandoPasso; float inicioPasso, proximoGiro, presoT;
        System.Action fimPasso;
        /// <summary>Medição: passos de giro dados, cancelados (travados/sem chão) e passeios travados encerrados.</summary>
        public int PassosGiro, PassosGiroCancelados, PasseiosTravados;
        /// <summary>Dando agora um passo para virar para a pipa (a caminhada é a do PersonagemMovel; o Rival não troca o clipe).</summary>
        public bool PassoDeGiro => girandoPasso && movelGiro != null && movelGiro.Andando && ReferenceEquals(movelGiro.aoChegar, fimPasso);

        Demo.PersonagemMovel MovelNaMalha()
        {
            if (!buscouMovel) { buscouMovel = true; movelGiro = model.GetComponent<Demo.PersonagemMovel>(); fimPasso = () => girandoPasso = false; }
            var mv = movelGiro;
            return mv != null && mv.isActiveAndEnabled && mv.agente != null && mv.agente.enabled && mv.agente.isOnNavMesh ? mv : null;
        }

        /// <summary>Encerra o passo de giro que não anda (ou que outro roteiro substituiu) e o passeio travado (Missao: andando com o agente
        /// "a caminho" e o corpo parado — as pernas paravam, mas ninguém mais virava a criança para a pipa).</summary>
        void ConferirPassos(float dt)
        {
            var mv = MovelNaMalha();
            if (girandoPasso && !PassoDeGiro) girandoPasso = false;
            bool levando = mv != null && mv.Andando && (PassoDeGiro || andando);
            presoT = levando && mv.VelocidadeReal <= Demo.PersonagemMovel.VEL_ANDA ? presoT + dt : 0f;
            if (!levando) return;
            bool estourou = PassoDeGiro && (timer - inicioPasso > PASSO_MAX_S || !kite.Active && desenroscando == null);
            if (presoT > PRESO_S || estourou)
            {
                if (PassoDeGiro) { PassosGiroCancelados++; proximoGiro = timer + ESPERA_GIRO; } else PasseiosTravados++;
                mv.Parar(); girandoPasso = false; presoT = 0f;
            }
        }

        /// <summary>Vira para <paramref name="alvo"/>: dentro de GIRO_LIVRE nada (tronco/braços cobrem); além disso, um passo de verdade.</summary>
        void VirarPara(Vector3 alvo)
        {
            var to = alvo - Position; to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            float yawAlvo = Tri.YawDe(to);
            var mv = MovelNaMalha();
            if (mv == null) { model.transform.rotation = Tri.Rot(yawAlvo); return; }
            if (mv.Andando) return;                                   // dando o passo, ou outro roteiro levando o corpo: gira com a caminhada
            float yaw = Tri.YawDe(model.transform), dif = Tri.Wrap(yawAlvo - yaw);
            if (Mathf.Abs(dif) * Mathf.Rad2Deg <= GIRO_LIVRE || timer < proximoGiro) return;
            float lim = GIRO_PASSO_MAX * Mathf.Deg2Rad;
            float yawPasso = yaw + Mathf.Clamp(dif, -lim, lim);
            var dir = new Vector3(-Mathf.Sin(yawPasso), 0f, Mathf.Cos(yawPasso));   // inverso de Tri.YawDe (atan2(-x, z))
            var de = Position; float sd = mv.agente.stoppingDistance;
            // 07/12/2026 (npcs5): o passo de giro é um ciclo INTEIRO do andar (os dois pés) na velocidade natural do corpo da criança (sem freada:
            // PersonagemMovel.SEM_FREIO_ATE) — era 0,4 m a 0,6 m/s, devagar e curto (o pé de apoio arrastava 8–26 cm). Até GIRO_LIVRE quem vira é o
            // tronco/braços, parado.
            float vNat = Demo.EspacoPipas.VelocidadeNaturalAndar(mv.personagem);
            float ciclo = mv.personagem != null ? mv.personagem.Duracao("andar") : 0f; if (ciclo < 0.5f || ciclo > 2.5f) ciclo = 1.3333f;
            float passo = vNat * ciclo;
            var para = de + dir * (passo + sd);                         // o agente para a stoppingDistance do destino
            if (UnityEngine.AI.NavMesh.Raycast(de, para, out var hit, UnityEngine.AI.NavMesh.AllAreas)) para = hit.position;
            var dp = para - de; dp.y = 0f;
            if (dp.magnitude < sd + passo * 0.9f) { PassosGiroCancelados++; proximoGiro = timer + ESPERA_GIRO; return; }   // sem chão para o passo inteiro: não dá meio passo
            girandoPasso = true; inicioPasso = timer; presoT = 0f; PassosGiro++;
            mv.Ir(para, vNat, fimPasso);
        }

        // ------------------------------------------------------------ 23/11/2026 (P07): tirar a pipa do fio e não voltar a prender
        /// <summary>A enroscada (a cópia pendurada no fio, <see cref="Pipa.UltimaEnroscada"/>) que ele está tirando de lá; nula = nenhuma.</summary>
        Pipa desenroscando;
        float desenroscoT, enroscouVisto = -999f, proximaGuarda, desvioFioAte = -1f;
        Vector3 ganchoAtual, desvioFio;
        /// <summary>Está tirando a pipa do fio (Missao: não descarrega nem para fora da tela).</summary>
        public bool Desenroscando => desenroscando != null || kite.EnroscouEm > enroscouVisto;   // 23/11 (P07, 3ª): já conta antes do 1º passo (senão a Missao parava a criança fora da tela e ninguém puxava)
        /// <summary>Já passou o lamento e está puxando a linha (EmpinarComoJogador: pose de recolher com o carretel).</summary>
        public bool PuxandoDoFio => desenroscando != null && desenroscoT >= LAMENTO;
        /// <summary>A enroscada que ele está puxando (medição/fotos).</summary>
        public Pipa PipaNoFio => desenroscando;
        /// <summary>Medição: quantas vezes a pipa dele prendeu no fio; quantas ele tirou de lá puxando (até a mão, ou soltou no
        /// caminho e caiu para ele buscar: SoltasCaindo); quantas sumiram do fio
        /// sem ele (desistiu em DESISTIR s, ou o limite/o réu do jogador tirou); quantas vezes desviou de um fio antes de encostar.</summary>
        public int Enroscos, Soltas, SoltasCaindo, Desistencias, TiradasPorFora, DesviosDeFio;
        /// <summary>Onde a pipa dele prendeu da última vez (no cabo/poste).</summary>
        public Vector3? UltimoGancho;
        /// <summary>A pipa voltou do fio: quem planeja o céu (Missao) escolhe um lugar longe daquele fio. Sem ninguém (rival do Jogo,
        /// desafio do Cap. 2), o lugar abre para o outro lado e sobe aqui mesmo (<see cref="AfastarDoGancho"/>).</summary>
        public System.Action<Rival, Vector3> AoSoltarDoFio;
        /// <summary>Só para a medição antes/depois: falso = sem o desvio do fio (como antes de 23/11).</summary>
        public static bool EvitarFios = true;
        /// <summary>Lamento (s) antes de puxar; puxada (m/s, no pico do ritmo); desiste (a cópia sai do fio) depois de DESISTIR s.</summary>
        const float LAMENTO = 1.2f, PUXAR_VEL = 4f, DESISTIR = 40f;
        /// <summary>Desvio: linha ou pipa a menos de MARGEM_FIO m de poste/cabo (conferido a cada GUARDA_CADA s) = a pipa vai
        /// DESVIO_M m para o lado oposto ao fio (e um pouco para cima) por DESVIO_DUR s.</summary>
        const float MARGEM_FIO = 1.5f, GUARDA_CADA = 0.25f, DESVIO_M = 6f, DESVIO_DUR = 3f;

        void PassoDesenroscar(float dt)
        {
            var presa = desenroscando;
            desenroscoT += dt;
            if (presa.Enroscada)
            {
                if (!andando) VirarPara(presa.position);   // 07/12/2026 (npcs_passos): um passo para o lado do fio, não a raiz girando
                model.alvoOlhar = presa.position;
                if (PassoDeGiro) return;                    // o lamento e a puxada começam depois do passo (a caminhada é a do PersonagemMovel)
                if (desenroscoT < LAMENTO)
                {
                    if (model.Animacao != "frustrado") model.Tocar("frustrado");
                    return;
                }
                if (desenroscoT < DESISTIR)
                {
                    // puxadas no ritmo do braço (quem tira pipa do fio dá trancos, não puxa liso)
                    float ritmo = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(desenroscoT * 3.9f));
                    controls.pull = true;
                    var r = presa.PuxarPeloDono(hand, dt, PUXAR_VEL * ritmo);
                    if (r == Pipa.Puxada.Puxando)
                    {
                        if (!model.Ocupado && model.Animacao != "puxar_linha") model.Tocar("puxar_linha");   // 24/11: o clipe de puxar (o de recolher punha a manga dentro do tronco)
                        return;
                    }
                    if (r == Pipa.Puxada.Soltou)
                    {
                        // o caminho até a mão cruzava outro fio/poste/telhado: a pipa (a mesma) escapou da linha e cai solta;
                        // ele corre e pega no chão como a cortada (Missao.RecolherPipasCortadas / o Perdida → Pegar abaixo)
                        presa.SoltarDoFioPara(kite);
                        SoltasCaindo++;
                        desenroscando = null;
                        relaunchAt = timer + 2f;
                        if (AoSoltarDoFio != null) AoSoltarDoFio(this, ganchoAtual); else AfastarDoGancho(ganchoAtual);
                        return;
                    }
                    Soltas++;
                }
                else Desistencias++;
                presa.Resgatar();   // chegou na mão (ou desistiu): a cópia sai do fio; a pipa dele (k, a mesma) volta a voar
            }
            else TiradasPorFora++;
            desenroscando = null;
            phase = 0;
            relaunchAt = timer + 1.5f;
            if (!model.Ocupado) model.Tocar("idle");
            if (AoSoltarDoFio != null) AoSoltarDoFio(this, ganchoAtual);
            else AfastarDoGancho(ganchoAtual);
        }

        /// <summary>Sem quem planeje o céu: o lugar da pipa vai 8 m para o lado contrário ao fio em que prendeu e sobe 6 m.</summary>
        void AfastarDoGancho(Vector3 g)
        {
            var baseCeu = ancoraCeu ?? hand;
            var windDir = wind.DirecaoBase();
            var lado = Tri.Cruz(Vector3.up, windDir).normalized;
            float t = Mathf.Clamp01(Vector3.Dot(g - baseCeu, windDir) / Mathf.Max(1f, alcance));
            desvio += Vector3.Dot(g - baseCeu, lado) >= desvio * t ? -8f : 8f;
            altura = Mathf.Min(altura + 6f, Demo.EspacoPipas.ALTURA_MAX - 4f);
        }

        /// <summary>Quem empina de verdade vê o fio chegando: a linha (da mão à pipa) ou a pipa a menos de MARGEM_FIO m de um poste
        /// ou cabo (<see cref="ObstaculosPipa"/>, os mesmos em que ela prende) = a pipa sai para o lado oposto ao fio e sobe.</summary>
        Vector3 DesviarDoFio(Vector3 alvo, Pipa k)
        {
            if (timer >= proximaGuarda)
            {
                proximaGuarda = timer + GUARDA_CADA;
                var ab = k.position - hand; float L = ab.magnitude;
                if (L > 3f)
                {
                    var u = ab / L;
                    if (ObstaculosPipa.Toca(hand + u * 1.5f, k.position, MARGEM_FIO, out var pf, out _))
                    {
                        float t = Mathf.Clamp01(Vector3.Dot(pf - hand, u) / L);
                        var fora = hand + ab * t - pf;
                        fora -= u * Vector3.Dot(fora, u);
                        if (fora.sqrMagnitude < 1e-4f) fora = Vector3.up - u * u.y;
                        desvioFio = (fora.normalized + Vector3.up * 0.5f).normalized;
                        if (timer >= desvioFioAte) DesviosDeFio++;
                        desvioFioAte = timer + DESVIO_DUR;
                    }
                }
            }
            return timer < desvioFioAte ? alvo + desvioFio * DESVIO_M : alvo;
        }

        public void AoCortar(bool lost)
        {
            timer = 0f;
            relaunchAt = lost ? 7f : 0f;
            if (!lost) model.Tocar("comemorar");
        }
    }
}
