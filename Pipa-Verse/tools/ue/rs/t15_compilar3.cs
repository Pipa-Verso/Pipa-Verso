using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/JogoTrabalhoPipa.cs", ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/pose_t15_cortar_papel.json", ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/t15_cortar_papel_objetos.json", ImportAssetOptions.ForceUpdate); AssetDatabase.Refresh();
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
