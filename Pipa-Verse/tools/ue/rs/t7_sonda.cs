using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { Physics.SyncTransforms(); var sb = new System.Text.StringBuilder();
  foreach (var p in new[] { new Vector2(-50f, 327.6f), new Vector2(-50f, 326.8f), new Vector2(-50f, 325.5f), new Vector2(-30f, 328.5f), new Vector2(-80f, 315.6f) }) {
    sb.Append($"[{p}] ");
    foreach (var h in Physics.RaycastAll(new Vector3(p.x, 30, p.y), Vector3.down, 60).OrderBy(h => h.distance)) { string cam = h.collider.name; for (var q = h.collider.transform.parent; q && q.name != "ReeloCityBairros"; q = q.parent) cam = q.name + "/" + cam; sb.Append($"{cam} y{h.point.y:F2} n{h.normal.y:F1}; "); }
    sb.Append(" || "); }
  return sb.ToString(); } }
