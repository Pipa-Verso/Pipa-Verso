using System;

namespace PipaVerse.GTA4
{
    // NPC-28 (pedVariations.dat / pedProps.dat): etiquetas de peça e peso por clima. Flags do GTA: BULK, JOB, SUNNY, WET, MAT1;
    // adereços: HOT_WEATHER, COLD_WEATHER, EXPENSIVE, CHEAP. PARCIAL: falta ligar no catálogo Genies offline (quem escolhe a roupa).
    [Flags]
    public enum EtiquetaPeca { Nenhuma = 0, Calor = 1, Chuva = 2, Frio = 4, Trabalho = 8, Rico = 16, Simples = 32, Volumosa = 64 }

    public enum Clima { Sol, Nublado, Chuva, Frio }

    public static class VariacaoClima
    {
        // Peso de sorteio de uma peça para o clima (0 = proibida). SUNNY só no sol, WET só na chuva; JOB só para quem trabalha.
        public static float Peso(EtiquetaPeca e, Clima clima, bool trabalhando)
        {
            if ((e & EtiquetaPeca.Trabalho) != 0 && !trabalhando) return 0f;
            if (trabalhando && (e & EtiquetaPeca.Trabalho) == 0) return 0.2f;               // o gari quase sempre de uniforme
            float w = 1f;
            if ((e & EtiquetaPeca.Calor) != 0) w *= clima == Clima.Sol ? 2f : clima == Clima.Chuva || clima == Clima.Frio ? 0.15f : 0.8f;
            if ((e & EtiquetaPeca.Chuva) != 0) w *= clima == Clima.Chuva ? 3f : 0f;
            if ((e & EtiquetaPeca.Frio) != 0 || (e & EtiquetaPeca.Volumosa) != 0) w *= clima == Clima.Frio || clima == Clima.Chuva ? 2.5f : clima == Clima.Sol ? 0.3f : 1f;
            return w;
        }
    }
}
