using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    if (!t.name.StartsWith("Skate_") || t.name.StartsWith("Skate_do")) continue;
    var cam = t.name; var tt = t; while (tt.parent != null) { tt = tt.parent; cam = tt.name + "/" + cam; }
    sb.Append(cam + " pos=" + t.position.ToString("F2") + " ativo=" + t.gameObject.activeInHierarchy);
    var r = t.GetComponent<Renderer>(); if (r != null) sb.Append(" bounds=" + r.bounds.center.ToString("F2") + "/" + r.bounds.size.ToString("F2"));
    foreach (var c in t.GetComponents<Collider>()) sb.Append(" col=" + c.GetType().Name + (c.isTrigger ? "(trig)" : ""));
    sb.Append(" filhos=" + t.childCount + " ## ");
  }
  return sb.ToString().Replace("\"", "'");
} }
