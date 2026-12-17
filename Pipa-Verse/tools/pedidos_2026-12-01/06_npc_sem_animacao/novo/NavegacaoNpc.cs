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
        bool andandoAnim; float tDevagar;
        void AnimarPelaVelocidade(MoradorInfo info, float dt)
        {
            var v = ag.velocity; v.y = 0f; float vel = v.magnitude;
            if (andandoAnim) { if (vel < 0.15f) { tDevagar += dt; if (tDevagar >= 0.3f) andandoAnim = false; } else tDevagar = 0f; }
            else if (vel > 0.25f) { andandoAnim = true; tDevagar = 0f; }
            if (p == null) return;
            if (andandoAnim)
            {
                string a = info != null && !string.IsNullOrEmpty(info.andar) ? info.andar : "andar";
                float nat = p.VelocidadeNatural(a) ?? 1.4f;
                p.Tocar(a, 0.3f, Mathf.Clamp(vel / Mathf.Max(0.3f, nat), PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX));   /* 26/11 ANDAR_NPCS: teto do jogador (2,2; era 1,6). O piso FICA 0,08 (com o 0,6 do jogador quem anda a 0,45 m/s teria o pé a 1,3 m/s) */   // 25/11 (ordem do dono): era 0,5
            }
            else p.Tocar(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : "idle_peso", 0.4f);
        }

        /// <summary>Corre até <paramref name="alvo"/> (fugindo); null volta à rota.</summary>
        public void Fugir(Vector3? alvo)
        {
            fuga = alvo;
            if (ag == null || !ag.enabled || !ag.isOnNavMesh) return;
            ag.isStopped = false;
            // 11/11/2026: fugindo corre por onde der (cruza a pista); ao voltar à rota, a máscara de pedestre volta (VoltarMascara)
            if (alvo.HasValue) { ag.areaMask = NavMesh.AllAreas; naBeira = false; ag.speed = Mathf.Max(3.2f, velocidade * 2.4f); ag.SetDestination(alvo.Value); }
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
                return;
            }
            if (fuga.HasValue)
            {
                var vf = ag.velocity; vf.y = 0f;
                if (vf.magnitude > 0.2f) { yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(vf) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 10f)) * Mathf.Deg2Rad; transform.rotation = Tri.Rot(yaw); }
                if (p != null) { float vv = vf.magnitude; string aa = info != null && !string.IsNullOrEmpty(info.andar) ? info.andar : "andar"; float na = p.VelocidadeNatural(aa) ?? 2.6f; string ca = vv > na + 0.5f ? "correr" : vv > 0.15f ? aa : null; if (ca == null) p.Tocar("idle_peso", 0.2f); else { float nat = ca == aa ? na : (p.VelocidadeNatural(ca) ?? 6.2f); p.Tocar(ca, 0.2f, Mathf.Clamp(vv / Mathf.Max(0.3f, nat), PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX)); } }   /* 26/11 fuga pelo caminho do jogador (Jogador.cs:762-771): abaixo de andar+0,5 toca o andar, acima o correr, ritmo = velocidade real / natural do clipe (era correr a qualquer velocidade, ritmo v/3,5) */
                m.Reposicionar(transform.position, yaw);
                return;
            }
            if (esperaGrupo && !destino.HasValue)
            {
                PararAgente();
                AnimarPelaVelocidade(info, dt);
                m.Reposicionar(transform.position, yaw);
                return;
            }
            if (espera > 0f)
            {
                espera -= dt; PararAgente();
                AnimarPelaVelocidade(info, dt);
                if (espera <= 0f) { ag.isStopped = false; Proximo(); }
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
                    return;
                }
            }
            else if (!ag.pathPending && ag.remainingDistance <= ag.stoppingDistance + 0.15f)
            {
                // parada rara no caminho (olha a rua) — a maioria segue direto
                if (rnd.NextDouble() < 0.06) espera = 2f + (float)rnd.NextDouble() * 4f; else Proximo();
            }
            if (Travessia(dt)) return;                 // 11/11/2026: parado na beira da pista, olhando o trânsito
            // gira para onde anda (suave) e anima pela velocidade real
            var v = ag.velocity; v.y = 0f; float vel = v.magnitude;
            if (vel > 0.15f) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(v) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f)) * Mathf.Deg2Rad;
            transform.rotation = Tri.Rot(yaw);
            AnimarPelaVelocidade(info, dt);   // 02/12 (item 06): o mesmo método de todos os ramos (com a histerese)
            m.Reposicionar(transform.position, yaw);   // o morador guarda onde está (props, reações, LOD)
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
