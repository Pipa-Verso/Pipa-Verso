public static class Script { public static string Run() => $"frame={UnityEngine.Time.frameCount} t={UnityEngine.Time.time:F2} paused={UnityEditor.EditorApplication.isPaused}"; }
