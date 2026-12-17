using UnityEditor; public static class Script { public static string Run() { var e = EditorPrefs.GetBool("ErrorPause"); EditorApplication.isPaused = false; return "despausado; errorPause=" + e; } }
