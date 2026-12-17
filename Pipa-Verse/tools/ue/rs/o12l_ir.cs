// O12L (15/11): ARG = "x z" -> leva o jogador ao ponto (Jogo.ConferirPor, como o gr_ir_centro) e segura os setores em volta.
using UnityEngine; using System.Globalization;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(' '); float x = float.Parse(a[0], CultureInfo.InvariantCulture), z = float.Parse(a[1], CultureInfo.InvariantCulture);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  var r = mi.Invoke(j, new object[] { new Vector3(x, float.NaN, z) });
  return $"jogador em {r}; pronto={PipaVerse.Mundo.StreamingSetores.ProntoEm(new Vector3(x, 0, z), 60f)}"; } }
