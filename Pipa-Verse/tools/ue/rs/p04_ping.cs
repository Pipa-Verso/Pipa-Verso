using UnityEditor;
public static class Script { public static string Run() => $"vivo play={EditorApplication.isPlaying} compilando={EditorApplication.isCompiling}"; }
