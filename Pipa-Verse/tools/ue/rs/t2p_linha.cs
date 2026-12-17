// 18/11/2026 (pedido T2): print da tela do jogo + pontos das linhas (jogador e crianças) a 10, 30 e 60 m da câmera, com a posição na
// tela e a direção perpendicular à linha — o tools/pedidos_2026-11-18/t2_pipa_jogabilidade/medir_px.py mede a largura REAL em pixels
// no print. ARG = "NOME" → medidas/NOME.png + medidas/NOME.json.
using UnityEngine; using System.Linq; using System.Text; using System.Reflection; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t2_pipa_jogabilidade/medidas/";
  static string F(float v) => v.ToString("F3", CultureInfo.InvariantCulture);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string nome = "@ARG@";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    var pipa = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", BF).GetValue(jogo);
    var cam = Camera.main; var c = cam.transform.position; var fw = cam.transform.forward;
    var linhas = Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(x => x.name == "Linha" && x.enabled && x.isVisible && x.positionCount == 33).ToList();
    var itens = new List<string>(); var sb = new StringBuilder();
    float esc = PipaVerse.Mundo.PerfilGrafico.EscalaAtual;
    sb.AppendLine($"tela {Screen.width}x{Screen.height} render interno {esc:F2} fov {cam.fieldOfView:F1} | {linhas.Count} linhas visíveis");
    foreach (var l in linhas) {
      bool dele = l == pipa.Linha;
      var mat = l.sharedMaterial; var cor = mat != null && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
      foreach (float alvo in new[] { 10f, 30f, 60f }) {
        // ponto da linha com profundidade mais perto do alvo (entre dois pontos, interpolado)
        for (int i = 0; i < 32; i++) {
          var a = l.GetPosition(i); var b = l.GetPosition(i + 1);
          float za = Vector3.Dot(a - c, fw), zb = Vector3.Dot(b - c, fw);
          if ((za - alvo) * (zb - alvo) > 0f || Mathf.Abs(zb - za) < 1e-4f) continue;
          float u = (alvo - za) / (zb - za); var p = Vector3.Lerp(a, b, u);
          var sp = cam.WorldToScreenPoint(p); var sq = cam.WorldToScreenPoint(Vector3.Lerp(a, b, Mathf.Clamp01(u + 0.05f)) + (b - a) * 0.05f);
          if (sp.z <= 0 || sp.x < 12 || sp.y < 12 || sp.x > Screen.width - 12 || sp.y > Screen.height - 12) break;
          var dir = new Vector2(sq.x - sp.x, sq.y - sp.y); if (dir.sqrMagnitude < 1e-6f) break; dir.Normalize();
          float t = (i + u) / 32f; float w = l.widthMultiplier * l.widthCurve.Evaluate(t);
          float px = w * Screen.height / (2f * alvo * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
          itens.Add($"{{\"jogador\":{(dele ? "true" : "false")},\"z\":{F(alvo)},\"x\":{F(sp.x)},\"y\":{F(Screen.height - sp.y)},\"dx\":{F(dir.x)},\"dy\":{F(-dir.y)},\"px_teorico\":{F(px)},\"alfa\":{F(cor.a)}}}");
          sb.AppendLine($"{(dele ? "JOGADOR" : "criança")} z={alvo} m: tela ({sp.x:F0},{Screen.height - sp.y:F0}) largura teórica {px:F2} px (no render interno {px * esc:F2}) alfa {cor.a:F2}");
          break;
        }
      }
    }
    System.IO.Directory.CreateDirectory(D);
    System.IO.File.WriteAllText(D + nome + ".json", "[" + string.Join(",", itens) + "]");
    System.IO.File.WriteAllText(D + nome + ".txt", sb.ToString());
    ScreenCapture.CaptureScreenshot(D + nome + ".png");
    return sb.ToString();
  }
}
