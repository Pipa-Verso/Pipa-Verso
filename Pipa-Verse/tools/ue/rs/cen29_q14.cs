using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() { var sb = new StringBuilder();
  var g = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosReais/Predio_Q14_116"); if (g == null) return "nao achei";
  foreach (var r in g.GetComponentsInChildren<Renderer>()) { var b = r.bounds; sb.AppendLine($"{r.name} b=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2})..({b.max.x:F2},{b.max.y:F2},{b.max.z:F2})"); }
  return sb.ToString(); } }
