// 04/12/2026 (ep. 6): só no Play — troca AjustesPipaJogador.folgaMinLinha para medir a linha na tela (nada grava).
using UnityEngine; public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var a = PipaVerse.AjustesPipaJogador.Atual; if (a == null) return "sem ajustes"; float v = float.Parse("0.003", System.Globalization.CultureInfo.InvariantCulture);
  float antes = a.folgaMinLinha; a.folgaMinLinha = v; return "folgaMinLinha " + antes + " → " + v; } }
