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
        float pause, yielding, stuck, avoid, avoidSign = 1f, vy, speedNow, yaw, seatOffset, farAccum;
        bool grounded = true;
        string seatPhase;
        float seatT, seatNext;
        float sentadoHa;   // 03/11/2026: s na pose sentada assentada (medida da cadeira no Genies)
        float elevSuave;
        // 25/11/2026 (P04 patch 13b): correções conferidas no corpo REAL contra a cadeira (CadeiraConferida)
        float subidaConferida, frenteConferida, proxConferir; int conferencias; bool medidaAntes;   // 03/11/2026: elevação (m) do corpo na cadeira, indo ao valor medido sem tranco
        Avatares.PesNoChaoNpc pes;
        /// <summary>Recuo (m) do corpo em pé, à frente da cadeira (ciclo sentar/levantar).</summary>
        const float STAND = 0.42f;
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
                var p = basePos + Tri.Frente(yaw) * (seatOffset + frenteConferida);   // 25/11/2026 (P04 patch 13b): para o assento
                transform.position = p;
            }
            transform.rotation = Tri.Rot(yaw);
            foreach (var p in props) Objetos.SeguirPes(p, this);
        }

        float recuoEmPe = -1f;
        /// <summary>25/11/2026 (P04 FIX3): distância (m) do ponto de sentar até a borda da frente da cadeira + 0,15 m, medida uma vez na malha.</summary>
        float RecuoEmPe()
        {
            if (recuoEmPe >= 0f) return recuoEmPe;
            Objetos.ObjetoPreso cad = null; foreach (var p in props) if (p.prop == "banquinho") { cad = p; break; }
            if (cad == null || cad.pivot == null || !cad.medidaNoVisual) return STAND;
            float borda = 0f; var fr = Tri.Frente(yaw);
            foreach (var r in cad.pivot.GetComponentsInChildren<Renderer>()) { var b = r.bounds; for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, b.center.y, (i & 4) == 0 ? b.min.z : b.max.z); borda = Mathf.Max(borda, Vector3.Dot(c - basePos, fr)); } }
            recuoEmPe = Mathf.Clamp(borda + 0.15f, STAND, 1.0f); return recuoEmPe;
        }

        void AtualizarCadeira(float dt)
        {
            var m = model;
            if (seatPhase == null) { seatPhase = "sentado"; seatT = 0f; seatNext = 14f + Random.value * 10f; }
            seatT += dt;
            if (seatPhase == "sentado")
            {
                seatOffset = 0f;
                // no meio do tempo sentado, conversa um pouco (se tiver a animação)
                bool conversa = m.Tem("sentado_conversando") && seatT > seatNext * 0.3f && seatT < seatNext * 0.75f;
                m.Tocar(conversa ? "sentado_conversando" : "sentado", 0.5f);
                if (seatT > seatNext) { seatPhase = "levantar"; seatT = 0f; }
            }
            else if (seatPhase == "levantar")
            {
                float d = m.Duracao("levantar");
                m.Tocar("levantar", 0.2f);
                seatOffset = 0f;   // P04 FIX18: levanta NO LUGAR (era levado à borda durante o clipe, sem passo: deslize 0,3–0,75 m/s)
                if (seatT >= d) { seatPhase = "afastar"; seatT = 0f; }   // P04 FIX18
            }
            else if (seatPhase == "afastar")   // P04 FIX18: anda (clipe andar) do assento até a borda da frente
            {
                m.Tocar("andar", 0.15f);
                float alvo = Mathf.Max(STAND, RecuoEmPe()); seatOffset = Mathf.MoveTowards(seatOffset, alvo, 0.9f * dt);
                if (seatOffset >= alvo - 1e-3f) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; }
            }
            else if (seatPhase == "de_pe")
            {
                seatOffset = Mathf.Max(STAND, RecuoEmPe());   // 25/11/2026 (P04 FIX3): em pé, fora da cadeira (borda da frente + 0,15 m)
                m.Tocar("idle_peso", 0.3f);
                if (seatT > seatNext) { seatPhase = "sentar"; seatT = 0f; }
            }
            else
            {
                float d = m.Duracao("sentar");
                m.Tocar("sentar", 0.2f);
                seatOffset = Mathf.Max(STAND, RecuoEmPe()) * (1f - Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f))));   // P04 FIX11: sem salto do recuo para STAND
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
                MedirCadeiraSentado(dt, camDist > MEDIR_CADEIRA_DIST);
                ElevarNaCadeira(dt);
            }
            else if (speedNow > 0.15f)
            {
                string a = subidaNow > speedNow * 0.3f && m.Tem("escada") ? "escada" : info.andar;
                float natural = m.VelocidadeNatural(a) ?? 1.5f;
                m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, 0.6f, 1.8f));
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
        /// 03/11/2026 (cadeira afundando): sentado e assentado há <see cref="Objetos.AjusteCadeira.ESPERA_POSE"/> s, perto e visível,
        /// a cadeira é medida na malha do Genies (Objetos.AmostrarCadeira) e fica fixa.
        /// </summary>
        void MedirCadeiraSentado(float dt, bool far)
        {
            bool sentado = (seatPhase == null || seatPhase == "sentado") && model.Animacao != null && model.Animacao.StartsWith("sentado");
            sentadoHa = sentado ? sentadoHa + dt : 0f;
            if (far || sentadoHa < Objetos.AjusteCadeira.ESPERA_POSE) return;
            if (pes != null && !pes.Assentado) return;   // 11/11/2026: avatar recém-montado — a altura do corpo ainda não congelou
            foreach (var p in props)
            {
                if (p.prop != "banquinho" || p.medidaNoVisual || p.raizVisual == null) continue;
                bool visivel = false;
                foreach (var r in p.raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.isVisible) { visivel = true; break; }
                if (visivel) Objetos.AmostrarCadeira(p, this);
            }
        }

        /// <summary>
        /// 03/11/2026 (cadeira de brinquedo): a cadeira fica do tamanho real e o corpo sobe Objetos.ObjetoPreso.elevacao (medida na
        /// malha) para o bumbum apoiar no assento, com os pés pendurados (PesNoChaoNpc.suspenso). A elevação entra junto com o
        /// sentar e sai junto com o levantar (mesma curva do seatOffset), e um valor novo medido já sentado entra a ELEVAR_VEL m/s.
        /// </summary>
        void ElevarNaCadeira(float dt)
        {
            Objetos.ObjetoPreso cadeira = null;
            foreach (var p in props) if (p.prop == "banquinho") { cadeira = p; break; }
            if (cadeira == null) return;
            if (pes == null) { pes = GetComponent<Avatares.PesNoChaoNpc>(); if (pes == null) return; }
            bool poseSentada = model.Animacao != null && model.Animacao.StartsWith("sentado");
            // peso da elevação: 1 sentado, 0 em pé, e nas transições acompanha o recuo do corpo (seatOffset 0 → STAND)
            float w = seatPhase == null ? 1f : seatPhase == "sentado" ? 1f : seatPhase == "de_pe" || seatPhase == "afastar" ? 0f : 1f - Mathf.Clamp01(seatOffset / Mathf.Max(STAND, RecuoEmPe()));   // P04 FIX11
            // 11/11/2026 (item 4): antes da 1ª medida (elevação 0) o corpo ficava no chão com as coxas DENTRO do assento até a medida;
            // agora sobe já pela estimativa dos ossos, e a medida na malha corrige em seguida
            bool provisoria = !cadeira.medidaNoVisual && cadeira.elevacao <= 0f;
            float medida = provisoria ? ElevacaoProvisoria(cadeira, pes) : cadeira.elevacao;
            float alvo = seatPhase == null && !poseSentada ? 0f : Mathf.Max(0f, medida);
            if (provisoria && elevSuave < 1e-4f && (seatPhase == null || seatPhase == "sentado")) elevSuave = alvo;   // avatar acabou de aparecer sentado: sem subir à vista
            elevSuave = Mathf.MoveTowards(elevSuave, alvo, Mathf.Max(0.01f, Objetos.AjusteCadeira.ELEVAR_VEL) * dt);
            // 25/11/2026 (P04 patch 13b): sentado, o corpo real é conferido contra a cadeira (pelve no tampo 0…+8 mm, 0 vértice dentro);
            // a medida nova da cadeira (Objetos.MedirCadeira move a cadeira) zera as correções e a conferência recomeça
            if (cadeira.medidaNoVisual != medidaAntes) { medidaAntes = cadeira.medidaNoVisual; subidaConferida = 0f; frenteConferida = 0f; conferencias = 0; }
            if (w < 0.999f || !poseSentada) { if (subidaConferida != 0f || frenteConferida != 0f) { subidaConferida = 0f; frenteConferida = 0f; SincronizarVisual(); } conferencias = 0; }
            else if (Time.time >= proxConferir)   // 25/11/2026 (P04 FIX8): conferência sempre (sem teto de 8)
            {
                proxConferir = Time.time + 0.25f;
                if (CadeiraConferida.Conferir(cadeira, out float cs, out float cf, out int cd, out float cp))
                {
                    conferencias = Mathf.Abs(cs) < 1e-4f && cf <= 0f ? 8 : conferencias + 1;
                    subidaConferida = Mathf.Clamp(subidaConferida + cs, -0.15f, 0.30f); pes.alturaPelaMalha = true;   // P04 FIX8
                    float fAntes = frenteConferida; frenteConferida = Mathf.Clamp(frenteConferida + cf, 0f, 0.25f);
                    if (frenteConferida != fAntes) SincronizarVisual();
                    // 25/11/2026 (P04 FIX16): membro dentro da cadeira (registro: a altura está certa, entram coxa/mão/antebraço) -> o mesmo do banco:
                    // mão sobe pelo braço (IK, até 10 cm) e coxa sobe (até 25°, Biomecanica no PesNoChaoNpc.LevantarCoxas), um passo por conferência
                    if (CadeiraConferida.DentroMao > 0) for (int k = 0; k < 2; k++) pes.maoSobe[k] = Mathf.Min(0.10f, pes.maoSobe[k] + 0.02f);
                    if (CadeiraConferida.DentroPerna > 0) pes.coxaAlto = Mathf.Min(25f, pes.coxaAlto + 5f);
                    if (Objetos.AjusteCadeira.LOG) Debug.Log($"[Cadeira] {name}: conferida {conferencias}: pelve {cp:F1} mm, {cd} vértices dentro -> sobe {subidaConferida * 100f:F1} cm, frente {frenteConferida * 100f:F0} cm");
                }
            }
            if (w < 0.999f || !poseSentada) { pes.alturaPelaMalha = false; pes.coxaAlto = 0f; pes.maoSobe[0] = pes.maoSobe[1] = 0f; }   // P04 FIX8 + FIX16
            pes.elevacao = w * (elevSuave + subidaConferida);
            // pés soltos só assentado de vez; no sentar/levantar eles seguem o chão (e sobem/descem com a elevação misturada)
            pes.suspenso = (seatPhase == null && poseSentada) || seatPhase == "sentado";
        }

        /// <summary>
        /// 11/11/2026 (item 4): elevação (m) provisória até a 1ª medida da cadeira na malha do Genies: quadril (já com os pés no chão,
        /// sem a elevação aplicada) até topo do assento + QUADRIL_SOBRE_ASSENTO × perna. 0 sem avatar visível ou fora da pose sentada.
        /// </summary>
        float ElevacaoProvisoria(Objetos.ObjetoPreso cadeira, Avatares.PesNoChaoNpc pes)
        {
            if (cadeira.raizVisual == null || cadeira.pivot == null || cadeira.topoAssento <= 0f) return 0f;
            var an = cadeira.raizVisual.GetComponentInChildren<Animator>();
            if (an == null || !an.isHuman) return 0f;
            Transform q = an.GetBoneTransform(HumanBodyBones.Hips), c = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                      j = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), p = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (q == null || c == null || j == null || p == null) return 0f;
            float perna = Vector3.Distance(c.position, j.position) + Vector3.Distance(j.position, p.position);
            float quadril = q.position.y - pes.ElevacaoAplicada - cadeira.pivot.position.y;
            return Mathf.Clamp(cadeira.topoAssento + Objetos.AjusteCadeira.QUADRIL_SOBRE_ASSENTO * perna - quadril, 0f, 0.4f);
        }

        /// <summary>Lata e celular passam para a mão do avatar visível (Genies), atualizados depois da cópia de pose.</summary>
        public void UsarVisual(Transform raizVisual)
        {
            if (raizVisual == null) return;
            foreach (var p in props) Objetos.CadeiraNoVisual(p, raizVisual);   // 03/11/2026: cadeira medida de novo no Genies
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
                if (p.prop == "banquinho") { p.raizVisual = null; p.medidaNoVisual = false; p.amostra = null; }
            }
        }

        /// <summary>Objetos na mão acompanham a pose já animada deste quadro.</summary>
        void LateUpdate()
        {
            foreach (var p in props) Objetos.AtualizarObjeto(p, this);
        }
    }
}
