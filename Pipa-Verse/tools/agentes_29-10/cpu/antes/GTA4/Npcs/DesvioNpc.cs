using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.GTA4
{
    // NPC-17: desviar de carro/moto/bike (e do jogador correndo) — prevê o veículo 0,45 s à frente (NMBrace braceTargetPredictionTime);
    //          se ele vai passar a menos de 0,65–1 m: ágil dá o passo para fora do caminho (603); idoso/lento encolhe (412, precisa de animação).
    // NPC-18: desvios de rotina sempre ligados — pedestres/objetos/carros parados já são do NavMeshAgent + ObstaculosNpc; aqui: fogo (514)
    //          vira obstáculo recortado no NavMesh; e EXE-02: travado (516 afastar de obstáculo) e fora da NavMesh (960 voltar).
    [DefaultExecutionOrder(60)]
    public class DesvioNpc : MonoBehaviour
    {
        CerebroNpc cerebro; NavMeshAgent ag; float prox, proxDesvio, tTravado, tFora;
        Jogador jog; Vector3 jogAnt; float jogT;
        static readonly List<Motorista> viz = new List<Motorista>(32);
        const int PRIORIDADE = 68;   // ev 12 "vai ser atropelado"

        void Start() { cerebro = GetComponent<CerebroNpc>(); prox = Time.time + Random.value * 0.1f; }

        void Update()
        {
            if (cerebro == null) { cerebro = GetComponent<CerebroNpc>(); if (cerebro == null) return; }
            var c = cerebro.Contexto; if (c == null) return;
            if (Time.time < prox) return;
            float dt = 0.1f; prox = Time.time + dt;
            if (ag == null) ag = GetComponent<NavMeshAgent>();
            Travado(c, dt);
            if (Time.time < proxDesvio || c.Sentado) return;
            if (cerebro.Atual != null && cerebro.Atual.prioridade >= PRIORIDADE) return;
            var par = c.par; var meu = transform.position;

            // ---- veículos do trânsito (TrafegoCidade): segmento do carro agora → daqui a 0,45 s (+ meio comprimento)
            var tr = TrafegoCidade.Instancia;
            if (tr != null)
            {
                tr.Vizinhos(meu, viz);
                foreach (var mo in viz)
                {
                    if (mo == null || mo.v < 1.5f) continue;
                    var f = mo.frenteV; f.y = 0f;
                    var a = mo.pos - f * 2f; var b = mo.pos + f * (2f + mo.v * par.previsaoVeiculo);
                    float d = DistSegmento(meu, a, b);
                    if (d < par.distanciaBrace + par.margemDesvio + 0.9f && Mathf.Abs(mo.pos.y - meu.y) < 2f)
                    { Desviar(c, mo.pos, f, mo.gameObject, true); return; }
                }
            }

            // ---- jogador de bike/skate ou correndo (VidaNpc já reclama da "bike rente"; aqui só o corpo sai da frente)
            if (jog == null) jog = FindFirstObjectByType<Jogador>();
            if (jog != null)
            {
                var jp = jog.transform.position; float jdt = Time.time - jogT;
                if (jogT > 0f && jdt > 0.01f)
                {
                    var v = (jp - jogAnt) / jdt; v.y = 0f; float vel = v.magnitude;
                    if (vel > 3f && (jp - meu).sqrMagnitude < 15f * 15f)
                    {
                        var dir = v / vel; var b = jp + v * par.previsaoVeiculo;
                        float d = DistSegmento(meu, jp, b);
                        if (d < par.distanciaBrace + par.margemDesvio * 0.5f + 0.3f && Vector3.Dot(meu - jp, dir) > 0f)
                        { jogAnt = jp; jogT = Time.time; Desviar(c, jp, dir, jog.gameObject, false); return; }
                    }
                }
                jogAnt = jp; jogT = Time.time;
            }
        }

        void Desviar(ContextoNpc c, Vector3 origem, Vector3 frente, GameObject autor, bool carro)
        {
            proxDesvio = Time.time + c.par.intervaloDesvio;
            var lateral = Vector3.Cross(Vector3.up, frente).normalized;
            if (Vector3.Dot(transform.position - origem, lateral) < 0f) lateral = -lateral;   // sai para o lado em que já está
            var e = TabelaEventos.Padrao(TipoEvento.QuaseAtropelado); e.posicao = origem; e.autor = autor; e.vitima = gameObject; e.prioridade = PRIORIDADE;
            TarefaNpc t;
            bool agil = c.pers.agilidade >= 2.5f && !c.pers.Idoso && c.PodeAndar;
            if (agil) t = new TSairDoCaminho(lateral, 0.8f);
            else t = new TPoseReacao(IdTarefa.Encolher, 1.2f, () => origem);                     // precisa de animação (encolher)
            t.evento = e;
            if (!cerebro.Tentar(t, PRIORIDADE)) return;
            // reclamação: carro do trânsito → fala de quase atropelado; jogador → o VidaNpc já reclama da bike
            if (carro && c.rnd.NextDouble() < 0.5 + c.pers.pav * 0.4) c.Falar(c.Uma(FalasReacao.quaseAtropelado), true);
        }

        // EXE-02: 516 afastar-se quando trava; 960 voltar para a NavMesh principal.
        void Travado(ContextoNpc c, float dt)
        {
            if (ag == null || !ag.enabled) { tTravado = tFora = 0f; return; }
            if (!ag.isOnNavMesh)
            {
                tFora += dt;
                if (tFora >= c.par.tempoTravado && NavMesh.SamplePosition(transform.position, out var h, 4f, NavMesh.AllAreas)) { ag.Warp(h.position); tFora = 0f; }
                return;
            }
            tFora = 0f;
            bool querAndar = !ag.isStopped && ag.hasPath && !ag.pathPending && ag.remainingDistance > ag.stoppingDistance + 0.5f && ag.desiredVelocity.magnitude > 0.3f;
            if (querAndar && ag.velocity.magnitude < 0.05f) tTravado += dt; else tTravado = 0f;
            if (tTravado < c.par.tempoTravado || cerebro.Ocupado) return;
            tTravado = 0f;
            var lado = Vector3.Cross(Vector3.up, ag.desiredVelocity.normalized) * (c.rnd.NextDouble() < 0.5 ? 1f : -1f);
            var alvo = transform.position + lado * 1.5f - ag.desiredVelocity.normalized * 0.5f;
            var t = new TAndarAte(alvo, 1f, 3f) { };
            t.evento = new EventoUrbano { posicao = transform.position };
            cerebro.Tentar(t, 1);
        }

        static float DistSegmento(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = a.y = b.y = 0f;
            var ab = b - a; float l = ab.sqrMagnitude;
            float k = l > 1e-4f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l) : 0f;
            return Vector3.Distance(p, a + ab * k);
        }

        // ---------------- NPC-18 / 514: fogo vira obstáculo recortado (contornar fogo) enquanto o evento vive
        static bool ligadoFogo;
        public static void LigarFogo()
        {
            if (ligadoFogo) return; ligadoFogo = true;
            EventosUrbanos.AoAnunciar += e =>
            {
                if (e.tipo != TipoEvento.Fogo && e.tipo != TipoEvento.Explosao) return;
                var go = new GameObject("FogoObstaculo_GTA4");
                go.transform.position = e.posicao;
                var o = go.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Capsule; o.radius = e.tipo == TipoEvento.Fogo ? 1.2f : 2.5f; o.height = 2f; o.carving = true;
                Destroy(go, e.duracao + 8f);
            };
        }
    }
}
