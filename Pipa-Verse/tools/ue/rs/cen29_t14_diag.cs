// 29/10/2026 (cenário T14): SÓ LEITURA — colisores em volta dos pontos que ainda prendem
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  static string C(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var pts = new[]{ new Vector3(416.39f,0.17f,279.04f), new Vector3(416.31f,0.17f,282.81f) };
    var sb = new StringBuilder();
    foreach (var p in pts) { sb.AppendLine("== " + p.ToString("F2"));
      foreach (var c in Physics.OverlapCapsule(p + Vector3.up*0.3f, p + Vector3.up*1.6f, 0.6f, ~0, QueryTriggerInteraction.Ignore).Distinct()) {
        var b = c.bounds; string extra = c is MeshCollider m ? $" mesh={m.sharedMesh?.name} v={m.sharedMesh?.vertexCount} cvx={m.convex}" : c.GetType().Name;
        sb.AppendLine($"  {C(c.transform)} {extra} b=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2})..({b.max.x:F2},{b.max.y:F2},{b.max.z:F2})"); }
      // altura livre acima do ponto
      bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
      if (Physics.Raycast(p + Vector3.up*0.3f, Vector3.up, out var h, 10f, ~0, QueryTriggerInteraction.Ignore)) sb.AppendLine($"  teto a {h.point.y - p.y:F2} m: {C(h.collider.transform)}");
      Physics.queriesHitBackfaces = hb;
    }
    return sb.ToString();
  }
}
