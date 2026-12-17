using System.Reflection; using UnityEngine;
// teste: teleporta o jogador para a posição x;y;z (ARG)
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var a = ARG.Split(';'); var p = new Vector3(float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture));
  jog.Teleportar(p); return "jogador em " + p; } }
