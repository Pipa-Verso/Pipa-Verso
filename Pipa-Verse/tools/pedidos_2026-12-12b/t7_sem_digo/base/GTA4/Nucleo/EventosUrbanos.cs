using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // Tipos de evento que o mundo anuncia (base: ShockingEvents.dat + eventos de IA do GTA IV — NPC-03, NPC-12, EXE-06).
    // Quem gera: luta, armas, carros, polícia. Quem escuta: NPCs, polícia, animais, câmera.
    // ATENÇÃO: só acrescentar no FIM (a ordem vira número em ScriptableObjects/JSON).
    public enum TipoEvento
    {
        Nenhum,
        // eventos chocantes (percebidos por visão/som)
        Briga, Tiro, Explosao, Atropelamento, BatidaCarro, CarroNaCalcada, CorpoNoChao,
        Fogo, CorrendoArmado, ArmaApontada, BuzinaLonga, CarroEmAltaVelocidade, Grito,
        GolpeVisto, ObjetoQuebrado, PolicialAgredido, SireneLigada, Exibicao,
        // eventos diretos (acontecem com o próprio NPC)
        LevouGolpe, LevouTiro, Empurrado, QuaseAtropelado, VeiculoRoubado, Ameacado,
        // acrescentados pela frente de NPCs (14/10) — NPC-12/19/21
        Ferido,             // InjuredPed: morador caído depois da briga (NPC-19)
        PassagemAerea,      // PlaneFlyby: pipa cortada caindo, balão, helicóptero (NPC-12)
        Rojao,              // fogos/rojão: som de tiro, mas reação "sair apressado" (NPC-12)
        ViuPolicial,        // SeenCop (ev 72) — EXE-20
        PedestreCorrendo,   // RunningPed (NPC-12)
        Panico,             // SeenPanickedPed (ev 65): alguém fugindo perto — multidão em camadas (NPC-13)
        BrigaDeGangue       // SeenGangFight (NPC-12)
    }

    // Grupos de relação (base: Relationships.dat). Valores definidos em RelacoesGrupos.
    public enum GrupoPed { Jogador, Morador, Policia, Gangue, Comerciante, Crianca, Animal, Bombeiro, Medico }

    public struct EventoUrbano
    {
        public TipoEvento tipo;
        public Vector3 posicao;
        public GameObject autor;      // quem causou (pode ser null)
        public GameObject vitima;     // quem sofreu (pode ser null)
        public float raioVisual;      // m — percebido por quem tem linha de visão dentro deste raio
        public float raioSom;         // m — percebido sem visão dentro deste raio
        public float duracao;         // s — quanto tempo o evento continua "vivo" para novos observadores
        public int prioridade;        // maior vence quando um NPC percebe vários (prioridade do CEvent no exe — NPC-03)
        public float criadoEm;
        public bool crime;            // conta para o nível de procurado se testemunhado
        public int pontosCrime;       // pontos de procurado (EXE-08)
        // --- acrescentados (14/10, frente NPCs) ---
        public int id;                // número único (preenchido em Anunciar) — o NPC lembra a que já reagiu
        public int prioridadeChoque;  // 0–3 do ShockingEvents.dat (desempate entre chocantes — NPC-12)
    }

    // Como um observador percebeu um evento (NPC-14).
    public enum Percepcao { Nenhuma, Ouviu, Viu }

    public struct EventoPercebido
    {
        public EventoUrbano evento;
        public Percepcao como;
        public float distancia;
    }

    // Barramento único de eventos da cidade. Sem alocação por quadro; consultas por raio.
    public static class EventosUrbanos
    {
        static readonly List<EventoUrbano> ativos = new List<EventoUrbano>(64);
        static int proximoId = 1;
        public static event Action<EventoUrbano> AoAnunciar;

        // NPC-14: parede entre o som e quem ouve abafa (viela): raio ×0,6.
        public static float AbafamentoParede = 0.6f;
        // Teto de eventos vivos (evita lista crescer em tiroteio longo).
        public static int MaximoAtivos = 128;

        public static IReadOnlyList<EventoUrbano> Ativos { get { Limpar(); return ativos; } }

        public static void Anunciar(EventoUrbano e)
        {
            e.criadoEm = Time.time;
            e.id = proximoId++;
            if (e.duracao <= 0f) e.duracao = 0.5f;      // "Vida 0" do .dat = instantâneo; meio segundo para alguém notar
            Limpar();
            if (ativos.Count >= MaximoAtivos) ativos.RemoveAt(0);
            ativos.Add(e);
            AoAnunciar?.Invoke(e);
        }

        // Atalho: usa os raios/duração/prioridade padrão da tabela (TabelaEventos).
        public static void Anunciar(TipoEvento tipo, Vector3 pos, GameObject autor = null, GameObject vitima = null)
        {
            var e = TabelaEventos.Padrao(tipo);
            e.posicao = pos; e.autor = autor; e.vitima = vitima;
            Anunciar(e);
        }

        static void Limpar()
        {
            float t = Time.time;
            for (int i = ativos.Count - 1; i >= 0; i--)
                if (t - ativos[i].criadoEm > ativos[i].duracao) ativos.RemoveAt(i);
        }

        // Evento de maior prioridade que este observador percebe agora (visão exige linha livre).
        public static bool MaisImportantePara(Vector3 olhos, Vector3 frente, float campoVisaoGraus, out EventoUrbano melhor, LayerMask bloqueio = default)
        {
            Limpar();
            melhor = default; bool achou = false;
            float cosMeio = Mathf.Cos(campoVisaoGraus * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < ativos.Count; i++)
            {
                var e = ativos[i];
                var como = Testar(e, olhos, frente, cosMeio, bloqueio, out _);
                if (como != Percepcao.Nenhuma && (!achou || Vence(e, melhor))) { melhor = e; achou = true; }
            }
            return achou;
        }

        // NPC-14: todos os eventos que este observador percebe (ignora os que ele mesmo causou). Não aloca: preenche 'saida'.
        public static int Perceber(GameObject observador, Vector3 olhos, Vector3 frente, float campoVisaoGraus, LayerMask bloqueio, List<EventoPercebido> saida)
        {
            Limpar();
            saida.Clear();
            float cosMeio = Mathf.Cos(campoVisaoGraus * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < ativos.Count; i++)
            {
                var e = ativos[i];
                if (observador != null && e.autor == observador) continue;
                // evento direto (LevouGolpe etc.) só vale para a própria vítima
                if (TabelaEventos.EhDireto(e.tipo) && e.vitima != observador) continue;
                var como = e.vitima == observador && observador != null ? Percepcao.Viu : Testar(e, olhos, frente, cosMeio, bloqueio, out float dist);
                if (como == Percepcao.Nenhuma) continue;
                saida.Add(new EventoPercebido { evento = e, como = como, distancia = Vector3.Distance(olhos, e.posicao) });
            }
            return saida.Count;
        }

        // Ordem: prioridade do exe; empate → prioridade de choque; empate → o mais novo.
        public static bool Vence(in EventoUrbano a, in EventoUrbano b)
        {
            if (a.prioridade != b.prioridade) return a.prioridade > b.prioridade;
            if (a.prioridadeChoque != b.prioridadeChoque) return a.prioridadeChoque > b.prioridadeChoque;
            return a.criadoEm > b.criadoEm;
        }

        // NPC-14: som = só distância (parede abafa ×0,6); visão = raio + cone + linha de visão.
        static Percepcao Testar(in EventoUrbano e, Vector3 olhos, Vector3 frente, float cosMeio, LayerMask bloqueio, out float dist)
        {
            Vector3 d = e.posicao - olhos; dist = d.magnitude;
            float maior = Mathf.Max(e.raioSom, e.raioVisual);
            if (dist > maior) return Percepcao.Nenhuma;
            Vector3 alvo = e.posicao + Vector3.up;
            bool temBloqueio = bloqueio.value != 0;
            bool linhaLivre = true; bool testouLinha = false;
            if (dist <= e.raioVisual && (dist < 1.5f || Vector3.Dot(frente, d / Mathf.Max(dist, 0.01f)) >= cosMeio))
            {
                linhaLivre = !temBloqueio || !Physics.Linecast(olhos, alvo, bloqueio, QueryTriggerInteraction.Ignore);
                testouLinha = true;
                if (linhaLivre) return Percepcao.Viu;
            }
            if (dist <= e.raioSom)
            {
                if (!temBloqueio || dist <= e.raioSom * AbafamentoParede) return Percepcao.Ouviu;
                if (!testouLinha) linhaLivre = !Physics.Linecast(olhos, alvo, bloqueio, QueryTriggerInteraction.Ignore);
                if (linhaLivre) return Percepcao.Ouviu;
            }
            return Percepcao.Nenhuma;
        }
    }
}
