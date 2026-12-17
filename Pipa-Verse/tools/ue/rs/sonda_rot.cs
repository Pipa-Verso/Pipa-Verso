using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var s = "";
  var rots = new[] { new Vector2(-205, 188), new Vector2(999, 188), new Vector2(180, -130), new Vector2(562, -130), new Vector2(180, 559), new Vector2(562, 559), new Vector2(180,188), new Vector2(562,188), new Vector2(180,70) };
  foreach (var r in rots) for (int a = 0; a < 360; a += 30) { var p = r + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 18f;
    var h = Physics.RaycastAll(new Vector3(p.x, 200, p.y), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore).OrderBy(q => q.distance).First();
    if (h.collider.name != "Asfalto" && !h.collider.name.StartsWith("Sinaliz")) s += $"{r}@{a}: {h.collider.name} y{h.point.y:F2}; "; }
  return s == "" ? "rotatórias ok" : s;
} }
