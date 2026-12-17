// 17/10/2026 (lojas_rodas): Refresh fora do Play para compilar os .cs gravados
using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
