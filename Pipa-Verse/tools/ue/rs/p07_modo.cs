// P07: Rival.PuxarParado nesta sessão de Play (true = pose de empinar parada; false = com os toques de puxada). Arg "@ARG@".
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var f = typeof(PipaVerse.Rival).GetField("PuxarParado"); if (f == null) return "sem Rival.PuxarParado (aplicar6 não aplicado?)";
  f.SetValue(null, bool.Parse("@ARG@")); return "Rival.PuxarParado = " + f.GetValue(null);
} }
