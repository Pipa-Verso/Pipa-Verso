// T13 v3: (só leitura) objetos altos e finos ou "linha/fio/line" perto do Campão e dos telhados
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); var cs = new[] { new Vector3(4.5f, 13f, -82f), new Vector3(771f, 0.5f, 52f) }; int k = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!cs.Any(c => (new Vector2(r.bounds.center.x - c.x, r.bounds.center.z - c.z)).magnitude < 300f)) continue;
    var n = r.name.ToLowerInvariant(); var b = r.bounds.size;
    bool alto = b.y > 12f && Mathf.Min(b.x, b.z) < 3f; bool nome = n.Contains("linha") || n.Contains("line") || n.Contains("corda") || n.Contains("pipa");
    if (!alto && !nome) continue; if (++k > 70) break;
    var t = r.transform; string cam = t.name; for (int i = 0; i < 3 && t.parent; i++) { t = t.parent; cam = t.name + "/" + cam; }
    sb.Append($"{cam} tipo={r.GetType().Name} centro={r.bounds.center.ToString("F0")} tam={b.ToString("F1")}\n");
  }
  return sb.ToString();
}}
