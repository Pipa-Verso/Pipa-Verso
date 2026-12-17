using UnityEngine; using UnityEngine.UI; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Text;
// 19/10/2026: confere o detalhe das lojas (prévia arredondada, espaçamento, botão sem cobrir texto, botão bloqueado, saldo com
// símbolos): cada loja/aba nos modos normal e cena; em cada uma fotografa até 3 itens (o 1º, um do meio e o último).
// Estado só em memória. Saída: tools/ue/fotos_detalhe_lojas (+ relatorio.txt com as caixas de texto e do botão, pronto.txt).
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  static Rect Tela(RectTransform rt) { var c = new Vector3[4]; rt.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_detalhe_lojas/"; System.IO.Directory.CreateDirectory(D);
    foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    var rel = new StringBuilder();
    IEnumerator Foto(string nome) { yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      yield return Esperar(2f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
      var casos = new (string loja, string aba, bool cena)[] {
        ("pipas", "loja", false), ("pipas", "manobras", false), ("pipas", "loja", true), ("pipas", "manobras", true),
        ("bicicletaria", "pecas", false), ("bicicletaria", "visual", false), ("skate", "pecas", false), ("skate", "visual", false), (null, null, false) };
      int nc = 0;
      foreach (var c in casos) {
        nc++;
        if (inv.Aberto) { inv.Fechar(); yield return Esperar(0.3f); }
        inv.modoCena = c.cena; inv.Abrir(c.loja); yield return Esperar(0.4f);
        if (c.aba != null) { S(inv, "aba", c.aba); M(inv, "Redesenhar"); }
        float t0 = Time.realtimeSinceStartup; var vit = (PipaVerse.Demo.VitrinePrevia)G(inv, "vitrine");
        yield return null; while ((bool)G(vit, "gerando") && Time.realtimeSinceStartup - t0 < 30f) yield return null;
        rel.AppendLine($"-- {c.loja ?? "bag"}/{c.aba}: ícones prontos em {Time.realtimeSinceStartup - t0:0.0} s");
        yield return Esperar(0.3f);
        var itens = (IList)M(inv, "Itens");
        var escolha = new List<int> { 0, 3, 6, 9, 12, itens.Count / 2, itens.Count - 1 };
        var feitos = new HashSet<int>();
        foreach (int k in escolha) {
          if (k < 0 || k >= itens.Count || !feitos.Add(k)) continue;
          var it = (PipaVerse.Demo.Catalogo.Item)itens[k];
          M(inv, "Selecionar", it); yield return Esperar(0.9f);
          string nome = $"{nc}_{c.loja ?? "bag"}_{c.aba ?? "-"}_{(c.cena ? "cena" : "normal")}_{k:00}";
          // mede: o botão (face) não pode cobrir nome/desc/estado
          var est = (Text)G(inv, "estadoSel"); var desc = (Text)G(inv, "descSel"); var acao = (Button)G(inv, "acao");
          var re = Tela(est.rectTransform); var rd = Tela(desc.rectTransform); var rb = Tela((RectTransform)acao.transform);
          bool cobre = acao.gameObject.activeInHierarchy && (rb.yMax > re.yMin + 0.5f || rb.yMax > rd.yMin + 0.5f);
          rel.AppendLine($"{nome} [{it.nome}]: estado {re.yMin:0}-{re.yMax:0}, desc {rd.yMin:0}-{rd.yMax:0}, botão {rb.yMin:0}-{rb.yMax:0} {(cobre ? "COBRE O TEXTO" : "ok")}");
          yield return Foto(nome);
        }
      }
      inv.Fechar(); inv.modoCena = false;
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString()); System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    jogo.StartCoroutine(Rot()); return "fotos do detalhe das lojas iniciadas";
  }
}
