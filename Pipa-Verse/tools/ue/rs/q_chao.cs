using UnityEngine;
public static class Script { public static string Run() {
  string s = "";
  foreach (var p in new[] { new Vector2(-25.1f, 45.99f), new Vector2(-25.1f, 44.5f), new Vector2(-20f, 45.5f), new Vector2(-28f, 46f), new Vector2(-22.7f, 47.2f), new Vector2(-22.7f, 42f) })
  {
    var hs = Physics.RaycastAll(new Vector3(p.x, 30f, p.y), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
    System.Array.Sort(hs, (a, b) => a.distance.CompareTo(b.distance));
    s += $"({p.x};{p.y}): "; for (int i = 0; i < Mathf.Min(3, hs.Length); i++) s += $"{hs[i].collider.name}@{hs[i].point.y:F2} "; s += "| ";
  }
  return s; } }
