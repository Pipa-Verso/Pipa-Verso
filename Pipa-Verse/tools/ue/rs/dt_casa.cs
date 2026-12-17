using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var c = (Vector3)typeof(Jogo).GetField("casaCida", F).GetValue(j);
  string s = $"casaCida {c:F2}";
  foreach (var y0 in new[] { 0.6f, 1.5f, 5f }) s += Physics.Raycast(new Vector3(c.x, c.y + y0, c.z), Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore) ? $" | raio de +{y0}: {h.point.y:F2} {h.collider.name}" : $" | raio de +{y0}: nada";
  s += UnityEngine.AI.NavMesh.SamplePosition(c, out var n, 4f, UnityEngine.AI.NavMesh.AllAreas) ? $" | navmesh perto {n.position:F2}" : " | sem navmesh";
  return s; } }
