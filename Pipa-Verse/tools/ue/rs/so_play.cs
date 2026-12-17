// 16/10/2026: só lê se o Unity está em Play/compilando (não faz Refresh)
public static class Script { public static string Run() => $"play={UnityEditor.EditorApplication.isPlaying} compilando={UnityEditor.EditorApplication.isCompiling}"; }
