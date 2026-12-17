using UnityEngine;

namespace PipaVerse.Audio
{
    /// <summary>
    /// 18/11/2026 (T11): limitador de pico na SAÍDA do jogo — fica no mesmo objeto do AudioListener (o SonsCidade põe), então pega a
    /// mistura inteira. Nenhuma amostra passa do teto (<see cref="AjustesSom.tetoSaidaDb"/>, −1,5 dBFS): o ganho desce na hora no pico
    /// (sem atraso) e volta devagar (120 ms). Na mistura normal ele quase não age; segura só o acúmulo (briga + buzina + vozes juntas)
    /// que antes estourava a saída.
    /// </summary>
    [DisallowMultipleComponent]
    public class LimitadorSaida : MonoBehaviour
    {
        float teto = 0.84f, ganho = 1f, kVolta = 0.0002f;

        /// <summary>Maior pico que chegou ao limitador (linear) desde <see cref="Zerar"/>.</summary>
        public static float PicoEntrada { get; private set; }
        /// <summary>Maior pico que saiu (linear).</summary>
        public static float PicoSaida { get; private set; }
        /// <summary>Maior redução aplicada (dB, negativo) e quantos blocos de áudio passaram.</summary>
        public static float ReducaoMaxDb { get; private set; }
        public static int Blocos { get; private set; }

        public static void Zerar() { PicoEntrada = PicoSaida = 0f; ReducaoMaxDb = 0f; Blocos = 0; }

        void Awake()
        {
            teto = Mathf.Pow(10f, AjustesSom.Atual.tetoSaidaDb / 20f);
            int taxa = Mathf.Max(8000, AudioSettings.outputSampleRate);
            kVolta = 1f - Mathf.Exp(-1f / (0.12f * taxa));
        }

        void OnAudioFilterRead(float[] data, int canais)
        {
            if (canais <= 0) return;
            float pe = PicoEntrada, ps = PicoSaida, gMin = 1f;
            for (int i = 0; i + canais <= data.Length; i += canais)
            {
                float m = 0f;
                for (int c = 0; c < canais; c++) { float a = data[i + c]; if (a < 0f) a = -a; if (a > m) m = a; }
                if (m > pe) pe = m;
                float precisa = m > teto ? teto / m : 1f;
                ganho += (1f - ganho) * kVolta;
                if (ganho > precisa) ganho = precisa;
                if (ganho < gMin) gMin = ganho;
                for (int c = 0; c < canais; c++) data[i + c] *= ganho;
                float o = m * ganho; if (o > ps) ps = o;
            }
            PicoEntrada = pe; PicoSaida = ps;
            float red = 20f * Mathf.Log10(Mathf.Max(gMin, 1e-6f));
            if (red < ReducaoMaxDb) ReducaoMaxDb = red;
            Blocos++;
        }
    }
}
