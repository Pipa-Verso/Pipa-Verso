using UnityEditor;
public static class Script { public static string Run() { if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return "saindo do Play; rode de novo"; } EditorApplication.delayCall += () => EditorApplication.Exit(0); return "fechando sem salvar cena"; } }
