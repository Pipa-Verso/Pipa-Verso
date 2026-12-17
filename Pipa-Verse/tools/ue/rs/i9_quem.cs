using System.Text; using UnityEngine;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) {
    if (!c.name.StartsWith("defaultMaterial")) continue;
    if (Vector3.Distance(c.bounds.center, new Vector3(-801.7f,300.4f,-782.3f)) > 2.5f) continue;
    var t = c.transform; var p = t.name; while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
    sb.AppendLine($"{p} centro {c.bounds.center:F2} tam {c.bounds.size:F2} ativo {c.gameObject.activeInHierarchy} cena {c.gameObject.scene.name}");
  }
  return sb.ToString(); } }
