// T13 v3: (só leitura) LineRenderer/TrailRenderer e objetos finos que sobem acima de 40 m, num raio de 600 m do Campão
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); int k = 0; var c = new Vector3(771f, 0.5f, 52f);
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var b = r.bounds; bool linha = r is LineRenderer || r is TrailRenderer; bool alto = b.max.y > 40f && Mathf.Min(b.size.x, b.size.z) < 0.6f && b.size.y > 20f;
    if (!linha && !alto) continue; if (new Vector2(b.center.x - c.x, b.center.z - c.z).magnitude > 600f) continue; if (++k > 60) break;
    var t = r.transform; string cam = t.name; for (int i = 0; i < 3 && t.parent; i++) { t = t.parent; cam = t.name + "/" + cam; }
    sb.Append($"{cam} tipo={r.GetType().Name} centro={b.center.ToString("F0")} tam={b.size.ToString("F1")}\n");
  }
  return sb.Length == 0 ? "nada" : sb.ToString();
}}
