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
        // 25/11 (P07): destino pedido, velocidade, ponto da malha para onde anda quando está fora dela, tempo parado a caminho
        Vector3 destinoIr; float velIr = 1.8f, paradoT; Vector3? pontoMalha;

        public bool Andando => indo;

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
            this.aoChegar = aoChegar;
            agente.speed = velocidade;
            if (NavMesh.SamplePosition(destino, out var hit, 4f, NavMesh.AllAreas)) destino = hit.position;
            destinoIr = destino; velIr = velocidade; paradoT = 0f; pontoMalha = null; indo = true;
            // 25/11 (P07): fora da malha não há caminho — o Update anda até o ponto da malha mais perto e segue de lá
            if (!agente.isOnNavMesh) return;
            agente.isStopped = false;
            // destino que a malha não alcança: vai até o ponto alcançável mais perto (fim do caminho parcial) e chega lá
            var cam = new NavMeshPath();
            if (NavMesh.CalculatePath(agente.nextPosition, destino, NavMesh.AllAreas, cam) && cam.status == NavMeshPathStatus.PathPartial && cam.corners.Length > 0)
                destino = cam.corners[cam.corners.Length - 1];
            agente.SetDestination(destino);
        }

        /// <summary>25/11 (P07): chegou (ou não há como andar mais): para e chama o aoChegar.</summary>
        void Chegar()
        {
            indo = false; paradoT = 0f; pontoMalha = null;
            if (agente != null && agente.isOnNavMesh) { agente.isStopped = true; agente.velocity = Vector3.zero; agente.ResetPath(); }
            var cb = aoChegar; aoChegar = null; cb?.Invoke();
        }

        /// <summary>25/11 (P07): fora da malha de navegação (nasceu/ficou num lugar sem malha): anda com a animação de andar até o
        /// ponto da malha mais perto (até 20 m), entra nela ali (Warp no mesmo lugar, sem salto) e segue o caminho até o destino.
        /// Sem malha a 20 m: anda reto até o destino, rente ao chão. Nunca teleporte.</summary>
        void AndarForaDaMalha(float dt)
        {
            if (!pontoMalha.HasValue) pontoMalha = NavMesh.SamplePosition(transform.position, out var h0, 20f, NavMesh.AllAreas) ? h0.position : destinoIr;
            var alvo = pontoMalha.Value; var d = alvo - transform.position; d.y = 0f; float L = d.magnitude;
            if (L < 0.3f)
            {
                if (agente.enabled && NavMesh.SamplePosition(alvo, out var h1, 1f, NavMesh.AllAreas)) agente.Warp(h1.position);
                pontoMalha = null;
                if (agente.isOnNavMesh) { var cb = aoChegar; Ir(destinoIr, velIr, cb); } else Chegar();
                return;
            }
            var p = transform.position + d / L * Mathf.Min(L, velIr * dt);
            if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var hc, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = hc.point.y;
            transform.position = p;
            yaw = Tri.DampAngle(yaw, Tri.YawDe(d), 10f, dt); transform.rotation = Tri.Rot(yaw);
            if (personagem != null) personagem.Tocar(velIr > 3.2f ? animCorrer : animAndar, 0.3f);
        }

        public void Parar()
        {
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
            if (agente != null && !agente.isOnNavMesh && indo) { AndarForaDaMalha(dt); return; }   // 25/11 (P07)
            if (agente == null || !agente.isOnNavMesh)
            {
                // 20/10/2026: sem malha de navegação (o Digo posto direto na posição, ou nunca configurado ao "Continuar"), ninguém
                // mais devolvia a espera: ele ficava no último clipe (o "falar" em laço da pergunta do fim do Prólogo, ou um clipe de uma vez
                // parado no último quadro). Parado e sem roteiro no controle, volta para a espera como na malha.
                if (personagem == null) personagem = GetComponent<Personagem>();
                if (personagem != null && personagem.isActiveAndEnabled && !indo && !travaAnim && !personagem.Ocupado && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
                return;
            }
            AjustarAoChao(dt);
            var v = agente.velocity;
            float speedNow = new Vector2(v.x, v.z).magnitude;
            if (speedNow > 0.2f)
            {
                yaw = Tri.DampAngle(yaw, Tri.YawDe(new Vector3(v.x, 0, v.z)), 10f, dt);
                transform.rotation = Tri.Rot(yaw);
            }
            else yaw = Tri.YawDe(transform); // parado: quem gira é o roteiro (empinando, olhando)
            if (indo && !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.05f)
            {
                indo = false;
                // chegou: para de verdade (sem a frenagem residual do agente trocar a animação)
                agente.isStopped = true;
                agente.velocity = Vector3.zero;
                agente.ResetPath();
                var cb = aoChegar;
                aoChegar = null;
                cb?.Invoke();
                return; // o roteiro pode ter pedido outra animação (acenar)
            }
            if (personagem == null) return;
            // sem caminho em andamento e com o roteiro no controle (acenando, falando, empinando): não mexe
            if (!indo && travaAnim) return;
            // a caminho mas sem sair do lugar (caminho sendo calculado, bloqueado): espera parado, não corre no ar
            if (indo && speedNow <= 0.3f && !agente.pathPending) { paradoT += dt; if (paradoT > 6f) { Chegar(); return; } }   // 25/11 (P07): parado a caminho tem prazo
            else paradoT = 0f;
            if (indo && speedNow <= 0.3f)
            {
                if (!personagem.Ocupado && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
                return;
            }
            if (speedNow > 3.2f) personagem.Tocar(animCorrer, 0.25f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(animCorrer) ?? 5f), 0.7f, 1.6f));
            else if (speedNow > 0.3f)
            {
                // degraus: a agente sobe/desce bem mais que numa rampa comum
                string a = v.y > speedNow * 0.3f && personagem.Tem("escada") ? "escada"
                    : v.y < -speedNow * 0.3f && personagem.Tem("escada_descer") ? "escada_descer" : animAndar;
                personagem.Tocar(a, 0.3f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(a) ?? 1.5f), 0.3f, 1.8f)   /* 24/11 P04: o pé acompanha o corpo devagar */);
            }
            else if (!personagem.Ocupado && !indo && !travaAnim && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
        }
    }
}
