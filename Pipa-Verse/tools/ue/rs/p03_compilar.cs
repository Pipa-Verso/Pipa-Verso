// 23/11/2026 (P03): importa os 2 arquivos do conserto e pede a compilação (fora do Play).
using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/GTA4/Mundo/ColisorDoSetorNoObjeto.cs", ImportAssetOptions.ForceUpdate);
    AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/GTA4/Mundo/InstaladorObjetosRua.cs", ImportAssetOptions.ForceUpdate);
    AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "pedido";
} }
