using UnityEngine; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
  var lst = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m);
  var oc = (IList)typeof(PipaVerse.Demo.Missao).GetField("pipasNoCeu", F).GetValue(m);
  var d = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<Vector3[]>>();
  for (int k = 0; k < Mathf.Min(lst.Count, oc.Count); k++) { int g = (int)lst[k].GetType().GetField("grupo", F).GetValue(lst[k]); var o = (PipaVerse.Demo.EspacoPipas.Ocupada)oc[k];
    if (!d.ContainsKey(g)) d[g] = new System.Collections.Generic.List<Vector3[]>(); d[g].Add(new[] { o.mao, o.alvo }); }
  var s = ""; foreach (var kv in d) { var c = kv.Value.Aggregate(Vector3.zero, (a, v) => a + v[0]) / kv.Value.Count; var p = kv.Value.Aggregate(Vector3.zero, (a, v) => a + v[1]) / kv.Value.Count; s += "g" + kv.Key + " maos " + c.ToString("F0") + " pipas " + p.ToString("F0") + "; "; }
  return s; } }
