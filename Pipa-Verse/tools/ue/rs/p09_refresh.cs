// P09: fora do Play — reimporta e espera compilar
public static class Script { public static string Run() { if (UnityEditor.EditorApplication.isPlaying) return "em Play"; UnityEditor.AssetDatabase.Refresh(); return "refresh; compilando=" + UnityEditor.EditorApplication.isCompiling; } }
