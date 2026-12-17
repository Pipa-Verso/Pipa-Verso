using UnityEngine; using UnityEngine.UI; using System.Reflection; using System.Collections; using System.Text;
// 18/10/2026: prints das manobras nas três lojas para o Eduardo (Reelo Pipas aba Manobras, Reelo Bikes aba Manobras, Reelo Skate
// aba Manobras), rolando a lista do topo ao fim. Só abre a tela da loja (estado em memória, nada comprado). Entrada na cidade:
// rodas_entrar.cs. Grava em tools/ue/fotos_lojas_manobras.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_lojas_manobras/"; System.IO.Directory.CreateDirectory(D);
    foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    var rel = new StringBuilder();
    IEnumerator Foto(string nome) {
      yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
      System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    }
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      yield return Esperar(2f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
      var lojas = new[] { ("pipas", "1_reelo_pipas"), ("bicicletaria", "2_reelo_bikes"), ("skate", "3_reelo_skate") };
      foreach (var (loja, nome) in lojas) {
        inv.Abrir(loja); yield return Esperar(0.4f);
        S(inv, "aba", "manobras"); M(inv, "Redesenhar"); yield return Esperar(0.8f);
        var rolar = (ScrollRect)G(inv, "rolar");
        Canvas.ForceUpdateCanvases();
        float hc = rolar.content.rect.height, hv = rolar.viewport != null ? rolar.viewport.rect.height : ((RectTransform)rolar.transform).rect.height;
        int paginas = Mathf.Max(1, Mathf.CeilToInt(hc / Mathf.Max(1f, hv * 0.9f)));
        rel.AppendLine($"{loja}: lista {hc:0} px, janela {hv:0} px, {paginas} página(s)");
        for (int p = 0; p < paginas; p++) {
          rolar.verticalNormalizedPosition = paginas == 1 ? 1f : 1f - (float)p / (paginas - 1);
          yield return Esperar(0.3f); yield return Foto($"{nome}_{p + 1}");
        }
        inv.Fechar(); yield return Esperar(0.5f);
      }
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
      System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "prints das lojas iniciados";
  }
}
