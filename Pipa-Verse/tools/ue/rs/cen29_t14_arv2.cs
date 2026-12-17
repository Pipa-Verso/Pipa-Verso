using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder(); var g = GameObject.Find("ReeloCityBairros/Bairro_Centro/Arvore_278"); var p = g.transform.position;
  foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.2f, p + Vector3.up * 2f, 0.25f).Where(c => !c.transform.IsChildOf(g.transform) && c.name.StartsWith("Object_"))) {
    var t = c.transform; string cam = t.name; for (var x = t.parent; x != null; x = x.parent) cam = x.name + "/" + cam; var b = c.bounds;
    var cp = c.ClosestPoint(p + Vector3.up * 1f); sb.AppendLine($"{cam} b=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2})..({b.max.x:F2},{b.max.y:F2},{b.max.z:F2}) ponto mais perto do tronco a 1 m: {cp:F2}"); }
  foreach (var r in g.GetComponentsInChildren<Renderer>()) sb.AppendLine($" arvore {r.name} b={r.bounds.min:F2}..{r.bounds.max:F2}");
  return sb.ToString(); } }
