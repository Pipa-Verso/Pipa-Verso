using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() { var sb = new StringBuilder();
  var g = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_sanzio_-_predio"); if (!g) return "nao";
  foreach (var r in g.GetComponentsInChildren<Renderer>()) { var b = r.bounds; if (b.min.y > 1.5f || b.max.x > 417.5f) continue; var c = r.GetComponent<Collider>();
    sb.AppendLine($"{r.name} col={(c? c.GetType().Name:"-")} b=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2})..({b.max.x:F2},{b.max.y:F2},{b.max.z:F2})"); }
  return sb.ToString(); } }
