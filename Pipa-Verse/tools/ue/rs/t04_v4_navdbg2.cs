using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  foreach (var x in new[] { 25f, 37f, 50f }) { var q = new Vector3(x, 3.05f, -11.6f);
    if (!NavMesh.SamplePosition(q, out var h, 0.15f, NavMesh.AllAreas)) { sb.AppendLine($"x={x}: sem"); continue; }
    sb.Append($"x={x}: pos {h.position:F3} máscara {h.mask} hit={h.hit}");
    if (NavMesh.FindClosestEdge(h.position, out var e, NavMesh.AllAreas)) sb.Append($" | borda mais perto a {e.distance:F3} m em {e.position:F3}");
    foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.right }) { NavMesh.Raycast(h.position, h.position + d * 1.0f, out var r, NavMesh.AllAreas); sb.Append($" | raio {d}: {(r.hit ? r.distance.ToString("F3") : "livre 1 m")}"); }
    var path = new NavMeshPath(); NavMesh.CalculatePath(h.position, new Vector3(37f, 3.03f, 8f), NavMesh.AllAreas, path); sb.Append($" | caminho até o campinho: {path.status}");
    NavMesh.CalculatePath(h.position, new Vector3(37f, 3.0f, -13.2f), NavMesh.AllAreas, path); sb.AppendLine($" | até a faixa atrás do muro: {path.status}");
  }
  foreach (var p in new[] { new Vector3(37f, 3.03f, -9.5f), new Vector3(37f, 3.0f, -13.2f) }) sb.AppendLine($"chão perto {p}: {(NavMesh.SamplePosition(p, out var h2, 0.3f, NavMesh.AllAreas) ? h2.position.ToString("F3") : "sem NavMesh")}");
  return sb.ToString(); } }
