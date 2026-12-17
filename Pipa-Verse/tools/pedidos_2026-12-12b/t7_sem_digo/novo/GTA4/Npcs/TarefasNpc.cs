using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.GTA4
{
    public enum EstadoTarefa { Rodando, Concluida }

    // Ganchos para as reações que AINDA NÃO TÊM animação (encolher, mãos ao alto, abaixar, susto de corpo, filmar).
    // Quando a animação existir (feita à mão no Blender, aprovada), quem tocar assina 'Tocar' e devolve true.
    // Sem assinante, a tarefa usa o substituto: parar no lugar e olhar para a ameaça (sem pose inventada).
    public static class GanchosAnimacao
    {
        public static event Func<GameObject, IdTarefa, float, bool> Tocar;
        public static event Action<GameObject, IdTarefa> AoFaltar;
        static readonly HashSet<IdTarefa> avisados = new HashSet<IdTarefa>();
        public static bool Pedir(GameObject go, IdTarefa t, float duracao)
        {
            if (Tocar != null) foreach (Func<GameObject, IdTarefa, float, bool> f in Tocar.GetInvocationList()) if (f(go, t, duracao)) return true;
            AoFaltar?.Invoke(go, t);
            if (avisados.Add(t)) Debug.Log("[GTA4/Npcs] precisa de animação: " + t + " (usando o substituto: parado olhando)");
            return false;
        }
    }


    // Gestos aprovados do GestosNpc (Acenar, Gesticular, Celular, Beber, Apontar, Cruzar) chamados por número.
    // Motivo: o compilador de checagem do staging (só netstandard) não resolve enums do Assembly-CSharp (CS0012);
    // dentro do Unity é o mesmo assembly — dá para trocar por GestosNpc.Gesto direto depois da importação.
    public static class Gestos
    {
        public const int Nenhum = 0, Acenar = 1, Gesticular = 2, Celular = 3, Beber = 4, Apontar = 5, Cruzar = 6;
        static System.Reflection.MethodInfo tocar; static Type tipo;
        public static void Tocar(GestosNpc g, int gesto, float segundos)
        {
            if (g == null) return;
            if (tocar == null) { tocar = typeof(GestosNpc).GetMethod("Tocar"); tipo = typeof(GestosNpc).GetNestedType("Gesto"); }
            if (tocar == null || tipo == null) return;
            tocar.Invoke(g, new object[] { Enum.ToObject(tipo, gesto), segundos });
        }
    }

    // Falas curtas das reações (o resto vem da ficha do morador).
    public static class FalasReacao
    {
        public static readonly string[] assistir = { "Eita!", "Caraca...", "Olha isso!", "Ih, deu ruim.", "Que isso, gente?" };
        public static readonly string[] filmar = { "Vou filmar isso aí!", "Isso vai pro grupo do zap.", "Tá gravando, tá gravando!" };
        public static readonly string[] ligar = { "Alô? Corre aqui que tá tendo confusão!", "Vou ligar pro pessoal da associação!", "Alô, polícia? Tem briga aqui na rua." };
        public static readonly string[] ferido = { "Cê tá bem, {0}?", "Ô {0}, levanta aí, tá tudo bem?", "Alguém ajuda aqui!" };
        public static readonly string[] arma = { "Qual foi, mané?", "Abaixa isso aí!", "Tá maluco?" };
        public static readonly string[] fuga = { "Corre, gente!", "Sai daqui!", "Socorro!" };
        public static readonly string[] quaseAtropelado = { "Olha a frente, motorista!", "Quase me pega, rapaz!", "Ô, devagar aí!" };
    }

    // Tudo que uma tarefa precisa do NPC (EXE-01: CPedIntelligence). Integra com os componentes existentes sem reescrevê-los.
    public class ContextoNpc
    {
        public GameObject go; public Transform t;
        public Morador m; public Personagem p; public NavegacaoNpc nav; public VidaNpc vida; public GestosNpc gestos; public AgendaNpc agenda;
        public GrupoNpc grupo; public NavMeshAgent ag;
        public Personalidade pers; public ParametrosIaNpc par; public System.Random rnd;
        public Vector3? olharPara;
        bool agendaPausada, grupoPausado, correndo, mexeuNav, gesto, chefe;

        public float Agora => Time.time;
        public float Aleatorio(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        public bool Sentado => agenda != null && (agenda.Sentado || agenda.Escondido) || (m != null && m.NoBanco);
        public bool PodeAndar => nav != null && nav.Ativa && !Sentado;
        public string Apelido => vida != null && vida.ficha != null ? vida.ficha.apelido : "";

        public void Ligar(bool ehChefe) { chefe = ehChefe; }

        void Suspender()
        {
            if (agenda != null && agenda.enabled) { agenda.enabled = false; agendaPausada = true; }
            if (grupo != null && grupo.enabled) { grupo.enabled = false; grupoPausado = true; }
        }

        public void Parar() { if (nav == null) return; nav.Pausar(true); mexeuNav = true; }

        public void Correr(Vector3 alvo)
        {
            if (!PodeAndar) return;
            Suspender(); nav.Pausar(false);
            if (NavMesh.SamplePosition(alvo, out var h, 6f, NavMesh.AllAreas)) alvo = h.position;
            nav.Fugir(alvo); correndo = true; mexeuNav = true;
            if (ag == null) ag = go.GetComponent<NavMeshAgent>();
            if (ag != null && ag.enabled) ag.speed *= pers.MultVelocidade;      // NPC-09: agilidade na velocidade de fuga
        }

        public bool AndarAte(Vector3 alvo, float mult)
        {
            if (!PodeAndar) return false;
            Suspender(); nav.Pausar(false);
            if (correndo) { nav.Fugir(null); correndo = false; }
            if (!NavMesh.SamplePosition(alvo, out var h, 3f, NavMesh.AllAreas)) return false;
            nav.DefinirVelocidade(nav.VelocidadeBase * mult);
            nav.IrPara(h.position); mexeuNav = true;
            return true;
        }

        public bool Chegou => nav == null || !nav.Ativa || nav.Chegou || nav.SemCaminho;

        public void VirarPara(Vector3 pos, float dt)
        {
            if (m == null || Sentado) return;
            var d = pos - t.position; d.y = 0f; if (d.sqrMagnitude < 0.01f) return;
            float alvo = Tri.YawDe(d);
            float y = Mathf.LerpAngle(m.Yaw * Mathf.Rad2Deg, alvo * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 5f)) * Mathf.Deg2Rad;
            m.Reposicionar(t.position, y);
        }

        public void Gesto(int g, float dur) { if (gestos == null) return; Gestos.Tocar(gestos, g, dur); gesto = true; }

        public bool Falar(string texto, bool urgente = true, float dur = 2.6f) => vida != null && !string.IsNullOrEmpty(texto) && vida.Falar(texto, urgente, dur);
        public string Uma(string[] l) => l != null && l.Length > 0 ? l[rnd.Next(l.Length)] : null;

        // Devolve o NPC à vida normal (agenda, grupo, rota, velocidade) — chamado ao fim de toda reação.
        public void Restaurar()
        {
            olharPara = null;
            if (gesto && gestos != null) gestos.Parar();
            gesto = false;
            if (nav != null && mexeuNav)
            {
                if (correndo) nav.Fugir(null);
                nav.Pausar(false);
                nav.DefinirVelocidade(nav.VelocidadeBase * (chefe ? 0.93f : 1f));    // GrupoNpc: líder anda 7 % mais devagar
                if (agendaPausada || grupoPausado || correndo) nav.IrPara(agenda != null ? agenda.PosicaoLugar : null);
            }
            if (agendaPausada && agenda != null) agenda.enabled = true;
            if (grupoPausado && grupo != null) grupo.enabled = true;
            agendaPausada = grupoPausado = correndo = mexeuNav = false;
        }
    }

    // EXE-01: tarefa com ID numérico. Simples = folha que executa; Complexa = cria e controla subtarefas.
    public abstract class TarefaNpc
    {
        public abstract IdTarefa Id { get; }
        public virtual bool Simples => true;
        public int prioridade;
        public EventoUrbano evento;
        protected float inicio;
        public virtual void Iniciar(ContextoNpc c) { inicio = c.Agora; }
        public abstract EstadoTarefa Atualizar(ContextoNpc c, float dt);
        public virtual void Terminar(ContextoNpc c) { }
        // NPC-03: só um evento de prioridade MAIOR interrompe.
        public virtual bool PodeAbortar(int prioridadeNova) => prioridadeNova > prioridade;
        protected float Decorrido(ContextoNpc c) => c.Agora - inicio;
    }

    public abstract class TarefaComplexa : TarefaNpc
    {
        protected TarefaNpc sub; protected int passo;
        public override bool Simples => false;
        public TarefaNpc Sub => sub;
        protected abstract TarefaNpc CriarProxima(ContextoNpc c, int passo);
        public override void Iniciar(ContextoNpc c) { base.Iniciar(c); passo = 0; Proxima(c); }
        void Proxima(ContextoNpc c)
        {
            sub = CriarProxima(c, passo++);
            if (sub != null) { sub.prioridade = prioridade; sub.evento = evento; sub.Iniciar(c); }
        }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            if (sub == null) return EstadoTarefa.Concluida;
            if (sub.Atualizar(c, dt) == EstadoTarefa.Concluida) { sub.Terminar(c); Proxima(c); }
            return sub == null ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
        public override void Terminar(ContextoNpc c) { sub?.Terminar(c); sub = null; }
    }

    // ------------------------------------------------------------------ tarefas simples

    // "H" do ShockingEvents: vira a cabeça e segue a vida.
    public class TOlhar : TarefaNpc
    {
        public override IdTarefa Id => IdTarefa.Olhar;
        readonly Vector3 alvo; readonly float dur;
        public TOlhar(Vector3 alvo, float dur) { this.alvo = alvo; this.dur = dur; }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt) { c.olharPara = alvo + Vector3.up * 1.2f; return Decorrido(c) >= dur ? EstadoTarefa.Concluida : EstadoTarefa.Rodando; }
    }

    // 321 ShockingEventWatch: para, vira para o ponto e fica olhando (opcional: filmar com o celular — POL-03).
    public class TAssistir : TarefaNpc
    {
        public override IdTarefa Id => filmar ? IdTarefa.Filmar : IdTarefa.Assistir;
        readonly Func<Vector3> alvo; readonly float dur; readonly bool filmar; bool falou;
        public TAssistir(Func<Vector3> alvo, float dur, bool filmar) { this.alvo = alvo; this.dur = dur; this.filmar = filmar; }
        public override void Iniciar(ContextoNpc c)
        {
            base.Iniciar(c); c.Parar();
            if (filmar) c.Gesto(Gestos.Celular, dur);   // gesto aprovado do celular; "segurar na horizontal filmando" precisa de animação
        }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            var a = alvo(); c.olharPara = a + Vector3.up * 1.1f; c.VirarPara(a, dt);
            if (!falou && Decorrido(c) > 0.8f) { falou = true; if (c.rnd.NextDouble() < (filmar ? 0.7 : 0.25 + c.pers.soc * 0.3)) c.Falar(c.Uma(filmar ? FalasReacao.filmar : FalasReacao.assistir), false); }
            return Decorrido(c) >= dur ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
    }

    // 900/903 MoveGoToPoint(AndStandStill).
    public class TAndarAte : TarefaNpc
    {
        public override IdTarefa Id => IdTarefa.Sequencia;
        readonly Vector3 alvo; readonly float mult, limite; bool ok; readonly Vector3? olhar;
        public TAndarAte(Vector3 alvo, float mult, float limite, Vector3? olhar = null) { this.alvo = alvo; this.mult = mult; this.limite = limite; this.olhar = olhar; }
        public override void Iniciar(ContextoNpc c) { base.Iniciar(c); ok = c.AndarAte(alvo, mult); }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            if (olhar.HasValue) c.olharPara = olhar.Value + Vector3.up * 1.1f;
            if (!ok) return EstadoTarefa.Concluida;
            return (Decorrido(c) > 0.4f && c.Chegou) || Decorrido(c) > limite ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
    }

    // 911 SmartFleeEntity / 910 SmartFleePoint / 322: corre para longe; pânico em zigue-zague (NPC-21 NMOnFire).
    public class TCorrerDe : TarefaNpc
    {
        readonly IdTarefa id; readonly Func<Vector3> origem; readonly bool zigue;
        float proxTroca, proxOlhar; bool olhandoTras;
        public override IdTarefa Id => id;
        public TCorrerDe(IdTarefa id, Func<Vector3> origem, bool zigue) { this.id = id; this.origem = origem; this.zigue = zigue; }
        public override void Iniciar(ContextoNpc c)
        {
            base.Iniciar(c);
            if (!c.PodeAndar) return;
            if (c.rnd.NextDouble() < 0.35 + (1 - c.pers.cor) * 0.3) c.Falar(c.Uma(c.vida?.ficha?.falas?.grito) ?? c.Uma(FalasReacao.fuga), true);
            Trocar(c);
        }
        void Trocar(ContextoNpc c)
        {
            var o = origem(); var d = c.t.position - o; d.y = 0f; if (d.sqrMagnitude < 0.01f) d = c.t.forward; d.Normalize();
            float msMin = c.par.zigueZagueMs.x, msMax = c.par.zigueZagueMs.y;
            if (zigue) d = Quaternion.Euler(0f, c.Aleatorio(-c.par.zigueZagueGraus, c.par.zigueZagueGraus) * 0.5f, 0f) * d;
            c.Correr(c.t.position + d * c.par.distanciaFuga);
            // fraco troca mais rápido (WEAK 400 ms), corajoso mais devagar (1500 ms)
            proxTroca = c.Agora + (zigue ? Mathf.Lerp(msMin, msMax, c.pers.cor) / 1000f : 1.2f);
        }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            if (!c.PodeAndar) return Decorrido(c) > 2f ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
            if (c.Agora >= proxTroca) Trocar(c);
            // NPC-27 NMBalance: fraco olha para onde vai (0,9); valente olha o agressor
            if (c.Agora >= proxOlhar) { proxOlhar = c.Agora + c.Aleatorio(1f, 2.5f); olhandoTras = c.rnd.NextDouble() < Mathf.Lerp(c.par.olharAgressor.y, c.par.olharAgressor.z, c.pers.cor); }
            c.olharPara = olhandoTras ? origem() + Vector3.up * 1.2f : (Vector3?)null;
            float dist = Vector3.Distance(c.t.position, origem());
            bool longe = dist > c.par.distanciaFuga && Decorrido(c) > 3f;
            return longe || Decorrido(c) > c.par.tempoMaxFuga ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
    }

    // 301 Say.
    public class TFalar : TarefaNpc
    {
        public override IdTarefa Id => IdTarefa.Dizer;
        readonly string texto; readonly float espera;
        public TFalar(string texto, float espera = 0.6f) { this.texto = texto; this.espera = espera; }
        public override void Iniciar(ContextoNpc c) { base.Iniciar(c); c.Falar(texto, true); }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt) => Decorrido(c) >= espera ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
    }

    // Gesto aprovado do GestosNpc (Acenar, Gesticular, Celular, Beber, Apontar, Cruzar).
    public class TGesto : TarefaNpc
    {
        public override IdTarefa Id => id;
        readonly IdTarefa id; readonly int g; readonly float dur; readonly Func<Vector3> olhar;
        public TGesto(IdTarefa id, int g, float dur, Func<Vector3> olhar = null) { this.id = id; this.g = g; this.dur = dur; this.olhar = olhar; }
        public override void Iniciar(ContextoNpc c) { base.Iniciar(c); c.Parar(); c.Gesto(g, dur); }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            if (olhar != null) { var a = olhar(); c.olharPara = a + Vector3.up * 1.2f; c.VirarPara(a, dt); }
            return Decorrido(c) >= dur ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
    }

    // 412/413/415/300: reações de corpo que precisam de animação. Sem ela: parado, virado para a ameaça (NMFlinch turnTowards 1).
    public class TPoseReacao : TarefaNpc
    {
        readonly IdTarefa id; readonly float dur; readonly Func<Vector3> ameaca;
        public override IdTarefa Id => id;
        public TPoseReacao(IdTarefa id, float dur, Func<Vector3> ameaca) { this.id = id; this.dur = dur; this.ameaca = ameaca; }
        public override void Iniciar(ContextoNpc c) { base.Iniciar(c); c.Parar(); GanchosAnimacao.Pedir(c.go, id, dur); }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            var a = ameaca(); c.olharPara = a + Vector3.up * 1.3f; c.VirarPara(a, dt);
            return Decorrido(c) >= dur ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
    }

    // 10003: revidar pelo sistema que já existe (VidaNpc → RevideNpc). Só contra o jogador; contra NPC é gancho.
    public class TRevidar : TarefaNpc
    {
        public override IdTarefa Id => IdTarefa.Revidar;
        readonly GameObject alvo;
        public TRevidar(GameObject alvo) { this.alvo = alvo; }
        public override void Iniciar(ContextoNpc c)
        {
            base.Iniciar(c);
            if (c.vida != null && alvo != null && alvo.GetComponentInParent<Jogador>() != null)
                c.vida.Provocar(1.2f, c.Uma(c.vida.ficha?.falas?.xingar));   // a escalada do VidaNpc decide bater (RevideNpc) ou fugir
            else c.Falar(c.Uma(c.vida?.ficha?.falas?.xingar) ?? "Qual foi?!");      // briga NPC×NPC: precisa do sistema de luta (gancho)
        }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt) => EstadoTarefa.Concluida;
    }

    // 1600 / CTaskComplexMobileMakeCall: liga e denuncia (POL-03). O gesto Celular já existe.
    public class TLigar : TarefaNpc
    {
        public override IdTarefa Id => IdTarefa.ChamarPolicia;
        readonly float dur; readonly bool denuncia; bool feito;
        public TLigar(float dur, bool denuncia) { this.dur = dur; this.denuncia = denuncia; }
        public override void Iniciar(ContextoNpc c)
        {
            base.Iniciar(c); c.Parar(); c.Gesto(Gestos.Celular, dur);
            c.Falar(c.Uma(c.vida?.ficha?.falas?.ameacar != null && c.rnd.NextDouble() < 0.3 ? c.vida.ficha.falas.ameacar : FalasReacao.ligar), true, 3f);
        }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            c.olharPara = evento.posicao + Vector3.up;
            if (!feito && Decorrido(c) >= dur) { feito = true; if (denuncia) Testemunhas.Denunciar(evento, c.go); }
            return feito ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
        public override void Terminar(ContextoNpc c) { if (!feito && denuncia && Decorrido(c) >= dur * 0.6f) Testemunhas.Denunciar(evento, c.go); }
    }

    // ------------------------------------------------------------------ tarefas complexas

    // 323 ShockingEventGoto: vai até um anel em volta do ponto (CTaskComplexMoveCrowdAroundLocation) e assiste.
    public class TIrVer : TarefaComplexa
    {
        public override IdTarefa Id => investigar ? IdTarefa.InvestigarCorpo : IdTarefa.IrVer;
        readonly float tempo; readonly bool investigar, filmar;
        public TIrVer(float tempo, bool investigar, bool filmar) { this.tempo = tempo; this.investigar = investigar; this.filmar = filmar; }
        Vector3 Ponto() => evento.vitima != null ? evento.vitima.transform.position : evento.posicao;
        protected override TarefaNpc CriarProxima(ContextoNpc c, int i)
        {
            var anel = investigar ? c.par.anelFerido : c.par.anelIrVer;
            switch (i)
            {
                case 0:
                    if (!c.PodeAndar) return new TAssistir(Ponto, tempo, filmar);
                    var d = c.t.position - Ponto(); d.y = 0f;
                    // ângulo próprio por NPC (anel/rodinha), puxado para o lado de onde ele vem
                    float ang = Tri.YawDe(d.sqrMagnitude > 0.01f ? d : Vector3.forward) * Mathf.Rad2Deg + c.Aleatorio(-50f, 50f);
                    var alvo = Ponto() + Quaternion.Euler(0f, -ang, 0f) * Vector3.forward * c.Aleatorio(anel.x, anel.y);
                    return new TAndarAte(alvo, investigar ? 1.15f : 1f, 15f, Ponto());
                case 1:
                    if (investigar) return new TFalar(string.Format(c.Uma(FalasReacao.ferido), evento.vitima != null && evento.vitima.GetComponent<VidaNpc>() is VidaNpc v && v.ficha != null ? v.ficha.apelido : "parceiro"), 0.3f);
                    return new TAssistir(Ponto, tempo, filmar);
                case 2: return investigar ? new TAssistir(Ponto, tempo, false) : null;
                default: return null;
            }
        }
    }

    // 324 ShockingEventHurryAway: olha, depois anda rápido na direção oposta e volta à agenda depois de 15–30 m.
    public class TSairApressado : TarefaComplexa
    {
        public override IdTarefa Id => IdTarefa.SairApressado;
        readonly float distancia;
        public TSairApressado(float distancia = 0f) { this.distancia = distancia; }
        protected override TarefaNpc CriarProxima(ContextoNpc c, int i)
        {
            if (i == 0) return new TOlhar(evento.posicao, c.par.atrasoReacao);
            if (i == 1)
            {
                var d = c.t.position - evento.posicao; d.y = 0f; if (d.sqrMagnitude < 0.01f) d = c.t.forward; d.Normalize();
                float dist = distancia > 0f ? distancia : c.Aleatorio(c.par.distanciaSairApressado.x, c.par.distanciaSairApressado.y);
                return new TAndarAte(c.t.position + d * dist, c.par.velocidadeApressado * c.pers.MultVelocidade, dist / 1.2f);
            }
            return null;
        }
    }

    // 302 ShakeFist → xingar de longe: vira, aponta (gesto aprovado) e fala o xingamento da ficha.
    public class TXingarDeLonge : TarefaComplexa
    {
        public override IdTarefa Id => IdTarefa.SacudirPunho;
        Vector3 Alvo() => evento.autor != null ? evento.autor.transform.position : evento.posicao;
        protected override TarefaNpc CriarProxima(ContextoNpc c, int i)
        {
            if (i == 0) return new TFalar(c.Uma(c.vida?.ficha?.falas?.xingar) ?? c.Uma(c.vida?.ficha?.falas?.reclamar) ?? "Que isso, rapaz?!", 0.2f);
            if (i == 1) return new TGesto(IdTarefa.SacudirPunho, Gestos.Apontar, 1.8f, Alvo);
            if (i == 2) return new TAssistir(Alvo, c.Aleatorio(1.5f, 3f), false);
            return null;
        }
    }

    // NPC-11 murdercallpolice: afasta um pouco e liga (denúncia ao fim — POL-03).
    public class TChamarPolicia : TarefaComplexa
    {
        public override IdTarefa Id => IdTarefa.ChamarPolicia;
        readonly bool denuncia;
        public TChamarPolicia(bool denuncia) { this.denuncia = denuncia; }
        protected override TarefaNpc CriarProxima(ContextoNpc c, int i)
        {
            if (i == 0) { var s = new TSairApressado(c.Aleatorio(6f, 10f)); return s; }
            if (i == 1) return new TLigar(c.par.tempoLigacao, denuncia);
            return null;
        }
    }

    // 300 susto: encolhe por 1–2 s (NMFlinch) olhando a ameaça e decide: medroso sai apressado, o resto assiste um pouco.
    public class TSusto : TarefaComplexa
    {
        public override IdTarefa Id => IdTarefa.Susto;
        Vector3 Origem() => evento.autor != null ? evento.autor.transform.position : evento.posicao;
        protected override TarefaNpc CriarProxima(ContextoNpc c, int i)
        {
            if (i == 0) return new TPoseReacao(IdTarefa.Susto, c.Aleatorio(c.par.sustoMs.x, c.par.sustoMs.y) / 1000f, Origem);
            if (i == 1) return c.pers.cor < 0.5f ? (TarefaNpc)new TSairApressado() : new TAssistir(Origem, c.Aleatorio(2f, 4f), false);
            return null;
        }
    }

    // 601 ReactToGunAimedAt / 605 AvoidPlayerTargetting: "Qual foi, mané?" e sai da mira.
    public class TReagirArma : TarefaComplexa
    {
        public override IdTarefa Id => IdTarefa.ReagirArma;
        protected override TarefaNpc CriarProxima(ContextoNpc c, int i)
        {
            if (i == 0) return new TFalar(c.Uma(FalasReacao.arma), 0.5f);
            if (i == 1) return new TSairApressado(c.Aleatorio(8f, 14f));
            return null;
        }
    }

    // 603 sair do caminho / 502 passo evasivo: passo rápido para o lado (correndo 1 s) — usado pelo DesvioNpc e pelo decisor (ev 12).
    public class TSairDoCaminho : TarefaNpc
    {
        public override IdTarefa Id => IdTarefa.SairDoCaminho;
        readonly Vector3 lado; readonly float dur, passo;
        // passo > 0 (21/10 T06, esbarrão do jogador): UM passo para o lado, andando ligeiro (sem correr); senão o desvio de carro (correndo passoLateral)
        public TSairDoCaminho(Vector3 lado, float dur = 0.9f, float passo = 0f) { this.lado = lado; this.dur = dur; this.passo = passo; }
        public override void Iniciar(ContextoNpc c)
        {
            base.Iniciar(c);
            if (passo > 0f) c.AndarAte(c.t.position + lado * passo, 1.3f);
            else c.Correr(c.t.position + lado * c.par.passoLateral);
        }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            c.olharPara = evento.posicao + Vector3.up;
            return Decorrido(c) >= dur ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
    }

    // 244 CTaskComplexSequence genérica.
    public class TSequencia : TarefaComplexa
    {
        public override IdTarefa Id => IdTarefa.Sequencia;
        readonly List<Func<ContextoNpc, TarefaNpc>> passos;
        public TSequencia(params Func<ContextoNpc, TarefaNpc>[] p) { passos = new List<Func<ContextoNpc, TarefaNpc>>(p); }
        protected override TarefaNpc CriarProxima(ContextoNpc c, int i) => i < passos.Count ? passos[i](c) : null;
    }

    // Cria a tarefa de um ID decidido (NPC-04: cada resposta vira um estado com o que já existe).
    public static class FabricaTarefas
    {
        public static TarefaNpc Criar(IdTarefa id, ContextoNpc c, EventoUrbano e, float tempoAssistir)
        {
            Vector3 Origem() => e.autor != null ? e.autor.transform.position : e.posicao;
            Vector3 Ponto() => e.posicao;
            bool podeFilmar = c.pers.Tem(Habitos.Celular) && c.gestos != null && c.rnd.NextDouble() < c.par.chanceFilmar && !c.pers.Crianca;
            switch (id)
            {
                case IdTarefa.Nada: return null;
                case IdTarefa.Olhar: return new TOlhar(e.posicao, Mathf.Clamp(tempoAssistir * 0.5f, 1f, 3f));
                case IdTarefa.Assistir: return new TAssistir(Ponto, Mathf.Max(2f, tempoAssistir), podeFilmar && e.crime);
                case IdTarefa.Filmar: return new TAssistir(Ponto, Mathf.Max(3f, tempoAssistir), true);
                case IdTarefa.IrVer: return new TIrVer(Mathf.Max(3f, tempoAssistir), false, podeFilmar && e.crime);
                case IdTarefa.InvestigarCorpo: return new TIrVer(Mathf.Max(5f, tempoAssistir), true, false);
                case IdTarefa.SairApressado: case IdTarefa.SairDaMira: return new TSairApressado();
                case IdTarefa.FugirChoque: case IdTarefa.FugirEntidade: case IdTarefa.FugirPonto: case IdTarefa.FugirMergulho:
                    bool panico = e.tipo == TipoEvento.Fogo || e.tipo == TipoEvento.Explosao || e.tipo == TipoEvento.Tiro || (c.pers.cor < 0.25f);
                    return new TCorrerDe(id, Origem, panico);
                case IdTarefa.Susto: return new TSusto();
                case IdTarefa.Encolher: case IdTarefa.MaosAoAlto: case IdTarefa.Abaixar:
                    return new TSequencia(_ => new TPoseReacao(id, c.Aleatorio(1.5f, 3f), Origem), _ => new TSairApressado());
                case IdTarefa.ReagirArma: return new TReagirArma();
                case IdTarefa.Revidar: return new TRevidar(e.autor);
                case IdTarefa.Xingar: case IdTarefa.SacudirPunho: return new TXingarDeLonge();
                case IdTarefa.ChamarPolicia: return new TChamarPolicia(e.crime);
                case IdTarefa.UsarCelular: return new TLigar(c.par.tempoLigacao, false);
                case IdTarefa.SairDoCaminho: case IdTarefa.PassoEvasivo: case IdTarefa.MergulhoLateral:
                    var d = c.t.position - Origem(); d.y = 0f; var lado = Vector3.Cross(Vector3.up, d.sqrMagnitude > 0.01f ? d.normalized : c.t.forward);
                    if (c.rnd.NextDouble() < 0.5) lado = -lado;
                    return new TSairDoCaminho(lado);
                case IdTarefa.ContornarFogo: case IdTarefa.ContornarCarro: case IdTarefa.ContornarObjeto: case IdTarefa.DesviarPedestre:
                    return null;   // NPC-18: feito pelo NavMeshAgent + obstáculos (DesvioNpc), sempre ligado
                default: return new TOlhar(e.posicao, 1.5f);
            }
        }
    }
}
