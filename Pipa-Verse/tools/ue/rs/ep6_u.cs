// 04/12/2026 (ep. 6, "U" abaixo da mão): SÓ NO PLAY, só leitura. 8 s, a cada quadro: linha física (linePts), vista (vistaPts),
// desenhada (LineRenderer), âncora e pinça. Registra o quanto o ponto mais baixo dos 8 primeiros trechos desenhados fica abaixo da
// mão e o delta mão−vista[0]. Grava u.txt (os 20 piores quadros com os pontos).
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora";
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "lendo 8 s → u.txt"; }
  static IEnumerator L() { var pj = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador; var T = pj.GetType(); var bf = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    var fL = T.GetField("linePts", bf); var fV = T.GetField("vistaPts", bf); var fO = T.GetField("lineObj", bf);
    var reg = new List<(float u, string s)>(); float t = 0; var cr = new Vector3[33];
    while (t < 8f) { yield return new WaitForEndOfFrame(); t += Time.deltaTime; if (pj.state != PipaVerse.EstadoPipa.Voando) continue;
      var lp = (Vector3[])fL.GetValue(pj); var vp = (Vector3[])fV.GetValue(pj); var lr = (LineRenderer)fO.GetValue(pj); lr.GetPositions(cr);
      var m = cr[0]; float baixo = 0; int iB = 0; for (int i = 1; i < 10; i++) if (m.y - cr[i].y > baixo) { baixo = m.y - cr[i].y; iB = i; }
      float bL = 0; for (int i = 1; i < 10; i++) bL = Mathf.Max(bL, lp[0].y - lp[i].y);
      float bV = 0; for (int i = 1; i < 10; i++) bV = Mathf.Max(bV, vp[0].y - vp[i].y);
      reg.Add((baixo, $"q{Time.frameCount} desenhada: {baixo:0.00} m abaixo da mão no ponto {iB} | física {bL:0.00} | vista {bV:0.00} | mão−vista0 {(cr[0] - vp[0]).magnitude:0.00} m (Δy {(cr[0].y - vp[0].y):0.00}) | âncora−física0 {(pj.Ancora - lp[0]).magnitude:0.00} | T={pj.tension:0.0} taut={pj.taut:0.00} | des y: " + string.Join(" ", Enumerable.Range(0, 8).Select(i => (cr[i].y - m.y).ToString("0.00"))) + " | fís y: " + string.Join(" ", Enumerable.Range(0, 8).Select(i => (lp[i].y - lp[0].y).ToString("0.00"))))); }
    var sb = new StringBuilder(); sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} quadros {reg.Count}, com U > 0,10 m: {reg.Count(r => r.u > 0.10f)}, > 0,30 m: {reg.Count(r => r.u > 0.30f)}");
    foreach (var r in reg.OrderByDescending(r => r.u).Take(20)) sb.AppendLine(r.s);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/u.txt", sb.ToString()); } }
