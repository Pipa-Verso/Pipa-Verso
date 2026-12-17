// 04/12/2026 (variante TELA): onde (índice) fica o maior giro na tela e o giro na tela sem os 4 primeiros pontos (perto da mão/câmera).
// 04/12/2026 (ep. 6, cotovelo perto da pipa): SÓ NO PLAY, só leitura (não grava em Assets, não muda nada no jogo). 8 s, a cada
// quadro, da linha DESENHADA (LineRenderer lineObj) e da física (linePts): tensão, taut, s, folgaVista, folga real, flecha h (maior
// distância à corda mão→pipa) e em que ponto ela está; giro máximo em 3D a cada 10% do comprimento; na TELA: giro máximo a cada 10%
// do comprimento na tela, giro máximo em 40 px, giro total e saída da pipa (graus da vertical). Grava linha_conta.txt (resumo + todos).
// 04/12/2026 (2ª versão): também o ângulo entre trechos vizinhos da desenhada (ang = máx em todos, angPipa = máx nos k ≥ 22, como o
// ep6_recu) em TODOS os quadros Voando, inclusive com a linha frouxa (taut < 1), e quantos passam de 3°.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "lendo 8 s → tools/episodios/ep06_cena4/linha_tela.txt"; }
  // maior mudança de direção dentro de qualquer janela de comprimento 'jan' ao longo da poligonal (vale em 3D e na tela)
  static float GiroJanela(List<Vector3> p, float jan) {
    int n = p.Count; if (n < 3) return 0; var arc = new float[n]; for (int i = 1; i < n; i++) arc[i] = arc[i - 1] + (p[i] - p[i - 1]).magnitude;
    float m = 0; for (int i = 0; i < n - 1; i++) { var di = p[i + 1] - p[i]; if (di.sqrMagnitude < 1e-12f) continue;
      for (int j = i + 1; j < n - 1 && arc[j] - arc[i + 1] <= jan; j++) { var dj = p[j + 1] - p[j]; if (dj.sqrMagnitude < 1e-12f) continue; m = Mathf.Max(m, Vector3.Angle(di, dj)); } }
    return m; }
  static IEnumerator L() { var pj = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador; var T = pj.GetType(); var bf = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    var fL = T.GetField("linePts", bf); var fO = T.GetField("lineObj", bf); var fF = T.GetField("folgaVista", bf);
    string extra = ""; var cam = Camera.main; var cr = new Vector3[33]; var linhas = new List<string>(); float t = 0;
    float pior3 = 0, piorT = 0, pior40 = 0, piorAng = 0, piorAngP = 0; int n = 0, falha3 = 0, falhaT = 0, falhaAng = 0, frouxos = 0;
    while (t < 8f) { yield return new WaitForEndOfFrame(); t += Time.deltaTime; if (pj.state != PipaVerse.EstadoPipa.Voando) continue;
      var lp = (Vector3[])fL.GetValue(pj); var lr = (LineRenderer)fO.GetValue(pj); if (lr == null || lr.positionCount < 33) continue; lr.GetPositions(cr);
      var a = cr[0]; var b = cr[32]; var c = b - a; float s = c.magnitude; if (s < 1f) continue; c /= s;
      float h = 0; int ih = 0; for (int i = 1; i < 32; i++) { var r = cr[i] - a; float dd = (r - c * Vector3.Dot(r, c)).magnitude; if (dd > h) { h = dd; ih = i; } }
      float Lr = 0; for (int i = 1; i <= 32; i++) Lr += (lp[i] - lp[i - 1]).magnitude;
      float ang = 0, angP = 0; for (int k = 1; k < 32; k++) { float aa = Vector3.Angle(cr[k] - cr[k - 1], cr[k + 1] - cr[k]); ang = Mathf.Max(ang, aa); if (k >= 22) angP = Mathf.Max(angP, aa); }
      if (ang > 3f) falhaAng++; if (pj.taut < 0.99f) frouxos++; piorAng = Mathf.Max(piorAng, ang); piorAngP = Mathf.Max(piorAngP, angP);
      var p3 = cr.ToList(); float g3 = GiroJanela(p3, 0.1f * Lr);
      // tela: só pontos na frente da câmera e dentro da tela (com 2 px de margem)
      var tela = new List<Vector3>(); foreach (var q in cr) { var sp = cam.WorldToScreenPoint(q); if (sp.z > 0.05f && sp.x > -2 && sp.x < Screen.width + 2 && sp.y > -2 && sp.y < Screen.height + 2) tela.Add(new Vector3(sp.x, sp.y, 0)); }
      float arcT = 0; for (int i = 1; i < tela.Count; i++) arcT += (tela[i] - tela[i - 1]).magnitude;
      int iMax = 0; float aMax = 0; for (int k = 1; k < tela.Count - 1; k++) { float aa = Vector3.Angle(tela[k] - tela[k - 1], tela[k + 1] - tela[k]); if (aa > aMax) { aMax = aa; iMax = k; } }
      var tela4 = tela.Count > 8 ? tela.GetRange(4, tela.Count - 4) : tela; float arc4 = 0; for (int i = 1; i < tela4.Count; i++) arc4 += (tela4[i] - tela4[i - 1]).magnitude;
      float gT4 = GiroJanela(tela4, 0.1f * arc4); float tot4 = tela4.Count >= 3 ? Vector3.Angle(tela4[1] - tela4[0], tela4[tela4.Count - 1] - tela4[tela4.Count - 2]) : 0;
      float pxMao = tela.Count > 4 ? (tela[4] - tela[0]).magnitude : 0;
      extra = $" | TELAvizMax={aMax:0.0}° noPonto={iMax} (0=mão) px0a4={pxMao:0} | SEM 4 PRIMEIROS: giro/10%={gT4:0.0}° total={tot4:0.0}°";
      float gT = GiroJanela(tela, 0.1f * arcT), g40 = GiroJanela(tela, 40f * Screen.height / 1080f);
      float tot = tela.Count >= 3 ? Vector3.Angle(tela[1] - tela[0], tela[tela.Count - 1] - tela[tela.Count - 2]) : 0;
      float saida = 0; if (tela.Count >= 2) { var e = tela[tela.Count - 2] - tela[tela.Count - 1]; saida = Mathf.Atan2(Mathf.Abs(e.x), Mathf.Abs(e.y)) * Mathf.Rad2Deg; }
      n++; if (g3 > 10f) falha3++; if (gT > 10f) falhaT++; pior3 = Mathf.Max(pior3, g3); piorT = Mathf.Max(piorT, gT); pior40 = Mathf.Max(pior40, g40);
      linhas.Add($"q{Time.frameCount} T={pj.tension:0.0}N taut={pj.taut:0.00} s={s:0.00} folgaVista={(float)fF.GetValue(pj):0.0000} folgaReal={Lr - (lp[32] - lp[0]).magnitude:0.0000} h={h:0.000}m(h/s {h / s * 100:0.00}%) noPonto={ih} | ang={ang:0.0}° angPipa={angP:0.0}° | 3D giro/10%={g3:0.0}° | TELA giro/10%={gT:0.0}° em40px={g40:0.0}° total={tot:0.0}° saídaPipa={saida:0}° da vertical ({tela.Count} pts na tela)" + extra); }
    var sb = new StringBuilder();
    sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} quadros {n} | 3D: pior giro/10% {pior3:0.0}°, quadros > 10°: {falha3} | TELA: pior giro/10% {piorT:0.0}°, quadros > 10°: {falhaT}, pior em 40 px {pior40:0.0}° | VIZINHOS: pior ang {piorAng:0.0}°, pior angPipa {piorAngP:0.0}°, quadros > 3°: {falhaAng} (frouxos taut<0,99: {frouxos})");
    foreach (var l in linhas) sb.AppendLine(l);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/linha_tela.txt", sb.ToString()); } }
