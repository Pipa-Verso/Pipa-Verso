// P07: muda o ângulo de abertura do braço na puxada (AbrirBracoPuxando.Graus) só nesta sessão de Play. Arg "@ARG@" = graus.
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var t = System.Type.GetType("PipaVerse.AbrirBracoPuxando, Assembly-CSharp"); if (t == null) return "sem AbrirBracoPuxando";
  var f = t.GetField("Graus"); f.SetValue(null, float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture));
  return "AbrirBracoPuxando.Graus = " + f.GetValue(null);
} }
