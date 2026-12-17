using UnityEditor;
public static class Script { public static string Run() { bool p = EditorApplication.isPlaying; EditorApplication.isPlaying = false; return "estava em play=" + p; } }
