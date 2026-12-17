using UnityEditor;
public static class Script { public static string Run() { if (!EditorApplication.isPlaying) return "nao estava em play"; EditorApplication.ExitPlaymode(); return "saindo do play"; } }
