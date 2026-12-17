using UnityEngine; using System.Linq;
public static class Script { public static string Run() { Physics.SyncTransforms(); var s = "";
  foreach (var p in new[] { new Vector3(-107.7f, 0, 245.7f), new Vector3(-110.7f, 0, 251.2f), new Vector3(-106f, 0, 260f) }) {
    var hs = Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 40f).OrderBy(h => h.distance).Take(5).Select(h => $"{h.collider.name}@{h.point.y:F2}");
    s += $"({p.x},{p.z}): " + string.Join(", ", hs) + "\n"; }
  return s; } }
