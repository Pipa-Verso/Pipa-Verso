using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // Os 6 gestos aprovados (mesma ordem de GestosNpc.Gesto; convertidos na hora de tocar).
    public enum GestoCenario { Nenhum, Acenar, Gesticular, Celular, Beber, Apontar, Cruzar }

    // POP-06: Task(...) do Scenarios.dat. Stationary / Seated / Group / MoveBetween / Wandering.
    public enum TarefaCenario { Parado, Sentado, Grupo, AndarEntre, Passear }

    /// <summary>
    /// POP-06: um tipo de cenário com os parâmetros do Scenarios.dat do GTA IV: StartEnd(h1,h2) (atravessa a meia-noite), Prob(p),
    /// Task, MaxInRange(n, r), Offset, WillAttractPeds, TimeTillPedLeaves, SetSpawnInterval, SetSpecificPopcycleGroup, BlockModel.
    /// Animação: só as que JÁ existem no projeto (Personagem: "idle_peso", "sentar", "sentado", "levantar"; GestosNpc: 6 gestos).
    /// <see cref="animacaoDesejada"/> é o gancho da animação que falta: se um dia existir no Personagem, é usada; senão vale o padrão.
    /// </summary>
    [Serializable]
    public class TipoCenario
    {
        public string nome;
        public float horaIni = 0f, horaFim = 24f;            // StartEnd
        [Range(0f, 1f)] public float prob = 1f;             // Prob — chance por avaliação do ponto
        public TarefaCenario tarefa = TarefaCenario.Parado;
        public int maxNoRaio = 1; public float raio = 5f;    // MaxInRange(n, r)
        [Tooltip("Ajuste do corpo no ponto (Unity: x direita, y cima, z frente). GTA (x,y,z) com z para cima → Unity (x, z, y).")]
        public Vector3 offset;
        public bool atrai = true;                            // WillAttractPeds
        public float tempoAteSair = 0f;                      // TimeTillPedLeaves (0 = usar duração)
        public Vector2 duracao = new Vector2(30f, 90f);
        public float intervaloSpawn = 0f;                    // SetSpawnInterval (s)
        public Vector2Int tamanhoGrupo = new Vector2Int(1, 1);
        public bool soUmTipo; public TipoGente tipo;         // SetSpecificPopcycleGroup
        public BloqueioGente bloqueios;                      // BlockModel
        public string animacaoParado = "idle_peso";          // existente
        public string animacaoDesejada;                      // FALTA no projeto (gancho) — listada no relatório
        public GestoCenario[] gestos = new GestoCenario[0];   // gestos aprovados que o cenário usa
        public GestoCenario gestoHabito = GestoCenario.Nenhum;  // objeto na mão desde o início (POP-10: Scenario = 100 %)

        public bool NaHora(float h)
        {
            if (horaIni <= horaFim) return h >= horaIni && h < horaFim;
            return h >= horaIni || h < horaFim;                 // atravessa a meia-noite (ex.: 20→5)
        }
    }

    /// <summary>POP-06: catálogo padrão, tipos do Scenarios.dat traduzidos para a favela/cidade.</summary>
    public static class CatalogoCenarios
    {
        static Dictionary<string, TipoCenario> tipos;
        public static Dictionary<string, TipoCenario> Tipos { get { if (tipos == null) Preencher(); return tipos; } }

        public static TipoCenario Tipo(string nome) => nome != null && Tipos.TryGetValue(nome, out var t) ? t : null;

        static void Add(TipoCenario t) => tipos[t.nome] = t;

        static void Preencher()
        {
            tipos = new Dictionary<string, TipoCenario>();
            var G = new Func<GestoCenario[], GestoCenario[]>(x => x);
            // Seat_Bench: 7–22, Seated, offset z +0,55 (no GTA o ponto é no chão; aqui o "sentado" já é calibrado no banco: 0)
            Add(new TipoCenario { nome = "SentarBanco", horaIni = 7, horaFim = 22, tarefa = TarefaCenario.Sentado, maxNoRaio = 1, raio = 0.5f, atrai = true,
                duracao = new Vector2(30f, 100f), animacaoParado = "sentado", gestos = G(new[] { GestoCenario.Celular, GestoCenario.Beber }) });
            // Seat_OnSteps/B: 5–24, offset GTA (0; 0,1; −0,526) → Unity (0; −0,526; 0,1). VALIDAR em Play (altura do "sentado").
            Add(new TipoCenario { nome = "SentarDegrau", horaIni = 5, horaFim = 24, tarefa = TarefaCenario.Sentado, maxNoRaio = 1, raio = 0.6f, atrai = true,
                offset = new Vector3(0f, -0.526f, 0.1f), duracao = new Vector2(40f, 140f), animacaoParado = "sentado", bloqueios = BloqueioGente.Nenhum,
                gestos = G(new[] { GestoCenario.Celular, GestoCenario.Beber, GestoCenario.Gesticular }) });
            // Seat_OnWall: 5–24, offset GTA (0; −0,1; −0,65) → Unity (0; −0,65; −0,1)
            Add(new TipoCenario { nome = "SentarMuro", horaIni = 5, horaFim = 24, tarefa = TarefaCenario.Sentado, maxNoRaio = 1, raio = 0.6f, atrai = true,
                offset = new Vector3(0f, -0.65f, -0.1f), duracao = new Vector2(40f, 140f), animacaoParado = "sentado", bloqueios = BloqueioGente.Idoso,
                gestos = G(new[] { GestoCenario.Celular, GestoCenario.Beber }) });
            // Seat_BarChair: 11–4 (atravessa a meia-noite), não atrai
            Add(new TipoCenario { nome = "SentarBar", horaIni = 11, horaFim = 4, tarefa = TarefaCenario.Sentado, maxNoRaio = 1, raio = 0.5f, atrai = false,
                duracao = new Vector2(60f, 240f), animacaoParado = "sentado", bloqueios = BloqueioGente.Crianca, soUmTipo = false,
                gestoHabito = GestoCenario.Beber, gestos = G(new[] { GestoCenario.Beber, GestoCenario.Gesticular }) });
            // HangOut_Street / AlleyWay: 0–24, Group (nasce no ponto e cria outros em volta conversando)
            Add(new TipoCenario { nome = "RodaConversa", horaIni = 0, horaFim = 24, tarefa = TarefaCenario.Grupo, maxNoRaio = 1, raio = 8f, atrai = false,
                tamanhoGrupo = new Vector2Int(3, 5), duracao = new Vector2(60f, 180f), bloqueios = BloqueioGente.Crianca,
                gestos = G(new[] { GestoCenario.Gesticular, GestoCenario.Cruzar, GestoCenario.Beber, GestoCenario.Celular }) });
            // HangOut_ProjectCourtyard / BasketballCourt: 0–24, Group, sem idoso na roda (BlockModel)
            Add(new TipoCenario { nome = "RodaQuadra", horaIni = 0, horaFim = 24, tarefa = TarefaCenario.Grupo, maxNoRaio = 1, raio = 15f, atrai = false,
                tamanhoGrupo = new Vector2Int(2, 4), duracao = new Vector2(60f, 150f), bloqueios = BloqueioGente.Idoso,
                gestos = G(new[] { GestoCenario.Gesticular, GestoCenario.Apontar, GestoCenario.Beber }) });
            // Scenario_SmokingOutsideOffice: 0–24, Stationary, atrai. FALTA animação "fumar" → parado de braços cruzados / celular
            Add(new TipoCenario { nome = "FumarNaPorta", horaIni = 0, horaFim = 24, tarefa = TarefaCenario.Parado, maxNoRaio = 1, raio = 4f, atrai = true,
                duracao = new Vector2(30f, 70f), animacaoDesejada = "fumar", bloqueios = BloqueioGente.Crianca,
                gestos = G(new[] { GestoCenario.Cruzar, GestoCenario.Celular }) });
            // Scenario_Leaning: 0–23, Stationary, atrai. FALTA animação "encostado" (costas na parede) → parado de braços cruzados
            Add(new TipoCenario { nome = "Encostado", horaIni = 0, horaFim = 23, tarefa = TarefaCenario.Parado, maxNoRaio = 1, raio = 3f, atrai = true,
                duracao = new Vector2(30f, 120f), animacaoDesejada = "encostado", gestoHabito = GestoCenario.Cruzar,
                gestos = G(new[] { GestoCenario.Cruzar, GestoCenario.Celular }) });
            // Location_ShopBrowsing: 0–24, sai após 7 s, 1 em 3 m, atrai
            Add(new TipoCenario { nome = "Vitrine", horaIni = 0, horaFim = 24, tarefa = TarefaCenario.Parado, maxNoRaio = 1, raio = 3f, atrai = true,
                tempoAteSair = 7f, gestos = G(new[] { GestoCenario.Apontar }) });
            // Scenario_NewspaperStand → banca/ambulante: 5–24, sai após 5 s, 1 em 10 m, atrai
            Add(new TipoCenario { nome = "Banca", horaIni = 5, horaFim = 24, tarefa = TarefaCenario.Parado, maxNoRaio = 1, raio = 10f, atrai = true,
                tempoAteSair = 5f, gestos = G(new[] { GestoCenario.Beber, GestoCenario.Apontar }) });
            // Scenario_PostMan: 7–9 h, 1 em 60 m, a cada 60 s, sai após 10 s (entregador)
            Add(new TipoCenario { nome = "Carteiro", horaIni = 7, horaFim = 9, tarefa = TarefaCenario.Parado, maxNoRaio = 1, raio = 60f, atrai = false,
                intervaloSpawn = 60f, tempoAteSair = 10f, soUmTipo = true, tipo = TipoGente.Entregador, animacaoDesejada = "entregar_carta",
                bloqueios = BloqueioGente.Crianca | BloqueioGente.Idoso });
            // Scenario_Sweeper: 5–24, Wandering, 1 em 40 m (gari)
            Add(new TipoCenario { nome = "Gari", horaIni = 5, horaFim = 24, tarefa = TarefaCenario.Passear, maxNoRaio = 1, raio = 40f, atrai = false,
                soUmTipo = true, tipo = TipoGente.Gari, duracao = new Vector2(60f, 120f), animacaoDesejada = "varrer_andando" });
            // pipeiro na laje: Stationary, 8–18 h, 1 em 20 m. FALTA animação de soltar pipa para NPC
            Add(new TipoCenario { nome = "PipeiroLaje", horaIni = 8, horaFim = 18, tarefa = TarefaCenario.Parado, maxNoRaio = 1, raio = 20f, atrai = false,
                duracao = new Vector2(60f, 180f), animacaoDesejada = "soltar_pipa_npc", bloqueios = BloqueioGente.Idoso });
            // ponto de ônibus (Standing): 5–24, 4 em 6 m, atrai
            Add(new TipoCenario { nome = "PontoOnibus", horaIni = 5, horaFim = 24, tarefa = TarefaCenario.Parado, maxNoRaio = 4, raio = 6f, atrai = true,
                duracao = new Vector2(20f, 60f), gestos = G(new[] { GestoCenario.Celular, GestoCenario.Cruzar }) });
            // POP-09 — cenários de veículo (nascem com o carro estacionado):
            // Vehicle_InspectingBrokenDownVehicle Prob 0,025 (2,5 %): dono olhando o motor. FALTA animação e capô que abre
            Add(new TipoCenario { nome = "CarroQuebrado", horaIni = 6, horaFim = 22, prob = 0.025f, tarefa = TarefaCenario.Parado, maxNoRaio = 1, raio = 30f, atrai = false,
                duracao = new Vector2(60f, 180f), animacaoDesejada = "olhar_motor", gestoHabito = GestoCenario.Cruzar,
                bloqueios = BloqueioGente.Crianca, gestos = G(new[] { GestoCenario.Cruzar, GestoCenario.Celular }) });
            // Vehicle_LookingInBoot Prob 0,05: porta-malas. FALTA animação e porta-malas que abre
            Add(new TipoCenario { nome = "PortaMalas", horaIni = 6, horaFim = 22, prob = 0.05f, tarefa = TarefaCenario.Parado, maxNoRaio = 1, raio = 30f, atrai = false,
                duracao = new Vector2(10f, 25f), animacaoDesejada = "mexer_porta_malas", bloqueios = BloqueioGente.Crianca });
        }
    }

    public static class GestoCenarioExt
    {
        public static GestosNpc.Gesto Gesto(this GestoCenario g) => (GestosNpc.Gesto)(int)g;
    }
}
