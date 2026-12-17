// 23/11/2026 (P04): importa os arquivos do conserto (LodPersonagens, Personagem, assentos, etapa 5 dos bancos) e pede a compilação (fora do Play).
using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    foreach (var f in new[] { "Mundo/LodPersonagens.cs", "Personagem.cs", "Avatar/PesNoChaoNpc.cs", "Mundo/AgendaNpc.cs", "GTA4/Populacao/OcupanteCenario.cs", "Morador.cs", "Mundo/AssentoNpc.cs", "Mundo/LugaresCidade.cs" })
        AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/" + f, ImportAssetOptions.ForceUpdate);
    AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/bancos_cidade.json", ImportAssetOptions.ForceUpdate);
    AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
