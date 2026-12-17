using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.Refresh();
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
