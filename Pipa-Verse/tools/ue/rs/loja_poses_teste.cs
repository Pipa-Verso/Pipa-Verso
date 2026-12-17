// 20/10/2026: confere as poses de segurar da Reelo Pipas (baú, carretel, amarração/cabresto, rabiola, pipa): entra na loja, abre o
// painel em modo cena, seleciona um item de cada tipo e tira print. Saída: tools/loja/poses/unity/fotos. Estado só em memória.
using UnityEngine; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/loja/poses/unity/fotos/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    System.IO.Directory.CreateDirectory(D); foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    var rel = new StringBuilder();
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Foto(string nome) { yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Rot() {
      if (!jogo.DentroDeLoja) { M(jogo, "EntrarInterior", "pipas"); yield return Esperar(4f); }
      rel.AppendLine("dentro=" + jogo.DentroDeLoja + " interior=" + G(jogo, "interiorAtual"));
      M(jogo, "AbrirLoja", "pipas"); yield return Esperar(2.5f);
      rel.AppendLine("cenaLoja=" + G(jogo, "cenaLoja"));
      var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
      var itens = (IList)M(inv, "Itens");
      var quer = new (string nome, System.Func<PipaVerse.Demo.Catalogo.Item, bool> f)[] {
        ("1_bau", i => i.oferta == "bau"), ("2_carretel", i => i.tipo == "linha" && i.eqTipo == "carretel"),
        ("3_amarracao", i => i.tipo == "componente" && i.eqTipo == "cabresto"), ("4_rabiola", i => i.tipo == "rabiola"),
        ("5_pipa", i => i.tipo == "skin" || i.tipo == "pipa") };
      foreach (var q in quer) {
        PipaVerse.Demo.Catalogo.Item it = null; foreach (PipaVerse.Demo.Catalogo.Item x in itens) if (q.f(x)) { it = x; break; }
        if (it == null) { rel.AppendLine(q.nome + ": sem item"); continue; }
        M(inv, "Selecionar", it); yield return Esperar(1.6f);
        var obj = (GameObject)G(jogo, "objetoNaMao");
        rel.AppendLine($"{q.nome} [{it.nome}]: segurar={G(jogo, "segurarAtual") ?? "pipa"} objeto={(obj ? obj.name + " esc " + obj.transform.localScale.x.ToString("0.00") : "nenhum")}");
        yield return Foto(q.nome);
      }
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString()); System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    jogo.StartCoroutine(Rot());
    return "teste iniciado";
  }
}
