// BUG1C: libera memória do editor antes do Play (sem gravar nada)
public static class Script { public static string Run() { UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); return "ok " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; } }
