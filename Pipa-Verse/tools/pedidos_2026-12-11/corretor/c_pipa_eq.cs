// estado da pipa equipada: uid, nome, skin/tamanho da rabiola e a rabiola (nível) dentro dela
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var est = typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j); var eq = est.GetType().GetField("equip", F).GetValue(est) as PipaVerse.Demo.EstadoEquipamento;
  var p = PipaVerse.Demo.Equip.PipaEquipada(eq); if (p == null) return "sem pipa";
  var campos = string.Join(" ", p.GetType().GetFields().Where(f => f.FieldType == typeof(string) || f.FieldType == typeof(int) || f.FieldType == typeof(bool)).Select(f => f.Name + "=" + f.GetValue(p)).Where(s => !s.EndsWith("=") && !s.EndsWith("=0") && !s.EndsWith("=False")));
  var bag = eq.GetType().GetFields().FirstOrDefault(f => f.Name == "itens")?.GetValue(eq) as System.Collections.IEnumerable; int nr = 0; if (bag != null) foreach (var o in bag) { var t = o.GetType().GetField("tipo")?.GetValue(o) as string; if (t == "rabiola") nr++; }
  return campos + " | rabiolas na bag " + nr; } }
