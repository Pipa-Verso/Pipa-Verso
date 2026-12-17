// 24/11/2026 (T26 b20) — MEMÓRIA DO PLAY PARADO. Só LÊ: não muda nada no jogo, não teleporta, não cria nem destrói objeto.
// Rodar COM o Play já ligado e a cidade carregada (jogador parado), antes de qualquer teste:
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b20/t26_memoria_play.cs" 30
// Volta na hora ("medição iniciada"); a cada 2 s, durante 60 s, ACRESCENTA uma linha em b20/memoria_play.txt (cada linha é gravada
// na hora: se o editor cair, o que foi medido fica). Colunas: hora; t; processo (working set e bytes privados, MB — o número que o
// vigia da máquina vê); Unity nativo alocado/reservado (Profiler.GetTotalAllocatedMemoryLong / GetTotalReservedMemoryLong); gerenciado
// usado/heap (Profiler.GetMonoUsedSizeLong / GetMonoHeapSizeLong); vídeo (GetAllocatedMemoryForGraphicsDriver); cenas carregadas
// (total, Perto_/Medio_/Longe_ e os nomes); posição do jogador. No fim: mínimo/máximo do processo e quanto cresceu parado.
// Chamar de novo durante a medição recomeça os 60 s. Sair do Play encerra (grava a linha "saiu do Play").
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using UnityEngine.Profiling; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b20/memoria_play.txt";
  const double PASSO_S = 2.0, DURACAO_S = 60.0;
  [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
  struct MemProc { public uint cb, PageFaultCount; public System.UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage; }
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern System.IntPtr GetCurrentProcess();
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(System.IntPtr h, out MemProc m, uint cb);

  static double t0, proxima; static int amostras; static long wsMin, wsMax, ws0;
  static long Mb(long b) => b / (1024L * 1024L);

  /// <summary>Working set e bytes privados do processo do editor (bytes); false se o Windows não respondeu.</summary>
  static bool Processo(out long ws, out long priv) {
    ws = priv = 0;
    try {
      MemProc m; uint cb = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemProc));
      if (!K32GetProcessMemoryInfo(GetCurrentProcess(), out m, cb)) return false;
      ws = (long)m.WorkingSetSize.ToUInt64(); priv = (long)m.PrivateUsage.ToUInt64(); return true;
    } catch { return false; }
  }

  /// <summary>Uma linha de medida (só leitura do estado do jogo).</summary>
  static string Linha(double t) {
    Processo(out long ws, out long priv);
    if (amostras == 0) { ws0 = wsMin = wsMax = ws; } else { if (ws < wsMin) wsMin = ws; if (ws > wsMax) wsMax = ws; }
    amostras++;
    int perto = 0, medio = 0, longe = 0; var nomes = new List<string>();
    for (int i = 0; i < SceneManager.sceneCount; i++) {
      var s = SceneManager.GetSceneAt(i); if (!s.isLoaded) { nomes.Add("(" + s.name + " carregando)"); continue; }
      nomes.Add(s.name);
      if (s.name.StartsWith("Perto_")) perto++; else if (s.name.StartsWith("Medio_")) medio++; else if (s.name.StartsWith("Longe_")) longe++;
    }
    var j = PipaVerse.Jogador.Atual; string pos = "sem jogador";
    if (j != null) { var p = j.transform.position; pos = string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:0.00},{1:0.00},{2:0.00})", p.x, p.y, p.z); }
    return $"{System.DateTime.Now:HH:mm:ss}; t={t:0}s; processo {Mb(ws)} MB (privado {Mb(priv)}); nativo alocado {Mb(Profiler.GetTotalAllocatedMemoryLong())} / reservado {Mb(Profiler.GetTotalReservedMemoryLong())}; gerenciado usado {Mb(Profiler.GetMonoUsedSizeLong())} / heap {Mb(Profiler.GetMonoHeapSizeLong())}; vídeo {Mb(Profiler.GetAllocatedMemoryForGraphicsDriver())}; cenas {nomes.Count} (Perto {perto}, Medio {medio}, Longe {longe}); jogador {pos}; cenas: {string.Join(" ", nomes)}";
  }

  static void Gravar(string s) { try { System.IO.File.AppendAllText(SAIDA, s + System.Environment.NewLine); } catch { } }

  static void Tick() {
    if (!EditorApplication.isPlaying) { Gravar($"{System.DateTime.Now:HH:mm:ss}; saiu do Play — medição encerrada com {amostras} amostras"); EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup - t0; if (t < proxima) return;
    proxima += PASSO_S; Gravar(Linha(t));
    if (t >= DURACAO_S) {
      EditorApplication.update -= Tick;
      Gravar($"RESUMO: {amostras} amostras em {t:0} s; processo mínimo {Mb(wsMin)} MB, máximo {Mb(wsMax)} MB, primeira {Mb(ws0)} MB; cresceu parado {Mb(wsMax - ws0)} MB");
    }
  }

  /// <summary>Ponto de entrada do rs.sh: começa a medição (60 s, uma linha a cada 2 s) e volta na hora.</summary>
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play — ligar o Play e entrar na cidade antes";
    EditorApplication.update -= Tick; amostras = 0; t0 = EditorApplication.timeSinceStartup; proxima = 0.0;
    Gravar(""); Gravar($"=== memória do Play — início {System.DateTime.Now:dd/MM/yyyy HH:mm:ss}; nível do streaming {PipaVerse.Mundo.StreamingSetores.Nivel}; sem anel longe {PipaVerse.Mundo.StreamingSetores.SemLonge}; visão {PipaVerse.Mundo.StreamingSetores.Visao:0} m, médio {PipaVerse.Mundo.StreamingSetores.Medio:0} m; RAM da máquina {SystemInfo.systemMemorySize} MB ===");
    string primeira = Linha(0.0); Gravar(primeira); proxima = PASSO_S;
    EditorApplication.update += Tick;
    return "medição iniciada (60 s, a cada 2 s) em " + SAIDA + " | " + primeira;
  }
}
