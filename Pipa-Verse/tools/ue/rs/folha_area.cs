using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var l = new List<string>(); var q = new Bounds(new Vector3(75, 5, 305), new Vector3(40, 30, 30));
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!r.bounds.Intersects(q)) continue; if (r.transform.root.name.Contains("Casas") ) continue;
    var mats = string.Join(",", r.sharedMaterials.Where(m=>m).Select(m=>m.name));
    if (r.bounds.size.y < 0.5f) continue;
    l.Add(P(r.transform) + " " + r.GetType().Name + " c=" + r.bounds.center.ToString("F1") + " s=" + r.bounds.size.ToString("F1") + " [" + mats + "]"); }
  return string.Join(" ## ", l.Where(x => !x.Contains("Poste") && !x.Contains("Fio") && !x.Contains("Rede"))); } }
