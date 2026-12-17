using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var s = "";
  foreach (var p in new[]{ new Vector2(7.7f,308.6f), new Vector2(-11.3f,309.5f), new Vector2(25.6f,307.8f), new Vector2(62.4f,301.7f), new Vector2(69.8f,301.7f), new Vector2(40f,304f) }) {
    var hs = Physics.RaycastAll(new Vector3(p.x, 30, p.y), Vector3.down, 40, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    s += p + ": " + string.Join(" | ", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("F2"))) + " ## "; }
  return s; } }
