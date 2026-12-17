using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var o = new Vector3(16.338f, 9.681f, -14.934f); var d = new Vector3(0.888f, -0.277f, -0.367f).normalized; var ray = new Ray(o, d);
  var sb = new StringBuilder(); var lst = new System.Collections.Generic.List<(float, string)>();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || (r.bounds.center - o).magnitude > 40f) continue;
    if (r.bounds.IntersectRay(ray, out float dist) && dist < 12f) {
      var mf = r.GetComponent<MeshFilter>(); bool col = r.GetComponentsInParent<Collider>(true).Length > 0 || r.GetComponentsInChildren<Collider>(true).Length > 0;
      lst.Add((dist, $"{dist:F2} m: {Caminho(r.transform)} tam={r.bounds.size:F1} colisor={col}"));
    }
  }
  foreach (var x in lst.OrderBy(x => x.Item1).Take(12)) sb.Append(x.Item2 + " | ");
  bool hit = Physics.Raycast(ray, out var h, 12f, ~0, QueryTriggerInteraction.Ignore);
  sb.Append(hit ? $"física: {h.collider.name} a {h.distance:F2}" : "física: nada");
  return sb.ToString();
}
static string Caminho(Transform t) { var s = t.name; while (t.parent != null && s.Length < 140) { t = t.parent; s = t.name + "/" + s; } return s; } }
