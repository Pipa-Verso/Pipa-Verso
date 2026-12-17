// T3 (13/12): reimporta os 4 .cs da correção (bilhete na partida + CQ) e pede compilação (fora do Play).
using UnityEditor; public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  foreach (var p in new[] { "Assets/PipaVerse/Scripts/Demo/EstadoDemo.cs", "Assets/PipaVerse/Scripts/Lobby/LobbyOnline.cs",
                            "Assets/PipaVerse/Scripts/Lobby/EspelhoLobby.cs", "Assets/PipaVerse/Scripts/Online/Unity/EntradaOnline.cs" })
    AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
  UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido"; } }
