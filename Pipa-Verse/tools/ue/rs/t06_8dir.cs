// 06/12 diagnóstico: 1ª pessoa com a pipa baixa (12°) presa em 8 direções; foto de cada (procura a faixa escura no céu)
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/";
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador; var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar(); if (p.state != PipaVerse.EstadoPipa.Voando) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
    rig.primeiraPessoa = true; j.StartCoroutine(R(p, rig)); return "ok"; }
  static IEnumerator R(PipaVerse.Pipa p, PipaVerse.CameraRig rig) {
    for (int k = 0; k < 8; k++) { float az = k * 45f * Mathf.Deg2Rad; var w = new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az)); float e = 12f * Mathf.Deg2Rad;
      for (float t = 0; t < 2.5f; t += Time.deltaTime) { p.lineLength = 20f; p.position = p.Ancora + (w * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * 20f; p.velocity = Vector3.zero; p.state = PipaVerse.EstadoPipa.Voando; yield return null; }
      yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(DIR + $"diag_dir_{k * 45}.png"); Debug.Log($"[T06x] dir {k * 45} cam {rig.camera.transform.position:F1} pitch {rig.pitch:F2}"); yield return null; }
    Debug.Log("[T06x] fim"); } }
