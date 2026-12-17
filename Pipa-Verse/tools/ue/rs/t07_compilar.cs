// T7 13/12: reimporta Jogo.cs e JogoDigoPraca.cs (Digo no online) e pede a compilação (fora do Play).
using UnityEditor; public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/Jogo.cs", ImportAssetOptions.ForceUpdate);
  AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/JogoDigoPraca.cs", ImportAssetOptions.ForceUpdate);
  UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "compilação pedida"; } }
