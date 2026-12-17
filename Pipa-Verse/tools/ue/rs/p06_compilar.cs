using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    foreach (var a in new[] { "Assets/PipaVerse/Scripts/Trafego/TrafegoCidade.cs", "Assets/PipaVerse/Scripts/Trafego/OrcamentoVistaCarros.cs", "Assets/PipaVerse/Scripts/GTA4/Transito/RegrasTransito.cs", "Assets/PipaVerse/Scripts/Mundo/EstacionadosPerto.cs" })
        AssetDatabase.ImportAsset(a, ImportAssetOptions.ForceUpdate);
    AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
