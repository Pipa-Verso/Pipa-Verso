// 24/11/2026 (P04): importa os arquivos dos patches 2, 3 e 4 e pede a compilação (fora do Play).
using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    foreach (var f in new[] { "Avatar/PesNoChaoNpc.cs", "Mundo/AssentoNpc.cs", "Personagem.cs", "Demo/PersonagemMovel.cs", "Mundo/NavegacaoNpc.cs", "Morador.cs", "EmpinarComoJogador.cs" })
        AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/" + f, ImportAssetOptions.ForceUpdate);
    AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido"; } }
