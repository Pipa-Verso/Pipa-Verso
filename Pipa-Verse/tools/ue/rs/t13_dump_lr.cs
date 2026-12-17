// T13 v3: (só leitura) LineRenderer/Trail/objetos com 'linha' na cena inteira
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); int k = 0;
  foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>()) {
    if (EditorUtility.IsPersistent(r) || !r.gameObject.scene.IsValid()) continue;
    bool lr = r is LineRenderer || r is TrailRenderer; bool nome = r.name.ToLower().Contains("linha") && r.bounds.size.y > 5f;
    if (!lr && !nome) continue; if (++k > 40) break;
    var t = r.transform; string cam = t.name; for (int i = 0; i < 4 && t.parent; i++) { t = t.parent; cam = t.name + "/" + cam; }
    sb.Append($"{cam} tipo={r.GetType().Name} on={r.enabled} ativo={r.gameObject.activeInHierarchy} flags={r.gameObject.hideFlags} centro={r.bounds.center.ToString("F0")} tam={r.bounds.size.ToString("F1")}\n");
  }
  return sb.Length == 0 ? "nada" : sb.ToString();
}}
