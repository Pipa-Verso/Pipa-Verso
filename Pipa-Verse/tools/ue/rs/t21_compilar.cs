// 19/11/2026 (T21): pede o Refresh/compilação e diz o estado
public static class Script { public static string Run() { UnityEditor.AssetDatabase.Refresh(); return $"refresh compilando={UnityEditor.EditorApplication.isCompiling}"; } }
