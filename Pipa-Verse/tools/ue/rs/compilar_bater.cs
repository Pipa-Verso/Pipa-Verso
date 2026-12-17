using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    foreach (var p in new[] { "Assets/PipaVerse/Scripts/Golpes.cs", "Assets/PipaVerse/Scripts/Jogo.cs", "Assets/PipaVerse/Scripts/UI/HudUI.cs" })
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
