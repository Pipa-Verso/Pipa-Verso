using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var d = (Vector3)typeof(PipaVerse.Jogo).GetField("destinoCorrida", F).GetValue(j);
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  jog.Teleportar(d); return "jogador levado ao fim da corrida " + d; } }
