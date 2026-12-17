// 24/11 (P05): só lê — o que o GeradorCidade vê da marca e da fonte (para entender o EmDia).
public static class Script {
  public static string Run() {
    var g = PipaVerse.EditorTools.Cidade.GeradorCidade.Lida();
    var fi = new System.IO.FileInfo(PipaVerse.EditorTools.Cidade.GeradorCidade.FonteAbs);
    bool d = PipaVerse.EditorTools.Cidade.GeradorCidade.EmDia(out var p);
    return $"marca {(g == null ? "NULA" : g.fonteBytes + " / " + g.fonteData)} | fonte {fi.Length} / {fi.LastWriteTimeUtc.Ticks} | {d} {p}";
  }
}
