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
        Vector3 posAnt; float vReal; bool temPosAnt;   // 25/11 (P04 patch 6): deslocamento REAL do corpo para a cadência do clipe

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
            agente.isStopped = false;
            if (NavMesh.SamplePosition(destino, out var hit, 4f, NavMesh.AllAreas)) destino = hit.position;
            agente.SetDestination(destino);
            indo = true;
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
            // 25/11 (P04 patch 6): a cadência segue o deslocamento REAL (curva, parada, empurrão), não a velocidade pedida ao agente
            { var dp = transform.position - posAnt; dp.y = 0f; float vr = temPosAnt && dt > 1e-4f ? dp.magnitude / dt : speedNow; if (vr > 6f) vr = speedNow;
              posAnt = transform.position; temPosAnt = true; vReal = Mathf.Lerp(vReal, vr, 1f - Mathf.Exp(-dt * 12f)); }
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
            if (indo && (speedNow <= 0.3f || vReal < 0.15f))   // 25/11 (P04 patch 6): só anda com o corpo saindo do lugar
            {
                if (!personagem.Ocupado && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
                return;
            }
            if (speedNow > 3.2f) personagem.Tocar(animCorrer, 0.25f, Mathf.Clamp(vReal / (personagem.VelocidadeNatural(animCorrer) ?? 5f), 0.5f, 1.6f));
            else if (speedNow > 0.3f)
            {
                // degraus: a agente sobe/desce bem mais que numa rampa comum
                string a = v.y > speedNow * 0.3f && personagem.Tem("escada") ? "escada"
                    : v.y < -speedNow * 0.3f && personagem.Tem("escada_descer") ? "escada_descer" : animAndar;
                personagem.Tocar(a, 0.3f, Mathf.Clamp(vReal / (personagem.VelocidadeNatural(a) ?? 1.5f), 0.3f, 1.8f)   /* 24/11 P04: o pé acompanha o corpo devagar */);
            }
            else if (!personagem.Ocupado && !indo && !travaAnim && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
        }
    }
}
