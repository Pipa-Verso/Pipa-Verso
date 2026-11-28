using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // Esbarrão do jogador correndo: 21/10 (T06) o morador NÃO cai nem é empurrado fisicamente — só dá o passo para o lado
    // (TSairDoCaminho) e o VidaNpc reclama. Queda é só de golpe da luta e de atropelamento.
    public class EsbarraoJogador : MonoBehaviour
    {
        const float RAIO = 0.35f, ALCANCE = 0.45f, ESPERA = 1.5f;
        const int PRIORIDADE_DESVIO = 68;   // a mesma do DesvioNpc (ev 12 "vai ser atropelado")
        const float PASSO_LADO = 0.7f;      // m: um passo de adulto para o lado, andando (não corre 1,8 m como o desvio de carro)
        PipaVerse.Jogador j; Vector3 ant; bool temAnt; float tAcum;
        readonly Dictionary<int, float> ultimo = new Dictionary<int, float>();
        static readonly Collider[] buf = new Collider[8];

        void Awake() { j = GetComponent<PipaVerse.Jogador>(); }

        void Update()
        {
            if (j == null || j.congelado) { temAnt = false; return; }
            float dt = Time.deltaTime; tAcum += dt;
            if (tAcum < 0.05f) return;
            var p = transform.position;
            if (!temAnt) { ant = p; temAnt = true; tAcum = 0f; return; }
            var vel = p - ant; vel.y = 0f; vel /= tAcum; ant = p; tAcum = 0f;
            float v = vel.magnitude;
            var g = ParametrosQueda.Padrao.gatilhos;
            if (v < g.esbarraoVelocidadeMin) return;
            var dir = vel / v;
            var centro = p + Vector3.up * 1.0f + dir * ALCANCE;
            int n = Physics.OverlapSphereNonAlloc(centro, RAIO, buf, 1 << Tri.CamadaMoradores, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var m = buf[i].GetComponentInParent<Morador>(); if (m == null) continue;
                int id = m.GetInstanceID();
                if (ultimo.TryGetValue(id, out float t0) && Time.time - t0 < ESPERA) continue;
                var paraEle = m.transform.position - p; paraEle.y = 0f;
                if (paraEle.sqrMagnitude < 1e-4f || Vector3.Dot(paraEle.normalized, dir) < 0.3f) continue;   // só quem está à frente
                ultimo[id] = Time.time;
                // 21/10 (T06, Eduardo: "os NPCs estão caindo só de eu passar correndo por eles, sendo lançados pra longe").
                // Antes: CorpoAtivo.Empurrar(70 kg × vRel × 0,6) — a 5,2 m/s contra quem vinha a 1,4 m/s = 277 N·s, 60 % no peito
                // (13,3 kg) → 12,5 m/s no peito → passava do somersaultAngle → Cair (lançado). Mais o evento Empurrado (EvDano →
                // combate) e, sem vaga física, ReacaoNpc.Atingir (o 3º esbarrão = CAIR). Esbarrão de quem passa NÃO derruba:
                // o morador só dá o passo para o lado (TSairDoCaminho, 603) — a reclamação já é do VidaNpc (dist < 0,75 m).
                // Queda fica só para golpe da luta e atropelamento (GatilhosCorpo.Golpe / Atropelar).
                SairDoCaminho(m, p, dir, paraEle);
            }
        }

        // passo para o lado em que o morador já está (como o DesvioNpc faz com o jogador correndo)
        void SairDoCaminho(Morador m, Vector3 deOnde, Vector3 dir, Vector3 paraEle)
        {
            var cer = m.GetComponent<CerebroNpc>(); if (cer == null) return;
            var ctx = cer.Contexto; if (ctx == null || !ctx.PodeAndar) return;
            var lado = Vector3.Cross(Vector3.up, dir).normalized;
            if (Vector3.Dot(paraEle, lado) < 0f) lado = -lado;
            var e = TabelaEventos.Padrao(TipoEvento.QuaseAtropelado); e.posicao = deOnde; e.autor = gameObject; e.vitima = m.gameObject; e.prioridade = PRIORIDADE_DESVIO;
            var t = new TSairDoCaminho(lado, 0.8f, PASSO_LADO); t.evento = e;
            cer.Tentar(t, PRIORIDADE_DESVIO);
        }
    }
}
