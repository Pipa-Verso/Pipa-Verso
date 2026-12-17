// 11/11/2026 (item 8): FORA do Play — o que o raio de cima (y 250) acha em alguns pontos de pista
using UnityEngine; public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var q in new[] { new Vector2(176.6f, -95.9f), new Vector2(-172.6f, 56.4f), new Vector2(-118.8f, 44.9f), new Vector2(-6.2f, -117.3f) }) {
    sb.Append($"{q}: ");
    if (Physics.Raycast(new Vector3(q.x, 250f, q.y), Vector3.down, out var h, 400f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) sb.Append($"1º {h.collider.name} y={h.point.y:F2} | ");
    foreach (var a in Physics.RaycastAll(new Vector3(q.x, 250f, q.y), Vector3.down, 400f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) sb.Append($"{a.collider.name} {a.point.y:F2}; ");
    sb.Append(" ;; "); }
  return sb.ToString(); } }
