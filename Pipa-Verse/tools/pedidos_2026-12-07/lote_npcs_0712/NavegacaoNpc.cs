using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// Navegação dos moradores pedestres (08/10/2026, design/gdd/npcs-reelo-city.md §3.4 — Eduardo: "estão atravessando objetos,
    /// passando por cima das bikes em vez de desviar"). O morador anda pelo NavMesh dos bairros com um NavMeshAgent (raio 0,3 m,
    /// desvio entre pessoas e de obstáculos; bikes/carros parados recortam o NavMesh — <see cref="ObstaculosNpc"/>), passando pelos
    /// pontos da rota dele (volta de quarteirão pela calçada). Gira para onde anda, a caminhada toca na velocidade real (o pé não
    /// escorrega) e para nos pontos de parada da rota com a espera dele. O movimento antigo do Morador (linha reta até o ponto) fica
    /// desligado (rotaPropria). Apanhando/revidando, a navegação se afasta e volta de onde o corpo ficou.
    /// </summary>
    [RequireComponent(typeof(Morador))]
    public class NavegacaoNpc : MonoBehaviour
    {
        public const float RAIO = 0.3f;
        Morador m; Personagem p; NavMeshAgent ag; ReacaoNpc reacao; RevideNpc revide; CharacterController cc;
        List<Vector3> rota; int alvo; float espera, velocidade, yaw;
        readonly System.Random rnd = new System.Random();

        public bool Ativa => ag != null && ag.enabled;
        bool pausado; Vector3? fuga;

        // ---------------- travessia (11/11/2026, item 8 — Eduardo: "atravessam a rua fora da faixa e são atropelados toda hora")
        /// <summary>Área do NavMesh dos bairros onde o carro anda (Editor/NavMeshBairros): o pedestre não pisa.</summary>
        public const int AREA_RUA = 3;
        /// <summary>Área de travessia (faixa em cada braço de cruzamento): o único lugar onde o pedestre cruza a pista.</summary>
        public const int AREA_FAIXA = 4;
        /// <summary>O que o pedestre anda: tudo menos a pista (calçada, praça, faixa). Fugindo ele pode cruzar em qualquer lugar.</summary>
        public static int MascaraPedestre => NavMesh.AllAreas & ~(1 << AREA_RUA);
        /// <summary>Freada (m/s²) com que o motorista dá passagem na faixa e folga (m) antes dela — a mesma conta dos dois lados:
        /// o pedestre só espera o carro que NÃO consegue parar assim; o motorista para para quem está na faixa se consegue.</summary>
        public const float FREIO_CEDER = 2.5f, FOLGA_CEDER = 4f;
        /// <summary>O carro a <paramref name="dist"/> m andando a <paramref name="v"/> m/s ainda para antes da faixa com freada tranquila?</summary>
        public static bool CarroPodeCeder(float v, float dist) => v * v / (2f * FREIO_CEDER) < dist - FOLGA_CEDER;
        /// <summary>Esperando na beira da faixa ou atravessando (o motorista cede).</summary>
        public bool NaTravessia => naBeira || atravessando;
        /// <summary>Para teste: travessias começadas, tempo somado esperando na beira.</summary>
        public static int Travessias; public static float EsperaSomada;
        bool naBeira, atravessando, liberado; float tBeira, esperaMin, proxTrav, tNaPista; Vector3 pontoTrav, eixoTrav;
        static readonly List<Motorista> vizCarros = new List<Motorista>(32);
        static readonly Dictionary<int, bool> pistaPorColisor = new Dictionary<int, bool>();

        /// <summary>O chão em <paramref name="p"/> é pista (asfalto onde o carro anda)? Mesma regra de nome do PovoarCidade.</summary>
        public static bool NaPista(Vector3 p)
        {
            if (!Physics.Raycast(p + Vector3.up * 0.8f, Vector3.down, out var h, 2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            int id = h.collider.GetInstanceID();
            if (pistaPorColisor.TryGetValue(id, out var r)) return r;
            var n = h.collider.name.ToLowerInvariant();
            r = !(n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda") || n.Contains("arvore") || n.Contains("tracejado")) &&
                (n.StartsWith("rua") || n.Contains("asfalt") || n.Contains("avenida") || n.Contains("estrada") || n.Contains("sarjeta"));
            pistaPorColisor[id] = r;
            return r;
        }

        /// <summary>Vem carro que não para antes da travessia que começa em <paramref name="ini"/> e segue por <paramref name="eixo"/>?</summary>
        static bool CarroVindo(Vector3 ini, Vector3 eixo)
        {
            var tr = TrafegoCidade.Instancia; if (tr == null) return false;
            tr.Vizinhos(ini, vizCarros);
            foreach (var mo in vizCarros)
            {
                if (mo == null || !mo.isActiveAndEnabled) continue;
                // o caminho do carro corta a travessia em algum ponto dela (a pista inteira, até ~12 m da beira)?
                for (int k = 0; k <= 4; k++)
                {
                    var q = ini + eixo * (k * 3f); var d = q - mo.pos; d.y = 0f;
                    float fr = Vector3.Dot(d, mo.frenteV), la = Mathf.Abs(Vector3.Dot(d, mo.direitaV));
                    if (la > 2.6f || fr < -mo.MeioComprimento - 0.5f || fr > 70f) continue;
                    if (fr < mo.MeioComprimento + 1.5f) return true;                     // carro em cima da travessia
                    if (mo.v > 0.5f && !CarroPodeCeder(mo.v, fr - mo.MeioComprimento)) return true;   // não para a tempo
                }
            }
            return false;
        }

        void OlharTravessia(Vector3? alvo)
        {
            var vida = GetComponent<VidaNpc>();
            if (vida != null && vida.enabled) vida.olharPadrao = alvo; else if (p != null) p.alvoOlhar = alvo;
        }

        /// <summary>
        /// Antes de pisar na pista (a 1,1 m da beira, para onde anda) o pedestre para, olha para os dois lados e só vai quando nenhum
        /// carro que não consegue parar está vindo (no máximo 30 s). Só cruza pela travessia (NavMesh: a pista é área proibida
        /// para ele). Devolve true enquanto espera na beira.
        /// </summary>
        bool Travessia(float dt)
        {
            var pos = transform.position;
            if (Time.time >= proxTrav)
            {
                proxTrav = Time.time + 0.2f;
                bool aquiPista = NaPista(pos);
                if (atravessando) { if (aquiPista) tNaPista = Time.time; else if (Time.time - tNaPista > 1.2f) atravessando = false; }
                else if (!naBeira && !aquiPista && ag.velocity.sqrMagnitude > 0.04f)
                {
                    var dir = ag.steeringTarget - pos; dir.y = 0f;
                    if (dir.sqrMagnitude < 0.01f) dir = ag.velocity;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.01f)
                    {
                        dir.Normalize();
                        var q = pos + dir * 1.1f;
                        if (NaPista(q)) { naBeira = true; tBeira = 0f; pontoTrav = q; eixoTrav = dir; esperaMin = 0.8f + (float)rnd.NextDouble() * 1.0f; liberado = false; Travessias++; }
                    }
                }
                if (naBeira) liberado = (tBeira >= esperaMin && !CarroVindo(pontoTrav, eixoTrav)) || tBeira > 30f;
            }
            if (!naBeira) return false;
            tBeira += dt; EsperaSomada += dt;
            if (liberado)
            {
                naBeira = false; atravessando = true; tNaPista = Time.time;
                ag.isStopped = false; OlharTravessia(null);
                return false;
            }
            PararAgente();
            // olha para um lado e para o outro da rua (de onde vêm os carros), como gente
            var lado = Vector3.Cross(Vector3.up, eixoTrav);
            float s = Mathf.Repeat(tBeira, 2.4f) < 1.2f ? 1f : -1f;
            OlharTravessia(pontoTrav + eixoTrav * 3f + lado * (9f * s) + Vector3.up * 1.2f);
            AnimarPelaVelocidade(m.info, dt);
            m.Reposicionar(transform.position, yaw);
            return true;
        }

        /// <summary>Volta à máscara de pedestre (depois de fugir): só quando já saiu da pista, senão primeiro vai à calçada mais perto.</summary>
        void VoltarMascara()
        {
            if (ag.areaMask == MascaraPedestre) return;
            if (NavMesh.SamplePosition(transform.position, out var h, 0.6f, NavMesh.AllAreas) && (h.mask & (1 << AREA_RUA)) != 0)
            {
                if (NavMesh.SamplePosition(transform.position, out var c, 12f, MascaraPedestre)) ag.SetDestination(c.position);
                return;
            }
            ag.areaMask = MascaraPedestre;
            if (ag.isOnNavMesh) ag.SetDestination(destino ?? rota[alvo]);
        }

        /// <summary>Para no lugar (conversa com o jogador): quem vira o corpo é a VidaNpc.</summary>
        public void Pausar(bool v) { pausado = v; if (ag != null && ag.enabled && ag.isOnNavMesh) { if (v) PararAgente(); else ag.isStopped = false; } }

        // 02/12/2026 (lote 01/12, item 06 — Eduardo: "npc andando sem animaçao so flutuando"): parar é parar — junto com o isStopped a
        // velocidade vai a zero (antes a raiz seguia por inércia, freando a 3,5 m/s², com a pose parada já tocando: deslizava).
        void PararAgente() { ag.isStopped = true; ag.velocity = Vector3.zero; }

        // 02/12/2026 (item 06): a animação segue a velocidade REAL do corpo em TODOS os ramos (beira da pista, pausado, esperando o grupo,
        // espera, chegou e andando), como no jogador. Histerese: vai para a espera só depois de 0,3 s abaixo de 0,15 m/s e volta ao andar
        // acima de 0,25 m/s — antes cada ramo tocava a espera fixa e o acompanhante da dupla trocava de clipe a cada 0,2 s (o andar
        // recomeçava do quadro 0 e ele ia de pé, flutuando). Medida reaplicável: tools/ue/rs/lote0112_06_medir.cs.
        // 02/12/2026 (porte b20): junto com a correção b20 de 01/12 (bug 7, "ninguém desliza", vinda da cópia PipaVerse-Web) — a
        // velocidade que decide é max(agente, deslocamento REAL do corpo, VelocidadeReal): parado mas empurrado pelo desvio dos outros
        // agentes, o agente diz ~0 e o corpo sai do lugar; aí as pernas andam no ritmo do corpo. Uma lógica só (este método): o
        // TocarParado da b20 virou este mesmo caminho (com a histerese do item 06).
        bool andandoAnim; int nDevagar;   // 04/12/2026: quadros (era tDevagar em segundos)
        void AnimarPelaVelocidade(MoradorInfo info, float dt)
        {
            var v = ag.velocity; v.y = 0f; float vel = Mathf.Max(v.magnitude, vReal);
            // 04/12/2026 (item 4 do avaliador): sai do andar depois de QUADROS_PARA quadros seguidos abaixo de 0,15 m/s (era 0,3 s: com o
            // piso 0,08 do ritmo o pé ainda andava 0,08 × 0,88 × 0,3 ≈ 2 cm com o corpo parado, e com a vReal suavizada 0,13 m a mais)
            if (andandoAnim) { if (vel < 0.10f) { if (++nDevagar >= PipaVerse.Demo.PersonagemMovel.QUADROS_PARA) andandoAnim = false; } else nDevagar = 0; }
            // 04/12/2026 (N2): entra a 0,15 m/s (VEL_ANDA, o mesmo de todos; era 0,25: entre 0,15 e 0,25 o corpo andava na espera) e
            // sai abaixo de 0,10 (histerese de 0,05 m/s; a 0,10 o andar_natural toca a 0,10 / (0,88 × escala) ≈ 0,11–0,14, acima do piso 0,08)
            else if (vel > PipaVerse.Demo.PersonagemMovel.VEL_ANDA) { andandoAnim = true; nDevagar = 0; }
            if (p == null) return;
            if (andandoAnim) TocarAndar(info, vel);
            else p.Tocar(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : "idle_peso", 0.4f);
        }

        // ---------------- 01/12/2026 (bug 7, ninguém desliza; b20, trazido da PipaVerse-Web em 02/12): o deslocamento de verdade do corpo
        float vReal, vQuadroAnt, proxDiag; Vector3 posAnt; bool temPosAnt;
        /// <summary>Velocidade horizontal real do corpo (m/s): menor de dois quadros seguidos (um Warp de 1 quadro não conta), suavizada.</summary>
        public float VelocidadeReal => vReal;
        void OnEnable() { temPosAnt = false; vReal = 0f; vQuadroAnt = 0f; if (TryGetComponent<Personagem>(out var pg)) pg.NovoDono(); }   // 04/12/2026 (N5): dono novo para a guarda
        void MedirVelocidadeReal(float dt)
        {
            var pos = transform.position;
            if (!temPosAnt || dt <= 1e-5f) { posAnt = pos; temPosAnt = true; return; }
            var d = pos - posAnt; d.y = 0f; posAnt = pos;
            float vq = d.magnitude / dt;
            if (vq > 12f) vq = 0f;
            float filtrada = Mathf.Min(vq, vQuadroAnt);
            vQuadroAnt = vq;
            // 04/12/2026 (item 4): sem a suavização exponencial (0,1 s): o ritmo é o deslocamento real do quadro (menor de 2 quadros)
            vReal = filtrada;
            if (vReal < 0.01f) vReal = 0f;
        }

        /// <summary>01/12/2026: velocidade (m/s) acima da qual quem foge troca o andar pelo correr — limite fixo × escala do corpo, independente
        /// da velocidade natural do clipe de andar (que muda com o andar dos NPCs). Era "natural do andar + 0,5" (≈3,1 m/s com o andar_jogador).
        /// Usado também pelo CorpoNpcBasquete.</summary>
        public static float CORRER_ACIMA = 2.8f;
        /// <summary>04/12/2026 (ep. 6, ninguém desliza): giro máximo (°/s) com o corpo parado (&lt; 0,15 m/s). Pés a 0,23–0,31 m do eixo: 0,25 m/s ÷ 0,31 m = 46°/s.</summary>
        public static float GIRO_PARADO_GRAUS = 45f;
        float LimiteCorrer => CORRER_ACIMA * (p != null && p.Animator != null ? p.Animator.transform.lossyScale.y : 1f);

        /// <summary>Toca o andar da ficha no ritmo de <paramref name="vel"/> m/s.</summary>
        void TocarAndar(MoradorInfo info, float vel)
        {
            string a = info != null && !string.IsNullOrEmpty(info.andar) ? info.andar : "andar";
            // 04/12/2026: caminho único do Personagem (escolha andar_natural/andar_jogador pela mesma velocidade do ritmo; correr com histerese
            // a partir de max(LimiteCorrer, 0,6 × v_nat_correr), que a caminhada comum, ≤ 1,9 m/s, nunca alcança)
            p.TocarLocomocao(vel, 0f, a, "correr", LimiteCorrer, 0.3f, 0.25f);   /* 26/11 ANDAR_NPCS: teto do jogador (2,2; era 1,6). O piso FICA 0,08 (com o 0,6 do jogador quem anda a 0,45 m/s teria o pé a 1,3 m/s) */   // 25/11 (ordem do dono): era 0,5
        }

        /// <summary>01/12/2026: diagnóstico do deslize (PersonagemMovel.DIAG_DESLIZE, desligado por padrão), 1 linha por segundo perto da câmera.</summary>
        void Diagnostico(string estado)
        {
            if (!PipaVerse.Demo.PersonagemMovel.DIAG_DESLIZE || Time.time < proxDiag) return;
            proxDiag = Time.time + 1f;
            var cam = Camera.main; float r = PipaVerse.Demo.PersonagemMovel.DIAG_RAIO;
            if (cam != null && (cam.transform.position - transform.position).sqrMagnitude > r * r) return;
            var v = ag != null && ag.enabled ? ag.velocity : Vector3.zero; v.y = 0f;
            string real = p != null ? p.ClipeReal : null;
            bool clipeAnda = real != null && (real.StartsWith("andar") || real.StartsWith("correr"));
            bool desliza = vReal > PipaVerse.Demo.PersonagemMovel.VEL_ANDA && !clipeAnda;
            Debug.Log($"[DESLIZE]{(desliza ? " DESLIZANDO" : "")} {name} (pedestre): vReal={vReal:0.00} vAgente={v.magnitude:0.00} clipe={(p != null ? p.Animacao : null)}/{real} estado={estado} " +
                      $"parado={(ag != null && ag.enabled && ag.isOnNavMesh && ag.isStopped)}");
        }

        /// <summary>Corre até <paramref name="alvo"/> (fugindo); null volta à rota.</summary>
        public void Fugir(Vector3? alvo)
        {
            fuga = alvo;
            if (ag == null || !ag.enabled || !ag.isOnNavMesh) return;
            ag.isStopped = false;
            // 11/11/2026: fugindo corre por onde der (cruza a pista); ao voltar à rota, a máscara de pedestre volta (VoltarMascara)
            if (alvo.HasValue) { ag.areaMask = NavMesh.AllAreas; naBeira = false; ag.speed = Mathf.Max(p != null ? p.LimiarCorrer(LimiteCorrer) + 0.1f : 3.2f, velocidade * 2.4f); ag.SetDestination(alvo.Value); }
            // 04/12/2026 (N1): quem foge vai pelo menos 0,1 m/s acima da ENTRADA no correr deste corpo (LimitesCorrer: adulto 4,12 → 4,22;
            // criança 0,83: 3,6 → 3,7). Com 3,2 fixo o adulto fugia abaixo da entrada (3,72…4,12) e ficava no andar_jogador a 1,23–1,58×
            else { ag.speed = velocidade; ag.SetDestination(rota[alvo_]); }
        }
        int alvo_ => alvo;

        // ---------------- agenda (AgendaNpc): ir até um lugar e parar; suspender (sentado no banco, dentro de casa)
        Vector3? destino; bool suspensa;
        /// <summary>A agenda cuida da animação quando parado (sentado, olhando vitrine…).</summary>
        public bool AgendaAnima;
        public Vector3 Velocidade => ag != null && ag.enabled ? ag.velocity : Vector3.zero;

        // ---------------- grupo (GrupoNpc, 09/10/2026)
        bool esperaGrupo;
        /// <summary>Velocidade de caminhada da ficha/rota (m/s).</summary>
        public float VelocidadeBase { get; private set; }
        /// <summary>Muda a velocidade de caminhada (grupo anda mais devagar; o acompanhante acerta o passo).</summary>
        public void DefinirVelocidade(float v) { velocidade = v; if (ag != null && ag.enabled && fuga == null) ag.speed = v; }
        /// <summary>O líder espera o acompanhante (parado, sem mexer na pausa de conversa da VidaNpc).</summary>
        public void Esperar(bool v)
        {
            if (esperaGrupo == v) return;
            esperaGrupo = v;
            if (!v && ag != null && ag.enabled && ag.isOnNavMesh && !pausado && espera <= 0f) ag.isStopped = false;
        }
        public bool Esperando => esperaGrupo;
        /// <summary>Para onde virar quando parado (acompanhante olha a mesma vitrine / o amigo sentado).</summary>
        public float? OlharParado;
        /// <summary>02/12/2026 (item 06): o acompanhante do GrupoNpc segue um alvo que anda com o líder — enquanto o líder anda ele não
        /// entra no "chegou" da agenda (parava e voltava a andar a cada 0,2 s); a velocidade do GrupoNpc faz o encaixe.</summary>
        public bool Seguindo;

        /// <summary>Anda até <paramref name="alvoPos"/> e para lá; null volta à volta de quarteirão.</summary>
        float folgaChegada = 0.2f;
        /// <summary>26/11/2026 (P04 SENTAR v3): vai até <paramref name="alvoPos"/> e para a <paramref name="parar"/> m dele (o normal é 0,25 m, com "chegou" a 0,45 m):
        /// para sentar no banco pelos clipes de cadeira o corpo tem de parar onde o clipe começa.</summary>
        public void IrParaExato(Vector3 alvoPos, float parar)
        {
            IrPara(alvoPos); folgaChegada = 0.02f;
            if (ag != null) ag.stoppingDistance = Mathf.Max(0.01f, parar);
        }

        public void IrPara(Vector3? alvoPos)
        {
            destino = alvoPos;
            folgaChegada = 0.2f; if (ag != null) ag.stoppingDistance = 0.25f;   // v3: o destino comum volta à parada de sempre
            if (ag == null || !ag.enabled || !ag.isOnNavMesh) return;
            ag.isStopped = false; ag.speed = velocidade;
            ag.SetDestination(alvoPos ?? rota[alvo]);
        }

        /// <summary>Chegou no destino da agenda.</summary>
        public bool Chegou => destino.HasValue && ag != null && ag.enabled && ag.isOnNavMesh && !ag.pathPending && ag.pathStatus == NavMeshPathStatus.PathComplete && ag.remainingDistance <= ag.stoppingDistance + folgaChegada;
        /// <summary>O destino não tem caminho (bloqueado).</summary>
        /// 11/11/2026: caminho parcial também (o lugar fica do outro lado de uma pista sem travessia: antes ele "chegava" no fim do
        /// pedaço, longe do lugar, e ficava ali como se tivesse chegado).
        public bool SemCaminho => destino.HasValue && ag != null && ag.enabled && !ag.pathPending &&
                                  (ag.pathStatus == NavMeshPathStatus.PathInvalid || (ag.pathStatus == NavMeshPathStatus.PathPartial && ag.remainingDistance < 1.5f));

        /// <summary>Tira o agente (sentado/escondido: a agenda põe o corpo onde precisa) e devolve no NavMesh depois.</summary>
        public void Suspender(bool v)
        {
            suspensa = v;
            if (ag == null) return;
            Colisor(!v);
            if (v) { if (ag.enabled) ag.enabled = false; }
            else
            {
                ag.enabled = true; ag.areaMask = MascaraPedestre; naBeira = atravessando = false;
                if (NavMesh.SamplePosition(transform.position, out var h, 2f, MascaraPedestre)) ag.Warp(h.position);
                yaw = Tri.YawDe(transform);
                if (ag.isOnNavMesh) ag.SetDestination(destino ?? rota[alvo]);
            }
        }

        /// <summary>Liga a navegação na rota (pontos na calçada). Devolve false se não houver NavMesh perto.</summary>
        public bool Iniciar(List<Vector3> pontos, float vel)
        {
            m = GetComponent<Morador>(); p = GetComponent<Personagem>(); reacao = GetComponent<ReacaoNpc>(); cc = GetComponent<CharacterController>();
            if (pontos == null || pontos.Count < 2) return false;
            // 11/11/2026: só calçada/praça/faixa (a pista é do carro)
            if (!NavMesh.SamplePosition(transform.position, out var hit, 2f, MascaraPedestre) &&
                !NavMesh.SamplePosition(transform.position, out hit, 6f, MascaraPedestre)) return false;
            rota = pontos; velocidade = vel; VelocidadeBase = vel;
            if (cc != null) cc.enabled = false;
            ag = gameObject.GetComponent<NavMeshAgent>(); if (ag == null) ag = gameObject.AddComponent<NavMeshAgent>();
            ag.radius = RAIO * Mathf.Max(0.6f, transform.lossyScale.x); ag.height = 1.7f; ag.baseOffset = 0f;
            ag.speed = vel; ag.acceleration = 3.5f; ag.angularSpeed = 0f; ag.updateRotation = false; ag.autoBraking = true;
            ag.stoppingDistance = 0.25f; ag.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            ag.avoidancePriority = 30 + rnd.Next(40);
            ag.areaMask = MascaraPedestre;
            ag.Warp(hit.position);
            m.rotaPropria = true;
            NavMesh.pathfindingIterationsPerFrame = Mathf.Max(NavMesh.pathfindingIterationsPerFrame, 1000);   // 11/11/2026: ver Proximo
            GarantirColisor(); Colisor(true);
            yaw = Tri.YawDe(transform);
            // começa no ponto da rota mais perto, para a frente
            float melhor = float.MaxValue;
            for (int i = 0; i < rota.Count; i++) { float d = (rota[i] - transform.position).sqrMagnitude; if (d < melhor) { melhor = d; alvo = i; } }
            Proximo();
            return true;
        }

        /// <summary>07/12/2026 (npcs3): há banco/mesa/lixeira embaixo do morador (raio de 0,8 m acima da raiz até 0,8 m abaixo, num raio de
        /// <see cref="RAIO_MOVEL"/> m em volta: os pés ficam a até ~0,35 m da raiz)? Lá ele não para — o pé de apoio iria parar no assento.</summary>
        public static float RAIO_MOVEL = 0.3f;
        static bool SobreMovel(Vector3 p)
        {
            for (int i = 0; i < 5; i++)
            {
                var q = p + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward * RAIO_MOVEL);
                if (Physics.Raycast(q + Vector3.up * 0.8f, Vector3.down, out var h, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                    && Avatares.PesNoChaoNpc.EhMovel(h.collider)) return true;
            }
            return false;
        }

        void Proximo()
        {
            // 11/11/2026 (item 8): a volta de quarteirão tem um ponto a cada ~4 m — cada ponto era um caminho novo pedido ao NavMesh
            // (com 120 pedestres a fila não dava conta: medido no Play, ~80 parados com o caminho "pendente") e uma freada. Agora o
            // próximo alvo é o primeiro ponto a 10 m ou mais (no máximo 8 pontos à frente); o NavMesh segue a calçada entre eles
            var de = transform.position; int n = 0;
            do { alvo = (alvo + 1) % rota.Count; n++; } while (n < 8 && rota.Count > 2 && (rota[alvo] - de).sqrMagnitude < 10f * 10f);
            if (ag.isOnNavMesh) ag.SetDestination(rota[alvo]);
        }

        // 11/11/2026 (item 8): o CharacterController fica desligado na navegação e o corpo Genies não tem colisor — o motorista (que
        // procura gente pela física, camada Moradores) não via nenhum pedestre navegando: não freava nem desviava e passava por dentro.
        // Uma cápsula com Rigidbody cinemático num filho acompanha o pedestre; some quando ele senta, entra em casa ou vira corpo físico
        CapsuleCollider colisorNav;
        void GarantirColisor()
        {
            if (colisorNav != null) return;
            var go = new GameObject("ColisorNav") { layer = Tri.CamadaMoradores };
            go.transform.SetParent(transform, false);
            float esc = Mathf.Max(0.3f, transform.lossyScale.y);
            colisorNav = go.AddComponent<CapsuleCollider>();
            colisorNav.radius = 0.26f / esc; colisorNav.height = 1.65f / esc; colisorNav.center = new Vector3(0f, 0.825f / esc, 0f);
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.None;
        }
        void Colisor(bool v) { if (colisorNav != null && colisorNav.enabled != v) colisorNav.enabled = v; }

        void Update()
        {
            if (ag == null) return;
            float dt = Time.deltaTime;
            MedirVelocidadeReal(dt);   // 01/12/2026 (bug 7)
            if (revide == null) revide = GetComponent<RevideNpc>();
            bool foraDaNavegacao = (reacao != null && reacao.Ativo) || (revide != null && revide.Ativo);
            if (foraDaNavegacao) { if (ag.enabled) ag.enabled = false; Colisor(false); return; }
            if (suspensa) return;
            Colisor(true);
            if (!ag.enabled)
            {
                ag.enabled = true; if (fuga == null) ag.areaMask = MascaraPedestre; naBeira = atravessando = false;
                if (NavMesh.SamplePosition(transform.position, out var h, 2f, ag.areaMask)) ag.Warp(h.position);
                m.rotaPropria = true; yaw = Tri.YawDe(transform);
                if (ag.isOnNavMesh) ag.SetDestination(destino ?? rota[alvo]);
            }
            if (!ag.isOnNavMesh) return;
            if (!fuga.HasValue && ag.areaMask != MascaraPedestre) VoltarMascara();
            var info = m.info;
            if (pausado)
            {
                PararAgente();
                AnimarPelaVelocidade(info, dt);
                yaw = Tri.YawDe(transform);                       // a VidaNpc vira o corpo para o jogador
                Diagnostico("pausado");
                return;
            }
            if (fuga.HasValue)
            {
                var vf = ag.velocity; vf.y = 0f;
                if (vf.magnitude > 0.2f) { yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(vf) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 10f)) * Mathf.Deg2Rad; transform.rotation = Tri.Rot(yaw); }
                // 01/12/2026: a troca andar→correr é um limite FIXO de velocidade (LimiteCorrer, ~2,8 m/s × escala do corpo), não mais "natural do
                // andar + 0,5": com o andar novo dos NPCs (andar_natural, ~0,88 m/s) o limite cairia de ~3,1 para ~1,4 m/s e quem foge correria
                // logo. Velocidade = max(agente, real) (bug 7: o que o corpo anda de fato)
                // 04/12/2026 (itens 1 e 5): fuga pelo caminho único (Personagem.TocarLocomocao): correr com histerese — entra em
                // min(saída + 0,4; 2,2 × v_nat_andar), sai em max(0,6 × v_nat_correr; LimiteCorrer) — sem o tremor andar↔correr no limite e sem o
                // correr preso no piso 0,6 (pé a 0,6 × 6,2 = 3,72 m/s com o corpo a 2,8–3,7). Ritmo = velocidade real / natural do clipe.
                if (p != null) { float vv = Mathf.Max(vf.magnitude, vReal); string aa = info != null && !string.IsNullOrEmpty(info.andar) ? info.andar : "andar"; if (vv > 0.15f) p.TocarLocomocao(vv, 0f, aa, "correr", LimiteCorrer, 0.2f, 0.2f); else p.Tocar("idle_peso", 0.2f); }
                m.Reposicionar(transform.position, yaw);
                Diagnostico("fuga");
                return;
            }
            if (esperaGrupo && !destino.HasValue)
            {
                PararAgente();
                AnimarPelaVelocidade(info, dt);
                m.Reposicionar(transform.position, yaw);
                Diagnostico("esperaGrupo");
                return;
            }
            if (espera > 0f)
            {
                espera -= dt; PararAgente();
                AnimarPelaVelocidade(info, dt);
                if (espera <= 0f) { ag.isStopped = false; Proximo(); }
                Diagnostico("espera");
                return;
            }
            if (destino.HasValue)
            {
                // agenda: chegando, para; a AgendaNpc decide o que fazer (e anima, se AgendaAnima)
                // 02/12 (item 06): o acompanhante seguindo o líder que anda não "chega" (ver Seguindo)
                if (!Seguindo && !ag.pathPending && ag.remainingDistance <= ag.stoppingDistance + folgaChegada)
                {
                    PararAgente();
                    if (!AgendaAnima) AnimarPelaVelocidade(info, dt);
                    if (OlharParado.HasValue) { yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, OlharParado.Value * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 4f)) * Mathf.Deg2Rad; transform.rotation = Tri.Rot(yaw); }
                    m.Reposicionar(transform.position, yaw);
                    Diagnostico("chegou");
                    return;
                }
            }
            else if (!ag.pathPending && ag.remainingDistance <= ag.stoppingDistance + 0.15f)
            {
                // parada rara no caminho (olha a rua) — a maioria segue direto
                // 07/12/2026 (npcs3, Morador da cidade 91 parado na "espera" com a raiz a 0,45 e um pé em cima do Banco_passeio_011): a parada só
                // acontece com chão de verdade embaixo — em cima/na beira de banco, mesa ou lixeira (o NavMesh passa por cima de alguns) segue andando
                if (rnd.NextDouble() < 0.06 && !SobreMovel(transform.position)) espera = 2f + (float)rnd.NextDouble() * 4f; else Proximo();
            }
            if (Travessia(dt)) { Diagnostico("beira da rua"); return; }   // 11/11/2026: parado na beira da pista, olhando o trânsito
            // gira para onde anda (suave) e anima pela velocidade real
            // 04/12/2026 (ep. 6, Morador 92: girando parado com o idle, pés rodando 40 cm em volta da raiz): a direção é a do próximo canto do caminho
            // (steeringTarget); a translação é freada por cos² Δ (Δ = olhar × caminho; ≥ 90° = não anda, mas segue girando: nunca trava) e, com o
            // corpo parado (vReal < 0,15), o giro fica em GIRO_PARADO_GRAUS/s (pé ≤ 0,25 m/s). Sem caminho: velocidade de sempre.
            var v = ag.velocity; v.y = 0f; float vel = v.magnitude;
            var quer = ag.steeringTarget - transform.position; quer.y = 0f;
            if (ag.hasPath && quer.sqrMagnitude > 0.0004f)
            {
                float yawGraus = yaw * Mathf.Rad2Deg, yawQuer = Tri.YawDe(quer) * Mathf.Rad2Deg;
                float cq = Mathf.Max(0f, Mathf.Cos(Mathf.DeltaAngle(yawGraus, yawQuer) * Mathf.Deg2Rad));
                ag.speed = velocidade * cq * cq;
                float giro = Mathf.DeltaAngle(yawGraus, Mathf.LerpAngle(yawGraus, yawQuer, 1f - Mathf.Exp(-dt * 8f)));
                if (vReal < 0.15f) giro = Mathf.Clamp(giro, -GIRO_PARADO_GRAUS * dt, GIRO_PARADO_GRAUS * dt);
                yaw = (yawGraus + giro) * Mathf.Deg2Rad;
            }
            else ag.speed = velocidade;
            transform.rotation = Tri.Rot(yaw);
            AnimarPelaVelocidade(info, dt);   // 02/12 (item 06): o mesmo método de todos os ramos (com a histerese)
            m.Reposicionar(transform.position, yaw);   // o morador guarda onde está (props, reações, LOD)
            Diagnostico(destino.HasValue ? "indo (agenda)" : "rota");
        }
    }

    /// <summary>
    /// Obstáculos que os moradores contornam (08/10/2026): bikes e carros estacionados recortam o NavMesh quando parados
    /// (NavMeshObstacle carve, só parado); o jogador é obstáculo móvel (sem recorte) para o desvio local dos agentes.
    /// Refaz a lista a cada 3 s (bikes que o jogador larga em outro lugar, carros que nascem).
    /// </summary>
    public class ObstaculosNpc : MonoBehaviour
    {
        float proximo;
        GameObject povoamento;   // 29/10/2026 (60 fps): guardado — GameObject.Find varria os ~170 mil objetos da cidade (22 ms a cada 3 s)

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("NavegacaoNpc.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("ObstaculosNpc").AddComponent<ObstaculosNpc>();
        }

        void Update()
        {
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 3f;
            foreach (var b in FindObjectsByType<Bicicleta>(FindObjectsSortMode.None)) Garantir(b.gameObject, true);
            if (povoamento == null || !povoamento.activeInHierarchy || povoamento.name != "PovoamentoCidade") povoamento = GameObject.Find("PovoamentoCidade");
            var pov = povoamento;
            if (pov != null) foreach (Transform t in pov.transform) if (t.GetComponentInChildren<Renderer>() != null && t.GetComponent<Morador>() == null && (t.name.ToLowerInvariant().Contains("carro") || t.GetComponentsInChildren<Renderer>().Length > 3)) Garantir(t.gameObject, true);
            NavegarDesdeOComeco();
            var j = Jogador.Atual;
            if (j != null && j.GetComponent<NavMeshObstacle>() == null)
            {
                var o = j.gameObject.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Capsule; o.radius = 0.35f; o.height = 1.7f; o.center = Vector3.up * 0.85f; o.carving = false;
            }
        }

        /// <summary>
        /// 11/11/2026 (item 8, Eduardo: "moradores voando, andando a esmo"): medido no Play, 45 a 62 pedestres sem NavMeshAgent — os
        /// que o Genies ainda não montou (montam a até 180 m). Eles andavam com o movimento antigo do Morador (CharacterController,
        /// linha reta entre os pontos da rota, atravessando a rua em qualquer lugar e caindo/subindo nos colisores — na build os dos
        /// prédios chegam por células de 50 m). Agora todo pedestre com rota anda pelo NavMesh desde o começo (o NavMesh não depende
        /// de colisor carregado); a agenda entra quando o Genies monta (NpcsGenies), como antes.
        /// </summary>
        static void NavegarDesdeOComeco()
        {
            if (todosNavegando && Time.unscaledTime < proximaVarreduraNav) return;
            proximaVarreduraNav = Time.unscaledTime + 15f;
            bool faltou = false;
            foreach (var mo in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                if (mo.info == null || mo.info.kind != "pedestre" || mo.info.rota == null || mo.info.rota.Count < 2) continue;
                if (mo.GetComponent<NavegacaoNpc>() != null || mo.GetComponent<Jogador>() != null || semNavMesh.Contains(mo.GetInstanceID())) continue;
                var cc = mo.GetComponent<CharacterController>(); if (cc == null || !cc.enabled) { faltou = true; continue; }
                var nav = mo.gameObject.AddComponent<NavegacaoNpc>();
                if (!nav.Iniciar(mo.info.rota, mo.info.velocidade)) { Destroy(nav); cc.enabled = true; mo.rotaPropria = false; semNavMesh.Add(mo.GetInstanceID()); }
            }
            todosNavegando = !faltou;
        }
        static bool todosNavegando; static float proximaVarreduraNav;
        static readonly HashSet<int> semNavMesh = new HashSet<int>();   // sem NavMesh a 6 m: fica no movimento antigo (não tenta de novo)

        static void Garantir(GameObject go, bool recortar)
        {
            if (go.GetComponent<NavMeshObstacle>() != null) return;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box;
            o.center = go.transform.InverseTransformPoint(b.center);
            var s = go.transform.lossyScale;
            // caixa no referencial do objeto (aproximação pela caixa do mundo girada de volta)
            var tam = Quaternion.Inverse(go.transform.rotation) * b.size;
            o.size = new Vector3(Mathf.Abs(tam.x) / Mathf.Max(0.01f, s.x), Mathf.Abs(tam.y) / Mathf.Max(0.01f, s.y), Mathf.Abs(tam.z) / Mathf.Max(0.01f, s.z));
            o.carving = recortar; o.carveOnlyStationary = true; o.carvingMoveThreshold = 0.2f; o.carvingTimeToStationary = 0.5f;
        }
    }
}
