using UnityEngine; using System.Reflection; using PipaVerse.Demo;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var m = typeof(PipaVerse.Jogo).GetMethod("AplicarPipaEquipada", F); if (m != null && m.GetParameters().Length == 0) m.Invoke(j, null);
  var est = (EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
  Equip.Atributos(est.equip, out var alc, out var r, out var e2, out var nr);
  string s = "alcance=" + alc + " aplicar=" + (m != null);
  var pp = typeof(PipaVerse.Jogo).GetField("pipa", F).GetValue(j); s += " pipaJog.maxLine=" + pp.GetType().GetField("maxLine").GetValue(pp);
  return s; } }
