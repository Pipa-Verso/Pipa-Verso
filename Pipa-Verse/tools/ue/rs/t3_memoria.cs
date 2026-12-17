// T3: memória agora (processo do editor + Unity alocado/reservado + texturas).
using UnityEngine.Profiling;
public static class Script { public static string Run() { var p = System.Diagnostics.Process.GetCurrentProcess(); p.Refresh();
  return $"ws={p.WorkingSet64 / 1048576} MB privado={p.PrivateMemorySize64 / 1048576} MB unityAloc={Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB reservado={Profiler.GetTotalReservedMemoryLong() / 1048576} MB gfx={Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB play={UnityEngine.Application.isPlaying}"; } }
