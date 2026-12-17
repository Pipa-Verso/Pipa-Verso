// Item 5 (29/10/2026) — EM PLAY (com a trava, save copiado, sem_gravar): pipa do jogador no piloto automático.
// Lança, solta linha 8 s, espera 12 s, mede o lado (graus em volta da mão) 20 s SEM comando e tira print; depois "clique" (puxada)
// com a mão da linha para a direita por 1 s, solta, mede 20 s e tira print. Grava tools/agentes_29-10/item05_pipa_automatico/play/.
using System.Collections; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item05_pipa_automatico/play/";
  static StringBuilder rel = new StringBuilder();
  static void Log(string s) { rel.AppendLine(s); System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString()); }
  static IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
  static IEnumerator Foto(string nome) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
  static float Rumo(PipaVerse.Pipa p) { var a = p.position - p.Ancora; return Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(D);
    jogo.StartCoroutine(Rot(jogo)); return "teste começou (~75 s)";
  }
  static IEnumerator Medir(PipaVerse.Pipa p, float s, string nome, float ref0) {
    float mn = 999, mx = -999, hmn = 999, hmx = -999; int seg = 0, n = 0; var linha = new StringBuilder();
    for (float t = 0; t < s; t += Time.deltaTime) {
      float r = Mathf.DeltaAngle(ref0, Rumo(p)), h = p.AlturaAcimaDaMao();
      mn = Mathf.Min(mn, r); mx = Mathf.Max(mx, r); hmn = Mathf.Min(hmn, h); hmx = Mathf.Max(hmx, h); n++; if (p.segurandoAuto) seg++;
      if (Mathf.FloorToInt(t / 2f) != Mathf.FloorToInt((t - Time.deltaTime) / 2f)) linha.Append($"{t:0}s:{r:0.0}° ");
      yield return null;
    }
    Log($"[{nome}] {s:0} s: lado {mn:0.0}°…{mx:0.0}° (faixa {mx - mn:0.0}°) altura {hmn:0.0}…{hmx:0.0} m | piloto segurando {100f * seg / Mathf.Max(1, n):0}% dos quadros | estado {p.state} linha {p.lineLength:0.0} m\n    {linha}");
  }
  static IEnumerator Rot(PipaVerse.Jogo jogo) {
    rel.Clear();
    var tj = typeof(PipaVerse.Jogo);
    var pipa = (PipaVerse.Pipa)tj.GetField("pipa", F).GetValue(jogo);
    var jog = (PipaVerse.Jogador)tj.GetField("jogador", F).GetValue(jogo);
    var fMao = tj.GetField("maoLinha", F);
    PipaVerse.Jogo.PilotoTeste = false;
    if (pipa.Active) pipa.Guardar(); tj.GetField("empinando", F).SetValue(jogo, false); yield return Esperar(0.5f);
    pipa.Lancar(jog.PosicaoMao()); tj.GetField("empinando", F).SetValue(jogo, true);
    PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(8f); PipaVerse.Jogo.SoltarTeste = null;
    yield return Esperar(12f);
    float ref0 = Rumo(pipa);
    Log($"automatico={pipa.automatico} (piloto do jogo ligado fora das manobras)");
    yield return Medir(pipa, 20f, "sem comando (piloto automático)", ref0);
    yield return Foto("1_segurando_sozinha");
    float antes = Mathf.DeltaAngle(ref0, Rumo(pipa));
    for (float t = 0; t < 1f; t += Time.deltaTime) { PipaVerse.Jogo.BaixarTeste = true; fMao.SetValue(jogo, 0.8f); yield return null; }
    PipaVerse.Jogo.BaixarTeste = false;
    float depois = Mathf.DeltaAngle(ref0, Rumo(pipa));
    Log($"[clique 1 s com o mouse para a direita] lado {antes:0.0}° → {depois:0.0}° (andou {depois - antes:0.0}°)");
    yield return Esperar(4f);
    float ref1 = Rumo(pipa);
    Log($"4 s depois de soltar: {Mathf.DeltaAngle(ref0, ref1):0.0}°");
    yield return Medir(pipa, 20f, "depois do clique, sem comando", ref1);
    yield return Foto("2_depois_do_clique");
    pipa.Guardar(); tj.GetField("empinando", F).SetValue(jogo, false);
    Log("FIM");
  }
}
