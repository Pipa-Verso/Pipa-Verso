using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var o = new System.Text.StringBuilder();
  foreach (var p in new[]{ new Vector2(-25,-25), new Vector2(-15,-30), new Vector2(0,33), new Vector2(0,-88), new Vector2(8,-85) }) {
    foreach (var h in Physics.RaycastAll(new Vector3(p.x, 80, p.y), Vector3.down, 120).OrderBy(h => h.distance).Take(2)) {
      var r = h.collider.GetComponent<Renderer>();
      o.AppendLine(p + " y=" + h.point.y.ToString("F2") + " " + P(h.collider.transform) + " mats=" + (r ? string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "(" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-") + ")" : "null")) : "sem renderer") + " bounds=" + (r ? r.bounds.size.ToString("F0") : "")); } }
  return o.ToString(); }}
