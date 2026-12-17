// 20/10/2026: em Play, não pausa o jogo quando o editor perde o foco (teste por fila)
public static class Script { public static string Run() { UnityEngine.Application.runInBackground = true; UnityEditor.EditorApplication.isPaused = false; return $"runInBackground t={UnityEngine.Time.time:F1}"; } }
