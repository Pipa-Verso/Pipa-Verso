public static class Script { public static string Run() { UnityEditor.AssetDatabase.Refresh(); return "refresh pedido; compilando=" + UnityEditor.EditorApplication.isCompiling; } }
