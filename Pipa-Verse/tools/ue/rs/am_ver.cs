using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var l = new List<string>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) { if (!t.name.StartsWith("Arbusto_muro")) continue;
    var r = t.GetComponentInChildren<Renderer>(); var b = r.bounds;
    var hs = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 3f, b.center.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(t)).OrderBy(h => h.distance);
    l.Add(t.name + " base=" + b.min.y.ToString("F2") + " " + string.Join(" | ", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("F2")))); }
  return l.Count + " ## " + string.Join(" ## ", l.OrderBy(x => x)); } }
