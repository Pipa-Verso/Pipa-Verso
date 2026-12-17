// 11/11/2026 (agente item 5, linha fina): fotos e medidas da espessura das linhas das pipas no Play, com a CÂMERA DO JOGO
// (CameraRig.retrato = câmera em alvo + frente·dist mirando o alvo; nada de câmera nova). Modo em @ARG@:
// "estado" | "ir x y z" | "voar" (sobe a pipa do jogador, piloto da IA) | "dar" (solta linha 1,5 s) | "npc K [graus] [dist]" (câmera perto da mão
// da K-ésima criança mais perto) | "jog [graus] [dist]" (perto da mão do jogador) | "ceu [pitch]" (câmera normal olhando o céu) |
// "medir NOME" (txt com larguras em m/px + print em production/qa/evidence/linha-fina-2026-11-11/NOME.png) | "fim".
using UnityEngine; using System.Linq; using System.Text; using System.Reflection; using System.Globalization;
public static class Script {
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/linha-fina-2026-11-11/";
  static object G(object o, string n) => o.GetType().GetField(n, BF).GetValue(o);
  static float P(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  static float Px(Camera c, Vector3 p, float w) => w * Screen.height / (2f * Mathf.Max(0.01f, Vector3.Dot(p - c.transform.position, c.transform.forward)) * Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad));
  static float W(LineRenderer l, float t) => l.widthMultiplier * l.widthCurve.Evaluate(t);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@"; var a = arg.Split(' ');
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    var jog = (PipaVerse.Jogador)G(jogo, "jogador"); var pipa = (PipaVerse.Pipa)G(jogo, "pipa"); var rig = (PipaVerse.CameraRig)G(jogo, "rig");
    var cam = rig.camera;
    var linhas = Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(x => x.name == "Linha" && x.enabled && x.gameObject.activeInHierarchy && x.positionCount == 33 && x != pipa.Linha && x.GetPosition(0).sqrMagnitude > 1f)
      .OrderBy(x => (x.GetPosition(0) - jog.Posicao).sqrMagnitude).ToList();
    if (a[0] == "estado")
      return $"jogador {jog.Posicao} pipa {pipa.state} linha {pipa.lineLength:F0} | {linhas.Count} linhas de NPC no ar; mais perto: " +
        string.Join("; ", linhas.Take(6).Select(l => $"mão {l.GetPosition(0):F1} a {Vector3.Distance(l.GetPosition(0), jog.Posicao):F1} m"));
    if (a[0] == "ir") { rig.retrato = null; var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BF); var r = mi.Invoke(jogo, new object[] { new Vector3(P(a[1]), a[2] == "nan" ? float.NaN : P(a[2]), P(a[3])) }); return "ir " + r + " " + jog.Posicao; }
    if (a[0] == "voar") {
      if (!pipa.Active) { pipa.canBeCut = false; pipa.Lancar(jog.PosicaoMao()); typeof(PipaVerse.Jogo).GetField("empinando", BF).SetValue(jogo, true); }
      PipaVerse.Jogo.SoltarTeste = null; PipaVerse.Jogo.AlvoPilotoTeste = null; PipaVerse.Jogo.PilotoTeste = true; return "voar " + pipa.state;
    }
    if (a[0] == "dar") { PipaVerse.Jogo.SoltarTeste = !(a.Length > 1 && a[1] == "0") ? true : (bool?)null; return "soltar " + PipaVerse.Jogo.SoltarTeste + " linha " + pipa.lineLength.ToString("F1"); }
    if (a[0] == "npc" || a[0] == "jog") {
      Vector3 mao; Vector3 rumo;
      if (a[0] == "npc") { int k = int.Parse(a[1]); if (k >= linhas.Count) return "só " + linhas.Count + " linhas"; var l = linhas[k]; mao = l.GetPosition(0); rumo = l.GetPosition(8) - mao; }
      else { if (!pipa.Active) return "pipa do jogador não está no ar"; mao = pipa.Linha.GetPosition(0); rumo = pipa.Linha.GetPosition(8) - mao; }
      rumo.y = 0; rumo = rumo.sqrMagnitude > 1e-4f ? rumo.normalized : Vector3.forward;
      float graus = a.Length > (a[0] == "npc" ? 2 : 1) ? P(a[a[0] == "npc" ? 2 : 1]) : 150f;
      float dist = a.Length > (a[0] == "npc" ? 3 : 2) ? P(a[a[0] == "npc" ? 3 : 2]) : 1.3f;
      var f = Quaternion.Euler(0, graus, 0) * rumo;   // 180 = câmera atrás da mão, olhando para onde a linha vai
      var hud = G(jogo, "hud"); hud.GetType().GetField("EsconderInicio", BF).SetValue(hud, true); typeof(PipaVerse.Jogo).GetField("everLocked", BF).SetValue(jogo, true);
      rig.retrato = (mao, f, dist); return $"{a[0]} câmera a {dist} m da mão {mao:F2}, {graus}° do rumo da linha";
    }
    if (a[0] == "ceu") { rig.retrato = null; rig.pitch = a.Length > 1 ? P(a[1]) : 0.5f; return "ceu pitch " + rig.pitch; }
    if (a[0] == "fim") { rig.retrato = null; PipaVerse.Jogo.SoltarTeste = null; PipaVerse.Jogo.PilotoTeste = false; pipa.canBeCut = true; if (pipa.Active) pipa.Guardar(); typeof(PipaVerse.Jogo).GetField("empinando", BF).SetValue(jogo, false); return "fim"; }
    if (a[0] == "medir") {
      System.IO.Directory.CreateDirectory(D);
      var sb = new StringBuilder();
      sb.AppendLine($"{System.DateTime.Now:dd/MM/yyyy HH:mm:ss} tela {Screen.width}x{Screen.height} fov {cam.fieldOfView:F1} câmera {cam.transform.position:F2}");
      void Uma(string nome, LineRenderer l) {
        if (l == null || !l.enabled) return;
        sb.AppendLine($"{nome}: widthMultiplier {l.widthMultiplier * 1000f:F2} mm, {l.positionCount} pontos");
        int n = l.positionCount;
        foreach (var t in n == 33 ? new[] { 0f, 1f / 32f, 2f / 32f, 4f / 32f, 0.25f, 0.5f, 0.75f, 1f } : new[] { 0f, 0.5f, 1f }) {
          int i = Mathf.RoundToInt(t * (n - 1)); var p = l.GetPosition(i); float w = W(l, t); float z = Vector3.Dot(p - cam.transform.position, cam.transform.forward);
          sb.AppendLine($"   t={t:F2} prof {z,7:F2} m  largura {w * 1000f,7:F2} mm = {(z > 0 ? Px(cam, p, w).ToString("F2") : "atrás"),6} px");
        }
      }
      Uma("JOGADOR linha", pipa.Active ? pipa.Linha : null);
      foreach (var tr in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("linha_carretel") && x.enabled)
                 .OrderBy(x => (x.GetPosition(0) - cam.transform.position).sqrMagnitude).Take(3)) Uma("TRECHO " + tr.name + " em " + tr.GetPosition(0).ToString("F1"), tr);
      foreach (var l in linhas.OrderBy(x => (x.GetPosition(0) - cam.transform.position).sqrMagnitude).Take(4)) Uma("NPC linha (mão " + l.GetPosition(0).ToString("F1") + ")", l);
      // a mais grossa na tela, de todas as linhas no ar (pontos a ≥ 0,3 m na frente da câmera)
      float maxPx = 0, minPx = 999; string qual = ""; foreach (var l in linhas.Append(pipa.Linha).Where(x => x.enabled))
        for (int i = 0; i < 33; i++) { var p = l.GetPosition(i); float z = Vector3.Dot(p - cam.transform.position, cam.transform.forward); if (z < 0.3f) continue; var vp = cam.WorldToViewportPoint(p); if (vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) continue;
          float px = Px(cam, p, W(l, i / 32f)); if (px > maxPx) qual = $"{l.transform.parent?.name} ponto {i} prof {z:F2} largura {W(l, i / 32f) * 1000f:F2} mm curva {l.widthCurve.Evaluate(i / 32f):F3} mult {l.widthMultiplier * 1000f:F2} mm mão {l.GetPosition(0):F1}"; maxPx = Mathf.Max(maxPx, px); minPx = Mathf.Min(minPx, px); }
      sb.AppendLine($"TODOS os pontos NA TELA das linhas no ar ({linhas.Count + (pipa.Active ? 1 : 0)}): de {minPx:F2} px a {maxPx:F2} px na tela; a mais grossa: {qual}");
      System.IO.File.WriteAllText(D + a[1] + ".txt", sb.ToString());
      ScreenCapture.CaptureScreenshot(D + a[1] + ".png");
      return sb.ToString();
    }
    return "modo? " + arg;
  }
}
