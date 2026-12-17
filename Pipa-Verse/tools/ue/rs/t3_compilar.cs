// 18/11/2026 tarefa 3: reimporta os 2 scripts da dica da loja e pede compilação (fora do Play).
using UnityEditor; public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/UI/InstrucaoLoja.cs", ImportAssetOptions.ForceUpdate);
  AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/UI/ConfigInstrucaoLoja.cs", ImportAssetOptions.ForceUpdate);
  AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
