using UnityEngine; using System.Collections.Generic; using System.Linq;
public static class Script { public static string Run() {
  var r = new PipaVerse.UI.RotaRuas(); var l = new List<Vector2>();
  var sw = System.Diagnostics.Stopwatch.StartNew(); r.Caminho(new Vector3(4, 0.16f, 56.5f), new Vector3(812, 1.7f, 256), l); sw.Stop();
  float L = 0; for (int i = 1; i < l.Count; i++) L += Vector2.Distance(l[i-1], l[i]);
  return $"{sw.ElapsedMilliseconds} ms, {l.Count} pts, {L:F0} m: " + string.Join(" ", l.Select(p => $"({p.x:F0},{p.y:F0})"));
} }
