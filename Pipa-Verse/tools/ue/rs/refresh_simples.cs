// [19/10/2026] Refresh do AssetDatabase (recompila scripts alterados fora do Play)
public static class Script { public static string Run() { UnityEditor.AssetDatabase.Refresh(); return "refresh pedido; compilando=" + UnityEditor.EditorApplication.isCompiling; } }
