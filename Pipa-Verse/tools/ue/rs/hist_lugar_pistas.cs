using System.Linq; using UnityEngine;
public static class Script { public static string Run() { var s = "";
  var vila = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila");
  foreach (var r in vila.GetComponentsInChildren<Renderer>().Where(r => (r.name.StartsWith("Fios") || r.name.StartsWith("Poste")) && Vector2.Distance(new Vector2(r.bounds.center.x, r.bounds.center.z), new Vector2(-26, -26)) < 30).Take(20))
    s += $"{r.name} c{r.bounds.center.ToString("F1")} t{r.bounds.size.ToString("F1")} | ";
  // chão da pracinha numa grade
  for (int x = -40; x <= -10; x += 6) for (int z = -40; z <= -12; z += 7) {
    if (Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 100)) s += $"[{x},{z}]y{h.point.y:F2}:{h.collider.name.Substring(0, System.Math.Min(14, h.collider.name.Length))} ";
  }
  return s.Replace("\"", "'"); } }
