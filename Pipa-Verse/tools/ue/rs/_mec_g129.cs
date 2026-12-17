// 19/10/2026: só leitura — peças da G129 (oficina mecânica) para desenhar a fachada nova
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = $"play={EditorApplication.isPlaying} | ";
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name.Contains("G129") && r.gameObject.scene.IsValid());
  var tot = new Bounds(); bool f = true;
  foreach (var r in rs) { s += $"{r.name} ativo={r.gameObject.activeInHierarchy} c={r.bounds.center.ToString("F2")} t={r.bounds.size.ToString("F2")} pai={r.transform.parent?.name} | "; if (r.gameObject.activeInHierarchy && r.bounds.size.magnitude < 40) { if (f) { tot = r.bounds; f = false; } else tot.Encapsulate(r.bounds); } }
  return s + " TOTAL " + tot.min.ToString("F2") + " .. " + tot.max.ToString("F2"); } }
