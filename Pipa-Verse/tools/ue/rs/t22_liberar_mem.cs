// T22 (21/10/2026): só libera memória do editor (assets sem referência + GC). Não altera cena nem assets.
public static class Script { public static string Run() {
  long a = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
  UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate(true);
  System.GC.Collect(); System.GC.WaitForPendingFinalizers(); System.GC.Collect();
  long b = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
  return $"alocado antes={a/1048576} MB depois={b/1048576} MB";
}}
