// 26/11/2026 (P09): libera memória do editor antes do play_on (assets sem uso, GC) e diz quanto o processo usa. Só fora do Play.
public static class Script {
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "em Play: nada feito";
    long antes = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64;
    UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate(true);
    UnityEngine.Resources.UnloadUnusedAssets();
    System.GC.Collect(); System.GC.WaitForPendingFinalizers(); System.GC.Collect();
    long depois = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64;
    return $"editor {antes / 1048576} MB -> {depois / 1048576} MB";
  }
}
