// 20/10/2026: roda a conferência que o build exige (OtimizacaoAntesDoBuild) na cena aberta
public static class Script { public static string Run() { var p = PipaVerse.EditorTools.OtimizacaoAntesDoBuild.Conferir(out long mb); return p.Count == 0 ? $"OK: texturas {mb} MB" : $"FALHA ({mb} MB): " + string.Join(" | ", p); } }
