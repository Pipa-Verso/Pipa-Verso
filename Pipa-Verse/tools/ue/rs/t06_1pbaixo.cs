using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = mis.pipaJogador; var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", F).GetValue(j);
    if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar(); if (p.state != PipaVerse.EstadoPipa.Voando) { p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
    rig.primeiraPessoa = true; j.StartCoroutine(Fica(p)); return "1P com pipa baixa"; }
  static System.Collections.IEnumerator Fica(PipaVerse.Pipa p) { var w = p.position - p.Ancora; w.y = 0; w.Normalize(); for (float t = 0; t < 25f; t += Time.deltaTime) { float e = 12f * Mathf.Deg2Rad; p.lineLength = 20f; p.position = p.Ancora + (w * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * 20f; p.velocity = Vector3.zero; p.state = PipaVerse.EstadoPipa.Voando; yield return null; } } }
