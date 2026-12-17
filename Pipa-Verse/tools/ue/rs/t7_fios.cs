// T7: só leitura — objetos de fio/cabo perto dos PosteEnergia_LN movidos
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var n = r.name.ToLower(); string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    if (!(n.Contains("fio") || n.Contains("cabo") || n.Contains("ramal") || n.Contains("energia") || r is LineRenderer)) continue;
    var b = r.bounds; if (b.max.x < -115 || b.min.x > 15 || b.max.z < 260 || b.min.z > 350) continue;
    sb.Append(cam + " " + r.GetType().Name + " " + b.center.ToString("F1") + " " + b.size.ToString("F1") + "\n"); }
  return sb.ToString().Replace("\n", " | ");
} }
