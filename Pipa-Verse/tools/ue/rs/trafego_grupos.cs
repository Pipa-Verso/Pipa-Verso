// [11/10/2026] Só leitura: carros parados agrupados por região (40 m), com o maior tempo parado.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 public static string Run() { var ms = PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(x => x != null && x.isActiveAndEnabled && x.v < 0.2f).ToList();
  var g = ms.GroupBy(m => (Mathf.RoundToInt(m.pos.x / 40f), Mathf.RoundToInt(m.pos.z / 40f))).OrderByDescending(x => x.Count());
  return string.Join("\n", g.Take(8).Select(x => $"({x.Key.Item1 * 40},{x.Key.Item2 * 40}): {x.Count()} parados, máx {x.Max(m => (float)m.GetType().GetField("parado", BF).GetValue(m)):0} s; {string.Join(", ", x.Take(4).Select(m => m.name.Replace("Trafego_", "") + (m.Atual.conexao ? "/conv:" + m.Atual.tipo : "/" + m.Atual.classe)))}")); } }
