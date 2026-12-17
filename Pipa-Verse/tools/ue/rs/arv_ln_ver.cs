using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var hist = new Dictionary<string,int>(); var ex = new List<string>(); int n = 0;
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
    if (!t.name.StartsWith("Arvore") || t.parent == null || !t.parent.name.Contains("LajeNova") && !(t.parent.parent && t.parent.parent.name.Contains("LajeNova"))) continue;
    n++; var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var o = new Vector3(t.position.x, b.min.y + 1.5f, t.position.z);
    var hs = Physics.RaycastAll(o, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(t)).OrderBy(h => h.distance).ToArray();
    string k = "NADA"; if (hs.Length > 0) { var hr = hs[0].collider.GetComponent<Renderer>(); k = hs[0].collider.name + "[" + (hr ? string.Join(",", hr.sharedMaterials.Where(m=>m).Select(m=>m.name)) : "") + "]"; }
    hist[k] = hist.TryGetValue(k, out var v) ? v + 1 : 1; if (ex.Count < 15) ex.Add(t.parent.name + "/" + t.name + t.position.ToString("F1") + " -> " + k);
  }
  return $"{n} árvores LN\n" + string.Join("\n", hist.OrderByDescending(x=>x.Value).Select(x=>x.Value+"x "+x.Key)) + "\n" + string.Join("\n", ex); } }
