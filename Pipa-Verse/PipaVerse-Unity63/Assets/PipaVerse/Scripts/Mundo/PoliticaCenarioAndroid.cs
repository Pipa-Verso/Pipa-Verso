using System;

namespace PipaVerse.Mundo
{
    // Hipóteses do piloto Redmi. PSS e texturas são sinais independentes.
    internal sealed class PoliticaCenarioAndroid
    {
        internal const int RegimeMb = 800, PicoMb = 1000, TexturasMb = 256;
        internal const float MontagemMs = 1.5f;
        internal int Cpu, Gpu;
        internal bool Pressao;
        int cpuAlta, gpuAlta, folga;
        float avisoAte;
        readonly float[] cargas = new float[40], ordem = new float[40];
        int amostras, proxima;
        internal float P95 = 2f;

        internal void Utilizavel(float segundos)
        {
            cargas[proxima] = segundos;
            proxima = (proxima + 1) % cargas.Length;
            amostras = Math.Min(amostras + 1, cargas.Length);
            Array.Copy(cargas, ordem, amostras);
            Array.Sort(ordem, 0, amostras);
            if (amostras >= 10) P95 = ordem[(int)Math.Ceiling(amostras * .95) - 1];
        }

        // Limite de duas células para não disparar uma cascata após um travamento.
        internal float Antecipar(float velocidade, float celula)
        {
            if (velocidade < .5f || velocidade > 60f) return 0f;
            return Math.Min(2 * celula, Math.Max(12f, velocidade) * P95 + 6f);
        }

        internal void Aviso(float agora)
        {
            avisoAte = agora + 30f;
            Pressao = true;
            folga = 0;
        }

        internal void Memoria(float agora, int pss, int texturas)
        {
            if (agora < avisoAte || pss >= RegimeMb || texturas >= TexturasMb) Pressao = true;
            else if (pss > 0 && pss < 760 && texturas < 240) Pressao = false;
        }

        internal bool Admitir(int pss, int exclusivos, int temporarios, bool essencial)
        {
            // Sem telemetria mantém o piso e os pinos, sem especular com a folga.
            if (pss <= 0) return essencial;
            if ((long)pss + exclusivos + temporarios > PicoMb) return false;
            return essencial || (!Pressao && pss + exclusivos <= RegimeMb);
        }

        // Uma chamada por janela completa de cinco segundos. Zero indica sinal ausente.
        internal void Janela(double cpu, double gpu, bool termicaOk)
        {
            cpuAlta = cpu > 13.33 ? cpuAlta + 1 : 0;
            gpuAlta = gpu > 14 ? gpuAlta + 1 : 0;
            if (cpuAlta >= 2) { Cpu = Math.Min(2, Cpu + 1); cpuAlta = 0; }
            if (gpuAlta >= 2) { Gpu = Math.Min(2, Gpu + 1); gpuAlta = 0; }
            folga = !Pressao && termicaOk && cpu > 0 && cpu < 13.33 && gpu > 0 && gpu < 13.33 ? folga + 1 : 0;
            if (folga < 6) return;
            Cpu = Math.Max(0, Cpu - 1);
            Gpu = Math.Max(0, Gpu - 1);
            folga = 0;
        }
    }
}
