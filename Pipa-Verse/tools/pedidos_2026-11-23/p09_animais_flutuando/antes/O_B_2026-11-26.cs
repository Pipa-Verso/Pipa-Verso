using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// Um bicho da mata: anda pelo NavMesh em volta de casa (a animação acompanha a velocidade real, sem o pé escorregar), para,
    /// faz o gesto dele (comer/fuçar/cavar/cheirar), a capivara às vezes deita; se o jogador chega perto (&lt; 4 m) foge depressa.
    /// A onça (passeia e foge): anda, lambe/espreguiça, deita e às vezes rola de lado; se o jogador chega perto (&lt; 9 m) ela
    /// levanta se estiver deitada, vira para ele, encara rosnando e depois vai embora andando.
    /// 28/10/2026 (T28): separado do FaunaMata.cs (um MonoBehaviour por arquivo). COLEIRA: nenhum destino (passeio ou fuga) fica a
    /// mais de 1,3 × raio da casa do bicho — a onça nasce a ≥ 80 m de casa/rua/praça e, com raio 18 m, nunca chega a menos de
    /// ~52 m delas (medido em gera_pontos.py). Fora do horário de pico (ex.: capivara de dia) o bicho está DESCANSANDO: deita mais.
    /// </summary>
    public class BichoMata : MonoBehaviour
    {
        enum Fase { Parado, Andando, Extra, Deitando, Deitado, Levantando, Fugindo, Rolando, DeLado, Desrolando, Encarando }
        FaunaMata.Especie esp; float esc, raio; Vector3 casa; System.Random rnd;
        Animator anim; NavMeshAgent ag; Transform jogador;
        Fase fase; float fim, ultEncarar = -999f; string tocando; bool descansando;
        const float COLEIRA = 1.3f;
        readonly Dictionary<string, float> dur = new Dictionary<string, float>();

        float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        // duração do clipe (onça); os outros bichos mantêm os tempos aprovados de antes
        float D(string clip, float padrao) => esp.onca && dur.TryGetValue(clip, out var d) ? d : padrao;

        public void Configurar(FaunaMata.Especie e, float escala, Vector3 casa_, float raio_, int semente, bool descansando_ = false)
        {
            esp = e; esc = escala; casa = casa_; raio = raio_; rnd = new System.Random(semente); descansando = descansando_;
            anim = GetComponentInChildren<Animator>();
            // 23/11/2026 (P09): a altura vem do chão real (física única ChaoMundo), não do NavMesh — capivara flutuando na foto
            if (anim != null)
            {
                float comp = 0f; foreach (var r in GetComponentsInChildren<Renderer>()) comp = Mathf.Max(comp, Mathf.Max(r.bounds.size.x, r.bounds.size.z));
                gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, comp * 0.6f);
            }
            if (anim != null && anim.runtimeAnimatorController != null) foreach (var c in anim.runtimeAnimatorController.animationClips) dur[c.name] = c.length;
            ag = gameObject.AddComponent<NavMeshAgent>();
            ag.radius = (e.raioAg > 0f ? e.raioAg : 0.12f) * esc; ag.height = (e.altAg > 0f ? e.altAg : 0.4f) * esc; ag.baseOffset = 0f;
            ag.angularSpeed = e.onca ? 110f : 240f; ag.acceleration = e.onca ? 1.5f : 3f;
            ag.autoBraking = true; ag.stoppingDistance = 0.1f; ag.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            var j = Jogador.Atual; if (j != null) jogador = j.transform;
            Tocar("Parado", 0f, Rand(0f, 1f)); Entrar(Fase.Parado);
        }

        void Tocar(string clip, float trans, float inicio = 0f)
        {
            if (anim == null || tocando == clip) return;
            tocando = clip;
            if (trans <= 0f) anim.Play(clip, 0, inicio); else anim.CrossFadeInFixedTime(clip, trans, 0, 0f);
        }

        void Entrar(Fase f)
        {
            fase = f;
            switch (f)
            {
                case Fase.Parado: ag.isStopped = true; Tocar("Parado", 0.25f); anim.speed = 1f; fim = Time.time + Rand(3f, 9f); break;
                case Fase.Andando:
                    {
                        var q = casa + Quaternion.Euler(0f, Rand(0f, 360f), 0f) * Vector3.forward * Rand(raio * 0.2f, raio);
                        if (!NavMesh.SamplePosition(q, out var h, 4f, NavMesh.AllAreas)) { Entrar(Fase.Parado); return; }
                        ag.speed = esp.vAndar * esc; ag.isStopped = false; ag.SetDestination(h.position);
                        Tocar("Andar", 0.2f); fim = Time.time + 40f; break;
                    }
                case Fase.Extra:
                    {
                        var c = esp.extra2 != null && Rand(0f, 1f) < 0.4f ? esp.extra2 : esp.extra;
                        ag.isStopped = true; Tocar(c, 0.2f); anim.speed = 1f; fim = Time.time + D(c, 4.2f); break;      // 96 q a 24 fps
                    }
                case Fase.Deitando: ag.isStopped = true; Tocar("Deitar", 0.15f); anim.speed = 1f; fim = Time.time + D("Deitar", 40f / 24f); break;
                case Fase.Deitado: tocando = "Deitado"; fim = Time.time + (descansando ? Rand(40f, 120f) : Rand(15f, 40f)); break;                                    // o Animator passa sozinho para Deitado
                case Fase.Levantando: Tocar("Levantar", 0.1f); anim.speed = 1.4f; fim = Time.time + D("Levantar", 40f / 24f) / 1.4f; break;
                case Fase.Rolando: Tocar("Rolar", 0.1f); anim.speed = 1f; fim = Time.time + D("Rolar", 3f); break;              // o Animator passa sozinho para DeLado
                case Fase.DeLado: tocando = "DeLado"; fim = Time.time + Rand(12f, 30f); break;
                case Fase.Desrolando: Tocar("Desrolar", 0.1f); anim.speed = 1.3f; fim = Time.time + D("Desrolar", 3f) / 1.3f; break; // → Deitado
                case Fase.Encarando:
                    ag.isStopped = true; ag.ResetPath(); Tocar("Encarar", 0.25f); anim.speed = 1f; fim = Time.time + D("Encarar", 5.5f) - 0.3f; ultEncarar = Time.time; break;
                case Fase.Fugindo:
                    {
                        float dist = esp.onca ? 18f : 10f;
                        var longe = transform.position + (transform.position - jogador.position).normalized * dist;
                        // coleira: a fuga não leva o bicho para fora da área dele (a onça nunca desce para perto da cidade)
                        var dc = longe - casa; dc.y = 0f;
                        if (dc.magnitude > raio * COLEIRA) longe = casa + dc.normalized * raio * COLEIRA + Vector3.up * (longe.y - casa.y);
                        if (!NavMesh.SamplePosition(longe, out var h, 5f, NavMesh.AllAreas)) h.position = transform.position;
                        ag.speed = esp.vAndar * esc * (esp.onca ? 1.6f : 3f); ag.isStopped = false; ag.SetDestination(h.position);   // a onça vai embora andando, sem correr
                        Tocar("Andar", 0.25f); fim = Time.time + (esp.onca ? 20f : 6f); break;
                    }
            }
        }

        void Update()
        {
            if (anim == null || ag == null || !ag.isOnNavMesh) return;
            // a passada acompanha a velocidade real do corpo
            if (fase == Fase.Andando || fase == Fase.Fugindo) anim.speed = Mathf.Clamp(ag.velocity.magnitude / Mathf.Max(0.01f, esp.vAndar * esc), 0.2f, 3.2f);
            float alcance = esp.onca ? 9f : 4f;
            bool perto = jogador != null && (jogador.position - transform.position).sqrMagnitude < alcance * alcance;
            if (perto && fase != Fase.Fugindo && fase != Fase.Levantando && fase != Fase.Encarando && fase != Fase.Rolando && fase != Fase.Desrolando)
            {
                if (fase == Fase.DeLado) Entrar(Fase.Desrolando);
                else if (fase == Fase.Deitado || fase == Fase.Deitando) Entrar(Fase.Levantando);
                else if (esp.onca && Time.time - ultEncarar > 25f) Entrar(Fase.Encarando);
                else Entrar(Fase.Fugindo);
                return;
            }
            switch (fase)
            {
                case Fase.Parado:
                    if (Time.time < fim) break;
                    float x = Rand(0f, 1f);
                    if (esp.deita && x < (esp.onca ? 0.3f : descansando ? 0.6f : 0.15f)) Entrar(Fase.Deitando); else if (x < 0.45f) Entrar(Fase.Extra); else Entrar(Fase.Andando);
                    break;
                case Fase.Andando:
                case Fase.Fugindo:
                    if (!ag.pathPending && (ag.remainingDistance <= ag.stoppingDistance + 0.05f || Time.time > fim)) Entrar(Fase.Parado);
                    break;
                case Fase.Extra: if (Time.time >= fim) { tocando = "Parado"; Entrar(Fase.Parado); } break;
                case Fase.Deitando: if (Time.time >= fim) Entrar(Fase.Deitado); break;
                case Fase.Deitado:
                    if (Time.time < fim) break;
                    if (esp.onca && Rand(0f, 1f) < 0.5f) Entrar(Fase.Rolando); else Entrar(Fase.Levantando);
                    break;
                case Fase.Levantando: if (Time.time >= fim) { tocando = "Parado"; Entrar(Fase.Parado); } break;
                case Fase.Rolando: if (Time.time >= fim) Entrar(Fase.DeLado); break;
                case Fase.DeLado: if (Time.time >= fim) Entrar(Fase.Desrolando); break;
                case Fase.Desrolando:
                    if (Time.time >= fim) { tocando = "Deitado"; fase = Fase.Deitado; anim.speed = 1f; fim = Time.time + Rand(4f, 12f); }
                    break;
                case Fase.Encarando:
                    {
                        // vira devagar para o jogador enquanto rosna (só o corpo gira; as patas do clipe ficam paradas)
                        if (jogador != null)
                        {
                            var d = jogador.position - transform.position; d.y = 0f;
                            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 70f * Time.deltaTime);
                        }
                        if (Time.time >= fim) { tocando = "Parado"; Entrar(Fase.Fugindo); }
                        break;
                    }
            }
        }
    }
}
