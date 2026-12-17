// 16/10/2026: script alterado com o Unity em Play NÃO recompila no meio do jogo — espera o Play acabar
// (Preferences > General > Script Changes While Playing = Recompile After Finished Playing). Só lê/grava EditorPrefs.
public static class Script { public static string Run() {
  int antes = UnityEditor.EditorPrefs.GetInt("ScriptCompilationDuringPlay", 0);
  UnityEditor.EditorPrefs.SetInt("ScriptCompilationDuringPlay", 1);
  return $"antes={antes} agora={UnityEditor.EditorPrefs.GetInt("ScriptCompilationDuringPlay", 0)} (0 recompila e continua, 1 depois do Play, 2 para o Play)";
} }
