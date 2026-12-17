using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    foreach (var p in new[] { "Assets/PipaVerse/Scripts/Demo/CapaBarbeiroGravada.cs", "Assets/PipaVerse/Scripts/JogoCenasLoja.cs",
                              "Assets/PipaVerse/Resources/pose_cadeira_sentado.json", "Assets/PipaVerse/Resources/capa_barbearia.bytes" })
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
    AssetDatabase.Refresh();
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
