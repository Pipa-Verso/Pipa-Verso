// o12j: teleporta o jogador para "x z" (no chão) e diz onde ficou
using UnityEngine; using System.Globalization;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var a = "@ARG@".Split(' '); float x = float.Parse(a[0], CultureInfo.InvariantCulture), z = float.Parse(a[1], CultureInfo.InvariantCulture);
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  var r = mi.Invoke(j, new object[] { new Vector3(x, float.NaN, z) }); return "jogador em " + r; } }
