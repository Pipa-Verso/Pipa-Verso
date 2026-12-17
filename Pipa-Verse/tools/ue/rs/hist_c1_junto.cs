using System.Reflection; using UnityEngine;
// teste: leva o jogador para perto do Digo (como se tivesse seguido ele)
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
  var p = m.digo.transform.position - m.digo.transform.forward * 2f; jog.Teleportar(p); return "jogador junto do Digo " + p.ToString("F1"); } }
