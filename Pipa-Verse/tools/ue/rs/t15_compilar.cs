using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/JogoTrabalhoPipa.cs", ImportAssetOptions.ForceUpdate); AssetDatabase.Refresh();
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
