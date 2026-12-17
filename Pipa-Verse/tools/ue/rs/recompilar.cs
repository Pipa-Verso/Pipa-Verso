// Recompila os scripts (fora do Play — recusa em Play: gravar/recompilar .cs em Play derrubou o Unity, LEI do Eduardo).
using UnityEditor; public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "RECUSADO: em Play";
  AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "ok"; } }
