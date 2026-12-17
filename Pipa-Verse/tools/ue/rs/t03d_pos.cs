using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (b.max.x < -14 || b.min.x > 26 || b.max.z < 18 || b.min.z > 48 || b.max.y < 2.9f || b.min.y > 8) continue; if (b.size.x > 60 || b.size.z > 60) continue;
    o.AppendLine(P(r.transform) + " b=" + b.min.ToString("F2") + "-" + b.max.ToString("F2")); }
  return o.ToString(); }}
