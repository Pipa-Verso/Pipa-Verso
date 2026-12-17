using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var c = new Vector3(20f, 4.5f, -10.8f); var sb = new StringBuilder();
  var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.SqrDistance(c) < 49f).ToArray();
  foreach (var r in rs.OrderBy(r => r.bounds.SqrDistance(c))) {
    bool col = r.GetComponentsInParent<Collider>(true).Length > 0 || r.GetComponentsInChildren<Collider>(true).Length > 0;
    // colisor que cobre a peça (de qualquer objeto) no centro dela
    bool coberto = Physics.CheckBox(r.bounds.center, r.bounds.extents * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
    if (!col) sb.Append($"{Caminho(r.transform)} b={r.bounds.center:F1} tam={r.bounds.size:F1} coberto={coberto} cam={r.gameObject.layer} | ");
  }
  return sb.Length > 0 ? sb.ToString() : "nenhuma peça sem colisor";
}
static string Caminho(Transform t) { var s = t.name; while (t.parent != null && s.Length < 120) { t = t.parent; s = t.name + "/" + s; } return s; } }
