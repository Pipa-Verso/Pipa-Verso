using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// POP-06 / POP-10: executa um cenário num morador (posto pelo GerenteCenarios). Usa só o que já existe:
    /// NavegacaoNpc (ir até o ponto), Personagem ("idle_peso", "sentar", "sentado", "levantar"), GestosNpc (6 gestos aprovados) e
    /// as falas da ficha (VidaNpc). Ritmo do Ambient.dat no estado Scenario: avalia a cada 2 s, 20 % de chance de um gesto;
    /// objeto na mão em 100 % (gestoHabito). Sai quando acaba o tempo (TimeTillPedLeaves / duração), quando sai do horário,
    /// quando um evento urbano importante acontece perto (EventosUrbanos — a reação é da frente de IA) ou quando se irrita.
    /// </summary>
    public class OcupanteCenario : MonoBehaviour
    {
        enum Estado { Indo, Fazendo, Saindo }

        public PontoCenarioPop ponto;
        public TipoCenario tipo;
        public Vector3 alvo; public float yawAlvo;               // posição no chão e guinada (radianos, convenção Tri)
        public List<OcupanteCenario> grupo;                      // Group: todos da roda (o mesmo objeto de lista)
        public Vector3 centroGrupo;

        AgendaNpc ag; NavegacaoNpc nav; Morador m; Personagem p; GestosNpc gestos; VidaNpc vida;
        Estado estado; float tFim, tFase, proximoRitmo, proximaFala, proximoEvento;
        Vector3 chegada, levDe, raiz0; bool sentou;   // levDe: 22/11/2026 (T29) de onde levanta (assento) até a chegada
        readonly System.Random rnd = new System.Random();

        public static readonly List<OcupanteCenario> todos = new List<OcupanteCenario>();
        public bool Fazendo => estado == Estado.Fazendo;

        /// <summary>Começa o cenário. andando = vem pela calçada (WillAttractPeds); senão já nasce no ponto (fora da vista).</summary>
        public void Iniciar(AgendaNpc a, PontoCenarioPop pt, TipoCenario t, Vector3 pos, float yaw, bool andando)
        {
            ag = a; ponto = pt; tipo = t; alvo = pos; yawAlvo = yaw;
            nav = GetComponent<NavegacaoNpc>(); m = GetComponent<Morador>(); p = GetComponent<Personagem>(); gestos = GetComponent<GestosNpc>(); vida = GetComponent<VidaNpc>();
            ControleMorador.Assumir(ag);
            if (pt != null) { pt.ocupantes.Add(this); if (pt.lugar != null) pt.lugar.ocupado++; }
            todos.Add(this);
            // 29/11/2026 (i11, Eduardo: "npc sentado errado", "nenhum NPC desliza sentado"): no banco, com os clipes de cadeira, o caminho
            // termina EXATAMENTE onde o cadeira_sentar começa em pé (AssentoNpc.Chegada, a 2 cm) — o mesmo da AgendaNpc. Antes ia à chegada
            // de sempre (0,45 m à frente da borda) e parava a até 0,45 m dela; a raiz então era arrastada até o referencial do assento em
            // MISTURA_RAIZ (0,25 s) já no clipe de sentar: o corpo deslizava sentando e ficava fora do lugar.
            bool bancoClipes = t.tarefa == TarefaCenario.Sentado && pt != null && pt.lugar != null && pt.lugar.tipo == LugaresCidade.Tipo.Banco && AssentoNpc.Clipes(p);
            var ir = bancoClipes ? AssentoNpc.Chegada(pt.lugar, p) : pos;
            if (andando)
            {
                if (bancoClipes) nav.IrParaExato(ir, AssentoNpc.PARAR_NO_BANCO); else nav.IrPara(ir);
                estado = Estado.Indo;
            }
            else
            {
                nav.Suspender(true); m.Reposicionar(ir, yaw); nav.Suspender(false); nav.IrPara(ir);
                Chegar();
            }
            proximoEvento = Time.time + 0.5f;
        }

        void Chegar()
        {
            estado = Estado.Fazendo; tFase = 0f; chegada = transform.position;
            float dur = tipo.tempoAteSair > 0f ? tipo.tempoAteSair : Mathf.Lerp(tipo.duracao.x, tipo.duracao.y, (float)rnd.NextDouble());
            tFim = Time.time + dur;
            nav.AgendaAnima = true;
            nav.OlharParado = yawAlvo;
            if (tipo.tarefa == TarefaCenario.Sentado) { nav.Suspender(true); if (AssentoNpc.Clipes(p)) raiz0 = AssentoNpc.RaizDe(transform.position, yawAlvo, p); p?.Tocar(AssentoNpc.Nome(p, "sentar"), AssentoNpc.Clipes(p) ? 0f : 0.25f); }   // P04 SENTAR v3
            else if (tipo.tarefa != TarefaCenario.Passear) p?.Tocar(Animacao(), 0.4f);
            if (gestos != null && tipo.gestoHabito != GestoCenario.Nenhum) gestos.Tocar(tipo.gestoHabito.Gesto(), Mathf.Min(dur, 20f + (float)rnd.NextDouble() * 20f));
            proximoRitmo = Time.time + 2f; proximaFala = Time.time + 1f + (float)rnd.NextDouble() * 6f;
            if (tipo.tarefa == TarefaCenario.Passear) nav.IrPara(null);       // Wandering: anda pela volta dele (gari)
        }

        /// <summary>A animação que falta (gancho) se existir; senão a parada padrão que já existe.</summary>
        string Animacao()
        {
            if (p != null && !string.IsNullOrEmpty(tipo.animacaoDesejada) && p.Tem(tipo.animacaoDesejada)) return tipo.animacaoDesejada;
            return string.IsNullOrEmpty(tipo.animacaoParado) ? "idle_peso" : tipo.animacaoParado;
        }

        void Update()
        {
            if (ag == null || nav == null) { Destroy(this); return; }
            tFase += Time.deltaTime;
            switch (estado)
            {
                case Estado.Indo:
                    if (nav.Chegou) Chegar();
                    else if (nav.SemCaminho || tFase > 45f) Encerrar(true);
                    break;
                case Estado.Fazendo: Fazer(); break;
                case Estado.Saindo:
                    {
                        // 22/11/2026 (T29, Eduardo: "ficaram dentro do banco quando se levantaram"): o "levantar" é no lugar; o corpo
                        // vai do assento até a chegada (à frente do banco) junto com o clipe, como o Morador/RecolherNoite/AgendaNpc.
                        // Antes ficava de pé no meio do assento por 1,4 s e o Suspender(false) o jogava para o NavMesh mais perto.
                        float d = p != null ? Mathf.Max(0.5f, p.Duracao(AssentoNpc.Nome(p, "levantar"))) : 1.4f;
                        float kLev = Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)));
                        if (tipo.tarefa == TarefaCenario.Sentado) { m.Reposicionar(AssentoNpc.Clipes(p) ? levDe : Vector3.Lerp(levDe, chegada, kLev), yawAlvo); AssentoNpc.Sentar(gameObject, ponto != null ? ponto.lugar : null, 1f - kLev); }   // P04
                        if (tFase >= d)
                        {
                            if (tipo.tarefa == TarefaCenario.Sentado)
                            {
                                if (AssentoNpc.Clipes(p)) { p.Tocar("idle_peso", 0f); m.Reposicionar(AssentoNpc.EmPe(levDe, yawAlvo, p), yawAlvo); }   // v3
                                else m.Reposicionar(chegada, yawAlvo);
                            }
                            Encerrar(true);
                        }
                    }
                    break;
            }
        }

        void Fazer()
        {
            // motivos para largar o cenário
            bool sair = Time.time >= tFim || (ponto != null && !ponto.NaHora(CicloDiaNoite.Hora));
            if (vida != null && vida.Irritacao >= 0.6f) sair = true;
            if (Time.time >= proximoEvento)
            {
                proximoEvento = Time.time + 0.5f;
                var olhos = transform.position + Vector3.up * 1.6f;
                if (EventosUrbanos.MaisImportantePara(olhos, transform.forward, 200f, out var e) && e.prioridade >= 2) sair = true;
            }
            if (sair) { Sair(); return; }

            if (tipo.tarefa == TarefaCenario.Sentado)
            {
                // desliza do ponto de chegada para o assento, como o AgendaNpc no banco; offset do tipo (POP-06).
                // 22/11/2026 (T29): junto com o "sentar" (antes 0,6 s: chegava ao assento quase em pé, canelas dentro do banco)
                float dsSentar = p != null ? Mathf.Max(0.5f, p.Duracao(AssentoNpc.Nome(p, "sentar"))) : 1.5f;
                float u = Tri.Smooth(Mathf.Clamp01(tFase / (dsSentar * 0.8f)));
                var rot = Tri.Rot(yawAlvo);
                var baseAssento = ponto != null && ponto.assento.HasValue ? ponto.assento.Value : alvo;
                var assento = baseAssento + rot * new Vector3(tipo.offset.x, 0f, tipo.offset.z) + Vector3.up * tipo.offset.y;
                m.Reposicionar(AssentoNpc.Clipes(p) ? Vector3.Lerp(raiz0, AssentoNpc.Raiz(assento, chegada.y, yawAlvo, p), Mathf.Clamp01(tFase / AssentoNpc.MISTURA_RAIZ)) : Vector3.Lerp(chegada, assento, u), yawAlvo);   // v3: sem deslize até o assento
                if (ponto != null && ponto.lugar != null && ponto.lugar.tipo == LugaresCidade.Tipo.Banco) AssentoNpc.Sentar(gameObject, ponto.lugar, u);   // 23/11/2026 (P04)
                float ds = p != null ? p.Duracao(AssentoNpc.Nome(p, "sentar")) : 1.5f;
                if (!sentou && tFase > ds) { sentou = true; p?.Tocar(AssentoNpc.Nome(p, Animacao()), 0.3f); }
            }
            else if (tipo.tarefa == TarefaCenario.Grupo && grupo != null && grupo.Count > 1)
            {
                // roda: olha para quem está falando / para o centro; a VidaNpc vira a cabeça (olharPadrao)
                if (vida != null) vida.olharPadrao = centroGrupo + Vector3.up * 1.5f;
                if (Time.time >= proximaFala && (transform.position - VistaCamera.Olho).sqrMagnitude < 35f * 35f)
                {
                    proximaFala = Time.time + 7f + (float)rnd.NextDouble() * 7f;
                    var l = vida != null && vida.ficha != null && vida.ficha.falas != null ? vida.ficha.falas.conversa : null;
                    if (l != null && l.Length > 0 && rnd.NextDouble() < 0.5 && vida.Falar(l[rnd.Next(l.Length)], false, 3f)
                        && gestos != null && gestos.Livre) gestos.Tocar(GestosNpc.Gesto.Gesticular, 3.2f);      // fala com as mãos
                }
            }
            // POP-10 (Ambient.dat, estado Scenario): a cada 2 s, 20 % de chance de um gesto do cenário
            if (Time.time >= proximoRitmo)
            {
                proximoRitmo = Time.time + 2f;
                if (gestos != null && gestos.Livre && tipo.gestos != null && tipo.gestos.Length > 0 && rnd.NextDouble() < 0.2)
                {
                    var g = tipo.gestos[rnd.Next(tipo.gestos.Length)].Gesto();
                    gestos.Tocar(g, g == GestosNpc.Gesto.Beber ? 5.9f : 4f + (float)rnd.NextDouble() * 8f);
                }
            }
        }

        void Sair()
        {
            gestos?.Parar();
            // T29: quem já desceu para o assento (mesmo sem terminar o "sentar") levanta até a chegada; quem mal começou volta direto
            if (tipo.tarefa == TarefaCenario.Sentado && (sentou || tFase > 0.3f)) { p?.Tocar(AssentoNpc.Nome(p, "levantar"), 0.2f); levDe = transform.position; estado = Estado.Saindo; tFase = 0f; return; }
            if (tipo.tarefa == TarefaCenario.Sentado) m.Reposicionar(chegada, yawAlvo);
            Encerrar(true);
        }

        /// <summary>Solta o ponto e devolve o morador à agenda.</summary>
        public void Encerrar(bool devolver)
        {
            AssentoNpc.Sentar(gameObject, null, 0f);   // 23/11/2026 (P04)
            if (ponto != null) { ponto.ocupantes.Remove(this); if (ponto.lugar != null) ponto.lugar.ocupado = Mathf.Max(0, ponto.lugar.ocupado - 1); ponto = null; }
            if (grupo != null) grupo.Remove(this);
            todos.Remove(this);
            if (devolver && ag != null) { nav.Suspender(false); ControleMorador.Devolver(ag); }
            Destroy(this);
        }

        void OnDestroy() { todos.Remove(this); if (ponto != null) ponto.ocupantes.Remove(this); }
    }
}
