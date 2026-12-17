using UnityEditor;
public static class Script {
    public static string Run() {
        foreach (var f in new[] { "Resources/pose_afundar.json", "Resources/pose_mergulho_cabeca.json", "Resources/pose_nadar_submerso.json", "Resources/pose_subir.json", "Resources/pose_mergulho_na_agua.json", "Resources/pose_parado_submerso.json", "Scripts/Mergulho.cs", "Scripts/Afundar.cs", "Scripts/Jogador.cs", "Scripts/Jogo.cs" })
            AssetDatabase.ImportAsset("Assets/PipaVerse/" + f, ImportAssetOptions.ForceUpdate);
        UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
        return "compilacao pedida";
    }
}
