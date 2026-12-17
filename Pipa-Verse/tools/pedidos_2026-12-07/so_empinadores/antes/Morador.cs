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
        /// <summary>Fração do clipe em que o corpo está no ponto mais alto (RootT.y máximo): 59 % no cadeira_sentar, 41 % no cadeira_levantar (lidos dos .anim).</summary>
        public static float CADEIRA_PICO_SENTAR = 0.59f, CADEIRA_PICO_LEVANTAR = 0.41f;
        /// <summary>Ângulo da coxa com a vertical (°) a partir do qual o corpo conta como sentado de verdade.</summary>
        public static float SENTAR_COXA_SOLTA = 60f;
        /// <summary>Mãos sobre as coxas: fração do caminho quadril→joelho, altura (× humanScale) acima do osso da coxa e m que a dica do cotovelo fica para fora do corpo.</summary>
        public static float MAO_NA_COXA = 0.60f, MAO_ACIMA_COXA = 0.085f, COTOVELO_FORA = 0.30f;
        bool usaClipesCadeira, sentarCongelado, temRaizSentada; Vector3 raizSentada; float cotoveloFora = 0.30f;
        // 04/12/2026 (ep. 6, ninguém desliza): raiz em pé tirada dos pés no fim do cadeira_levantar e a troca com mistura (de → para, pelo peso do mixer)
        Vector3 raizDePe, trocaDe, trocaPara; bool temRaizDePe, trocando;
        /// <summary>Para a prova: a raiz do sentado está congelada; onde.</summary>
        /// <summary>Pés ao chão sentado (conta fechada, uma vez): junta do quadril a BORDA_QUADRIL m da borda quando é preciso sentar na borda; graus máximos
        /// que a coxa cai; tornozelo máximo (LEI 35°, 2° de margem); limites da Biomecanica espelhados (joelho, cotovelo, punho).</summary>
        public static float BORDA_QUADRIL = 0.06f, COXA_CAI_MAX = 25f, TORNOZELO_MAX = 33f, JOELHO_MAX = 140f, COTOVELO_MAX = 145f, PUNHO_LEI = 80f;
        bool pernaCalculada, sentaNaBorda; float pernaTheta, pernaPhi, pernaHF, pernaLb, pernaResiduo; string juntasLog = "";
        /// <summary>s na fase "sentado" antes da medida única (a mistura do clipe e a pose têm de ter assentado).</summary>
        public static float SENTAR_ESPERA_V3 = 3f;
        /// <summary>07/12/2026 (npcs3): a sola do sentado é medida e corrigida DEPOIS da raiz congelar (pela queda da coxa); false = como antes
        /// (medida antes da raiz, só pelo alvo do tornozelo, presa em 150 mm). Ver RaizCongelada.</summary>
        public static bool SOLA_DEPOIS_DA_RAIZ = true;
        /// <summary>m de folga da sola ao chão aceita sem correção (LEI do contato ≤ 8 mm).</summary>
        public static float SOLA_TOL = 0.004f;
        int quadrosParado; Vector3 quadrilAnt; float tCongelou, pernaSolaCorr, pernaHDedo; bool reconferido, solaCorrigida;
        /// <summary>Para a prova: m que o pé ainda fica do chão pela conta (0 = alcança).</summary>
        public float PeResiduo => pernaResiduo;
        public bool SentarCongelado => sentarCongelado;
        public Vector3 RaizSentada => raizSentada;
        Avatares.PesNoChaoNpc pes;
        /// <summary>07/12/2026 (npcs6): o ajuste de pés deste morador, achado na hora. O campo "pes" só era preenchido no ElevarNaCadeira, que sai
        /// antes para quem NÃO tem cadeira (o banco): o pesSentadoDepois nunca era ligado e os pés do banco ficavam na pose do clipe — Editor.log de
        /// 07/12 sem nenhuma linha "coxa limitada" de quem senta no banco; medido no Play 148–165 mm de sola no ar (Moço com o cachorro, 93, 96).</summary>
        Avatares.PesNoChaoNpc Pes { get { if (pes == null) pes = GetComponent<Avatares.PesNoChaoNpc>(); return pes; } }
        Vector3 basePos;

        public float Yaw => yaw;
        bool Varrendo => info != null && info.props.Contains("vassoura");
        public bool Parado => info != null && info.kind == "parado" && !Varrendo;
        /// <summary>Morador do banco (senta e levanta de tempos em tempos): não reage a golpe.</summary>
        // 29/11/2026 (i11, Eduardo: "npc sentado errado e se movimentando pelo mapa sentado"): também quem está sentado num BANCO da cidade
        // (AssentoNpc, posto pela AgendaNpc ou pelo cenário SentarBanco). Antes só valia para o morador da cadeira: o do banco passava como
        // "livre" para a reação ao golpe, o corpo ativo (queda), a corrida atrás da pipa, o desvio e o virar de corpo da conversa — outro
        // sistema tirava o corpo do assento enquanto o banco continuava aplicando a pose/pernas de sentado.
        public bool NoBanco => (info != null && info.espera == "sentado") || (seatPhase != null && seatPhase != "de_pe") || (assento != null && assento.Ocupado);
        /// <summary>29/11/2026 (i11): o assento de banco deste morador (o AssentoNpc se registra aqui ao nascer).</summary>
        [System.NonSerialized] public AssentoNpc assento;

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
            if (rotaPropria || !usaClipesCadeira || !temRaizSentada) return basePos;   // rotaPropria: outro componente move (RecolherNoite, varredor)
            // 04/12/2026 (ep. 6): nos primeiros MISTURA_TROCA s da fase (pelo tempo, nunca por PesoMistura < 1) a raiz vai de trocaDe a trocaPara com o peso do mixer
            if (trocando && seatT < AssentoNpc.MISTURA_TROCA) { model.RaizNaMistura(); return Vector3.Lerp(trocaDe, trocaPara, model.PesoMistura); }
            trocando = false;
            if (seatPhase != "de_pe")
            {
                // 26/11 (Play sentarh3: 136–266 vértices de quadril/coxa no tampo no fim do sentar e pé arrastando 6–11 cm): a altura do tampo só entra
                // enquanto o clipe desce do ponto mais alto até sentar (59 %…100 % do cadeira_sentar; 0…41 % do cadeira_levantar, lidos da curva
                // RootT.y dos .anim); em pé, no começo/fim do clipe, vale a altura do chão. O XZ é o congelado.
                float w = seatPhase == "sentar" ? Tri.SmoothStep(model.Progresso, CADEIRA_PICO_SENTAR, 1f) : seatPhase == "levantar" ? 1f - Tri.SmoothStep(model.Progresso, 0f, CADEIRA_PICO_LEVANTAR) : 1f;
                return new Vector3(raizSentada.x, Mathf.Lerp(basePos.y, raizSentada.y, w), raizSentada.z);
            }
            if (temRaizDePe) return new Vector3(raizDePe.x, basePos.y, raizDePe.z);   // 04/12/2026 (ep. 6): onde o levantar deixou os pés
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
                if (seatT >= d)
                {
                    seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f;
                    // 04/12/2026 (ep. 6, Mãe no piquenique 3/2: pé 72–75 cm num quadro, depois cada pé 15–25 cm): idle_peso com mistura MISTURA_TROCA e a raiz
                    // levada junto, da raiz do assento até onde o idle põe o centro dos pés onde o levantar os deixou
                    if (cc && temRaizSentada)
                    {
                        float hs = m.Animator != null && m.Animator.isHuman ? m.Animator.humanScale : 1f;
                        var reserva = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs);
                        trocaDe = transform.position; raizDePe = AssentoNpc.RaizPelosPes(m, "idle_peso", yaw, basePos.y, reserva); temRaizDePe = true;
                        trocaPara = raizDePe; trocando = true; m.Tocar("idle_peso", AssentoNpc.MISTURA_TROCA);
                    }
                }
            }
            else if (seatPhase == "de_pe")
            {
                pesoSentado = 0f;
                m.Tocar("idle_peso", cc ? AssentoNpc.MISTURA_TROCA : 0.3f);   // 04/12/2026 (ep. 6): já é o idle da troca (mesmo clipe não reinicia)
                if (seatT > seatNext)
                {
                    seatPhase = "sentar"; seatT = 0f;
                    // 04/12/2026 (ep. 6, Mãe no piquenique 2: 1 quadro com o idle na raiz do assento, pé 67 cm, e 17–24 cm por pé depois): sentar com
                    // mistura e a raiz levada junto da raiz em pé até a do assento (a do assento é fixa: a cadeira manda)
                    if (cc && temRaizSentada) { trocaDe = transform.position; trocaPara = new Vector3(raizSentada.x, basePos.y, raizSentada.z); trocando = true; temRaizDePe = false; m.Tocar("cadeira_sentar", AssentoNpc.MISTURA_TROCA); }
                }
            }
            else
            {
                string cl = cc ? "cadeira_sentar" : "sentar"; float d = m.Duracao(cl);
                m.Tocar(cl, cc ? AssentoNpc.MISTURA_TROCA : 0.2f);   // 04/12/2026 (ep. 6): o mesmo clipe da troca (não reinicia)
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
                m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX));   /* 26/11 ANDAR_NPCS: teto do jogador (2,2; era 1,8). O piso FICA 0,08 (com o 0,6 do jogador quem anda a 0,45 m/s teria o pé a 1,3 m/s) */   // 25/11 (ordem do dono): era 0,6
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
            // sentado E nos clipes cadeira_sentar/cadeira_levantar (depois da 1ª medida): a altura é a da raiz + clipe, sem o ajuste dos pés ao chão —
            // era ele que, com o pé do clipe subindo no apoio da cadeira alta, puxava o corpo para dentro do tampo e arrastava o pé (Play sentarh3)
            bool noClipe = temRaizSentada && (seatPhase == "sentar" || seatPhase == "levantar");
            pes.suspenso = (sentado && real) || noClipe; pes.alturaPelaMalha = pes.suspenso;
            pes.limitarPunhos = seatPhase != "de_pe";   // punho ≤ 80° também nos clipes cadeira_sentar/cadeira_levantar (Play sentarh2: +82…+108°)
            if (sentarCongelado && !reconferido && sentado && real && Time.time >= tCongelou + 1f)
            {
                reconferido = true;
                CadeiraConferida.BordaD = !float.IsNaN(bordaPlanejada) ? bordaPlanejada : sentaNaBordaCadeira ? BORDA_QUADRIL : float.NaN;   // npcs5
                bool ok2 = CadeiraConferida.Resolver(cadeira, true, out var falta2, maoFunda, out float pelve2, out _);
                CadeiraConferida.BordaD = float.NaN;
                if (ok2 && (pelve2 < 0f || pelve2 > 8f)) { raizSentada = transform.position + falta2; SincronizarVisual(); }
                if (ok2) Debug.Log($"[Sentar] {name}: conferência 1 s depois: pelve {pelve2:F1} mm do tampo{(pelve2 < 0f || pelve2 > 8f ? " -> RECONGELADA (uma vez)" : " (fica)")}");
            }
            // 07/12/2026 (npcs3, medido no Play 07/12: sentados no cadeira_sentado com o osso do pé 226–377 mm acima do chão; Editor.log: "Pai no
            // piquenique 3: sola medida com o IK: 326 mm do chão -> alvo do tornozelo corrigido em -150 mm", "Mãe no piquenique 3: 288 mm -> -150 mm").
            // Conta (pernas do log: coxa 306/319, canela 267/276, sola 80/87 mm; tampo 450 mm): coxa na horizontal, a sola fica ~0,45 + 0,06 − canela −
            // sola = 147–163 mm no ar; a ponta do pé a 33° desce pé × sen 33° = 62–76 mm e a coxa caindo 13–19° (LEI: até COXA_CAI_MAX 25°) cobre o
            // resto — o pé ALCANÇA o chão: o assento não é alto, a correção é que falhava. Dois defeitos no bloco de cima: (1) a sola era medida ANTES
            // da raiz congelar, que ainda desce 63–253 mm ("moveu .../-253/..." no mesmo log) — a medida não vale para a pose final; (2) a correção ia
            // para o alvo do TORNOZELO (presa em 150 mm), mas o tornozelo é max(alvo, joelho − canela): com a coxa sem cair o bastante, a canela não
            // alcança e baixar o alvo não muda nada. Agora: UMA medida da sola com a raiz já congelada (1,5 s depois); o que sobrar no ar vira queda
            // da coxa (sen θ += sobra / coxa, até COXA_CAI_MAX — o joelho só abre, nunca passa de 140°); o que ficar abaixo do chão sobe o alvo do tornozelo.
            if (SOLA_DEPOIS_DA_RAIZ && sentarCongelado && pernaCalculada && !solaCorrigida && sentado && real && !longe && Time.time >= tCongelou + 1.5f)
            {
                solaCorrigida = true;
                var anS = model.Animator;
                var pxx = anS != null && anS.isHuman ? anS.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
                var cxx = anS != null && anS.isHuman ? anS.GetBoneTransform(HumanBodyBones.LeftUpperLeg) : null;
                var jxx = anS != null && anS.isHuman ? anS.GetBoneTransform(HumanBodyBones.LeftLowerLeg) : null;
                if (pxx != null && cxx != null && jxx != null && CadeiraConferida.MedirPerna(cadeira.raizVisual, out _, out _, out float hF3))
                {
                    float sola = PES_PELA_POSE ? pxx.position.y - hF3 - chaoPe[0] - resPe[0] : pxx.position.y - hF3 - pernaChao - pernaResiduo;   // > 0: no ar além do resíduo previsto; < 0: dentro do chão
                    float T = Vector3.Distance(cxx.position, jxx.position), th0 = pernaTheta;
                    if (!PES_PELA_POSE && sola > SOLA_TOL && T > 0.05f)   // npcs5: com a conta por quadro a coxa já cai o que precisa; aqui só o pé dentro do chão
                    {
                        float s0 = Mathf.Sin(pernaTheta * Mathf.Deg2Rad), s1 = Mathf.Min(Mathf.Sin(COXA_CAI_MAX * Mathf.Deg2Rad), s0 + sola / T);
                        pernaTheta = Mathf.Asin(s1) * Mathf.Rad2Deg;
                        float sobra = sola - (s1 - s0) * T; if (sobra > 0f) pernaResiduo += sobra;   // nem a coxa a 25° alcança: fica pendurado o resto, como gente
                    }
                    else if (sola < -SOLA_TOL) pernaSolaCorr = Mathf.Max(sola, -0.15f);   // negativo = o alvo do tornozelo SOBE
                    Debug.Log($"[Sentar] {name}: sola medida com a raiz congelada: {sola * 1000f:F0} mm além do resíduo -> coxa cai {th0:F0}° -> {pernaTheta:F0}°, resíduo {pernaResiduo * 1000f:F0} mm, alvo do tornozelo {-pernaSolaCorr * 1000f:F0} mm (uma vez)");
                }
            }
            if (sentarCongelado || !sentado || !real || !cadeiraFixada || cadeira.raizVisual == null) return;   // congelado: não mede nem mexe mais
            // 26/11/2026 (Play sentarh2: a medida era tirada antes de a pose assentar — pelve a −72…−127 mm na hora da medida e +26…+351 mm depois;
            // "junta a 221 mm do fundo da pelve" nas pernas): só mede com o sentado há SENTAR_ESPERA_V3 s, o clipe cadeira_sentado dominante
            // (peso ≥ 0,99 no mixer) e o quadril parado (< 2 mm por quadro) por 10 quadros seguidos. Pernas primeiro; a raiz, com a pose já com o IK.
            var hq = model.Animator != null && model.Animator.isHuman ? model.Animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            var hrel = hq != null ? hq.position - transform.position : Vector3.zero;
            quadrosParado = hq != null && (hrel - quadrilAnt).sqrMagnitude < 0.002f * 0.002f ? quadrosParado + 1 : 0; quadrilAnt = hrel;
            bool assentou = sentadoHa >= SENTAR_ESPERA_V3 && !longe && pes.Assentado && model.PesoDoClipe("cadeira_sentado") >= 0.99f && quadrosParado >= 10;
            if (!pernaCalculada && assentou) { CalcularPernas(cadeira); quadrosParado = 0; assentou = false; }   // uma vez; a raiz espera a pose assentar de novo com o IK
            bool naMalha = pernaCalculada && assentou;
            if (!naMalha && temRaizSentada) return;   // a estimativa já foi posta: espera a medida na malha
            if (naMalha && Time.time < sentarProx) return;
            if (naMalha)
            {
                // Biomecanica (limites da classe, espelhados): só congela com 0 junta fora
                int fora = JuntasFora(model.Animator, out string juntas);
                if (fora > 0) { sentarProx = Time.time + 1f; Debug.Log($"[Sentar] {name}: NÃO congela, {fora} junta(s) fora da Biomecanica: {juntas}"); return; }
                juntasLog = juntas;
                // 26/11 (Play sentarh3: a conta deu resíduo 0 e a sola ficou +20…+96 mm — o "osso do pé acima da sola" foi medido com o pé do clipe
                // inclinado, 160 mm nos adultos): com o IK já aplicado, a sola é medida na malha e o que sobrar do chão corrige o alvo do tornozelo UMA vez
                if (!SOLA_DEPOIS_DA_RAIZ && !solaCorrigida && CadeiraConferida.MedirPerna(cadeira.raizVisual, out _, out _, out float hF2))
                {
                    var pxx = model.Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    if (pxx != null)
                    {
                        pernaSolaCorr = Mathf.Clamp(pxx.position.y - hF2 - pernaChao - pernaResiduo, -0.05f, 0.15f); solaCorrigida = true; quadrosParado = 0;
                        Debug.Log($"[Sentar] {name}: sola medida com o IK: {(pxx.position.y - hF2 - pernaChao) * 1000f:F0} mm do chão -> alvo do tornozelo corrigido em {-pernaSolaCorr * 1000f:F0} mm (uma vez)");
                        return;   // espera a pose assentar de novo antes de medir a raiz
                    }
                }
            }
            CadeiraConferida.BordaD = pernaCalculada && !float.IsNaN(bordaPlanejada) ? bordaPlanejada : pernaCalculada && sentaNaBordaCadeira ? BORDA_QUADRIL : float.NaN;   // npcs5
            bool ok = CadeiraConferida.Resolver(cadeira, naMalha, out var falta, maoFunda, out float pelve, out _);
            CadeiraConferida.BordaD = float.NaN;
            if (!ok) return;
            raizSentada = transform.position + falta; temRaizSentada = true;
            if (naMalha)
            {
                sentarCongelado = true; sentarResolvido = true; SentarPelveMm = pelve; tCongelou = Time.time; reconferido = false;
                cotoveloFora = CadeiraConferida.NoBraco > 0 ? 0f : COTOVELO_FORA;   // antebraço no braço da cadeira: cotovelo junto do tronco, de uma vez
                Debug.Log($"[Sentar] {name}: RAIZ CONGELADA em {raizSentada.x:F3}/{raizSentada.y:F3}/{raizSentada.z:F3} (pelve estava a {pelve:F1} mm do tampo; moveu {falta.x * 1000f:F0}/{falta.y * 1000f:F0}/{falta.z * 1000f:F0} mm; no braço da cadeira {CadeiraConferida.NoBraco} vértices, cotovelo {cotoveloFora * 100f:F0} cm) | pés: coxa cai {pernaTheta:F0}°, ponta do pé {pernaPhi:F0}°, resíduo {pernaResiduo * 1000f:F0} mm | {juntasLog}");
            }
            SincronizarVisual();
        }

        /// <summary>Conta fechada dos pés ao chão (uma vez por corpo): ver sentar/v3_pes.py. Lê os ossos reais e três medidas da malha assada.</summary>
        void CalcularPernas(Objetos.ObjetoPreso cadeira)
        {
            if (cadeira.pivot == null) return;
            ignorarNoChao = cadeira.pivot;   // 07/12/2026 (npcs5): o raio do chão real não vale na própria cadeira
            temBordaDada = CadeiraConferida.BordaFrente(cadeira.pivot, out bordaDada);   // quina da frente do tampo, pela malha da cadeira
            CalcularPernas(cadeira.raizVisual, cadeira.pivot.position.y + cadeira.topoAssento, basePos.y, BORDA_QUADRIL);
            ignorarNoChao = null; temBordaDada = false;
            sentaNaBordaCadeira = sentaNaBorda;
        }

        bool pesNoBanco, sentaNaBordaCadeira; float pernaChao;
        /// <summary>Banco: quanto o corpo avança (m) até a beira para os pés alcançarem o chão (conta fechada em CalcularPernas); 0 fora do banco.</summary>
        public float FrenteParaOsPes { get; private set; }
        /// <summary>26/11/2026 (P04 SENTAR v3, banco): o AssentoNpc pede os pés ao chão de quem senta no banco — a mesma conta fechada da cadeira, com o
        /// tampo (y do mundo), o chão e a distância da junta do quadril à borda do próprio lugar. Uma vez por sentada.</summary>
        public void PesNoBanco(bool sentado, Transform raizVisual, float tampo, float chao, float borda)
        {
            if (usaClipesCadeira) return;   // morador da cadeira de plástico: o caminho é o dele
            if (!sentado) { pesNoBanco = false; pernaCalculada = false; FrenteParaOsPes = 0f; return; }
            pesNoBanco = true;
            // npcs6: a junta → quina SEM a ida à frente que já está nos ossos (o AssentoNpc mede com a pose do quadro anterior, já com pes.frente)
            if (!pernaCalculada) { bordaBase = borda + (Pes != null ? Mathf.Max(0f, Vector3.Dot(Pes.FrenteAplicada, Tri.Frente(yaw))) : 0f); CalcularPernas(raizVisual, tampo, chao, borda); }
        }

        void CalcularPernas(Transform raizVisual, float tampo, float chao, float borda)
        {
            var an = model.Animator; if (an == null || !an.isHuman) return;
            Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
                      px = an.GetBoneTransform(HumanBodyBones.LeftFoot), dx = an.GetBoneTransform(HumanBodyBones.LeftToes);
            if (cx == null || jx == null || px == null) return;
            if (!CadeiraConferida.MedirPerna(raizVisual, out float hp, out float rt, out float hF)) return;
            float T = Vector3.Distance(cx.position, jx.position), S = Vector3.Distance(jx.position, px.position), Lb = dx != null ? Vector3.Distance(px.position, dx.position) : 0f;
            // 07/12/2026 (npcs5): o chão é o REAL embaixo de cada joelho (onde o tornozelo vai parar), não o y da raiz/NavMesh/chegada
            MedirChaoDosPes(an, chao); chao = chaoPe[0];
            pernaChao = chao;
            // quina da frente do assento (mundo) e raio de baixo da coxa (malha): limite da queda da coxa a cada quadro (PesAoChao)
            if (temBordaDada) quina = bordaDada;
            else { var fq = Tri.Frente(yaw); quina = new Vector3(cx.position.x, tampo, cx.position.z) + fq * borda; }
            temQuina = true; quinaLogada = false; bordaAntes = borda;
            // npcs6 (log: "raio da coxa 197/203 mm" no Pai/Mãe do piquenique 2, "5 mm" no Morador sentado): fora de 0,5…1,6 × o padrão é roupa
            // pendurada ou pose ainda misturando, não a coxa — vale o padrão pelo comprimento
            float raioPadrao = RAIO_COXA_PADRAO * (T / 0.31f);
            if (!CadeiraConferida.RaioCoxa(an, out raioCoxa) || raioCoxa < 0.5f * raioPadrao || raioCoxa > 1.6f * raioPadrao) raioCoxa = raioPadrao;
            // 26/11 (Play sentarh4: sola ainda +29…+68 mm): o "osso do pé acima da sola" medido na malha do clipe sentado vinha com o pé em ponta
            // (160 mm nos adultos). Vale a altura do pé PLANO: a sola do calçado medida na pose de ligação pelo PesNoChaoNpc (ou 11 % da perna).
            hF = Pes != null && Pes.SolaCalcado > 0.02f ? Pes.SolaCalcado : 0.11f * (T + S);
            pernaHDedo = Pes != null && Pes.SolaCalcadoDedo > 0.005f ? Pes.SolaCalcadoDedo : 0.035f * (T + S);
            float falta = (tampo + hp - S) - (chao + hF);   // canela a prumo, pé plano
            pernaPhi = 0f; pernaTheta = 0f; sentaNaBorda = false;
            if (falta > 0f && Lb > 0.01f) { float sphi = Mathf.Min(Mathf.Sin(TORNOZELO_MAX * Mathf.Deg2Rad), falta / Lb); pernaPhi = Mathf.Asin(sphi) * Mathf.Rad2Deg; falta -= Lb * sphi; }
            if (falta > 0.0005f)
            {
                sentaNaBorda = true;
                // 26/11 (Play sentarh8, Morador 94: tampo 480 mm, perna 319+276 mm, resíduo 66 mm): no banco a coxa só caía o que a beira deixava
                // (6°, junta a ~285 mm da beira). Conta: a coxa precisa cair asin(falta/T); para isso a junta tem de ficar a (hp−rt)/tan(θ) da beira
                // (nunca menos que BORDA_QUADRIL: o bumbum continua no assento). O corpo avança a diferença — uma vez, pela mesma conta.
                FrenteParaOsPes = 0f;
                if (pesNoBanco)
                {
                    float thNec = Mathf.Min(Mathf.Asin(Mathf.Clamp01(falta / Mathf.Max(0.05f, T))) * Mathf.Rad2Deg, COXA_CAI_MAX);
                    if (thNec > 0.01f)
                    {
                        float bordaNec = Mathf.Max(BORDA_QUADRIL, (hp - rt) / Mathf.Tan(thNec * Mathf.Deg2Rad));
                        if (borda > bordaNec) { FrenteParaOsPes = borda - bordaNec; borda = bordaNec; }
                    }
                }
                float thMax = Mathf.Clamp(Mathf.Atan2(hp - rt, Mathf.Max(0.02f, borda)) * Mathf.Rad2Deg, 0f, COXA_CAI_MAX);
                float sth = Mathf.Min(Mathf.Sin(thMax * Mathf.Deg2Rad), falta / Mathf.Max(0.05f, T)); pernaTheta = Mathf.Asin(sth) * Mathf.Rad2Deg; falta -= T * sth;
            }
            pernaResiduo = Mathf.Max(0f, falta); pernaHF = hF; pernaLb = Lb; pernaCalculada = true; pernaSolaCorr = 0f; solaCorrigida = false;
            if (PES_PELA_POSE) PlanejarBeira(an, tampo, chao, hF, Lb, T, S);
            Debug.Log($"[Sentar] {name}: pernas: coxa {T * 1000f:F0} mm, canela {S * 1000f:F0} mm, pé {Lb * 1000f:F0} mm, osso do pé a {hF * 1000f:F0} mm da sola, junta a {hp * 1000f:F0} mm do fundo da pelve, coxa desce {rt * 1000f:F0} mm; tampo a {(tampo - chao) * 1000f:F0} mm -> ponta do pé {pernaPhi:F0}°, {(sentaNaBorda ? "NA BORDA, " : "")}coxa cai {pernaTheta:F0}°, resíduo {pernaResiduo * 1000f:F0} mm");
        }

        /// <summary>Sentado: cada pé vai ao chão pela conta única — a coxa cai pernaTheta, a canela fica a prumo (ou o joelho dobra mais se sobra perna)
        /// e a ponta do pé desce pernaPhi. IK de dois ossos, sem iteração. Com resíduo, o pé fica o resíduo acima do chão.</summary>
        System.Action<Animator> pesBancoDepois;
        /// <summary>07/12/2026 (npcs3): os pés ao chão do banco, chamados pelo PesNoChaoNpc com o quadril já no lugar final (ver pesSentadoDepois).</summary>
        void PesAoChaoBanco(Animator an)
        {
            if (an == null || !an.isHuman || !pesNoBanco || !pernaCalculada || model == null || an != model.Animator) return;
            PesAoChao(an);
        }

        // ---- 07/12/2026 (npcs5, medido no Play com a npcs3: sola 10–16 cm acima do chão real — piquenique 166–178 mm, banco 194–234 mm do osso do pé).
        // Duas causas no código: (1) o "chão" da conta e da IK não era o chão real: na cadeira, basePos.y (a raiz do morador, posta pelo NavMesh/cena);
        // no banco, o raio da chegada do AssentoNpc, que volta para a raiz (NavMesh: "10–18 cm acima do chão real", LugaresCidade) quando o 1º acerto
        // passa de 25 cm — o pé ia exatamente ao NavMesh; (2) o ângulo da coxa saía da conta de antes da pose final, com a "junta a X mm do fundo da
        // pelve" medida na malha (2–22 mm nos corpos pequenos contra 114–225 nos grandes, no mesmo log): coxa caindo de menos, a canela não alcança e o
        // tornozelo fica em max(alvo, joelho − canela). Agora: o chão é medido UMA vez embaixo de cada joelho (raio que ignora banco/mesa/lixeira, a
        // cadeira e o próprio corpo) e, a cada quadro, a ponta do pé e a coxa saem da altura REAL da junta do quadril naquele quadro (depois de tudo que
        // move o quadril): ponta ≤ TORNOZELO_MAX (33°), coxa ≤ COXA_CAI_MAX (25°); o que faltar depois disso é o resíduo (perna curta para o assento).
        /// <summary>Liga a conta dos pés pela pose de cada quadro e o chão real medido (false = a conta única de antes).</summary>
        public static bool PES_PELA_POSE = true;
        readonly float[] chaoPe = new float[2], phiPe = new float[2], resPe = new float[2]; Transform ignorarNoChao;
        /// <summary>Para a prova, por pé: chão real (y), ponta (°), coxa (°) e resíduo (m) do último quadro.</summary>
        public float ChaoPeE => chaoPe[0]; public float ChaoPeD => chaoPe[1];
        public float ResiduoPeE => resPe[0]; public float ResiduoPeD => resPe[1];
        readonly float[] thetaPe = new float[2];
        // 07/12/2026 (npcs5, LEI "nada entra em nada"): a coxa só cai até a face de baixo dela tocar a quina da frente do assento (≥ 0 mm acima dela)
        Vector3 bordaDada, quina; bool temBordaDada, temQuina, quinaLogada; float raioCoxa;
        /// <summary>m: raio de baixo da coxa quando a malha não dá a medida (coxa de 0,31 m; escala pelo comprimento).</summary>
        public static float RAIO_COXA_PADRAO = 0.06f;
        /// <summary>Para a prova, por pé: o limite da coxa pela quina (°) no último quadro.</summary>
        public float LimiteQuinaE => limQuina[0]; public float LimiteQuinaD => limQuina[1];
        readonly float[] limQuina = new float[2];
        float bordaAntes, bordaBase, bordaPlanejada = float.NaN;
        /// <summary>m: o centro do apoio da pelve (ApoioPelve) fica pelo menos isto ATRÁS da quina da frente — o peso continua sobre o assento.</summary>
        public static float APOIO_MIN = 0.02f;
        /// <summary>m de folga entre a face de baixo da coxa e a quina, na conta de quanto avançar.</summary>
        public static float FOLGA_QUINA = 0.002f;

        /// <summary>
        /// 07/12/2026 (npcs5): onde a perna NÃO alcança o chão com o recuo de agora (a coxa não pode cair sem entrar na quina), o corpo avança
        /// só o necessário para a junta do quadril passar da quina — sentado na beira, como gente em assento alto. Conta (plano da perna, coxa
        /// apoiada: junta a a = raio + FOLGA_QUINA acima do tampo): a queda necessária θn sai da falta depois da ponta (≤ 33°) e vale até
        /// COXA_CAI_MAX; com a quina e = (r − a·cos θn)/sen θn + FOLGA_QUINA ATRÁS da junta, a face de baixo da coxa fica ≥ 0 mm acima dela em
        /// toda a queda (d = a·cos θ + e·sen θ ≥ r). O avanço para quando o centro do apoio da pelve chegaria a APOIO_MIN da quina (a pelve
        /// não sai do tampo). Banco: FrenteParaOsPes (o AssentoNpc soma à frente); cadeira: bordaPlanejada (a JUNTA a essa distância da quina,
        /// negativa = à frente dela; CadeiraConferida.Resolver). Não alcança nem assim: o resto fica pendurado (resíduo, no log).
        /// </summary>
        void PlanejarBeira(Animator an, float tampo, float chao, float hF, float Lb, float T, float S)
        {
            bordaPlanejada = float.NaN;
            if (!usaClipesCadeira) FrenteParaOsPes = 0f;   // banco: quem decide o avanço é esta conta (a de antes usava a junta medida na malha)
            float a = raioCoxa + FOLGA_QUINA;
            // npcs6: tornozelo acima do chão com o pé plano e com a ponta a TORNOZELO_MAX do neutro (LEI), medidos na MALHA da sola com a canela a prumo
            AlturasDoPe(an, hF, Lb, out float hPlano, out float hPonta);
            float falta = (tampo + a - S) - (chao + hPlano);
            if (falta <= 0f) return;
            falta -= Mathf.Max(0f, hPonta - hPlano);
            if (falta <= 0f) return;                                                   // a ponta do pé já chega: fica onde está
            float thN = Mathf.Asin(Mathf.Min(Mathf.Sin(COXA_CAI_MAX * Mathf.Deg2Rad), falta / Mathf.Max(0.05f, T))) * Mathf.Rad2Deg;
            float xe0 = usaClipesCadeira ? (sentaNaBordaCadeira ? BORDA_QUADRIL : bordaAntes) : bordaBase;   // junta → quina (m, + = quina à frente); banco: sem a ida à frente
            if (LimiteQuinaPlano(xe0, a, T) >= thN - 0.01f) return;                   // com o recuo de agora a coxa já cai o que precisa
            float sn = Mathf.Sin(thN * Mathf.Deg2Rad);
            float e = Mathf.Max(0f, (raioCoxa - a * Mathf.Cos(thN * Mathf.Deg2Rad)) / Mathf.Max(1e-3f, sn)) + FOLGA_QUINA;   // quina ATRÁS da junta
            // a pelve continua apoiada: o centro do apoio (atrás da junta 'atras' m) fica ≥ APOIO_MIN atrás da quina -> e ≤ atras − APOIO_MIN
            if (CadeiraConferida.ApoioPelve(an, Tri.Frente(yaw), out float atras)) e = Mathf.Min(e, atras - APOIO_MIN);
            else e = Mathf.Min(e, 0f);
            float xeNovo = Mathf.Min(xe0, -e);                                         // nunca recua
            // 07/12/2026 (sessão 0f182f76, fotos no Play: corpo sentado À FRENTE do assento, no ar): a junta do quadril nunca passa de
            // AssentoNpc.QUADRIL_ATRAS_DA_BORDA atrás da quina — a pelve fica no tampo; a perna que não alcança fica pendurada (perna curta).
            xeNovo = Mathf.Max(xeNovo, Mathf.Min(xe0, AssentoNpc.QUADRIL_ATRAS_DA_BORDA));
            float lim = LimiteQuinaPlano(xeNovo, a, T);
            if (usaClipesCadeira) bordaPlanejada = xeNovo;
            else { FrenteParaOsPes = Mathf.Max(0f, xe0 - xeNovo); }
            Debug.Log($"[Sentar] {name}: na beira: junta {xe0 * 1000f:F0} -> {xeNovo * 1000f:F0} mm da quina (− = à frente), apoio da pelve {(float.IsNaN(atras) ? float.NaN : (atras + xeNovo) * 1000f):F0} mm atrás da quina, pé plano {hPlano * 1000f:F0} / na ponta {hPonta * 1000f:F0} mm do tornozelo à sola, coxa precisa {thN:F0}° e pode {lim:F0}°");
        }

        /// <summary>Maior queda da coxa (°) sem entrar na quina, com a quina a <paramref name="xe"/> à frente e <paramref name="a"/> abaixo da junta.</summary>
        float LimiteQuinaPlano(float xe, float a, float T)
        {
            float ok = -1f;
            for (float th = 0f; th <= COXA_CAI_MAX + 1e-3f; th += 0.25f)
            {
                float t = th * Mathf.Deg2Rad, c = Mathf.Cos(t), sn = Mathf.Sin(t);
                float s = xe * c + a * sn, dist = a * c - xe * sn;
                if (s >= 0f && s <= T && dist < raioCoxa) break;
                ok = th;
            }
            return Mathf.Max(0f, ok);
        }

        /// <summary>
        /// Maior queda da coxa (°, de 0,25 em 0,25 até COXA_CAI_MAX) com a face de baixo dela ≥ 0 mm acima da quina da frente do assento. No plano
        /// da perna (frente h, cima), com a quina a xe à frente e a abaixo da junta do quadril C e a coxa caindo θ (eixo (cos θ, −sen θ)):
        /// a quina fica ao longo da coxa em s = xe·cos θ + a·sen θ e afastada do eixo, na normal para baixo, d = a·cos θ − xe·sen θ. Com 0 ≤ s ≤ T
        /// (a quina embaixo da coxa) tem de valer d ≥ r (raio de baixo da coxa, medido na malha); fora disso a coxa não passa pela quina.
        /// </summary>
        float LimiteDaQuina(Vector3 C, Vector3 h, float T)
        {
            if (!temQuina) return COXA_CAI_MAX;
            var d = quina - C; float xe = Vector3.Dot(new Vector3(d.x, 0f, d.z), h), a = -d.y;
            return LimiteQuinaPlano(xe, a, T);
        }

        void MedirChaoDosPes(Animator an, float referencia)
        {
            for (int k = 0; k < 2; k++)
            {
                chaoPe[k] = referencia;
                var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); if (j == null) continue;
                var de = new Vector3(j.position.x, referencia + 0.35f, j.position.z); float falta = 1.2f;
                for (int n = 0; n < 6 && falta > 0f; n++)
                {
                    if (!Physics.Raycast(de, Vector3.down, out var h, falta, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) break;
                    var tr = h.collider.transform;
                    bool pula = tr.IsChildOf(transform) || (ignorarNoChao != null && tr.IsChildOf(ignorarNoChao)) || Avatares.PesNoChaoNpc.EhMovel(h.collider);
                    if (!pula)
                    {
                        if (h.point.y >= referencia - 0.5f && h.point.y <= referencia + 0.3f) chaoPe[k] = h.point.y;
                        break;
                    }
                    falta -= h.distance + 0.01f; de = h.point + Vector3.down * 0.01f;
                }
            }
            Debug.Log($"[Sentar] {name}: chão real embaixo dos joelhos {chaoPe[0]:F3}/{chaoPe[1]:F3} (referência {referencia:F3}: {(referencia - chaoPe[0]) * 1000f:F0}/{(referencia - chaoPe[1]) * 1000f:F0} mm acima)");
        }

        // ---- 07/12/2026 (npcs6, medido no Play com o npcs_sentados_0712.cs — vértice mais baixo da malha contra o chão real): piquenique Mãe 3 78 mm,
        // Pai 2 73 mm; o log [Sentar] dizia "sola 0 mm". Causa na conta: a "ponta do pé φ" girava a linha tornozelo→dedos para φ ABAIXO DA
        // HORIZONTAL; no pé plano essa linha já fica α = asen((h_pé − h_dedo)/pé) = 22–32° abaixo dela (Pai 3: asen((80 − 20)/114) = 32°), então
        // "33°" era o pé quase PLANO (1–11° de ponta de verdade) e o tornozelo ficava onde a conta punha o pé plano + pé·sen φ: a sola ficava
        // h_pé − h_dedo·cos φ ≈ 60–100 mm no ar — exatamente o medido. Agora a ponta é a da LEI (canela × pé − neutro do esqueleto, a mesma medida
        // do PesNoChaoNpc.LimitarTornozelos, ≤ TORNOZELO_MAX) e a sola é a da MALHA (PesNoChaoNpc.SolaMaisBaixa: os pontos do calçado pela conta da
        // pele), medida a cada tentativa: (1) coxa como está, canela a prumo, pé neutro -> folga g0; perna sobrando (g0 < 0): o tornozelo sobe
        // (o joelho dobra) até a sola encostar; (2) g0 > 0: ponta até TORNOZELO_MAX (secante em φ até a sola encostar); (3) ainda no ar: a coxa
        // cai até o limite da quina/COXA_CAI_MAX (secante em θ); o que sobrar é o resíduo (perna curta para o assento). Nunca abaixo do chão.
        // Parado e com a junta do quadril no mesmo lugar (< 2 mm), a solução do quadro anterior é reaplicada e só conferida.
        readonly float[] thPe = new float[2], phPe = new float[2], sobePe = new float[2]; readonly Vector3[] cxPe = new Vector3[2]; readonly bool[] temPe = new bool[2];
        /// <summary>m: folga da sola aceita sem refazer a conta; iterações da secante.</summary>
        public static float SOLA_ACEITA = 0.002f; public static int SOLA_ITER = 4;

        /// <summary>Gira só o pé no plano canela–pé até o ângulo canela × (tornozelo→dedos) ser neutro − φ (φ &gt; 0: ponta para baixo, LEI ≤ 35°).</summary>
        static void PorPonta(Transform px, Transform dx, Vector3 canela, float neutro, float phi)
        {
            var t = dx.position - px.position; if (t.sqrMagnitude < 1e-10f) return;
            float rel = Vector3.Angle(canela, t) - neutro;
            var eixo = Vector3.Cross(canela, t); if (eixo.sqrMagnitude < 1e-12f) return;
            var novo = Quaternion.AngleAxis(-phi - rel, eixo.normalized) * t;   // + abre o ângulo (ponta para cima)
            px.rotation = Quaternion.FromToRotation(t, novo) * px.rotation;
        }

        /// <summary>y da sola do pé k: malha (pontos do calçado) ou, sem ela, pelos ossos (pé − altura do pé, dedos − altura da ponta).</summary>
        float SolaDoPe(int k, Transform px, Transform dx)
        {
            var pz = Pes; float y = pz != null ? pz.SolaMaisBaixa(k) : float.NaN;
            if (!float.IsNaN(y)) return y;
            float yb = px.position.y - pernaHF; if (dx != null) yb = Mathf.Min(yb, dx.position.y - pernaHDedo);
            return yb;
        }

        /// <summary>Uma tentativa da perna k: coxa cai θ, canela a prumo (tornozelo sobe <paramref name="sobe"/>: o joelho dobra mais), ponta φ da LEI.
        /// Devolve a folga da sola ao chão real (m; &lt; 0 dentro dele).</summary>
        float PorPerna(int k, Transform cx, Transform jx, Transform px, Transform dx, Vector3 h, Vector3 lat, Vector3 fr, float T, float S, float neutro,
                       float theta, float phi, float sobe)
        {
            var v = Quaternion.AngleAxis(theta, lat) * h; if (v.y > 0f) v = Quaternion.AngleAxis(-theta, lat) * h;   // a coxa CAI
            var K = cx.position + v * T;
            IK.DoisOssos(cx, jx, px, new Vector3(K.x, K.y - S + sobe, K.z), K + fr * 0.3f + Vector3.up * 0.2f, 1f);
            if (dx != null && !float.IsNaN(neutro)) PorPonta(px, dx, px.position - jx.position, neutro, phi);
            return SolaDoPe(k, px, dx) - chaoPe[k];
        }

        /// <summary>Tornozelo → sola (m) com a canela a prumo: pé no neutro e pé com a ponta a TORNOZELO_MAX, pela malha da sola (pé esquerdo; a pose
        /// do pé é desfeita no fim). Sem malha/neutro: pé plano = <paramref name="hF"/> e a ponta pela linha tornozelo→dedos (α + φ abaixo da horizontal).</summary>
        void AlturasDoPe(Animator an, float hF, float Lb, out float hPlano, out float hPonta)
        {
            hPlano = hF; float hD = pernaHDedo > 0.005f ? pernaHDedo : 0.2f * hF;
            float al = Mathf.Asin(Mathf.Clamp((hF - hD) / Mathf.Max(0.02f, Lb), -1f, 1f)), f = TORNOZELO_MAX * Mathf.Deg2Rad;
            hPonta = Lb > 0.01f ? hD * Mathf.Cos(al + f) + Lb * Mathf.Sin(al + f) : hF;
            var px = an.GetBoneTransform(HumanBodyBones.LeftFoot); var dx = an.GetBoneTransform(HumanBodyBones.LeftToes); var pz = Pes;
            if (px == null || dx == null || pz == null) return;
            float neutro = pz.NeutroTornozelo(0); if (float.IsNaN(neutro)) return;
            var r0 = px.rotation;
            PorPonta(px, dx, Vector3.down, neutro, 0f); float y0 = pz.SolaMaisBaixa(0);
            PorPonta(px, dx, Vector3.down, neutro, TORNOZELO_MAX); float y1 = pz.SolaMaisBaixa(0);
            float yp = px.position.y; px.rotation = r0;
            if (float.IsNaN(y0) || float.IsNaN(y1)) return;
            hPlano = yp - y0; hPonta = yp - y1;
        }

        void PesAoChao(Animator an)
        {
            var fr = Tri.Frente(yaw); var lat = Vector3.Cross(Vector3.up, fr); float chao = pernaChao;
            for (int k = 0; k < 2; k++)
            {
                var cx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var jx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var px = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var dx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                if (cx == null || jx == null || px == null) continue;
                float T = Vector3.Distance(cx.position, jx.position), S = Vector3.Distance(jx.position, px.position);
                var h = jx.position - cx.position; h.y = 0f; h = h.sqrMagnitude > 1e-6f ? h.normalized : fr;
                if (PES_PELA_POSE)
                {
                    float lim = LimiteDaQuina(cx.position, h, T); limQuina[k] = lim;   // npcs5: a coxa não entra na quina da frente do assento
                    var pz = Pes; float neutro = pz != null ? pz.NeutroTornozelo(k) : float.NaN;
                    float pmax = float.IsNaN(neutro) || dx == null ? 0f : TORNOZELO_MAX;
                    float th = 0f, ph = 0f, sb = 0f, g;
                    if (temPe[k] && (cx.position - cxPe[k]).sqrMagnitude < 0.002f * 0.002f && thPe[k] <= lim + 0.01f)
                    {
                        g = PorPerna(k, cx, jx, px, dx, h, lat, fr, T, S, neutro, thPe[k], phPe[k], sobePe[k]);
                        bool limite = thPe[k] >= lim - 0.01f && phPe[k] >= pmax - 0.01f;
                        if (Mathf.Abs(g) <= SOLA_ACEITA || (limite && g > 0f && Mathf.Abs(g - resPe[k]) <= SOLA_ACEITA)) { resPe[k] = Mathf.Max(0f, g); continue; }
                    }
                    float g0 = PorPerna(k, cx, jx, px, dx, h, lat, fr, T, S, neutro, 0f, 0f, 0f); g = g0;
                    if (g0 > 0f && pmax > 0f)
                    {
                        float g1 = PorPerna(k, cx, jx, px, dx, h, lat, fr, T, S, neutro, 0f, pmax, 0f); ph = pmax; g = g1;
                        if (g1 <= 0f)
                        {
                            float a0 = 0f, ga = g0, a1 = pmax, gb = g1;   // secante em φ (a sola desce com a ponta)
                            for (int it = 0; it < SOLA_ITER; it++)
                            {
                                float p = Mathf.Clamp(a0 + (a1 - a0) * ga / Mathf.Max(1e-5f, ga - gb), 0f, pmax);
                                g = PorPerna(k, cx, jx, px, dx, h, lat, fr, T, S, neutro, 0f, p, 0f); ph = p;
                                if (Mathf.Abs(g) <= SOLA_ACEITA * 0.5f) break;
                                if (g > 0f) { a0 = p; ga = g; } else { a1 = p; gb = g; }
                            }
                        }
                    }
                    if (g > 0f && lim > 0.01f && T > 0.05f)
                    {
                        float t = Mathf.Min(lim, Mathf.Asin(Mathf.Clamp01(g / T)) * Mathf.Rad2Deg);   // secante em θ (a coxa cai, o joelho desce ~T·cos θ por rad)
                        for (int it = 0; it < SOLA_ITER && t > 0f; it++)
                        {
                            g = PorPerna(k, cx, jx, px, dx, h, lat, fr, T, S, neutro, t, ph, 0f); th = t;
                            if (Mathf.Abs(g) <= SOLA_ACEITA * 0.5f || (g > 0f && t >= lim - 0.01f)) break;
                            t = Mathf.Clamp(t + g / (T * Mathf.Cos(t * Mathf.Deg2Rad)) * Mathf.Rad2Deg, 0f, lim);
                        }
                    }
                    for (int it = 0; it < 3 && g < -0.0005f; it++) { sb = Mathf.Max(0f, sb - g + 0.0005f); g = PorPerna(k, cx, jx, px, dx, h, lat, fr, T, S, neutro, th, ph, sb); }   // nunca dentro do chão
                    thPe[k] = th; phPe[k] = ph; sobePe[k] = sb; cxPe[k] = cx.position; temPe[k] = true;
                    phiPe[k] = ph; thetaPe[k] = th; resPe[k] = Mathf.Max(0f, g);
                    if (k == 1 && !quinaLogada)
                    {
                        quinaLogada = true;
                        Debug.Log($"[Sentar] {name}: pés pela malha: coxa cai {thetaPe[0]:F0}°/{thetaPe[1]:F0}° (quina deixa {limQuina[0]:F0}°/{limQuina[1]:F0}°, raio da coxa {raioCoxa * 1000f:F0} mm), ponta {phiPe[0]:F0}°/{phiPe[1]:F0}° do neutro (LEI ≤ {TORNOZELO_MAX:F0}), tornozelo sobe {sobePe[0] * 1000f:F0}/{sobePe[1] * 1000f:F0} mm, sola da malha {resPe[0] * 1000f:F0}/{resPe[1] * 1000f:F0} mm acima do chão real {chaoPe[0]:F3}/{chaoPe[1]:F3}");
                    }
                    continue;
                }
                // conta única de antes (PES_PELA_POSE = false)
                float theta = pernaTheta, phi = pernaPhi, res = pernaResiduo;
                var v = Quaternion.AngleAxis(theta, lat) * h; if (v.y > 0f) v = Quaternion.AngleAxis(-theta, lat) * h;   // a coxa CAI
                var K = cx.position + v * T;
                float fi = phi * Mathf.Deg2Rad;
                float yA = chao + (phi < 1f ? pernaHF : pernaHDedo * Mathf.Cos(fi) + pernaLb * Mathf.Sin(fi)) + res - pernaSolaCorr;
                var A = new Vector3(K.x, Mathf.Max(yA, K.y - S), K.z);
                IK.DoisOssos(cx, jx, px, A, K + fr * 0.3f + Vector3.up * 0.2f, 1f);
                if (dx == null) continue;
                var t0 = dx.position - px.position; var th0 = new Vector3(t0.x, 0f, t0.z); th0 = th0.sqrMagnitude > 1e-6f ? th0.normalized : fr;
                var alvo = Quaternion.AngleAxis(phi, lat) * th0; if (alvo.y > 0f) alvo = Quaternion.AngleAxis(-phi, lat) * th0;   // a ponta DESCE
                if (t0.sqrMagnitude > 1e-8f) px.rotation = Quaternion.FromToRotation(t0, alvo) * px.rotation;
            }
        }

        /// <summary>Limites da classe Biomecanica (tools/animacao/biomecanica.py) espelhados, na pose que está nos ossos: joelho 0…140, cotovelo 0…145,
        /// punho ≤ 80, tornozelo (ponta para baixo) ≤ 35; o ombro (braço × tronco) vai só no texto. Devolve quantas estão fora e o texto com os ângulos.</summary>
        int JuntasFora(Animator an, out string txt)
        {
            txt = ""; if (an == null || !an.isHuman) return 0; int fora = 0; var sb = new System.Text.StringBuilder("juntas");
            var peito = an.GetBoneTransform(HumanBodyBones.Chest); var quadril = an.GetBoneTransform(HumanBodyBones.Hips);
            for (int k = 0; k < 2; k++)
            {
                string l = k == 0 ? "E" : "D";
                Transform cx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg), jx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg),
                          px = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                Transform oa = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm), ob = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm),
                          oc = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand), od = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                if (cx != null && jx != null && px != null) { float j = 180f - Vector3.Angle(cx.position - jx.position, px.position - jx.position); sb.Append($" joelho{l} {j:F0}"); if (j > JOELHO_MAX + 0.5f) fora++; }
                if (oa != null && ob != null && oc != null) { float c = 180f - Vector3.Angle(oa.position - ob.position, oc.position - ob.position); sb.Append($" cotovelo{l} {c:F0}"); if (c > COTOVELO_MAX + 0.5f) fora++; }
                if (ob != null && oc != null && od != null) { float p = Vector3.Angle(oc.position - ob.position, od.position - oc.position); sb.Append($" punho{l} {p:F0}"); if (p > PUNHO_LEI + 0.5f) fora++; }
                if (oa != null && ob != null && peito != null && quadril != null) { float o = Vector3.Angle(quadril.position - peito.position, ob.position - oa.position); sb.Append($" ombro{l} {o:F0}"); }
            }
            // npcs6: o tornozelo MEDIDO nos ossos (canela × pé − neutro; + = ponta para baixo), não o número da conta
            var pzj = Pes;
            for (int k = 0; k < 2; k++)
            {
                Transform jx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg), px = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot),
                          dx = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                float ne = pzj != null ? pzj.NeutroTornozelo(k) : float.NaN;
                if (jx == null || px == null || dx == null || float.IsNaN(ne)) { if (k == 0) { sb.Append($" tornozelo {pernaPhi:F0}"); if (pernaPhi > 35.5f) fora++; } continue; }
                float pt = -(Vector3.Angle(px.position - jx.position, dx.position - px.position) - ne);
                sb.Append($" tornozelo{(k == 0 ? "E" : "D")} {pt:F0}"); if (pt > 35.5f || pt < -20.5f) fora++;
            }
            txt = sb.ToString(); return fora;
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
            sentarCongelado = false; cotoveloFora = COTOVELO_FORA; pernaCalculada = false;   // corpo novo: a raiz fica onde está (vale como estimativa); pernas e raiz são medidas de novo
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
            if (usaClipesCadeira && pes != null && pes.suspenso && (seatPhase == null || seatPhase == "sentado") && model != null && model.Animator != null && model.Animator.isHuman)
            {
                if (pernaCalculada) PesAoChao(model.Animator);   // pés primeiro (a coxa cai), mãos depois (pousam na coxa já no lugar)
                MaosNasCoxas(model.Animator);
            }
            // 07/12/2026 (npcs3): banco — os pés vão ao chão DENTRO do PesNoChaoNpc (pesSentadoDepois), depois de a elevação e a frente do AssentoNpc
            // entrarem no quadril. Feito aqui (ordem 100) eles eram levantados junto com o quadril logo depois (subida 6–13 cm + ajuste congelado).
            var pz = Pes; if (pz != null) pz.pesSentadoDepois = !usaClipesCadeira && pesNoBanco && pernaCalculada ? (pesBancoDepois ??= PesAoChaoBanco) : null;
            foreach (var p in props) Objetos.AtualizarObjeto(p, this);
        }
    }
}
