using UnityEngine;
public static class Script { public static string Run() { string s = "";
  foreach (var x in new[]{ 27.5f, 29.25f, 31f }) { s += $"x={x}: ";
    for (float z = 23.0f; z <= 29.6f; z += 0.3f) { var ok = Physics.Raycast(new Vector3(x, 8f, z), Vector3.down, out var h, 10f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore); s += $"{z:F1}:{(ok ? h.point.y.ToString("F2") + h.collider.name.Substring(0, System.Math.Min(5, h.collider.name.Length)) : "-")} "; }
    s += "\n"; }
  return s; } }
