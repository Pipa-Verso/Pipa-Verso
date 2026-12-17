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

        public bool Andando => indo;
        /// <summary>25/11/2026 (ordem do dono: ninguém desliza): acima desta velocidade do corpo (m/s) as pernas andam; abaixo, parado. Era 0,3.</summary>
        public static float VEL_ANDA = 0.15f;
        /// <summary>Ritmo mínimo do clipe de andar (velocidade do corpo ÷ velocidade natural do clipe). Era 0,3: abaixo disso o pé andava mais que o corpo.</summary>
        public static float RITMO_MIN = 0.08f;
        /// <summary>26/11/2026 (ANDAR_NPCS): ritmo do clipe de correr na faixa em que o jogador o usa (Jogador.cs:771). Era 0,7…1,6.</summary>
        public static float RITMO_CORRER_MIN = 0.6f, RITMO_CORRER_MAX = 2.2f;
        /// <summary>26/11/2026 (ANDAR_NPCS): quem corre não vai mais rápido do que o clipe de correr aguenta no teto do ritmo (+10 %): acima disso
        /// as pernas não acompanham e o pé desliza. Ex.: empinador atrás de pipa pedia 5,4 m/s; com o corpo dele dá ~4,7 m/s.</summary>
        public static bool LIMITAR_VEL_AO_CLIPE = false; public static float FOLGA_VEL_CLIPE = 1.1f;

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
            if (LIMITAR_VEL_AO_CLIPE && velocidade > 3.2f && personagem != null) { float nat = personagem.VelocidadeNatural(animCorrer) ?? 0f; if (nat > 0.05f) velocidade = Mathf.Min(velocidade, Mathf.Max(3.3f, FOLGA_VEL_CLIPE * RITMO_CORRER_MAX * nat)); }   // 26/11 ANDAR_NPCS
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
            if (indo && speedNow <= VEL_ANDA)
            {
                if (!personagem.Ocupado && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
                return;
            }
            if (speedNow > 3.2f) personagem.Tocar(animCorrer, 0.25f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(animCorrer) ?? 5f), RITMO_CORRER_MIN, RITMO_CORRER_MAX));
            else if (speedNow > VEL_ANDA)
            {
                // degraus: a agente sobe/desce bem mais que numa rampa comum
                string a = v.y > speedNow * 0.3f && personagem.Tem("escada") ? "escada"
                    : v.y < -speedNow * 0.3f && personagem.Tem("escada_descer") ? "escada_descer" : animAndar;
                personagem.Tocar(a, 0.3f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(a) ?? 1.5f), RITMO_MIN, RITMO_CORRER_MAX /* 26/11 ANDAR_NPCS: teto do jogador (2,2; era 1,8); o piso fica 0,08 */)   /* 24/11 P04: o pé acompanha o corpo devagar */);
            }
            else if (!personagem.Ocupado && !indo && !travaAnim && personagem.Animacao != animParado) personagem.Tocar(animParado, 0.3f);
        }
    }
}
