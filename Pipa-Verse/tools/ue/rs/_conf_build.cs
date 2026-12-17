// 20/10/2026: roda a conferência do build (OtimizacaoAntesDoBuild.Conferir) e devolve o texto
public static class Script { public static string Run() { var p = PipaVerse.EditorTools.OtimizacaoAntesDoBuild.Conferir(out long mb); return $"compilando={UnityEditor.EditorApplication.isCompiling} texturas {mb} MB | " + string.Join(" || ", p); } }
