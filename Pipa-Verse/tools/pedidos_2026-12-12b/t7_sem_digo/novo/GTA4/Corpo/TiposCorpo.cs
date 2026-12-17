using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // EXE-17: tarefas NM do GTA IV com o mesmo ID do executável (2104–2118). Gatilho no IV: evento 130 CEventSwitch2NM.
    public enum TarefaNM
    {
        Relaxar = 2104,            // NMRelax / NMRollUpAndRelax
        Pose = 2105,               // NMPose
        Apoiar = 2106,             // NMBrace (vai ser atropelado: braceForImpact)
        Tiro = 2107,               // NMShot (tiro e, com variante MELEE, golpe)
        QuedaAlta = 2108,          // NMHighFall
        Equilibrio = 2109,         // NMBalance (empurrão ou tropeço)
        Explosao = 2110,           // NMExplosion
        EmChamas = 2111,           // NMOnFire (não implementado — fora dos 5 escolhidos)
        Script = 2112,             // NMScriptControl
        PularDoVeiculo = 2113,     // NMJumpRollFromRoadVehicle
        Encolher = 2114,           // NMFlinch
        Sentar = 2115,             // NMSit
        Cair = 2116,               // NMFallDown (no Pipa Verse = CatchFall: proteger com os braços)
        VoltarParaAnimacao = 2117, // BlendFromNM (levantar)
        Controlador = 2118,        // CTaskComplexNM
        RolarEscada = 9001         // comportamento RollDownStairs (sem tarefa própria no IV; ID local)
    }

    // EXE-17: variantes escolhidas pelo contexto (nomes do executável).
    public enum VarianteNM
    {
        DEFAULT, POWERFUL_WEAPON, WEAK_POWERFUL_WEAPON, SNIPER_RIFLE, WEAK_SNIPER_RIFLE, SHOTGUN, WEAK_SHOTGUN,
        MELEE, MELEE_BASEBALL, MELEE_KNOCK_DOWN, EXPLOSION, REACT, AGGRESSIVE, STRONG,
        WEAK,           // NMBrace/NMBalance/NMHFall WEAK (idoso/criança)
        MELEE_PASIVE    // NMFlinch MELEE_PASIVE (esbarrão de quem passa)
    }

    // Partes do corpo físico (16 corpos rígidos). A ordem é pai antes de filho.
    public enum ParteCorpo
    {
        Quadril, Lombar, Peito, Cabeca,
        CoxaE, CanelaE, PeE, CoxaD, CanelaD, PeD,
        BracoE, AntebracoE, MaoE, BracoD, AntebracoD, MaoD
    }

    public enum EstadoCorpo { Animado, Cambaleando, Caido, QuedaAlta, Levantando }

    // O que derrubou (escolhe comportamento, tempos e quanto tempo fica no chão). "Queda na rua" do GTA IV.
    public enum TipoQueda { Nenhuma, Golpe, Nocaute, Empurrao, Tropeco, Atropelamento, QuedaAlta, Bicicleta, Explosao }

    // Como o corpo parou no chão — escolhe a animação de levantar (LUT-22: pelo vetor "para cima"/frente da pelve e do peito).
    // No GTA IV: de bruços → ragdoll_trans/inj_front_to_default → get_up; de costas → inj_back_to_default → get_up_back;
    // de lado → inj_lside/rside_to_default (rola) → get_up (família de bruços).
    public enum PosicaoChao { DeBrucos, DeCostas, DeLadoE, DeLadoD }

    // Faixa sorteada: o IV sorteia vários parâmetros entre mínimo e máximo (rand × 3,05e−5) — EXE-17.
    [Serializable]
    public struct Faixa
    {
        public float min, max;
        public Faixa(float a, float b) { min = a; max = b; }
        public float Sortear() => UnityEngine.Random.Range(min, max);
    }

    // Chance em % como no IV (probabilidade × 100 contra rand & 100) — EXE-17.
    public static class SorteioNM
    {
        public static bool Chance(float probabilidade01) => UnityEngine.Random.Range(0, 100) < Mathf.RoundToInt(probabilidade01 * 100f);
    }

    // A interface de impacto é a da frente de luta: IReceptorImpacto (GTA4\Luta\TiposLuta.cs), implementada pelo CorpoAtivo.
}
