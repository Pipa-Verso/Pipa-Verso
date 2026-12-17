using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // NPC-25 (Scenarios.dat) / EXE-05 (atratores): ponto do cenário que "anuncia" quantas pessoas cabem fazendo o quê, em que horário.
    // Coloque na cena (GameObject vazio) — ex.: roda na laje (Grupo), degrau da escadaria, barraca do pastel (Vitrine, sai em 5–7),
    // poste do celular, campinho (Grupo 8–20 h), soltar pipa na laje (16–18 h, máx 3 em 10 m), bar à noite (17–24 h), marquise (abrigo).
    public class PontoCenario : MonoBehaviour
    {
        public enum Tipo { Parado, Grupo, Celular, Vitrine, Abrigo }

        [Tooltip("Task(...) do Scenarios.dat: Parado=Stationary, Grupo=Group (roda conversando), Celular=PayPhone/Mobile, Vitrine=ShopBrowsing, Abrigo=Shelter (959)")]
        public Tipo tipo = Tipo.Parado;
        [Tooltip("StartEnd(h1,h2) — horário do jogo (CicloDiaNoite.Hora). Atravessa a meia-noite se início > fim.")]
        public float horaInicio = 0f, horaFim = 24f;
        [Tooltip("MaxInRange(n, raio)")] public int maxNoRaio = 1; public float raioLotacao = 3f;
        [Tooltip("WillAttractPeds: puxa quem passa andando")] public bool atraiPassantes = true;
        [Tooltip("m — de onde puxa quem passa")] public float raioAtracao = 8f;
        [Tooltip("TimeTillPedLeaves (minutos de jogo; 1 h real = 1 dia → 1 min de jogo = 2,5 s)")] public Vector2 minutosAteSair = new Vector2(5f, 7f);
        public float segundosPorMinutoDeJogo = 2.5f;
        [Tooltip("Prob(p)")] [Range(0, 1)] public float probabilidade = 0.5f;
        [Tooltip("BlockModel: slugs que nunca usam")] public string[] slugsBloqueados = new string[0];
        [Tooltip("SetSpecificModel: só estes slugs (vazio = todos)")] public string[] somenteSlugs = new string[0];
        [Tooltip("Para onde olham (vitrine/roda). Vazio = centro do ponto.")] public Transform olharPara;

        public static readonly List<PontoCenario> Todos = new List<PontoCenario>();
        readonly List<CerebroNpc> ocupantes = new List<CerebroNpc>();
        int orador; float proxTroca;

        void OnEnable() { Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); }

        public bool NoHorario()
        {
            float h = CicloDiaNoite.Hora;
            return horaInicio <= horaFim ? h >= horaInicio && h < horaFim : h >= horaInicio || h < horaFim;
        }

        public bool Aceita(CerebroNpc cb)
        {
            if (cb == null || !NoHorario() || ocupantes.Contains(cb)) return false;
            ocupantes.RemoveAll(o => o == null || !(o.Atual is TUsarCenario u && u.Ponto == this));
            if (ocupantes.Count >= Mathf.Max(1, maxNoRaio)) return false;
            string slug = cb.Personalidade?.slug;
            if (slug != null) foreach (var s in slugsBloqueados) if (s == slug) return false;
            if (somenteSlugs.Length > 0) { bool ok = false; foreach (var s in somenteSlugs) if (s == slug) ok = true; if (!ok) return false; }
            return true;
        }

        public Vector3 Vaga(int i)
        {
            if (tipo != Tipo.Grupo || maxNoRaio <= 1) return transform.position;
            float ang = 360f * i / Mathf.Max(3, maxNoRaio);
            return transform.position + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * Mathf.Min(raioLotacao, 0.9f + 0.18f * maxNoRaio);
        }

        public int Entrar(CerebroNpc cb) { ocupantes.Add(cb); return ocupantes.Count - 1; }
        public void Sair(CerebroNpc cb) { ocupantes.Remove(cb); }
        public Vector3 Foco => olharPara != null ? olharPara.position : transform.position;

        // NPC-26a: roda parada — quem fala alterna a cada 4–6 s (gesto Gesticular + balão).
        public bool EOrador(CerebroNpc cb)
        {
            if (ocupantes.Count == 0) return false;
            if (Time.time >= proxTroca) { orador = (orador + 1 + Random.Range(0, Mathf.Max(1, ocupantes.Count - 1))) % ocupantes.Count; proxTroca = Time.time + Random.Range(4f, 6f); }
            return orador < ocupantes.Count && ocupantes[orador] == cb;
        }
        public int Lotacao => ocupantes.Count;

        // Ponto livre mais perto (atratores) — usado pelo AmbienteNpc.
        public static PontoCenario Achar(CerebroNpc cb, Vector3 pos, bool soAbrigo)
        {
            PontoCenario melhor = null; float md = float.MaxValue;
            foreach (var p in Todos)
            {
                if (p == null || (soAbrigo ? p.tipo != Tipo.Abrigo : (!p.atraiPassantes || p.tipo == Tipo.Abrigo))) continue;
                float d = (p.transform.position - pos).sqrMagnitude, r = soAbrigo ? 25f : p.raioAtracao;
                if (d > r * r || d >= md || !p.Aceita(cb)) continue;
                md = d; melhor = p;
            }
            return melhor;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.5f); Gizmos.DrawWireSphere(transform.position, raioLotacao);
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.3f); Gizmos.DrawWireSphere(transform.position, raioAtracao);
        }
    }

    // 350/355/363/959: ir até o ponto, ficar lá fazendo a atividade e sair (NPC-25/26, EXE-05).
    public class TUsarCenario : TarefaComplexa
    {
        public override IdTarefa Id => ponto.tipo == PontoCenario.Tipo.Grupo ? IdTarefa.Conversa : ponto.tipo == PontoCenario.Tipo.Celular ? IdTarefa.ConversaCelular : IdTarefa.Cenario;
        readonly PontoCenario ponto; readonly CerebroNpc dono; int vaga;
        public PontoCenario Ponto => ponto;
        public TUsarCenario(PontoCenario p, CerebroNpc dono) { ponto = p; this.dono = dono; }
        public override void Iniciar(ContextoNpc c) { vaga = ponto.Entrar(dono); base.Iniciar(c); }
        protected override TarefaNpc CriarProxima(ContextoNpc c, int i)
        {
            if (i == 0) return new TAndarAte(ponto.Vaga(vaga), 1f, 25f, ponto.Foco);
            if (i == 1) return new TFicarNoPonto(ponto, dono, c.Aleatorio(ponto.minutosAteSair.x, ponto.minutosAteSair.y) * ponto.segundosPorMinutoDeJogo);
            return null;
        }
        public override void Terminar(ContextoNpc c) { base.Terminar(c); ponto.Sair(dono); }
    }

    public class TFicarNoPonto : TarefaNpc
    {
        public override IdTarefa Id => IdTarefa.Cenario;
        readonly PontoCenario ponto; readonly CerebroNpc dono; readonly float dur; float proxFala; bool falando;
        public TFicarNoPonto(PontoCenario p, CerebroNpc dono, float dur) { ponto = p; this.dono = dono; this.dur = dur; }
        public override void Iniciar(ContextoNpc c)
        {
            base.Iniciar(c); c.Parar();
            if (ponto.tipo == PontoCenario.Tipo.Celular) c.Gesto(Gestos.Celular, dur);
            proxFala = c.Agora + c.Aleatorio(1f, 3f);
        }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            var foco = ponto.Foco;
            c.VirarPara(foco, dt); c.olharPara = foco + Vector3.up * 1.2f;
            if (ponto.tipo == PontoCenario.Tipo.Grupo)
            {
                bool vez = ponto.EOrador(dono);
                if (vez && !falando && c.Agora >= proxFala)
                {
                    falando = true; proxFala = c.Agora + c.Aleatorio(4f, 6f);
                    var l = c.vida?.ficha?.falas?.conversa;
                    if (c.Falar(c.Uma(l), true, 3f)) c.Gesto(Gestos.Gesticular, 3.4f);
                }
                if (!vez) falando = false;
            }
            return Decorrido(c) >= dur ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
    }
}
