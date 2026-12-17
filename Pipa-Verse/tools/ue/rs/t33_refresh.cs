using UnityEditor;
public static class Script { public static string Run() { AssetDatabase.Refresh(); return "refresh compilando=" + EditorApplication.isCompiling; } }
