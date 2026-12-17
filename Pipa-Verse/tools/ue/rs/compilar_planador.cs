using UnityEditor;
public static class Script { public static string Run() {
    AssetDatabase.Refresh();
    foreach (var a in new[] { "Scripts/Planador.cs", "Scripts/Jogador.cs", "Scripts/Jogo.cs", "Scripts/Pipa.cs", "Resources/pose_planar.json", "Resources/pose_pegar_pipa.json", "Resources/pose_guardar_pipa.json", "Resources/pipa_planador.json", "Resources/pose_empinar_lados.json" })
        AssetDatabase.ImportAsset("Assets/PipaVerse/" + a, ImportAssetOptions.ForceUpdate);
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
    return "pedido";
} }
