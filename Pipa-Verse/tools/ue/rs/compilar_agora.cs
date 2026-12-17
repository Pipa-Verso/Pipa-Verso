using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/Animais/GatosMundo.cs", ImportAssetOptions.ForceUpdate); AssetDatabase.Refresh();
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
