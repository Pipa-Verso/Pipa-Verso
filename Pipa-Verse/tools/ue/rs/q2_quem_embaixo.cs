using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var p in new[] { new Vector3(900.5f, 0, 55f), new Vector3(790.5f, 0, 93.5f), new Vector3(633f, 0, -37f), new Vector3(770f, 0, 112f) }) {
    sb.AppendLine($"== {p}");
    foreach (var h in Physics.RaycastAll(p + Vector3.up * 30, Vector3.down, 60, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) sb.AppendLine($"  col {h.collider.name} y={h.point.y:F3} pai={h.collider.transform.parent?.name}");
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (b.size.y < 1.0f && b.min.x <= p.x && b.max.x >= p.x && b.min.z <= p.z && b.max.z >= p.z && b.max.y < 1.5f && b.min.y > -1) sb.AppendLine($"  ren {r.name} y={b.min.y:F3}..{b.max.y:F3} pai={r.transform.parent?.name}"); }
  }
  return sb.ToString();
} }
