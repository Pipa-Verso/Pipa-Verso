using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => (t.name.StartsWith("Casa_G131_Porta") || t.name.StartsWith("Casa_G125_Porta"))))
  { var r = t.GetComponentInChildren<Renderer>(); var b = r ? r.bounds : new Bounds(t.position, Vector3.zero); s += $"{t.name} pos {t.position} centro {b.center} tam {b.size} | "; }
  foreach (var z in new[] { 56.5f, 57.5f, 58.5f }) { var o = new Vector3(-34.5f, 20f, z); if (Physics.Raycast(o, Vector3.down, out var h, 40f)) s += $"chão z{z}: {h.point.y:0.00} {h.collider.name} | "; }
  return s; } }
