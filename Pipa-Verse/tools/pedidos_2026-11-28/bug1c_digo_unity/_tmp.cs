// BUG1C: Refresh do AssetDatabase (o editor sem foco não percebe .cs trocado) — só fora do Play
public static class Script { public static string Run() { if (UnityEditor.EditorApplication.isPlaying) return "em Play"; UnityEditor.AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "refresh pedido"; } }
