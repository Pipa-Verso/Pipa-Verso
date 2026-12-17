public static class Script { public static string Run() { UnityEditor.AssetDatabase.Refresh(); return "refresh compilando=" + UnityEditor.EditorApplication.isCompiling; } }
