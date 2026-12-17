// T13 v3: (só leitura) estátua/monumento perto do Campão
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); var c = new Vector3(771f, 0.5f, 52f); int k = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (new Vector2(r.bounds.center.x - c.x, r.bounds.center.z - c.z).magnitude > 400f) continue;
    var t = r.transform; string cam = t.name; for (int i = 0; i < 4 && t.parent; i++) { t = t.parent; cam = t.name + "/" + cam; }
    var n = cam.ToLowerInvariant(); var mats = string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name)).ToLowerInvariant();
    if (!(n.Contains("estat") || n.Contains("statue") || n.Contains("monument") || n.Contains("cristo") || mats.Contains("marble") || mats.Contains("marmore") || mats.Contains("estat") || n.Contains("escult"))) continue;
    if (++k > 30) break; sb.Append($"{cam} centro={r.bounds.center.ToString("F0")} tam={r.bounds.size.ToString("F1")} mats={mats}\n");
  }
  return sb.Length == 0 ? "nada" : sb.ToString();
}}
