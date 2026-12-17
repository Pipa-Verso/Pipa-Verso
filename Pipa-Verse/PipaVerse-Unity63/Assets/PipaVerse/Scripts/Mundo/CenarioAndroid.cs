using UnityEngine;

namespace PipaVerse.Mundo
{
    internal static class CenarioAndroid
    {
        internal static PoliticaCenarioAndroid Plano { get; private set; }
        internal static int Cpu => Plano == null ? 0 : Plano.Pressao ? 2 : Plano.Cpu;
        internal static int Gpu => Plano == null ? 0 : Plano.Pressao ? 2 : Plano.Gpu;
        internal static float FatiaMs => PoliticaCenarioAndroid.MontagemMs / (1 + Cpu);
        internal static float MaiorPassoMs;
        internal static int Bloqueios, Recargas;
        static int pss = 0, reserva, texturas = 0;
        internal static bool BloqueioEssencial { get; private set; }
        static string bloqueada;
        internal static string Estado => Plano == null ? "" :
            $" | Android PSS {pss} MB (+{reserva} pendentes), texturas {texturas} MB, pressão {Plano.Pressao}, CPU/GPU {Cpu}/{Gpu}, p95 {Plano.P95:F2}s, passo máx {MaiorPassoMs:F2}ms, bloqueios {Bloqueios}, recargas {Recargas}";

        // Sem manifesto de custos no índice atual. Estimativas incrementais por anel,
        // sem creditar descargas nem somar contadores do Unity ao PSS.
        internal static bool Admitir(string endereco, int nivel, bool essencial)
        {
            BloqueioEssencial = false;
            int novos = nivel == 0 ? 32 : 16;
            if (Plano.Admitir(pss > 0 ? pss + reserva : 0, novos, 32, essencial))
            {
                bloqueada = null;
                reserva += novos;
                return true;
            }
            BloqueioEssencial = essencial;
            if (bloqueada != endereco)
            {
                bloqueada = endereco;
                Bloqueios++;
                StreamingSetores.PedirLimpeza();
                Debug.LogWarning($"[Setores] carga adiada {endereco}{Estado}");
            }
            return false;
        }

        internal static void Parar()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Application.lowMemory -= Aviso;
            Plano = null;
#endif
        }

        internal static void Iniciar()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Parar();
            Plano = new PoliticaCenarioAndroid();
            Application.lowMemory += Aviso;
            pss = reserva = texturas = Bloqueios = Recargas = 0;
            bloqueada = null;
            MaiorPassoMs = 0;
            BloqueioEssencial = false;
            leitura = null;
            proxima = 0;
            inicio = Time.unscaledTime;
            cpu = gpu = nCpu = nGpu = 0;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static readonly FrameTiming[] tempos = new FrameTiming[1];
        static float inicio, proxima;
        static double cpu, gpu;
        static int nCpu, nGpu;
        static System.Threading.Tasks.Task<int> leitura;
        static int refletida;

        static void Aviso()
        {
            Plano.Aviso(Time.unscaledTime);
            StreamingSetores.PedirLimpeza();
            proxima = 0;
        }

        // Debug.getPss pode percorrer /proc. Isolar a leitura da thread de jogo.
        static int LerPss()
        {
            if (AndroidJNI.AttachCurrentThread() != 0) return 0;
            try
            {
                using (var debug = new AndroidJavaClass("android.os.Debug"))
                    return (int)((debug.CallStatic<long>("getPss") + 1023) / 1024);
            }
            catch (AndroidJavaException) { return 0; }
            finally { AndroidJNI.DetachCurrentThread(); }
        }

        static bool TermicaOk()
        {
            try
            {
                using (var versao = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (versao.GetStatic<int>("SDK_INT") < 29) return false;
                }
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var atividade = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var energia = atividade.Call<AndroidJavaObject>("getSystemService", "power"))
                    return energia.Call<int>("getCurrentThermalStatus") <= 1;
            }
            catch (AndroidJavaException) { return false; }
        }
#endif

        internal static void Quadro()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            float agora = Time.unscaledTime;
            if (leitura != null && leitura.IsCompleted)
            {
                pss = leitura.IsFaulted ? 0 : leitura.Result;
                reserva -= refletida;
                leitura = null;
            }
            if (agora >= proxima && leitura == null)
            {
                proxima = agora + (Plano.Pressao ? 1f : 2f);
                refletida = CenasSetores.EmAndamento == 0 ? reserva : 0;
                leitura = System.Threading.Tasks.Task.Run(LerPss);
            }
            texturas = (int)(Texture.totalTextureMemory / 1048576UL);
            bool anterior = Plano.Pressao;
            Plano.Memoria(agora, pss, texturas);
            if (!anterior && Plano.Pressao) StreamingSetores.PedirLimpeza();

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, tempos) > 0)
            {
                var t = tempos[0];
                double principal = t.cpuMainThreadFrameTime - t.cpuMainThreadPresentWaitTime;
                if (principal > 0) { cpu += principal; nCpu++; }
                if (t.gpuFrameTime > 0) { gpu += t.gpuFrameTime; nGpu++; }
            }
            if (agora - inicio < 5f) return;
            Plano.Janela(nCpu > 0 ? cpu / nCpu : 0, nGpu > 0 ? gpu / nGpu : 0, TermicaOk());
            inicio = agora;
            cpu = gpu = nCpu = nGpu = 0;
#endif
        }
    }
}
