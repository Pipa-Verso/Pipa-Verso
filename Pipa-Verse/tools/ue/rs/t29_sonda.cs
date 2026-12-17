using UnityEngine; using UnityEngine.AI; using System.Linq;
public static class Script { public static string Run() { string s = "";
  foreach (var x in new[]{ 774.8f, 775.5f, 776.0f, 776.5f, 777.5f }) {
    var o = new Vector3(x, 0.8f, 99.5f);
    var hs = Physics.RaycastAll(o, Vector3.forward, 6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(3);
    s += $"x={x}: " + string.Join(" | ", hs.Select(h => $"{h.collider.name} z={h.point.z:F2}")) + "\n"; }
  foreach (var p in new[]{ new Vector3(776f,0.3f,103.2f), new Vector3(776f,0.3f,102.3f) }) {
    var c = Physics.OverlapSphere(p + Vector3.up * 0.6f, 0.25f, ~0, QueryTriggerInteraction.Ignore).Select(k => k.name);
    bool nm = NavMesh.SamplePosition(p, out var h, 0.5f, NavMesh.AllAreas);
    s += $"em {p}: colisores=[{string.Join(",", c)}] navmesh={nm} {(nm ? h.position.ToString("F2") : "")}\n"; }
  var d = GameObject.Find("Digo"); if (d != null) s += "Digo " + d.transform.position.ToString("F2");
  return s.Replace("\"", "'"); } }
