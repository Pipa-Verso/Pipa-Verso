using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var s = "";
  var pts = new System.Collections.Generic.List<Vector2>();
  for (float x = -200; x <= 1000; x += 50) { pts.Add(new Vector2(x, -130)); pts.Add(new Vector2(x, 559)); }
  for (float z = -130; z <= 559; z += 50) { pts.Add(new Vector2(999, z)); pts.Add(new Vector2(-205, z)); }
  foreach (var p in pts) {
    var hs = Physics.RaycastAll(new Vector3(p.x, 200, p.y), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(2).ToArray();
    if (hs.Length > 0 && hs[0].collider.name != "Asfalto" && hs[0].collider.name != "Calcadas") s += $"({p.x},{p.y}): {string.Join(" ; ", hs.Select(h => h.collider.name + " y" + h.point.y.ToString("F2")))}\n";
  }
  return s == "" ? "tudo ok" : s;
} }
