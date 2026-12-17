using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var o = new Vector3(-109.75f, 1.7f, 484.1f); var alvo = new Vector3(-86.25f, 1.0f, 479.4f);
  var d0 = (alvo - o); d0.y = 0; d0.Normalize();
  for (int a = -30; a <= 30; a += 3) { var d = Quaternion.Euler(0, a, 0) * d0;
    if (Physics.Raycast(o, d, out var h, 60, ~0, QueryTriggerInteraction.Ignore)) { var t = h.collider.transform; string c = t.name; for (var p = t.parent; p && p.name != "ReeloCityBairros"; p = p.parent) c = p.name + "/" + c; sb.Append($"{a}: {c} @{h.distance:F1} ({h.point.x:F1},{h.point.y:F1},{h.point.z:F1}) | "); } else sb.Append($"{a}: - | "); }
  // renderers sem colisor sob o viaduto do Local_4
  var b = new Bounds(new Vector3(-101.75f, 4f, 479.4f), new Vector3(14f, 8f, 18f));
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (b.Intersects(r.bounds) && r.bounds.size.y > 3f && r.bounds.size.x < 3f && r.bounds.size.z < 3f) { var t = r.transform; string c = t.name; for (var p = t.parent; p && p.name != "ReeloCityBairros"; p = p.parent) c = p.name + "/" + c; sb.Append($"\nALTO_FINO {c} {r.bounds.center} {r.bounds.size}"); }
  return sb.ToString(); } }
