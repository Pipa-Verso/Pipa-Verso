using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
// 29/10 T30 prédios: SÓ LEITURA — lista filhos diretos dos agrupadores (sem varrer a cena toda)
public static class Script { public static string Run() { var sb = new StringBuilder();
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  foreach (var r in sc.GetRootGameObjects()) sb.Append(r.name + "[" + r.transform.childCount + "] ");
  sb.AppendLine();
  foreach (var p in new[]{"ReeloCityBairros","ReeloCityBairros/CasasNovas"}) { var g = GameObject.Find(p); if (!g) continue; sb.Append("## " + p + ": ");
    foreach (Transform c in g.transform) { var pref = new Dictionary<string,int>(); foreach (Transform k in c) { var n = k.name; int i = n.IndexOfAny("0123456789".ToCharArray()); var key = i > 0 ? n.Substring(0, i) : n; pref[key] = pref.TryGetValue(key, out var v) ? v + 1 : 1; }
      sb.Append(c.name + (c.gameObject.activeSelf?"":"(OFF)") + "[" + c.childCount + ": " + string.Join(",", pref.OrderByDescending(x=>x.Value).Take(8).Select(x=>x.Key+"x"+x.Value)) + "] | "); }
    sb.AppendLine(); }
  return sb.ToString(); } }
