using UnityEngine; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Text;
// 18/10/2026: prints da PRÉVIA DA MANOBRA nas três lojas (o avatar do jogador fazendo a manobra selecionada): abre a aba Manobras
// de cada loja, seleciona cada manobra e fotografa a tela no meio da animação. Estado só em memória. Saída: tools/ue/fotos_previa_manobras.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_previa_manobras/"; System.IO.Directory.CreateDirectory(D);
    foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    var rel = new StringBuilder();
    IEnumerator Foto(string nome) { yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      yield return Esperar(2f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
      foreach (var (loja, pre) in new[] { ("pipas", "1_pipa"), ("bicicletaria", "2_bike"), ("skate", "3_skate") }) {
        inv.Abrir(loja); yield return Esperar(0.4f);
        S(inv, "aba", "manobras"); M(inv, "Redesenhar"); yield return Esperar(0.6f);
        var itens = (IList)M(inv, "Itens");
        int n = 0, sem = 0;
        foreach (var o in itens) {
          var it = (PipaVerse.Demo.Catalogo.Item)o; if (!PipaVerse.Demo.PreviaManobra.EhManobra(it)) continue;
          n++; M(inv, "Selecionar", it); yield return Esperar(0.9f);
          var vit = (PipaVerse.Demo.VitrinePrevia)G(inv, "vitrine"); var atual = (GameObject)G(vit, "atual");
          if (atual == null) { sem++; rel.AppendLine($"{loja} {it.uid}: SEM PRÉVIA"); }
          yield return Foto($"{pre}_{n:00}_{it.uid}");
        }
        rel.AppendLine($"{loja}: {n} manobras, {sem} sem prévia");
        inv.Fechar(); yield return Esperar(0.5f);
      }
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString()); System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "prints das prévias iniciados";
  }
}
