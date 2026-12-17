using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Cão de quem passeia (modo 1: segue o dono a ~1,3 m, senta/abana o rabo quando ele para) ou da criança (modo 2: trota e
    /// corre em volta dela, para, abana o rabo). Estados do Animator do kit de cães (os mesmos do CaoDeRua). Some junto com o dono
    /// quando ele é recolhido. Longe da câmera (&gt; 60 m) só reposiciona de vez em quando.
    /// </summary>
    public class CaoDoDono : MonoBehaviour
    {
        Transform dono; Animator anim; Transform visual; int modo; float vTrote = 0.5f;
        NavMeshAgent ag; Renderer[] rends; string estado; float t, proximaTroca, angulo; Vector3 donoAntes; bool visivel = true;

        public void Configurar(Transform d, Animator a, int m, string raca)
        {
            dono = d; anim = a; modo = m; visual = a != null ? a.transform : transform;
            vTrote = raca == "germanshepherd" ? 0.735f : raca == "corgi" ? 0.49f : raca == "pug" ? 0.46f : 0.37f;
            gameObject.layer = Tri.CamadaMoradores;
            foreach (var tr in GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Tri.CamadaMoradores;
            rends = GetComponentsInChildren<Renderer>(true);
            if (NavMesh.SamplePosition(transform.position, out var h, 2f, NavMesh.AllAreas))
            {
                ag = gameObject.AddComponent<NavMeshAgent>();
                ag.radius = 0.25f; ag.height = 0.6f; ag.angularSpeed = 360f; ag.acceleration = 8f; ag.stoppingDistance = 0.3f;
                ag.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                ag.Warp(h.position);
            }
            angulo = Random.value * 360f; donoAntes = d.position;
            if (a != null) gameObject.AddComponent<ApoioNoChao>().Usar(a.transform, true, 0.6f);   // 23/11/2026 (P09): física única de apoio no chão
            Tocar("Parado");
        }

        void Tocar(string e, float tr = 0.25f) { if (anim == null || estado == e) return; estado = e; anim.CrossFadeInFixedTime(e, tr, 0); }

        bool DonoSumiu()
        {
            if (dono == null || !dono.gameObject.activeInHierarchy) return true;
            if (dono.GetComponent<GTA4.ControleMorador.Recolhido>() != null) return true;
            var agd = dono.GetComponent<AgendaNpc>(); return agd != null && agd.Escondido;
        }

        void Update()
        {
            if (anim == null) return;
            bool sumiu = DonoSumiu();
            if (sumiu == visivel) { visivel = !sumiu; foreach (var r in rends) if (r != null) r.enabled = visivel; }
            if (sumiu) { if (dono != null && ag != null && ag.isOnNavMesh) ag.Warp(dono.position); return; }
            var cam = Camera.main;
            bool longe = cam != null && (cam.transform.position - transform.position).sqrMagnitude > 60f * 60f;
            t += Time.deltaTime;
            if (longe && t < 1f) return;
            float dt = t; t = 0f;
            float vDono = (dono.position - donoAntes).magnitude / Mathf.Max(dt, 1e-3f); donoAntes = dono.position;
            Vector3 alvo;
            if (modo == 1) alvo = dono.position - dono.forward * 1.1f + dono.right * 0.7f;
            else
            {
                if (Time.time > proximaTroca) { proximaTroca = Time.time + Random.Range(4f, 9f); angulo += Random.Range(90f, 200f); }
                angulo += dt * 40f;
                var a = angulo * Mathf.Deg2Rad;
                alvo = dono.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.2f;
            }
            float dist = Vector3.Distance(new Vector3(alvo.x, 0, alvo.z), new Vector3(transform.position.x, 0, transform.position.z));
            if (longe && dist > 6f) { if (ag != null && ag.isOnNavMesh) ag.Warp(alvo); else transform.position = alvo; return; }
            float vel = modo == 2 ? (Time.time % 9f < 4f ? 1.9f : 0f) : Mathf.Clamp(dist * 1.6f, 0f, Mathf.Max(1.6f, vDono * 1.3f));
            if (dist < 0.35f) vel = 0f;
            if (ag != null && ag.isOnNavMesh) { ag.speed = Mathf.Max(0.1f, vel); ag.isStopped = vel <= 0f; if (vel > 0f) ag.SetDestination(alvo); }
            else if (vel > 0f)
            {
                var d = alvo - transform.position; d.y = 0f;
                transform.position += d.normalized * Mathf.Min(d.magnitude, vel * dt);
                if (ChaoMundo.Medir(transform.position, transform, out var chY))   // 23/11/2026 (P09): física única (era raio de 0,8/1,2 m)
                    transform.position = new Vector3(transform.position.x, chY, transform.position.z);
            }
            var v = ag != null ? ag.velocity : (alvo - transform.position);
            v.y = 0f;
            if (vel > 0.05f && v.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 360f * dt);
            // 23/11/2026 (P04, Eduardo: "até o cachorro também zoado"): o passo seguia a velocidade PEDIDA (vel), não a que o corpo
            // anda, e o teto 2,4× deixava o vira-lata/chihuahua (trote natural ~0,4 m/s) patinando atrás de um dono a 1,1–1,4 m/s
            // (precisava de 2,7–3,4×). Agora: velocidade real do agente, troca trote↔galope com folga (sem piscar) e teto 3,6×.
            float vReal = ag != null && ag.isOnNavMesh ? new Vector2(ag.velocity.x, ag.velocity.z).magnitude : vel;
            if (vel > 0.05f && vReal > 0.08f)
            {
                bool corre = estado == "Correr" ? vReal > 1.25f : vReal > 1.6f;
                Tocar(corre ? "Correr" : "Trote", 0.3f);
                anim.speed = Mathf.Clamp(vReal / (corre ? vTrote * 1.6f : vTrote * 1.1f), 0.5f, 3.6f);
            }
            else
            {
                anim.speed = 1f;
                var dj = dono.position - transform.position; dj.y = 0f;
                if (dj.sqrMagnitude > 1e-3f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dj), 180f * dt);
                Tocar(modo == 1 && vDono < 0.05f && Time.time % 20f > 12f ? "SentarIni" : "Rabo", 0.25f);
            }
        }
    }
}
