using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // NPC-04 / EXE-01/02/05: IDs das tarefas do GTA IV (GetTaskType, slot 3 da vtable). Os sem ID no exe ficam em 10000+.
    public enum IdTarefa
    {
        Nada = 200,                 // CTaskSimpleNone
        Sequencia = 244,            // CTaskComplexSequence
        Susto = 300,                // reação genérica de susto/pânico [inferido]
        Dizer = 301,                // CTaskSimpleSay
        SacudirPunho = 302,         // CTaskSimpleShakeFist → aqui: xingar de longe (fala + apontar)
        Assistir = 321,             // ShockingEventWatch
        FugirChoque = 322,          // ShockingEventFlee
        IrVer = 323,                // ShockingEventGoto
        SairApressado = 324,        // ShockingEventHurryAway
        Cenario = 350,              // StationaryScenario (EXE-05)
        Conversa = 355,             // ChatScenario
        ConversaCelular = 363,      // MobileChatScenario
        Encolher = 412,             // Cower [inferido]
        MaosAoAlto = 413,           // HandsUp [inferido]
        Abaixar = 415,              // Duck
        PassoEvasivo = 502,         // EvasiveStep
        ContornarCarro = 508,
        ContornarObjeto = 510,
        ContornarFogo = 514,
        AfastarDeObstaculo = 516,   // Move_StepAwayFromCollisionObjects (EXE-02)
        MergulhoLateral = 519,      // SidewaysDive
        InvestigarCorpo = 600,
        ReagirArma = 601,
        SairDoCaminho = 603,        // [inferido]
        SairDaMira = 605,           // AvoidPlayerTargetting
        RoubarDeVolta = 702,
        FugirPonto = 910,           // SmartFleePoint
        FugirEntidade = 911,        // SmartFleeEntity
        DesviarPedestre = 917,      // MoveAvoidOtherPedWhileWandering
        VoltarNavMesh = 960,        // MoveGetOntoMainNavMesh
        FugirMergulho = 966,
        RepassarLider = 1200,       // grupo: o líder decide (NPC-08)
        Combate = 1900,             // aqui vira Revidar (RevideNpc) — NPC-05
        UsarCelular = 1600,
        // sem ID no exe (Pipa Verse)
        Olhar = 10000,              // "H" do ShockingEvents
        Filmar = 10001,             // POL-03: assistir com o celular
        ChamarPolicia = 10002,      // CTaskComplexMobileMakeCall (NPC-11 murdercallpolice)
        Revidar = 10003,            // RevideNpc existente
        Xingar = 10004,             // fala de xingar (1700 do m_norm [inferido])
    }

    // Uma resposta do .ped (NPC-02): tarefa + pesos por relação com quem causou (R/O/G/N) + a pé/no veículo.
    [Serializable]
    public struct RespostaDecisao
    {
        public IdTarefa tarefa;
        public float respeito, odio, gosta, naoGosta;
        public bool aPe, emVeiculo;
        public RespostaDecisao(IdTarefa t, float r, float o, float g, float n, bool aPe = true, bool emVeiculo = false)
        { tarefa = t; respeito = r; odio = o; gosta = g; naoGosta = n; this.aPe = aPe; this.emVeiculo = emVeiculo; }
        // Neutro usa a 4ª coluna, como o GTA faz com eventos sem autor (NPC-02) [inferido].
        public float Peso(NivelRelacao n) => n == NivelRelacao.Respeito ? respeito : n == NivelRelacao.Odeia ? odio : n == NivelRelacao.Gosta ? gosta : naoGosta;
    }

    // Bloco "ID_DO_EVENTO,4," com até 6 respostas (NPC-02). O evento é o ID do exe (EXE-06).
    [Serializable]
    public class BlocoDecisao
    {
        public int eventoGta;
        public List<RespostaDecisao> respostas = new List<RespostaDecisao>();
    }

    // Decision maker (.ped) como ScriptableObject (EXE-06). Sem asset, os padrões do código (Decisores) valem.
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Perfil de decisão (.ped)", fileName = "PerfilDecisao")]
    public class PerfilDecisao : ScriptableObject
    {
        public string nomeGta = "m_norm";
        public List<BlocoDecisao> blocos = new List<BlocoDecisao>();

        public BlocoDecisao Bloco(int ev)
        {
            for (int i = 0; i < blocos.Count; i++) if (blocos[i].eventoGta == ev) return blocos[i];
            return null;
        }

        // Os 4 desvios fixos de TODOS os perfis, até o m_empty (NPC-18).
        public void AcrescentarDesviosFixos()
        {
            Add(13, new RespostaDecisao(IdTarefa.DesviarPedestre, 100, 100, 100, 100));
            Add(56, new RespostaDecisao(IdTarefa.ContornarCarro, 100, 100, 100, 100));
            Add(44, new RespostaDecisao(IdTarefa.ContornarObjeto, 100, 100, 100, 100));
            Add(46, new RespostaDecisao(IdTarefa.ContornarFogo, 0, 0, 0, 100));
        }

        public PerfilDecisao Add(int ev, params RespostaDecisao[] r)
        {
            var b = Bloco(ev);
            if (b == null) { b = new BlocoDecisao { eventoGta = ev }; blocos.Add(b); }
            b.respostas.AddRange(r);
            return this;
        }
    }
}
