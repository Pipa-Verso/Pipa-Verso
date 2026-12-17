using UnityEngine; using System.Reflection; using System.Collections; using System.Text; using System.Linq;
// 29/10/2026 (item 6): sobe a pipa do jogador na praça, mede a largura da linha (m e px na tela) e tira print da tela como está (câmera do jogo, sem mexer).
// Saída: tools/agentes_29-10/item06_linha_fina/@ARG@.txt e .png
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  public static string Run() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item06_linha_fina/";
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    float Px(Camera c, Vector3 p, float w) => w * Screen.height / (2f * Vector3.Dot(p - c.transform.position, c.transform.forward) * Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad));
    IEnumerator Rot() {
      var pipa = (PipaVerse.Pipa)G(jogo, "pipa");
      Vector3 praca = (Vector3)G(jogo, "praca");
      j.Teleportar(praca + Vector3.up * 0.3f); yield return Esperar(1.5f);
      pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f);
      pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true); yield return Esperar(2f);
      for (int k = 0; k < 30 && pipa.lineLength < 38f && pipa.state == PipaVerse.EstadoPipa.Voando; k++) {
        PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.5f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.5f);
      }
      yield return Esperar(4f);
      var sb = new StringBuilder(); var c = Camera.main; var lr = pipa.Linha;
      sb.AppendLine($"tela {Screen.width}x{Screen.height} fov {c.fieldOfView:F1} estado {pipa.state} linha {pipa.lineLength:F1} m");
      sb.AppendLine($"JOGADOR widthMultiplier {lr.widthMultiplier:F4} m cor {lr.startColor} material {lr.sharedMaterial?.shader?.name} base {lr.sharedMaterial?.GetColor("_BaseColor")}");
      foreach (var t in new[] { 0f, 1f/32f, 2f/32f, 3f/32f, 0.1f, 0.25f, 0.5f, 0.75f, 1f }) {
        int i = Mathf.RoundToInt(t * (lr.positionCount - 1)); var p = lr.GetPosition(i);
        float w = lr.widthMultiplier * lr.widthCurve.Evaluate(t);
        sb.AppendLine($"  t={t:F2} dist {Vector3.Distance(c.transform.position, p):F1} m  largura {w * 100f:F2} cm  = {Px(c, p, w):F2} px");
      }
      // linhas das pipas dos NPCs (mesma classe, sem cor de dono) para comparar
      var outras = Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(x => x.name == "Linha" && x != lr && x.enabled && x.positionCount == 33)
        .OrderBy(x => Vector3.Distance(c.transform.position, x.GetPosition(16))).Take(5);
      foreach (var o in outras) {
        var p = o.GetPosition(16); float w = o.widthMultiplier * o.widthCurve.Evaluate(0.5f);
        sb.AppendLine($"NPC {o.transform.parent?.name}: largura {w * 100f:F2} cm, meio a {Vector3.Distance(c.transform.position, p):F1} m = {Px(c, p, w):F2} px, cor {o.startColor}");
      }
      System.IO.File.WriteAllText(D + "@ARG@.txt", sb.ToString());
      ScreenCapture.CaptureScreenshot(D + "@ARG@.png");
      yield return Esperar(1f);
      System.IO.File.WriteAllText(D + "@ARG@_pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "medindo @ARG@";
  }
}
