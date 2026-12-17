using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 public static string Run() { var ms = PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(x => x != null && x.isActiveAndEnabled && x.v < 0.2f).Select(m => (m, p: (float)m.GetType().GetField("parado", BF).GetValue(m))).OrderByDescending(x => x.p).ToList();
  return $"{ms.Count} parados; >30 s: {ms.Count(x => x.p > 30)}; >60 s: {ms.Count(x => x.p > 60)} :: " + string.Join(", ", ms.Take(5).Select(x => $"{x.m.name.Replace("Trafego_","")} {x.p:0}s @{x.m.pos.x:0},{x.m.pos.z:0}")); } }
