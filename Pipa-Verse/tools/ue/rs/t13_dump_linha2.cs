// T13 v3: (só leitura) LineRenderer/TrailRenderer e objetos muito altos e finos em toda a cena
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); int k = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var b = r.bounds.size; bool linha = r is LineRenderer || r is TrailRenderer; bool alto = b.y > 25f && Mathf.Min(b.x, b.z) < 2f && !r.name.Contains("EscadaMao") && !r.name.Contains("Poste");
    if (!linha && !alto) continue; if (++k > 60) break;
    var t = r.transform; string cam = t.name; for (int i = 0; i < 3 && t.parent; i++) { t = t.parent; cam = t.name + "/" + cam; }
    sb.Append($"{cam} tipo={r.GetType().Name} on={r.enabled} centro={r.bounds.center.ToString("F0")} tam={b.ToString("F1")}\n");
  }
  return sb.ToString();
}}
