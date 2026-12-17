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

        /// <summary>Liga a navegação na rota (pontos na calçada). Devolve false se não houver NavMesh perto.</summary>
        public bool Iniciar(List<Vector3> pontos, float vel)
        {
            m = GetComponent<Morador>(); p = GetComponent<Personagem>(); reacao = GetComponent<ReacaoNpc>(); cc = GetComponent<CharacterController>();
            if (pontos == null || pontos.Count < 2) return false;
            if (!NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas)) return false;
            rota = pontos; velocidade = vel;
            if (cc != null) cc.enabled = false;
            ag = gameObject.GetComponent<NavMeshAgent>(); if (ag == null) ag = gameObject.AddComponent<NavMeshAgent>();
            ag.radius = RAIO * Mathf.Max(0.6f, transform.lossyScale.x); ag.height = 1.7f; ag.baseOffset = 0f;
            ag.speed = vel; ag.acceleration = 3.5f; ag.angularSpeed = 0f; ag.updateRotation = false; ag.autoBraking = true;
            ag.stoppingDistance = 0.25f; ag.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            ag.avoidancePriority = 30 + rnd.Next(40);
            ag.Warp(hit.position);
            m.rotaPropria = true;
            yaw = Tri.YawDe(transform);
            // começa no ponto da rota mais perto, para a frente
            float melhor = float.MaxValue;
            for (int i = 0; i < rota.Count; i++) { float d = (rota[i] - transform.position).sqrMagnitude; if (d < melhor) { melhor = d; alvo = i; } }
            Proximo();
            return true;
        }

        void Proximo()
        {
            alvo = (alvo + 1) % rota.Count;
            if (ag.isOnNavMesh) ag.SetDestination(rota[alvo]);
        }

        void Update()
        {
            if (ag == null) return;
            float dt = Time.deltaTime;
            if (revide == null) revide = GetComponent<RevideNpc>();
            bool foraDaNavegacao = (reacao != null && reacao.Ativo) || (revide != null && revide.Ativo);
            if (foraDaNavegacao) { if (ag.enabled) ag.enabled = false; return; }
            if (!ag.enabled)
            {
                ag.enabled = true;
                if (NavMesh.SamplePosition(transform.position, out var h, 2f, NavMesh.AllAreas)) ag.Warp(h.position);
                m.rotaPropria = true; yaw = Tri.YawDe(transform);
                if (ag.isOnNavMesh) ag.SetDestination(rota[alvo]);
            }
            if (!ag.isOnNavMesh) return;
            var info = m.info;
            if (espera > 0f)
            {
                espera -= dt; ag.isStopped = true;
                if (p != null) p.Tocar(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : "idle_peso", 0.4f);
                if (espera <= 0f) { ag.isStopped = false; Proximo(); }
                return;
            }
            if (!ag.pathPending && ag.remainingDistance <= ag.stoppingDistance + 0.15f)
            {
                // parada rara no caminho (olha a rua) — a maioria segue direto
                if (rnd.NextDouble() < 0.06) espera = 2f + (float)rnd.NextDouble() * 4f; else Proximo();
            }
            // gira para onde anda (suave) e anima pela velocidade real
            var v = ag.velocity; v.y = 0f; float vel = v.magnitude;
            if (vel > 0.15f) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(v) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f)) * Mathf.Deg2Rad;
            transform.rotation = Tri.Rot(yaw);
            if (p != null)
            {
                if (vel > 0.15f)
                {
                    string a = info != null && !string.IsNullOrEmpty(info.andar) ? info.andar : "andar";
                    float nat = p.VelocidadeNatural(a) ?? 1.4f;
                    p.Tocar(a, 0.3f, Mathf.Clamp(vel / Mathf.Max(0.3f, nat), 0.5f, 1.6f));
                }
                else p.Tocar(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : "idle_peso", 0.4f);
            }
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("ObstaculosNpc").AddComponent<ObstaculosNpc>();
        }

        void Update()
        {
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 3f;
            foreach (var b in FindObjectsByType<Bicicleta>(FindObjectsSortMode.None)) Garantir(b.gameObject, true);
            var pov = GameObject.Find("PovoamentoCidade");
            if (pov != null) foreach (Transform t in pov.transform) if (t.GetComponentInChildren<Renderer>() != null && t.GetComponent<Morador>() == null && (t.name.ToLowerInvariant().Contains("carro") || t.GetComponentsInChildren<Renderer>().Length > 3)) Garantir(t.gameObject, true);
            var j = FindFirstObjectByType<Jogador>();
            if (j != null && j.GetComponent<NavMeshObstacle>() == null)
            {
                var o = j.gameObject.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Capsule; o.radius = 0.35f; o.height = 1.7f; o.center = Vector3.up * 0.85f; o.carving = false;
            }
        }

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
