using UnityEditor;
public static class Script { public static string Run() { AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "refresh pedido"; } }
