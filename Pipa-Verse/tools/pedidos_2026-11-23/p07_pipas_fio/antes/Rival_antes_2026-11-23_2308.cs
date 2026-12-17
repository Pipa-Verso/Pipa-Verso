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

            if (k.Active && !andando)
            {
                var to = k.position - Position;
                model.transform.rotation = Tri.Rot(Tri.YawDe(new Vector3(to.x, 0f, to.z)));
            }
            if (!model.PosicaoMaoDireita(out hand)) hand = Position + Vector3.up * 1.3f;

            // 30/10/2026: a pipa enroscou no poste/fio e ficou lá — ele lamenta um tempo antes de soltar outra
            if (!k.InWorld && Time.time - k.EnroscouEm < ESPERA_ENROSCOU)
            {
                if (model.Animacao != "frustrado") model.Tocar("frustrado");
                relaunchAt = timer + 1f;
                return;
            }
            if (esperarCeu)
            {
                if (k.Active) k.Guardar();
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
                if (k.state == EstadoPipa.Perdida && timer >= relaunchAt) k.Pegar();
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
                if (playerKite != null && playerKite.Active && playerKite.lineLength > 18f)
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
                    }
                }
                if (!hunting)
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

                float dist = (target - k.position).magnitude;
                k.assistActive = true;
                k.assistTarget = target;
                k.assistSpeed = assist;
                k.assistStrength = hunting ? 25f : firmeza;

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
                if (vivo && !hunting)
                {
                    // puxadinhas ritmadas: quem empina não fica de braço parado
                    if (timer >= proximaPuxada) { puxadaAte = timer + Demo.EspacoPipas.PUXADA_DUR; proximaPuxada = timer + Random.Range(Demo.EspacoPipas.PUXADA_MIN, Demo.EspacoPipas.PUXADA_MAX); }
                    if (timer < puxadaAte) { c.pull = true; c.release = false; }
                }
                if (contact) { c.pull = true; c.release = false; }
                if (k.lineLength < 10f) { c.pull = false; c.release = true; }
                if (k.lineLength > k.maxLine - 1f) c.release = false;
                if (k.state == EstadoPipa.Caida) c.pull = true;

                var lineDir = (k.position - hand).normalized;
                var up = (Vector3.up - lineDir * lineDir.y).normalized;
                var side = Tri.Cruz(lineDir, up).normalized;
                float vLado = Vector3.Dot(k.velocity, side), vCima = Vector3.Dot(k.velocity, up);
                float wantHeading;
                if (hunting || TremorAntigo) { wantHeading = Mathf.Atan2(vLado, vCima); alvoBico = k.heading; }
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
                if (vivo && !hunting) c.steer = Mathf.Clamp(c.steer + Mathf.Sin(timer * Demo.EspacoPipas.CABECADA_FREQ + fase) * Demo.EspacoPipas.CABECADA, -1f, 1f);
            }

            if (!model.Ocupado && !andando)
            {
                if (c.pull) model.Tocar("puxar_linha");
                else model.Tocar("pipa_parado");
            }
            model.alvoOlhar = k.position;
        }

        public void AoCortar(bool lost)
        {
            timer = 0f;
            relaunchAt = lost ? 7f : 0f;
            if (!lost) model.Tocar("comemorar");
        }
    }
}
