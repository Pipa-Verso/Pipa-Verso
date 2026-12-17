// P05 (24/11): gera os derivados da cidade a partir da fonte gravada (cidade inteira, sem anel longe) — o mesmo do menu
// "Pipa Verse/Cidade/Gerar derivados (cidade inteira, sem anel longe)", sem a caixa de confirmação. Síncrono (~19 min).
public static class Script {
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
    var r = PipaVerse.EditorTools.Cidade.GeradorCidade.Gerar(null, false);
    PipaVerse.EditorTools.Cidade.GeradorCidade.EmDia(out var p);
    return r.Length > 1500 ? r.Substring(r.Length - 1500) + " | " + p : r + " | " + p;
  }
}
