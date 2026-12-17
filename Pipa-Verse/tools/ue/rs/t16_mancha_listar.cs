// [20/10 T16] só leitura: renderers cujo bounds cruza a área x -13..-5, z 52..60, y < 1.5 (mancha escura na calçada da mecânica)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var area = new Bounds(new Vector3(-9f, 0.5f, 56f), new Vector3(8f, 2.5f, 8f)); var s = "";
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    if (!r.bounds.Intersects(area)) continue;
    var b = r.bounds; if (b.size.magnitude > 60f) continue;
    string cam = ""; for (var t = r.transform; t != null; t = t.parent) cam = t.name + "/" + cam;
    var m = r.sharedMaterial; 
    s += $"{cam} | {r.GetType().Name} en={r.enabled} act={r.gameObject.activeInHierarchy} L{r.gameObject.layer} sh={r.shadowCastingMode} c={b.center:F2} sz={b.size:F2} mat={(m?m.name:"null")} sh={(m&&m.shader?m.shader.name:"")}\n";
  }
  return s; } }
