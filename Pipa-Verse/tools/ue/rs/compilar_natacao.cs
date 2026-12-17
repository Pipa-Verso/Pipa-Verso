using UnityEditor;
public static class Script {
    public static string Run() {
        foreach (var f in new[] { "Scripts/AguaMundo.cs", "Scripts/Jogador.cs", "Scripts/PesNoChao.cs", "Editor/ImportarClipesGenies.cs" })
            AssetDatabase.ImportAsset("Assets/PipaVerse/" + f, ImportAssetOptions.ForceUpdate);
        UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
        return "compilacao pedida";
    }
}
