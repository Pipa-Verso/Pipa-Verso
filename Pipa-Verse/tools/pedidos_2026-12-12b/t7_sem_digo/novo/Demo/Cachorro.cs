using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Cachorro do bairro (modelo com esqueleto e animações idle, andar,
    /// correr, latir). Passeia pela praça, para, cheira, late de vez em quando;
    /// quando alguém sai correndo atrás de pipa, dispara atrás da pessoa.
    /// Anda pela malha de navegação, com o passo da animação acompanhando a
    /// velocidade real (sem pé escorregando).
    /// 20/10/2026 (Cap. 1, mandado): dois modos novos — IrPara (corre até um ponto, ex.: a pipa caída) e Fugir (foge do
    /// jogador para pontos do NavMesh a 60–120 m, mudando de direção, cansa e para para provocar, volta a fugir quando o
    /// jogador chega a ~8 m). O passeio e o Seguir de antes continuam iguais.
    /// 21/10/2026: filtroDestino (a fuga do mandado só escolhe chão de verdade, alcançável a pé — nada de telhado/laje) e
    /// CaminhoCompleto (o IrPara sabe se chega mesmo à pipa).
    /// </summary>
    public class Cachorro : MonoBehaviour
    {
        Personagem anim;
        NavMeshAgent agente;
        Transform alvo;
        Vector3 casa;
        float espera, latirEm;
        float yaw;
        // passada dos clipes a 1× (medida no rig): andar 0,37 m/s, galope 1,6 m/s
        const float VEL_ANDAR_CLIPE = 0.37f, VEL_CORRER_CLIPE = 1.6f;

        // ---------------------------------------------------------------- 20/10/2026: fuga do mandado (números ajustáveis)
        [Header("Fuga (Cap. 1, mandado) · 20/10/2026")]
        [Tooltip("Galope com fôlego (m/s). O jogador corre a 6,2 m/s (Jogador.correr, 12/11/2026): o cão ganha em reta enquanto tem fôlego.")]
        public float velFuga = 6.9f;
        [Tooltip("Galope cansado, no fim do fôlego (m/s) — abaixo da corrida do jogador.")]
        public float velCansado = 5.0f;
        [Tooltip("Segundos de galope com o fôlego cheio.")]
        public float folegoSegundos = 6f;
        [Tooltip("Segundos parado para recuperar o fôlego inteiro.")]
        public float recuperaSegundos = 3.5f;
        [Tooltip("Parado (cansado ou provocando), volta a fugir quando o jogador chega a esta distância (m).")]
        public float distAssusta = 8f;
        [Tooltip("Com o jogador mais longe que isto (m), às vezes para e provoca (vira, late, espera).")]
        public float distProvocar = 26f;
        [Tooltip("Destinos da fuga: pontos do NavMesh entre estas distâncias (m) do cão.")]
        public float fugaMin = 60f, fugaMax = 120f;

        enum Modo { Normal, IrPara, Fuga }
        enum Fase { Correndo, Cansado, Provocando }
        Modo modo = Modo.Normal;
        Fase fase;
        Vector3 destinoIr; float velIr; System.Action aoChegar;
        System.Func<Vector3> perseguidor;
        Vector3 centroFuga, dirAnterior; float raioFuga;
        float folego, folegoMax, tempoRota, trocaMin, pausa;
        int ciclos;
        Vector3? olharPara;
        NavMeshPath caminhoTmp;

        public bool Correndo => alvo != null;
        /// <summary>20/10/2026: está fugindo com alguma coisa (modo Fugir).</summary>
        public bool Fugindo => modo == Modo.Fuga;
        /// <summary>20/10/2026: parado na fuga (cansado ou provocando) — a hora de alcançar.</summary>
        public bool ParadoNaFuga => modo == Modo.Fuga && fase != Fase.Correndo;
        public NavMeshAgent Agente => agente;
        /// <summary>21/10/2026: filtro dos destinos da fuga (ex.: ChaoAlcancavel.EhChao — nada de telhado/laje/água). null = qualquer ponto do NavMesh.</summary>
        public System.Func<Vector3, bool> filtroDestino;

        public void Configurar(ModeloJogavel modelo)
        {
            var inst = Instantiate(modelo.prefab, transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
            anim = gameObject.AddComponent<Personagem>();
            anim.Reconfigurar(modelo.clipes, modelo.meta, "idle");
            agente = gameObject.AddComponent<NavMeshAgent>();
            agente.radius = 0.25f;
            agente.height = 0.6f;
            agente.speed = 1.1f;
            agente.acceleration = 20f;
            agente.angularSpeed = 540f;
            agente.stoppingDistance = 0.3f;
            agente.updateRotation = false;
            agente.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            if (NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas)) agente.Warp(hit.position);
            var apoio = gameObject.AddComponent<ApoioNoChao>(); apoio.Usar(inst.transform, true, 0.6f);   // 23/11/2026 (P09): física única de apoio no chão
            apoio.RaioAcima = 0.35f; apoio.RaioDaRaiz = true;   // 25/11/2026 (P09, D: só o Cachorro_Mandado): na escada o raio de 1 m pegava o degrau de cima (+437 mm)
            casa = transform.position;
            yaw = Tri.YawDe(transform);
            espera = 2f;
            latirEm = 6f + Random.value * 8f;
        }

        /// <summary>Corre atrás de alguém (null: volta a passear).</summary>
        public void Seguir(Transform t)
        {
            alvo = t;
            // 20/10/2026: Seguir também encerra IrPara/Fuga; quem fugiu passa a passear onde parou (não volta 100 m até a casa)
            if (modo == Modo.Fuga) casa = transform.position;
            modo = Modo.Normal; aoChegar = null; perseguidor = null; olharPara = null; filtroDestino = null;
            if (agente != null) agente.autoBraking = true;
            if (t == null && agente != null && agente.isOnNavMesh) { agente.ResetPath(); espera = 1.5f; }
        }

        // 26/11/2026 (P09, S3: não para em degrau)
        static bool Degrau(Vector3 p, Vector3 frente)
        {
            frente.y = 0f; if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward; frente.Normalize(); var lado = Vector3.Cross(Vector3.up, frente);
            var ofs = new[] { Vector3.zero, frente * 0.3f, -frente * 0.3f, lado * 0.12f, -lado * 0.12f };
            // S3: degrau = o chão sob as patas (centro, ±0,3 m frente/trás, ±0,12 m dos lados) difere mais de 3 cm
            float ymin = float.MaxValue, ymax = float.MinValue; int n = 0;
            foreach (var o in ofs)
                if (Physics.Raycast(p + o + Vector3.up * 0.5f, Vector3.down, out var h, 1.2f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) { ymin = Mathf.Min(ymin, h.point.y); ymax = Mathf.Max(ymax, h.point.y); n++; }
            return n >= 3 && ymax - ymin > 0.03f;
        }
        /// <summary>26/11/2026 (P09, S3: não para em degrau): chave (ligada × desligada medida no mesmo Play).</summary>
        public static bool NAO_PARA_EM_DEGRAU = true;
        bool EmDegrau() => NAO_PARA_EM_DEGRAU && Degrau(transform.position, transform.forward);
        /// <summary>Ponto do NavMesh mais perto de <paramref name="perto"/> que não é degrau (anéis de 1,5 / 3 / 4,5 m).</summary>
        bool ForaDeDegrau(Vector3 perto, out Vector3 ponto)
        {
            // S2 (Play 9: 465 quadros parado no degrau): o ponto tem de ter CAMINHO COMPLETO no NavMesh (senão o SetDestination não anda)
            // e a busca vai até 9 m (lance inteiro da escada + patamar)
            var cam = new NavMeshPath();
            for (int k = 0; k < 48; k++)
            {
                var c = perto + Quaternion.Euler(0f, (k % 8) * 45f, 0f) * Vector3.forward * (1.5f * (1 + k / 8));
                if (!NavMesh.SamplePosition(c, out var h, 1.2f, NavMesh.AllAreas) || Degrau(h.position, h.position - perto)) continue;
                if (NavMesh.CalculatePath(perto, h.position, NavMesh.AllAreas, cam) && cam.status == NavMeshPathStatus.PathComplete) { ponto = h.position; return true; }
            }
            ponto = perto; return false;
        }
        bool saindoDoDegrau;

        /// <summary>20/10/2026: corre até o ponto na velocidade pedida (m/s); ao chegar para, vira para o ponto e chama aoChegar.</summary>
        public void IrPara(Vector3 destino, float vel, System.Action aoChegar = null)
        {
            alvo = null; modo = Modo.IrPara; destinoIr = destino; velIr = vel; this.aoChegar = aoChegar; olharPara = null;
            if (agente == null) return;
            agente.autoBraking = true;
            if (NAO_PARA_EM_DEGRAU && Degrau(destino, destino - transform.position) && ForaDeDegrau(destino, out var foraIr)) destinoIr = destino = foraIr;   // 26/11/2026 (P09, S3: não para em degrau)
            if (agente.isOnNavMesh) { agente.speed = vel; agente.stoppingDistance = 0.35f; agente.SetDestination(destino); }
        }

        /// <summary>21/10/2026: o caminho atual do IrPara chega mesmo ao destino (não é parcial nem inválido)?</summary>
        public bool CaminhoCompleto => agente != null && agente.isOnNavMesh && !agente.pathPending && agente.hasPath
                                       && agente.pathStatus == NavMeshPathStatus.PathComplete;

        /// <summary>20/10/2026: para onde está e olha para o ponto (ex.: abocanhar a pipa).</summary>
        public void PararOlhando(Vector3 p)
        {
            alvo = null; modo = Modo.Normal; aoChegar = null; olharPara = p; espera = 999f;
            if (agente != null && agente.isOnNavMesh) agente.ResetPath();
        }

        /// <summary>
        /// 20/10/2026: foge de quem persegue. Destinos no NavMesh a fugaMin–fugaMax m, longe do perseguidor e mudando de
        /// direção a cada 6–11 s; o fôlego acaba (para cansado), às vezes para e provoca quando o perseguidor ficou longe, e
        /// volta a fugir quando ele chega a distAssusta. centro/raio: não sai da área (raio ≤ 0 = sem limite).
        /// </summary>
        public void Fugir(System.Func<Vector3> perseguidor, Vector3 centro, float raio)
        {
            alvo = null; aoChegar = null; olharPara = null;
            modo = Modo.Fuga; this.perseguidor = perseguidor; centroFuga = centro; raioFuga = raio;
            folego = folegoMax = 1f; ciclos = 0; trocaMin = 0f; dirAnterior = Vector3.zero;
            if (caminhoTmp == null) caminhoTmp = new NavMeshPath();
            if (agente != null) { agente.autoBraking = false; agente.stoppingDistance = 0.5f; }
            ComecarCorrida();
        }

        void Update()
        {
            if (agente == null) return;
            float dt = Time.deltaTime;
            if (!agente.isOnNavMesh)
            {
                // 20/10/2026: fora do NavMesh na missão (ponto mal marcado) — tenta voltar; no IrPara anda direto para não travar
                if (modo != Modo.Normal && NavMesh.SamplePosition(transform.position, out var h, 4f, NavMesh.AllAreas)) { agente.Warp(h.position); if (modo == Modo.IrPara) IrPara(destinoIr, velIr, aoChegar); }
                else if (modo == Modo.IrPara) AndarSemNavMesh(dt);
                return;
            }
            if (modo == Modo.IrPara)
            {
                agente.speed = velIr;
                if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.05f)
                {
                    if (EmDegrau() && ForaDeDegrau(transform.position, out var fora)) agente.SetDestination(fora);   // 26/11/2026 (P09, S3: não para em degrau)
                    else { var cb = aoChegar; PararOlhando(destinoIr); cb?.Invoke(); }
                }
            }
            else if (modo == Modo.Fuga) AtualizarFuga(dt);
            else if (alvo != null)
            {
                agente.speed = 4.2f;
                agente.stoppingDistance = 1.4f;
                // um pouco atrás e ao lado de quem corre
                var destino = alvo.position - alvo.forward * 1.2f + alvo.right * 0.6f;
                if ((agente.destination - destino).sqrMagnitude > 0.5f) agente.SetDestination(destino);
            }
            else if (olharPara == null)
            {
                agente.speed = 0.6f;
                agente.stoppingDistance = 0.3f;
                if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.05f)
                {
                    espera -= dt;
                    if (espera <= 0f)
                    {
                        // próximo passeio: um ponto perto de casa
                        var p = casa + new Vector3(Random.Range(-7f, 7f), 0f, Random.Range(-7f, 7f));
                        if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas) && !(NAO_PARA_EM_DEGRAU && Degrau(hit.position, hit.position - transform.position))) agente.SetDestination(hit.position);   // 26/11/2026 (P09, S3: não para em degrau)
                        espera = 2f + Random.value * 4f;
                    }
                }
            }

            var v = agente.velocity;
            Animar(new Vector2(v.x, v.z).magnitude, new Vector3(v.x, 0f, v.z), dt);
        }

        void Animar(float vel, Vector3 dir, float dt)
        {
            if (vel > 0.15f)
            {
                yaw = Tri.DampAngle(yaw, Tri.YawDe(dir), 9f, dt);
                transform.rotation = Tri.Rot(yaw);
            }
            else if (olharPara.HasValue)
            {
                // 20/10/2026: parado olhando (a pipa, ou o jogador quando provoca)
                var d = olharPara.Value - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) { yaw = Tri.DampAngle(yaw, Tri.YawDe(d), 7f, dt); transform.rotation = Tri.Rot(yaw); }
            }
            // animação pelo passo real (20/10/2026: teto do galope 2,4× → 3,8×, para o galope de fuga de 5,8 m/s não escorregar)
            if (vel > 1.4f) anim.Tocar("correr", 0.2f, Mathf.Clamp(vel / VEL_CORRER_CLIPE, 0.8f, 4.4f));   // 12/11 (t17): até 7 m/s sem patinar (fuga 6,9)
            else if (vel > 0.15f) anim.Tocar("andar", 0.25f, Mathf.Clamp(vel / VEL_ANDAR_CLIPE, 0.6f, 1.9f));
            else
            {
                latirEm -= dt;
                if (latirEm <= 0f && anim.Tem("latir")) { anim.Tocar("latir", 0.15f); latirEm = 10f + Random.value * 12f; }
                else if (!anim.Ocupado) anim.Tocar("idle", 0.3f);
            }
        }

        /// <summary>20/10/2026: IrPara sem NavMesh embaixo (só para não travar a missão).</summary>
        void AndarSemNavMesh(float dt)
        {
            var d = destinoIr - transform.position; d.y = 0f;
            if (d.magnitude <= 0.4f) { var cb = aoChegar; PararOlhando(destinoIr); cb?.Invoke(); return; }
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(destinoIr.x, transform.position.y, destinoIr.z), velIr * dt);
            Animar(velIr, d, dt);
        }

        // ---------------------------------------------------------------- 20/10/2026: fuga
        static float XZ(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        void AtualizarFuga(float dt)
        {
            var pj = perseguidor != null ? perseguidor() : transform.position;
            var pos = transform.position;
            float dj = XZ(pj, pos);
            trocaMin -= dt;
            if (fase == Fase.Correndo)
            {
                olharPara = null;
                folego -= dt / Mathf.Max(0.5f, folegoSegundos);
                // com fôlego: galope cheio; no último quarto do fôlego vai perdendo velocidade até o galope cansado
                agente.speed = folego > 0.25f ? velFuga : Mathf.Lerp(velCansado, velFuga, Mathf.Clamp01(folego / 0.25f));
                tempoRota -= dt;
                bool chegou = !agente.pathPending && agente.remainingDistance < 3f;
                // jogador cortando caminho: está à frente do cão, na direção para onde ele corre
                var rumo = agente.steeringTarget - pos; rumo.y = 0f;
                var praJogador = pj - pos; praJogador.y = 0f;
                bool cortado = dj < 14f && rumo.sqrMagnitude > 0.01f && Vector3.Dot(rumo.normalized, praJogador.normalized) > 0.6f;
                if ((chegou || tempoRota <= 0f || cortado) && trocaMin <= 0f) EscolherDestino(pj);
                if (folego <= 0f && EmDegrau())   // 26/11/2026 (P09, S3: não para em degrau)
                {
                    folego = 0f; agente.speed = velCansado;
                    if (!saindoDoDegrau && ForaDeDegrau(pos, out var fora)) { agente.SetDestination(fora); saindoDoDegrau = true; }
                }
                else if (folego <= 0f)
                {
                    saindoDoDegrau = false;
                    // cansou: para, ofega e olha para trás
                    folego = 0f; fase = Fase.Cansado; pausa = Random.Range(1.8f, 3.2f); ciclos++;
                    folegoMax = Mathf.Max(0.45f, 1f - 0.12f * ciclos);   // cada vez recupera menos (cansa de verdade)
                    agente.ResetPath(); olharPara = pj;
                }
                else if (dj > distProvocar && folego < 0.85f && Random.value < dt * 0.3f && !EmDegrau())   // 26/11/2026 (P09, S3: não para em degrau)
                {
                    // o jogador ficou para trás: para e provoca (late), esperando ele chegar
                    fase = Fase.Provocando; pausa = Random.Range(3f, 6f); latirEm = 0.2f;
                    agente.ResetPath(); olharPara = pj;
                }
            }
            else
            {
                olharPara = pj;
                folego = Mathf.Min(folegoMax, folego + dt / Mathf.Max(0.5f, recuperaSegundos));
                pausa -= dt;
                if (dj < distAssusta)
                {
                    // o jogador chegou perto: volta a fugir com o fôlego que tiver (mínimo para uma arrancada curta)
                    folego = Mathf.Max(folego, 0.4f);
                    ComecarCorrida();
                }
                else if (pausa <= 0f)
                {
                    if (fase == Fase.Cansado && dj > distProvocar) { fase = Fase.Provocando; pausa = Random.Range(2.5f, 5f); latirEm = 0.2f; }
                    else ComecarCorrida();
                }
            }
        }

        void ComecarCorrida()
        {
            fase = Fase.Correndo; olharPara = null; trocaMin = 0f;
            if (agente != null && agente.isOnNavMesh) EscolherDestino(perseguidor != null ? perseguidor() : transform.position);
        }

        /// <summary>Ponto do NavMesh a fugaMin–fugaMax m, com caminho completo, longe do perseguidor e em direção diferente da anterior.</summary>
        void EscolherDestino(Vector3 pj)
        {
            trocaMin = 1.2f;   // não recalcula todo quadro (CalculatePath de 100 m)
            tempoRota = Random.Range(6f, 11f);
            var pos = transform.position;
            var fora = pos - pj; fora.y = 0f;
            if (fora.sqrMagnitude < 0.01f) fora = transform.forward;
            fora.Normalize();
            Vector3 melhor = pos; float melhorNota = float.MinValue; bool achou = false;
            for (int k = 0; k < 10; k++)
            {
                var dir = Quaternion.Euler(0f, Random.Range(-110f, 110f), 0f) * fora;
                var cand = pos + dir * Random.Range(fugaMin, fugaMax);
                if (raioFuga > 0f)
                {
                    var rel = cand - centroFuga; rel.y = 0f;
                    if (rel.magnitude > raioFuga) cand = centroFuga + rel.normalized * raioFuga * Random.Range(0.75f, 1f) + Vector3.up * (cand.y - centroFuga.y);
                }
                if (!NavMesh.SamplePosition(cand, out var hit, 10f, agente.areaMask)) continue;
                if (filtroDestino != null && !filtroDestino(hit.position)) continue;   // 21/10/2026: telhado/laje/água fora
                if (!agente.CalculatePath(hit.position, caminhoTmp) || caminhoTmp.status != NavMeshPathStatus.PathComplete) continue;
                float d = XZ(hit.position, pos);
                if (d < 20f) continue;
                // primeiro trecho do caminho não pode ir na direção do jogador
                var c = caminhoTmp.corners;
                var primeiro = (c.Length > 1 ? c[1] : hit.position) - pos; primeiro.y = 0f;
                float contraJogador = primeiro.sqrMagnitude > 0.01f ? Vector3.Dot(primeiro.normalized, -fora) : 0f;
                var rumo = hit.position - pos; rumo.y = 0f; rumo.Normalize();
                float nota = XZ(hit.position, pj) + Mathf.Min(d, fugaMax) * 0.3f
                           - Mathf.Max(0f, contraJogador) * 60f
                           - Mathf.Max(0f, Vector3.Dot(rumo, dirAnterior)) * 25f;   // muda de direção
                if (nota > melhorNota) { melhorNota = nota; melhor = hit.position; achou = true; }
            }
            if (!achou)
            {
                // sem caminho longo (beco): qualquer ponto a 15–25 m longe do jogador
                for (int k = 0; k < 8 && !achou; k++)
                {
                    var dir = Quaternion.Euler(0f, Random.Range(-150f, 150f), 0f) * fora;
                    if (NavMesh.SamplePosition(pos + dir * Random.Range(15f, 25f), out var h2, 5f, agente.areaMask)
                        && (filtroDestino == null || filtroDestino(h2.position))
                        && agente.CalculatePath(h2.position, caminhoTmp) && caminhoTmp.status == NavMeshPathStatus.PathComplete) { melhor = h2.position; achou = true; }
                }
            }
            if (!achou && filtroDestino != null)
            {
                // 21/10/2026: nenhum ponto passou no filtro (mapa sem chão "limpo" por perto): escolhe sem filtro (como antes) em vez de travar
                var f = filtroDestino; filtroDestino = null;
                try { EscolherDestino(pj); } finally { filtroDestino = f; }
                return;
            }
            if (!achou) return;
            var r = melhor - pos; r.y = 0f; dirAnterior = r.sqrMagnitude > 0.01f ? r.normalized : Vector3.zero;
            agente.SetDestination(melhor);
        }
    }
}
