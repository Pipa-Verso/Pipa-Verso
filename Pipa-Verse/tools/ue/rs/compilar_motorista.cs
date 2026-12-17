using UnityEditor; using UnityEditor.Compilation;
public static class Script { public static string Run() { AssetDatabase.Refresh(); CompilationPipeline.RequestScriptCompilation(); return "pedido"; } }
