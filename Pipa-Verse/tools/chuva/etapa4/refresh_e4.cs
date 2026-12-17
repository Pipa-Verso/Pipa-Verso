using UnityEditor;
public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "play=True (não atualizei)"; AssetDatabase.Refresh(); return "refresh pedido; compilando=" + EditorApplication.isCompiling; } }
