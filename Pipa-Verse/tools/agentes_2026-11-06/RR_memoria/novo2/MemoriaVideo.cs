using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Medição honesta da memória (06/11/2026, agente RR): o Eduardo rodou num PC de 14 GB / placa de 2 GB e o jogo foi a 12 GB de
    /// RAM no quarto do prólogo, com a placa cheia — as nossas contas (ProfilerRecorder "System/Total Used") diziam 3,5 GB. Aqui
    /// é o que o WINDOWS diz do processo e o que a PLACA diz do processo:
    /// <list type="bullet">
    /// <item>RAM: working set (residente), commit privado (o que o Gerenciador de Tarefas mostra e o que pesa no limite da
    ///   máquina) e os picos — K32GetProcessMemoryInfo (P/Invoke, funciona no IL2CPP; ver <see cref="MemoriaRelatorio.Processo"/>);</item>
    /// <item>vídeo: IDXGIAdapter3::QueryVideoMemoryInfo do adaptador do jogo — LOCAL = memória dedicada da placa usada por este
    ///   processo e o orçamento que o driver dá a ele; NÃO LOCAL = memória compartilhada (RAM do sistema usada pela placa). Quando
    ///   o uso local passa do orçamento o driver tira recursos da placa para a RAM (transborda): é isso que aparece como RAM a mais.</item>
    /// </list>
    /// A chamada COM é feita pela tabela de funções (Marshal.GetDelegateForFunctionPointer) só com IntPtr/uint/int — sem
    /// [ComImport], que o IL2CPP não garante. Fora do Windows (ou se a DXGI falhar) devolve -1.
    /// </summary>
    public static class MemoriaVideo
    {
        /// <summary>Uma leitura (MB; -1 = não disponível).</summary>
        public struct Leitura
        {
            public float wsMb, wsPicoMb, commitMb, commitPicoMb;
            public float vidLocalMb, vidLocalOrcMb, vidNaoLocalMb, vidNaoLocalOrcMb;
            /// <summary>
            /// 06/11/2026 (RR, 2ª rodada): o mesmo vídeo segundo o contador do Windows "GPU Process Memory" (o que o Gerenciador de
            /// Tarefas mostra). Na build 3 a DXGI dizia 0,4–1,3 GB na cidade e o Windows 1,1–4,1 GB; no quarto batiam. Fica nos dois.
            /// </summary>
            public float winDedicadaMb, winCompartilhadaMb;
            /// <summary>O maior dos dois (DXGI x Windows) — o que o orçamento usa, para não subestimar.</summary>
            public float VideoUsoMb => Math.Max(vidLocalMb, winDedicadaMb);

            /// <summary>"RAM ws/commit (pico) | vídeo dedicada/orçamento | compartilhada" para o log.</summary>
            public override string ToString() =>
                $"RAM ws {wsMb:F0} (pico {wsPicoMb:F0}) commit {commitMb:F0} (pico {commitPicoMb:F0}) MB | vídeo dedicada {vidLocalMb:F0}/{vidLocalOrcMb:F0} MB do orçamento" +
                $"{(vidLocalOrcMb > 0 && vidLocalMb > vidLocalOrcMb ? " (ACIMA)" : "")} | compartilhada {vidNaoLocalMb:F0} MB | Windows: dedicada {winDedicadaMb:F0} compartilhada {winCompartilhadaMb:F0} MB";
        }

        /// <summary>Nome do adaptador escolhido e memória dedicada dele (MB), ou vazio.</summary>
        public static string Adaptador { get; private set; } = "";
        public static float AdaptadorDedicadaMb { get; private set; } = -1f;
        /// <summary>Erro da DXGI, se houve (vazio = funcionou).</summary>
        public static string Erro { get; private set; } = "";

        /// <summary>Lê tudo agora (≈ microssegundos; o adaptador é escolhido na 1ª vez).</summary>
        public static Leitura Ler()
        {
            var l = new Leitura { wsMb = -1, wsPicoMb = -1, commitMb = -1, commitPicoMb = -1, vidLocalMb = -1, vidLocalOrcMb = -1, vidNaoLocalMb = -1, vidNaoLocalOrcMb = -1, winDedicadaMb = -1, winCompartilhadaMb = -1 };
            const float MB = 1024f * 1024f;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                var c = new Contadores { cb = (uint)Marshal.SizeOf<Contadores>() };
                if (K32GetProcessMemoryInfo(GetCurrentProcess(), ref c, c.cb))
                {
                    l.wsMb = c.WorkingSetSize.ToUInt64() / MB; l.wsPicoMb = c.PeakWorkingSetSize.ToUInt64() / MB;
                    l.commitMb = c.PrivateUsage.ToUInt64() / MB; l.commitPicoMb = c.PeakPagefileUsage.ToUInt64() / MB;
                }
            }
            catch { }
            try
            {
                if (adaptador3 == IntPtr.Zero && !desistiu) Abrir();
                if (adaptador3 != IntPtr.Zero)
                {
                    if (info == IntPtr.Zero) info = Marshal.AllocHGlobal(64);
                    if (qvmi(adaptador3, 0, 0, info) >= 0) { l.vidLocalOrcMb = Marshal.ReadInt64(info, 0) / MB; l.vidLocalMb = Marshal.ReadInt64(info, 8) / MB; }
                    if (qvmi(adaptador3, 0, 1, info) >= 0) { l.vidNaoLocalOrcMb = Marshal.ReadInt64(info, 0) / MB; l.vidNaoLocalMb = Marshal.ReadInt64(info, 8) / MB; }
                }
            }
            catch (Exception e) { Erro = e.GetType().Name + ": " + e.Message; desistiu = true; adaptador3 = IntPtr.Zero; }
            try { LerPdh(); l.winDedicadaMb = pdhDed; l.winCompartilhadaMb = pdhComp; } catch { pdhDesistiu = true; }
#endif
            return l;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        struct Contadores
        {
            public uint cb, PageFaultCount;
            public UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage,
                QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage;
        }
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(IntPtr processo, ref Contadores c, uint tamanho);
        [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(IntPtr iid, out IntPtr fabrica);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnEnum(IntPtr eu, uint i, out IntPtr adaptador);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnDesc(IntPtr eu, IntPtr desc);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnQi(IntPtr eu, IntPtr iid, out IntPtr obj);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnQvmi(IntPtr eu, uint no, int grupo, IntPtr info);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate uint FnRelease(IntPtr eu);

        static IntPtr adaptador3, info; static FnQvmi qvmi; static bool desistiu;

        // ---- contador do Windows (PDH), o mesmo do Gerenciador de Tarefas; lido no máximo 1× por segundo
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhOpenQueryW(string fonte, IntPtr dado, out IntPtr consulta);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr consulta, string caminho, IntPtr dado, out IntPtr contador);
        [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr consulta);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhGetFormattedCounterArrayW(IntPtr contador, uint formato, ref uint bytes, out uint itens, IntPtr buffer);
        static IntPtr pdhQ, pdhCDed, pdhCComp; static bool pdhDesistiu; static float pdhDed = -1, pdhComp = -1, pdhProx;
        const uint PDH_FMT_LARGE = 0x400, PDH_MORE_DATA = 0x800007D2;

        static void LerPdh()
        {
            if (pdhDesistiu || Time.realtimeSinceStartup < pdhProx) return;
            pdhProx = Time.realtimeSinceStartup + 1f;
            if (pdhQ == IntPtr.Zero)
            {
                if (PdhOpenQueryW(null, IntPtr.Zero, out pdhQ) != 0) { pdhDesistiu = true; return; }
                uint pid = GetCurrentProcessId();
                if (PdhAddEnglishCounterW(pdhQ, $@"\GPU Process Memory(pid_{pid}_*)\Dedicated Usage", IntPtr.Zero, out pdhCDed) != 0 ||
                    PdhAddEnglishCounterW(pdhQ, $@"\GPU Process Memory(pid_{pid}_*)\Shared Usage", IntPtr.Zero, out pdhCComp) != 0) { pdhDesistiu = true; return; }
            }
            if (PdhCollectQueryData(pdhQ) != 0) return;
            pdhDed = Somar(pdhCDed); pdhComp = Somar(pdhCComp);
        }

        // PDH_FMT_COUNTERVALUE_ITEM_W (64 bits): szName (8) + CStatus (4) + preenchimento (4) + largeValue (8) = 24 bytes
        static float Somar(IntPtr contador)
        {
            uint bytes = 0;
            uint r = PdhGetFormattedCounterArrayW(contador, PDH_FMT_LARGE, ref bytes, out uint n, IntPtr.Zero);
            if (r != PDH_MORE_DATA || bytes == 0) return -1f;
            var buf = Marshal.AllocHGlobal((int)bytes);
            try
            {
                if (PdhGetFormattedCounterArrayW(contador, PDH_FMT_LARGE, ref bytes, out n, buf) != 0) return -1f;
                int passo = IntPtr.Size == 8 ? 24 : 16, val = IntPtr.Size == 8 ? 16 : 8;
                long soma = 0;
                for (int i = 0; i < n; i++) soma += Marshal.ReadInt64(buf, i * passo + val);
                return soma / (1024f * 1024f);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        static T Funcao<T>(IntPtr obj, int indice) where T : class
            => Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), indice * IntPtr.Size), typeof(T)) as T;

        static IntPtr Guid_(string s)
        {
            var b = new Guid(s).ToByteArray(); var p = Marshal.AllocHGlobal(16); Marshal.Copy(b, 0, p, 16); return p;
        }

        // vtables: IUnknown 0–2, IDXGIObject 3–6, IDXGIFactory 7–11, IDXGIFactory1 12 EnumAdapters1;
        // IDXGIAdapter 7–9, IDXGIAdapter1 10 GetDesc1, IDXGIAdapter2 11, IDXGIAdapter3 12–13, 14 QueryVideoMemoryInfo.
        // DXGI_ADAPTER_DESC1: Description WCHAR[128] (0), DedicatedVideoMemory (272), Flags (304; 2 = software).
        static void Abrir()
        {
            desistiu = true;   // uma tentativa por execução
            IntPtr gF = Guid_("770aae78-f26f-4dba-a829-253c83d1b387"), gA3 = Guid_("645967A4-1392-4310-A798-8053CE3E93FD");
            IntPtr desc = Marshal.AllocHGlobal(512), tmp = Marshal.AllocHGlobal(64);
            try
            {
                if (CreateDXGIFactory1(gF, out var fab) < 0 || fab == IntPtr.Zero) { Erro = "CreateDXGIFactory1 falhou"; return; }
                var enumerar = Funcao<FnEnum>(fab, 12);
                string alvo = SystemInfo.graphicsDeviceName ?? "";
                IntPtr melhor = IntPtr.Zero; int melhorNota = -1;
                for (uint i = 0; i < 8; i++)
                {
                    if (enumerar(fab, i, out var a) < 0 || a == IntPtr.Zero) break;
                    Funcao<FnDesc>(a, 10)(a, desc);
                    string nome = Marshal.PtrToStringUni(desc) ?? ""; long ded = Marshal.ReadInt64(desc, 272); int flags = Marshal.ReadInt32(desc, 304);
                    IntPtr a3 = IntPtr.Zero;
                    if ((flags & 2) == 0 && Funcao<FnQi>(a, 0)(a, gA3, out a3) >= 0 && a3 != IntPtr.Zero)
                    {
                        // o adaptador do jogo é o que já tem uso deste processo; empate → o de mesmo nome da Unity; depois o de mais memória
                        var q = Funcao<FnQvmi>(a3, 14); long uso = q(a3, 0, 0, tmp) >= 0 ? Marshal.ReadInt64(tmp, 8) : 0;
                        int nota = (uso > 0 ? 4 : 0) + (alvo.Length > 0 && (nome.Contains(alvo) || alvo.Contains(nome.Trim())) ? 2 : 0) + (ded > 512L << 20 ? 1 : 0);
                        if (nota > melhorNota)
                        {
                            if (melhor != IntPtr.Zero) Funcao<FnRelease>(melhor, 2)(melhor);
                            melhor = a3; melhorNota = nota; qvmi = q; Adaptador = nome.Trim(); AdaptadorDedicadaMb = ded / (1024f * 1024f);
                        }
                        else Funcao<FnRelease>(a3, 2)(a3);
                    }
                    Funcao<FnRelease>(a, 2)(a);
                }
                Funcao<FnRelease>(fab, 2)(fab);
                adaptador3 = melhor;
                if (melhor != IntPtr.Zero) desistiu = false; else Erro = "nenhum IDXGIAdapter3";
            }
            catch (Exception e) { Erro = e.GetType().Name + ": " + e.Message; }
            finally { Marshal.FreeHGlobal(gF); Marshal.FreeHGlobal(gA3); Marshal.FreeHGlobal(desc); Marshal.FreeHGlobal(tmp); }
        }
#endif
    }
}
