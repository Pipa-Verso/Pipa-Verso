using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var l = new List<string>();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = r.bounds;
    if (b.center.x < 30 || b.center.x > 95 || b.center.z < 296 || b.center.z > 312 || b.size.x > 12 || b.size.z > 12 || b.size.y < 1.5f) continue;
    l.Add(P(r.transform) + " c=" + b.center.ToString("F1") + " s=" + b.size.ToString("F1") + " [" + string.Join(",", r.sharedMaterials.Where(m=>m).Select(m=>m.name)) + "]"); }
  var inst = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Name.Contains("Instanc") || m.GetType().Name.Contains("Vegeta")).Select(m => P(m.transform) + ":" + m.GetType().Name);
  return string.Join(" ## ", l.Take(60)) + " ## INST: " + string.Join("; ", inst); } }
