// 03/12/2026 (ep. 6): fora do Play, importa os .cs dos laços apagados e pede a compilação.
using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
