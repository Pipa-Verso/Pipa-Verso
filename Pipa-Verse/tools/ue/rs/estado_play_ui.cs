using UnityEngine; using UnityEditor;
public static class Script { public static string Run() => $"play={EditorApplication.isPlaying} compilando={EditorApplication.isCompiling}"; }
