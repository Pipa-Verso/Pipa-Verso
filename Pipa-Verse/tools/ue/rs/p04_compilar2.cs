using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    foreach (var f in new[] { "Mundo/AssentoNpc.cs", "Mundo/PovoarArena/CaoDoDono.cs" }) AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/" + f, ImportAssetOptions.ForceUpdate);
    AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido"; } }
