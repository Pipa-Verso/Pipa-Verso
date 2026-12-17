// 02/12/2026 (lote 02/12, item 07): reimporta os scripts da pipa caída e pede a compilação (nunca em Play).
using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    foreach (var f in new[] { "Historia/Equipamento.cs", "Pipa.cs", "JogoEquipamento.cs", "Jogo.cs", "Perseguicao/JogoPerseguicao.cs", "Perseguicao/PerseguicaoPipas.cs", "Demo/Missao.cs" })
        AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/" + f, ImportAssetOptions.ForceUpdate);
    AssetDatabase.Refresh();
    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
    return "pedido";
} }
