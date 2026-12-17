// 04/12/2026 (ep. 6, avaliador I1): SÓ NO PLAY, só leitura. Durante 30 s, 4×/s, grava em tools/episodios/ep06_cena4/folga.txt a
// linha que sobra (lineLength − s), taut e tension da pipa do jogador, para saber se o "U" é linha frouxa de verdade.
using System.Collections; using System.Text; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Ler()); return "lendo 30 s → folga.txt"; }
  static IEnumerator Ler() { var pj = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador; var sb = new StringBuilder();
    int n = 0, frouxa = 0; float maxSobra = 0f;
    for (float t = 0; t < 30f; t += 0.25f) { yield return new WaitForSeconds(0.25f); if (pj == null || pj.state != PipaVerse.EstadoPipa.Voando) continue;
      float s = (pj.position - pj.Ancora).magnitude, sobra = pj.lineLength - s; n++; if (pj.taut < 0.5f) frouxa++; maxSobra = Mathf.Max(maxSobra, sobra);
      sb.AppendLine($"t={t:0.00} estado={pj.state} L={pj.lineLength:0.00} s={s:0.00} sobra={sobra:0.00} taut={pj.taut:0.00} T={pj.tension:0.00}"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/folga.txt", $"{System.DateTime.Now:HH:mm:ss} amostras {n}, taut<0,5 em {frouxa}, sobra máx {maxSobra:0.00} m\n{sb}"); } }
